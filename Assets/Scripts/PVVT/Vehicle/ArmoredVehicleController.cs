using System;
using System.Collections.Generic;
using UnityEngine;
using PVVT.Core;
using PVVT.Environment;
using PVVT.Input;

namespace PVVT.Vehicle
{
    public enum EngineState
    {
        Off = 0,
        Cranking = 1,
        Running = 2
    }

    /// <summary>
    /// Full tactical armored vehicle controller implementing HU-01 through HU-10
    /// plus complete real-vehicle telemetry (Fuel, Coolant Temp, Oil Pressure, Battery Volts, Air Brakes, Odometer).
    /// </summary>
    public sealed class ArmoredVehicleController : MonoBehaviour
    {
        public EngineState State { get; private set; } = EngineState.Off;
        public float EngineRpm { get; private set; }
        public float SpeedKmh { get; private set; }
        public float SignedSpeedKmh { get; private set; }
        public int CurrentGear { get; private set; } = PVVTConfig.NeutralGearIndex;
        public float Throttle => _input != null ? _input.Throttle : 0f;
        public float Brake => _input != null ? _input.Brake : 0f;
        public float SteerNormalized => _input != null ? _input.SteerInput : 0f;

        public string CurrentGearLabel => PVVTConfig.GearLabels[CurrentGear];
        public string CurrentGearFullName => PVVTConfig.GearFullNames[CurrentGear];

        // Full vehicle systems telemetry
        public float FuelLiters { get; private set; } = PVVTConfig.TankCapacityLiters;
        public float FuelPercent => Mathf.Clamp01(FuelLiters / PVVTConfig.TankCapacityLiters) * 100f;
        public bool LowFuelWarning => FuelPercent <= 15f;
        public float CoolantTempC { get; private set; } = PVVTConfig.AmbientTempC;
        public float OilPressureBar { get; private set; }
        public float BatteryVolts { get; private set; } = 24.2f;
        public float AirBrakePsi { get; private set; } = 115f;
        public float OdometerKm { get; private set; }
        public float HullIntegrityPercent { get; private set; } = 100f;
        public int CollisionCount { get; private set; }
        public bool IsImmobilized => HullIntegrityPercent <= 0.1f;
        public float MaxTireSlip { get; private set; }

        // Status flags
        public bool BatteryIndicatorOn => State == EngineState.Cranking || State == EngineState.Running;
        public bool OilPressureIndicatorOn => State == EngineState.Cranking || State == EngineState.Running;
        public bool EngineRunningIndicatorOn => State == EngineState.Running;
        public bool IsReversing => State == EngineState.Running && CurrentGear == PVVTConfig.ReverseGearIndex;
        public bool LeftSignalActive { get; private set; }
        public bool RightSignalActive { get; private set; }
        public bool BlinkPhaseOn { get; private set; }
        public bool HeadlightsOn { get; private set; }
        public bool CabinLightOn { get; private set; }
        public bool WipersOn { get; private set; }
        public bool RainAndDuskOn { get; private set; }
        public float WiperSwipePhase { get; private set; }
        public bool ParkingBrakeOn { get; private set; } = true;
        public SurfaceType CurrentSurface { get; private set; } = SurfaceType.Asphalt;
        public FaultType ActiveFault { get; private set; } = FaultType.None;
        public bool FaultFlashOn { get; private set; }

        // Telemetry (HU-07 & HU-10)
        public float SessionTimeSeconds { get; private set; }
        public float MaxSpeedKmh { get; private set; }
        public float AverageSpeedKmh => _speedSamples > 0 ? _speedSum / _speedSamples : 0f;
        public int CheckpointsPassed { get; private set; }
        public int TotalCheckpoints => _checkpoints != null ? _checkpoints.Count : 0;
        public int FaultsResolved { get; private set; }
        public bool SummaryVisible { get; private set; }
        public bool PassedPractice => CheckpointsPassed >= 2 || (MaxSpeedKmh >= 15f && FaultsResolved >= 0);

        public RenderTexture ReverseCameraTexture => _build != null ? _build.ReverseRenderTexture : null;

        public event Action<string> StatusNotification;
        public event Action<float, Vector3> ImpactOccurred;
        public event Action AirBrakeHiss;

        private VehicleBuilder.BuildResult _build;
        private Rigidbody _rb;
        private WheelCollider[] _wheels;
        private Transform[] _wheelVisuals;
        private VehicleInputReader _input;
        private Light _sunLight;

        private List<Vector3> _checkpoints;
        private List<MeshRenderer> _checkpointBeacons;
        private bool[] _checkpointCleared;

        private float _crankTimer;
        private float _blinkTimer;
        private float _wiperAngle;
        private float _surfaceGrip = 1f;
        private float _surfaceDrag = 1f;
        private float _surfaceBump;
        private float _faultStopTimer;
        private float _speedSum;
        private int _speedSamples;
        private bool _faultToggleFlip;
        private float _lastCollisionDamageTime;
        private TireSkidmarkManager _skidmarks;
        private bool _wasBrakingHard;

        public void Initialize(
            VehicleBuilder.BuildResult build,
            VehicleInputReader input,
            EnvironmentBuilder.BuildResult envBuild,
            Light sunLight)
        {
            _build = build;
            _rb = build.Rigidbody;
            _wheels = build.WheelColliders;
            _wheelVisuals = build.WheelVisuals;
            _input = input;
            _sunLight = sunLight;

            if (envBuild != null)
            {
                _checkpoints = envBuild.CheckpointPositions;
                _checkpointBeacons = envBuild.CheckpointBeacons;
                _checkpointCleared = new bool[_checkpoints.Count];
            }

            _input.IgnitionToggleRequested += ToggleIgnition;
            _input.ShiftUpRequested += ShiftUp;
            _input.ShiftDownRequested += ShiftDown;
            _input.LeftSignalToggleRequested += ToggleLeftSignal;
            _input.RightSignalToggleRequested += ToggleRightSignal;
            _input.HeadlightsToggleRequested += ToggleHeadlights;
            _input.CabinLightToggleRequested += ToggleCabinLight;
            _input.WipersToggleRequested += ToggleWipers;
            _input.WeatherToggleRequested += ToggleWeather;
            _input.ParkingBrakeToggleRequested += ToggleParkingBrake;
            _input.FaultToggleRequested += ToggleFault;
            _input.RepairRequested += RepairVehicle;
            _input.SummaryToggleRequested += ToggleSummary;

            _input.SetPowerSteeringActive(false);

            var skidGo = new GameObject("PVVT_TireSkidmarks");
            _skidmarks = skidGo.AddComponent<TireSkidmarkManager>();
            _skidmarks.Initialize(_wheels != null ? _wheels.Length : 6);
        }

        private void OnDestroy()
        {
            if (_input == null) return;
            _input.IgnitionToggleRequested -= ToggleIgnition;
            _input.ShiftUpRequested -= ShiftUp;
            _input.ShiftDownRequested -= ShiftDown;
            _input.LeftSignalToggleRequested -= ToggleLeftSignal;
            _input.RightSignalToggleRequested -= ToggleRightSignal;
            _input.HeadlightsToggleRequested -= ToggleHeadlights;
            _input.CabinLightToggleRequested -= ToggleCabinLight;
            _input.WipersToggleRequested -= ToggleWipers;
            _input.WeatherToggleRequested -= ToggleWeather;
            _input.ParkingBrakeToggleRequested -= ToggleParkingBrake;
            _input.FaultToggleRequested -= ToggleFault;
            _input.RepairRequested -= RepairVehicle;
            _input.SummaryToggleRequested -= ToggleSummary;
        }

        public void ToggleIgnition()
        {
            if (State == EngineState.Off)
            {
                if (FuelLiters <= 0.1f)
                {
                    StatusNotification?.Invoke("SIN COMBUSTIBLE: NO PUEDE ARRANCAR");
                    return;
                }
                State = EngineState.Cranking;
                _crankTimer = PVVTConfig.CrankingDurationSeconds;
                StatusNotification?.Invoke("ARRANCANDO MOTOR DIÉSEL...");
            }
            else
            {
                State = EngineState.Off;
                _crankTimer = 0f;
                HeadlightsOn = false;
                LeftSignalActive = false;
                RightSignalActive = false;
                WipersOn = false;
                ActiveFault = FaultType.None;
                _input?.SetPowerSteeringActive(false);
                StatusNotification?.Invoke("MOTOR Y SISTEMAS APAGADOS");
            }
        }

        public void ShiftUp()
        {
            if (CurrentGear < PVVTConfig.GearRatios.Length - 1)
            {
                CurrentGear++;
                StatusNotification?.Invoke($"MARCHA ENGRANADA: {CurrentGearFullName} ({CurrentGearLabel})");
            }
        }

        public void ShiftDown()
        {
            if (CurrentGear > 0)
            {
                CurrentGear--;
                StatusNotification?.Invoke($"MARCHA ENGRANADA: {CurrentGearFullName} ({CurrentGearLabel})");
            }
        }

        public void ToggleLeftSignal()
        {
            if (State == EngineState.Off) return;
            LeftSignalActive = !LeftSignalActive;
            if (LeftSignalActive) RightSignalActive = false;
            _blinkTimer = 0f;
            BlinkPhaseOn = LeftSignalActive;
            StatusNotification?.Invoke(LeftSignalActive ? "DIRECCIONAL IZQUIERDA: ACTIVADA" : "DIRECCIONAL IZQUIERDA: APAGADA");
        }

        public void ToggleRightSignal()
        {
            if (State == EngineState.Off) return;
            RightSignalActive = !RightSignalActive;
            if (RightSignalActive) LeftSignalActive = false;
            _blinkTimer = 0f;
            BlinkPhaseOn = RightSignalActive;
            StatusNotification?.Invoke(RightSignalActive ? "DIRECCIONAL DERECHA: ACTIVADA" : "DIRECCIONAL DERECHA: APAGADA");
        }

        public void ToggleHeadlights()
        {
            if (State == EngineState.Off) return;
            HeadlightsOn = !HeadlightsOn;
            StatusNotification?.Invoke(HeadlightsOn ? "FAROS FRONTALES: ENCENDIDOS" : "FAROS FRONTALES: APAGADOS");
        }

        public void ToggleCabinLight()
        {
            CabinLightOn = !CabinLightOn;
            StatusNotification?.Invoke(CabinLightOn ? "LUZ DE CABINA: ENCENDIDA" : "LUZ DE CABINA: APAGADA");
        }

        public void ToggleWipers()
        {
            if (State == EngineState.Off) return;
            WipersOn = !WipersOn;
            StatusNotification?.Invoke(WipersOn ? "LIMPIAPARABRISAS: ACTIVADOS" : "LIMPIAPARABRISAS: APAGADOS");
        }

        public void ToggleWeather()
        {
            RainAndDuskOn = !RainAndDuskOn;
            if (_sunLight != null)
            {
                _sunLight.intensity = RainAndDuskOn ? 0.28f : 1.25f;
                _sunLight.color = RainAndDuskOn ? new Color(0.58f, 0.66f, 0.80f) : new Color(1.0f, 0.96f, 0.90f);
            }
            RenderSettings.fogDensity = RainAndDuskOn ? 0.0048f : 0.0012f;
            StatusNotification?.Invoke(RainAndDuskOn ? "CLIMA: LLUVIA Y ATARDECER" : "CLIMA: DESPEJADO");
        }

        public void ToggleParkingBrake()
        {
            ParkingBrakeOn = !ParkingBrakeOn;
            AirBrakeHiss?.Invoke();
            StatusNotification?.Invoke(ParkingBrakeOn ? "FRENO DE ESTACIONAMIENTO: ACTIVADO" : "FRENO DE ESTACIONAMIENTO: LIBERADO");
        }

        public void ToggleFault()
        {
            if (State != EngineState.Running) return;
            if (ActiveFault == FaultType.None)
            {
                _faultToggleFlip = !_faultToggleFlip;
                ActiveFault = _faultToggleFlip ? FaultType.BrakeFailure : FaultType.EngineOverheat;
                _faultStopTimer = 0f;
                string desc = ActiveFault == FaultType.BrakeFailure ? "FALLA DE FRENOS NEUMÁTICOS" : "SOBRECALENTAMIENTO DE MOTOR";
                StatusNotification?.Invoke($"¡ALERTA SIMULADA: {desc}!");
            }
            else
            {
                ActiveFault = FaultType.None;
                StatusNotification?.Invoke("ALERTA MECÁNICA DESPEJADA");
            }
        }

        public void ToggleSummary()
        {
            SummaryVisible = !SummaryVisible;
            StatusNotification?.Invoke(SummaryVisible ? "RESUMEN DE PRÁCTICA: ABIERTO" : "RESUMEN DE PRÁCTICA: CERRADO");
        }

        public void RepairVehicle()
        {
            HullIntegrityPercent = 100f;
            ActiveFault = FaultType.None;
            CoolantTempC = Mathf.Min(CoolantTempC, PVVTConfig.OperatingTempC);
            AirBrakePsi = 115f;
            StatusNotification?.Invoke("REPARACIÓN EN CAMPO COMPLETADA (BLINDAJE AL 100%)");
        }

        private void Update()
        {
            if (State == EngineState.Cranking)
            {
                _crankTimer -= Time.deltaTime;
                if (_crankTimer <= 0f)
                {
                    State = EngineState.Running;
                    _input?.SetPowerSteeringActive(true);
                    StatusNotification?.Invoke("MOTOR DIÉSEL EN RALENTÍ (~800 RPM)");
                }
            }

            if (State == EngineState.Running)
                SessionTimeSeconds += Time.deltaTime;

            UpdateVehicleSystemsTelemetry(Time.deltaTime);

            _blinkTimer += Time.deltaTime;
            if (_blinkTimer >= 0.42f)
            {
                _blinkTimer = 0f;
                BlinkPhaseOn = !BlinkPhaseOn;
                FaultFlashOn = !FaultFlashOn;
            }

            if (ActiveFault != FaultType.None)
            {
                if (SpeedKmh < 0.8f)
                {
                    _faultStopTimer += Time.deltaTime;
                    if (_faultStopTimer >= 1.5f)
                    {
                        ActiveFault = FaultType.None;
                        FaultsResolved++;
                        _faultStopTimer = 0f;
                        StatusNotification?.Invoke("FALLA CONTROLADA: VEHÍCULO DETENIDO CON SEGURIDAD");
                    }
                }
                else
                {
                    _faultStopTimer = 0f;
                }
            }

            UpdateLightsAndCamera();
            UpdateWipersAndParticles();
            UpdateCheckpoints();
            UpdateCabinVisuals();
            SyncWheelVisuals();
        }

        private void UpdateVehicleSystemsTelemetry(float dt)
        {
            if (State == EngineState.Running)
            {
                // Realistic diesel consumption (L/s scaled for observable simulation)
                float consumptionRate = 0.012f + (EngineRpm / PVVTConfig.MaxRpm) * 0.045f + Throttle * 0.055f;
                FuelLiters = Mathf.Max(0f, FuelLiters - consumptionRate * dt);
                if (FuelLiters <= 0f)
                {
                    ToggleIgnition();
                    return;
                }

                float targetTemp = ActiveFault == FaultType.EngineOverheat ? PVVTConfig.OverheatTempC : PVVTConfig.OperatingTempC;
                CoolantTempC = Mathf.MoveTowards(CoolantTempC, targetTemp, (ActiveFault == FaultType.EngineOverheat ? 6.5f : 1.8f) * dt);

                float targetOil = 3.6f + (EngineRpm / PVVTConfig.MaxRpm) * 1.8f;
                OilPressureBar = Mathf.MoveTowards(OilPressureBar, targetOil, 3.0f * dt);

                BatteryVolts = Mathf.MoveTowards(BatteryVolts, 27.8f, 4.0f * dt);

                float targetAir = ActiveFault == FaultType.BrakeFailure ? 42f : 115f;
                AirBrakePsi = Mathf.MoveTowards(AirBrakePsi, targetAir, 25f * dt);
            }
            else if (State == EngineState.Cranking)
            {
                OilPressureBar = Mathf.MoveTowards(OilPressureBar, 1.6f, 2.5f * dt);
                BatteryVolts = Mathf.MoveTowards(BatteryVolts, 21.4f, 6.0f * dt);
            }
            else
            {
                CoolantTempC = Mathf.MoveTowards(CoolantTempC, PVVTConfig.AmbientTempC, 0.8f * dt);
                OilPressureBar = Mathf.MoveTowards(OilPressureBar, 0f, 3.5f * dt);
                BatteryVolts = Mathf.MoveTowards(BatteryVolts, 24.2f, 3.0f * dt);
                AirBrakePsi = Mathf.MoveTowards(AirBrakePsi, 110f, 2.0f * dt);
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null || _wheels == null || _input == null)
                return;

            float forwardSpeedMs = Vector3.Dot(_rb.linearVelocity, transform.forward);
            SignedSpeedKmh = forwardSpeedMs * 3.6f;
            float absKmh = Mathf.Abs(SignedSpeedKmh);
            SpeedKmh = absKmh < 0.12f && _input.Throttle < 0.02f ? 0f : absKmh;

            OdometerKm += (absKmh / 3600f) * Time.fixedDeltaTime;

            if (State == EngineState.Running && SpeedKmh > 0.2f)
            {
                if (SpeedKmh > MaxSpeedKmh) MaxSpeedKmh = SpeedKmh;
                _speedSum += SpeedKmh;
                _speedSamples++;
            }

            _input.SetSpeedFactor(SpeedKmh / 90f);

            SampleSurfaceUnderVehicle();
            UpdateEngineRpm(Time.fixedDeltaTime);
            ApplyDrivetrainAndBrakes();
            ApplySteering();

            if (_input.Brake > 0.45f)
                _wasBrakingHard = true;
            else if (_wasBrakingHard && _input.Brake < 0.08f)
            {
                _wasBrakingHard = false;
                AirBrakeHiss?.Invoke();
            }

            float maxSlip = 0f;
            for (int i = 0; i < _wheels.Length; i++)
            {
                if (_wheels[i].GetGroundHit(out WheelHit hit))
                {
                    float s = Mathf.Abs(hit.forwardSlip) + Mathf.Abs(hit.sidewaysSlip);
                    if (s > maxSlip) maxSlip = s;
                }
                _skidmarks?.SampleWheel(i, _wheels[i], CurrentSurface, SpeedKmh);
            }
            MaxTireSlip = maxSlip;
        }

        private void SampleSurfaceUnderVehicle()
        {
            SurfaceType detected = SurfaceType.Asphalt;
            float gripSum = 0f;
            float dragSum = 0f;
            float bumpMax = 0f;
            int hits = 0;

            for (int i = 0; i < _wheels.Length; i++)
            {
                if (_wheels[i].GetGroundHit(out WheelHit hit) && hit.collider != null)
                {
                    var zone = hit.collider.GetComponent<SurfaceZone>();
                    if (zone != null)
                    {
                        detected = zone.Surface;
                        gripSum += zone.GripMultiplier;
                        dragSum += zone.RollingDragMultiplier;
                        if (zone.BumpIntensity > bumpMax) bumpMax = zone.BumpIntensity;
                        hits++;
                    }
                }
            }

            if (hits > 0)
            {
                CurrentSurface = detected;
                _surfaceGrip = gripSum / hits;
                _surfaceDrag = dragSum / hits;
                _surfaceBump = bumpMax;
            }
            else
            {
                _surfaceGrip = 1f;
                _surfaceDrag = 1f;
                _surfaceBump = 0f;
            }

            for (int i = 0; i < _wheels.Length; i++)
            {
                var fwd = _wheels[i].forwardFriction;
                fwd.stiffness = 1.45f * _surfaceGrip;
                _wheels[i].forwardFriction = fwd;

                var side = _wheels[i].sidewaysFriction;
                side.stiffness = 1.55f * _surfaceGrip;
                _wheels[i].sidewaysFriction = side;
            }

            _rb.linearDamping = 0.018f * _surfaceDrag;
        }

        private void UpdateEngineRpm(float dt)
        {
            if (State == EngineState.Off)
            {
                EngineRpm = Mathf.MoveTowards(EngineRpm, 0f, 1500f * dt);
                return;
            }

            if (State == EngineState.Cranking)
            {
                float crankTarget = 310f + Mathf.Sin(Time.time * 26f) * 35f;
                EngineRpm = Mathf.MoveTowards(EngineRpm, crankTarget, 950f * dt);
                return;
            }

            if (CurrentGear == PVVTConfig.NeutralGearIndex)
            {
                float targetRpm = Mathf.Lerp(PVVTConfig.IdleRpm, PVVTConfig.MaxRpm, _input.Throttle);
                float rate = targetRpm > EngineRpm ? 2400f : 1500f;
                EngineRpm = Mathf.MoveTowards(EngineRpm, targetRpm, rate * dt);
            }
            else
            {
                float avgWheelRpm = 0f;
                for (int i = 2; i < _wheels.Length; i++)
                    avgWheelRpm += _wheels[i].rpm;
                avgWheelRpm /= Mathf.Max(1, _wheels.Length - 2);

                float totalRatio = PVVTConfig.GearRatios[CurrentGear] * PVVTConfig.FinalDriveRatio;
                float drivetrainRpm = Mathf.Max(0f, avgWheelRpm * totalRatio);
                float launchSlipRpm = Mathf.Lerp(PVVTConfig.IdleRpm, 1650f, _input.Throttle);
                float targetRpm = Mathf.Clamp(Mathf.Max(drivetrainRpm, launchSlipRpm), PVVTConfig.IdleRpm, PVVTConfig.MaxRpm);

                float rate = targetRpm > EngineRpm ? 2600f : 2200f;
                EngineRpm = Mathf.MoveTowards(EngineRpm, targetRpm, rate * dt);
            }
        }

        private void ApplyDrivetrainAndBrakes()
        {
            float wheelTorquePerWheel = 0f;
            bool inDriveOrReverse = CurrentGear != PVVTConfig.NeutralGearIndex;

            if (State == EngineState.Running && inDriveOrReverse && !ParkingBrakeOn && !IsImmobilized && _input.Throttle > 0.01f)
            {
                float torqueFactor = EvaluateDieselTorqueFactor(EngineRpm);
                float totalRatio = PVVTConfig.GearRatios[CurrentGear] * PVVTConfig.FinalDriveRatio;

                float speedGovernor = 1f;
                if (CurrentGear == PVVTConfig.ReverseGearIndex && SpeedKmh > 22f)
                    speedGovernor = Mathf.InverseLerp(26f, 22f, SpeedKmh);
                else if (CurrentGear != PVVTConfig.ReverseGearIndex && SpeedKmh > 96f)
                    speedGovernor = Mathf.InverseLerp(104f, 96f, SpeedKmh);

                float faultPowerScale = ActiveFault == FaultType.EngineOverheat ? 0.38f : 1f;
                float damagePowerScale = HullIntegrityPercent < 25f ? 0.45f : (HullIntegrityPercent < 60f ? 0.78f : 1f);

                float totalWheelTorque = PVVTConfig.PeakDieselTorqueNm * torqueFactor * _input.Throttle * totalRatio * 0.92f * speedGovernor * faultPowerScale * damagePowerScale;
                if (EngineRpm >= PVVTConfig.MaxRpm - 150f)
                    totalWheelTorque *= Mathf.InverseLerp(PVVTConfig.MaxRpm, PVVTConfig.MaxRpm - 150f, EngineRpm);

                wheelTorquePerWheel = totalWheelTorque / _wheels.Length;
            }

            float brakeScale = ActiveFault == FaultType.BrakeFailure ? 0.35f : 1f;
            float brakeTorquePerWheel = PVVTConfig.MaxBrakeTorqueNm * _input.Brake * brakeScale;

            if (ParkingBrakeOn)
                brakeTorquePerWheel = Mathf.Max(brakeTorquePerWheel, PVVTConfig.ParkingBrakeTorqueNm);
            else if (State != EngineState.Running || (CurrentGear == PVVTConfig.NeutralGearIndex && SpeedKmh < 0.5f && _input.Throttle < 0.02f))
                brakeTorquePerWheel = Mathf.Max(brakeTorquePerWheel, 3500f);

            if (_input.Brake > 0.2f && SpeedKmh < 1.2f && ActiveFault != FaultType.BrakeFailure)
                brakeTorquePerWheel = Mathf.Max(brakeTorquePerWheel, PVVTConfig.ParkingBrakeTorqueNm);

            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].motorTorque = wheelTorquePerWheel;
                _wheels[i].brakeTorque = brakeTorquePerWheel;
            }

            // 6x6 low-range crawl assist if wheels lose ground contact on debris/obstacles while throttling
            if (State == EngineState.Running && inDriveOrReverse && !ParkingBrakeOn && !IsImmobilized && _input.Throttle > 0.15f && SpeedKmh < 3.5f)
            {
                int grounded = 0;
                for (int i = 0; i < _wheels.Length; i++)
                    if (_wheels[i].isGrounded) grounded++;

                if (grounded < 4)
                {
                    float dir = CurrentGear == PVVTConfig.ReverseGearIndex ? -1f : 1f;
                    _rb.AddForce(transform.forward * (dir * _input.Throttle * 24000f), ForceMode.Force);
                }
            }
        }

        private void ApplySteering()
        {
            float steerAngle = State == EngineState.Running
                ? _input.SteerInput * PVVTConfig.MaxSteerAngleDeg
                : 0f;

            if (_wheels.Length >= 2)
            {
                _wheels[0].steerAngle = steerAngle;
                _wheels[1].steerAngle = steerAngle;
            }
        }

        private void UpdateLightsAndCamera()
        {
            if (_build == null) return;

            if (_build.Headlights != null)
                foreach (var l in _build.Headlights)
                    if (l != null) l.enabled = HeadlightsOn;

            if (_build.HeadlightLenses != null)
                foreach (var r in _build.HeadlightLenses)
                    SetLensEmission(r, HeadlightsOn, new Color(2.4f, 2.3f, 1.9f));

            if (_build.CabinDomeLight != null)
                _build.CabinDomeLight.enabled = CabinLightOn;
            if (_build.CabinDomeLens != null)
                SetLensEmission(_build.CabinDomeLens, CabinLightOn, new Color(1.8f, 1.65f, 1.25f));

            bool braking = _input != null && _input.Brake > 0.05f && State != EngineState.Off;
            if (_build.BrakeLightSource != null) _build.BrakeLightSource.enabled = braking;
            if (_build.BrakeLenses != null)
                foreach (var r in _build.BrakeLenses)
                    SetLensEmission(r, braking, new Color(2.6f, 0.1f, 0.1f));

            bool rev = IsReversing;
            if (_build.ReverseLightSource != null) _build.ReverseLightSource.enabled = rev;
            if (_build.ReverseCamera != null) _build.ReverseCamera.enabled = rev;
            if (_build.ReverseLenses != null)
                foreach (var r in _build.ReverseLenses)
                    SetLensEmission(r, rev, new Color(2.2f, 2.3f, 2.5f));

            bool leftOn = LeftSignalActive && BlinkPhaseOn;
            bool rightOn = RightSignalActive && BlinkPhaseOn;
            if (_build.LeftSignalLenses != null)
                foreach (var r in _build.LeftSignalLenses)
                    SetLensEmission(r, leftOn, new Color(2.8f, 1.4f, 0.05f));
            if (_build.RightSignalLenses != null)
                foreach (var r in _build.RightSignalLenses)
                    SetLensEmission(r, rightOn, new Color(2.8f, 1.4f, 0.05f));
        }

        private void UpdateWipersAndParticles()
        {
            if (_build == null) return;

            if (WipersOn && State != EngineState.Off)
            {
                WiperSwipePhase += Time.deltaTime * 3.4f;
                _wiperAngle = Mathf.Lerp(-68f, 12f, 0.5f + 0.5f * Mathf.Sin(WiperSwipePhase));
            }
            else
            {
                _wiperAngle = Mathf.MoveTowards(_wiperAngle, -68f, Time.deltaTime * 110f);
            }

            if (_build.WiperLeftPivot != null)
                _build.WiperLeftPivot.localRotation = Quaternion.Euler(-16f, 0f, _wiperAngle);
            if (_build.WiperRightPivot != null)
                _build.WiperRightPivot.localRotation = Quaternion.Euler(-16f, 0f, _wiperAngle);

            if (_build.RainParticles != null)
            {
                var em = _build.RainParticles.emission;
                em.rateOverTime = RainAndDuskOn ? 420f : 0f;
            }

            if (_build.WheelSprayParticles != null)
            {
                var em = _build.WheelSprayParticles.emission;
                bool offRoad = CurrentSurface != SurfaceType.Asphalt;
                em.rateOverTime = (offRoad && SpeedKmh > 3f) ? Mathf.Clamp(SpeedKmh * 3.5f, 10f, 120f) : 0f;
            }

            if (_build.ExhaustParticles != null)
            {
                var em = _build.ExhaustParticles.emission;
                em.rateOverTime = State == EngineState.Running ? (8f + Throttle * 28f) : 0f;
            }
        }

        private void UpdateCheckpoints()
        {
            if (_checkpoints == null || _checkpointCleared == null) return;
            Vector3 pos = transform.position;

            for (int i = 0; i < _checkpoints.Count; i++)
            {
                if (_checkpointCleared[i]) continue;
                if (Vector3.Distance(pos, _checkpoints[i]) < 11f)
                {
                    _checkpointCleared[i] = true;
                    CheckpointsPassed++;
                    StatusNotification?.Invoke($"CHECKPOINT {CheckpointsPassed}/{_checkpoints.Count} SUPERADO");
                    if (_checkpointBeacons != null && i < _checkpointBeacons.Count && _checkpointBeacons[i] != null)
                    {
                        var mat = _checkpointBeacons[i].material;
                        if (mat.HasProperty("_EmissionColor"))
                            mat.SetColor("_EmissionColor", new Color(0.2f, 2.5f, 0.4f));
                    }
                }
            }
        }

        private void UpdateCabinVisuals()
        {
            if (_build == null) return;

            if (_build.SteeringWheelPivot != null && _input != null)
            {
                float bumpJitter = (SpeedKmh > 2f && _surfaceBump > 0.01f)
                    ? Mathf.Sin(Time.time * 38f) * _surfaceBump * 18f
                    : 0f;

                float targetZ = State == EngineState.Running
                    ? -_input.SteerInput * PVVTConfig.SteeringWheelMaxRotationDeg + bumpJitter
                    : 0f;

                Quaternion targetRot = Quaternion.Euler(0f, 0f, targetZ);
                _build.SteeringWheelPivot.localRotation = Quaternion.Slerp(
                    _build.SteeringWheelPivot.localRotation, targetRot, Time.deltaTime * 11f);
            }

            if (_build.GearShifterPivot != null)
            {
                float pitch = (CurrentGear - PVVTConfig.NeutralGearIndex) * 5.5f;
                Quaternion targetShift = Quaternion.Euler(pitch, 0f, 0f);
                _build.GearShifterPivot.localRotation = Quaternion.Slerp(
                    _build.GearShifterPivot.localRotation, targetShift, Time.deltaTime * 14f);
            }

            if (_build.IgnitionKeyPivot != null)
            {
                float keyAngle = State == EngineState.Cranking ? 65f : (State == EngineState.Running ? 35f : 0f);
                Quaternion targetKey = Quaternion.Euler(keyAngle, 0f, 0f);
                _build.IgnitionKeyPivot.localRotation = Quaternion.Slerp(
                    _build.IgnitionKeyPivot.localRotation, targetKey, Time.deltaTime * 16f);
            }

            if (_build.ParkingBrakePivot != null)
            {
                float pbAngle = ParkingBrakeOn ? -30f : 0f;
                Quaternion targetPb = Quaternion.Euler(pbAngle, 0f, 0f);
                _build.ParkingBrakePivot.localRotation = Quaternion.Slerp(
                    _build.ParkingBrakePivot.localRotation, targetPb, Time.deltaTime * 12f);
            }

            if (_build.TurnSignalStalkPivot != null)
            {
                float stalkZ = LeftSignalActive ? 14f : (RightSignalActive ? -14f : 0f);
                Quaternion targetStalk = Quaternion.Euler(0f, 0f, stalkZ);
                _build.TurnSignalStalkPivot.localRotation = Quaternion.Slerp(
                    _build.TurnSignalStalkPivot.localRotation, targetStalk, Time.deltaTime * 15f);
            }

            if (_input != null)
            {
                if (_build.BrakePedalPivot != null)
                {
                    Quaternion targetBrake = Quaternion.Euler(_input.Brake * 16f, 0f, 0f);
                    _build.BrakePedalPivot.localRotation = Quaternion.Slerp(
                        _build.BrakePedalPivot.localRotation, targetBrake, Time.deltaTime * 18f);
                }
                if (_build.AccelPedalPivot != null)
                {
                    Quaternion targetAccel = Quaternion.Euler(_input.Throttle * 18f, 0f, 0f);
                    _build.AccelPedalPivot.localRotation = Quaternion.Slerp(
                        _build.AccelPedalPivot.localRotation, targetAccel, Time.deltaTime * 18f);
                }
            }

            // 3D Analog Gauge Needles (240-deg sweep: +120 deg at 0% to -120 deg at 100%)
            bool powered = State != EngineState.Off;
            float tachNorm = powered ? Mathf.Clamp01(EngineRpm / PVVTConfig.TachometerMaxRpm) : 0f;
            float speedNorm = powered ? Mathf.Clamp01(SpeedKmh / 120f) : 0f;
            float fuelNorm = powered ? Mathf.Clamp01(FuelPercent / 100f) : 0f;
            float tempNorm = powered ? Mathf.Clamp01((CoolantTempC - 20f) / 100f) : 0f;

            SetNeedleAngle(_build.TachNeedlePivot, tachNorm);
            SetNeedleAngle(_build.SpeedNeedlePivot, speedNorm);
            SetNeedleAngle(_build.FuelNeedlePivot, fuelNorm);
            SetNeedleAngle(_build.TempNeedlePivot, tempNorm);

            // 3D Cluster Warning / Status LEDs
            SetLensEmission(_build.LedLeftTurn, LeftSignalActive && BlinkPhaseOn, new Color(0.2f, 2.2f, 0.3f));
            SetLensEmission(_build.LedRightTurn, RightSignalActive && BlinkPhaseOn, new Color(0.2f, 2.2f, 0.3f));
            SetLensEmission(_build.LedBattery, State == EngineState.Off || BatteryVolts < 23.5f, new Color(2.2f, 0.45f, 0.1f));
            SetLensEmission(_build.LedOil, State == EngineState.Off || OilPressureBar < 1.2f, new Color(2.4f, 0.15f, 0.1f));
            SetLensEmission(_build.LedParkingBrake, ParkingBrakeOn, new Color(2.4f, 0.15f, 0.15f));
            SetLensEmission(_build.LedHeadlights, HeadlightsOn, new Color(0.2f, 1.1f, 2.5f));
            SetLensEmission(_build.LedFault, ActiveFault != FaultType.None && FaultFlashOn, new Color(2.8f, 0.1f, 0.1f));
        }

        private static void SetNeedleAngle(Transform needlePivot, float normalized01)
        {
            if (needlePivot == null) return;
            float targetZ = Mathf.Lerp(120f, -120f, Mathf.Clamp01(normalized01));
            Quaternion target = Quaternion.Euler(0f, 0f, targetZ);
            needlePivot.localRotation = Quaternion.Slerp(needlePivot.localRotation, target, Time.deltaTime * 12f);
        }

        private void SyncWheelVisuals()
        {
            if (_wheels == null || _wheelVisuals == null) return;
            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                _wheelVisuals[i].SetPositionAndRotation(pos, rot);

                if (_build != null && _build.SuspensionStruts != null && _build.SuspensionTopMountsLocal != null &&
                    i < _build.SuspensionStruts.Length && _build.SuspensionStruts[i] != null)
                {
                    Vector3 topWorld = transform.TransformPoint(_build.SuspensionTopMountsLocal[i]);
                    Vector3 hubWorld = pos;
                    Vector3 mid = (topWorld + hubWorld) * 0.5f;
                    Vector3 dir = topWorld - hubWorld;
                    float len = Mathf.Max(0.15f, dir.magnitude);

                    Transform strut = _build.SuspensionStruts[i];
                    strut.position = mid;
                    strut.up = dir.normalized;
                    Vector3 sc = strut.localScale;
                    sc.y = len * 0.5f;
                    strut.localScale = sc;
                }
            }
        }

        private static void SetLensEmission(MeshRenderer r, bool on, Color hdrColor)
        {
            if (r == null) return;
            var mat = r.material;
            if (on)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", hdrColor);
            }
            else
            {
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.contactCount == 0) return;

            var contact = collision.GetContact(0);
            float relSpeed = collision.relativeVelocity.magnitude;
            if (relSpeed < 2.2f) return;

            // Ignore gentle flat-ground / ramp suspension contacts
            var surfaceZone = collision.collider.GetComponent<SurfaceZone>();
            if (surfaceZone != null && Vector3.Dot(contact.normal, Vector3.up) > 0.65f && relSpeed < 9.5f)
                return;

            var prop = collision.collider.GetComponentInParent<DestructibleProp>();
            float damageScale = prop != null ? prop.HullDamageScale : 1.0f;

            float impactNorm = Mathf.InverseLerp(2.2f, 26f, relSpeed);
            ImpactOccurred?.Invoke(Mathf.Clamp01(impactNorm), contact.point);

            if (damageScale <= 0.01f) return;
            if (Time.time - _lastCollisionDamageTime < 0.40f) return;
            _lastCollisionDamageTime = Time.time;

            float damage = Mathf.Clamp((relSpeed - 2.0f) * 1.05f * damageScale, 0.5f, 22f);
            float prevIntegrity = HullIntegrityPercent;
            HullIntegrityPercent = Mathf.Max(0f, HullIntegrityPercent - damage);
            CollisionCount++;

            if (relSpeed >= 5.5f)
                DestructibleProp.SpawnImpactBurst(contact.point, new Color(1.0f, 0.72f, 0.2f), 16, 6.5f);

            if (HullIntegrityPercent <= 0.1f && prevIntegrity > 0.1f)
            {
                if (State == EngineState.Running) ToggleIgnition();
                StatusNotification?.Invoke("¡IMPACTO CRÍTICO! BLINDADO INMOVILIZADO — Presiona [R] para reparar");
            }
            else if (relSpeed >= 12f && ActiveFault == FaultType.None)
            {
                ActiveFault = HullIntegrityPercent < 50f ? FaultType.EngineOverheat : FaultType.BrakeFailure;
                StatusNotification?.Invoke($"¡COLISIÓN FUERTE ({relSpeed * 3.6f:F0} km/h)! INTEGRIDAD: {HullIntegrityPercent:F0}%");
            }
            else if (damage >= 2.5f)
            {
                StatusNotification?.Invoke($"IMPACTO DETECTADO (-{damage:F0}% BLINDAJE | {HullIntegrityPercent:F0}%)");
            }
        }

        private static float EvaluateDieselTorqueFactor(float rpm)
        {
            float norm = Mathf.InverseLerp(PVVTConfig.IdleRpm, PVVTConfig.MaxRpm, rpm);
            if (norm < 0.35f) return Mathf.Lerp(0.65f, 1.0f, norm / 0.35f);
            if (norm < 0.70f) return 1.0f;
            return Mathf.Lerp(1.0f, 0.55f, (norm - 0.70f) / 0.30f);
        }
    }
}
