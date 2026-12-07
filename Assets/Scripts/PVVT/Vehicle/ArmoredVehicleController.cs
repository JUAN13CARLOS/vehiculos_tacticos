using UnityEngine;
using PVVT.Core;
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
    /// Simulates the 14,000 kg 6x6 tactical armored vehicle physics, diesel engine state machine,
    /// sequential manual gearbox (N, 1..5), hydraulic steering lock, and wheel visual synchronization.
    /// </summary>
    public sealed class ArmoredVehicleController : MonoBehaviour
    {
        public EngineState State { get; private set; } = EngineState.Off;
        public float EngineRpm { get; private set; }
        public float SpeedKmh { get; private set; }
        public int CurrentGear { get; private set; } // 0 = N, 1..5 = forward gears
        public float Throttle => _input != null ? _input.Throttle : 0f;
        public float Brake => _input != null ? _input.Brake : 0f;
        public float SteerNormalized => _input != null ? _input.SteerInput : 0f;

        public string CurrentGearLabel => PVVTConfig.GearLabels[CurrentGear];
        public bool BatteryIndicatorOn => State == EngineState.Cranking || State == EngineState.Running;
        public bool OilPressureIndicatorOn => State == EngineState.Cranking || State == EngineState.Running;
        public bool EngineRunningIndicatorOn => State == EngineState.Running;

        private Rigidbody _rb;
        private WheelCollider[] _wheels;
        private Transform[] _wheelVisuals;
        private Transform _steeringWheelPivot;
        private VehicleInputReader _input;

        private float _crankTimer;

        public void Initialize(VehicleBuilder.BuildResult build, VehicleInputReader input)
        {
            _rb = build.Rigidbody;
            _wheels = build.WheelColliders;
            _wheelVisuals = build.WheelVisuals;
            _steeringWheelPivot = build.SteeringWheelPivot;
            _input = input;

            _input.IgnitionToggleRequested += ToggleIgnition;
            _input.ShiftUpRequested += ShiftUp;
            _input.ShiftDownRequested += ShiftDown;
            _input.SetPowerSteeringActive(false);
        }

        private void OnDestroy()
        {
            if (_input != null)
            {
                _input.IgnitionToggleRequested -= ToggleIgnition;
                _input.ShiftUpRequested -= ShiftUp;
                _input.ShiftDownRequested -= ShiftDown;
            }
        }

        public void ToggleIgnition()
        {
            if (State == EngineState.Off)
            {
                State = EngineState.Cranking;
                _crankTimer = PVVTConfig.CrankingDurationSeconds;
            }
            else
            {
                State = EngineState.Off;
                _crankTimer = 0f;
                _input?.SetPowerSteeringActive(false);
            }
        }

        public void ShiftUp()
        {
            if (CurrentGear < PVVTConfig.GearRatios.Length - 1)
                CurrentGear++;
        }

        public void ShiftDown()
        {
            if (CurrentGear > 0)
                CurrentGear--;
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
                }
            }

            UpdateSteeringWheelVisual();
            SyncWheelVisuals();
        }

        private void FixedUpdate()
        {
            if (_rb == null || _wheels == null || _input == null)
                return;

            // Forward speed in km/h (strictly 0 when stopped/idling)
            float forwardSpeedMs = Vector3.Dot(_rb.linearVelocity, transform.forward);
            float rawKmh = Mathf.Max(0f, forwardSpeedMs * 3.6f);
            SpeedKmh = rawKmh < 0.12f && _input.Throttle < 0.02f ? 0f : rawKmh;

            UpdateEngineRpm(Time.fixedDeltaTime);
            ApplyDrivetrainAndBrakes();
            ApplySteering();
        }

        private void UpdateEngineRpm(float dt)
        {
            if (State == EngineState.Off)
            {
                EngineRpm = Mathf.MoveTowards(EngineRpm, 0f, 1400f * dt);
                return;
            }

            if (State == EngineState.Cranking)
            {
                float crankTarget = 310f + Mathf.Sin(Time.time * 26f) * 35f;
                EngineRpm = Mathf.MoveTowards(EngineRpm, crankTarget, 900f * dt);
                return;
            }

            // Running state
            if (CurrentGear == 0)
            {
                // Neutral: free-revving without moving the vehicle
                float targetRpm = Mathf.Lerp(PVVTConfig.IdleRpm, PVVTConfig.MaxRpm, _input.Throttle);
                float rate = targetRpm > EngineRpm ? 2400f : 1500f;
                EngineRpm = Mathf.MoveTowards(EngineRpm, targetRpm, rate * dt);
            }
            else
            {
                // Engaged gear: RPM coupled to wheel speed & gear ratio
                float avgWheelRpm = 0f;
                for (int i = 2; i < _wheels.Length; i++)
                    avgWheelRpm += _wheels[i].rpm;
                avgWheelRpm /= Mathf.Max(1, _wheels.Length - 2);

                float totalRatio = PVVTConfig.GearRatios[CurrentGear] * PVVTConfig.FinalDriveRatio;
                float drivetrainRpm = Mathf.Max(0f, avgWheelRpm * totalRatio);

                // Clutch / torque-converter slip at very low vehicle speed
                float launchSlipRpm = Mathf.Lerp(PVVTConfig.IdleRpm, 1650f, _input.Throttle);
                float targetRpm = Mathf.Clamp(Mathf.Max(drivetrainRpm, launchSlipRpm), PVVTConfig.IdleRpm, PVVTConfig.MaxRpm);

                float rate = targetRpm > EngineRpm ? 2600f : 2200f;
                EngineRpm = Mathf.MoveTowards(EngineRpm, targetRpm, rate * dt);
            }
        }

        private void ApplyDrivetrainAndBrakes()
        {
            float wheelTorquePerWheel = 0f;

            if (State == EngineState.Running && CurrentGear > 0 && _input.Throttle > 0.01f)
            {
                float torqueFactor = EvaluateDieselTorqueFactor(EngineRpm);
                float totalRatio = PVVTConfig.GearRatios[CurrentGear] * PVVTConfig.FinalDriveRatio;
                float totalWheelTorque = PVVTConfig.PeakDieselTorqueNm * torqueFactor * _input.Throttle * totalRatio * 0.42f;

                // Rev limiter taper near MaxRpm
                if (EngineRpm >= PVVTConfig.MaxRpm - 150f)
                {
                    float limiter = Mathf.InverseLerp(PVVTConfig.MaxRpm, PVVTConfig.MaxRpm - 150f, EngineRpm);
                    totalWheelTorque *= limiter;
                }

                wheelTorquePerWheel = totalWheelTorque / _wheels.Length;
            }

            float brakeTorquePerWheel = PVVTConfig.MaxBrakeTorqueNm * _input.Brake;

            // Gentle holding brake when engine is off or vehicle is stationary in Neutral with no throttle
            if (State != EngineState.Running || (CurrentGear == 0 && SpeedKmh < 0.5f))
            {
                brakeTorquePerWheel = Mathf.Max(brakeTorquePerWheel, 2500f);
            }

            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].motorTorque = wheelTorquePerWheel;
                _wheels[i].brakeTorque = brakeTorquePerWheel;
            }
        }

        private void ApplySteering()
        {
            float steerAngle = State == EngineState.Running
                ? _input.SteerInput * PVVTConfig.MaxSteerAngleDeg
                : 0f;

            // Front axle wheels (indices 0 and 1)
            if (_wheels.Length >= 2)
            {
                _wheels[0].steerAngle = steerAngle;
                _wheels[1].steerAngle = steerAngle;
            }
        }

        private void UpdateSteeringWheelVisual()
        {
            if (_steeringWheelPivot == null || _input == null)
                return;

            float targetZ = State == EngineState.Running
                ? -_input.SteerInput * PVVTConfig.SteeringWheelMaxRotationDeg
                : 0f;

            Quaternion targetRot = Quaternion.Euler(0f, 0f, targetZ);
            _steeringWheelPivot.localRotation = Quaternion.Slerp(
                _steeringWheelPivot.localRotation, targetRot, Time.deltaTime * 10f);
        }

        private void SyncWheelVisuals()
        {
            if (_wheels == null || _wheelVisuals == null)
                return;

            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                _wheelVisuals[i].SetPositionAndRotation(pos, rot);
            }
        }

        private static float EvaluateDieselTorqueFactor(float rpm)
        {
            // Heavy diesel torque curve: strong low-end torque from 1000-2400 RPM
            float norm = Mathf.InverseLerp(PVVTConfig.IdleRpm, PVVTConfig.MaxRpm, rpm);
            if (norm < 0.35f)
                return Mathf.Lerp(0.65f, 1.0f, norm / 0.35f);
            if (norm < 0.70f)
                return 1.0f;
            return Mathf.Lerp(1.0f, 0.55f, (norm - 0.70f) / 0.30f);
        }
    }
}
