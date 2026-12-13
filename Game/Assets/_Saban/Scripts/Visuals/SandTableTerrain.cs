using UnityEngine;

namespace Saban.Visuals
{
    /// <summary>
    /// Draws a top-down sand-table view inspired by the Điện Biên basin: a long north–south valley floor of rice
    /// paddies with the Nậm Rốm river, low hills on the valley's east side and forested ridges on both flanks, with
    /// hill shading and contour lines. Purely procedural and deterministic, so every player sees the same table.
    /// This is a presentation backdrop only; the gameplay map is built in step 10.
    /// </summary>
    public static class SandTableTerrain
    {
        public const int Width = 1024, Height = 576;
        private const float Aspect = (float)Width / Height;
        private const float ContourStep = 0.045f;

        private static Texture2D texture, albedo;

        // Low hills inside the basin: offset east of the valley centre (u), north position (v), radius, height.
        private static readonly Vector4[] Hills =
        {
            new Vector4(0.046f, 0.55f, 0.020f, 0.11f), new Vector4(0.062f, 0.50f, 0.016f, 0.085f),
            new Vector4(0.052f, 0.61f, 0.022f, 0.095f), new Vector4(0.078f, 0.57f, 0.015f, 0.07f),
            new Vector4(0.035f, 0.45f, 0.013f, 0.06f), new Vector4(-0.052f, 0.73f, 0.018f, 0.075f),
            new Vector4(0.020f, 0.27f, 0.016f, 0.06f), new Vector4(-0.040f, 0.38f, 0.012f, 0.05f)
        };

        /// <summary>Top-down map with baked hill shading, for 2D screens.</summary>
        public static Texture2D Texture => texture != null ? texture : texture = Build(true);

        /// <summary>Unshaded colours for the 3D table, which gets its shading from real lights.</summary>
        public static Texture2D Albedo => albedo != null ? albedo : albedo = Build(false);

        /// <summary>Centre of basin hill <paramref name="index"/> in map coordinates (used for neutral objectives).</summary>
        public static Vector2 HillPosition(int index)
        {
            Vector4 hill = Hills[index];
            return new Vector2(ValleyCentre(hill.y) + hill.x, hill.y);
        }

        /// <summary>Terrain height (0 valley floor … ~1 high ridge) at map coordinates; rim is 0 on the valley floor.</summary>
        public static float Sample(float u, float v, out float rim)
        {
            float centre = ValleyCentre(v), half = HalfWidth(v);
            float px = u * Aspect, py = v;
            float d = Mathf.Abs(u - centre) / half;
            rim = Smooth(0.85f, 2.2f, d);
            float ridged = Ridged(px * 4.2f + 11.3f, py * 4.2f + 3.7f);
            float h = Mathf.Pow(rim, 1.25f) * (0.3f + 0.62f * ridged)
                      + 0.12f * rim * Fbm(px * 2.6f + 40f, py * 2.6f + 9f, 3)
                      + 0.16f * Smooth(1.6f, 4.5f, d)
                      + 0.018f * (1 - rim) * Fbm(px * 22f + 5f, py * 22f + 2f, 2);
            foreach (Vector4 hill in Hills)
            {
                float hx = (centre + hill.x) * Aspect - px, hy = hill.y - py;
                h += hill.w * Mathf.Exp(-(hx * hx + hy * hy) / (2 * hill.z * hill.z));
            }
            return h;
        }

        public static bool IsWater(float u, float v) =>
            Mathf.Abs(u - RiverCentre(v)) < RiverHalfWidth(v) || LakeDepth(u * Aspect, v) > 0;

        /// <summary>Valley centre line (u, west→east) at a given north coordinate v.</summary>
        public static float ValleyCentre(float v) =>
            0.5f + 0.032f * Mathf.Sin(v * 3.0f + 0.4f) + 0.011f * Mathf.Sin(v * 8.1f + 1.3f);

        public static float RiverCentre(float v) =>
            ValleyCentre(v) - 0.012f + 0.010f * Mathf.Sin(v * 21f + 0.5f) + 0.005f * Mathf.Sin(v * 47f);

        public static float RiverHalfWidth(float v) => Mathf.Lerp(0.0060f, 0.0034f, v);

        public static Vector2 LakePosition(float angle, float radius)
        {
            float x = Mathf.Cos(angle) * 0.05f;
            float y = Mathf.Sin(angle) * 0.032f;
            float edge = Mathf.Sqrt(LakeEdge(0.645f * Aspect + x, 0.86f + y));
            return new Vector2(0.645f + x / Aspect * radius * edge, 0.86f + y * radius * edge);
        }

        /// <summary>
        /// Normalised map position (0..1, origin bottom-left) of spawn ring index 0–5, clockwise from north. The ring
        /// matches <c>SpawnLayout</c>'s six positions; the real base layout arrives with the step 10 map.
        /// </summary>
        public static Vector2 BasePosition(int index)
        {
            float angle = Mathf.PI / 2 - index * Mathf.PI / 3;
            float v = 0.54f + 0.28f * Mathf.Sin(angle);
            return new Vector2(ValleyCentre(v) + 0.150f * Mathf.Cos(angle), v);
        }

        private static float HalfWidth(float v)
        {
            float w = 0.092f + 0.02f * Mathf.Sin(v * 4.2f + 0.7f);
            w *= Mathf.Lerp(0.5f, 1f, Smooth(1.0f, 0.8f, v)); // pinches shut in the north
            w *= Mathf.Lerp(0.72f, 1f, Smooth(0f, 0.18f, v));
            return w;
        }

        private static Texture2D Build(bool shaded)
        {
            var heights = new float[Width * Height];
            var rims = new float[Width * Height];
            for (int j = 0; j < Height; j++)
            {
                float v = (j + 0.5f) / Height;
                for (int i = 0; i < Width; i++)
                {
                    float u = (i + 0.5f) / Width;
                    float h = Sample(u, v, out float rim);
                    heights[j * Width + i] = h;
                    rims[j * Width + i] = rim;
                }
            }

            var pixels = new Color32[Width * Height];
            var light = new Vector3(-0.62f, 0.62f, 0.48f).normalized;
            for (int j = 0; j < Height; j++)
            {
                float v = (j + 0.5f) / Height;
                float river = RiverCentre(v), road = ValleyCentre(v) + 0.03f + 0.006f * Mathf.Sin(v * 13f + 2f);
                float riverWidth = RiverHalfWidth(v) * Width;
                for (int i = 0; i < Width; i++)
                {
                    int k = j * Width + i;
                    float u = (i + 0.5f) / Width;
                    float px = u * Aspect, py = v;
                    float h = heights[k], rim = rims[k];

                    Color c = Ground(i, j, px, py, h, rim);

                    float riverDistance = Mathf.Abs(u - river) * Width;
                    float roadDistance = Mathf.Abs(u - road) * Width;
                    float lakeDepth = LakeDepth(px, py);
                    if (rim < 0.55f && riverDistance > riverWidth + 2)
                        c = Color.Lerp(c, new Color32(221, 187, 124, 255), 1 - Smooth(1.4f, 3.4f, roadDistance));
                    if (riverDistance < riverWidth + 3.5f)
                        c = Color.Lerp(c, new Color32(101, 151, 85, 255), 0.5f * (1 - Smooth(riverWidth, riverWidth + 3.5f, riverDistance)));

                    // Hill shading from the north-west.
                    int i0 = Mathf.Max(i - 1, 0), i1 = Mathf.Min(i + 1, Width - 1);
                    int j0 = Mathf.Max(j - 1, 0), j1 = Mathf.Min(j + 1, Height - 1);
                    float dx = (heights[j * Width + i1] - heights[j * Width + i0]) * 90f;
                    float dy = (heights[j1 * Width + i] - heights[j0 * Width + i]) * 90f;
                    var normal = new Vector3(-dx, -dy, 1).normalized;
                    float shade = Mathf.Clamp(1 + 1.15f * (Vector3.Dot(normal, light) - light.z), 0.5f, 1.35f);
                    if (shaded) c *= shade;

                    if (riverDistance < riverWidth || lakeDepth > 0)
                    {
                        float depth = Mathf.Max(lakeDepth, 1 - riverDistance / riverWidth);
                        c = Color.Lerp(new Color32(120, 209, 183, 255), new Color32(56, 155, 188, 255), depth);
                    }
                    else if (h > 0.035f)
                    {
                        int level = Mathf.FloorToInt(h / ContourStep);
                        int right = Mathf.FloorToInt(heights[j * Width + i1] / ContourStep);
                        int up = Mathf.FloorToInt(heights[j1 * Width + i] / ContourStep);
                        if (level != right || level != up)
                            c *= Mathf.Max(level, Mathf.Max(right, up)) % 5 == 0 ? (shaded ? 0.66f : 0.8f)
                                : (shaded ? 0.82f : 0.92f);
                    }

                    c *= 0.98f + 0.04f * Hash(i, j);
                    if (shaded)
                    {
                        if (i % 64 == 0 || j % 64 == 0) c *= 0.9f;
                        float ex = (u - 0.5f) * 2, ey = (v - 0.5f) * 2;
                        c *= 1 - 0.38f * Smooth(0.55f, 1.45f, Mathf.Sqrt(ex * ex * 0.8f + ey * ey));
                    }
                    c.a = 1;
                    pixels[k] = c;
                }
            }

            var result = new Texture2D(Width, Height, TextureFormat.RGBA32, !shaded)
            {
                name = shaded ? "Sand table map" : "Sand table albedo",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = shaded ? FilterMode.Bilinear : FilterMode.Trilinear,
                anisoLevel = 4
            };
            result.SetPixels32(pixels);
            result.Apply(!shaded, true);
            return result;
        }

        private static Color Ground(int i, int j, float px, float py, float h, float rim)
        {
            Color grass = new Color32(143, 179, 97, 255);
            Color forest = new Color32(82, 140, 85, 255);
            Color canopy = new Color32(114, 159, 92, 255);
            Color rock = new Color32(171, 161, 119, 255);

            Color c;
            if (h < 0.14f)
                c = grass;
            else if (h < 0.32f)
                c = Color.Lerp(grass, forest, Smooth(0.14f, 0.32f, h));
            else
                c = forest;
            // Tree canopy mottling on the slopes.
            float mottle = Fbm(px * 60f, py * 60f, 2);
            c = Color.Lerp(c, canopy, Smooth(0.18f, 0.4f, h) * mottle * 0.9f);
            c = Color.Lerp(c, rock, Smooth(0.74f, 0.98f, h) * (0.6f + 0.4f * mottle));

            // Rice paddies on the flat valley floor: small plots with lighter bunds between them.
            float paddy = 1 - Smooth(0.12f, 0.42f, rim);
            if (paddy > 0 && h < 0.1f)
            {
                float angle = 0.32f + 0.5f * (Mathf.PerlinNoise(px * 1.7f + 3f, py * 1.7f) - 0.5f);
                float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle);
                float x = i * ca - j * sa, y = i * sa + j * ca;
                float cellX = x / 12f, cellY = y / 9f;
                int cx = Mathf.FloorToInt(cellX), cy = Mathf.FloorToInt(cellY);
                float pick = Hash(cx * 7 + 3, cy * 13 + 1) * 0.6f + Mathf.PerlinNoise(px * 17f, py * 13f) * 0.4f;
                Color plot = pick < 0.36f ? new Color32(119, 169, 89, 255)
                    : pick < 0.58f ? new Color32(153, 187, 101, 255)
                    : pick < 0.77f ? new Color32(182, 197, 113, 255)
                    : new Color32(220, 190, 112, 255);
                float fx = cellX - cx, fy = cellY - cy;
                plot *= 0.96f + 0.07f * Mathf.Sin(fx * Mathf.PI * 6f);
                if (fx < 0.10f || fy < 0.13f) plot = Color.Lerp(plot, new Color32(214, 189, 130, 255), 0.48f);
                c = Color.Lerp(c, plot, paddy * Smooth(0.1f, 0.06f, h));
            }
            return c;
        }

        private static float LakeDepth(float px, float py)
        {
            float dx = (px - 0.645f * Aspect) / 0.05f, dy = (py - 0.86f) / 0.032f;
            return 1 - Mathf.Sqrt((dx * dx + dy * dy) / LakeEdge(px, py));
        }

        private static float LakeEdge(float px, float py) =>
            1 + 0.35f * (Mathf.PerlinNoise(px * 18f, py * 18f) - 0.5f);

        private static float Fbm(float x, float y, int octaves)
        {
            float sum = 0, amplitude = 0.5f, norm = 0;
            for (int o = 0; o < octaves; o++)
            {
                sum += amplitude * Mathf.PerlinNoise(x, y);
                norm += amplitude;
                x = x * 2.03f + 17.1f;
                y = y * 2.03f + 5.3f;
                amplitude *= 0.5f;
            }
            return sum / norm;
        }

        private static float Ridged(float x, float y)
        {
            float sum = 0, amplitude = 0.55f, norm = 0;
            for (int o = 0; o < 5; o++)
            {
                float n = 1 - Mathf.Abs(Mathf.PerlinNoise(x, y) * 2 - 1);
                sum += amplitude * n * n;
                norm += amplitude;
                x = x * 2.1f + 9.7f;
                y = y * 2.1f + 3.1f;
                amplitude *= 0.5f;
            }
            return sum / norm;
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        private static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3 - 2 * t);
        }
    }
}
