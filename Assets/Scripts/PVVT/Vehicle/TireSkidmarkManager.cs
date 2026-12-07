using UnityEngine;
using PVVT.Core;

namespace PVVT.Vehicle
{
    /// <summary>
    /// High-performance ring-buffer mesh generator for real-time tire skidmarks (asphalt)
    /// and tire ruts/tracks (dirt, mud, gravel) across all 6 WheelColliders.
    /// </summary>
    public sealed class TireSkidmarkManager : MonoBehaviour
    {
        private const int MaxMarks = 1024;
        private const float MarkWidth = 0.36f;
        private const float GroundOffset = 0.018f;
        private const float MinStepDist = 0.42f;

        private struct MarkSection
        {
            public Vector3 PosL;
            public Vector3 PosR;
            public Vector3 Normal;
            public Color32 Color;
            public int LastIndex;
        }

        private MarkSection[] _marks;
        private int _markCount;
        private bool _meshDirty;

        private Mesh _mesh;
        private Vector3[] _vertices;
        private Vector3[] _normals;
        private Color32[] _colors;
        private Vector2[] _uvs;
        private int[] _triangles;

        private int[] _lastWheelMarkIndex;
        private Vector3[] _lastWheelPos;

        public void Initialize(int wheelCount)
        {
            _marks = new MarkSection[MaxMarks];
            _lastWheelMarkIndex = new int[wheelCount];
            _lastWheelPos = new Vector3[wheelCount];
            for (int i = 0; i < wheelCount; i++)
                _lastWheelMarkIndex[i] = -1;

            _mesh = new Mesh { name = "PVVT_SkidmarksMesh" };
            _mesh.MarkDynamic();

            _vertices = new Vector3[MaxMarks * 4];
            _normals = new Vector3[MaxMarks * 4];
            _colors = new Color32[MaxMarks * 4];
            _uvs = new Vector2[MaxMarks * 4];
            _triangles = new int[MaxMarks * 6];

            var mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = _mesh;

            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null)
            {
                var mat = new Material(shader) { name = "PVVT_SkidmarkMat" };
                mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 2450;
                mr.sharedMaterial = mat;
            }
        }

        public void SampleWheel(int wheelIndex, WheelCollider wc, SurfaceType surface, float speedKmh)
        {
            if (_marks == null || wheelIndex < 0 || wheelIndex >= _lastWheelMarkIndex.Length || wc == null)
                return;

            if (!wc.GetGroundHit(out WheelHit hit))
            {
                _lastWheelMarkIndex[wheelIndex] = -1;
                return;
            }

            float slip = Mathf.Abs(hit.forwardSlip) + Mathf.Abs(hit.sidewaysSlip);
            bool offRoad = surface != SurfaceType.Asphalt;
            bool shouldDraw = offRoad ? (speedKmh > 2.0f) : (slip > 0.36f && speedKmh > 3.0f);

            if (!shouldDraw)
            {
                _lastWheelMarkIndex[wheelIndex] = -1;
                return;
            }

            Vector3 pos = hit.point + hit.normal * GroundOffset;
            int lastIdx = _lastWheelMarkIndex[wheelIndex];

            if (lastIdx != -1 && Vector3.Distance(pos, _lastWheelPos[wheelIndex]) < MinStepDist)
                return;

            Color32 col = GetTrackColor(surface, slip);
            _lastWheelMarkIndex[wheelIndex] = AddSkidMark(pos, hit.normal, col, lastIdx, wc.transform.right);
            _lastWheelPos[wheelIndex] = pos;
        }

        private static Color32 GetTrackColor(SurfaceType surface, float slip)
        {
            byte alpha;
            switch (surface)
            {
                case SurfaceType.Mud:
                    alpha = (byte)Mathf.Clamp(135 + slip * 70f, 120, 210);
                    return new Color32(28, 20, 12, alpha);
                case SurfaceType.Dirt:
                    alpha = (byte)Mathf.Clamp(95 + slip * 60f, 80, 170);
                    return new Color32(62, 44, 26, alpha);
                case SurfaceType.Gravel:
                    alpha = (byte)Mathf.Clamp(85 + slip * 55f, 70, 155);
                    return new Color32(55, 52, 48, alpha);
                default:
                    alpha = (byte)Mathf.Clamp((slip - 0.3f) * 220f, 55, 205);
                    return new Color32(14, 14, 16, alpha);
            }
        }

        private int AddSkidMark(Vector3 pos, Vector3 normal, Color32 color, int lastIndex, Vector3 fallbackRight)
        {
            int curIdx = _markCount;
            _markCount = (_markCount + 1) % MaxMarks;

            ref MarkSection cur = ref _marks[curIdx];
            cur.Normal = normal;
            cur.Color = color;
            cur.LastIndex = lastIndex;

            Vector3 sideDir;
            if (lastIndex >= 0 && lastIndex < MaxMarks)
            {
                Vector3 prevCenter = (_marks[lastIndex].PosL + _marks[lastIndex].PosR) * 0.5f;
                Vector3 dir = pos - prevCenter;
                sideDir = Vector3.Cross(dir, normal);
                if (sideDir.sqrMagnitude < 0.0001f) sideDir = fallbackRight;
                sideDir.Normalize();
            }
            else
            {
                sideDir = fallbackRight.normalized;
            }

            cur.PosL = pos - sideDir * (MarkWidth * 0.5f);
            cur.PosR = pos + sideDir * (MarkWidth * 0.5f);

            if (lastIndex >= 0 && lastIndex < MaxMarks)
            {
                MarkSection prev = _marks[lastIndex];
                int vIdx = curIdx * 4;
                int tIdx = curIdx * 6;

                _vertices[vIdx + 0] = prev.PosL;
                _vertices[vIdx + 1] = prev.PosR;
                _vertices[vIdx + 2] = cur.PosL;
                _vertices[vIdx + 3] = cur.PosR;

                _normals[vIdx + 0] = prev.Normal;
                _normals[vIdx + 1] = prev.Normal;
                _normals[vIdx + 2] = cur.Normal;
                _normals[vIdx + 3] = cur.Normal;

                _colors[vIdx + 0] = prev.Color;
                _colors[vIdx + 1] = prev.Color;
                _colors[vIdx + 2] = cur.Color;
                _colors[vIdx + 3] = cur.Color;

                _uvs[vIdx + 0] = new Vector2(0f, 0f);
                _uvs[vIdx + 1] = new Vector2(1f, 0f);
                _uvs[vIdx + 2] = new Vector2(0f, 1f);
                _uvs[vIdx + 3] = new Vector2(1f, 1f);

                _triangles[tIdx + 0] = vIdx + 0;
                _triangles[tIdx + 1] = vIdx + 2;
                _triangles[tIdx + 2] = vIdx + 1;
                _triangles[tIdx + 3] = vIdx + 1;
                _triangles[tIdx + 4] = vIdx + 2;
                _triangles[tIdx + 5] = vIdx + 3;

                _meshDirty = true;
            }

            return curIdx;
        }

        private void LateUpdate()
        {
            if (!_meshDirty || _mesh == null) return;
            _meshDirty = false;

            _mesh.Clear();
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.colors32 = _colors;
            _mesh.uv = _uvs;
            _mesh.triangles = _triangles;
            _mesh.RecalculateBounds();
        }
    }
}
