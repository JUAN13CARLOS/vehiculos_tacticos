using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using PVVT.Core;
using PVVT.Input;
using PVVT.Vehicle;

namespace PVVT.Cam
{
    /// <summary>
    /// Manages 5 camera views (defaulting to 1st-person cabin on Play) plus toggleable
    /// free mouse orbit & zoom ([M]) in 3rd-person views.
    /// </summary>
    public sealed class CameraRigController : MonoBehaviour
    {
        public CameraViewMode CurrentMode { get; private set; } = CameraViewMode.CabinFirstPerson;
        public bool MouseOrbitActive { get; private set; }

        public event Action<string> NotificationRequested;

        private UnityEngine.Camera _cam;
        private VehicleBuilder.BuildResult _build;
        private ArmoredVehicleController _vehicle;
        private VehicleInputReader _input;

        private float _orbitYaw;
        private float _orbitPitch = 16f;
        private float _orbitDistance = 8.5f;
        private float _firstPersonYaw;
        private float _firstPersonPitch = 4f;
        private float _impactShake;

        public void Initialize(
            VehicleBuilder.BuildResult vehicleBuild,
            ArmoredVehicleController vehicle,
            VehicleInputReader input)
        {
            _build = vehicleBuild;
            _vehicle = vehicle;
            _input = input;
            CurrentMode = CameraViewMode.CabinFirstPerson;
            MouseOrbitActive = false;

            var existingCameras = UnityEngine.Object.FindObjectsByType<UnityEngine.Camera>();
            foreach (var c in existingCameras)
            {
                if (c.gameObject != gameObject && c.targetTexture == null)
                    c.gameObject.SetActive(false);
            }

            var existingListeners = UnityEngine.Object.FindObjectsByType<AudioListener>();
            foreach (var l in existingListeners)
            {
                if (l.gameObject != gameObject)
                    l.enabled = false;
            }

            _cam = gameObject.AddComponent<UnityEngine.Camera>();
            _cam.fieldOfView = 68f;
            _cam.nearClipPlane = 0.08f;
            _cam.farClipPlane = 2200f;
            _cam.tag = "MainCamera";

            var urpCam = gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.TemporalAntiAliasing;
            urpCam.antialiasingQuality = AntialiasingQuality.High;

            gameObject.AddComponent<AudioListener>();

            if (_input != null)
            {
                _input.CameraToggleRequested += CycleCameraMode;
                _input.MouseOrbitToggleRequested += ToggleMouseOrbit;
            }
            if (_vehicle != null)
                _vehicle.ImpactOccurred += OnVehicleImpact;

            SnapToAnchor();
        }

        private void OnDestroy()
        {
            if (_input != null)
            {
                _input.CameraToggleRequested -= CycleCameraMode;
                _input.MouseOrbitToggleRequested -= ToggleMouseOrbit;
            }
            if (_vehicle != null)
                _vehicle.ImpactOccurred -= OnVehicleImpact;
        }

        private void OnVehicleImpact(float intensity, Vector3 point)
        {
            _impactShake = Mathf.Max(_impactShake, Mathf.Clamp01(intensity) * 0.42f);
        }

        private void CycleCameraMode()
        {
            int next = ((int)CurrentMode + 1) % 5;
            CurrentMode = (CameraViewMode)next;

            _firstPersonYaw = 0f;
            _firstPersonPitch = 4f;

            _cam.fieldOfView = CurrentMode == CameraViewMode.CabinFirstPerson ? 68f : 60f;
            SnapToAnchor();

            NotificationRequested?.Invoke($"CÁMARA: {GetModeLabel(CurrentMode)}");
        }

        private void ToggleMouseOrbit()
        {
            MouseOrbitActive = !MouseOrbitActive;

            if (MouseOrbitActive)
            {
                if (CurrentMode == CameraViewMode.CabinFirstPerson || CurrentMode == CameraViewMode.HoodTactical)
                {
                    _firstPersonYaw = 0f;
                    _firstPersonPitch = 4f;
                }
                else
                {
                    _orbitYaw = _build.Root.transform.eulerAngles.y;
                    _orbitPitch = 18f;
                    _orbitDistance = 8.5f;
                }
            }
            else
            {
                _cam.fieldOfView = CurrentMode == CameraViewMode.CabinFirstPerson ? 68f : 60f;
            }

            string msg;
            if (!MouseOrbitActive)
            {
                msg = "CÁMARA LIBRE CON MOUSE: DESACTIVADA";
            }
            else if (CurrentMode == CameraViewMode.CabinFirstPerson || CurrentMode == CameraViewMode.HoodTactical)
            {
                msg = "CÁMARA LIBRE EN CABINA: ACTIVADA (Mueve mouse para mirar tablero/retrovisores + Rueda zoom)";
            }
            else
            {
                msg = "CÁMARA LIBRE CON MOUSE: ACTIVADA (Mueve mouse + Rueda zoom)";
            }

            NotificationRequested?.Invoke(msg);
        }

        private Transform GetCurrentAnchor()
        {
            if (_build == null) return null;
            switch (CurrentMode)
            {
                case CameraViewMode.HoodTactical: return _build.HoodCameraAnchor;
                case CameraViewMode.ChaseThirdPerson: return _build.ChaseCameraAnchor;
                case CameraViewMode.WheelSuspensionSide: return _build.SideWheelCameraAnchor;
                case CameraViewMode.AerialTactical: return _build.AerialCameraAnchor;
                default: return _build.DriverCameraAnchor;
            }
        }

        private void SnapToAnchor()
        {
            Transform target = GetCurrentAnchor();
            if (target == null) return;
            transform.SetPositionAndRotation(target.position, target.rotation);
        }

        private void LateUpdate()
        {
            if (_build == null || _build.Root == null) return;

            if (MouseOrbitActive && CurrentMode != CameraViewMode.CabinFirstPerson && CurrentMode != CameraViewMode.HoodTactical)
            {
                if (_input != null)
                {
                    _orbitYaw += _input.MouseDelta.x * 0.22f;
                    _orbitPitch = Mathf.Clamp(_orbitPitch - _input.MouseDelta.y * 0.18f, 4f, 75f);
                    _orbitDistance = Mathf.Clamp(_orbitDistance - _input.MouseScrollY * 0.015f, 4.5f, 22f);
                }

                Vector3 pivot = _build.Root.transform.position + Vector3.up * 1.3f;
                Quaternion rot = Quaternion.Euler(_orbitPitch, _orbitYaw, 0f);
                Vector3 desiredPos = pivot - (rot * Vector3.forward) * _orbitDistance;
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 14f);
                transform.LookAt(pivot);
                return;
            }

            Transform anchor = GetCurrentAnchor();
            if (anchor == null) return;

            if (CurrentMode == CameraViewMode.CabinFirstPerson || CurrentMode == CameraViewMode.HoodTactical)
            {
                Vector3 vib = Vector3.zero;
                if (_vehicle != null && _vehicle.State != EngineState.Off)
                {
                    float amp = _vehicle.State == EngineState.Cranking ? 0.0045f : 0.0014f;
                    vib = new Vector3(Mathf.Sin(Time.time * 43f) * amp, Mathf.Cos(Time.time * 57f) * amp, 0f);
                }
                transform.position = anchor.position + anchor.TransformDirection(vib);

                if (MouseOrbitActive)
                {
                    if (_input != null)
                    {
                        _firstPersonYaw = Mathf.Clamp(_firstPersonYaw + _input.MouseDelta.x * 0.22f, -115f, 115f);
                        _firstPersonPitch = Mathf.Clamp(_firstPersonPitch - _input.MouseDelta.y * 0.18f, -40f, 55f);
                        _cam.fieldOfView = Mathf.Clamp(_cam.fieldOfView - _input.MouseScrollY * 0.04f, 40f, 85f);
                    }
                    Quaternion lookOffset = Quaternion.Euler(_firstPersonPitch, _firstPersonYaw, 0f);
                    transform.rotation = _build.Root.transform.rotation * lookOffset;
                }
                else
                {
                    transform.rotation = anchor.rotation;
                }
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, anchor.position, Time.deltaTime * 8f);
                transform.rotation = Quaternion.Slerp(transform.rotation, anchor.rotation, Time.deltaTime * 8f);
            }

            if (_impactShake > 0.001f)
            {
                Vector3 shakeOffset = UnityEngine.Random.insideUnitSphere * _impactShake;
                transform.position += shakeOffset;
                _impactShake = Mathf.MoveTowards(_impactShake, 0f, Time.deltaTime * 1.4f);
            }
        }

        public static string GetModeLabel(CameraViewMode mode)
        {
            switch (mode)
            {
                case CameraViewMode.HoodTactical: return "CAPÓ / FRONTAL";
                case CameraViewMode.ChaseThirdPerson: return "3RA PERSONA TRASERA";
                case CameraViewMode.WheelSuspensionSide: return "LATERAL RUEDAS / SUSPENSIÓN";
                case CameraViewMode.AerialTactical: return "AÉREA / RECONOCIMIENTO";
                default: return "CABINA (1RA PERSONA)";
            }
        }
    }
}
