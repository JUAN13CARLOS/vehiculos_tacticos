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

            // Procedural 3D Mountainous Terrain around the proving ground
            BuildProceduralTerrain(root.transform, hillMat);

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
            AddGuardrails(rampUp.transform, 12f, 52f, metalMat);

            var plateau = CreateBox("Slope_Plateau", root.transform,
                new Vector3(0f, 9.4f, 326f), new Vector3(12f, 0.5f, 34f), asphaltMat, true);
            AddSurfaceZone(plateau, SurfaceType.Asphalt, 1.0f, 1.0f, 0f);
            AddGuardrails(plateau.transform, 12f, 34f, metalMat);
            AddCheckpoint(result, root.transform, new Vector3(0f, 9.65f, 326f), 0f, metalMat);

            var rampDown = CreateBox("Slope_Downhill", root.transform,
                new Vector3(0f, 4.6f, 367f), new Vector3(12f, 0.5f, 52f), asphaltMat, true);
            rampDown.transform.localRotation = Quaternion.Euler(11f, 0f, 0f);
            AddSurfaceZone(rampDown, SurfaceType.Asphalt, 0.98f, 1.0f, 0f);
            AddGuardrails(rampDown.transform, 12f, 52f, metalMat);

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
            BuildFuelDepot(structures, new Vector3(-22f, 0f, 165f), concreteMat, metalMat, signMat);
            BuildSandbagBunker(structures, new Vector3(14f, 0f, 130f), crateMat, oliveMat);
            BuildSandbagBunker(structures, new Vector3(-14f, 0f, 225f), crateMat, oliveMat);

            BuildTrees(structures, trunkMat, foliageMat);
            SpawnPhysicsObjects(root.transform, crateMat, coneMat, metalMat, gravelMat, concreteMat);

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

            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            QualitySettings.shadowDistance = 180f;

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

            var motionBlur = profile.Add<MotionBlur>(true);
            motionBlur.intensity.Override(0.26f);
            motionBlur.quality.Override(MotionBlurQuality.High);

            var ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.Override(0.04f);

            volume.profile = profile;
        }

        private static void BuildProceduralTerrain(Transform parent, Material terrainMat)
        {
            const int res = 96;
            const float sizeX = 1100f;
            const float sizeZ = 1600f;
            const float startZ = -200f;

            var mesh = new Mesh { name = "PVVT_MountainTerrainMesh" };
            var verts = new Vector3[(res + 1) * (res + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[res * res * 6];

            for (int z = 0; z <= res; z++)
            {
                float tz = (float)z / res;
                float worldZ = startZ + tz * sizeZ;
                for (int x = 0; x <= res; x++)
                {
                    float tx = (float)x / res;
                    float worldX = (tx - 0.5f) * sizeX;

                    // Keep driving corridor flat, raise jagged Perlin ridges outside corridor
                    float corridorCenter = worldZ > 450f ? Mathf.Lerp(0f, 44f, Mathf.Clamp01((worldZ - 450f) / 280f)) : 0f;
                    float distFromRoad = Mathf.Abs(worldX - corridorCenter);
                    float mask = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distFromRoad - 42f) / 85f));

                    float n1 = Mathf.PerlinNoise(worldX * 0.008f + 12.3f, worldZ * 0.008f + 5.1f);
                    float n2 = Mathf.PerlinNoise(worldX * 0.022f + 41.7f, worldZ * 0.022f + 19.4f) * 0.4f;
                    float n3 = Mathf.PerlinNoise(worldX * 0.055f + 7.2f, worldZ * 0.055f + 88.9f) * 0.15f;
                    float height = (n1 + n2 + n3) * 58f * mask - 0.18f;

                    // Distant northern mountain backdrop
                    if (worldZ > 940f)
                        height += Mathf.SmoothStep(0f, 1f, (worldZ - 940f) / 180f) * (35f + n1 * 45f);

                    int idx = z * (res + 1) + x;
                    verts[idx] = new Vector3(worldX, height, worldZ);
                    uvs[idx] = new Vector2(tx * 24f, tz * 32f);
                }
            }

            int t = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int i0 = z * (res + 1) + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + (res + 1);
                    int i3 = i2 + 1;
                    tris[t++] = i0; tris[t++] = i2; tris[t++] = i1;
                    tris[t++] = i1; tris[t++] = i2; tris[t++] = i3;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var terrainGo = new GameObject("ProceduralMountainTerrain");
            terrainGo.transform.SetParent(parent, false);
            terrainGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrainGo.AddComponent<MeshRenderer>().sharedMaterial = terrainMat;
        }

        private static void BuildTrees(Transform parent, Material trunkMat, Material foliageMat)
        {
            var trees = new GameObject("TacticalTrees").transform;
            trees.SetParent(parent, false);
            for (int i = 0; i < 38; i++)
            {
                float z = 20f + i * 23f;
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * (16f + (i % 5) * 6.5f) + (z > 480f ? 32f : 0f);

                var tree = new GameObject($"Tree_{i}");
                tree.transform.SetParent(trees, false);
                tree.transform.position = new Vector3(x, 0f, z);

                // Solid trunk with real collider & mass
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.name = "Trunk";
                trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, 1.8f, 0f);
                trunk.transform.localScale = new Vector3(0.48f, 1.8f, 0.48f);
                trunk.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;
                var treeProp = tree.AddComponent<DestructibleProp>();
                treeProp.Configure(PropKind.Barrier, 0.85f);

                // Multi-layered realistic foliage clusters
                Vector3[] offsets = { new Vector3(0f, 4.1f, 0f), new Vector3(0.7f, 3.5f, 0.4f), new Vector3(-0.6f, 3.6f, -0.4f) };
                Vector3[] scales = { new Vector3(3.1f, 2.5f, 3.1f), new Vector3(2.3f, 2.0f, 2.3f), new Vector3(2.2f, 1.9f, 2.2f) };
                for (int c = 0; c < offsets.Length; c++)
                {
                    var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    canopy.transform.SetParent(tree.transform, false);
                    canopy.transform.localPosition = offsets[c];
                    canopy.transform.localScale = scales[c];
                    canopy.GetComponent<MeshRenderer>().sharedMaterial = foliageMat;
                    Object.Destroy(canopy.GetComponent<Collider>());
                }
            }
        }

        private static void CreateLightPole(Transform parent, Vector3 pos, float yaw, Material poleMat, Material glowMat)
        {
            var pole = new GameObject("StreetLightPole");
            pole.transform.SetParent(parent, false);
            pole.transform.position = pos;
            pole.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var shaft = CreateBox("Shaft", pole.transform, new Vector3(0f, 3.4f, 0f), new Vector3(0.18f, 6.8f, 0.18f), poleMat, true);
            CreateBox("BaseFlange", pole.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.48f, 0.24f, 0.48f), poleMat, false);
            CreateBox("Arm", pole.transform, new Vector3(0f, 6.7f, 0.85f), new Vector3(0.12f, 0.12f, 1.8f), poleMat, false);
            var lamp = CreateBox("LampHead", pole.transform, new Vector3(0f, 6.6f, 1.65f), new Vector3(0.32f, 0.08f, 0.48f), glowMat, false);

            var rb = pole.AddComponent<Rigidbody>();
            rb.mass = 110f;
            rb.linearDamping = 0.25f;
            rb.angularDamping = 0.35f;

            var prop = pole.AddComponent<DestructibleProp>();
            prop.Configure(PropKind.BreakablePole, 0.25f, useBreakableJoint: true, lampRenderer: lamp.GetComponent<MeshRenderer>());
            _ = shaft;
        }

        private static void SpawnPhysicsObjects(
            Transform parent, Material crateMat, Material coneMat, Material barrelMat, Material rockMat, Material concreteMat)
        {
            var physRoot = new GameObject("DynamicPhysicsObjects").transform;
            physRoot.SetParent(parent, false);

            Material rubberMat = CreateUrpLitMaterial("ConeBaseMat", new Color(0.08f, 0.08f, 0.09f), 0.15f, 0f);
            Material stripeMat = CreateEmissiveMaterial("ConeStripeMat", Color.white, new Color(0.35f, 0.35f, 0.35f));
            Material barrierStripeMat = CreateUrpLitMaterial("BarrierHazardMat", new Color(0.92f, 0.65f, 0.06f), 0.25f, 0.05f);

            // Realistic 3-part traffic cones (fly & tumble without damaging 14t armor)
            for (int i = 0; i < 12; i++)
            {
                float z = 32f + i * 18f;
                float x = (i % 2 == 0) ? 4.4f : -4.4f;
                SpawnTrafficCone($"Cone_{i}", physRoot, new Vector3(x, 0.05f, z), coneMat, rubberMat, stripeMat);
            }

            // Breakable military wooden crates (splinter into flying planks on hard impact)
            Vector3[] cratePositions =
            {
                new Vector3(-4.6f, 0.56f, 65f),
                new Vector3(-4.6f, 1.68f, 65f),
                new Vector3(4.8f, 0.56f, 115f),
                new Vector3(36f, 0.56f, 790f),
                new Vector3(51f, 0.56f, 810f),
                new Vector3(3.2f, 0.56f, 145f)
            };
            for (int i = 0; i < cratePositions.Length; i++)
            {
                var crate = SpawnPhysicsProp($"Crate_{i}", PrimitiveType.Cube, physRoot,
                    cratePositions[i], new Vector3(1.1f, 1.1f, 1.1f), 65f, crateMat);
                crate.AddComponent<DestructibleProp>().Configure(PropKind.BreakableCrate, 0.18f, debrisMat: crateMat);
            }

            // Steel fuel/supply barrels
            for (int i = 0; i < 6; i++)
            {
                var barrel = SpawnPhysicsProp($"Barrel_{i}", PrimitiveType.Cylinder, physRoot,
                    new Vector3(5.0f, 0.65f, 185f + i * 2.1f), new Vector3(0.75f, 0.62f, 0.75f), 55f, barrelMat);
                barrel.AddComponent<DestructibleProp>().Configure(PropKind.Barrel, 0.35f);
            }

            // Concrete Jersey barriers along curve & chicane edges
            Vector3[] barrierPositions =
            {
                new Vector3(-5.6f, 0.45f, 95f),
                new Vector3(-5.6f, 0.45f, 100f),
                new Vector3(5.6f, 0.45f, 210f),
                new Vector3(5.6f, 0.45f, 215f),
                new Vector3(24f, 0.45f, 520f),
                new Vector3(31f, 0.45f, 780f)
            };
            for (int i = 0; i < barrierPositions.Length; i++)
            {
                SpawnJerseyBarrier($"JerseyBarrier_{i}", physRoot, barrierPositions[i], concreteMat, barrierStripeMat);
            }

            // Gravel boulders
            for (int i = 0; i < 8; i++)
            {
                float rz = 670f + i * 9f;
                float rx = 44f + Mathf.Sin(i * 1.9f) * 3.1f;
                var rock = SpawnPhysicsProp($"Rock_{i}", PrimitiveType.Sphere, physRoot,
                    new Vector3(rx, 0.35f, rz), new Vector3(0.62f, 0.46f, 0.62f), 85f, rockMat);
                rock.AddComponent<DestructibleProp>().Configure(PropKind.Rock, 0.55f);
            }
        }

        private static void SpawnTrafficCone(string name, Transform parent, Vector3 pos, Material coneMat, Material baseMat, Material stripeMat)
        {
            var cone = new GameObject(name);
            cone.layer = 2; // Ignore Raycast so WheelColliders never get lifted by cones
            cone.transform.SetParent(parent, false);
            cone.transform.position = pos;

            var baseBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseBox.layer = 2;
            baseBox.transform.SetParent(cone.transform, false);
            baseBox.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            baseBox.transform.localScale = new Vector3(0.46f, 0.08f, 0.46f);
            baseBox.GetComponent<MeshRenderer>().sharedMaterial = baseMat;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.transform.SetParent(cone.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.38f, 0f);
            body.transform.localScale = new Vector3(0.24f, 0.32f, 0.24f);
            body.GetComponent<MeshRenderer>().sharedMaterial = coneMat;
            Object.Destroy(body.GetComponent<Collider>());

            var stripe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stripe.transform.SetParent(cone.transform, false);
            stripe.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            stripe.transform.localScale = new Vector3(0.255f, 0.08f, 0.255f);
            stripe.GetComponent<MeshRenderer>().sharedMaterial = stripeMat;
            Object.Destroy(stripe.GetComponent<Collider>());

            var rb = cone.AddComponent<Rigidbody>();
            rb.mass = 6f;
            rb.linearDamping = 0.2f;
            rb.angularDamping = 0.25f;
            cone.AddComponent<DestructibleProp>().Configure(PropKind.Cone, 0f);
        }

        private static void SpawnJerseyBarrier(string name, Transform parent, Vector3 pos, Material concreteMat, Material stripeMat)
        {
            var barrier = new GameObject(name);
            barrier.transform.SetParent(parent, false);
            barrier.transform.position = pos;

            var lower = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lower.transform.SetParent(barrier.transform, false);
            lower.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            lower.transform.localScale = new Vector3(0.65f, 0.44f, 3.6f);
            lower.GetComponent<MeshRenderer>().sharedMaterial = concreteMat;

            var upper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            upper.transform.SetParent(barrier.transform, false);
            upper.transform.localPosition = new Vector3(0f, 0.66f, 0f);
            upper.transform.localScale = new Vector3(0.32f, 0.46f, 3.6f);
            upper.GetComponent<MeshRenderer>().sharedMaterial = concreteMat;
            Object.Destroy(upper.GetComponent<Collider>());

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.transform.SetParent(barrier.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.91f, 0f);
            cap.transform.localScale = new Vector3(0.34f, 0.06f, 3.55f);
            cap.GetComponent<MeshRenderer>().sharedMaterial = stripeMat;
            Object.Destroy(cap.GetComponent<Collider>());

            var rb = barrier.AddComponent<Rigidbody>();
            rb.mass = 650f;
            rb.linearDamping = 0.55f;
            rb.angularDamping = 0.65f;
            barrier.AddComponent<DestructibleProp>().Configure(PropKind.Barrier, 1.15f);
        }

        private static void AddGuardrails(Transform roadParent, float width, float length, Material steelMat)
        {
            float halfW = width * 0.5f - 0.15f;
            for (int side = -1; side <= 1; side += 2)
            {
                // In local space of the ramp/plateau (note: parent is scaled 12 x 0.5 x length)
                float lx = (side * halfW) / width;
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = side < 0 ? "Guardrail_L" : "Guardrail_R";
                rail.transform.SetParent(roadParent, false);
                rail.transform.localPosition = new Vector3(lx, 1.35f, 0f);
                rail.transform.localScale = new Vector3(0.22f / width, 0.35f / 0.5f, 1.0f);
                rail.GetComponent<MeshRenderer>().sharedMaterial = steelMat;
            }
        }

        private static GameObject SpawnPhysicsProp(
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
            return go;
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

            CreateBox("Post", marker.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.14f, 2.5f, 0.14f), postMat, true);
            CreateBox("Plate", marker.transform, new Vector3(0f, 2.2f, 0f), new Vector3(0.95f, 0.55f, 0.08f), signMat, false);

            var rb = marker.AddComponent<Rigidbody>();
            rb.mass = 35f;
            rb.linearDamping = 0.25f;
            marker.AddComponent<DestructibleProp>().Configure(PropKind.BreakablePole, 0.12f, useBreakableJoint: true);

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

        private static void BuildFuelDepot(Transform parent, Vector3 pos, Material concreteMat, Material metalMat, Material hazardMat)
        {
            var depot = new GameObject("MilitaryFuelDepot");
            depot.transform.SetParent(parent, false);
            depot.transform.position = pos;

            CreateBox("Pad", depot.transform, new Vector3(0f, 0.15f, 0f), new Vector3(9f, 0.3f, 14f), concreteMat, true);
            for (int i = -1; i <= 1; i += 2)
            {
                var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tank.transform.SetParent(depot.transform, false);
                tank.transform.localPosition = new Vector3(0f, 1.85f, i * 3.4f);
                tank.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                tank.transform.localScale = new Vector3(2.4f, 3.2f, 2.4f);
                tank.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

                var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                band.transform.SetParent(depot.transform, false);
                band.transform.localPosition = new Vector3(0f, 1.85f, i * 3.4f);
                band.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                band.transform.localScale = new Vector3(2.45f, 0.35f, 2.45f);
                band.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;
                Object.Destroy(band.GetComponent<Collider>());
            }
        }

        private static void BuildSandbagBunker(Transform parent, Vector3 pos, Material bagMat, Material roofMat)
        {
            var bunker = new GameObject("SandbagBunker");
            bunker.transform.SetParent(parent, false);
            bunker.transform.position = pos;

            CreateBox("Wall_Front", bunker.transform, new Vector3(0f, 0.7f, -2.2f), new Vector3(5.2f, 1.4f, 0.7f), bagMat, true);
            CreateBox("Wall_SideL", bunker.transform, new Vector3(-2.3f, 0.7f, 0f), new Vector3(0.7f, 1.4f, 4.4f), bagMat, true);
            CreateBox("Wall_SideR", bunker.transform, new Vector3(2.3f, 0.7f, 0f), new Vector3(0.7f, 1.4f, 4.4f), bagMat, true);
            CreateBox("Roof", bunker.transform, new Vector3(0f, 2.15f, 0f), new Vector3(5.6f, 0.35f, 4.8f), roofMat, true);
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
