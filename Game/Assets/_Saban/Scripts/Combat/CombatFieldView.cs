using System.Collections.Generic;
using System.Linq;
using Saban.Core;
using Saban.Visuals;
using UnityEngine;

namespace Saban.Combat
{
    /// <summary>Line material for routes, tracers and rings. An asset in Resources keeps its shader in builds.</summary>
    public static class CombatLook
    {
        private static Material line;

        public static Material Line
        {
            get
            {
                if (line != null) return line;
                line = Resources.Load<Material>("SabanLine");
                if (line == null) line = new Material(Shader.Find("Sprites/Default"));
                return line;
            }
        }

        public static LineRenderer NewLine(string name, Transform parent, Color color, float width, bool loop = false)
        {
            var renderer = new GameObject(name).AddComponent<LineRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.useWorldSpace = false;
            renderer.sharedMaterial = Line;
            renderer.startColor = renderer.endColor = color;
            renderer.startWidth = renderer.endWidth = width;
            renderer.loop = loop;
            renderer.numCapVertices = 2;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.positionCount = 0;
            return renderer;
        }

        /// <summary>A flat circle (or an arc from 0 to <paramref name="fill"/> of a turn) at height y.</summary>
        public static void Circle(LineRenderer renderer, Vector2 centre, float radius, float y, float fill = 1, int segments = 48)
        {
            int count = Mathf.Max(2, Mathf.CeilToInt(segments * Mathf.Clamp01(fill)) + 1);
            renderer.loop = fill >= 1;
            renderer.positionCount = renderer.loop ? count - 1 : count;
            for (int i = 0; i < renderer.positionCount; i++)
            {
                float a = Mathf.PI / 2 - i / (float)(count - 1) * Mathf.PI * 2 * Mathf.Clamp01(fill);
                renderer.SetPosition(i, new Vector3(centre.x + Mathf.Cos(a) * radius, y, centre.y + Mathf.Sin(a) * radius));
            }
        }
    }

    /// <summary>
    /// The grey DevCombat sand table drawn from <see cref="CombatMap"/>: board, grid, obstacles, trenches, bunker,
    /// objectives A/B/C, the six bases, flying shells and impacts. One <see cref="SquadView"/> per squad. Field
    /// coordinates map to world (x, 0, y), so the session's ground ray needs no transform. Reads state only.
    /// </summary>
    public sealed partial class CombatFieldView : MonoBehaviour
    {
        private static readonly Color32 Board = new Color32(142, 146, 140, 255);
        private static readonly Color32 BoardDark = new Color32(122, 127, 121, 255);
        private static readonly Color32 GridInk = new Color32(160, 164, 157, 255);
        private static readonly Color32 Stone = new Color32(96, 100, 104, 255);
        private static readonly Color32 StoneTop = new Color32(118, 122, 126, 255);
        private static readonly Color32 Frame = new Color32(118, 80, 50, 255);
        private static readonly Color32 FrameDark = new Color32(84, 56, 36, 255);
        private static readonly Color32 Mud = new Color32(92, 78, 62, 255);
        private static readonly Color32 Sand = new Color32(196, 172, 120, 255);
        private static readonly Color32 Concrete = new Color32(170, 168, 160, 255);
        private static readonly Color32 Slit = new Color32(30, 32, 30, 255);
        private static readonly Color32 Pole = new Color32(230, 226, 214, 255);
        private static readonly Color32 Neutral = new Color32(236, 232, 220, 255);

        [SerializeField] private LocalCombatSession session;
        [SerializeField] private SquadView squadPrefab;

        private readonly Dictionary<int, SquadView> views = new Dictionary<int, SquadView>();
        private readonly List<ObjectiveLook> objectiveLooks = new List<ObjectiveLook>();
        private readonly List<BaseLook> baseLooks = new List<BaseLook>();
        private readonly List<ShellLook> shells = new List<ShellLook>();
        private readonly List<Impact> impacts = new List<Impact>();
        private Transform squadsRoot, effectsRoot;
        private ICombatBoard builtFor;
        private ICombatPresentation remote;
        private ICombatPresentation Source => remote ?? session;
        private int lastEvent = -1;

        private sealed class ObjectiveLook
        {
            public Transform Flag;
            public Renderer Cloth;
            public LineRenderer Edge, Progress;
        }

        private sealed class BaseLook
        {
            public LineRenderer Edge, Raid;
            public Transform Shield;
        }

        private sealed class ShellLook
        {
            public Shell Shell;
            public Transform Ball;
            public LineRenderer Mark;
        }

        private sealed class Impact
        {
            public Transform Puff;
            public float Born;
            public float Radius;
        }

        public LocalCombatSession Session => session;

        public void Configure(LocalCombatSession session, SquadView squadPrefab)
        {
            this.session = session;
            this.squadPrefab = squadPrefab;
        }

        public void ConfigureRemote(ICombatPresentation source, SquadView prefab)
        {
            remote = source;
            squadPrefab = prefab;
        }

        private void LateUpdate()
        {
            if (Source?.Board == null)
                return;
            if (builtFor != Source.Board)
                Rebuild(Source.Board);
            SyncSquads();
            UpdateObjectives();
            UpdateBases();
            UpdateShells();
            UpdateImpacts();
            if (builtFor.Map.IsDienBien)
                UpdateDienBien();
        }

        private void Rebuild(ICombatBoard field)
        {
            foreach (Transform child in transform.Cast<Transform>().ToList())
                Destroy(child.gameObject);
            views.Clear();
            objectiveLooks.Clear();
            baseLooks.Clear();
            shells.Clear();
            impacts.Clear();
            builtFor = field;
            lastEvent = field.Events.Count > 0 ? field.Events[field.Events.Count - 1].Sequence : -1;

            var artTimer = Debug.isDebugBuild && field.Map.IsDienBien ? System.Diagnostics.Stopwatch.StartNew() : null;
            if (field.Map.IsDienBien)
                BuildDienBien(field.Map);
            else
            {
                BuildBoard(field.Map);
                BuildObstacles(field.Map);
            }
            BuildCovers(field.Map);
            BuildObjectives(field);
            BuildBases(field);
            if (field.Map.IsDienBien && woodland != null) woodland.Finish();
            if (artTimer != null) Debug.Log($"[Saban Landscape] field setup {artTimer.Elapsed.TotalMilliseconds:F1} ms");
            squadsRoot = new GameObject("Squads").transform;
            squadsRoot.SetParent(transform, false);
            effectsRoot = new GameObject("Effects").transform;
            effectsRoot.SetParent(transform, false);
        }

        private void BuildBoard(CombatMap map)
        {
            var board = new MeshBuilder();
            Vector2 size = map.Size;
            board.Box(Board, new Vector3(size.x / 2, -.15f, size.y / 2), new Vector3(size.x, .3f, size.y));
            // Checker of 4 m tiles so distances read at a glance.
            for (int x = 0; x < size.x / 4; x++)
            for (int y = 0; y < size.y / 4; y++)
                if ((x + y) % 2 == 0)
                    board.Box(BoardDark, new Vector3(x * 4 + 2, -.004f, y * 4 + 2), new Vector3(4, .01f, 4));
            for (int x = 0; x <= size.x; x += 4)
                board.Box(GridInk, new Vector3(x, .003f, size.y / 2), new Vector3(.05f, .01f, size.y));
            for (int y = 0; y <= size.y; y += 4)
                board.Box(GridInk, new Vector3(size.x / 2, .003f, y), new Vector3(size.x, .01f, .05f));
            const float rim = 1.2f;
            board.Box(Frame, new Vector3(size.x / 2, -.05f, -rim / 2), new Vector3(size.x + rim * 2, .5f, rim));
            board.Box(Frame, new Vector3(size.x / 2, -.05f, size.y + rim / 2), new Vector3(size.x + rim * 2, .5f, rim));
            board.Box(Frame, new Vector3(-rim / 2, -.05f, size.y / 2), new Vector3(rim, .5f, size.y));
            board.Box(Frame, new Vector3(size.x + rim / 2, -.05f, size.y / 2), new Vector3(rim, .5f, size.y));
            board.Box(FrameDark, new Vector3(size.x / 2, -1.4f, size.y / 2), new Vector3(size.x + rim * 2, 2.2f, size.y + rim * 2));
            board.Emit("Board", transform, false);
        }

        private void BuildObstacles(CombatMap map)
        {
            var rocks = new MeshBuilder();
            for (int i = 0; i < map.Obstacles.Count; i++)
            {
                MapRect r = map.Obstacles[i];
                float height = Mathf.Min(r.Size.x, r.Size.y) <= 1.2f ? .9f : 1.6f;
                Vector3 c = new Vector3(r.Center.x, height / 2, r.Center.y);
                rocks.Box(Stone, c, new Vector3(r.Size.x, height, r.Size.y));
                rocks.Box(StoneTop, c + new Vector3(0, height / 2 + .04f, 0), new Vector3(r.Size.x - .16f, .08f, r.Size.y - .16f));
                // A few loose boulders hugging the long sides make the blocks read as terrain, not boxes.
                int stones = Mathf.CeilToInt(Mathf.Max(r.Size.x, r.Size.y) / 2);
                for (int s = 0; s < stones; s++)
                {
                    float t = (s + .5f) / stones;
                    bool alongX = r.Size.x >= r.Size.y;
                    float side = MeshBuilder.Hash(i * 17 + s) > .5f ? 1 : -1;
                    Vector3 at = alongX
                        ? new Vector3(r.Min.x + t * r.Size.x, .18f, r.Center.y + side * (r.Size.y / 2 - .05f))
                        : new Vector3(r.Center.x + side * (r.Size.x / 2 - .05f), .18f, r.Min.y + t * r.Size.y);
                    rocks.Sphere(Stone, at, new Vector3(.32f, .24f, .28f), Quaternion.Euler(0, s * 47, 0), .25f, i * 7 + s);
                }
            }
            rocks.Emit("Obstacles", transform);
        }

        private void BuildCovers(CombatMap map)
        {
            var cover = new MeshBuilder();
            foreach (CoverArea area in map.Covers)
            {
                MapRect r = area.Area;
                Vector3 c = new Vector3(r.Center.x, 0, r.Center.y);
                if (area.Kind == CoverKind.Trench)
                {
                    cover.Box(Mud, c + new Vector3(0, .005f, 0), new Vector3(r.Size.x, .02f, r.Size.y));
                    bool alongX = r.Size.x >= r.Size.y;
                    int bags = Mathf.CeilToInt((alongX ? r.Size.x : r.Size.y) / .45f);
                    for (int side = -1; side <= 1; side += 2)
                    for (int b = 0; b < bags; b++)
                    {
                        float t = (b + .5f) / bags - .5f;
                        Vector3 at = alongX
                            ? c + new Vector3(t * r.Size.x, .1f, side * (r.Size.y / 2 + .1f))
                            : c + new Vector3(side * (r.Size.x / 2 + .1f), .1f, t * r.Size.y);
                        cover.Sphere(Sand, at, alongX ? new Vector3(.24f, .12f, .14f) : new Vector3(.14f, .12f, .24f),
                            Quaternion.identity);
                    }
                }
                else
                {
                    cover.Box(Concrete, c + new Vector3(0, .35f, 0), new Vector3(r.Size.x, .7f, r.Size.y));
                    cover.Box(Concrete, c + new Vector3(0, .78f, 0), new Vector3(r.Size.x + .3f, .16f, r.Size.y + .3f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        cover.Box(Slit, c + new Vector3(side * (r.Size.x / 2 + .005f), .52f, 0), new Vector3(.02f, .1f, r.Size.y * .6f));
                        cover.Box(Slit, c + new Vector3(0, .52f, side * (r.Size.y / 2 + .005f)), new Vector3(r.Size.x * .6f, .1f, .02f));
                    }
                }
            }
            cover.Emit("Cover", transform);
        }

        private void BuildObjectives(ICombatBoard field)
        {
            foreach (ObjectiveState objective in field.Objectives)
            {
                var root = new GameObject($"Objective {Letter(objective.Index - 1)}").transform;
                root.SetParent(transform, false);
                root.localPosition = new Vector3(objective.Position.x, 0, objective.Position.y);
                var pole = new MeshBuilder();
                pole.Cylinder(Stone, Vector3.zero, .45f, .12f, 10);
                pole.Cylinder(Pole, new Vector3(0, .12f, 0), .05f, 2.4f, 6);
                pole.Sphere(Pole, new Vector3(0, 2.55f, 0), .09f);
                pole.Emit("Pole", root);
                var cloth = new MeshBuilder();
                cloth.Box(Color.white, new Vector3(.38f, 2.2f, 0), new Vector3(.7f, .44f, .03f));
                Transform flag = cloth.Emit("Flag", root).transform;
                var look = new ObjectiveLook
                {
                    Flag = flag,
                    Cloth = flag.GetComponentInChildren<Renderer>(),
                    Edge = CombatLook.NewLine("Zone", transform, new Color(1, 1, 1, .7f), .09f, true),
                    Progress = CombatLook.NewLine("Progress", transform, Color.white, .22f)
                };
                CombatLook.Circle(look.Edge, objective.Position, field.Rules.ObjectiveRadius, .03f);
                objectiveLooks.Add(look);
            }
        }

        private void BuildBases(ICombatBoard field)
        {
            foreach (BaseState home in field.Bases)
            {
                Color32 tint = Factions.Tint(home.Slot.Value);
                var root = new GameObject($"Base {home.Slot.Value}").transform;
                root.SetParent(transform, false);
                root.localPosition = new Vector3(home.Position.x, 0, home.Position.y);
                if (field.Map.IsDienBien && woodland != null) woodland.Camp(root,tint);
                else
                {
                    var camp = new MeshBuilder();
                    if (!field.Map.IsDienBien || !LandscapePreview)
                        camp.Cylinder(Darken(tint, .55f), new Vector3(0, 0, 0), field.Rules.RaidRadius, .03f, 28);
                    camp.Roof(Darken(tint, .9f), new Vector3(-1.1f, .45f, .9f), new Vector3(1.6f, .9f, 1.2f), Quaternion.Euler(0, 20, 0));
                    camp.Roof(Darken(tint, .8f), new Vector3(1.2f, .4f, -.8f), new Vector3(1.4f, .8f, 1.1f), Quaternion.Euler(0, -35, 0));
                    camp.Box(Frame, new Vector3(.9f, .2f, 1.1f), new Vector3(.5f, .4f, .4f));
                    camp.Box(Frame, new Vector3(1.3f, .15f, 1.25f), new Vector3(.3f, .3f, .3f));
                    camp.Cylinder(Pole, new Vector3(0, 0, 0), .05f, 2.2f, 6);
                    camp.Box(tint, new Vector3(.34f, 1.95f, 0), new Vector3(.62f, .4f, .03f));
                    camp.Emit("Camp", root);
                }
                var shield = new MeshBuilder();
                shield.Cylinder(new Color32(255, 214, 90, 255), Vector3.zero, .55f, .02f, 6);
                shield.Box(new Color32(255, 240, 180, 255), new Vector3(0, .03f, 0), new Vector3(.18f, .02f, .5f));
                Transform guard = shield.Emit("Raided", root, false).transform;
                guard.localPosition = new Vector3(0, 2.75f, 0);
                guard.localRotation = Quaternion.Euler(90, 0, 0);
                var look = new BaseLook
                {
                    Edge = CombatLook.NewLine("Base edge", transform, WithAlpha(tint, .55f), .08f, true),
                    Raid = CombatLook.NewLine("Raid", transform, Color.white, .24f),
                    Shield = guard
                };
                CombatLook.Circle(look.Edge, home.Position, field.Rules.BaseRadius, .03f, 1, 64);
                baseLooks.Add(look);
            }
        }

        private void SyncSquads()
        {
            // Settled squads (captured or defeated) leave the field model; drop their views once they have faded.
            foreach (int id in views.Keys.Where(id => builtFor.Squad(new UnitId(id)) == null).ToList())
            {
                Destroy(views[id].gameObject);
                views.Remove(id);
            }
            foreach (CombatSquad squad in builtFor.Squads)
            {
                if (views.ContainsKey(squad.Id.Value) || squadPrefab == null)
                    continue;
                SquadView view = Instantiate(squadPrefab, squadsRoot);
                view.Bind(squad, Source);
                views.Add(squad.Id.Value, view);
            }
        }

        private void UpdateObjectives()
        {
            for (int i = 0; i < objectiveLooks.Count; i++)
            {
                ObjectiveState state = builtFor.Objectives[i];
                ObjectiveLook look = objectiveLooks[i];
                Color32 owner = state.Owner.HasValue ? Factions.Tint(state.Owner.Value.Value) : Neutral;
                look.Cloth.sharedMaterial = Palette.Get(owner);
                look.Flag.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 2.3f + i) * 12, 0);
                Color edge = state.Contested ? new Color(1, .35f, .25f, .9f) : WithAlpha(owner, .75f);
                look.Edge.startColor = look.Edge.endColor = edge;
                if (state.Capturing.HasValue && state.Progress > 0)
                {
                    look.Progress.startColor = look.Progress.endColor = (Color)Factions.Tint(state.Capturing.Value.Value);
                    CombatLook.Circle(look.Progress, state.Position, builtFor.Rules.ObjectiveRadius - .25f, .05f,
                        state.Progress / builtFor.Rules.ObjectiveSeconds);
                }
                else
                {
                    look.Progress.positionCount = 0;
                }
            }
        }

        private void UpdateBases()
        {
            for (int i = 0; i < baseLooks.Count; i++)
            {
                BaseState state = builtFor.Bases[i];
                BaseLook look = baseLooks[i];
                look.Shield.gameObject.SetActive(state.Protected);
                look.Shield.localRotation = Quaternion.Euler(90, Time.time * 60, 0);
                if (state.Raider.HasValue && state.RaidProgress > 0)
                {
                    look.Raid.startColor = look.Raid.endColor = (Color)Factions.Tint(state.Raider.Value.Value);
                    CombatLook.Circle(look.Raid, state.Position, builtFor.Rules.RaidRadius + .3f, .05f,
                        state.RaidProgress / builtFor.Rules.RaidSeconds);
                }
                else
                {
                    look.Raid.positionCount = 0;
                }
            }
        }

        private void UpdateShells()
        {
            var live = builtFor.Shells;
            for (int i = shells.Count - 1; i >= 0; i--)
            {
                if (live.Contains(shells[i].Shell)) continue;
                Destroy(shells[i].Ball.gameObject);
                Destroy(shells[i].Mark.gameObject);
                shells.RemoveAt(i);
            }
            foreach (Shell shell in live)
            {
                ShellLook look = shells.FirstOrDefault(s => s.Shell == shell);
                if (look == null)
                {
                    var ball = new MeshBuilder();
                    ball.Sphere(new Color32(40, 40, 36, 255), Vector3.zero, .16f);
                    look = new ShellLook
                    {
                        Shell = shell,
                        Ball = ball.Emit("Shell", effectsRoot, false).transform,
                        Mark = CombatLook.NewLine("Shell target", effectsRoot, new Color(1, .3f, .2f, .8f), .07f, true)
                    };
                    float splash = builtFor.Squad(shell.Squad)?.Stats.Splash ?? 3;
                    CombatLook.Circle(look.Mark, shell.Target, splash, .06f, 1, 32);
                    shells.Add(look);
                }
                float t = Mathf.Clamp01((float)((builtFor.Time - shell.LaunchedAt) / (shell.LandsAt - shell.LaunchedAt)));
                Vector2 flat = Vector2.Lerp(shell.From, shell.Target, t);
                float arc = 4 * t * (1 - t) * Mathf.Max(4, Vector2.Distance(shell.From, shell.Target) * .35f);
                look.Ball.localPosition = new Vector3(flat.x, .6f + arc, flat.y);
                bool visible = Source.RevealAll || shell.Owner.Equals(Source.Controlled) || t > .5f;
                look.Ball.gameObject.SetActive(visible);
                look.Mark.enabled = visible;
            }
        }

        private void UpdateImpacts()
        {
            IReadOnlyList<CombatEvent> events = builtFor.Events;
            for (int i = 0; i < events.Count; i++)
            {
                CombatEvent e = events[i];
                if (e.Sequence <= lastEvent) continue;
                lastEvent = e.Sequence;
                if (e.Kind == CombatEventKind.ShellLanded)
                    SpawnImpact(e.Position, 3);
                else if (e.Kind == CombatEventKind.Defeated)
                    SpawnImpact(e.Position, 1.2f);
            }
            for (int i = impacts.Count - 1; i >= 0; i--)
            {
                Impact impact = impacts[i];
                float age = Time.time - impact.Born;
                if (age > .7f)
                {
                    Destroy(impact.Puff.gameObject);
                    impacts.RemoveAt(i);
                    continue;
                }
                float k = age / .7f;
                float r = Mathf.Lerp(.3f, impact.Radius, Mathf.Sqrt(k));
                impact.Puff.localScale = new Vector3(r, Mathf.Lerp(1.2f, .2f, k) * r * .6f, r);
            }
        }

        private void SpawnImpact(Vector2 at, float radius)
        {
            var puff = new MeshBuilder();
            // Reduced flashes removes the bright expanding burst, not the persistent warning geometry/text.
            if (!PlayerInputGate.ReduceFlashes)
                puff.Sphere(new Color32(255, 196, 96, 255), Vector3.zero, new Vector3(1, 1, 1), Quaternion.identity, .3f, impacts.Count);
            puff.Sphere(new Color32(110, 104, 96, 255), new Vector3(.3f, .4f, .2f), new Vector3(.7f, .7f, .7f), Quaternion.identity, .3f, 5);
            Transform t = puff.Emit("Impact", effectsRoot, false).transform;
            t.localPosition = new Vector3(at.x, .1f, at.y);
            impacts.Add(new Impact { Puff = t, Born = Time.time, Radius = radius });
        }

        /// <summary>Letter for a 0-based position in the objective list; <see cref="ObjectiveState.Index"/> is 1-based.</summary>
        public static string Letter(int index) => ((char)('A' + index)).ToString();

        private static Color WithAlpha(Color32 color, float alpha)
        {
            Color c = color;
            c.a = alpha;
            return c;
        }

        private static Color32 Darken(Color32 c, float f) =>
            new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), 255);
    }
}
