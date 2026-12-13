using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Saban.Visuals
{
    /// <summary>One base owner shown on the table; presentation data copied from the lobby snapshot.</summary>
    public readonly struct BaseOwner
    {
        public readonly int SpawnPoint, Slot, General;
        public readonly bool IsLocal;

        public BaseOwner(int spawnPoint, int slot, int general, bool isLocal)
        {
            SpawnPoint = spawnPoint;
            Slot = slot;
            General = general;
            IsLocal = isLocal;
        }
    }

    public enum DioramaView { Home, Lobby, Match }

    /// <summary>
    /// A 3D toy sand table of the Điện Biên basin: sand heaped in a wooden tray, painted paddies and river, low-poly
    /// forest, stilt houses, rocks, six bases with sandbags and flags, and three neutral hill posts. Built in code
    /// from the same height function as the 2D map so both views agree. Presentation only; step 10 adds gameplay.
    /// </summary>
    public sealed class SandTableDiorama : MonoBehaviour
    {
        public const float TableWidth = 32f, TableDepth = 18f, HeightScale = 3.4f;
        private const int GridX = 224, GridZ = 126;
        private static readonly float[] BridgeLatitudes = { 0.16f, 0.44f, 0.69f };

        private static readonly Color32 SandSide = new Color32(218, 186, 125, 255);
        private static readonly Color32 SandDark = new Color32(186, 149, 94, 255);
        private static readonly Color32 WoodFrame = new Color32(168, 105, 64, 255);
        private static readonly Color32 WoodDark = new Color32(110, 72, 49, 255);
        private static readonly Color32 SandbagColor = new Color32(224, 192, 132, 255);
        private static readonly Color32 Earth = new Color32(165, 116, 71, 255);

        private Camera view;
        private Transform basesRoot, ownersRoot;
        private DioramaView mode = DioramaView.Home;
        private float modeBlend = 1;
        private Vector3 fromPosition, fromTarget;
        private string ownersKey;

        public Camera View => view;

        public static SandTableDiorama Create()
        {
            var root = new GameObject("Sand table diorama");
            var diorama = root.AddComponent<SandTableDiorama>();
            diorama.Build();
            return diorama;
        }

        /// <summary>Map coordinates (0..1, v northward) to a point on the table surface.</summary>
        public static Vector3 ToWorld(Vector2 map)
        {
            float h = TableHeight(map.x, map.y);
            return new Vector3((map.x - 0.5f) * TableWidth, h, (map.y - 0.5f) * TableDepth);
        }

        private static float TableHeight(float u, float v)
        {
            float h = SandTableTerrain.Sample(u, v, out _);
            // Sand slopes down to the tray edge so the frame reads as a sandbox.
            float edge = Mathf.Min(Mathf.Min(u, 1 - u) * TableWidth, Mathf.Min(v, 1 - v) * TableDepth);
            float fall = Mathf.Clamp01(edge / 1.6f);
            fall = fall * fall * (3 - 2 * fall);
            return Mathf.Lerp(0.15f, h * HeightScale, fall);
        }

        public void SetView(DioramaView next)
        {
            if (next == mode) return;
            mode = next;
            fromPosition = view.transform.position;
            fromTarget = view.transform.position + view.transform.forward * 20f;
            modeBlend = 0;
        }

        /// <summary>Shows each owner's flag and general on their base; other bases fly a neutral flag.</summary>
        public void SetOwners(IReadOnlyList<BaseOwner> owners)
        {
            var key = new System.Text.StringBuilder();
            foreach (BaseOwner owner in owners) key.Append(owner.SpawnPoint).Append(':').Append(owner.Slot).Append(':').Append(owner.General).Append(owner.IsLocal ? '*' : ' ');
            if (key.ToString() == ownersKey) return;
            ownersKey = key.ToString();

            if (ownersRoot != null) Destroy(ownersRoot.gameObject);
            ownersRoot = new GameObject("Owners").transform;
            ownersRoot.SetParent(transform, false);
            var taken = new Dictionary<int, BaseOwner>();
            foreach (BaseOwner owner in owners)
                if (owner.SpawnPoint >= 0 && owner.SpawnPoint < 6) taken[owner.SpawnPoint] = owner;

            var mb = new MeshBuilder();
            for (int i = 0; i < 6; i++)
            {
                Vector3 at = ToWorld(SandTableTerrain.BasePosition(i));
                Vector3 outward = new Vector3(at.x, 0, at.z).normalized;
                Quaternion facing = Quaternion.LookRotation(-outward + Vector3.back * 0.8f);
                bool owned = taken.TryGetValue(i, out BaseOwner owner);
                Color32 cloth = owned ? Factions.Tint(owner.Slot) : Factions.Neutral;
                Flag(mb, at + facing * new Vector3(-0.75f, 0, -0.3f), cloth, owned ? 2.1f : 1.6f);
                if (!owned) continue;

                Generals.Place(ownersRoot, owner.General, at + facing * new Vector3(0.2f, 0, 0.3f), facing, 0.72f, cloth);
                // Two infantry squads and a scout, shown as small painted figures.
                for (int s = 0; s < 3; s++)
                {
                    Vector3 offset = facing * new Vector3(-0.55f + s * 0.55f, 0, 1.25f);
                    ToySquad(mb, at + offset, facing, cloth, s == 2);
                }
                if (owner.IsLocal)
                {
                    // A gold ring marks your own base.
                    for (int k = 0; k < 16; k++)
                    {
                        float a = k * Mathf.PI * 2 / 16;
                        mb.Box(new Color32(244, 196, 64, 255), at + new Vector3(Mathf.Cos(a) * 1.55f, 0.05f, Mathf.Sin(a) * 1.55f),
                            new Vector3(0.34f, 0.06f, 0.12f), Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90, 0));
                    }
                }
            }
            mb.Emit("Owner props", ownersRoot);
        }

        private void Build()
        {
            BuildTerrain();
            BuildTray();
            var mb = new MeshBuilder();
            Forest(mb);
            mb.Emit("Forest", transform);
            Villages(mb);
            Rocks(mb);
            Bridges(mb);
            mb.Emit("Villages, bridges and rocks", transform);
            Water(mb);
            mb.Emit("Water", transform, castShadows: false);
            basesRoot = new GameObject("Bases").transform;
            basesRoot.SetParent(transform, false);
            for (int i = 0; i < 6; i++) Base(mb, SandTableTerrain.BasePosition(i));
            foreach (int hill in new[] { 0, 5, 6 }) Outpost(mb, SandTableTerrain.HillPosition(hill));
            mb.Emit("Fortifications", basesRoot);
            SetOwners(new BaseOwner[0]);
            BuildLightAndCamera();
        }

        private void BuildTerrain()
        {
            var vertices = new Vector3[(GridX + 1) * (GridZ + 1)];
            var uvs = new Vector2[vertices.Length];
            for (int z = 0; z <= GridZ; z++)
            for (int x = 0; x <= GridX; x++)
            {
                float u = (float)x / GridX, v = (float)z / GridZ;
                int k = z * (GridX + 1) + x;
                vertices[k] = new Vector3((u - 0.5f) * TableWidth, TableHeight(u, v), (v - 0.5f) * TableDepth);
                uvs[k] = new Vector2(u, v);
            }
            var triangles = new int[GridX * GridZ * 6];
            int t = 0;
            for (int z = 0; z < GridZ; z++)
            for (int x = 0; x < GridX; x++)
            {
                int a = z * (GridX + 1) + x, b = a + 1, c = a + GridX + 1, d = c + 1;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
            }
            var mesh = new Mesh { name = "Sand table terrain", indexFormat = IndexFormat.UInt32, vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var terrain = new GameObject("Terrain");
            terrain.transform.SetParent(transform, false);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = terrain.AddComponent<MeshRenderer>();
            var albedo = SandTableTerrain.Albedo;
            albedo.wrapMode = TextureWrapMode.Clamp;
            renderer.sharedMaterial = Palette.Textured(albedo);
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        private void BuildTray()
        {
            var mb = new MeshBuilder();
            float hw = TableWidth / 2, hd = TableDepth / 2;
            // Sand cross-section on the four sides, in layers like a cut sandbox.
            for (int layer = 0; layer < 3; layer++)
            {
                float y0 = -1.2f + layer * 0.45f;
                Color32 c = layer % 2 == 0 ? SandDark : SandSide;
                mb.Box(c, new Vector3(0, y0 + 0.22f, -hd - 0.02f), new Vector3(TableWidth, 0.45f, 0.04f));
                mb.Box(c, new Vector3(0, y0 + 0.22f, hd + 0.02f), new Vector3(TableWidth, 0.45f, 0.04f));
                mb.Box(c, new Vector3(-hw - 0.02f, y0 + 0.22f, 0), new Vector3(0.04f, 0.45f, TableDepth));
                mb.Box(c, new Vector3(hw + 0.02f, y0 + 0.22f, 0), new Vector3(0.04f, 0.45f, TableDepth));
            }
            // Thick wooden frame with corner posts and plank seams.
            const float rim = 0.9f, top = 0.35f, bottom = -1.6f;
            float h = top - bottom, cy = (top + bottom) / 2;
            mb.Box(WoodFrame, new Vector3(0, cy, -hd - rim / 2), new Vector3(TableWidth + rim * 2, h, rim));
            mb.Box(WoodFrame, new Vector3(0, cy, hd + rim / 2), new Vector3(TableWidth + rim * 2, h, rim));
            mb.Box(WoodFrame, new Vector3(-hw - rim / 2, cy, 0), new Vector3(rim, h, TableDepth));
            mb.Box(WoodFrame, new Vector3(hw + rim / 2, cy, 0), new Vector3(rim, h, TableDepth));
            mb.Box(WoodDark, new Vector3(0, top + 0.04f, -hd - rim / 2), new Vector3(TableWidth + rim * 2 + 0.1f, 0.08f, rim + 0.1f));
            mb.Box(WoodDark, new Vector3(0, top + 0.04f, hd + rim / 2), new Vector3(TableWidth + rim * 2 + 0.1f, 0.08f, rim + 0.1f));
            mb.Box(WoodDark, new Vector3(-hw - rim / 2, top + 0.04f, 0), new Vector3(rim + 0.1f, 0.08f, TableDepth));
            mb.Box(WoodDark, new Vector3(hw + rim / 2, top + 0.04f, 0), new Vector3(rim + 0.1f, 0.08f, TableDepth));
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                mb.Box(WoodDark, new Vector3(sx * (hw + rim / 2), cy + 0.1f, sz * (hd + rim / 2)), new Vector3(rim + 0.2f, h + 0.3f, rim + 0.2f));
                mb.Box(new Color32(212, 170, 80, 255), new Vector3(sx * (hw + rim / 2), top + 0.27f, sz * (hd + rim / 2)), new Vector3(0.3f, 0.06f, 0.3f));
                // Table legs and floor below.
                mb.Box(WoodDark, new Vector3(sx * (hw - 1), -4.5f, sz * (hd - 1)), new Vector3(0.8f, 5.8f, 0.8f));
            }
            for (int i = 1; i < 8; i++)
                mb.Box(WoodDark, new Vector3(-hw + i * TableWidth / 8, cy, -hd - rim - 0.01f), new Vector3(0.05f, h, 0.02f));
            mb.Box(new Color32(145, 197, 190, 255), new Vector3(0, -7.4f, 0), new Vector3(320, 0.2f, 320));
            Color32 trim = new Color32(222, 160, 94, 255);
            foreach (int side in new[] { -1, 1 })
            {
                mb.Box(trim, new Vector3(0, top - 0.14f, side * (hd + rim)), new Vector3(TableWidth + 1.68f, 0.12f, 0.07f));
                mb.Box(trim, new Vector3(side * (hw + rim), top - 0.14f, 0), new Vector3(0.07f, 0.12f, TableDepth));
            }
            // A few toy-box odds on the frame: chalk and a pencil, for scale and charm.
            mb.Box(new Color32(244, 240, 228, 255), new Vector3(-hw + 3f, top + 0.16f, -hd - rim / 2), new Vector3(1.0f, 0.16f, 0.16f), Quaternion.Euler(0, 12, 0));
            mb.Box(new Color32(236, 186, 40, 255), new Vector3(hw - 4f, top + 0.15f, -hd - rim / 2), new Vector3(2.4f, 0.14f, 0.14f), Quaternion.Euler(0, -8, 0));
            mb.Cone(new Color32(240, 200, 150, 255), new Vector3(hw - 2.8f, top + 0.15f, -hd - rim / 2 - 0.17f), 0.07f, 0.3f, 6);
            mb.Emit("Tray", transform);
        }

        private static void Forest(MeshBuilder mb)
        {
            Color32[] leaves =
            {
                new Color32(72, 147, 86, 255), new Color32(101, 165, 79, 255),
                new Color32(61, 132, 97, 255), new Color32(145, 181, 82, 255)
            };
            Color32 trunk = new Color32(134, 88, 57, 255);
            const int cols = 108, rows = 63;
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < cols; x++)
            {
                int n = z * cols + x;
                float u = (x + MeshBuilder.Hash(n * 3 + 1)) / cols, v = (z + MeshBuilder.Hash(n * 3 + 2)) / rows;
                float h = SandTableTerrain.Sample(u, v, out float rim);
                if (rim < 0.3f || h < 0.12f || h > 0.86f) continue;
                float density = Mathf.PerlinNoise(u * 9f + 3f, v * 9f + 1f);
                if (MeshBuilder.Hash(n * 7 + 5) > density * 1.3f - 0.1f) continue;
                if (NearBase(u, v, 0.03f) || SandTableTerrain.IsWater(u, v)) continue;
                Vector3 p = ToWorld(new Vector2(u, v));
                float size = 0.36f + 0.39f * MeshBuilder.Hash(n * 11 + 3);
                int leafIndex = (int)(MeshBuilder.Hash(n * 13 + 7) * leaves.Length) % leaves.Length;
                Color32 leaf = leaves[leafIndex];
                Color32 crown = Generals.Darker(leaf, 1.12f);
                float twist = MeshBuilder.Hash(n) * 6;
                if (h > 0.55f && MeshBuilder.Hash(n * 17) < 0.55f)
                {
                    mb.Cylinder(trunk, p - Vector3.up * 0.13f, size * 0.16f, size * 0.11f, size * 0.9f, 6, Quaternion.identity);
                    mb.Cylinder(Generals.Darker(leaf, 0.86f), p + Vector3.up * (size * 0.42f), size * 0.62f, size * 0.30f,
                        size * 0.78f, 7, Quaternion.identity, twist);
                    mb.Cylinder(leaf, p + Vector3.up * (size * 0.85f), size * 0.46f, size * 0.20f,
                        size * 0.69f, 7, Quaternion.identity, twist);
                    mb.Cone(crown, p + Vector3.up * (size * 1.23f), size * 0.35f, size * 0.74f, 7, twist);
                }
                else
                {
                    Quaternion rotation = Quaternion.Euler(0, twist * Mathf.Rad2Deg, 0);
                    mb.Cylinder(trunk, p - Vector3.up * 0.13f, 0.085f, 0.052f, size * 0.95f, 6, Quaternion.identity);
                    mb.Sphere(leaf, p + Vector3.up * (size * 0.92f), new Vector3(0.67f, 0.54f, 0.65f) * size,
                        rotation, 0.05f, n);
                    if (n % 3 != 0)
                        mb.Sphere(crown, p + rotation * (new Vector3(0.24f, 1.26f, 0.08f) * size),
                            new Vector3(0.47f, 0.39f, 0.42f) * size, rotation, 0.04f, n + 1);
                }
            }
            Color32 bamboo = new Color32(110, 157, 75, 255);
            Color32 petals = new Color32(255, 223, 130, 255);
            for (int i = 0; i < 42; i++)
            {
                float v = 0.05f + 0.9f * MeshBuilder.Hash(i * 19 + 4);
                float side = MeshBuilder.Hash(i * 23 + 9) < 0.5f ? -1 : 1;
                float u = SandTableTerrain.RiverCentre(v) + side * (0.008f + 0.006f * MeshBuilder.Hash(i * 29));
                if (NearBase(u, v, 0.031f) || NearBridge(v)) continue;
                Vector3 p = ToWorld(new Vector2(u, v));
                for (int k = 0; k < 3; k++)
                {
                    Quaternion lean = Quaternion.Euler(Mathf.Sin(k + i) * 13, 0, Mathf.Cos(k * 2 + i) * 13);
                    Vector3 stem = p + new Vector3(Mathf.Cos(k * 2.1f + i), -0.035f, Mathf.Sin(k * 2.1f + i)) * 0.11f;
                    float stemHeight = 0.36f + 0.14f * k;
                    mb.Cylinder(bamboo, stem, 0.022f, 0.012f, stemHeight, 5, lean);
                    mb.Sphere(leaves[k], stem + lean * (Vector3.up * stemHeight), new Vector3(0.14f, 0.085f, 0.10f), lean);
                    if (i % 3 == 0)
                        mb.Sphere(petals, p + new Vector3(k * 0.08f - 0.1f, 0.06f, 0.16f), new Vector3(0.038f, 0.035f, 0.04f), lean);
                }
            }
        }

        private static void Villages(MeshBuilder mb)
        {
            // Thai-style stilt houses (nhà sàn) clustered along the valley road.
            Color32 wall = new Color32(232, 189, 132, 255), roof = new Color32(190, 92, 62, 255), thatch = new Color32(206, 151, 75, 255);
            float[] clusters = { 0.19f, 0.34f, 0.47f, 0.66f, 0.82f };
            int n = 0;
            foreach (float v0 in clusters)
            {
                for (int k = 0; k < 4; k++, n++)
                {
                    float v = v0 + (k - 1.5f) * 0.021f;
                    float road = SandTableTerrain.ValleyCentre(v) + 0.03f + 0.006f * Mathf.Sin(v * 13f + 2f);
                    float u = road + (k % 2 == 0 ? 0.012f : -0.012f) + MeshBuilder.Hash(n * 37 + 2) * 0.007f;
                    if (SandTableTerrain.IsWater(u, v) || NearBase(u, v, 0.019f)) continue;
                    Vector3 p = ToWorld(new Vector2(u, v));
                    Quaternion r = Quaternion.Euler(0, MeshBuilder.Hash(n * 41) * 40 - 20, 0);
                    for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        mb.Box(WoodDark, p + r * new Vector3(sx * 0.2f, 0.1f, sz * 0.13f), new Vector3(0.04f, 0.26f, 0.04f), r);
                    mb.Box(WoodFrame, p + r * new Vector3(0, 0.235f, 0), new Vector3(0.58f, 0.055f, 0.4f), r);
                    mb.Box(wall, p + r * new Vector3(0, 0.36f, 0), new Vector3(0.5f, 0.23f, 0.34f), r);
                    Color32 roofColor = k % 2 == 0 ? roof : thatch;
                    mb.Roof(roofColor, p + r * new Vector3(0, 0.59f, 0), new Vector3(0.64f, 0.26f, 0.48f), r);
                    mb.Box(Generals.Darker(roofColor, 0.87f), p + r * new Vector3(0, 0.721f, 0), new Vector3(0.66f, 0.028f, 0.039f), r);
                    mb.Box(WoodDark, p + r * new Vector3(-0.105f, 0.37f, -0.172f), new Vector3(0.092f, 0.085f, 0.019f), r);
                    mb.Box(WoodDark, p + r * new Vector3(0.09f, 0.325f, -0.176f), new Vector3(0.075f, 0.14f, 0.02f), r);
                    for (int step = 0; step < 3; step++)
                        mb.Box(WoodFrame, p + r * new Vector3(0.09f, 0.07f + step * 0.05f, -0.35f + step * 0.06f), new Vector3(0.14f, 0.055f, 0.085f), r);
                    if (k % 3 == 0)
                        mb.Sphere(new Color32(92, 130, 60, 255), p + r * new Vector3(-0.45f, 0.25f, 0.15f), new Vector3(0.2f, 0.25f, 0.2f), r, 0.2f, n);
                }
            }
        }

        private static bool NearBridge(float v)
        {
            foreach (float bridge in BridgeLatitudes)
                if (Mathf.Abs(v - bridge) < 0.018f) return true;
            return false;
        }

        private static void Bridges(MeshBuilder mb)
        {
            var deck = new Color32(229, 176, 106, 255);
            foreach (float v in BridgeLatitudes)
            {
                float u = SandTableTerrain.RiverCentre(v);
                Vector3 p = ToWorld(new Vector2(u, v));
                float bankY = Mathf.Max(TableHeight(u - 0.014f, v), TableHeight(u + 0.014f, v));
                p.y = Mathf.Max(p.y, bankY) + 0.11f;
                for (int board = -3; board <= 3; board++)
                    mb.Box(board % 2 == 0 ? deck : SandSide, p + Vector3.right * (board * 0.123f), new Vector3(0.113f, 0.07f, 0.34f));
                foreach (int side in new[] { -1, 1 })
                {
                    for (int post = -1; post <= 1; post++)
                        mb.Box(WoodDark, p + new Vector3(post * 0.36f, 0.09f, side * 0.17f), new Vector3(0.055f, 0.26f, 0.055f));
                    mb.Box(WoodFrame, p + new Vector3(0, 0.22f, side * 0.17f), new Vector3(0.82f, 0.041f, 0.05f));
                }
            }
        }

        private static void Rocks(MeshBuilder mb)
        {
            Color32[] stone = { new Color32(168, 166, 149, 255), new Color32(136, 151, 140, 255), new Color32(186, 177, 153, 255) };
            for (int i = 0; i < 160; i++)
            {
                float u = MeshBuilder.Hash(i * 53 + 7), v = MeshBuilder.Hash(i * 59 + 3);
                float h = SandTableTerrain.Sample(u, v, out float rim);
                if (h < 0.45f || rim < 0.5f) continue;
                Vector3 p = ToWorld(new Vector2(u, v));
                float s = 0.18f + 0.3f * MeshBuilder.Hash(i * 61);
                mb.Sphere(stone[i % stone.Length], p, new Vector3(s * 1.2f, s * 0.75f, s), Quaternion.Euler(0, i * 37, 0), 0.3f, i);
                if (i % 2 == 0)
                    mb.Sphere(stone[(i + 1) % stone.Length], p + new Vector3(s * 0.9f, 0, s * 0.3f), Vector3.one * s * 0.55f, Quaternion.identity, 0.3f, i + 7);
            }
        }

        private static void Water(MeshBuilder mb)
        {
            Color32 shallows = new Color32(103, 201, 180, 255);
            Color32 water = new Color32(57, 157, 192, 255);
            Color32 glint = new Color32(161, 231, 214, 255);
            const int steps = 180, lakeSlices = 40;
            for (int i = 0; i < steps; i++)
            {
                float v0 = (float)i / steps, v1 = (float)(i + 1) / steps;
                RiverStrip(mb, shallows, v0, v1, -1f, -0.68f);
                RiverStrip(mb, water, v0, v1, -0.68f, 0.68f);
                RiverStrip(mb, shallows, v0, v1, 0.68f, 1f);
            }
            for (int i = 0; i < 34; i++)
            {
                float v = 0.025f + 0.95f * MeshBuilder.Hash(i * 43 + 5);
                float across = -0.55f + 1.10f * MeshBuilder.Hash(i * 19 + 7);
                float length = 0.008f + 0.009f * MeshBuilder.Hash(i * 29 + 4);
                RiverStrip(mb, glint, v, v + length * 0.5f, across, across + 0.13f, 0.011f);
                RiverStrip(mb, glint, v + length * 0.5f, v + length, across + 0.03f, across + 0.12f, 0.011f);
            }

            // Pá Khoang is painted onto the relief. Short polygons keep its shoreline against the terrain.
            for (int k = 0; k < lakeSlices; k++)
            {
                float a0 = k * Mathf.PI * 2 / lakeSlices, a1 = (k + 1) * Mathf.PI * 2 / lakeSlices;
                for (int band = 0; band < 5; band++)
                {
                    float r0 = band / 5f, r1 = (band + 1) / 5f;
                    mb.Quad(band == 4 ? shallows : water,
                        LakeSurface(a0, r0), LakeSurface(a1, r0), LakeSurface(a1, r1), LakeSurface(a0, r1), 0.46f);
                }
            }
        }

        private static void RiverStrip(MeshBuilder mb, Color32 color, float v0, float v1, float x0, float x1, float lift = 0)
        {
            mb.Quad(color, RiverSurface(v0, x0, lift), RiverSurface(v1, x0, lift), RiverSurface(v1, x1, lift),
                RiverSurface(v0, x1, lift), 0.58f);
        }

        private static Vector3 RiverSurface(float v, float across, float lift) =>
            ToWorld(new Vector2(SandTableTerrain.RiverCentre(v) + SandTableTerrain.RiverHalfWidth(v) * across, v))
            + Vector3.up * (0.056f + lift);

        private static Vector3 LakeSurface(float angle, float radius) =>
            ToWorld(SandTableTerrain.LakePosition(angle, radius)) + Vector3.up * 0.058f;

        private static void Base(MeshBuilder mb, Vector2 map)
        {
            Vector3 at = ToWorld(map);
            // Flattened earth pad, a sandbag ring with a gap facing the valley, and a dugout bunker.
            mb.Cylinder(Earth, at - Vector3.up * 0.25f, 1.45f, 1.35f, 0.32f, 14, Quaternion.identity);
            Vector3 inward = -new Vector3(at.x, 0, at.z).normalized;
            float gap = Mathf.Atan2(inward.z, inward.x);
            for (int k = 0; k < 18; k++)
            {
                float a = k * Mathf.PI * 2 / 18;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, gap * Mathf.Rad2Deg)) < 28) continue;
                for (int row = 0; row < 2; row++)
                {
                    float aa = a + row * 0.17f;
                    mb.Sphere(row == 0 ? SandbagColor : Generals.Darker(SandbagColor, 0.92f),
                        at + new Vector3(Mathf.Cos(aa) * 1.3f, 0.12f + row * 0.16f, Mathf.Sin(aa) * 1.3f),
                        new Vector3(0.24f, 0.1f, 0.14f), Quaternion.Euler(0, -aa * Mathf.Rad2Deg + 90, 0));
                }
            }
            Vector3 bunker = at - inward * 0.75f;
            mb.Sphere(new Color32(104, 120, 72, 255), bunker, new Vector3(0.7f, 0.35f, 0.55f), Quaternion.LookRotation(inward));
            mb.Box(new Color32(40, 34, 30, 255), bunker + inward * 0.5f + Vector3.up * 0.1f, new Vector3(0.36f, 0.12f, 0.08f), Quaternion.LookRotation(inward));
            // Ammo crates.
            mb.Box(new Color32(110, 120, 70, 255), at + inward * 0.2f + new Vector3(0.65f, 0.1f, 0), new Vector3(0.3f, 0.2f, 0.22f), Quaternion.Euler(0, 20, 0));
            mb.Box(new Color32(96, 106, 62, 255), at + inward * 0.2f + new Vector3(0.68f, 0.3f, 0.02f), new Vector3(0.26f, 0.18f, 0.2f), Quaternion.Euler(0, 35, 0));
        }

        private static void Outpost(MeshBuilder mb, Vector2 map)
        {
            // Neutral objective: a hilltop trench ring with a watch post and a white flag.
            Vector3 at = ToWorld(map);
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI * 2 / 12;
                mb.Box(new Color32(110, 82, 54, 255), at + new Vector3(Mathf.Cos(a) * 0.8f, 0.04f, Mathf.Sin(a) * 0.8f),
                    new Vector3(0.42f, 0.12f, 0.16f), Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90, 0));
            }
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                mb.Box(WoodDark, at + new Vector3(sx * 0.18f, 0.4f, sz * 0.18f), new Vector3(0.05f, 0.8f, 0.05f));
            mb.Box(new Color32(150, 110, 70, 255), at + new Vector3(0, 0.82f, 0), new Vector3(0.5f, 0.06f, 0.5f));
            mb.Roof(new Color32(170, 140, 84, 255), at + new Vector3(0, 1.0f, 0), new Vector3(0.6f, 0.26f, 0.56f), Quaternion.identity);
            Flag(mb, at + new Vector3(0.45f, 0, 0.3f), new Color32(250, 248, 240, 255), 1.5f);
        }

        private static void Flag(MeshBuilder mb, Vector3 foot, Color32 cloth, float height)
        {
            mb.Cylinder(new Color32(90, 64, 42, 255), foot - Vector3.up * 0.1f, 0.035f, 0.03f, height + 0.1f, 6, Quaternion.identity);
            mb.Sphere(new Color32(238, 190, 60, 255), foot + Vector3.up * (height + 0.03f), 0.06f);
            Vector3 p = foot + Vector3.up * (height - 0.55f);
            Vector3 m = p + new Vector3(0.38f, 0.04f, 0.1f), e = p + new Vector3(0.76f, 0.08f, -0.02f);
            Vector3 up = Vector3.up * 0.5f;
            mb.Quad(cloth, p, p + up, m + up, m);
            mb.Quad(cloth, m, m + up, p + up, p);
            mb.Quad(cloth, m, m + up, e + up * 0.94f, e);
            mb.Quad(cloth, e, e + up * 0.94f, m + up, m);
        }

        private static void ToySquad(MeshBuilder mb, Vector3 at, Quaternion facing, Color32 color, bool scout)
        {
            Color32 dark = Generals.Darker(color, 0.68f);
            Color32 skin = new Color32(246, 191, 145, 255);
            Color32 boot = new Color32(81, 65, 56, 255);
            Color32 buckle = new Color32(255, 218, 139, 255);
            Quaternion portrait = Quaternion.Slerp(facing, Quaternion.LookRotation(Vector3.back), 0.72f);
            int count = scout ? 2 : 3;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = at + facing * new Vector3((i - (count - 1) / 2f) * 0.23f, 0, (i % 2) * 0.11f);
                Vector3 Point(float x, float y, float z) => p + portrait * new Vector3(x, y, z);
                mb.Cylinder(dark, p, 0.114f, 0.106f, 0.036f, 10, Quaternion.identity);
                mb.Sphere(dark, Point(0, 0.13f, 0), new Vector3(0.064f, 0.059f, 0.044f), portrait);
                mb.Sphere(color, Point(0, 0.218f, 0), new Vector3(0.088f, 0.092f, 0.062f), portrait);
                mb.Sphere(skin, Point(0, 0.345f, 0.011f), new Vector3(0.086f, 0.085f, 0.075f), portrait);
                mb.Sphere(dark, Point(0, 0.405f, -0.003f), new Vector3(0.096f, 0.051f, 0.087f), portrait);
                mb.Sphere(scout ? buckle : color, Point(0, 0.389f, 0.043f), new Vector3(0.094f, 0.017f, 0.069f), portrait);
                mb.Sphere(buckle, Point(0.022f, 0.252f, 0.055f), 0.019f);
                for (int side = -1; side <= 1; side += 2)
                {
                    mb.Sphere(boot, Point(side * 0.042f, 0.074f, 0.018f), new Vector3(0.036f, 0.038f, 0.056f), portrait);
                    mb.Sphere(color, Point(side * 0.083f, 0.213f, 0), new Vector3(0.037f, 0.056f, 0.04f), portrait);
                    mb.Sphere(skin, Point(side * 0.088f, 0.168f, 0.019f), 0.026f);
                    mb.Sphere(skin, Point(side * 0.081f, 0.338f, 0.007f), 0.024f);
                    mb.Sphere(boot, Point(side * 0.032f, 0.349f, 0.081f), new Vector3(0.013f, 0.016f, 0.008f), portrait);
                }
            }
        }

        private static bool NearBase(float u, float v, float radius)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 b = SandTableTerrain.BasePosition(i);
                float du = (b.x - u) * TableWidth / TableDepth, dv = b.y - v;
                if (du * du + dv * dv < radius * radius * 4) return true;
            }
            foreach (int hill in new[] { 0, 5, 6 })
            {
                Vector2 b = SandTableTerrain.HillPosition(hill);
                float du = (b.x - u) * TableWidth / TableDepth, dv = b.y - v;
                if (du * du + dv * dv < radius * radius * 1.4f) return true;
            }
            return false;
        }

        private void BuildLightAndCamera()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sun.transform.rotation = Quaternion.Euler(54, -47, 0);

            var fill = new GameObject("Cool reflected light").AddComponent<Light>();
            fill.transform.SetParent(transform, false);
            fill.type = LightType.Directional;
            fill.color = new Color(0.72f, 0.87f, 1f);
            fill.intensity = 0.39f;
            fill.transform.rotation = Quaternion.Euler(33, 132, 0);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.71f, 0.82f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.57f, 0.66f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.37f, 0.34f, 0.26f);

            view = new GameObject("Diorama camera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.58f, 0.77f, 0.75f);
            view.fieldOfView = 36;
            view.nearClipPlane = 0.3f;
            view.farClipPlane = 200;
            view.depth = 5;
            var data = view.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var colour = profile.Add<ColorAdjustments>(true);
            colour.saturation.Override(12);
            colour.contrast.Override(4);
            colour.postExposure.Override(0.20f);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.16f);
            bloom.threshold.Override(1.0f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.12f);
            vignette.smoothness.Override(0.45f);
            var volume = new GameObject("Diorama look").AddComponent<Volume>();
            volume.transform.SetParent(transform, false);
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            Pose(DioramaView.Home, 0, out Vector3 position, out Vector3 target);
            view.transform.position = position;
            view.transform.LookAt(target);
        }

        private static void Pose(DioramaView pose, float time, out Vector3 position, out Vector3 target)
        {
            switch (pose)
            {
                case DioramaView.Match:
                    target = new Vector3(0, 0.6f, 0.6f);
                    position = new Vector3(0, 23.5f, -17.5f);
                    break;
                case DioramaView.Lobby:
                    target = new Vector3(-2.5f, 0.8f, 0.5f);
                    position = new Vector3(-2.5f + Mathf.Sin(time * 0.05f) * 3f, 15f, -19f);
                    break;
                default:
                    // Keep the wooded ridge behind the menu and the river valley to its right.
                    float a = time * 0.16f;
                    target = new Vector3(-4.15f + Mathf.Sin(a) * 0.60f, 0.9f, 1.0f);
                    position = target + new Vector3(3.6f + Mathf.Sin(a + 0.6f) * 1.15f, 13.8f, -18f);
                    break;
            }
        }

        private void LateUpdate()
        {
            if (view == null) return;
            Pose(mode, Saban.Core.PlayerInputGate.ReduceMotion ? 0 : Time.unscaledTime, out Vector3 position, out Vector3 target);
            if (modeBlend < 1)
            {
                modeBlend = Saban.Core.PlayerInputGate.ReduceMotion ? 1 : Mathf.Min(1, modeBlend + Time.unscaledDeltaTime / 1.4f);
                float t = modeBlend * modeBlend * (3 - 2 * modeBlend);
                position = Vector3.Lerp(fromPosition, position, t);
                target = Vector3.Lerp(fromTarget, target, t);
            }
            view.transform.position = position;
            view.transform.LookAt(target);
        }
    }
}
