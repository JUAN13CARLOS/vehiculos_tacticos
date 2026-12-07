using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PVVT.Core;

namespace PVVT.Environment
{
    /// <summary>
    /// Procedurally constructs the ultra-realistic URP proving ground:
    /// - Procedural Skybox + Post-Processing Volume (ACES Tonemapping, Bloom, Vignette)
    /// - Rolling 3D hills, trees/shrubs, base light poles, detailed military hangars & radar towers
    /// - Multi-terrain route (Asphalt, Steep Slope, Curves, Dirt, Reflective Mud, Gravel/Bumps)
    /// - Dynamic Rigidbody physics objects (crates, cones, barrels, rocks)
    /// </summary>
    public static class EnvironmentBuilder
    {
        public sealed class BuildResult
        {
            public GameObject Root;
            public List<Vector3> CheckpointPositions = new List<Vector3>();
            public List<MeshRenderer> CheckpointBeacons = new List<MeshRenderer>();
        }

        public static BuildResult Build()
        {
            var result = new BuildResult();
            var root = new GameObject("PVVT_Environment");
            result.Root = root;

            SetupSkyAndPostProcessing(root.transform);

            // Procedural PBR Materials
            Material groundMat = ProceduralPBRTextures.CreatePbrMaterial(
                "GroundPBR", new Color(0.32f, 0.29f, 0.22f), new Color(0.24f, 0.21f, 0.16f),
                0.0f, 0.12f, 0.9f, 128, 8f, tiling: new Vector2(40f, 40f));

            Material hillMat = ProceduralPBRTextures.CreatePbrMaterial(
                "HillPBR", new Color(0.28f, 0.26f, 0.20f), new Color(0.19f, 0.18f, 0.14f),
                0.0f, 0.10f, 1.2f, 128, 6f, tiling: new Vector2(8f, 8f));

            Material asphaltMat = ProceduralPBRTextures.CreatePbrMaterial(
                "AsphaltPBR", new Color(0.11f, 0.12f, 0.13f), new Color(0.17f, 0.18f, 0.19f),
                0.05f, 0.36f, 0.85f, 128, 12f, tiling: new Vector2(4f, 40f));

            Material dirtMat = ProceduralPBRTextures.CreatePbrMaterial(
                "DirtPBR", new Color(0.38f, 0.28f, 0.18f), new Color(0.28f, 0.20f, 0.12f),
                0.0f, 0.16f, 1.1f, 128, 10f, tiling: new Vector2(4f, 20f));

            Material mudMat = ProceduralPBRTextures.CreatePbrMaterial(
                "MudPBR", new Color(0.16f, 0.12f, 0.08f), new Color(0.09f, 0.07f, 0.05f),
                0.1f, 0.82f, 1.2f, 128, 8f, isMudOrWet: true, tiling: new Vector2(4f, 14f));

            Material gravelMat = ProceduralPBRTextures.CreatePbrMaterial(
                "GravelPBR", new Color(0.32f, 0.31f, 0.30f), new Color(0.20f, 0.20f, 0.19f),
                0.08f, 0.22f, 1.4f, 128, 14f, tiling: new Vector2(4f, 16f));

            Material lineMat = CreateUrpLitMaterial("RoadLineMat", new Color(0.90f, 0.88f, 0.76f), 0.18f, 0f);
            Material curbMat = CreateUrpLitMaterial("CurbMat", new Color(0.45f, 0.45f, 0.43f), 0.22f, 0f);
            Material concreteMat = ProceduralPBRTextures.CreatePbrMaterial(
                "ConcretePBR", new Color(0.44f, 0.43f, 0.40f), new Color(0.34f, 0.33f, 0.31f),
                0.05f, 0.20f, 0.75f, 128, 9f, tiling: new Vector2(3f, 3f));
            Material metalMat = ProceduralPBRTextures.CreatePbrMaterial(
                "SteelPBR", new Color(0.28f, 0.31f, 0.33f), new Color(0.20f, 0.22f, 0.24f),
                0.85f, 0.62f, 0.55f, 128, 6f, isArmorPlate: true);
            Material oliveMat = ProceduralPBRTextures.CreatePbrMaterial(
                "MilitaryOlivePBR", new Color(0.22f, 0.26f, 0.18f), new Color(0.16f, 0.20f, 0.14f),
                0.45f, 0.48f, 0.7f, 128, 6f, isArmorPlate: true);
            Material crateMat = CreateUrpLitMaterial("CrateMat", new Color(0.48f, 0.36f, 0.20f), 0.20f, 0.05f);
            Material coneMat = CreateEmissiveMaterial("ConeMat", new Color(0.96f, 0.36f, 0.05f), new Color(0.4f, 0.12f, 0f));
            Material signMat = CreateUrpLitMaterial("SignMat", new Color(0.88f, 0.60f, 0.08f), 0.32f, 0.15f);
            Material trunkMat = CreateUrpLitMaterial("TrunkMat", new Color(0.26f, 0.18f, 0.12f), 0.1f, 0f);
            Material foliageMat = CreateUrpLitMaterial("FoliageMat", new Color(0.16f, 0.24f, 0.12f), 0.15f, 0f);
            Material lampGlowMat = CreateEmissiveMaterial("PoleLampMat", Color.white, new Color(2.2f, 2.0f, 1.5f));

            // Vast surrounding terrain floor
            var floor = CreateBox("TerrainFloor", root.transform,
                new Vector3(0f, -0.55f, 450f),
                new Vector3(1100f, 1f, 1800f),
                groundMat, true);
            AddSurfaceZone(floor, SurfaceType.Dirt, 0.85f, 1.15f, 0.04f);

            // Distant 3D Hills & Ridges for realistic horizon
            BuildSurroundingHills(root.transform, hillMat);

            // SECTION 1: Main Asphalt Straightaway (Z: -80 to 260)
            var asphalt1 = CreateBox("Road_Asphalt_Main", root.transform,
                new Vector3(0f, -0.1f, 90f),
                new Vector3(12f, 0.2f, 340f),
                asphaltMat, true);
            AddSurfaceZone(asphalt1, SurfaceType.Asphalt, 1.0f, 1.0f, 0f);
            AddRoadMarkings(root.transform, -70f, 250f, 0f, lineMat, curbMat, 12f);

            // Light poles & distance markers every 50m
            var markersParent = new GameObject("DistanceMarkersAndPoles").transform;
            markersParent.SetParent(root.transform, false);
            for (float d = 0f; d <= 250f; d += PVVTConfig.MarkerIntervalMeters)
            {
                CreateDistanceMarker(markersParent, d, 7.2f, metalMat, signMat);
                CreateDistanceMarker(markersParent, d, -7.2f, metalMat, signMat);
                CreateLightPole(markersParent, new Vector3(8.5f, 0f, d + 20f), -90f, metalMat, lampGlowMat);
                CreateLightPole(markersParent, new Vector3(-8.5f, 0f, d + 20f), 90f, metalMat, lampGlowMat);
            }

            AddCheckpoint(result, root.transform, new Vector3(0f, 0f, 150f), 0f, metalMat);

            // SECTION 2: Steep Overpass Ramp for HU-04 Brake Hold on Slopes
            var rampUp = CreateBox("Slope_Uphill", root.transform,
                new Vector3(0f, 4.6f, 285f), new Vector3(12f, 0.5f, 52f), asphaltMat, true);
            rampUp.transform.localRotation = Quaternion.Euler(-11f, 0f, 0f);
            AddSurfaceZone(rampUp, SurfaceType.Asphalt, 0.98f, 1.0f, 0f);

            var plateau = CreateBox("Slope_Plateau", root.transform,
                new Vector3(0f, 9.4f, 326f), new Vector3(12f, 0.5f, 34f), asphaltMat, true);
            AddSurfaceZone(plateau, SurfaceType.Asphalt, 1.0f, 1.0f, 0f);
            AddCheckpoint(result, root.transform, new Vector3(0f, 9.65f, 326f), 0f, metalMat);

            var rampDown = CreateBox("Slope_Downhill", root.transform,
                new Vector3(0f, 4.6f, 367f), new Vector3(12f, 0.5f, 52f), asphaltMat, true);
            rampDown.transform.localRotation = Quaternion.Euler(11f, 0f, 0f);
            AddSurfaceZone(rampDown, SurfaceType.Asphalt, 0.98f, 1.0f, 0f);

            // SECTION 3: Narrow Curved Dirt Trail
            var dirt1 = CreateBox("Trail_Dirt_1", root.transform,
                new Vector3(0f, -0.06f, 440f), new Vector3(9.5f, 0.2f, 100f), dirtMat, true);
            AddSurfaceZone(dirt1, SurfaceType.Dirt, 0.82f, 1.25f, 0.05f);

            var dirtCurveR = CreateBox("Trail_Dirt_CurveRight", root.transform,
                new Vector3(18f, -0.06f, 525f), new Vector3(9.5f, 0.2f, 95f), dirtMat, true);
            dirtCurveR.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
            AddSurfaceZone(dirtCurveR, SurfaceType.Dirt, 0.80f, 1.28f, 0.06f);
            AddCheckpoint(result, root.transform, new Vector3(18f, 0f, 525f), 22f, metalMat);

            // SECTION 4: Reflective Wet Mud Pit
            var mudZone = CreateBox("Trail_Mud_Pit", root.transform,
                new Vector3(36f, -0.08f, 608f), new Vector3(10f, 0.2f, 95f), mudMat, true);
            mudZone.transform.localRotation = Quaternion.Euler(0f, 10f, 0f);
            AddSurfaceZone(mudZone, SurfaceType.Mud, 0.58f, 1.85f, 0.08f);
            AddCheckpoint(result, root.transform, new Vector3(36f, 0f, 608f), 10f, metalMat);

            // SECTION 5: Gravel & Physical Speed Bumps / Rocks
            var gravelZone = CreateBox("Trail_Gravel_Main", root.transform,
                new Vector3(44f, -0.06f, 705f), new Vector3(10.5f, 0.2f, 115f), gravelMat, true);
            AddSurfaceZone(gravelZone, SurfaceType.Gravel, 0.74f, 1.35f, 0.14f);

            for (int b = 0; b < 8; b++)
            {
                float bz = 665f + b * 10f;
                float bx = 44f + (b % 2 == 0 ? -1.2f : 1.2f);
                var bump = CreateBox($"GravelBump_{b}", root.transform,
                    new Vector3(bx, 0.08f, bz), new Vector3(5.2f, 0.16f, 0.65f), gravelMat, true);
                bump.transform.localRotation = Quaternion.Euler(0f, (b % 2 == 0 ? 8f : -8f), 0f);
                AddSurfaceZone(bump, SurfaceType.Gravel, 0.70f, 1.4f, 0.25f);
            }
            AddCheckpoint(result, root.transform, new Vector3(44f, 0f, 745f), 0f, metalMat);

            // SECTION 6: Final Return Asphalt Pad
            var finishPad = CreateBox("Finish_Asphalt_Pad", root.transform,
                new Vector3(44f, -0.1f, 825f), new Vector3(24f, 0.2f, 130f), asphaltMat, true);
            AddSurfaceZone(finishPad, SurfaceType.Asphalt, 1.0f, 1.0f, 0f);
            AddCheckpoint(result, root.transform, new Vector3(44f, 0f, 845f), 0f, metalMat);

            // Detailed Military Base Structures & Trees
            var structures = new GameObject("MilitaryStructures").transform;
            structures.SetParent(root.transform, false);
            BuildDetailedHangar(structures, new Vector3(-24f, 0f, 40f), concreteMat, oliveMat, metalMat);
            BuildDetailedHangar(structures, new Vector3(-24f, 0f, 105f), concreteMat, oliveMat, metalMat);
            BuildDetailedHangar(structures, new Vector3(25f, 0f, 70f), concreteMat, oliveMat, metalMat);
            BuildDetailedWatchtower(structures, new Vector3(16f, 0f, 200f), concreteMat, oliveMat, metalMat);
            BuildDetailedWatchtower(structures, new Vector3(62f, 0f, 820f), concreteMat, oliveMat, metalMat);

            BuildTrees(structures, trunkMat, foliageMat);
            SpawnPhysicsObjects(root.transform, crateMat, coneMat, metalMat, gravelMat);

            return result;
        }

        private static void SetupSkyAndPostProcessing(Transform parent)
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var skyMat = new Material(skyShader) { name = "PVVT_ProceduralSky" };
                if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.045f);
                if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 1.1f);
                if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 1.15f);
                if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(0.45f, 0.58f, 0.74f));
                if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.32f, 0.29f, 0.24f));
                RenderSettings.skybox = skyMat;
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 1.05f;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.62f, 0.68f, 0.72f);
                RenderSettings.fogDensity = 0.0012f;
                DynamicGI.UpdateEnvironment();
            }

            var volGo = new GameObject("PVVT_PostProcessingVolume");
            volGo.transform.SetParent(parent, false);
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.68f);
            bloom.scatter.Override(0.62f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.38f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.contrast.Override(14f);
            colorAdj.saturation.Override(10f);

            volume.profile = profile;
        }

        private static void BuildSurroundingHills(Transform parent, Material hillMat)
        {
            var hills = new GameObject("SurroundingHills").transform;
            hills.SetParent(parent, false);
            for (int i = 0; i < 24; i++)
            {
                float z = -80f + i * 48f;
                float side = (i % 2 == 0) ? 1f : -1f;
                float x = side * (115f + (i % 3) * 35f);
                float h = 18f + (i % 4) * 11f;
                float w = 85f + (i % 3) * 25f;

                var hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hill.name = $"Hill_{i}";
                hill.transform.SetParent(hills, false);
                hill.transform.position = new Vector3(x, -4f, z);
                hill.transform.localScale = new Vector3(w, h, w * 1.25f);
                hill.GetComponent<MeshRenderer>().sharedMaterial = hillMat;
                Object.Destroy(hill.GetComponent<Collider>());
            }
        }

        private static void BuildTrees(Transform parent, Material trunkMat, Material foliageMat)
        {
            var trees = new GameObject("TacticalTrees").transform;
            trees.SetParent(parent, false);
            for (int i = 0; i < 36; i++)
            {
                float z = 20f + i * 24f;
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * (16f + (i % 5) * 6.5f) + (z > 480f ? 32f : 0f);

                var tree = new GameObject($"Tree_{i}");
                tree.transform.SetParent(trees, false);
                tree.transform.position = new Vector3(x, 0f, z);

                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                trunk.transform.localScale = new Vector3(0.45f, 1.6f, 0.45f);
                trunk.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;
                Object.Destroy(trunk.GetComponent<Collider>());

                var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                canopy.transform.SetParent(tree.transform, false);
                canopy.transform.localPosition = new Vector3(0f, 3.8f, 0f);
                canopy.transform.localScale = new Vector3(3.2f, 2.6f, 3.2f);
                canopy.GetComponent<MeshRenderer>().sharedMaterial = foliageMat;
                Object.Destroy(canopy.GetComponent<Collider>());
            }
        }

        private static void CreateLightPole(Transform parent, Vector3 pos, float yaw, Material poleMat, Material glowMat)
        {
            var pole = new GameObject("StreetLightPole");
            pole.transform.SetParent(parent, false);
            pole.transform.position = pos;
            pole.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            CreateBox("Shaft", pole.transform, new Vector3(0f, 3.4f, 0f), new Vector3(0.16f, 6.8f, 0.16f), poleMat, false);
            CreateBox("Arm", pole.transform, new Vector3(0f, 6.7f, 0.85f), new Vector3(0.12f, 0.12f, 1.8f), poleMat, false);
            CreateBox("LampHead", pole.transform, new Vector3(0f, 6.6f, 1.65f), new Vector3(0.32f, 0.08f, 0.48f), glowMat, false);
        }

        private static void SpawnPhysicsObjects(
            Transform parent, Material crateMat, Material coneMat, Material barrelMat, Material rockMat)
        {
            var physRoot = new GameObject("DynamicPhysicsObjects").transform;
            physRoot.SetParent(parent, false);

            for (int i = 0; i < 10; i++)
            {
                float z = 35f + i * 20f;
                float x = (i % 2 == 0) ? 4.6f : -4.6f;
                SpawnPhysicsProp($"Cone_{i}", PrimitiveType.Cylinder, physRoot,
                    new Vector3(x, 0.45f, z), new Vector3(0.42f, 0.45f, 0.42f), 8f, coneMat);
            }

            Vector3[] cratePositions =
            {
                new Vector3(-4.8f, 0.6f, 65f),
                new Vector3(-4.8f, 1.7f, 65f),
                new Vector3(4.9f, 0.6f, 115f),
                new Vector3(36f, 0.6f, 790f),
                new Vector3(51f, 0.6f, 810f)
            };
            for (int i = 0; i < cratePositions.Length; i++)
            {
                SpawnPhysicsProp($"Crate_{i}", PrimitiveType.Cube, physRoot,
                    cratePositions[i], new Vector3(1.1f, 1.1f, 1.1f), 65f, crateMat);
            }

            for (int i = 0; i < 4; i++)
            {
                SpawnPhysicsProp($"Barrel_{i}", PrimitiveType.Cylinder, physRoot,
                    new Vector3(5.1f, 0.65f, 185f + i * 2.2f), new Vector3(0.75f, 0.62f, 0.75f), 45f, barrelMat);
            }

            for (int i = 0; i < 8; i++)
            {
                float rz = 670f + i * 9f;
                float rx = 44f + Mathf.Sin(i * 1.9f) * 3.1f;
                SpawnPhysicsProp($"Rock_{i}", PrimitiveType.Sphere, physRoot,
                    new Vector3(rx, 0.35f, rz), new Vector3(0.55f, 0.42f, 0.55f), 55f, rockMat);
            }
        }

        private static void SpawnPhysicsProp(
            string name, PrimitiveType type, Transform parent,
            Vector3 pos, Vector3 scale, float massKg, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            var r = go.GetComponent<MeshRenderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = massKg;
            rb.linearDamping = 0.25f;
            rb.angularDamping = 0.35f;
        }

        private static void AddCheckpoint(
            BuildResult result, Transform parent, Vector3 pos, float yawDeg, Material postMat)
        {
            int index = result.CheckpointPositions.Count + 1;
            var cpGo = new GameObject($"Checkpoint_{index}");
            cpGo.transform.SetParent(parent, false);
            cpGo.transform.position = pos;
            cpGo.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            Material beaconMat = CreateEmissiveMaterial($"CP_BeaconMat_{index}", new Color(0.1f, 0.85f, 0.95f), new Color(0.2f, 1.8f, 2.2f));

            CreateBox("Post_L", cpGo.transform, new Vector3(-5.2f, 2.2f, 0f), new Vector3(0.28f, 4.4f, 0.28f), postMat, false);
            CreateBox("Post_R", cpGo.transform, new Vector3(5.2f, 2.2f, 0f), new Vector3(0.28f, 4.4f, 0.28f), postMat, false);
            var bar = CreateBox("BeaconBar", cpGo.transform, new Vector3(0f, 4.35f, 0f), new Vector3(10.6f, 0.32f, 0.32f), beaconMat, false);

            result.CheckpointPositions.Add(pos);
            result.CheckpointBeacons.Add(bar.GetComponent<MeshRenderer>());
        }

        private static void AddRoadMarkings(
            Transform parent, float startZ, float endZ, float centerX, Material lineMat, Material curbMat, float width)
        {
            float length = endZ - startZ;
            float midZ = (startZ + endZ) * 0.5f;

            CreateBox("Curb_L", parent, new Vector3(centerX - width * 0.5f - 0.35f, 0.08f, midZ), new Vector3(0.7f, 0.18f, length), curbMat, true);
            CreateBox("Curb_R", parent, new Vector3(centerX + width * 0.5f + 0.35f, 0.08f, midZ), new Vector3(0.7f, 0.18f, length), curbMat, true);

            for (float z = startZ + 8f; z < endZ - 8f; z += 12f)
                CreateBox($"Dash_{z:0}", parent, new Vector3(centerX, 0.008f, z), new Vector3(0.18f, 0.01f, 5f), lineMat, false);
        }

        private static void CreateDistanceMarker(Transform parent, float distanceZ, float xPos, Material postMat, Material signMat)
        {
            var marker = new GameObject($"Marker_{distanceZ:0}m");
            marker.transform.SetParent(parent, false);
            marker.transform.position = new Vector3(xPos, 0f, distanceZ);

            CreateBox("Post", marker.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.14f, 2.5f, 0.14f), postMat, false);
            CreateBox("Plate", marker.transform, new Vector3(0f, 2.2f, 0f), new Vector3(0.95f, 0.55f, 0.08f), signMat, false);

            var textObj = new GameObject("Label");
            textObj.transform.SetParent(marker.transform, false);
            textObj.transform.localPosition = new Vector3(0f, 2.2f, -0.06f);
            var tm = textObj.AddComponent<TextMesh>();
            tm.text = $"{distanceZ:0}m";
            tm.fontSize = 36;
            tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.black;
        }

        private static void BuildDetailedHangar(Transform parent, Vector3 pos, Material wallMat, Material roofMat, Material metalMat)
        {
            var hangar = new GameObject("MilitaryHangar");
            hangar.transform.SetParent(parent, false);
            hangar.transform.position = pos;

            CreateBox("Body", hangar.transform, new Vector3(0f, 3.5f, 0f), new Vector3(14f, 7f, 22f), wallMat, true);
            CreateBox("Roof", hangar.transform, new Vector3(0f, 7.3f, 0f), new Vector3(15.2f, 0.7f, 23.2f), roofMat, false);
            CreateBox("Door", hangar.transform, new Vector3(7.05f, 2.6f, 0f), new Vector3(0.2f, 5.2f, 9f), metalMat, false);
            // Structural ribs & roof vents
            for (int r = -2; r <= 2; r++)
            {
                CreateBox($"Rib_{r}", hangar.transform, new Vector3(7.1f, 3.5f, r * 4.5f), new Vector3(0.45f, 7f, 0.45f), metalMat, false);
            }
            CreateBox("RoofVent", hangar.transform, new Vector3(0f, 8.0f, 3f), new Vector3(2.4f, 0.8f, 2.4f), metalMat, false);
        }

        private static void BuildDetailedWatchtower(Transform parent, Vector3 pos, Material baseMat, Material cabinMat, Material railMat)
        {
            var tower = new GameObject("Watchtower");
            tower.transform.SetParent(parent, false);
            tower.transform.position = pos;

            CreateBox("Column", tower.transform, new Vector3(0f, 4f, 0f), new Vector3(2.2f, 8f, 2.2f), baseMat, true);
            CreateBox("Deck", tower.transform, new Vector3(0f, 8.3f, 0f), new Vector3(4.5f, 0.6f, 4.5f), railMat, false);
            CreateBox("Cabin", tower.transform, new Vector3(0f, 9.8f, 0f), new Vector3(3.4f, 2.4f, 3.4f), cabinMat, false);
            CreateBox("RadarMast", tower.transform, new Vector3(0f, 11.8f, 0f), new Vector3(0.18f, 1.6f, 0.18f), railMat, false);
            CreateBox("RadarDish", tower.transform, new Vector3(0f, 12.6f, 0f), new Vector3(1.4f, 0.45f, 0.2f), railMat, false);
        }

        private static void AddSurfaceZone(GameObject go, SurfaceType type, float grip, float drag, float bump)
        {
            var sz = go.AddComponent<SurfaceZone>();
            sz.Configure(type, grip, drag, bump);
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool withCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;

            if (!withCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && mat != null)
                renderer.sharedMaterial = mat;

            return go;
        }

        public static Material CreateUrpLitMaterial(string name, Color color, float smoothness, float metallic)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        public static Material CreateEmissiveMaterial(string name, Color baseColor, Color emissionColor)
        {
            Material mat = CreateUrpLitMaterial(name, baseColor, 0.7f, 0.1f);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor);
            return mat;
        }
    }
}
