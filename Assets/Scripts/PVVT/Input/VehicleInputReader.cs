using System;
using UnityEngine;
using UnityEngine.InputSystem;
using PVVT.Core;

namespace PVVT.Input
{
    /// <summary>
    /// Reads keyboard and mouse input exclusively via UnityEngine.InputSystem.
    /// Supports all driving, system, camera view cycling, and free mouse orbit controls.
    /// </summary>
    public sealed class VehicleInputReader : MonoBehaviour
    {
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float SteerInput { get; private set; }
        public Vector2 MouseDelta { get; private set; }
        public float MouseScrollY { get; private set; }

        public event Action IgnitionToggleRequested;
        public event Action ShiftUpRequested;
        public event Action ShiftDownRequested;
        public event Action CameraToggleRequested;
        public event Action MouseOrbitToggleRequested;
        public event Action LeftSignalToggleRequested;
        public event Action RightSignalToggleRequested;
        public event Action HeadlightsToggleRequested;
        public event Action CabinLightToggleRequested;
        public event Action WipersToggleRequested;
        public event Action WeatherToggleRequested;
        public event Action ParkingBrakeToggleRequested;
        public event Action FaultToggleRequested;
        public event Action RepairRequested;
        public event Action SummaryToggleRequested;

        private bool _powerSteeringActive;
        private float _speedFactor;

        public void SetPowerSteeringActive(bool active) => _powerSteeringActive = active;
        public void SetSpeedFactor(float normalizedSpeed) => _speedFactor = Mathf.Clamp01(normalizedSpeed);
        public void TriggerIgnitionFromUI() => IgnitionToggleRequested?.Invoke();
        public void TriggerSummaryFromUI() => SummaryToggleRequested?.Invoke();

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                MouseDelta = mouse.delta.ReadValue();
                MouseScrollY = mouse.scroll.ReadValue().y;
            }
            else
            {
                MouseDelta = Vector2.zero;
                MouseScrollY = 0f;
            }

            var kb = Keyboard.current;
            if (kb == null)
                return;

            if (kb.eKey.wasPressedThisFrame) IgnitionToggleRequested?.Invoke();
            if (kb.leftShiftKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) ShiftUpRequested?.Invoke();
            if (kb.leftCtrlKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame) ShiftDownRequested?.Invoke();
            if (kb.cKey.wasPressedThisFrame) CameraToggleRequested?.Invoke();
            if (kb.mKey.wasPressedThisFrame) MouseOrbitToggleRequested?.Invoke();

            if (kb.digit1Key.wasPressedThisFrame) LeftSignalToggleRequested?.Invoke();
            if (kb.digit2Key.wasPressedThisFrame) RightSignalToggleRequested?.Invoke();
            if (kb.fKey.wasPressedThisFrame) HeadlightsToggleRequested?.Invoke();
            if (kb.lKey.wasPressedThisFrame) CabinLightToggleRequested?.Invoke();
            if (kb.pKey.wasPressedThisFrame) WipersToggleRequested?.Invoke();
            if (kb.kKey.wasPressedThisFrame) WeatherToggleRequested?.Invoke();
            if (kb.spaceKey.wasPressedThisFrame) ParkingBrakeToggleRequested?.Invoke();
            if (kb.hKey.wasPressedThisFrame) FaultToggleRequested?.Invoke();
            if (kb.rKey.wasPressedThisFrame) RepairRequested?.Invoke();
            if (kb.tabKey.wasPressedThisFrame) SummaryToggleRequested?.Invoke();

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

            // Hydraulic steering: [A]/[D] or [LeftArrow]/[RightArrow]
            float rawSteer = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) rawSteer -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) rawSteer += 1f;

            if (_powerSteeringActive)
            {
                float speedScale = Mathf.Lerp(1.0f, 0.62f, _speedFactor);
                float rate = (Mathf.Abs(rawSteer) > 0.01f
                    ? PVVTConfig.HydraulicSteerRate
                    : PVVTConfig.HydraulicReturnRate) * speedScale;
                SteerInput = Mathf.MoveTowards(SteerInput, rawSteer, rate * Time.deltaTime);
            }
            else
            {
                SteerInput = Mathf.MoveTowards(SteerInput, 0f, 0.25f * Time.deltaTime);
            }
        }
    }
}
