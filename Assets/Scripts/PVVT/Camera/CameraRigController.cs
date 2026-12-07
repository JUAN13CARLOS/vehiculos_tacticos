using UnityEngine;
using PVVT.Input;
using PVVT.Vehicle;

namespace PVVT.Cam
{
    /// <summary>
    /// Manages the 1st-person cabin camera (default on Play) and optional 3rd-person exterior camera ([C]).
    /// </summary>
    public sealed class CameraRigController : MonoBehaviour
    {
        private UnityEngine.Camera _cam;
        private Transform _driverAnchor;
        private Transform _exteriorAnchor;
        private ArmoredVehicleController _vehicle;
        private VehicleInputReader _input;

        // Default to 1st-person inside the cabin as required
        private bool _isExteriorView;

        public void Initialize(
            VehicleBuilder.BuildResult vehicleBuild,
            ArmoredVehicleController vehicle,
            VehicleInputReader input)
        {
            _driverAnchor = vehicleBuild.DriverCameraAnchor;
            _exteriorAnchor = vehicleBuild.ExteriorCameraAnchor;
            _vehicle = vehicle;
            _input = input;
            _isExteriorView = false;

            // Disable any pre-existing scene cameras & audio listeners to avoid duplicates
            var existingCameras = Object.FindObjectsByType<UnityEngine.Camera>();
            foreach (var c in existingCameras)
            {
                if (c.gameObject != gameObject)
                    c.gameObject.SetActive(false);
            }

            var existingListeners = Object.FindObjectsByType<AudioListener>();
            foreach (var l in existingListeners)
            {
                if (l.gameObject != gameObject)
                    l.enabled = false;
            }

            _cam = gameObject.AddComponent<UnityEngine.Camera>();
            _cam.fieldOfView = 68f;
            _cam.nearClipPlane = 0.08f;
            _cam.farClipPlane = 2000f;
            _cam.tag = "MainCamera";

            gameObject.AddComponent<AudioListener>();

            if (_input != null)
                _input.CameraToggleRequested += ToggleCamera;

            SnapToCurrentAnchor();
        }

        private void OnDestroy()
        {
            if (_input != null)
                _input.CameraToggleRequested -= ToggleCamera;
        }

        private void ToggleCamera()
        {
            _isExteriorView = !_isExteriorView;
            _cam.fieldOfView = _isExteriorView ? 60f : 68f;
            SnapToCurrentAnchor();
        }

        private void SnapToCurrentAnchor()
        {
            Transform target = _isExteriorView ? _exteriorAnchor : _driverAnchor;
            if (target == null) return;
            transform.SetPositionAndRotation(target.position, target.rotation);
        }

        private void LateUpdate()
        {
            if (_driverAnchor == null || _exteriorAnchor == null)
                return;

            if (!_isExteriorView)
            {
                // 1st-person cabin view with subtle diesel vibration
                Vector3 vib = Vector3.zero;
                if (_vehicle != null && _vehicle.State != EngineState.Off)
                {
                    float amp = _vehicle.State == EngineState.Cranking ? 0.0045f : 0.0014f;
                    vib = new Vector3(
                        Mathf.Sin(Time.time * 43f) * amp,
                        Mathf.Cos(Time.time * 57f) * amp,
                        0f);
                }

                transform.position = _driverAnchor.position + _driverAnchor.TransformDirection(vib);
                transform.rotation = _driverAnchor.rotation;
            }
            else
            {
                // 3rd-person exterior view for inspecting wheel/suspension movement
                transform.position = Vector3.Lerp(transform.position, _exteriorAnchor.position, Time.deltaTime * 8f);
                transform.rotation = Quaternion.Slerp(transform.rotation, _exteriorAnchor.rotation, Time.deltaTime * 8f);
            }
        }
    }
}
