using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Saban.Core;
using UnityEngine;

namespace Saban.Combat
{
    /// <summary>
    /// Development check for DevCombat builds, inactive unless started with <c>-saban-combat-review &lt;folder&gt;</c>.
    /// Gives scripted orders through <see cref="LocalCombatSession.Order"/> (the same validation as the mouse),
    /// watches the rules that must never break on the real field, captures screenshots and logs PASS or FAIL.
    /// It is a test harness, not a bot.
    /// </summary>
    public sealed class CombatReviewDriver : MonoBehaviour
    {
        public const string Argument = "-saban-combat-review";

        [SerializeField] private LocalCombatSession session;
        [SerializeField] private CombatCamera view;

        private string folder;
        private readonly List<string> failures = new List<string>();
        private readonly Dictionary<CombatEventKind, int> counts = new Dictionary<CombatEventKind, int>();
        private readonly HashSet<int> defeated = new HashSet<int>(), captured = new HashSet<int>();
        private readonly Dictionary<(int round, int home), int> raids = new Dictionary<(int, int), int>();
        private CombatField field;
        private int lastEvent = -1, raider = -1;
        private bool insideReported;

        public void Configure(LocalCombatSession session, CombatCamera view)
        {
            this.session = session;
            this.view = view;
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, Argument);
            if (index < 0 || index + 1 >= args.Length || session == null)
                return;
            folder = Path.GetFullPath(args[index + 1]);
            session.KeyboardEnabled = false;
            Directory.CreateDirectory(folder);
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            field = session.Field;
            Log($"start: {session.PlayerCount} players, {Screen.width}x{Screen.height}, folder {folder}");
            // Development players show the Unity splash first; its fade would darken the first screenshot.
            yield return new WaitForSecondsRealtime(4);
            view?.Look(field.Map.Size / 2 - new Vector2(0, 1.5f), 50);
            session.Select(field.Squads.Where(s => s.Owner.Equals(session.Controlled) && s.Kind == UnitKind.Mortar));
            yield return Capture("01-planning");
            if (session.Phase != CombatPhase.Planning)
                Fail("match did not open in Planning");
            if (session.Order(field.Squads.First(s => s.IsActive), SquadOrder.Move, new Vector2(20, 18)) != OrderResult.Closed)
                Fail("an order was accepted during Planning");
            LogArmy();

            session.BeginBattle();
            yield return Frames(2);
            Advance(new PlayerSlotId(1), new Vector2(28, 18), new Vector2(22, 15), new Vector2(51, 31));
            Advance(new PlayerSlotId(2), new Vector2(28, 18), new Vector2(34, 21), null);
            CombatSquad repeat = field.Squads.First(s => s.Owner.Value == 2 && s.IsActive && s.Kind == UnitKind.Infantry);
            if (session.Order(repeat, SquadOrder.Move, new Vector2(30, 20)) != OrderResult.TooSoon)
                Fail("a second order inside the 2 s cooldown was accepted");
            if (field.Order(new PlayerSlotId(1), repeat.Id, SquadOrder.Hold, repeat.Position) != OrderResult.NotOwner)
                Fail("slot 1 could order a slot 2 squad");
            session.Select(field.Squads.Where(s => s.Owner.Value == 1 && s.IsActive && s.Kind != UnitKind.Mortar));

            Coroutine engage = StartCoroutine(Engage());
            yield return UntilBattle(12);
            yield return Capture("02-advance");
            view?.Look(new Vector2(27, 16), 26);
            yield return UntilBattle(34);
            yield return Capture("03-contact");
            session.RevealAll = true;
            view?.Look(field.Map.Size / 2 - new Vector2(0, 1.5f), 50);
            yield return UntilBattle(52);
            yield return Capture("04-reveal");
            view?.Look(field.Map.Bases[1] - new Vector2(4, 6), 28);
            yield return UntilBattle(76);
            yield return Capture("05-raid");
            view?.Look(field.Map.Size / 2 - new Vector2(0, 1.5f), 50);

            float deadline = Time.realtimeSinceStartup + field.Rules.BattleSeconds + 30;
            while (session.Phase != CombatPhase.Results && Time.realtimeSinceStartup < deadline)
                yield return null;
            StopCoroutine(engage);
            if (session.Phase != CombatPhase.Results)
                Fail("round 1 did not reach Results");
            yield return Frames(10);
            yield return Capture("06-results");
            CheckRound();

            session.NextRound();
            yield return Frames(20);
            session.RevealAll = false;
            yield return Capture("07-round2-planning");
            if (session.Phase != CombatPhase.Planning || session.Round != 2)
                Fail($"next round opened as {session.Phase} round {session.Round}");
            if (field.Squads.Any(s => s.Status == SquadStatus.Surrendered))
                Fail("a squad stayed surrendered into the next round");
            if (field.Bases.Any(b => b.Protected))
                Fail("raid protection carried into the next round");

            Log(failures.Count == 0 ? "PASS" : "FAIL: " + string.Join("; ", failures));
            yield return Frames(5);
            Application.Quit(failures.Count == 0 ? 0 : 1);
        }

        /// <summary>Opening orders: the line marches on B, the scout runs ahead, mortars stay, one engineer raids.</summary>
        private void Advance(PlayerSlotId slot, Vector2 front, Vector2 lookout, Vector2? raid)
        {
            var mine = field.Squads.Where(s => s.Owner.Equals(slot) && s.IsActive).OrderBy(s => s.Id.Value).ToList();
            CombatSquad raiderSquad = raid.HasValue ? mine.FirstOrDefault(s => s.Kind == UnitKind.Engineer) ??
                mine.FirstOrDefault(s => s.Kind == UnitKind.Infantry) : null;
            int index = 0;
            foreach (CombatSquad squad in mine)
            {
                OrderResult result;
                if (squad == raiderSquad)
                {
                    raider = squad.Id.Value;
                    result = session.Order(squad, SquadOrder.Move, raid.Value);
                }
                else if (squad.Kind == UnitKind.Mortar)
                {
                    result = session.Order(squad, SquadOrder.Move, squad.Position + (front - squad.Position).normalized * 6);
                }
                else if (squad.Kind == UnitKind.Scout)
                {
                    result = session.Order(squad, SquadOrder.Move, lookout);
                }
                else
                {
                    result = session.Order(squad, SquadOrder.Move, front + LocalCombatSession.Spread(index++, 4) * 2.2f);
                }
                if (result != OrderResult.Accepted)
                    Fail($"opening order for #{squad.Id.Value} {squad.Kind} answered {result}");
            }
        }

        /// <summary>Every few seconds, line squads that have arrived attack the nearest enemy their side can see.</summary>
        private IEnumerator Engage()
        {
            while (session.Phase == CombatPhase.Battle)
            {
                yield return new WaitForSecondsRealtime(3);
                foreach (CombatSquad squad in field.Squads.Where(s => s.IsActive && !s.Moving && s.Id.Value != raider &&
                             s.Kind != UnitKind.Mortar).ToList())
                {
                    CombatSquad enemy = field.Squads
                        .Where(e => e.IsActive && !e.Owner.Equals(squad.Owner) && field.IsVisibleTo(squad.Owner, e.Id) &&
                                    Vector2.Distance(e.Position, squad.Position) < 22)
                        .OrderBy(e => Vector2.Distance(e.Position, squad.Position)).FirstOrDefault();
                    if (enemy != null && !Equals(squad.Target, enemy.Id))
                        session.Order(squad, SquadOrder.Attack, enemy.Position, enemy.Id);
                }
            }
        }

        private void Update()
        {
            if (field == null || folder == null)
                return;
            if (!insideReported)
                foreach (CombatSquad squad in field.Squads)
                    if (squad.OnField && field.Map.Obstacles.Any(o => o.Contains(squad.Position)))
                    {
                        Fail($"#{squad.Id.Value} stood inside an obstacle at {squad.Position}");
                        insideReported = true;
                    }
            foreach (CombatEvent e in field.Events)
            {
                if (e.Sequence <= lastEvent) continue;
                lastEvent = e.Sequence;
                counts[e.Kind] = counts.TryGetValue(e.Kind, out int n) ? n + 1 : 1;
                if (e.Kind != CombatEventKind.Deployed && e.Kind != CombatEventKind.ShellLaunched)
                    Log("event " + e);
                if (e.Kind == CombatEventKind.Defeated && e.Unit.HasValue && !defeated.Add(e.Unit.Value.Value))
                    Fail($"#{e.Unit.Value.Value} defeated twice");
                if (e.Kind == CombatEventKind.Captured && e.Unit.HasValue && !captured.Add(e.Unit.Value.Value))
                    Fail($"#{e.Unit.Value.Value} captured twice");
                if (e.Kind == CombatEventKind.Raided)
                {
                    var key = (session.Round, e.Index);
                    raids[key] = raids.TryGetValue(key, out int r) ? r + 1 : 1;
                    if (raids[key] > 1)
                        Fail($"base {e.Index} paid a second raid reward in round {session.Round}");
                }
            }
        }

        private void CheckRound()
        {
            foreach (int id in defeated.Intersect(captured))
                Fail($"#{id} was both defeated and captured");
            ScoreLedger ledger = field.Ledger;
            var kinds = ledger.Events.Values.GroupBy(m => m.Kind).ToDictionary(g => g.Key, g => g.Count());
            int meritRaids = kinds.TryGetValue(MeritKind.Raid, out int mr) ? mr : 0;
            int eventRaids = counts.TryGetValue(CombatEventKind.Raided, out int er) ? er : 0;
            if (meritRaids != eventRaids)
                Fail($"ledger has {meritRaids} raid rewards but the field reported {eventRaids}");
            int meritCaptures = kinds.TryGetValue(MeritKind.UnitCaptured, out int mc) ? mc : 0;
            if (meritCaptures != captured.Count)
                Fail($"ledger has {meritCaptures} captures but the field reported {captured.Count}");
            foreach (CombatSquad squad in field.Squads)
            {
                // After settlement, captured and defeated squads are both repairing; the rest stay deployed.
                UnitState state = field.Army.Units[squad.Id].State;
                bool ok = squad.OnField ? state == UnitState.Deployed : state == UnitState.Repairing;
                if (!ok)
                    Fail($"#{squad.Id.Value} is {squad.Status} on the field but {state} in Recruitment");
            }
            foreach (int id in defeated.Union(captured))
            {
                UnitState state = field.Army.Units[new UnitId(id)].State;
                if (state != UnitState.Repairing || field.Squad(new UnitId(id)) != null)
                    Fail($"#{id} left the field as {state} and still on the field: {field.Squad(new UnitId(id)) != null}");
            }
            int shots = counts.TryGetValue(CombatEventKind.ShellLaunched, out int s) ? s : 0;
            Log($"round {session.Round}: shells {shots}, " + string.Join(", ", counts.Where(c => c.Key != CombatEventKind.Deployed)
                .OrderBy(c => c.Key).Select(c => $"{c.Key} {c.Value}")));
            Log("merit " + string.Join(" ", ledger.MeritMilli.OrderBy(m => m.Key.Value).Select(m => $"{m.Key.Value}:{m.Value / 1000f:0.###}")));
            if (shots + (counts.TryGetValue(CombatEventKind.Defeated, out int d) ? d : 0) +
                (counts.TryGetValue(CombatEventKind.Surrendered, out int su) ? su : 0) == 0)
                Fail("no fighting happened in the scripted round");
        }

        private void LogArmy()
        {
            foreach (PlayerSlotId slot in field.Roster.Slots)
                Log($"slot {slot.Value}: " + string.Join(", ", field.Squads.Where(q => q.Owner.Equals(slot) && q.OnField)
                    .OrderBy(q => q.Id.Value).Select(q => $"#{q.Id.Value} {q.Kind}")));
        }

        private IEnumerator UntilBattle(float seconds)
        {
            while (session.Phase == CombatPhase.Battle && field.Time < seconds)
                yield return null;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
                yield return null;
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            Log("screenshot " + name);
            yield return Frames(3);
        }

        private void Fail(string message)
        {
            failures.Add(message);
            Debug.LogWarning("[Saban Combat Review] " + message);
        }

        private static void Log(string message) => Debug.Log("[Saban Combat Review] " + message);
    }
}
