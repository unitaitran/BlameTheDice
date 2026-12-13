using System.Linq;
using Saban.Core;
using Saban.Visuals;
using UnityEngine;

namespace Saban.Combat
{
    /// <summary>
    /// Draws one squad as 2–4 plastic toy soldiers on a faction disc, with health and suppression bars, a white flag
    /// when it surrenders and a ring that fills while it is being taken prisoner or rescued. Purely visual: it reads
    /// <see cref="CombatSquad"/> and never changes it. The prefab supplies the anchors; meshes are built at bind time.
    /// </summary>
    public sealed class SquadView : MonoBehaviour
    {
        private static readonly Color32 Skin = new Color32(255, 214, 170, 255);
        private static readonly Color32 Dark = new Color32(40, 44, 40, 255);
        private static readonly Color32 Steel = new Color32(92, 98, 96, 255);
        private static readonly Color32 Wood = new Color32(150, 98, 58, 255);
        private static readonly Color32 White = new Color32(250, 248, 240, 255);
        private static readonly Color32 Amber = new Color32(255, 200, 71, 255);

        [SerializeField] private Transform figures;
        [SerializeField] private Transform bars;

        private CombatSquad squad;
        private ICombatPresentation session;
        private Transform health, suppression, whiteFlag, selection, progress, body;
        private Renderer progressRenderer;
        private LineRenderer tracer, route;
        private double shownShot = double.NegativeInfinity;
        private float tracerUntil, fade = 1;
        private Vector3 shownPosition;
        private bool placed, seen;

        public CombatSquad Squad => squad;

        public void Bind(CombatSquad squad, ICombatPresentation session)
        {
            this.squad = squad;
            this.session = session;
            name = $"Squad {squad.Id.Value} {squad.Kind} slot {squad.Owner.Value}";
            Build();
        }

        private void Build()
        {
            Color32 tint = Factions.Tint(squad.Owner.Value);
            figures.localScale = Vector3.one * 1.25f;
            body = new GameObject("Body").transform;
            body.SetParent(figures, false);

            var disc = new MeshBuilder();
            disc.Cylinder(Darker(tint, .75f), new Vector3(0, 0, 0), .78f, .06f, 20);
            disc.Cylinder(tint, new Vector3(0, .06f, 0), .7f, .02f, 20);
            disc.Emit("Faction disc", figures, false);

            var soldiers = new MeshBuilder();
            Vector3[] spots = Formation(squad.Stats.Soldiers);
            for (int i = 0; i < spots.Length; i++)
                Soldier(soldiers, tint, spots[i], i);
            if (squad.Kind == UnitKind.Mortar)
            {
                soldiers.Cylinder(Steel, new Vector3(0, .08f, .12f), .16f, .03f, 10);
                soldiers.Box(Steel, new Vector3(0, .28f, .05f), new Vector3(.07f, .5f, .07f), Quaternion.Euler(-35, 0, 0));
                soldiers.Box(Dark, new Vector3(0, .17f, -.08f), new Vector3(.18f, .03f, .03f), Quaternion.Euler(0, 0, 25));
            }
            soldiers.Emit("Soldiers", body);

            var sel = new MeshBuilder();
            sel.Cylinder(Amber, Vector3.zero, .98f, .02f, 28);
            selection = sel.Emit("Selection", figures, false).transform;
            selection.localPosition = new Vector3(0, .004f, 0);

            var ring = new MeshBuilder();
            ring.Cylinder(White, Vector3.zero, 1, .03f, 28);
            progress = ring.Emit("Prisoner progress", figures, false).transform;
            progress.localPosition = new Vector3(0, .012f, 0);
            progressRenderer = progress.GetComponentInChildren<Renderer>();

            var flag = new MeshBuilder();
            flag.Box(Wood, new Vector3(0, .55f, 0), new Vector3(.04f, 1.1f, .04f));
            flag.Box(White, new Vector3(.22f, .95f, 0), new Vector3(.4f, .26f, .02f));
            whiteFlag = flag.Emit("White flag", figures).transform;

            var back = new MeshBuilder();
            back.Box(Dark, new Vector3(0, 0, 0), new Vector3(1.24f, .2f, .02f));
            back.Box(Dark, new Vector3(0, -.2f, 0), new Vector3(1.24f, .12f, .02f));
            back.Emit("Bar back", bars, false);
            health = Bar("Health", new Color32(120, 210, 90, 255), 0);
            suppression = Bar("Suppression", new Color32(255, 150, 60, 255), -.2f, .08f);

            tracer = CombatLook.NewLine("Tracer", transform.parent, new Color(1f, .92f, .55f, 1), .05f);
            route = CombatLook.NewLine("Route", transform.parent, new Color(1f, .86f, .3f, .8f), .07f);
        }

        private Transform Bar(string title, Color32 color, float y, float height = .14f)
        {
            var pivot = new GameObject(title).transform;
            pivot.SetParent(bars, false);
            pivot.localPosition = new Vector3(-.6f, y, -.012f);
            var fill = new MeshBuilder();
            fill.Box(color, new Vector3(.6f, 0, 0), new Vector3(1.2f, height, .02f));
            fill.Emit(title + " fill", pivot, false);
            return pivot;
        }

        private static Vector3[] Formation(int count) => count switch
        {
            2 => new[] { new Vector3(-.22f, 0, 0), new Vector3(.24f, 0, -.08f) },
            3 => new[] { new Vector3(0, 0, .26f), new Vector3(-.28f, 0, -.18f), new Vector3(.28f, 0, -.18f) },
            _ => new[] { new Vector3(-.26f, 0, .24f), new Vector3(.26f, 0, .24f), new Vector3(-.26f, 0, -.24f),
                new Vector3(.26f, 0, -.24f) }
        };

        /// <summary>A classic one-colour army man: base plate, legs, torso, head, and a kind-specific hat and tool.</summary>
        private void Soldier(MeshBuilder mesh, Color32 tint, Vector3 at, int index)
        {
            Color32 shade = Darker(tint, .82f);
            float turn = (MeshBuilder.Hash(index * 31 + squad.Id.Value) - .5f) * 30;
            var spin = Quaternion.Euler(0, turn, 0);
            Vector3 P(float x, float y, float z) => at + spin * new Vector3(x, y, z);
            mesh.Cylinder(shade, at + new Vector3(0, .06f, 0), .11f, .025f, 8);
            mesh.Box(shade, P(-.045f, .2f, 0), new Vector3(.07f, .24f, .08f), spin);
            mesh.Box(shade, P(.045f, .2f, .02f), new Vector3(.07f, .24f, .08f), spin * Quaternion.Euler(-12, 0, 0));
            mesh.Box(tint, P(0, .42f, 0), new Vector3(.2f, .24f, .13f), spin);
            mesh.Sphere(tint, P(0, .6f, 0), .075f);
            switch (squad.Kind)
            {
                case UnitKind.Scout:
                    mesh.Cylinder(shade, P(0, .65f, 0), .1f, .025f, 10);
                    mesh.Box(Dark, P(0, .6f, .08f), new Vector3(.1f, .04f, .05f), spin);
                    break;
                case UnitKind.Engineer:
                    mesh.Sphere(shade, P(0, .65f, 0), new Vector3(.095f, .05f, .095f), spin);
                    mesh.Box(Wood, P(.0f, .44f, -.1f), new Vector3(.03f, .36f, .03f), spin * Quaternion.Euler(0, 0, 18));
                    mesh.Box(Steel, P(.06f, .6f, -.1f), new Vector3(.08f, .1f, .02f), spin * Quaternion.Euler(0, 0, 18));
                    break;
                default:
                    mesh.Sphere(shade, P(0, .64f, 0), new Vector3(.1f, .055f, .1f), spin);
                    break;
            }
            if (squad.Kind != UnitKind.Mortar)
                mesh.Box(Dark, P(.11f, .45f, .1f), new Vector3(.03f, .03f, .3f), spin * Quaternion.Euler(-20, 0, 0));
        }

        private static Color32 Darker(Color32 c, float f) =>
            new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), 255);

        private void LateUpdate()
        {
            if (squad == null)
                return;
            bool shown = squad.OnField && (session == null || session.Sees(squad));
            if (squad.OnField) seen = shown;
            fade = Mathf.MoveTowards(fade, squad.OnField ? 1 : 0, Time.deltaTime * 2);
            figures.gameObject.SetActive(shown || seen && fade > 0 && !squad.OnField);
            bars.gameObject.SetActive(shown);

            var target = new Vector3(squad.Position.x, 0, squad.Position.y);
            shownPosition = placed ? Vector3.Lerp(shownPosition, target, 1 - Mathf.Exp(-14 * Time.deltaTime)) : target;
            placed = true;
            transform.localPosition = shownPosition;
            Vector3 facing = new Vector3(squad.Facing.x, 0, squad.Facing.y);
            if (facing.sqrMagnitude > 1e-4f)
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.LookRotation(facing),
                    1 - Mathf.Exp(-10 * Time.deltaTime));

            bool surrendered = squad.Status == SquadStatus.Surrendered;
            whiteFlag.gameObject.SetActive(surrendered);
            body.localScale = new Vector3(1, surrendered ? .72f : squad.OnField ? 1 : Mathf.Max(.05f, fade), 1);
            selection.gameObject.SetActive(session != null && session.Selected.Contains(squad));

            float captured = squad.Captor.HasValue ? squad.CaptureProgress / CombatRules.Mvp.CaptureSeconds : 0;
            float rescued = squad.RescueProgress / CombatRules.Mvp.RescueSeconds;
            float fill = Mathf.Max(captured, rescued);
            progress.gameObject.SetActive(surrendered && fill > 0);
            if (fill > 0)
            {
                progress.localScale = new Vector3(.4f + fill * .9f, 1, .4f + fill * .9f);
                progressRenderer.sharedMaterial = Palette.Get(captured >= rescued && squad.Captor.HasValue
                    ? Factions.Tint(session?.Board.Squad(squad.Captor.Value)?.Owner.Value ?? 0)
                    : new Color32(120, 220, 120, 255));
            }

            health.localScale = new Vector3(Mathf.Max(.001f, squad.HealthFraction), 1, 1);
            suppression.localScale = new Vector3(Mathf.Clamp(squad.Suppression / CombatRules.Mvp.SurrenderAt, .001f, 1), 1, 1);
            Camera view = Camera.main;
            bars.localPosition = new Vector3(0, 1.5f, 0);
            if (view != null)
                bars.rotation = Quaternion.LookRotation(bars.position - view.transform.position);

            UpdateTracer(shown);
            UpdateRoute();
        }

        private void UpdateTracer(bool shown)
        {
            if (squad.LastShot > shownShot && squad.Firing.HasValue && session != null && !squad.Stats.IsArea)
            {
                CombatSquad victim = session.Board.Squad(squad.Firing.Value);
                if (victim != null && shown)
                {
                    tracer.positionCount = 2;
                    tracer.SetPosition(0, shownPosition + new Vector3(0, .5f, 0));
                    tracer.SetPosition(1, new Vector3(victim.Position.x, .45f, victim.Position.y));
                    tracerUntil = Time.time + .09f;
                }
            }
            shownShot = squad.LastShot;
            if (Time.time > tracerUntil)
                tracer.positionCount = 0;
        }

        private void UpdateRoute()
        {
            bool mine = session != null && session.Selected.Contains(squad) && squad.Moving;
            if (!mine)
            {
                route.positionCount = 0;
                return;
            }
            var points = squad.Waypoints;
            int start = Mathf.Clamp(squad.NextWaypoint, 0, points.Count);
            route.positionCount = points.Count - start + 1;
            route.SetPosition(0, shownPosition + new Vector3(0, .1f, 0));
            for (int i = start; i < points.Count; i++)
                route.SetPosition(i - start + 1, new Vector3(points[i].x, .1f, points[i].y));
        }

        private void OnDestroy()
        {
            if (tracer != null) Destroy(tracer.gameObject);
            if (route != null) Destroy(route.gameObject);
        }
    }
}
