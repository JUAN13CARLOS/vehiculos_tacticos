using UnityEngine;
using UnityEngine.Rendering;
using PVVT.Core;
using PVVT.Environment;

namespace PVVT.Vehicle
{
    /// <summary>
    /// Procedurally constructs the 6x6 tactical armored vehicle, its 6 WheelColliders,
    /// animated cabin interior (windshield, structural pillars, 3D steering wheel), and camera anchors.
    /// </summary>
    public static class VehicleBuilder
    {
        public sealed class BuildResult
        {
            public GameObject Root;
            public Rigidbody Rigidbody;
            public WheelCollider[] WheelColliders;
            public Transform[] WheelVisuals;
            public Transform SteeringWheelPivot;
            public Transform DriverCameraAnchor;
            public Transform ExteriorCameraAnchor;
        }

        public static BuildResult Build()
        {
            var root = new GameObject("PVVT_ArmoredVehicle");
            root.transform.position = new Vector3(0f, 1.05f, 0f);
            root.transform.rotation = Quaternion.identity;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = PVVTConfig.VehicleMassKg;
            rb.linearDamping = 0.04f;
            rb.angularDamping = 0.35f;
            rb.centerOfMass = PVVTConfig.CenterOfMassOffset;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            Material armorMat = EnvironmentBuilder.CreateUrpLitMaterial("ArmorOliveMat", new Color(0.22f, 0.26f, 0.19f), 0.28f, 0.25f);
            Material darkArmorMat = EnvironmentBuilder.CreateUrpLitMaterial("DarkArmorMat", new Color(0.14f, 0.15f, 0.14f), 0.25f, 0.35f);
            Material tireMat = EnvironmentBuilder.CreateUrpLitMaterial("TireMat", new Color(0.08f, 0.08f, 0.09f), 0.15f, 0.0f);
            Material rimMat = EnvironmentBuilder.CreateUrpLitMaterial("RimMat", new Color(0.26f, 0.29f, 0.22f), 0.4f, 0.55f);
            Material cabinMat = EnvironmentBuilder.CreateUrpLitMaterial("CabinInteriorMat", new Color(0.13f, 0.14f, 0.15f), 0.2f, 0.3f);
            Material glassMat = CreateTransparentGlassMaterial();

            // Main armored hull (collider + visual)
            var hullCol = CreateVisualBox("HullBody", root.transform,
                new Vector3(0f, 0.45f, 0f),
                new Vector3(PVVTConfig.ChassisWidth - 0.35f, 1.05f, PVVTConfig.ChassisLength),
                armorMat, keepCollider: true);
            hullCol.transform.localRotation = Quaternion.identity;

            // Sloped front glacis / hood
            var hood = CreateVisualBox("FrontGlacis", root.transform,
                new Vector3(0f, 0.68f, 2.35f),
                new Vector3(PVVTConfig.ChassisWidth - 0.45f, 0.52f, 1.65f),
                armorMat, keepCollider: false);
            hood.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            // Side armor skirts
            CreateVisualBox("SideSkirt_L", root.transform,
                new Vector3(-1.26f, 0.52f, 0f),
                new Vector3(0.16f, 0.62f, PVVTConfig.ChassisLength - 0.5f),
                darkArmorMat, keepCollider: false);
            CreateVisualBox("SideSkirt_R", root.transform,
                new Vector3(1.26f, 0.52f, 0f),
                new Vector3(0.16f, 0.62f, PVVTConfig.ChassisLength - 0.5f),
                darkArmorMat, keepCollider: false);

            // Rear troop/engine compartment & roof deck
            CreateVisualBox("RearDeck", root.transform,
                new Vector3(0f, 1.25f, -1.25f),
                new Vector3(PVVTConfig.ChassisWidth - 0.42f, 0.65f, 3.4f),
                armorMat, keepCollider: true);

            // Cabin frame & structural pillars (visible from 1st-person driver camera)
            var cabin = new GameObject("CabinStructure");
            cabin.transform.SetParent(root.transform, false);

            // Cabin roof
            CreateVisualBox("CabinRoof", cabin.transform,
                new Vector3(0f, 1.72f, 0.65f),
                new Vector3(PVVTConfig.ChassisWidth - 0.48f, 0.14f, 1.85f),
                armorMat, keepCollider: false);

            // Front A-pillars
            CreateVisualBox("Pillar_FrontLeft", cabin.transform,
                new Vector3(-0.96f, 1.32f, 1.48f),
                new Vector3(0.12f, 0.82f, 0.14f),
                cabinMat, keepCollider: false).transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            CreateVisualBox("Pillar_FrontRight", cabin.transform,
                new Vector3(0.96f, 1.32f, 1.48f),
                new Vector3(0.12f, 0.82f, 0.14f),
                cabinMat, keepCollider: false).transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            // Center armored windshield divider
            CreateVisualBox("Pillar_Center", cabin.transform,
                new Vector3(0f, 1.32f, 1.50f),
                new Vector3(0.08f, 0.80f, 0.10f),
                cabinMat, keepCollider: false).transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            // Windshield transparent armored glass
            CreateVisualBox("WindshieldGlass", cabin.transform,
                new Vector3(0f, 1.32f, 1.50f),
                new Vector3(1.80f, 0.66f, 0.03f),
                glassMat, keepCollider: false).transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            // Physical dashboard cowl inside cabin
            CreateVisualBox("CabinDashboardCowl", cabin.transform,
                new Vector3(0f, 0.96f, 1.32f),
                new Vector3(1.88f, 0.28f, 0.46f),
                cabinMat, keepCollider: false);

            // 3D Steering wheel assembly in front of driver (left-hand drive: x = -0.45)
            var steeringColumn = new GameObject("SteeringColumn");
            steeringColumn.transform.SetParent(cabin.transform, false);
            steeringColumn.transform.localPosition = new Vector3(-0.45f, 1.03f, 1.06f);
            steeringColumn.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);

            CreateVisualCylinder("ColumnShaft", steeringColumn.transform,
                new Vector3(0f, 0f, -0.14f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.06f, 0.16f, 0.06f), darkArmorMat);

            var steeringWheelPivot = new GameObject("SteeringWheelPivot").transform;
            steeringWheelPivot.SetParent(steeringColumn.transform, false);
            steeringWheelPivot.localPosition = Vector3.zero;
            steeringWheelPivot.localRotation = Quaternion.identity;

            CreateVisualCylinder("SteeringHub", steeringWheelPivot,
                Vector3.zero, Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.11f, 0.03f, 0.11f), darkArmorMat);

            // Steering wheel spokes & rim segments
            CreateVisualBox("Spoke_Horiz", steeringWheelPivot,
                Vector3.zero, new Vector3(0.36f, 0.035f, 0.025f), darkArmorMat, false);
            CreateVisualBox("Spoke_Down", steeringWheelPivot,
                new Vector3(0f, -0.09f, 0f), new Vector3(0.035f, 0.18f, 0.025f), darkArmorMat, false);

            const int rimSegments = 16;
            const float wheelRimRadius = 0.19f;
            for (int i = 0; i < rimSegments; i++)
            {
                float angleRad = (i / (float)rimSegments) * Mathf.PI * 2f;
                Vector3 segPos = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0f) * wheelRimRadius;
                var seg = CreateVisualBox($"RimSeg_{i}", steeringWheelPivot,
                    segPos, new Vector3(0.085f, 0.032f, 0.032f), tireMat, false);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, angleRad * Mathf.Rad2Deg + 90f);
            }

            // Driver 1st-person camera anchor inside cabin
            var driverAnchor = new GameObject("DriverCameraAnchor").transform;
            driverAnchor.SetParent(cabin.transform, false);
            driverAnchor.localPosition = new Vector3(-0.45f, 1.38f, 0.62f);
            driverAnchor.localRotation = Quaternion.Euler(4f, 0f, 0f);

            // Exterior 3rd-person camera anchor
            var exteriorAnchor = new GameObject("ExteriorCameraAnchor").transform;
            exteriorAnchor.SetParent(root.transform, false);
            exteriorAnchor.localPosition = new Vector3(5.2f, 2.3f, -6.5f);
            exteriorAnchor.localRotation = Quaternion.LookRotation((new Vector3(0f, 0.6f, 0.4f) - exteriorAnchor.localPosition).normalized);

            // 6x6 WheelColliders & Wheel Visuals
            var wheelColliders = new WheelCollider[6];
            var wheelVisuals = new Transform[6];

            int idx = 0;
            for (int axle = 0; axle < PVVTConfig.AxleZPositions.Length; axle++)
            {
                float z = PVVTConfig.AxleZPositions[axle];
                for (int side = 0; side < 2; side++)
                {
                    float x = side == 0 ? -PVVTConfig.TrackHalfWidth : PVVTConfig.TrackHalfWidth;
                    string wheelName = $"Wheel_Axle{axle}_{(side == 0 ? "L" : "R")}";

                    var wcObj = new GameObject(wheelName + "_Collider");
                    wcObj.transform.SetParent(root.transform, false);
                    wcObj.transform.localPosition = new Vector3(x, PVVTConfig.WheelMountY, z);

                    var wc = wcObj.AddComponent<WheelCollider>();
                    ConfigureWheelCollider(wc);
                    wheelColliders[idx] = wc;

                    var visObj = CreateWheelVisual(wheelName + "_Visual", root.transform, tireMat, rimMat);
                    wheelVisuals[idx] = visObj.transform;
                    idx++;
                }
            }

            return new BuildResult
            {
                Root = root,
                Rigidbody = rb,
                WheelColliders = wheelColliders,
                WheelVisuals = wheelVisuals,
                SteeringWheelPivot = steeringWheelPivot,
                DriverCameraAnchor = driverAnchor,
                ExteriorCameraAnchor = exteriorAnchor
            };
        }

        private static void ConfigureWheelCollider(WheelCollider wc)
        {
            wc.mass = 120f;
            wc.radius = PVVTConfig.WheelRadius;
            wc.wheelDampingRate = 1.2f;
            wc.suspensionDistance = PVVTConfig.SuspensionDistance;
            wc.forceAppPointDistance = 0.1f;

            var spring = new JointSpring
            {
                spring = PVVTConfig.SuspensionSpring,
                damper = PVVTConfig.SuspensionDamper,
                targetPosition = PVVTConfig.SuspensionTargetPosition
            };
            wc.suspensionSpring = spring;

            var forward = new WheelFrictionCurve
            {
                extremumSlip = 0.35f,
                extremumValue = 1.15f,
                asymptoteSlip = 0.85f,
                asymptoteValue = 0.90f,
                stiffness = 1.45f
            };
            wc.forwardFriction = forward;

            var sideways = new WheelFrictionCurve
            {
                extremumSlip = 0.25f,
                extremumValue = 1.20f,
                asymptoteSlip = 0.65f,
                asymptoteValue = 0.95f,
                stiffness = 1.55f
            };
            wc.sidewaysFriction = sideways;
        }

        private static GameObject CreateWheelVisual(string name, Transform parent, Material tireMat, Material rimMat)
        {
            var wheelRoot = new GameObject(name);
            wheelRoot.transform.SetParent(parent, false);

            CreateVisualCylinder("Tire", wheelRoot.transform,
                Vector3.zero, Quaternion.Euler(0f, 0f, 90f),
                new Vector3(PVVTConfig.WheelRadius * 2f, PVVTConfig.WheelWidth * 0.5f, PVVTConfig.WheelRadius * 2f),
                tireMat);

            CreateVisualCylinder("Rim", wheelRoot.transform,
                Vector3.zero, Quaternion.Euler(0f, 0f, 90f),
                new Vector3(PVVTConfig.WheelRadius * 1.15f, PVVTConfig.WheelWidth * 0.54f, PVVTConfig.WheelRadius * 1.15f),
                rimMat);

            return wheelRoot;
        }

        private static GameObject CreateVisualBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;

            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }

            var r = go.GetComponent<MeshRenderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static void CreateVisualCylinder(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;

            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);

            var r = go.GetComponent<MeshRenderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private static Material CreateTransparentGlassMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var mat = new Material(shader) { name = "ArmoredWindshieldGlass" };
            Color tint = new Color(0.55f, 0.72f, 0.78f, 0.22f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }
    }
}
