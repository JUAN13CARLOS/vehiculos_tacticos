using UnityEngine;
using PVVT.Core;

namespace PVVT.Environment
{
    /// <summary>
    /// Procedurally constructs the military proving ground, asphalt test track,
    /// 50 m distance markers, and surrounding structures using URP Lit materials.
    /// </summary>
    public static class EnvironmentBuilder
    {
        public static GameObject Build()
        {
            var root = new GameObject("PVVT_Environment");

            Material groundMat = CreateUrpLitMaterial("GroundMat", new Color(0.36f, 0.34f, 0.27f), 0.1f, 0f);
            Material asphaltMat = CreateUrpLitMaterial("AsphaltMat", new Color(0.14f, 0.15f, 0.16f), 0.18f, 0f);
            Material lineMat = CreateUrpLitMaterial("RoadLineMat", new Color(0.88f, 0.86f, 0.78f), 0.1f, 0f);
            Material curbMat = CreateUrpLitMaterial("CurbMat", new Color(0.48f, 0.48f, 0.46f), 0.15f, 0f);
            Material concreteMat = CreateUrpLitMaterial("ConcreteMat", new Color(0.45f, 0.44f, 0.41f), 0.12f, 0f);
            Material oliveMat = CreateUrpLitMaterial("MilitaryOliveMat", new Color(0.24f, 0.28f, 0.20f), 0.25f, 0.15f);
            Material metalMat = CreateUrpLitMaterial("SteelMat", new Color(0.30f, 0.32f, 0.34f), 0.45f, 0.65f);
            Material signMat = CreateUrpLitMaterial("MarkerSignMat", new Color(0.85f, 0.58f, 0.10f), 0.25f, 0.1f);

            float startZ = -120f;
            float length = PVVTConfig.TrackLengthMeters;
            float centerZ = startZ + length * 0.5f;
            float roadW = PVVTConfig.RoadWidthMeters;

            // Surrounding terrain floor (top at y = -0.05)
            CreateBox("TerrainFloor", root.transform,
                new Vector3(0f, -0.55f, centerZ),
                new Vector3(500f, 1f, length + 300f),
                groundMat, withCollider: true);

            // Main asphalt test track (top surface at y = 0.0)
            CreateBox("AsphaltTrack", root.transform,
                new Vector3(0f, -0.1f, centerZ),
                new Vector3(roadW, 0.2f, length),
                asphaltMat, withCollider: true);

            // Side curbs (bordillos)
            float curbX = roadW * 0.5f + 0.35f;
            CreateBox("Curb_Left", root.transform,
                new Vector3(-curbX, 0.07f, centerZ),
                new Vector3(0.7f, 0.18f, length),
                curbMat, withCollider: true);
            CreateBox("Curb_Right", root.transform,
                new Vector3(curbX, 0.07f, centerZ),
                new Vector3(0.7f, 0.18f, length),
                curbMat, withCollider: true);

            // Continuous edge lines
            float edgeLineX = roadW * 0.5f - 0.35f;
            CreateBox("EdgeLine_Left", root.transform,
                new Vector3(-edgeLineX, 0.005f, centerZ),
                new Vector3(0.16f, 0.01f, length - 4f),
                lineMat, withCollider: false);
            CreateBox("EdgeLine_Right", root.transform,
                new Vector3(edgeLineX, 0.005f, centerZ),
                new Vector3(0.16f, 0.01f, length - 4f),
                lineMat, withCollider: false);

            // Dashed center line
            var markingsParent = new GameObject("RoadMarkings").transform;
            markingsParent.SetParent(root.transform, false);
            for (float z = startZ + 10f; z < startZ + length - 10f; z += 12f)
            {
                CreateBox($"CenterDash_{z:0}", markingsParent,
                    new Vector3(0f, 0.005f, z),
                    new Vector3(0.18f, 0.01f, 5f),
                    lineMat, withCollider: false);
            }

            // 50 m distance marker posts & signs
            var markersParent = new GameObject("DistanceMarkers").transform;
            markersParent.SetParent(root.transform, false);
            for (float d = 0f; d <= length - 150f; d += PVVTConfig.MarkerIntervalMeters)
            {
                CreateDistanceMarker(markersParent, d, roadW * 0.5f + 1.4f, metalMat, signMat);
                CreateDistanceMarker(markersParent, d, -(roadW * 0.5f + 1.4f), metalMat, signMat);
            }

            // Military base structures along the proving ground for scale & speed perception
            var structuresParent = new GameObject("MilitaryStructures").transform;
            structuresParent.SetParent(root.transform, false);

            // Hangars & depot blocks near start area
            BuildHangar(structuresParent, new Vector3(-24f, 0f, 35f), concreteMat, oliveMat, metalMat);
            BuildHangar(structuresParent, new Vector3(-24f, 0f, 95f), concreteMat, oliveMat, metalMat);
            BuildHangar(structuresParent, new Vector3(26f, 0f, 60f), concreteMat, oliveMat, metalMat);

            // Watchtowers and perimeter blocks along the track
            for (float z = 180f; z < startZ + length - 80f; z += 160f)
            {
                BuildWatchtower(structuresParent, new Vector3(18f, 0f, z), concreteMat, oliveMat, metalMat);
                BuildWatchtower(structuresParent, new Vector3(-20f, 0f, z + 80f), concreteMat, oliveMat, metalMat);

                // Concrete Jersey barriers on shoulder
                CreateBox($"Barrier_R_{z:0}", structuresParent,
                    new Vector3(roadW * 0.5f + 2.8f, 0.45f, z - 25f),
                    new Vector3(0.6f, 0.9f, 12f),
                    concreteMat, withCollider: true);
                CreateBox($"Barrier_L_{z:0}", structuresParent,
                    new Vector3(-(roadW * 0.5f + 2.8f), 0.45f, z + 25f),
                    new Vector3(0.6f, 0.9f, 12f),
                    concreteMat, withCollider: true);
            }

            // End-of-track safety berm
            CreateBox("EndTrackBerm", structuresParent,
                new Vector3(0f, 1.5f, startZ + length - 6f),
                new Vector3(roadW + 8f, 3f, 4f),
                signMat, withCollider: true);

            return root;
        }

        private static void CreateDistanceMarker(Transform parent, float distanceZ, float xPos, Material postMat, Material signMat)
        {
            var marker = new GameObject($"Marker_{distanceZ:0}m");
            marker.transform.SetParent(parent, false);
            marker.transform.position = new Vector3(xPos, 0f, distanceZ);

            CreateBox("Post", marker.transform,
                new Vector3(0f, 1.25f, 0f),
                new Vector3(0.14f, 2.5f, 0.14f),
                postMat, withCollider: false);

            CreateBox("SignPlate", marker.transform,
                new Vector3(0f, 2.2f, 0f),
                new Vector3(0.95f, 0.55f, 0.08f),
                signMat, withCollider: false);

            // Simple 3D text readout facing the approaching vehicle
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

        private static void BuildHangar(Transform parent, Vector3 pos, Material wallMat, Material roofMat, Material doorMat)
        {
            var hangar = new GameObject("MilitaryHangar");
            hangar.transform.SetParent(parent, false);
            hangar.transform.position = pos;

            CreateBox("Body", hangar.transform, new Vector3(0f, 3.5f, 0f), new Vector3(14f, 7f, 22f), wallMat, true);
            CreateBox("Roof", hangar.transform, new Vector3(0f, 7.3f, 0f), new Vector3(14.8f, 0.7f, 22.8f), roofMat, false);
            CreateBox("Door", hangar.transform, new Vector3(7.05f, 2.6f, 0f), new Vector3(0.2f, 5.2f, 9f), doorMat, false);
        }

        private static void BuildWatchtower(Transform parent, Vector3 pos, Material baseMat, Material cabinMat, Material railMat)
        {
            var tower = new GameObject("Watchtower");
            tower.transform.SetParent(parent, false);
            tower.transform.position = pos;

            CreateBox("TowerColumn", tower.transform, new Vector3(0f, 4f, 0f), new Vector3(2.2f, 8f, 2.2f), baseMat, true);
            CreateBox("TowerDeck", tower.transform, new Vector3(0f, 8.3f, 0f), new Vector3(4.2f, 0.6f, 4.2f), railMat, false);
            CreateBox("TowerCabin", tower.transform, new Vector3(0f, 9.8f, 0f), new Vector3(3.4f, 2.4f, 3.4f), cabinMat, false);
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
    }
}
