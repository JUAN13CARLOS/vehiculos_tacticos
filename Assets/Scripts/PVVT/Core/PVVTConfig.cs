using UnityEngine;

namespace PVVT.Core
{
    public enum SurfaceType
    {
        Asphalt = 0,
        Dirt = 1,
        Mud = 2,
        Gravel = 3
    }

    public enum FaultType
    {
        None = 0,
        BrakeFailure = 1,
        EngineOverheat = 2
    }

    public enum CameraViewMode
    {
        CabinFirstPerson = 0,
        HoodTactical = 1,
        ChaseThirdPerson = 2,
        WheelSuspensionSide = 3,
        AerialTactical = 4
    }

    /// <summary>
    /// Centralized calibration constants for the tactical armored vehicle simulator (HU-01 to HU-10).
    /// </summary>
    public static class PVVTConfig
    {
        // Vehicle mass & chassis
        public const float VehicleMassKg = 14000f;
        public static readonly Vector3 CenterOfMassOffset = new Vector3(0f, -0.58f, 0.1f);
        public const float ChassisLength = 6.2f;
        public const float ChassisWidth = 2.55f;

        // Wheel & suspension (6x6 tactical layout)
        public const float WheelRadius = 0.56f;
        public const float WheelWidth = 0.38f;
        public const float SuspensionDistance = 0.28f;
        public const float SuspensionSpring = 198000f;
        public const float SuspensionDamper = 27000f;
        public const float SuspensionTargetPosition = 0.48f;
        public static readonly float[] AxleZPositions = { 2.05f, -0.35f, -2.05f };
        public const float TrackHalfWidth = 1.18f;
        public const float WheelMountY = -0.32f;

        // Engine & drivetrain
        public const float IdleRpm = 800f;
        public const float MaxRpm = 3600f;
        public const float TachometerMaxRpm = 4000f;
        public const float CrankingDurationSeconds = 1.15f;
        public const float PeakDieselTorqueNm = 2750f;
        public const float MaxBrakeTorqueNm = 18500f;
        public const float ParkingBrakeTorqueNm = 24000f;
        public const float FinalDriveRatio = 4.25f;

        // Vehicle systems (Fuel, Temp, Oil, Battery, Air)
        public const float TankCapacityLiters = 280f;
        public const float AmbientTempC = 26f;
        public const float OperatingTempC = 86f;
        public const float OverheatTempC = 114f;

        // Gear indices: 0 = R, 1 = N, 2..6 = 1..5
        public const int ReverseGearIndex = 0;
        public const int NeutralGearIndex = 1;
        public static readonly float[] GearRatios = { -4.40f, 0f, 4.85f, 3.05f, 2.05f, 1.42f, 1.02f };
        public static readonly string[] GearLabels = { "R", "N", "1", "2", "3", "4", "5" };
        public static readonly string[] GearFullNames =
        {
            "REVERSA", "NEUTRO", "PRIMERA", "SEGUNDA", "TERCERA", "CUARTA", "QUINTA"
        };

        // Steering (hydraulic)
        public const float MaxSteerAngleDeg = 28f;
        public const float SteeringWheelMaxRotationDeg = 420f;
        public const float HydraulicSteerRate = 2.1f;
        public const float HydraulicReturnRate = 2.6f;

        // Input pedal response
        public const float ThrottleApplyRate = 1.55f;
        public const float ThrottleReleaseRate = 2.4f;
        public const float BrakeApplyRate = 3.2f;
        public const float BrakeReleaseRate = 4.5f;

        // Route & checkpoints
        public const float MarkerIntervalMeters = 50f;
    }
}
