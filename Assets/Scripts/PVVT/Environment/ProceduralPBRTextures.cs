using UnityEngine;

namespace PVVT.Environment
{
    /// <summary>
    /// Generates procedural PBR textures (Albedo, Normal Map, Smoothness) at runtime
    /// so URP Lit materials exhibit realistic specular highlights, surface relief, and reflections.
    /// </summary>
    public static class ProceduralPBRTextures
    {
        public static Material CreatePbrMaterial(
            string name,
            Color baseColor,
            Color accentColor,
            float metallic,
            float smoothness,
            float bumpScale,
            int resolution,
            float noiseScale,
            bool isMudOrWet = false,
            bool isArmorPlate = false,
            Vector2? tiling = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var mat = new Material(shader) { name = name };

            Texture2D albedo = GenerateAlbedo(resolution, baseColor, accentColor, noiseScale, isMudOrWet, isArmorPlate);
            Texture2D normal = GenerateNormalMap(resolution, noiseScale, bumpScale, isArmorPlate);

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

            if (mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (tiling.HasValue)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
                if (mat.HasProperty("_BumpMap")) mat.SetTextureScale("_BumpMap", tiling.Value);
            }

            return mat;
        }

        private static Texture2D GenerateAlbedo(
            int size, Color baseCol, Color accentCol, float scale, bool isWet, bool isArmor)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;

                    float n1 = Mathf.PerlinNoise(u * scale, v * scale);
                    float n2 = Mathf.PerlinNoise(u * scale * 3.7f + 13.1f, v * scale * 3.7f + 7.3f);
                    float n = n1 * 0.65f + n2 * 0.35f;

                    Color c = Color.Lerp(baseCol, accentCol, n);

                    if (isArmor)
                    {
                        // Subtle panel seams & tactical wear
                        bool seamX = (x % (size / 2)) < 2;
                        bool seamY = (y % (size / 2)) < 2;
                        if (seamX || seamY)
                            c *= 0.72f;
                    }
                    else if (isWet && n > 0.62f)
                    {
                        // Darker wet puddles
                        c *= 0.68f;
                    }

                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }

        private static Texture2D GenerateNormalMap(int size, float scale, float strength, bool isArmor)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            float[] heights = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float h = Mathf.PerlinNoise(u * scale * 2.2f, v * scale * 2.2f) * 0.7f
                            + Mathf.PerlinNoise(u * scale * 6.5f + 5.2f, v * scale * 6.5f + 9.1f) * 0.3f;

                    if (isArmor && ((x % (size / 2)) < 2 || (y % (size / 2)) < 2))
                        h *= 0.4f;

                    heights[y * size + x] = h;
                }
            }

            Color[] pixels = new Color[size * size];
            float s = Mathf.Clamp(strength * 2.5f, 0.5f, 4.0f);
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;

                    float dx = (heights[y * size + xp] - heights[y * size + xm]) * s;
                    float dy = (heights[yp * size + x] - heights[ym * size + x]) * s;

                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }
    }
}
