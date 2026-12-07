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
            public Transform IgnitionKeyPivot;
            public Transform ParkingBrakePivot;
            public Transform TurnSignalStalkPivot;
            public Transform BrakePedalPivot;
            public Transform AccelPedalPivot;

            // 3D Instrument Cluster Needles & Warning LEDs
            public Transform TachNeedlePivot;
            public Transform SpeedNeedlePivot;
            public Transform FuelNeedlePivot;
            public Transform TempNeedlePivot;
            public MeshRenderer LedLeftTurn;
            public MeshRenderer LedRightTurn;
            public MeshRenderer LedBattery;
            public MeshRenderer LedOil;
            public MeshRenderer LedParkingBrake;
            public MeshRenderer LedHeadlights;
            public MeshRenderer LedFault;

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
            public Light CabinDomeLight;
            public MeshRenderer CabinDomeLens;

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
            Material cabinMat = EnvironmentBuilder.CreateUrpLitMaterial("CabinInteriorMat", new Color(0.18f, 0.19f, 0.21f), 0.25f, 0.35f);
            Material glassMat = CreateTransparentGlassMaterial();
            Material mirrorMat = EnvironmentBuilder.CreateUrpLitMaterial("MirrorChromeMat", new Color(0.82f, 0.86f, 0.88f), 0.98f, 0.96f);

            // --- CHASSIS & ARMOR HULL ---
            // V-hull lower belly
            CreateVisualBox("LowerBelly", root.transform,
                new Vector3(0f, 0.02f, 0f), new Vector3(1.55f, 0.38f, 5.75f), darkArmorMat, true);

            // Main armored hull (split around cabin cavity so interior floor & pedals are never buried)
            CreateVisualBox("HullRearSection", root.transform,
                new Vector3(0f, 0.52f, -1.46f),
                new Vector3(PVVTConfig.ChassisWidth - 0.32f, 0.92f, 2.96f),
                armorMat, true);
            CreateVisualBox("HullFrontSection", root.transform,
                new Vector3(0f, 0.52f, 2.26f),
                new Vector3(PVVTConfig.ChassisWidth - 0.32f, 0.92f, 1.44f),
                armorMat, true);
            CreateVisualBox("CabinFloor", root.transform,
                new Vector3(0f, 0.44f, 0.78f),
                new Vector3(2.12f, 0.16f, 1.52f),
                darkArmorMat, true);
            CreateVisualBox("CabinSideSill_L", root.transform,
                new Vector3(-1.03f, 0.76f, 0.78f),
                new Vector3(0.16f, 0.48f, 1.52f),
                armorMat, true);
            CreateVisualBox("CabinSideSill_R", root.transform,
                new Vector3(1.03f, 0.76f, 0.78f),
                new Vector3(0.16f, 0.48f, 1.52f),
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

            // Rear troop/engine compartment & rear ramp door (kept cleanly behind CabinRearBulkhead at Z=0.04)
            CreateVisualBox("RearDeck", root.transform,
                new Vector3(0f, 1.24f, -1.46f),
                new Vector3(PVVTConfig.ChassisWidth - 0.38f, 0.64f, 2.94f),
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
                var housing = CreateVisualBox($"MirrorHousing_{side}", cabin.transform, new Vector3(side * 1.32f, 1.32f, 1.40f), new Vector3(0.16f, 0.26f, 0.06f), darkArmorMat, false);
                housing.transform.localRotation = Quaternion.Euler(0f, side * 18f, 0f);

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
                glass.transform.SetParent(housing.transform, false);
                glass.transform.localPosition = new Vector3(0f, 0f, -0.55f);
                glass.transform.localRotation = Quaternion.identity;
                glass.transform.localScale = new Vector3(0.75f, 0.85f, 1f);
                glass.GetComponent<MeshRenderer>().sharedMaterial = liveMirrorMat;
                Object.Destroy(glass.GetComponent<Collider>());
            }

            // Windshield Glass + Animated 3D Wipers
            CreateVisualBox("WindshieldGlass", cabin.transform,
                new Vector3(0f, 1.32f, 1.50f), new Vector3(1.80f, 0.66f, 0.03f), glassMat, false)
                .transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            var wiperLeftPivot = CreateWiper("WiperLeft", cabin.transform, new Vector3(-0.78f, 1.02f, 1.56f), darkArmorMat);
            var wiperRightPivot = CreateWiper("WiperRight", cabin.transform, new Vector3(0.10f, 1.02f, 1.56f), darkArmorMat);

            // Cabin bulkheads, interior door trim, A-pillar grab handles & sun visors
            CreateVisualBox("CabinRearBulkhead", cabin.transform,
                new Vector3(0f, 1.08f, 0.04f), new Vector3(2.04f, 1.12f, 0.10f), cabinMat, false);
            CreateVisualBox("CabinFirewall", cabin.transform,
                new Vector3(0f, 0.78f, 1.53f), new Vector3(2.04f, 0.52f, 0.08f), darkArmorMat, false);
            for (int side = -1; side <= 1; side += 2)
            {
                CreateVisualBox($"CabinDoorTrim_{side}", cabin.transform,
                    new Vector3(side * 0.94f, 0.88f, 0.78f), new Vector3(0.04f, 0.44f, 1.24f), cabinMat, false);
                CreateVisualBox($"CabinArmrest_{side}", cabin.transform,
                    new Vector3(side * 0.89f, 0.88f, 0.74f), new Vector3(0.07f, 0.05f, 0.48f), darkArmorMat, false);
                CreateVisualBox($"CabinDoorHandle_{side}", cabin.transform,
                    new Vector3(side * 0.91f, 0.98f, 1.02f), new Vector3(0.03f, 0.035f, 0.12f), steelMat, false);
                CreateVisualCylinder($"APillarGrabHandle_{side}", cabin.transform,
                    new Vector3(side * 0.86f, 1.32f, 1.39f), Quaternion.Euler(-16f, 0f, 0f),
                    new Vector3(0.022f, 0.15f, 0.022f), darkArmorMat);
                CreateVisualBox($"SunVisor_{side}", cabin.transform,
                    new Vector3(side * 0.46f, 1.61f, 1.34f), new Vector3(0.42f, 0.025f, 0.16f), cabinMat, false)
                    .transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            }

            // Upper Central Interior Rearview Mirror (live RenderTexture rear camera!)
            CreateVisualBox("InteriorMirrorStem", cabin.transform,
                new Vector3(0f, 1.62f, 1.30f), new Vector3(0.025f, 0.08f, 0.025f), darkArmorMat, false);
            var intMirrorHousing = CreateVisualBox("InteriorMirrorHousing", cabin.transform,
                new Vector3(0f, 1.56f, 1.26f), new Vector3(0.24f, 0.068f, 0.028f), darkArmorMat, false);
            intMirrorHousing.transform.localRotation = Quaternion.Euler(7f, -12f, 0f);

            var intMirrorRt = new RenderTexture(256, 96, 16);
            var intMirrorCamGo = new GameObject("InteriorRearMirrorCam");
            intMirrorCamGo.transform.SetParent(root.transform, false);
            intMirrorCamGo.transform.localPosition = new Vector3(0f, 1.88f, -2.85f);
            intMirrorCamGo.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);
            var intMirrorCam = intMirrorCamGo.AddComponent<UnityEngine.Camera>();
            intMirrorCam.fieldOfView = 72f;
            intMirrorCam.nearClipPlane = 0.25f;
            intMirrorCam.farClipPlane = 160f;
            intMirrorCam.targetTexture = intMirrorRt;

            Material intMirrorMat = mirrorMat;
            if (unlitShader != null)
            {
                intMirrorMat = new Material(unlitShader) { name = "LiveInteriorMirrorMat" };
                intMirrorMat.mainTexture = intMirrorRt;
                if (intMirrorMat.HasProperty("_BaseMap")) intMirrorMat.SetTexture("_BaseMap", intMirrorRt);
                intMirrorMat.mainTextureScale = new Vector2(-1f, 1f);
                intMirrorMat.mainTextureOffset = new Vector2(1f, 0f);
            }
            var intMirrorGlass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            intMirrorGlass.name = "InteriorMirrorGlass";
            intMirrorGlass.transform.SetParent(intMirrorHousing.transform, false);
            intMirrorGlass.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            intMirrorGlass.transform.localRotation = Quaternion.identity;
            intMirrorGlass.transform.localScale = new Vector3(0.92f, 0.84f, 1f);
            intMirrorGlass.GetComponent<MeshRenderer>().sharedMaterial = intMirrorMat;
            Object.Destroy(intMirrorGlass.GetComponent<Collider>());

            // Real 3D Dashboard (positioned cleanly forward at Z=1.22..1.50, clear of steering wheel)
            CreateVisualBox("DashMainBody", cabin.transform,
                new Vector3(0f, 0.95f, 1.36f), new Vector3(1.88f, 0.24f, 0.30f), cabinMat, false);
            CreateVisualBox("DashTopPad", cabin.transform,
                new Vector3(0f, 1.08f, 1.37f), new Vector3(1.86f, 0.04f, 0.28f), darkArmorMat, false);
            CreateVisualBox("DashCenterStack", cabin.transform,
                new Vector3(0.05f, 0.95f, 1.22f), new Vector3(0.48f, 0.22f, 0.08f), darkArmorMat, false);
            CreateVisualBox("CenterConsole", cabin.transform,
                new Vector3(0.0f, 0.68f, 0.85f), new Vector3(0.30f, 0.32f, 0.78f), darkArmorMat, false);

            // Air Vents (Driver Left, Center, Passenger Right)
            float[] ventXs = { -0.78f, -0.14f, 0.28f, 0.78f };
            for (int v = 0; v < ventXs.Length; v++)
            {
                CreateVisualBox($"AirVent_{v}", cabin.transform,
                    new Vector3(ventXs[v], 1.01f, 1.205f), new Vector3(0.11f, 0.055f, 0.02f), steelMat, false);
            }

            // 3D Instrument Cluster behind steering wheel (real dial textures, bezels, 3D needles & LEDs)
            Material mfdScreenMat = CreateTacticalMfdMaterial();
            Material seatMat = EnvironmentBuilder.CreateUrpLitMaterial("SeatFabricMat", new Color(0.16f, 0.17f, 0.15f), 0.05f, 0.2f);
            Material needleMat = EnvironmentBuilder.CreateUrpLitMaterial("GaugeNeedleMat", new Color(0.98f, 0.32f, 0.12f), 0.1f, 0.6f);
            needleMat.EnableKeyword("_EMISSION");
            needleMat.SetColor("_EmissionColor", new Color(0.95f, 0.25f, 0.08f));

            var clusterRoot = new GameObject("InstrumentCluster3D").transform;
            clusterRoot.SetParent(cabin.transform, false);
            clusterRoot.localPosition = new Vector3(-0.46f, 1.15f, 1.26f);
            clusterRoot.localRotation = Quaternion.Euler(10f, 0f, 0f);

            // Anti-glare binnacle hood & backplate
            CreateVisualBox("ClusterBackplate", clusterRoot, new Vector3(0f, 0f, 0.025f), new Vector3(0.46f, 0.16f, 0.03f), darkArmorMat, false);
            CreateVisualBox("ClusterHoodTop", clusterRoot, new Vector3(0f, 0.085f, -0.02f), new Vector3(0.48f, 0.02f, 0.11f), darkArmorMat, false);
            CreateVisualBox("ClusterHoodLeft", clusterRoot, new Vector3(-0.23f, 0.01f, -0.01f), new Vector3(0.02f, 0.15f, 0.09f), darkArmorMat, false);
            CreateVisualBox("ClusterHoodRight", clusterRoot, new Vector3(0.23f, 0.01f, -0.01f), new Vector3(0.02f, 0.15f, 0.09f), darkArmorMat, false);

            Transform tachNeedle = Create3DGauge("Tachometer3D", clusterRoot, new Vector3(-0.145f, 0.015f, 0.008f), 0.105f, 8, true, steelMat, needleMat);
            Transform speedNeedle = Create3DGauge("Speedometer3D", clusterRoot, new Vector3(-0.015f, 0.015f, 0.008f), 0.105f, 6, false, steelMat, needleMat);
            Transform fuelNeedle = Create3DGauge("FuelGauge3D", clusterRoot, new Vector3(0.105f, 0.020f, 0.008f), 0.070f, 4, false, steelMat, needleMat);
            Transform tempNeedle = Create3DGauge("TempGauge3D", clusterRoot, new Vector3(0.185f, 0.020f, 0.008f), 0.070f, 4, true, steelMat, needleMat);

            // 7 Warning / Status 3D LEDs below the dials
            MeshRenderer ledLeftTurn = CreateClusterLed("Led_LeftTurn", clusterRoot, new Vector3(-0.18f, -0.055f, 0.007f), new Color(0.06f, 0.25f, 0.08f));
            MeshRenderer ledBattery = CreateClusterLed("Led_Battery", clusterRoot, new Vector3(-0.12f, -0.055f, 0.007f), new Color(0.28f, 0.06f, 0.04f));
            MeshRenderer ledOil = CreateClusterLed("Led_Oil", clusterRoot, new Vector3(-0.06f, -0.055f, 0.007f), new Color(0.28f, 0.04f, 0.04f));
            MeshRenderer ledParking = CreateClusterLed("Led_Parking", clusterRoot, new Vector3(0.00f, -0.055f, 0.007f), new Color(0.28f, 0.05f, 0.05f));
            MeshRenderer ledLights = CreateClusterLed("Led_Headlights", clusterRoot, new Vector3(0.06f, -0.055f, 0.007f), new Color(0.05f, 0.16f, 0.30f));
            MeshRenderer ledFault = CreateClusterLed("Led_Fault", clusterRoot, new Vector3(0.12f, -0.055f, 0.007f), new Color(0.32f, 0.04f, 0.04f));
            MeshRenderer ledRightTurn = CreateClusterLed("Led_RightTurn", clusterRoot, new Vector3(0.18f, -0.055f, 0.007f), new Color(0.06f, 0.25f, 0.08f));

            // Tactical MFD screen (with bezel & physical buttons) & Radio/Switch Bank on center-right dashboard
            var mfdGroup = new GameObject("TacticalMfdUnit").transform;
            mfdGroup.SetParent(cabin.transform, false);
            mfdGroup.localPosition = new Vector3(0.06f, 1.07f, 1.22f);
            mfdGroup.localRotation = Quaternion.Euler(10f, -10f, 0f);
            CreateVisualBox("TacticalMfdBezel", mfdGroup, Vector3.zero, new Vector3(0.32f, 0.18f, 0.045f), darkArmorMat, false);
            CreateVisualBox("TacticalMfdScreen", mfdGroup, new Vector3(0f, 0.01f, -0.024f), new Vector3(0.27f, 0.13f, 0.006f), mfdScreenMat, false);
            for (int b = 0; b < 5; b++)
            {
                CreateVisualBox($"MfdButton_{b}", mfdGroup, new Vector3(-0.10f + b * 0.05f, -0.072f, -0.025f),
                    new Vector3(0.024f, 0.014f, 0.01f), steelMat, false);
            }

            var radioGroup = new GameObject("RadioSwitchBank").transform;
            radioGroup.SetParent(cabin.transform, false);
            radioGroup.localPosition = new Vector3(0.46f, 1.01f, 1.21f);
            radioGroup.localRotation = Quaternion.Euler(6f, -6f, 0f);
            CreateVisualBox("RadioFaceplate", radioGroup, Vector3.zero, new Vector3(0.28f, 0.13f, 0.05f), darkArmorMat, false);
            CreateVisualBox("RadioFreqDisplay", radioGroup, new Vector3(-0.04f, 0.03f, -0.026f), new Vector3(0.14f, 0.035f, 0.006f), mfdScreenMat, false);
            for (int k = 0; k < 3; k++)
            {
                CreateVisualCylinder($"RadioKnob_{k}", radioGroup, new Vector3(0.06f + k * 0.032f, 0.025f, -0.030f),
                    Quaternion.Euler(90f, 0f, 0f), new Vector3(0.022f, 0.012f, 0.022f), steelMat);
            }
            for (int sw = 0; sw < 4; sw++)
            {
                CreateVisualBox($"ToggleSwitch_{sw}", radioGroup, new Vector3(-0.09f + sw * 0.055f, -0.03f, -0.032f),
                    new Vector3(0.012f, 0.024f, 0.018f), steelMat, false);
            }

            // Passenger Glovebox & Grab Handle
            CreateVisualBox("GloveboxDoor", cabin.transform,
                new Vector3(0.60f, 0.90f, 1.205f), new Vector3(0.42f, 0.13f, 0.025f), darkArmorMat, false);
            CreateVisualCylinder("PassengerGrabHandle", cabin.transform,
                new Vector3(0.66f, 1.03f, 1.15f), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.026f, 0.20f, 0.026f), steelMat);

            // Ergonomic Driver & Co-driver Seats mounted cleanly on CabinFloor (Y=0.52) and clear of CabinRearBulkhead (Z=0.09)
            for (int s = -1; s <= 1; s += 2)
            {
                float sx = s * 0.46f;
                CreateVisualBox($"SeatPedestal_{s}", cabin.transform, new Vector3(sx, 0.60f, 0.52f), new Vector3(0.36f, 0.16f, 0.40f), darkArmorMat, false);
                CreateVisualBox($"SeatCushion_{s}", cabin.transform, new Vector3(sx, 0.72f, 0.54f), new Vector3(0.46f, 0.10f, 0.46f), seatMat, false);
                CreateVisualBox($"SeatBolsterL_{s}", cabin.transform, new Vector3(sx - 0.21f, 0.76f, 0.54f), new Vector3(0.06f, 0.08f, 0.44f), darkArmorMat, false);
                CreateVisualBox($"SeatBolsterR_{s}", cabin.transform, new Vector3(sx + 0.21f, 0.76f, 0.54f), new Vector3(0.06f, 0.08f, 0.44f), darkArmorMat, false);
                CreateVisualBox($"SeatBack_{s}", cabin.transform, new Vector3(sx, 1.04f, 0.32f), new Vector3(0.44f, 0.56f, 0.10f), seatMat, false)
                    .transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
                CreateVisualBox($"SeatHeadrest_{s}", cabin.transform, new Vector3(sx, 1.38f, 0.27f), new Vector3(0.24f, 0.17f, 0.09f), darkArmorMat, false);
            }

            // Footrest + Animated Brake & Accelerator Pedals on CabinFloor (Y=0.52)
            CreateVisualBox("DeadPedal_Footrest", cabin.transform, new Vector3(-0.66f, 0.57f, 1.36f), new Vector3(0.09f, 0.03f, 0.18f), darkArmorMat, false)
                .transform.localRotation = Quaternion.Euler(-34f, 0f, 0f);

            var brakePedalPivot = new GameObject("BrakePedalPivot").transform;
            brakePedalPivot.SetParent(cabin.transform, false);
            brakePedalPivot.localPosition = new Vector3(-0.49f, 0.72f, 1.42f);
            CreateVisualBox("BrakePedalArm", brakePedalPivot, new Vector3(0f, -0.08f, -0.04f), new Vector3(0.025f, 0.16f, 0.025f), steelMat, false)
                .transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            CreateVisualBox("BrakePedalPad", brakePedalPivot, new Vector3(0f, -0.15f, -0.07f), new Vector3(0.11f, 0.07f, 0.025f), darkArmorMat, false)
                .transform.localRotation = Quaternion.Euler(26f, 0f, 0f);

            var accelPedalPivot = new GameObject("AccelPedalPivot").transform;
            accelPedalPivot.SetParent(cabin.transform, false);
            accelPedalPivot.localPosition = new Vector3(-0.33f, 0.54f, 1.34f);
            CreateVisualBox("AccelPedalPad", accelPedalPivot, new Vector3(0f, 0.05f, 0.03f), new Vector3(0.065f, 0.14f, 0.022f), steelMat, false)
                .transform.localRotation = Quaternion.Euler(32f, 0f, 0f);

            // Interior Cabin Dome Light (toggled with [L])
            CreateVisualBox("CabinDomeHousing", cabin.transform,
                new Vector3(-0.10f, 1.64f, 0.88f), new Vector3(0.18f, 0.03f, 0.12f), darkArmorMat, false);
            var domeLensGo = CreateVisualBox("CabinDomeLens", cabin.transform,
                new Vector3(-0.10f, 1.62f, 0.88f), new Vector3(0.14f, 0.015f, 0.09f),
                EnvironmentBuilder.CreateUrpLitMaterial("CabinDomeLensMat", new Color(0.85f, 0.82f, 0.72f), 0.1f, 0.8f), false);
            var cabinDomeLensRenderer = domeLensGo.GetComponent<MeshRenderer>();

            var domeLightGo = new GameObject("CabinDomeLight");
            domeLightGo.transform.SetParent(cabin.transform, false);
            domeLightGo.transform.localPosition = new Vector3(-0.10f, 1.56f, 0.88f);
            var cabinDomeLight = domeLightGo.AddComponent<Light>();
            cabinDomeLight.type = LightType.Point;
            cabinDomeLight.color = new Color(1.0f, 0.94f, 0.80f);
            cabinDomeLight.intensity = 2.8f;
            cabinDomeLight.range = 3.6f;
            cabinDomeLight.shadows = LightShadows.None;
            cabinDomeLight.enabled = false;

            // Center Console Gear Shifter & Parking Brake Lever
            CreateVisualBox("GearShiftGatePlate", cabin.transform, new Vector3(-0.02f, 0.845f, 0.90f), new Vector3(0.14f, 0.015f, 0.20f), steelMat, false);
            CreateVisualBox("GearShifterBoot", cabin.transform, new Vector3(-0.02f, 0.87f, 0.90f), new Vector3(0.09f, 0.05f, 0.09f), tireMat, false);
            var shifterPivot = new GameObject("GearShifterPivot").transform;
            shifterPivot.SetParent(cabin.transform, false);
            shifterPivot.localPosition = new Vector3(-0.02f, 0.86f, 0.90f);
            CreateVisualCylinder("ShifterRod", shifterPivot, new Vector3(0f, 0.11f, 0f), Quaternion.identity, new Vector3(0.022f, 0.11f, 0.022f), steelMat);
            CreateVisualBox("ShifterKnob", shifterPivot, new Vector3(0f, 0.23f, 0f), new Vector3(0.055f, 0.055f, 0.065f), darkArmorMat, false);

            var parkingBrakePivot = new GameObject("ParkingBrakePivot").transform;
            parkingBrakePivot.SetParent(cabin.transform, false);
            parkingBrakePivot.localPosition = new Vector3(0.08f, 0.85f, 0.68f);
            CreateVisualBox("ParkingBrakeArm", parkingBrakePivot, new Vector3(0f, 0.01f, 0.10f), new Vector3(0.022f, 0.022f, 0.20f), steelMat, false);
            CreateVisualBox("ParkingBrakeGrip", parkingBrakePivot, new Vector3(0f, 0.015f, 0.19f), new Vector3(0.036f, 0.036f, 0.09f), darkArmorMat, false);

            // 3D Steering Column (shaft pointing forward into firewall, separated from InstrumentCluster3D!) + Ignition Key + Turn Stalk
            var steeringColumn = new GameObject("SteeringColumn");
            steeringColumn.transform.SetParent(cabin.transform, false);
            steeringColumn.transform.localPosition = new Vector3(-0.46f, 0.97f, 0.95f);
            steeringColumn.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);

            CreateVisualCylinder("ColumnShaft", steeringColumn.transform,
                new Vector3(0f, 0f, 0.16f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.055f, 0.16f, 0.055f), darkArmorMat);
            CreateVisualBox("ColumnShroud", steeringColumn.transform,
                new Vector3(0f, 0f, 0.075f), new Vector3(0.11f, 0.10f, 0.11f), cabinMat, false);

            var turnStalkPivot = new GameObject("TurnSignalStalkPivot").transform;
            turnStalkPivot.SetParent(steeringColumn.transform, false);
            turnStalkPivot.localPosition = new Vector3(-0.055f, 0.015f, 0.055f);
            CreateVisualBox("TurnStalkArm", turnStalkPivot, new Vector3(-0.06f, 0f, 0f), new Vector3(0.12f, 0.014f, 0.014f), darkArmorMat, false);

            // Physical Ignition Cylinder & Rotating Key (right side of steering column)
            CreateVisualCylinder("IgnitionCylinder", steeringColumn.transform,
                new Vector3(0.068f, -0.01f, 0.065f), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.032f, 0.022f, 0.032f), steelMat);
            var ignitionKeyPivot = new GameObject("IgnitionKeyPivot").transform;
            ignitionKeyPivot.SetParent(steeringColumn.transform, false);
            ignitionKeyPivot.localPosition = new Vector3(0.092f, -0.01f, 0.065f);
            CreateVisualBox("IgnitionKeyBlade", ignitionKeyPivot, new Vector3(0.012f, 0f, 0f), new Vector3(0.024f, 0.008f, 0.003f), steelMat, false);
            CreateVisualBox("IgnitionKeyBow", ignitionKeyPivot, new Vector3(0.030f, 0f, 0f), new Vector3(0.022f, 0.026f, 0.009f), darkArmorMat, false);

            var steeringWheelPivot = new GameObject("SteeringWheelPivot").transform;
            steeringWheelPivot.SetParent(steeringColumn.transform, false);

            CreateVisualCylinder("SteeringHub", steeringWheelPivot,
                Vector3.zero, Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.105f, 0.028f, 0.105f), darkArmorMat);
            CreateVisualBox("Spoke_Horiz", steeringWheelPivot, Vector3.zero, new Vector3(0.33f, 0.032f, 0.022f), darkArmorMat, false);
            CreateVisualBox("Spoke_Down", steeringWheelPivot, new Vector3(0f, -0.085f, 0f), new Vector3(0.032f, 0.17f, 0.022f), darkArmorMat, false);

            for (int i = 0; i < 16; i++)
            {
                float angleRad = (i / 16f) * Mathf.PI * 2f;
                Vector3 segPos = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0f) * 0.175f;
                var seg = CreateVisualBox($"RimSeg_{i}", steeringWheelPivot,
                    segPos, new Vector3(0.078f, 0.028f, 0.028f), tireMat, false);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, angleRad * Mathf.Rad2Deg + 90f);
            }

            // --- 5 CAMERA ANCHORS ---
            var driverAnchor = CreateAnchor("DriverCameraAnchor", cabin.transform, new Vector3(-0.46f, 1.36f, 0.54f), Quaternion.Euler(6f, 0f, 0f));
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
                IgnitionKeyPivot = ignitionKeyPivot,
                ParkingBrakePivot = parkingBrakePivot,
                TurnSignalStalkPivot = turnStalkPivot,
                BrakePedalPivot = brakePedalPivot,
                AccelPedalPivot = accelPedalPivot,
                TachNeedlePivot = tachNeedle,
                SpeedNeedlePivot = speedNeedle,
                FuelNeedlePivot = fuelNeedle,
                TempNeedlePivot = tempNeedle,
                LedLeftTurn = ledLeftTurn,
                LedRightTurn = ledRightTurn,
                LedBattery = ledBattery,
                LedOil = ledOil,
                LedParkingBrake = ledParking,
                LedHeadlights = ledLights,
                LedFault = ledFault,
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
                CabinDomeLight = cabinDomeLight,
                CabinDomeLens = cabinDomeLensRenderer,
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

        private static Transform Create3DGauge(
            string name,
            Transform parent,
            Vector3 localPos,
            float diameter,
            int majorTicks,
            bool hasRedline,
            Material bezelMat,
            Material needleMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;

            // Metallic outer bezel
            CreateVisualCylinder("Bezel", root, new Vector3(0f, 0f, 0.004f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(diameter * 1.12f, 0.008f, diameter * 1.12f), bezelMat);

            // Procedural dial face (Quad facing -Z toward driver)
            Material dialMat = CreateDialFaceMaterial(name + "_Mat", 128, majorTicks, hasRedline);
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "DialFace";
            face.transform.SetParent(root, false);
            face.transform.localPosition = new Vector3(0f, 0f, -0.003f);
            face.transform.localRotation = Quaternion.identity;
            face.transform.localScale = new Vector3(diameter, diameter, 1f);
            face.GetComponent<MeshRenderer>().sharedMaterial = dialMat;
            Object.Destroy(face.GetComponent<Collider>());

            // Rotating 3D needle pivot
            var needlePivot = new GameObject("NeedlePivot").transform;
            needlePivot.SetParent(root, false);
            needlePivot.localPosition = new Vector3(0f, 0f, -0.006f);

            CreateVisualCylinder("NeedleCap", needlePivot, Vector3.zero, Quaternion.Euler(90f, 0f, 0f),
                new Vector3(diameter * 0.14f, 0.004f, diameter * 0.14f), bezelMat);
            CreateVisualBox("NeedleArm", needlePivot, new Vector3(0f, diameter * 0.19f, 0f),
                new Vector3(diameter * 0.035f, diameter * 0.38f, 0.004f), needleMat, false);

            return needlePivot;
        }

        private static MeshRenderer CreateClusterLed(string name, Transform parent, Vector3 localPos, Color baseColor)
        {
            Material mat = EnvironmentBuilder.CreateUrpLitMaterial(name + "_Mat", baseColor * 0.45f, 0.1f, 0.6f);
            var led = CreateVisualBox(name, parent, localPos, new Vector3(0.022f, 0.012f, 0.008f), mat, false);
            return led.GetComponent<MeshRenderer>();
        }

        private static Material CreateDialFaceMaterial(string matName, int size, int majorTicks, bool hasRedline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            Vector2 c = new Vector2(r, r);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d > r - 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    Color col = new Color(0.05f, 0.07f, 0.08f, 1f);
                    if (d > r - 4f) col = new Color(0.16f, 0.18f, 0.20f, 1f);
                    else if (d < r * 0.14f) col = new Color(0.10f, 0.12f, 0.14f, 1f);
                    tex.SetPixel(x, y, col);
                }
            }

            // 240-degree sweep from +120 deg (bottom-left) to -120 deg (bottom-right) in dial local space
            int totalSub = majorTicks * 4;
            for (int i = 0; i <= totalSub; i++)
            {
                float t = i / (float)totalSub;
                float angleDeg = 210f - t * 240f;
                float rad = angleDeg * Mathf.Deg2Rad;
                bool isMajor = (i % 4 == 0);
                float inner = r * (isMajor ? 0.64f : 0.76f);
                float outer = r * 0.90f;
                Color tickCol = (hasRedline && t > 0.78f)
                    ? new Color(0.98f, 0.25f, 0.18f, 1f)
                    : (isMajor ? new Color(0.85f, 0.96f, 0.88f, 1f) : new Color(0.45f, 0.58f, 0.52f, 1f));

                for (float radStep = inner; radStep <= outer; radStep += 0.7f)
                {
                    int px = Mathf.Clamp(Mathf.RoundToInt(c.x + Mathf.Cos(rad) * radStep), 0, size - 1);
                    int py = Mathf.Clamp(Mathf.RoundToInt(c.y + Mathf.Sin(rad) * radStep), 0, size - 1);
                    tex.SetPixel(px, py, tickCol);
                }
            }

            tex.Apply();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = matName };
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.75f);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", tex);
            mat.SetColor("_EmissionColor", new Color(0.55f, 0.85f, 0.68f));
            return mat;
        }

        private static Material CreateTacticalMfdMaterial()
        {
            const int w = 128;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color col = new Color(0.03f, 0.08f, 0.11f, 1f);
                    if (x == 0 || x == w - 1 || y == 0 || y == h - 1 || x % 16 == 0 || y % 16 == 0)
                        col = new Color(0.08f, 0.28f, 0.36f, 1f);
                    // Mini vehicle silhouette in center
                    if (x >= 52 && x <= 76 && y >= 20 && y <= 44)
                        col = new Color(0.18f, 0.78f, 0.45f, 1f);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = "TacticalMfdMat" };
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.75f);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", tex);
            mat.SetColor("_EmissionColor", new Color(0.45f, 0.75f, 0.90f));
            return mat;
        }
    }
}
