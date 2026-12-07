using UnityEngine;

namespace PVVT.Core
{
    /// <summary>
    /// Centralized calibration constants for the tactical armored vehicle simulator (HU-01 & HU-02).
    /// </summary>
    public static class PVVTConfig
    {
        // Vehicle mass & chassis
        public const float VehicleMassKg = 14000f;
        public static readonly Vector3 CenterOfMassOffset = new Vector3(0f, -0.55f, 0.1f);
        public const float ChassisLength = 6.2f;
        public const float ChassisWidth = 2.55f;
        public const float ChassisHeight = 1.45f;

        // Wheel & suspension (6x6 tactical layout)
        public const float WheelRadius = 0.56f;
        public const float WheelWidth = 0.38f;
        public const float SuspensionDistance = 0.24f;
        public const float SuspensionSpring = 195000f;
        public const float SuspensionDamper = 26000f;
        public const float SuspensionTargetPosition = 0.48f;
        public static readonly float[] AxleZPositions = { 2.05f, -0.35f, -2.05f };
        public const float TrackHalfWidth = 1.18f;
        public const float WheelMountY = -0.32f;

        // Engine & drivetrain
        public const float IdleRpm = 800f;
        public const float MaxRpm = 3600f;
        public const float TachometerMaxRpm = 4000f;
        public const float CrankingDurationSeconds = 1.15f;
        public const float PeakDieselTorqueNm = 2650f;
        public const float MaxBrakeTorqueNm = 16000f;
        public const float FinalDriveRatio = 4.25f;

        // Gear ratios: index 0 = N, 1..5 = forward gears
        public static readonly float[] GearRatios = { 0f, 4.85f, 3.05f, 2.05f, 1.42f, 1.02f };
        public static readonly string[] GearLabels = { "N", "1", "2", "3", "4", "5" };

        // Steering (hydraulic)
        public const float MaxSteerAngleDeg = 28f;
        public const float SteeringWheelMaxRotationDeg = 420f;
        public const float HydraulicSteerRate = 2.1f;
        public const float HydraulicReturnRate = 2.6f;

        // Input pedal response
        public const float ThrottleApplyRate = 1.55f;
        public const float ThrottleReleaseRate = 2.4f;
        public const float BrakeApplyRate = 3.0f;
        public const float BrakeReleaseRate = 4.5f;

        // Environment
        public const float TrackLengthMeters = 1500f;
        public const float RoadWidthMeters = 11f;
        public const float MarkerIntervalMeters = 50f;
    }
}
