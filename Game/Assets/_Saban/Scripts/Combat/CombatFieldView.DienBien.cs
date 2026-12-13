using Saban.Visuals;
using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class CombatFieldView
    {
        private Transform intactBridge, blockedBridge;
        private GameObject[] strikeLooks;

        private void BuildLegacyDienBienSurface(CombatMap map)
        {
            var land = new MeshBuilder();
            Vector2 size = map.Size;
            var bedrock = new Color32(79, 68, 51, 255);
            var soil = new Color32(115, 93, 61, 255);
            var meadow = new Color32(127, 143, 87, 255);
            land.Box(bedrock, new Vector3(size.x / 2, -.78f, size.y / 2), new Vector3(size.x + .7f, 1.25f, size.y + .7f));
            land.Box(soil, new Vector3(size.x / 2, -.32f, size.y / 2),
                new Vector3(size.x + .32f, .45f, size.y + .32f));
            land.Box(meadow, new Vector3(size.x / 2, -.17f, size.y / 2), new Vector3(size.x, .32f, size.y));

            Color32[] paddy = { new Color32(135, 151, 91, 255), new Color32(141, 156, 96, 255),
                new Color32(144, 158, 93, 255), new Color32(129, 146, 87, 255) };
            for (int x = 1; x < 55; x += 3)
            for (int z = 1; z < 35; z += 3)
            {
                if (x >= 25 && x <= 30 || z >= 15 && z <= 19)
                    continue;
                float drift = .16f * (MeshBuilder.Hash(x * 15 + z * 129) - .5f);
                land.Box(paddy[(x * 3 + z) % paddy.Length], new Vector3(x + drift, -.003f, z),
                    new Vector3(2.8f, .014f, 2.8f), Quaternion.Euler(0, drift * 30, 0));
                // Sparse broad crop rows read at gameplay zoom without shimmering hairlines.
                if ((x + z) % 4 == 0)
                    for (int furrow = -1; furrow <= 1; furrow++)
                        land.Box(new Color32(155, 168, 99, 255), new Vector3(x + drift + .64f * furrow, .009f, z),
                            new Vector3(.14f, .014f, 2.36f));
            }

            var path = new Color32(186, 151, 102, 255);
            land.Box(path, new Vector3(28, .012f, 18), new Vector3(55, .018f, 2.2f));
            land.Box(path, new Vector3(28, .012f, 27), new Vector3(33, .018f, 1.3f));
            land.Box(path, new Vector3(28, .012f, 10), new Vector3(36, .018f, 1.4f));
            land.Box(path, new Vector3(10, .012f, 18), new Vector3(1.2f, .018f, 22));
            land.Box(path, new Vector3(46, .012f, 18), new Vector3(1.2f, .018f, 22));

            land.Box(new Color32(73, 154, 172, 255), new Vector3(28, .029f, 18),
                new Vector3(DienBienLayout.EastBank - DienBienLayout.WestBank, .02f, 36));
            land.Box(new Color32(110, 194, 186, 255), new Vector3(28, .043f, 18),
                new Vector3(1.2f, .014f, 36));
            for (int i = 0; i < 25; i++)
            {
                float variation = MeshBuilder.Hash(i * 9 + 15);
                land.Box(new Color32(156, 223, 202, 255),
                    new Vector3(27.25f + variation * 1.5f, .055f, i * 1.4f + .23f),
                    new Vector3(.10f, .008f, .24f + variation * .55f), Quaternion.Euler(0, 8 - variation * 16, 0));
            }
            land.Emit("Rice fields, lanes and river", transform, false);
        }

        private void BuildDienBien(CombatMap map)
        {
            woodland = null;
            bool compare = Debug.isDebugBuild &&
                System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-saban-landscape-legacy") >= 0;
            var shader = !compare && !LandscapePreview &&
                SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null
                ? Resources.Load<Shader>("SabanValley") : null;
            if (shader != null && shader.isSupported)
            {
                woodland = ValleyArt.Paint(transform,map,shader);
                woodland.Bridge(18,3.5f,false);
                woodland.Bridge(27,2.95f,false);
                intactBridge = woodland.Bridge(10,2.18f,false);
                blockedBridge = woodland.Bridge(10,2.18f,true);
            }
            else BuildClassicScenery(map);

            BeginValleyProof();
            strikeLooks = new GameObject[DienBienLayout.Corridors.Count];
            for (int index = 0; index < strikeLooks.Length; index++)
            {
                MapRect area = DienBienLayout.Corridors[index];
                var marker = new GameObject("Strike corridor " + (index + 1));
                marker.transform.SetParent(transform, false);
                var boundary = CombatLook.NewLine("Hazard boundary", marker.transform, new Color(1, .47f, .13f), .19f, true);
                boundary.positionCount = 4;
                boundary.SetPositions(new[] { new Vector3(area.Min.x, .16f, area.Min.y),
                    new Vector3(area.Max.x, .16f, area.Min.y), new Vector3(area.Max.x, .16f, area.Max.y),
                    new Vector3(area.Min.x, .16f, area.Max.y) });
                for (float x = area.Min.x + .4f; x < area.Max.x; x += .7f)
                {
                    var slash = CombatLook.NewLine("Hatch", marker.transform, new Color(1, .58f, .24f, .60f), .045f);
                    slash.positionCount = 2;
                    slash.SetPosition(0, new Vector3(x, .135f, area.Min.y));
                    slash.SetPosition(1, new Vector3(Mathf.Min(x + 1.6f, area.Max.x), .135f, area.Max.y));
                }
                marker.SetActive(false);
                strikeLooks[index] = marker;
            }
        }

        private ValleyArt woodland;

        private void BuildClassicScenery(CombatMap map)
        {
            bool preview = LandscapePreview;
            if (preview) BuildValleyScenery(map);
            else BuildLegacyDienBienSurface(map);

            var hills = new MeshBuilder();
            int serial = 0;
            foreach (MapRect rect in map.Obstacles)
            {
                if (map.IsRiver(rect))
                    continue;
                Vector3 at = new Vector3(rect.Center.x, .3f, rect.Center.y);
                hills.Sphere(new Color32(123, 138, 84, 255), at,
                    new Vector3(rect.Size.x * .5f, 1.55f, rect.Size.y * .5f), Quaternion.identity, .05f, serial);
                for (int i = 0; i < 5; i++)
                {
                    float x = rect.Min.x + rect.Size.x * (.15f + MeshBuilder.Hash(serial * 79 + i * 2) * .7f);
                    float z = rect.Min.y + rect.Size.y * (.15f + MeshBuilder.Hash(serial * 41 + i * 11) * .7f);
                    float height = .7f + MeshBuilder.Hash(serial * 5 + i * 9) * .8f;
                    hills.Cylinder(new Color32(103, 87, 62, 255), new Vector3(x, 1.09f, z), .12f, 1.2f, 6);
                    hills.Sphere(i % 2 == 0 ? new Color32(77, 132, 74, 255) : new Color32(101, 153, 78, 255),
                        new Vector3(x, 2 + height * .4f, z), new Vector3(.63f, height, .65f), Quaternion.identity, .1f,
                        serial * 11 + i);
                }
                serial++;
            }
            hills.Emit("Wooded high ground", transform);
            BuildForestApproaches(map, preview);
            BuildBridge(18, 3.5f, false);
            BuildBridge(27, 2.95f, false);
            intactBridge = BuildBridge(10, 2.18f, false);
            blockedBridge = BuildBridge(10, 2.18f, true);
        }

        private void BuildForestApproaches(CombatMap map, bool preview)
        {
            var paths = new MeshBuilder();
            var trees = new MeshBuilder();
            var undergrowth = new MeshBuilder();
            var earth = new Color32(192, 154, 105, 255);
            var edge = new Color32(132, 128, 80, 255);
            var markers = new Color32(255, 241, 186, 255);
            var timber = new Color32(102, 73, 50, 255);
            var shade = new Color32(57, 107, 73, 255);
            var leaves = new Color32(89, 150, 91, 255);

            for (int camp = 0; camp < map.Bases.Count; camp++)
            {
                var trail = DienBienLayout.BaseApproach(map, camp);
                if (trail.Count < 2) continue;
                Vector2 home = trail[0];
                Vector2 forward = (trail[1] - home).normalized;
                if (!preview) paths.Cylinder(new Color32(114, 136, 83, 255), OnBoard(home, .018f), 3.7f, .014f, 28);
                for (int i = 1; i < trail.Count; i++)
                {
                    Vector2 a = trail[i - 1], b = trail[i], direction = (b - a).normalized;
                    float length = Vector2.Distance(a, b);
                    Quaternion rotation = Quaternion.LookRotation(OnBoard(direction, 0));
                    Vector2 middle = (a + b) * .5f;
                    if (!preview)
                    {
                        paths.Box(edge, OnBoard(middle, .028f), new Vector3(1.55f, .022f, length + .16f), rotation);
                        paths.Box(earth, OnBoard(middle, .043f), new Vector3(1.24f, .018f, length + .08f), rotation);
                    }

                    // Two pale bars form a chevron: readable without color and no physics/raycast object.
                    if (length >= 2.2f)
                    {
                        Vector2 ahead = Vector2.Lerp(a, b, .72f);
                        Vector2 side = new Vector2(direction.y, -direction.x);
                        paths.Box(markers, OnBoard(ahead + side * .22f, .061f), new Vector3(.19f, .025f, .78f),
                            rotation * Quaternion.Euler(0, -48, 0));
                        paths.Box(markers, OnBoard(ahead - side * .22f, .061f), new Vector3(.19f, .025f, .78f),
                            rotation * Quaternion.Euler(0, 48, 0));
                    }
                }

                // Frame only the back of each glade; the open front and the lane remain visible.
                for (int t = 0; t < 7; t++)
                {
                    int seed = camp * 47 + t * 13;
                    float jitter = MeshBuilder.Hash(seed + 11);
                    float angle = Mathf.Deg2Rad * (110 + t * 23 + (jitter - .5f) * 9);
                    Vector2 offset = new Vector2(forward.x * Mathf.Cos(angle) - forward.y * Mathf.Sin(angle),
                        forward.x * Mathf.Sin(angle) + forward.y * Mathf.Cos(angle));
                    Vector2 point = home + offset * (4.4f + .42f * (t % 2) + jitter * .28f);
                    if (point.x < 1.15f || point.x > map.Size.x - 1.15f ||
                        point.y < 1.15f || point.y > map.Size.y - 1.15f || !map.IsWalkable(point))
                        continue;
                    bool nearTrail = false;
                    for (int i = 1; i < trail.Count; i++)
                    {
                        Vector2 a = trail[i - 1], step = trail[i] - a;
                        Vector2 nearest = a + step * Mathf.Clamp01(Vector2.Dot(point - a, step) / step.sqrMagnitude);
                        if ((point - nearest).sqrMagnitude < 2.2f * 2.2f) { nearTrail = true; break; }
                    }
                    if (nearTrail) continue;
                    float height = 1.55f + jitter * .75f;
                    GrowWoodlandTree(trees, point, height, seed, timber, shade, leaves);
                    for (int tuft = 0; tuft < 4; tuft++)
                    {
                        float spread = .25f + MeshBuilder.Hash(seed + 41 + tuft * 9) * .46f;
                        Vector2 side = new Vector2(-offset.y, offset.x);
                        Vector2 cluster = point + offset * spread + side * ((tuft - 1.5f) * .38f);
                        if (!map.IsWalkable(cluster)) continue;
                        GrowGrass(undergrowth, cluster, seed + tuft * 19);
                    }
                }
            }
            paths.Emit("Forest clearings and wayfinding trails", transform, false);
            trees.Emit("Woodland edges around camps", transform);
            undergrowth.Emit("Grass clumps and small stones", transform, false);
        }

        private static void GrowWoodlandTree(MeshBuilder mesh, Vector2 point, float height, int seed,
            Color32 bark, Color32 shadowLeaves, Color32 litLeaves)
        {
            Vector3 root = OnBoard(point, .018f);
            Vector3 lean = new Vector3(MeshBuilder.Hash(seed + 3) - .5f, 0, MeshBuilder.Hash(seed + 7) - .5f) * .5f;
            Vector3 elbow = root + Vector3.up * height * .57f + lean;
            Vector3 crown = root + Vector3.up * height + lean * 1.6f;
            Limb(mesh, bark, root, elbow, .15f, .082f);
            Limb(mesh, bark, elbow, crown, .085f, .035f);
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90 + MeshBuilder.Hash(seed + 13 * i + 3) * 45) * Mathf.Deg2Rad;
                Vector3 away = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Limb(mesh, bark, root + Vector3.up * .105f, root + away * .26f, .07f, .017f);
                Vector3 branchStart = Vector3.Lerp(elbow, crown, .12f + i * .12f);
                Vector3 branchEnd = branchStart + away * (.38f + MeshBuilder.Hash(seed + i * 11) * .29f) + Vector3.up * .33f;
                Limb(mesh, bark, branchStart, branchEnd, .055f, .019f);
                Limb(mesh, bark, Vector3.Lerp(branchStart, branchEnd, .56f), branchEnd + away * .11f + Vector3.up * .24f, .027f, .010f);
                mesh.Sphere(shadowLeaves, branchEnd + Vector3.up * .16f, new Vector3(.48f, .39f, .45f),
                    Quaternion.identity, .19f, seed + 59 + i);
                mesh.Sphere(litLeaves, branchEnd + Vector3.up * .38f - away * .08f, new Vector3(.35f, .36f, .34f),
                    Quaternion.identity, .16f, seed + 71 + i);
            }
            mesh.Sphere(litLeaves, crown + Vector3.up * .34f, new Vector3(.54f, .48f, .55f),
                Quaternion.identity, .17f, seed);
        }

        private static void Limb(MeshBuilder mesh, Color32 bark, Vector3 a, Vector3 b, float radius, float tip)
        {
            Vector3 offset = b - a;
            if (offset.sqrMagnitude > .0001f)
                mesh.Cylinder(bark, a, radius, tip, offset.magnitude, 6,
                    Quaternion.FromToRotation(Vector3.up, offset.normalized));
        }

        private static void GrowGrass(MeshBuilder mesh, Vector2 cluster, int seed)
        {
            var olive = new Color32(101, 126, 68, 255);
            var tips = new Color32(147, 159, 85, 255);
            var stone = new Color32(116, 113, 87, 255);
            Vector3 point = OnBoard(cluster, .027f);
            for (int i = 0; i < 7; i++)
            {
                float a = (i * 52 + MeshBuilder.Hash(seed + i * 7) * 26) * Mathf.Deg2Rad;
                var spray = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var across = new Vector3(-spray.z, 0, spray.x) * .037f;
                Vector3 blade = point + spray * .065f;
                Vector3 tip = blade + spray * .18f + Vector3.up * (.15f + MeshBuilder.Hash(seed + i + 2) * .23f);
                Color32 c = i % 2 == 0 ? olive : tips;
                mesh.Triangle(c, blade - across, blade + across, tip);
                mesh.Triangle(c, blade + across, blade - across, tip);
            }
            if (MeshBuilder.Hash(seed + 70) > .76f)
                mesh.Sphere(stone, point + new Vector3(.12f, .055f, .09f), new Vector3(.17f, .12f, .13f), Quaternion.identity, .18f, seed);
        }

        private static Vector3 OnBoard(Vector2 point, float height) => new Vector3(point.x, height, point.y);

        private Transform BuildBridge(float centre, float width, bool collapsed)
        {
            var bridge = new MeshBuilder();
            var wood = new Color32(155, 106, 66, 255);
            var brace = new Color32(102, 71, 52, 255);
            int count = 15;
            for (int i = 0; i < count; i++)
            {
                bool loose = collapsed && i >= 3 && i <= 11;
                if (loose && i % 2 == 0)
                    continue;
                var rotation = Quaternion.Euler(loose ? -11 : 0, loose ? 22 : 0, loose ? -18 : 0);
                bridge.Box(wood, new Vector3(26.3f + i * .246f, loose ? .077f : .11f, centre),
                    new Vector3(.214f, .095f, width), rotation);
            }
            if (!collapsed)
                foreach (int side in new[] { -1, 1 })
                    bridge.Box(brace, new Vector3(28, .15f, centre + side * width * .48f), new Vector3(3.7f, .15f, .14f));
            else
                foreach (float x in new[] { 25.8f, 30.2f })
                    bridge.Box(new Color32(239, 181, 64, 255), new Vector3(x, .39f, centre),
                        new Vector3(.19f, .34f, width));
            return bridge.Emit(collapsed ? "Bridge blocked" : "Bridge intact", transform).transform;
        }

        private void UpdateDienBien()
        {
            MapStatus map = builtFor.MapStatus;
            intactBridge.gameObject.SetActive(map.BridgeOpen);
            blockedBridge.gameObject.SetActive(!map.BridgeOpen);
            for (int i = 0; i < strikeLooks.Length; i++)
                strikeLooks[i].SetActive(map.Corridor == i + 1 && map.Stage is StrikeStage.Forecast or StrikeStage.Warning);
        }
    }
}
