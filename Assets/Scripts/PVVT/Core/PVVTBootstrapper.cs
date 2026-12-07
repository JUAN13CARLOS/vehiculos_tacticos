using UnityEngine;
using PVVT.Audio;
using PVVT.Cam;
using PVVT.Environment;
using PVVT.Input;
using PVVT.UI;
using PVVT.Vehicle;

namespace PVVT.Core
{
    /// <summary>
    /// Zero-setup entry point: automatically constructs the environment, lighting,
    /// 6x6 tactical armored vehicle, procedural diesel audio, 1st-person cabin camera,
    /// Input System EventSystem, and dashboard HUD when Play is pressed in any scene.
    /// </summary>
    public static class PVVTBootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (GameObject.Find("PVVT_SimulationRoot") != null)
                return;

            var simRoot = new GameObject("PVVT_SimulationRoot");

            Light sunLight = EnsureLighting(simRoot.transform);

            var envBuild = EnvironmentBuilder.Build();
            envBuild.Root.transform.SetParent(simRoot.transform, true);

            var vehicleBuild = VehicleBuilder.Build();
            vehicleBuild.Root.transform.SetParent(simRoot.transform, true);

            var inputReader = vehicleBuild.Root.AddComponent<VehicleInputReader>();
            var vehicleController = vehicleBuild.Root.AddComponent<ArmoredVehicleController>();
            vehicleController.Initialize(vehicleBuild, inputReader, envBuild, sunLight);

            var dieselAudio = vehicleBuild.Root.AddComponent<ProceduralDieselAudio>();
            dieselAudio.Initialize(vehicleController);

            var camRigObj = new GameObject("PVVT_CameraRig");
            camRigObj.transform.SetParent(simRoot.transform, true);
            var camRig = camRigObj.AddComponent<CameraRigController>();
            camRig.Initialize(vehicleBuild, vehicleController, inputReader);

            var hudObj = new GameObject("PVVT_DashboardHUD");
            hudObj.transform.SetParent(simRoot.transform, true);
            var hud = hudObj.AddComponent<DashboardHUD>();
            hud.Initialize(vehicleController, inputReader, camRig);
        }

        private static Light EnsureLighting(Transform parent)
        {
            var lights = Object.FindObjectsByType<Light>();
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional)
                    return l;
            }

            var lightGo = new GameObject("PVVT_DirectionalLight");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);

            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.25f;
            dirLight.color = new Color(1.0f, 0.96f, 0.90f);
            dirLight.shadows = LightShadows.Soft;
            return dirLight;
        }
    }
}
