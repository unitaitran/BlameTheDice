using System;
using System.Collections.Generic;
using Saban.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Saban.Combat
{
    /// <summary>Opt-in art comparison. This mesh is scenery, not a navigation surface.</summary>
    public sealed partial class CombatFieldView
    {
        private static bool LandscapePreview => Debug.isDebugBuild &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-saban-landscape-preview") >= 0;
        private static Material valleyPaint;
        private const float ValleyPadding = 52f;

        private readonly struct PaintTrail
        {
            public readonly Vector2 Start, Delta;
            public readonly float InverseLengthSquared, HalfWidth;
            public PaintTrail(Vector2 start, Vector2 end, float halfWidth)
            {
                Start = start;
                Delta = end - start;
                InverseLengthSquared = 1f / Mathf.Max(.001f, Delta.sqrMagnitude);
                HalfWidth = halfWidth;
            }

            public float Distance(Vector2 p)
            {
                Vector2 v = p - Start;
                return (v - Delta * Mathf.Clamp01(Vector2.Dot(v, Delta) * InverseLengthSquared)).sqrMagnitude;
            }
        }

        private void BuildValleyScenery(CombatMap map)
        {
            const int sx = 111, sz = 88;
            var verts = new Vector3[(sx + 1) * (sz + 1)];
            var uv = new Vector2[verts.Length];
            var triangles = new int[sx * sz * 6];
            Vector2 span = map.Size + Vector2.one * (2f * ValleyPadding);
            for (int z = 0; z <= sz; z++)
            for (int x = 0; x <= sx; x++)
            {
                Vector2 st = new Vector2(x / (float)sx, z / (float)sz);
                Vector2 p = Vector2.Scale(st, span) - Vector2.one * ValleyPadding;
                int i = z * (sx + 1) + x;
                verts[i] = OnBoard(p, ValleyHeight(p, map.Size));
                uv[i] = st;
            }
            for (int z = 0, n = 0; z < sz; z++)
            for (int x = 0; x < sx; x++)
            {
                int a = z * (sx + 1) + x, b = a + 1, c = a + sx + 1, d = c + 1;
                triangles[n++] = a; triangles[n++] = c; triangles[n++] = b;
                triangles[n++] = b; triangles[n++] = c; triangles[n++] = d;
            }

            var landscape = new GameObject("Valley terrain · visual only");
            landscape.transform.SetParent(transform, false);
            var mesh = new Mesh { name = landscape.name, vertices = verts, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            landscape.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = landscape.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = valleyPaint != null ? valleyPaint : valleyPaint = CreateValleyPaint(map, span);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;

            var wood = new MeshBuilder();
            var nearWood = new MeshBuilder();
            var understory = new MeshBuilder();
            var bark = new Color32(77, 63, 47, 255);
            var leafShade = new Color32(38, 76, 57, 255);
            var leafLit = new Color32(69, 113, 76, 255);
            for (int i = 0; i < 104; i++)
            {
                float t = MeshBuilder.Hash(i * 139 + 911);
                float offset = 6.1f + 13.7f * MeshBuilder.Hash(i * 113 + 83);
                int side = i % 4;
                Vector2 p = side == 0 ? new Vector2(-offset, Mathf.Lerp(-7, map.Size.y + 7, t))
                    : side == 1 ? new Vector2(map.Size.x + offset, Mathf.Lerp(-7, map.Size.y + 7, t))
                    : side == 2 ? new Vector2(Mathf.Lerp(-9, map.Size.x + 9, t), -offset)
                    : new Vector2(Mathf.Lerp(-9, map.Size.x + 9, t), map.Size.y + offset);
                if (Mathf.Abs(p.x - 28f) < 2.3f) continue;
                float y = ValleyHeight(p, map.Size);
                MeshBuilder layer = offset < 10f ? nearWood : wood;
                layer.Frame = understory.Frame = Matrix4x4.Translate(Vector3.up * (y - .018f));
                int seed = i * 71 + 39;
                float h = 1.9f + 1.45f * MeshBuilder.Hash(seed);
                GrowWoodlandTree(layer, p, h, seed, bark, leafShade, leafLit);
                GrowGrass(understory, p + new Vector2(.48f, -.38f), seed);
                if (i % 4 == 0)
                    understory.Sphere(new Color32(91, 94, 73, 255), OnBoard(p + new Vector2(-.84f, .31f), .21f),
                        new Vector3(.62f, .30f, .43f), Quaternion.Euler(6, seed % 83, 0), .18f, seed);
            }
            nearWood.Emit("Near forest edge", transform);
            wood.Emit("Forest beyond playable field", transform, false);
            understory.Emit("Valley verge details", transform, false);

            // Three low stone clumps mark the south-east approach without adding a gameplay obstacle.
            var wayfinding = new MeshBuilder();
            var trail = DienBienLayout.BaseApproach(map, 2);
            if (trail.Count >= 2)
            {
                Vector2 a = trail[trail.Count - 2], b = trail[trail.Count - 1];
                Vector2 toward = (b - a).normalized;
                Vector2 flank = new Vector2(toward.y, -toward.x);
                Vector2 shoulder = Vector2.Lerp(a, b, .62f) + flank * 1.55f;
                if (map.IsWalkable(shoulder))
                {
                    var stone = new Color32(106, 103, 79, 255);
                    var pale = new Color32(139, 132, 102, 255);
                    wayfinding.Sphere(stone, OnBoard(shoulder, .28f),
                        new Vector3(.50f, .34f, .43f), Quaternion.Euler(7, 39, -12), .18f, 27);
                    wayfinding.Sphere(pale, OnBoard(shoulder + flank * .57f, .17f),
                        new Vector3(.34f, .24f, .37f), Quaternion.Euler(0, 17, 12), .19f, 42);
                    wayfinding.Sphere(stone, OnBoard(shoulder - toward * .47f + flank * .40f, .12f),
                        new Vector3(.25f, .17f, .29f), Quaternion.Euler(6, 83, 0), .18f, 55);
                    GrowGrass(wayfinding, shoulder - toward * .59f, 211);
                }
            }
            wayfinding.Emit("South-east track landmark", transform);
        }

        private void BeginValleyProof()
        {
            if (!Debug.isDebugBuild || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-saban-landscape-capture");
            if (i < 0 || i + 1 >= args.Length || args[i + 1].StartsWith("-", StringComparison.Ordinal)) return;
            StartCoroutine(CaptureValleyProof(args[i + 1]));
        }

        private System.Collections.IEnumerator CaptureValleyProof(string directory)
        {
            // Windowless QA still renders the real gameplay camera into an explicit render target.
            // Lock the framing for both variants; normal games never enter this diagnostic.
            yield return new WaitForSecondsRealtime(.65f);
            var rig = transform.parent != null ? transform.parent.GetComponentInChildren<CombatCamera>() : null;
            if (rig == null) yield break;
            Camera camera = rig.GetComponent<Camera>();
            rig.Look(new Vector2(44, 13), 38);
            yield return null;
            string path = System.IO.Path.GetFullPath(directory);
            System.IO.Directory.CreateDirectory(path);
            string variant = woodland != null ? "woodland" : LandscapePreview ? "landscape" : "legacy";
            var meshes = GetComponentsInChildren<MeshFilter>(true);
            var materials = new HashSet<Material>();
            long bytes = 0, triangles = 0;
            foreach (var mesh in meshes)
            {
                var m = mesh.sharedMesh;
                if (m == null) continue;
                bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m);
                for (int s=0; s<m.subMeshCount; s++) triangles += m.GetIndexCount(s)/3;
                var renderer = mesh.GetComponent<MeshRenderer>();
                if (renderer != null) materials.Add(renderer.sharedMaterial);
            }
            long textures = 0;
            foreach (var material in materials)
            {
                if (material == null) continue;
                if (material.HasProperty("_Wash") && material.GetFloat("_Ground") > .5f)
                {
                    textures += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(material.GetTexture("_Wash"));
                    textures += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(material.GetTexture("_Brush"));
                }
                else if (material == valleyPaint && material.mainTexture != null)
                    textures += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(material.mainTexture);
            }
            Debug.Log($"[Saban Landscape] {variant} filters={meshes.Length} materials={materials.Count} triangles={triangles} meshBytes={bytes} terrainTextureBytes={textures}");
            for (int warm=0; warm<7; warm++) yield return null;
            var sample = new float[36];
            for (int n=0; n<sample.Length; n++) { yield return null; sample[n] = Time.unscaledDeltaTime*1000; }
            Array.Sort(sample);
            Debug.Log($"[Saban Landscape] {variant} camera frames={sample.Length} median={sample[18]:F2} ms p95={sample[34]:F2} ms vSync={QualitySettings.vSyncCount} cap={Application.targetFrameRate}");

            bool all = Array.IndexOf(Environment.GetCommandLineArgs(), "-saban-landscape-all") >= 0;
            int count = all ? 3 + builtFor.Map.Bases.Count : 1;
            int width = Screen.width, height = Screen.height;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(width,height,TextureFormat.RGB24,false);
            var request = new RenderPipeline.StandardRequest {destination=target};
            try
            {
                for (int n=0; n<count; n++)
                {
                    Vector2 focus = n==0 ? new Vector2(44,13) : n==1 ? new Vector2(45,9) :
                        n==2 ? new Vector2(28,18) : builtFor.Map.Bases[n-3];
                    float distance = n==0 ? 38 : n==1 ? 16 : n==2 ? 36 : 23;
                    rig.Look(focus,distance);
                    yield return null;
                    RenderTexture prior = RenderTexture.active;
                    try
                    {
                        var timer = System.Diagnostics.Stopwatch.StartNew();
                        RenderPipeline.SubmitRenderRequest(camera,request);
                        RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0,0,width,height),0,0);
                        pixels.Apply(false,false);
                        timer.Stop();
                        Color center = pixels.GetPixel(width/2,height/2);
                        if (center.r+center.g+center.b<.015f)
                        {
                            Debug.LogWarning("[Saban Landscape] black probe discarded");
                            yield break;
                        }
                        string suffix = n==0 ? "" : n==1 ? "-bend" : n==2 ? "-overview" : $"-camp-{n-2}";
                        string file = $"{variant}-{width}x{height}{suffix}.png";
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(path,file),pixels.EncodeToPNG());
                        Debug.Log($"[Saban Landscape] {file} x={focus.x} z={focus.y} d={distance} render+read={timer.Elapsed.TotalMilliseconds:F2} ms");
                    }
                    finally { RenderTexture.active = prior; }
                }
            }
            finally
            {
                RenderTexture.ReleaseTemporary(target);
                Destroy(pixels);
            }
        }

        private static float Outside(Vector2 p, Vector2 size)
        {
            Vector2 q = Vector2.Max(-p, p - size);
            return Mathf.Max(q.x, q.y);
        }

        private static float ValleyHeight(Vector2 p, Vector2 size)
        {
            float outside = Outside(p, size);
            float ridge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.4f, 18f, outside));
            float river = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.35f, 4.2f, Mathf.Abs(p.x - 28f)));
            return -.01f + ridge * river * (Mathf.PerlinNoise(p.x * .049f + 6.7f, p.y * .063f + 7.4f) * 4.2f - .65f);
        }

        private static Material CreateValleyPaint(CombatMap map, Vector2 span)
        {
            const int width = 1280, height = 1024;
            var trails = new List<PaintTrail>();
            void Lane(float x, float z, float x2, float z2, float w) =>
                trails.Add(new PaintTrail(new Vector2(x, z), new Vector2(x2, z2), w));
            Lane(1, 18, 55, 18, 1.05f);
            Lane(11.5f, 27, 44.5f, 27, .65f);
            Lane(10, 10, 46, 10, .70f);
            for (int i = 0; i < map.Bases.Count; i++)
            {
                var trail = DienBienLayout.BaseApproach(map, i);
                for (int j = 1; j < trail.Count; j++)
                    trails.Add(new PaintTrail(trail[j - 1], trail[j], .68f));
            }
            PaintTrail[] roads = trails.ToArray();
            var earthDark = (Color)new Color32(88, 107, 67, 255);
            var earthLight = (Color)new Color32(138, 142, 88, 255);
            var edge = (Color)new Color32(56, 83, 62, 255);
            var dirt = (Color)new Color32(175, 145, 101, 255);
            var gravel = (Color)new Color32(120, 110, 82, 255);
            var water = (Color)new Color32(52, 113, 112, 255);
            var shallow = (Color)new Color32(116, 160, 134, 255);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Vector2 point = new Vector2((x + .5f) * span.x / width - ValleyPadding,
                    (y + .5f) * span.y / height - ValleyPadding);
                float macro = Mathf.PerlinNoise(point.x * .165f + 23f, point.y * .132f + 37f);
                float fine = Mathf.PerlinNoise(point.x * .64f + 53f, point.y * .67f + 97f);
                float grain = MeshBuilder.Hash(x + y * width + 431);
                float outside = Outside(point, map.Size);
                Color ground = Color.Lerp(earthDark, earthLight, .21f + .65f * macro) * (.84f + .23f * fine + .08f * grain);
                ground = Color.Lerp(ground, edge * (.80f + .24f * macro + .12f * fine),
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.38f, 6.2f, outside)));
                float d = 2f;
                if (outside < .8f)
                {
                    foreach (var road in roads)
                    {
                        float ds = road.Distance(point);
                        if (ds < 3.6f) d = Mathf.Min(d, Mathf.Sqrt(ds) - road.HalfWidth);
                    }
                    float banks = Mathf.Abs(point.x - 28f);
                    // Irregular cultivated patches, not repeating square tiles. Keep them subdued around the objectives.
                    if (d > .34f && banks > 2.6f && Mathf.Abs(point.y - 18) > 3.4f)
                    {
                        float crop = Mathf.PerlinNoise(point.x * .115f + 76f, point.y * .32f + 21f);
                        float rows = .5f + .5f * Mathf.Sin(point.x * 12.4f + point.y * 1.5f + macro * 4.7f);
                        ground = Color.Lerp(ground, earthLight * (.91f + rows * .11f),
                            Mathf.InverseLerp(.55f, .79f, crop) * Mathf.InverseLerp(.34f, .92f, d) * .58f);
                    }
                    ground = Color.Lerp(ground, gravel * (.87f + .24f * macro + .16f * fine),
                        1 - Mathf.InverseLerp(-.11f, .33f, d + (fine - .5f) * .37f));
                    ground = Color.Lerp(ground, dirt * (.82f + .20f * macro + .17f * fine + .08f * grain),
                        1 - Mathf.InverseLerp(-.24f, .05f, d + (fine - .5f) * .40f));
                }

                float channel = Mathf.Abs(point.x - 28f + Mathf.Clamp01(outside / 5f) * Mathf.Sin(point.y * .28f) * .42f);
                Color flowing = Color.Lerp(water, shallow, Mathf.InverseLerp(.48f, 1.28f, channel) * .67f);
                float ripples = Mathf.PerlinNoise(point.x * 2.7f + 121f, point.y * .32f + 80f);
                flowing *= .89f + macro * .20f + ripples * .14f;
                ground = Color.Lerp(ground, gravel, (1f - Mathf.InverseLerp(1.19f, 1.62f, channel)) * .81f);
                ground = Color.Lerp(ground, flowing, 1f - Mathf.InverseLerp(1.16f, 1.31f, channel + (fine - .5f) * .11f));
                ground.a = 1;
                pixels[y * width + x] = ground;
            }
            var paint = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = "Valley terrain paint", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear, anisoLevel = 8
            };
            paint.SetPixels32(pixels);
            paint.Apply(true, true);
            return Palette.Textured(paint, .06f);
        }
    }
}
