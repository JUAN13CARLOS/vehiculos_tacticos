using System;
using UnityEngine;
using UnityEngine.InputSystem;
using PVVT.Core;

namespace PVVT.Input
{
    /// <summary>
    /// Reads keyboard and mouse input exclusively via UnityEngine.InputSystem.
    /// Produces progressive pedal travel, hydraulic steering smoothing, and discrete gear/ignition events.
    /// </summary>
    public sealed class VehicleInputReader : MonoBehaviour
    {
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float SteerInput { get; private set; }

        public event Action IgnitionToggleRequested;
        public event Action ShiftUpRequested;
        public event Action ShiftDownRequested;
        public event Action CameraToggleRequested;

        private bool _powerSteeringActive;

        public void SetPowerSteeringActive(bool active)
        {
            _powerSteeringActive = active;
        }

        public void TriggerIgnitionFromUI()
        {
            IgnitionToggleRequested?.Invoke();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return;

            // Discrete actions (edge triggered)
            if (kb.eKey.wasPressedThisFrame)
                IgnitionToggleRequested?.Invoke();

            if (kb.leftShiftKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame)
                ShiftUpRequested?.Invoke();

            if (kb.leftCtrlKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame)
                ShiftDownRequested?.Invoke();

            if (kb.cKey.wasPressedThisFrame)
                CameraToggleRequested?.Invoke();

            // Progressive throttle: [W] or [UpArrow]
            bool throttlePressed = kb.wKey.isPressed || kb.upArrowKey.isPressed;
            float targetThrottle = throttlePressed ? 1f : 0f;
            float throttleRate = throttlePressed ? PVVTConfig.ThrottleApplyRate : PVVTConfig.ThrottleReleaseRate;
            Throttle = Mathf.MoveTowards(Throttle, targetThrottle, throttleRate * Time.deltaTime);

            // Progressive service brake: [S] or [DownArrow]
            bool brakePressed = kb.sKey.isPressed || kb.downArrowKey.isPressed;
            float targetBrake = brakePressed ? 1f : 0f;
            float brakeRate = brakePressed ? PVVTConfig.BrakeApplyRate : PVVTConfig.BrakeReleaseRate;
            Brake = Mathf.MoveTowards(Brake, targetBrake, brakeRate * Time.deltaTime);

            // Steering: [A]/[D] or [LeftArrow]/[RightArrow]
            float rawSteer = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) rawSteer -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) rawSteer += 1f;

            if (_powerSteeringActive)
            {
                float rate = Mathf.Abs(rawSteer) > 0.01f
                    ? PVVTConfig.HydraulicSteerRate
                    : PVVTConfig.HydraulicReturnRate;
                SteerInput = Mathf.MoveTowards(SteerInput, rawSteer, rate * Time.deltaTime);
            }
            else
            {
                // Hydraulic lock when engine is off: wheel stays heavy/locked near current or zero
                SteerInput = Mathf.MoveTowards(SteerInput, 0f, 0.25f * Time.deltaTime);
            }
        }
    }
}
