using UnityEngine;
using UnityEngine.Rendering;
using PVVT.Core;
using PVVT.Environment;

namespace PVVT.Vehicle
{
    /// <summary>
    /// Procedurally builds a high-detail 6x6 tactical armored vehicle (LAV/Stryker-style):
    /// - V-hull lower belly, sloped glacis, radiator grille, tow shackles, wheel-arch fenders
    /// - Roof tactical turret with commander cupola, optics & coaxial barrel, dual whip antennas
    /// - Side mirrors, armored exhaust pipe, visible axles/coilovers, multi-piece off-road wheels
    /// - Detailed cabin interior with 3D gear shifter, steering column, wipers, and 5 camera anchors
    /// </summary>
    public static class VehicleBuilder
    {
        public sealed class BuildResult
        {
            public GameObject Root;
            public Rigidbody Rigidbody;
            public WheelCollider[] WheelColliders;
            public Transform[] WheelVisuals;
            public Transform[] SuspensionStruts;
            public Vector3[] SuspensionTopMountsLocal;
            public Transform SteeringWheelPivot;
            public Transform GearShifterPivot;

            // 5 Camera Anchors
            public Transform DriverCameraAnchor;
            public Transform HoodCameraAnchor;
            public Transform ChaseCameraAnchor;
            public Transform SideWheelCameraAnchor;
            public Transform AerialCameraAnchor;

            // Lights & emissives
            public Light[] Headlights;
            public MeshRenderer[] HeadlightLenses;
            public Light BrakeLightSource;
            public MeshRenderer[] BrakeLenses;
            public Light ReverseLightSource;
            public MeshRenderer[] ReverseLenses;
            public MeshRenderer[] LeftSignalLenses;
            public MeshRenderer[] RightSignalLenses;

            // Wipers & Particles
            public Transform WiperLeftPivot;
            public Transform WiperRightPivot;
            public ParticleSystem RainParticles;
            public ParticleSystem WheelSprayParticles;
            public ParticleSystem ExhaustParticles;

            // Reverse PIP Camera
            public UnityEngine.Camera ReverseCamera;
            public RenderTexture ReverseRenderTexture;
        }

        public static BuildResult Build()
        {
            var root = new GameObject("PVVT_ArmoredVehicle");
            root.transform.position = new Vector3(0f, 1.08f, 0f);
            root.transform.rotation = Quaternion.identity;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = PVVTConfig.VehicleMassKg;
            rb.linearDamping = 0.04f;
            rb.angularDamping = 0.35f;
            rb.centerOfMass = PVVTConfig.CenterOfMassOffset;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // Real-time Reflection Probe for metallic armor & glass reflections
            var probeGo = new GameObject("VehicleReflectionProbe");
            probeGo.transform.SetParent(root.transform, false);
            probeGo.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.EveryFrame;
            probe.resolution = 128;
            probe.size = new Vector3(32f, 18f, 32f);

            // PBR Materials
            Material armorMat = ProceduralPBRTextures.CreatePbrMaterial(
                "ArmorOlivePBR", new Color(0.21f, 0.25f, 0.18f), new Color(0.15f, 0.19f, 0.13f),
                0.58f, 0.50f, 0.65f, 128, 5f, isArmorPlate: true);
            Material darkArmorMat = ProceduralPBRTextures.CreatePbrMaterial(
                "DarkArmorPBR", new Color(0.12f, 0.13f, 0.13f), new Color(0.08f, 0.09f, 0.09f),
                0.72f, 0.58f, 0.50f, 128, 6f, isArmorPlate: true);
            Material steelMat = ProceduralPBRTextures.CreatePbrMaterial(
                "BareSteelPBR", new Color(0.32f, 0.34f, 0.36f), new Color(0.22f, 0.24f, 0.26f),
                0.90f, 0.72f, 0.35f, 64, 8f);
            Material tireMat = ProceduralPBRTextures.CreatePbrMaterial(
                "TirePBR", new Color(0.07f, 0.07f, 0.08f), new Color(0.03f, 0.03f, 0.04f),
                0.0f, 0.24f, 1.45f, 128, 18f);
            Material rimMat = ProceduralPBRTextures.CreatePbrMaterial(
                "RimPBR", new Color(0.26f, 0.29f, 0.21f), new Color(0.18f, 0.20f, 0.15f),
                0.78f, 0.62f, 0.4f, 64, 4f);
            Material cabinMat = EnvironmentBuilder.CreateUrpLitMaterial("CabinInteriorMat", new Color(0.10f, 0.11f, 0.12f), 0.28f, 0.35f);
            Material glassMat = CreateTransparentGlassMaterial();
            Material mirrorMat = EnvironmentBuilder.CreateUrpLitMaterial("MirrorChromeMat", new Color(0.82f, 0.86f, 0.88f), 0.98f, 0.96f);

            // --- CHASSIS & ARMOR HULL ---
            // V-hull lower belly
            CreateVisualBox("LowerBelly", root.transform,
                new Vector3(0f, 0.02f, 0f), new Vector3(1.55f, 0.38f, 5.75f), darkArmorMat, true);

            // Main armored hull
            CreateVisualBox("HullBody", root.transform,
                new Vector3(0f, 0.52f, -0.05f),
                new Vector3(PVVTConfig.ChassisWidth - 0.32f, 0.92f, PVVTConfig.ChassisLength - 0.2f),
                armorMat, true);

            // Sloped upper glacis & nose cone
            CreateVisualBox("FrontGlacisUpper", root.transform,
                new Vector3(0f, 0.72f, 2.38f),
                new Vector3(PVVTConfig.ChassisWidth - 0.42f, 0.42f, 1.55f),
                armorMat, false).transform.localRotation = Quaternion.Euler(15f, 0f, 0f);

            CreateVisualBox("FrontNoseLower", root.transform,
                new Vector3(0f, 0.32f, 2.95f),
                new Vector3(PVVTConfig.ChassisWidth - 0.36f, 0.44f, 0.58f),
                darkArmorMat, true).transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);

            // Armored Radiator Grille & Louvers
            for (int g = 0; g < 5; g++)
            {
                CreateVisualBox($"GrilleSlat_{g}", root.transform,
                    new Vector3(0f, 0.44f + g * 0.07f, 3.12f),
                    new Vector3(1.15f, 0.03f, 0.08f), steelMat, false);
            }

            // Heavy front bumper + tow shackles
            CreateVisualBox("FrontBumper", root.transform,
                new Vector3(0f, 0.16f, 3.16f),
                new Vector3(PVVTConfig.ChassisWidth - 0.16f, 0.26f, 0.26f),
                darkArmorMat, true);
            CreateVisualBox("TowHook_L", root.transform, new Vector3(-0.75f, 0.16f, 3.31f), new Vector3(0.10f, 0.12f, 0.14f), steelMat, false);
            CreateVisualBox("TowHook_R", root.transform, new Vector3(0.75f, 0.16f, 3.31f), new Vector3(0.10f, 0.12f, 0.14f), steelMat, false);

            // Sloped side armor sponsons & fenders
            CreateVisualBox("SideArmor_L", root.transform, new Vector3(-1.24f, 0.62f, -0.05f), new Vector3(0.24f, 0.58f, 5.75f), armorMat, false);
            CreateVisualBox("SideArmor_R", root.transform, new Vector3(1.24f, 0.62f, -0.05f), new Vector3(0.24f, 0.58f, 5.75f), armorMat, false);
            CreateVisualBox("SideSkirt_L", root.transform, new Vector3(-1.32f, 0.38f, -0.05f), new Vector3(0.08f, 0.34f, 5.60f), darkArmorMat, false);
            CreateVisualBox("SideSkirt_R", root.transform, new Vector3(1.32f, 0.38f, -0.05f), new Vector3(0.08f, 0.34f, 5.60f), darkArmorMat, false);

            // Rear troop/engine compartment & rear ramp door
            CreateVisualBox("RearDeck", root.transform,
                new Vector3(0f, 1.24f, -1.25f),
                new Vector3(PVVTConfig.ChassisWidth - 0.38f, 0.64f, 3.35f),
                armorMat, true);
            CreateVisualBox("RearRampDoor", root.transform,
                new Vector3(0f, 0.85f, -2.98f),
                new Vector3(1.55f, 1.15f, 0.12f),
                darkArmorMat, false);

            // Roof Tactical Turret & Commander Cupola (visual realism)
            var turret = new GameObject("RoofTurret").transform;
            turret.SetParent(root.transform, false);
            turret.localPosition = new Vector3(0f, 1.58f, -1.05f);
            CreateVisualCylinder("TurretRing", turret, new Vector3(0f, 0.05f, 0f), Quaternion.identity, new Vector3(1.35f, 0.08f, 1.35f), darkArmorMat);
            CreateVisualBox("TurretBody", turret, new Vector3(0f, 0.26f, -0.05f), new Vector3(1.05f, 0.38f, 1.18f), armorMat, false);
            CreateVisualCylinder("Cupola", turret, new Vector3(-0.22f, 0.48f, -0.15f), Quaternion.identity, new Vector3(0.48f, 0.09f, 0.48f), darkArmorMat);
            CreateVisualBox("OpticsSight", turret, new Vector3(0.28f, 0.44f, 0.35f), new Vector3(0.24f, 0.18f, 0.28f), steelMat, false);
            CreateVisualCylinder("MainBarrel", turret, new Vector3(0f, 0.28f, 1.25f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.08f, 0.95f, 0.08f), darkArmorMat);

            // Dual whip antennas on rear
            CreateVisualCylinder("Antenna_L", root.transform, new Vector3(-1.05f, 2.35f, -2.65f), Quaternion.Euler(-4f, 0f, 3f), new Vector3(0.025f, 1.1f, 0.025f), darkArmorMat);
            CreateVisualCylinder("Antenna_R", root.transform, new Vector3(1.05f, 2.35f, -2.65f), Quaternion.Euler(-4f, 0f, -3f), new Vector3(0.025f, 1.1f, 0.025f), darkArmorMat);

            // Side Exhaust Stack + Exhaust Particles
            CreateVisualCylinder("ExhaustPipe", root.transform, new Vector3(1.22f, 1.15f, -2.45f), Quaternion.Euler(-8f, 0f, 0f), new Vector3(0.11f, 0.42f, 0.11f), steelMat);
            var exhaustParticles = CreateExhaustParticles(root.transform, new Vector3(1.22f, 1.56f, -2.52f));

            // Visible Axle Housings
            for (int axle = 0; axle < PVVTConfig.AxleZPositions.Length; axle++)
            {
                float z = PVVTConfig.AxleZPositions[axle];
                CreateVisualCylinder($"AxleTube_{axle}", root.transform,
                    new Vector3(0f, PVVTConfig.WheelMountY - 0.10f, z), Quaternion.Euler(0f, 0f, 90f),
                    new Vector3(0.14f, PVVTConfig.TrackHalfWidth, 0.14f), darkArmorMat);
            }

            // --- CABIN STRUCTURE & DETAILED INTERIOR ---
            var cabin = new GameObject("CabinStructure");
            cabin.transform.SetParent(root.transform, false);

            CreateVisualBox("CabinRoof", cabin.transform,
                new Vector3(0f, 1.72f, 0.65f),
                new Vector3(PVVTConfig.ChassisWidth - 0.46f, 0.14f, 1.85f),
                armorMat, false);

            CreateVisualBox("Pillar_FrontLeft", cabin.transform,
                new Vector3(-0.96f, 1.32f, 1.48f), new Vector3(0.12f, 0.82f, 0.14f), cabinMat, false)
                .transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            CreateVisualBox("Pillar_FrontRight", cabin.transform,
                new Vector3(0.96f, 1.32f, 1.48f), new Vector3(0.12f, 0.82f, 0.14f), cabinMat, false)
                .transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            CreateVisualBox("Pillar_Center", cabin.transform,
                new Vector3(0f, 1.32f, 1.50f), new Vector3(0.08f, 0.80f, 0.10f), cabinMat, false)
                .transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            // Side Rearview Mirrors (live RenderTexture mirror cameras!)
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Texture");
            for (int side = -1; side <= 1; side += 2)
            {
                CreateVisualBox($"MirrorArm_{side}", cabin.transform, new Vector3(side * 1.18f, 1.36f, 1.42f), new Vector3(0.28f, 0.04f, 0.04f), darkArmorMat, false);
                CreateVisualBox($"MirrorHousing_{side}", cabin.transform, new Vector3(side * 1.32f, 1.32f, 1.40f), new Vector3(0.06f, 0.26f, 0.14f), darkArmorMat, false);

                var mirrorRt = new RenderTexture(192, 256, 16);
                var mirrorCamGo = new GameObject($"MirrorCam_{side}");
                mirrorCamGo.transform.SetParent(cabin.transform, false);
                mirrorCamGo.transform.localPosition = new Vector3(side * 1.34f, 1.32f, 1.36f);
                mirrorCamGo.transform.localRotation = Quaternion.Euler(3f, 180f + side * -7f, 0f);
                var mCam = mirrorCamGo.AddComponent<UnityEngine.Camera>();
                mCam.fieldOfView = 52f;
                mCam.nearClipPlane = 0.25f;
                mCam.farClipPlane = 140f;
                mCam.targetTexture = mirrorRt;

                Material liveMirrorMat = mirrorMat;
                if (unlitShader != null)
                {
                    liveMirrorMat = new Material(unlitShader) { name = $"LiveMirrorMat_{side}" };
                    liveMirrorMat.mainTexture = mirrorRt;
                    if (liveMirrorMat.HasProperty("_BaseMap")) liveMirrorMat.SetTexture("_BaseMap", mirrorRt);
                    // Mirror horizontally
                    liveMirrorMat.mainTextureScale = new Vector2(-1f, 1f);
                    liveMirrorMat.mainTextureOffset = new Vector2(1f, 0f);
                }

                var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
                glass.name = $"MirrorGlass_{side}";
                glass.transform.SetParent(cabin.transform, false);
                glass.transform.localPosition = new Vector3(side * 1.32f, 1.32f, 1.325f);
                glass.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                glass.transform.localScale = new Vector3(0.12f, 0.22f, 1f);
                glass.GetComponent<MeshRenderer>().sharedMaterial = liveMirrorMat;
                Object.Destroy(glass.GetComponent<Collider>());
            }

            // Windshield Glass + Animated 3D Wipers
            CreateVisualBox("WindshieldGlass", cabin.transform,
                new Vector3(0f, 1.32f, 1.50f), new Vector3(1.80f, 0.66f, 0.03f), glassMat, false)
                .transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            var wiperLeftPivot = CreateWiper("WiperLeft", cabin.transform, new Vector3(-0.78f, 1.02f, 1.56f), darkArmorMat);
            var wiperRightPivot = CreateWiper("WiperRight", cabin.transform, new Vector3(0.10f, 1.02f, 1.56f), darkArmorMat);

            // Physical dashboard cowl & center console + 3D Gear Shifter
            CreateVisualBox("CabinDashboardCowl", cabin.transform,
                new Vector3(0f, 0.96f, 1.32f), new Vector3(1.88f, 0.28f, 0.46f), cabinMat, false);
            CreateVisualBox("CenterConsole", cabin.transform,
                new Vector3(0.0f, 0.72f, 0.95f), new Vector3(0.32f, 0.34f, 0.85f), darkArmorMat, false);

            var shifterPivot = new GameObject("GearShifterPivot").transform;
            shifterPivot.SetParent(cabin.transform, false);
            shifterPivot.localPosition = new Vector3(0.02f, 0.88f, 0.92f);
            CreateVisualCylinder("ShifterRod", shifterPivot, new Vector3(0f, 0.12f, 0f), Quaternion.identity, new Vector3(0.025f, 0.12f, 0.025f), steelMat);
            CreateVisualBox("ShifterKnob", shifterPivot, new Vector3(0f, 0.25f, 0f), new Vector3(0.055f, 0.055f, 0.065f), darkArmorMat, false);

            // 3D Steering wheel assembly
            var steeringColumn = new GameObject("SteeringColumn");
            steeringColumn.transform.SetParent(cabin.transform, false);
            steeringColumn.transform.localPosition = new Vector3(-0.45f, 1.03f, 1.06f);
            steeringColumn.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);

            CreateVisualCylinder("ColumnShaft", steeringColumn.transform,
                new Vector3(0f, 0f, -0.14f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.06f, 0.16f, 0.06f), darkArmorMat);

            var steeringWheelPivot = new GameObject("SteeringWheelPivot").transform;
            steeringWheelPivot.SetParent(steeringColumn.transform, false);

            CreateVisualCylinder("SteeringHub", steeringWheelPivot,
                Vector3.zero, Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.11f, 0.03f, 0.11f), darkArmorMat);
            CreateVisualBox("Spoke_Horiz", steeringWheelPivot, Vector3.zero, new Vector3(0.36f, 0.035f, 0.025f), darkArmorMat, false);
            CreateVisualBox("Spoke_Down", steeringWheelPivot, new Vector3(0f, -0.09f, 0f), new Vector3(0.035f, 0.18f, 0.025f), darkArmorMat, false);

            for (int i = 0; i < 16; i++)
            {
                float angleRad = (i / 16f) * Mathf.PI * 2f;
                Vector3 segPos = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0f) * 0.19f;
                var seg = CreateVisualBox($"RimSeg_{i}", steeringWheelPivot,
                    segPos, new Vector3(0.085f, 0.032f, 0.032f), tireMat, false);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, angleRad * Mathf.Rad2Deg + 90f);
            }

            // --- 5 CAMERA ANCHORS ---
            var driverAnchor = CreateAnchor("DriverCameraAnchor", cabin.transform, new Vector3(-0.45f, 1.38f, 0.62f), Quaternion.Euler(4f, 0f, 0f));
            var hoodAnchor = CreateAnchor("HoodCameraAnchor", root.transform, new Vector3(0f, 1.35f, 2.25f), Quaternion.Euler(4f, 0f, 0f));
            var chaseAnchor = CreateAnchor("ChaseCameraAnchor", root.transform, new Vector3(0f, 3.2f, -8.2f), Quaternion.Euler(11f, 0f, 0f));
            var sideAnchor = CreateAnchor("SideWheelCameraAnchor", root.transform, new Vector3(4.9f, 1.35f, -0.8f), Quaternion.Euler(8f, -76f, 0f));
            var aerialAnchor = CreateAnchor("AerialCameraAnchor", root.transform, new Vector3(0f, 11.5f, -11.5f), Quaternion.Euler(42f, 0f, 0f));

            // Reverse PIP Camera
            var revCamGo = new GameObject("ReverseCamera");
            revCamGo.transform.SetParent(root.transform, false);
            revCamGo.transform.localPosition = new Vector3(0f, 1.48f, -3.05f);
            revCamGo.transform.localRotation = Quaternion.Euler(14f, 180f, 0f);
            var revCam = revCamGo.AddComponent<UnityEngine.Camera>();
            revCam.fieldOfView = 75f;
            revCam.nearClipPlane = 0.1f;
            revCam.farClipPlane = 120f;
            var revRT = new RenderTexture(320, 180, 16);
            revCam.targetTexture = revRT;
            revCam.enabled = false;

            // Headlights
            var headlights = new Light[2];
            var headlightLenses = new MeshRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.86f : 0.86f;
                CreateVisualBox($"HeadlightBezel_{i}", root.transform, new Vector3(x, 0.56f, 3.12f), new Vector3(0.30f, 0.18f, 0.06f), darkArmorMat, false);
                var lens = CreateVisualBox($"HeadlightLens_{i}", root.transform,
                    new Vector3(x, 0.56f, 3.15f), new Vector3(0.24f, 0.13f, 0.04f),
                    EnvironmentBuilder.CreateUrpLitMaterial($"HeadlightOff_{i}", new Color(0.75f, 0.75f, 0.70f), 0.92f, 0.2f), false);
                headlightLenses[i] = lens.GetComponent<MeshRenderer>();

                var lightGo = new GameObject($"HeadlightSpot_{i}");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(x, 0.58f, 3.20f);
                lightGo.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
                var spot = lightGo.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.range = 120f;
                spot.spotAngle = 58f;
                spot.intensity = 52f;
                spot.color = new Color(1.0f, 0.96f, 0.86f);
                spot.shadows = LightShadows.Soft;
                spot.enabled = false;
                headlights[i] = spot;
            }

            // Rear Brake & Reverse Lights & Turn Signals
            var brakeLenses = new MeshRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.92f : 0.92f;
                brakeLenses[i] = CreateVisualBox($"BrakeLens_{i}", root.transform,
                    new Vector3(x, 0.68f, -3.08f), new Vector3(0.26f, 0.14f, 0.06f),
                    EnvironmentBuilder.CreateUrpLitMaterial($"BrakeOff_{i}", new Color(0.35f, 0.04f, 0.04f), 0.8f, 0.1f), false).GetComponent<MeshRenderer>();
            }
            var brakePoint = CreatePointLight("RearBrakePointLight", root.transform, new Vector3(0f, 0.68f, -3.35f), Color.red, 8f, 6f);

            var reverseLenses = new MeshRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.60f : 0.60f;
                reverseLenses[i] = CreateVisualBox($"ReverseLens_{i}", root.transform,
                    new Vector3(x, 0.68f, -3.08f), new Vector3(0.20f, 0.12f, 0.06f),
                    EnvironmentBuilder.CreateUrpLitMaterial($"ReverseOff_{i}", new Color(0.55f, 0.55f, 0.55f), 0.8f, 0.1f), false).GetComponent<MeshRenderer>();
            }
            var revPoint = CreatePointLight("RearReversePointLight", root.transform, new Vector3(0f, 0.68f, -3.35f), new Color(0.95f, 0.98f, 1f), 10f, 8f);

            var leftSignals = new MeshRenderer[2];
            var rightSignals = new MeshRenderer[2];
            leftSignals[0] = CreateVisualBox("Signal_FL", root.transform, new Vector3(-1.12f, 0.56f, 3.13f), new Vector3(0.14f, 0.12f, 0.06f),
                EnvironmentBuilder.CreateUrpLitMaterial("SigFL", new Color(0.42f, 0.22f, 0.02f), 0.8f, 0.1f), false).GetComponent<MeshRenderer>();
            leftSignals[1] = CreateVisualBox("Signal_RL", root.transform, new Vector3(-1.14f, 0.68f, -3.08f), new Vector3(0.14f, 0.14f, 0.06f),
                EnvironmentBuilder.CreateUrpLitMaterial("SigRL", new Color(0.42f, 0.22f, 0.02f), 0.8f, 0.1f), false).GetComponent<MeshRenderer>();
            rightSignals[0] = CreateVisualBox("Signal_FR", root.transform, new Vector3(1.12f, 0.56f, 3.13f), new Vector3(0.14f, 0.12f, 0.06f),
                EnvironmentBuilder.CreateUrpLitMaterial("SigFR", new Color(0.42f, 0.22f, 0.02f), 0.8f, 0.1f), false).GetComponent<MeshRenderer>();
            rightSignals[1] = CreateVisualBox("Signal_RR", root.transform, new Vector3(1.14f, 0.68f, -3.08f), new Vector3(0.14f, 0.14f, 0.06f),
                EnvironmentBuilder.CreateUrpLitMaterial("SigRR", new Color(0.42f, 0.22f, 0.02f), 0.8f, 0.1f), false).GetComponent<MeshRenderer>();

            var rainParticles = CreateRainParticles(root.transform);
            var sprayParticles = CreateWheelSprayParticles(root.transform);

            // 6x6 WheelColliders, Multi-part Wheel Visuals & Articulated Suspension Struts
            var wheelColliders = new WheelCollider[6];
            var wheelVisuals = new Transform[6];
            var suspensionStruts = new Transform[6];
            var suspensionTopMounts = new Vector3[6];
            int idx = 0;
            for (int axle = 0; axle < PVVTConfig.AxleZPositions.Length; axle++)
            {
                float z = PVVTConfig.AxleZPositions[axle];
                for (int side = 0; side < 2; side++)
                {
                    float s = side == 0 ? -1f : 1f;
                    float x = s * PVVTConfig.TrackHalfWidth;
                    string wheelName = $"Wheel_Axle{axle}_{(side == 0 ? "L" : "R")}";

                    var wcObj = new GameObject(wheelName + "_Collider");
                    wcObj.transform.SetParent(root.transform, false);
                    wcObj.transform.localPosition = new Vector3(x, PVVTConfig.WheelMountY, z);

                    var wc = wcObj.AddComponent<WheelCollider>();
                    ConfigureWheelCollider(wc);
                    wheelColliders[idx] = wc;

                    var visObj = CreateDetailedWheelVisual(wheelName + "_Visual", root.transform, tireMat, rimMat, steelMat, s);
                    wheelVisuals[idx] = visObj.transform;

                    suspensionTopMounts[idx] = new Vector3(s * 0.84f, 0.22f, z);
                    var strutGo = CreateVisualCylinder($"SuspensionStrut_{idx}", root.transform,
                        suspensionTopMounts[idx], Quaternion.identity, new Vector3(0.11f, 0.35f, 0.11f), steelMat);
                    suspensionStruts[idx] = strutGo.transform;

                    idx++;
                }
            }

            return new BuildResult
            {
                Root = root,
                Rigidbody = rb,
                WheelColliders = wheelColliders,
                WheelVisuals = wheelVisuals,
                SuspensionStruts = suspensionStruts,
                SuspensionTopMountsLocal = suspensionTopMounts,
                SteeringWheelPivot = steeringWheelPivot,
                GearShifterPivot = shifterPivot,
                DriverCameraAnchor = driverAnchor,
                HoodCameraAnchor = hoodAnchor,
                ChaseCameraAnchor = chaseAnchor,
                SideWheelCameraAnchor = sideAnchor,
                AerialCameraAnchor = aerialAnchor,
                Headlights = headlights,
                HeadlightLenses = headlightLenses,
                BrakeLightSource = brakePoint,
                BrakeLenses = brakeLenses,
                ReverseLightSource = revPoint,
                ReverseLenses = reverseLenses,
                LeftSignalLenses = leftSignals,
                RightSignalLenses = rightSignals,
                WiperLeftPivot = wiperLeftPivot,
                WiperRightPivot = wiperRightPivot,
                RainParticles = rainParticles,
                WheelSprayParticles = sprayParticles,
                ExhaustParticles = exhaustParticles,
                ReverseCamera = revCam,
                ReverseRenderTexture = revRT
            };
        }

        private static Transform CreateAnchor(string name, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = localRot;
            return t;
        }

        private static Light CreatePointLight(string name, Transform parent, Vector3 pos, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = color;
            l.enabled = false;
            return l;
        }

        private static Transform CreateWiper(string name, Transform parent, Vector3 localPos, Material mat)
        {
            var pivot = new GameObject(name + "_Pivot").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPos;
            pivot.localRotation = Quaternion.Euler(-16f, 0f, -65f);

            CreateVisualBox("Arm", pivot, new Vector3(0f, 0.22f, 0f), new Vector3(0.022f, 0.44f, 0.018f), mat, false);
            CreateVisualBox("Blade", pivot, new Vector3(0f, 0.36f, -0.01f), new Vector3(0.032f, 0.28f, 0.024f), mat, false);
            return pivot;
        }

        private static ParticleSystem CreateExhaustParticles(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("ExhaustSmoke");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.4f;
            main.startSpeed = 1.8f;
            main.startSize = 0.28f;
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.22f, 0.22f, 0.24f, 0.28f);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.05f;
            shape.rotation = new Vector3(-75f, 0f, 0f);

            var em = ps.emission;
            em.rateOverTime = 0f;

            go.GetComponent<ParticleSystemRenderer>().material = CreateParticleMaterial(new Color(0.24f, 0.24f, 0.26f, 0.30f));
            return ps;
        }

        private static ParticleSystem CreateRainParticles(Transform parent)
        {
            var go = new GameObject("RainParticles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 7.5f, 5f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.9f;
            main.startSpeed = 16f;
            main.startSize = 0.05f;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.75f, 0.82f, 0.90f, 0.45f);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(14f, 0.5f, 18f);
            shape.rotation = new Vector3(95f, 0f, 0f);

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            go.GetComponent<ParticleSystemRenderer>().material = CreateParticleMaterial(new Color(0.75f, 0.85f, 0.95f, 0.5f));
            return ps;
        }

        private static ParticleSystem CreateWheelSprayParticles(Transform parent)
        {
            var go = new GameObject("WheelSprayParticles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, -0.3f, -2.1f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 3.2f;
            main.startSize = 0.75f;
            main.maxParticles = 250;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.45f, 0.36f, 0.25f, 0.45f);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.5f, 0.2f, 1.2f);

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            go.GetComponent<ParticleSystemRenderer>().material = CreateParticleMaterial(new Color(0.48f, 0.38f, 0.26f, 0.42f));
            return ps;
        }

        private static Material CreateParticleMaterial(Color color)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            return m;
        }

        private static void ConfigureWheelCollider(WheelCollider wc)
        {
            wc.mass = 120f;
            wc.radius = PVVTConfig.WheelRadius;
            wc.wheelDampingRate = 0.45f;
            wc.suspensionDistance = PVVTConfig.SuspensionDistance;
            wc.forceAppPointDistance = 0.1f;

            wc.suspensionSpring = new JointSpring
            {
                spring = PVVTConfig.SuspensionSpring,
                damper = PVVTConfig.SuspensionDamper,
                targetPosition = PVVTConfig.SuspensionTargetPosition
            };

            wc.forwardFriction = new WheelFrictionCurve
            {
                extremumSlip = 0.35f,
                extremumValue = 1.15f,
                asymptoteSlip = 0.85f,
                asymptoteValue = 0.90f,
                stiffness = 1.45f
            };

            wc.sidewaysFriction = new WheelFrictionCurve
            {
                extremumSlip = 0.25f,
                extremumValue = 1.20f,
                asymptoteSlip = 0.65f,
                asymptoteValue = 0.95f,
                stiffness = 1.55f
            };
        }

        private static GameObject CreateDetailedWheelVisual(
            string name, Transform parent, Material tireMat, Material rimMat, Material steelMat, float sideSign)
        {
            var wheelRoot = new GameObject(name);
            wheelRoot.transform.SetParent(parent, false);

            CreateVisualCylinder("Tire", wheelRoot.transform,
                Vector3.zero, Quaternion.Euler(0f, 0f, 90f),
                new Vector3(PVVTConfig.WheelRadius * 2f, PVVTConfig.WheelWidth * 0.5f, PVVTConfig.WheelRadius * 2f),
                tireMat);

            CreateVisualCylinder("Rim", wheelRoot.transform,
                Vector3.zero, Quaternion.Euler(0f, 0f, 90f),
                new Vector3(PVVTConfig.WheelRadius * 1.18f, PVVTConfig.WheelWidth * 0.53f, PVVTConfig.WheelRadius * 1.18f),
                rimMat);

            CreateVisualCylinder("HubCap", wheelRoot.transform,
                new Vector3(sideSign * (PVVTConfig.WheelWidth * 0.45f), 0f, 0f), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.26f, 0.08f, 0.26f), steelMat);

            // 6 lug bolts so wheel rotation is super crisp visually
            for (int b = 0; b < 6; b++)
            {
                float a = (b / 6f) * Mathf.PI * 2f;
                Vector3 bPos = new Vector3(sideSign * (PVVTConfig.WheelWidth * 0.51f), Mathf.Sin(a) * 0.19f, Mathf.Cos(a) * 0.19f);
                CreateVisualBox($"Bolt_{b}", wheelRoot.transform, bPos, new Vector3(0.05f, 0.045f, 0.045f), steelMat, false);
            }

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

        private static GameObject CreateVisualCylinder(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat)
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
            return go;
        }

        private static Material CreateTransparentGlassMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var mat = new Material(shader) { name = "ArmoredWindshieldGlass" };
            Color tint = new Color(0.55f, 0.72f, 0.78f, 0.22f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.94f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.25f);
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
