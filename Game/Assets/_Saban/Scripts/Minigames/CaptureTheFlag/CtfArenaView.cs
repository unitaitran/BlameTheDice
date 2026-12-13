using System.Collections.Generic;
using Saban.Visuals;
using UnityEngine;

namespace Saban.Ctf
{
    /// <summary>
    /// Builds the schoolyard arena from <see cref="CtfArena"/> data and mirrors the session snapshot with prefab views.
    /// Avatars and flags are keyed by slot and flag ID, so a restarted or smaller round leaves nothing behind.
    /// </summary>
    public sealed class CtfArenaView : MonoBehaviour
    {
        private static readonly Color32 Court = new Color32(232, 196, 132, 255);
        private static readonly Color32 CourtEdge = new Color32(205, 160, 98, 255);
        private static readonly Color32 Line = new Color32(255, 246, 222, 255);
        private static readonly Color32 Grass = new Color32(126, 186, 92, 255);
        private static readonly Color32 GrassDark = new Color32(92, 156, 76, 255);
        private static readonly Color32 Wood = new Color32(196, 121, 66, 255);
        private static readonly Color32 WoodDark = new Color32(150, 86, 50, 255);
        private static readonly Color32 Cream = new Color32(255, 243, 206, 255);
        private static readonly Color32 Leaf = new Color32(84, 160, 84, 255);
        private static readonly Color32 LeafLight = new Color32(132, 196, 96, 255);
        private static readonly Color32 Bark = new Color32(120, 76, 48, 255);

        [SerializeField] private CtfSessionSource session;
        [SerializeField] private CtfAvatarView studentPrefab;
        [SerializeField] private CtfFlagModel flagPrefab;

        private readonly Dictionary<int, CtfAvatarView> avatars = new Dictionary<int, CtfAvatarView>();
        private readonly Dictionary<int, CtfFlagModel> flags = new Dictionary<int, CtfFlagModel>();
        private readonly HashSet<int> seen = new HashSet<int>();
        private readonly List<int> stale = new List<int>();
        private Transform scenery, actors;

        public IReadOnlyDictionary<int, CtfAvatarView> Avatars => avatars;
        public IReadOnlyDictionary<int, CtfFlagModel> Flags => flags;

        public void Configure(CtfSessionSource session, CtfAvatarView studentPrefab, CtfFlagModel flagPrefab)
        {
            this.session = session;
            this.studentPrefab = studentPrefab;
            this.flagPrefab = flagPrefab;
        }

        private void Awake()
        {
            scenery = new GameObject("Schoolyard").transform;
            scenery.SetParent(transform, false);
            actors = new GameObject("Actors").transform;
            actors.SetParent(transform, false);
            BuildScenery();
        }

        private void LateUpdate()
        {
            if (session == null || studentPrefab == null || flagPrefab == null)
                return;

            CtfSnapshot state = session.Snapshot;
            float time = Time.time, delta = Time.deltaTime;

            seen.Clear();
            foreach (CtfPlayerView player in state.Players)
            {
                seen.Add(player.Slot);
                int general = session.GeneralOf(player.Slot);
                if (!avatars.TryGetValue(player.Slot, out CtfAvatarView avatar) || avatar == null)
                {
                    avatar = Instantiate(studentPrefab, actors);
                    avatar.Bind(player.Slot, general);
                    avatars[player.Slot] = avatar;
                }
                avatar.Apply(player, player.Slot == state.LocalSlot, time, delta);
            }
            Prune(avatars);

            seen.Clear();
            foreach (CtfFlagView flag in state.Flags)
            {
                seen.Add(flag.Id);
                if (!flags.TryGetValue(flag.Id, out CtfFlagModel view) || view == null)
                {
                    view = Instantiate(flagPrefab, actors);
                    view.Bind(flag.Id);
                    flags[flag.Id] = view;
                }
                Transform socket = flag.Carrier != 0 && avatars.TryGetValue(flag.Carrier, out CtfAvatarView carrier)
                    ? carrier.CarrySocket : null;
                view.Apply(flag, socket, time);
            }
            Prune(flags);
        }

        private void Prune<T>(Dictionary<int, T> views) where T : Component
        {
            stale.Clear();
            foreach (KeyValuePair<int, T> pair in views)
                if (!seen.Contains(pair.Key))
                    stale.Add(pair.Key);
            foreach (int key in stale)
            {
                if (views[key] != null)
                    Destroy(views[key].gameObject);
                views.Remove(key);
            }
        }

        private void BuildScenery()
        {
            float w = CtfArena.HalfWidth, d = CtfArena.HalfDepth;
            var ground = new MeshBuilder();
            ground.Box(GrassDark, new Vector3(0, -.35f, 0), new Vector3(w * 2 + 16, .6f, d * 2 + 14));
            ground.Box(Grass, new Vector3(0, -.08f, 0), new Vector3(w * 2 + 3.2f, .12f, d * 2 + 3.2f));
            ground.Box(CourtEdge, new Vector3(0, -.04f, 0), new Vector3(w * 2 + .5f, .08f, d * 2 + .5f));
            ground.Box(Court, new Vector3(0, -.02f, 0), new Vector3(w * 2, .08f, d * 2));
            // Painted court lines: border, half-way line and a centre ring around the three flag spawns.
            const float line = .06f;
            ground.Box(Line, new Vector3(0, .021f, d - .25f), new Vector3(w * 2 - .5f, .004f, line));
            ground.Box(Line, new Vector3(0, .021f, -d + .25f), new Vector3(w * 2 - .5f, .004f, line));
            ground.Box(Line, new Vector3(w - .25f, .021f, 0), new Vector3(line, .004f, d * 2 - .5f));
            ground.Box(Line, new Vector3(-w + .25f, .021f, 0), new Vector3(line, .004f, d * 2 - .5f));
            for (int i = 0; i < 40; i++)
            {
                float a0 = i * Mathf.PI * 2 / 40, a1 = (i + 1) * Mathf.PI * 2 / 40;
                Ring(ground, Line, Vector3.up * .021f, 3.85f, 3.85f + line, a0, a1, 2.2f);
            }
            ground.Emit("Ground", scenery);

            var props = new MeshBuilder();
            BuildFence(props, w + .45f, d + .45f);
            foreach (Rect obstacle in CtfArena.Obstacles)
                BuildBench(props, obstacle);
            for (int flag = 1; flag <= CtfArena.FlagCount; flag++)
            {
                Vector2 spawn = CtfArena.Spawn(flag);
                var centre = new Vector3(spawn.x, 0, spawn.y);
                props.Cylinder(Cream, centre + Vector3.up * .02f, .55f, .03f, 20);
                props.Cylinder(Court, centre + Vector3.up * .05f, .42f, .012f, 20);
            }
            BuildTrees(props, w, d);
            props.Emit("Props", scenery);

            for (int slot = 1; slot <= 6; slot++)
                BuildHome(slot);
        }

        private static void Ring(MeshBuilder mesh, Color32 color, Vector3 centre, float inner, float outer,
            float a0, float a1, float squash)
        {
            // An ellipse squashed along z so the ring fits between the benches.
            Vector3 P(float r, float a) => centre + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r / squash);
            mesh.Quad(color, P(inner, a0), P(inner, a1), P(outer, a1), P(outer, a0));
        }

        private void BuildHome(int slot)
        {
            Vector2 home = CtfArena.Home(slot);
            var centre = new Vector3(home.x, 0, home.y);
            Color32 tint = Factions.Tint(slot);
            Color32 pale = Color32.Lerp(tint, Cream, .55f);
            var pad = new MeshBuilder();
            pad.Cylinder(tint, centre, CtfArena.HomeRadius, .05f, 28);
            pad.Cylinder(pale, centre + Vector3.up * .05f, CtfArena.HomeRadius - .14f, .012f, 28);
            Symbol(pad, slot, centre + Vector3.up * .064f, .38f, tint);

            // A pennant on the outer rim shows whose zone it is from any angle.
            Vector3 outward = centre.sqrMagnitude > 0 ? centre.normalized : Vector3.forward;
            Vector3 pole = centre + outward * (CtfArena.HomeRadius + .12f);
            pad.Cylinder(Wood, pole, .04f, 1.5f, 6);
            pad.Box(tint, pole + new Vector3(.22f, 1.32f, 0), new Vector3(.44f, .28f, .03f));
            pad.Emit($"Home {slot}", scenery);
        }

        /// <summary>Same shapes as the UI faction symbols: star, circle, triangle, square, diamond, hexagon.</summary>
        private static void Symbol(MeshBuilder mesh, int slot, Vector3 centre, float r, Color32 color)
        {
            int sides;
            float twist = Mathf.PI / 2, inner = 1;
            switch (slot)
            {
                case 1: sides = 10; inner = .45f; break;
                case 2: sides = 24; break;
                case 3: sides = 3; break;
                case 4: sides = 4; twist = Mathf.PI / 4; r *= 1.1f; break;
                case 5: sides = 4; break;
                default: sides = 6; twist = 0; break;
            }
            var points = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = twist + i * Mathf.PI * 2 / sides;
                float radius = slot == 1 && i % 2 == 1 ? r * inner : r;
                float stretch = slot == 5 ? (i % 2 == 0 ? .78f : 1.25f) : 1;
                points[i] = centre + new Vector3(Mathf.Cos(a) * radius * stretch, 0, Mathf.Sin(a) * radius * stretch);
            }
            for (int i = 0; i < sides; i++)
                mesh.Triangle(color, centre, points[(i + 1) % sides], points[i]);
        }

        private static void BuildFence(MeshBuilder mesh, float w, float d)
        {
            void Side(Vector3 from, Vector3 to)
            {
                float length = Vector3.Distance(from, to);
                int posts = Mathf.CeilToInt(length / 1.5f);
                for (int i = 0; i <= posts; i++)
                {
                    Vector3 p = Vector3.Lerp(from, to, i / (float)posts);
                    mesh.Box(WoodDark, p + Vector3.up * .3f, new Vector3(.14f, .6f, .14f));
                }
                Vector3 mid = (from + to) * .5f;
                Quaternion along = Quaternion.LookRotation(to - from);
                mesh.Box(Wood, mid + Vector3.up * .44f, new Vector3(.08f, .1f, length), along);
                mesh.Box(Wood, mid + Vector3.up * .22f, new Vector3(.08f, .1f, length), along);
            }
            Side(new Vector3(-w, 0, -d), new Vector3(w, 0, -d));
            Side(new Vector3(w, 0, -d), new Vector3(w, 0, d));
            Side(new Vector3(w, 0, d), new Vector3(-w, 0, d));
            Side(new Vector3(-w, 0, d), new Vector3(-w, 0, -d));
        }

        /// <summary>School benches stacked as cover. The footprint is exactly the rule rectangle.</summary>
        private static void BuildBench(MeshBuilder mesh, Rect area)
        {
            var centre = new Vector3(area.center.x, 0, area.center.y);
            mesh.Box(Wood, centre + Vector3.up * .5f, new Vector3(area.width, .1f, area.height));
            mesh.Box(WoodDark, centre + Vector3.up * .22f, new Vector3(area.width - .16f, .44f, area.height - .16f));
            mesh.Box(Cream, centre + Vector3.up * .62f, new Vector3(area.width * .5f, .14f, area.height * .45f));
            mesh.Box(new Color32(243, 69, 54, 255), centre + new Vector3(area.width * .3f, .6f, 0),
                new Vector3(.18f, .12f, .18f));
        }

        private static void BuildTrees(MeshBuilder mesh, float w, float d)
        {
            for (int i = 0; i < 30; i++)
            {
                float a = i / 30f * Mathf.PI * 2 + MeshBuilder.Hash(i) * .2f;
                float r = 1.08f + MeshBuilder.Hash(i + 99) * .1f;
                var p = new Vector3(Mathf.Cos(a) * (w + 3) * r, 0, Mathf.Sin(a) * (d + 3) * r);
                if (p.z < -d - 1) continue; // Keep the near edge open for the camera.
                float h = .8f + MeshBuilder.Hash(i + 7) * .6f;
                mesh.Cylinder(Bark, p, .12f, h, 6);
                mesh.Sphere(i % 2 == 0 ? Leaf : LeafLight, p + Vector3.up * (h + .45f), .7f + MeshBuilder.Hash(i + 3) * .3f);
            }
        }
    }
}
