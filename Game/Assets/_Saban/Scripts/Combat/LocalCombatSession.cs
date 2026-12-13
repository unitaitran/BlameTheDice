using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Saban.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Saban.Combat
{
    public enum CombatPhase { Planning, Battle, Results }

    /// <summary>
    /// DevCombat (step 08): one process runs the authoritative <see cref="CombatField"/> for a whole local match with
    /// no networking. A single tester commands one side at a time and hands control over with Tab, so both sides can
    /// be tried by hand. Orders go through the same <see cref="CombatField.Order"/> checks the server will use.
    /// This is a debug harness, not a bot.
    /// </summary>
    public sealed class LocalCombatSession : MonoBehaviour, ICombatPresentation
    {
        public const string MapName = "Combat";
        public const string PlayersArgument = "-saban-combat-players";
        public const float PlanningSeconds = 6;

        [SerializeField] private InputActionAsset controls;
        [SerializeField, Range(2, 6)] private int players = 2;

        private InputAction point, select, command, hold, retreat, switchSide, startBattle, nextRound, reveal, selectAll;
        private readonly List<CombatSquad> selected = new List<CombatSquad>();
        private Camera view;
        private double phaseStarted;

        public CombatField Field { get; private set; }
        public ICombatBoard Board => Field;
        public CombatPhase Phase { get; private set; }
        public int Round => Field?.Round?.Value ?? 0;
        public PlayerSlotId Controlled { get; private set; } = new PlayerSlotId(1);
        public IReadOnlyList<CombatSquad> Selected => selected;
        public bool RevealAll { get; set; }
        public bool KeyboardEnabled { get; set; } = true;
        public int PlayerCount => players;
        public InputActionAsset Controls => controls;
        /// <summary>Seconds left in Planning or Battle; zero in Results.</summary>
        public float Remaining => Phase == CombatPhase.Planning
            ? Mathf.Max(0, PlanningSeconds - (float)(Time.realtimeSinceStartupAsDouble - phaseStarted))
            : Phase == CombatPhase.Battle ? Mathf.Max(0, Field.Rules.BattleSeconds - (float)Field.Time) : 0;
        /// <summary>The last order answer for the toast, with the realtime it arrived.</summary>
        public (OrderResult result, float at) LastAnswer { get; private set; } = (OrderResult.Accepted, -10);
        public event Action RoundStarted;

        public void Configure(InputActionAsset controls, int players)
        {
            this.controls = controls;
            this.players = Mathf.Clamp(players, MatchRules.Mvp.MinPlayers, MatchRules.Mvp.MaxPlayers);
        }

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, PlayersArgument);
            if (index >= 0 && index + 1 < args.Length &&
                int.TryParse(args[index + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
                players = Mathf.Clamp(count, MatchRules.Mvp.MinPlayers, MatchRules.Mvp.MaxPlayers);
            StartMatch();
        }

        private void OnEnable()
        {
            if (controls == null)
            {
                Debug.LogError("[Saban Combat] LocalCombatSession has no input actions.", this);
                enabled = false;
                return;
            }
            InputActionMap map = controls.FindActionMap(MapName, true);
            point = map.FindAction("Point", true);
            select = map.FindAction("Select", true);
            command = map.FindAction("Command", true);
            hold = map.FindAction("Hold", true);
            retreat = map.FindAction("Retreat", true);
            switchSide = map.FindAction("SwitchSide", true);
            startBattle = map.FindAction("StartBattle", true);
            nextRound = map.FindAction("NextRound", true);
            reveal = map.FindAction("RevealAll", true);
            selectAll = map.FindAction("SelectAll", true);
            map.Enable();
        }

        private void OnDisable() => controls?.FindActionMap(MapName)?.Disable();

        /// <summary>A new match: round 1 draft with fixed purchases so every squad type is on the field.</summary>
        public void StartMatch()
        {
            var roster = new MatchRoster(Enumerable.Range(1, players).Select(i => new PlayerSlotId(i)), MatchRules.Mvp);
            var match = new MatchId(Guid.NewGuid());
            var army = new Recruitment(match, roster, MatchRules.Mvp, UnitCatalog.Mvp, (uint)Environment.TickCount);
            var ledger = new ScoreLedger(match, roster, MatchRules.Mvp, UnitCatalog.Mvp);
            Field = new CombatField(CombatMap.DevField(CombatRules.Mvp.SquadRadius), CombatRules.Mvp, army, ledger, roster);
            selected.Clear();
            Controlled = new PlayerSlotId(1);
            PrepareRound(1);
        }

        /// <summary>
        /// Draft for <paramref name="round"/> with a scripted shopping list (odd slots favour mortars, even slots
        /// engineers, everyone fills with infantry), then Planning with every waiting unit placed in its base.
        /// </summary>
        private void PrepareRound(int round)
        {
            Recruitment army = Field.Army;
            var id = new RoundId(round);
            army.BeginDraft(MatchPhase.Draft, id, Field.Roster.Slots.ToDictionary(s => s, s => 0));
            for (int turn = 0; turn < army.Plan.Turns.Count; turn++)
            {
                PlayerSlotId player = army.Plan.Turns[turn];
                UnitId? unit = null;
                foreach (UnitKind kind in Wishes(player, round))
                {
                    UnitId? candidate = army.NextAvailable(kind);
                    if (candidate.HasValue && army.Tickets[player] >= UnitCatalog.Mvp[kind].Cost)
                    {
                        unit = candidate;
                        break;
                    }
                }
                DraftActionResult result = army.Choose(MatchPhase.Draft, id, player, turn, Guid.NewGuid(), unit);
                if (result != DraftActionResult.Applied)
                    army.Choose(MatchPhase.Draft, id, player, turn, Guid.NewGuid(), null);
            }
            army.RestoreBaseInfantry(MatchPhase.Planning, id);
            foreach (PlayerSlotId player in Field.Roster.Slots)
                Field.DeployPending(player);
            Phase = CombatPhase.Planning;
            phaseStarted = Time.realtimeSinceStartupAsDouble;
            Log($"round {round} planning; squads {string.Join(" ", Field.Roster.Slots.Select(s => $"{s.Value}:{Field.Squads.Count(q => q.Owner.Equals(s) && q.OnField)}"))}");
            RoundStarted?.Invoke();
        }

        private static IEnumerable<UnitKind> Wishes(PlayerSlotId player, int round)
        {
            bool odd = (player.Value + round) % 2 == 0;
            yield return odd ? UnitKind.Mortar : UnitKind.Engineer;
            yield return odd ? UnitKind.Engineer : UnitKind.Mortar;
            yield return UnitKind.Infantry;
        }

        public void BeginBattle()
        {
            if (Phase != CombatPhase.Planning)
                return;
            Field.BeginBattle();
            Phase = CombatPhase.Battle;
            Log($"round {Round} battle begins");
        }

        public void NextRound()
        {
            if (Phase != CombatPhase.Results)
                return;
            if (Round >= MatchRules.Mvp.Rounds)
            {
                StartMatch();
                return;
            }
            PrepareRound(Round + 1);
        }

        /// <summary>The same validated order path the keyboard and mouse use; for the review driver too.</summary>
        public OrderResult Order(CombatSquad squad, SquadOrder order, Vector2 destination, UnitId? target = null)
        {
            OrderResult result = Field.Order(squad.Owner, squad.Id, order, destination, target);
            LastAnswer = (result, Time.realtimeSinceStartup);
            Log($"order {order} slot {squad.Owner.Value} #{squad.Id.Value} -> {result}");
            return result;
        }

        public void Control(PlayerSlotId slot)
        {
            Controlled = slot;
            selected.Clear();
        }

        public void Select(IEnumerable<CombatSquad> squads, bool add = false)
        {
            if (!add) selected.Clear();
            foreach (CombatSquad squad in squads)
                if (squad.Owner.Equals(Controlled) && squad.OnField && !selected.Contains(squad))
                    selected.Add(squad);
        }

        public bool Sees(CombatSquad squad) => RevealAll || Field.IsVisibleTo(Controlled, squad.Id);

        private void Update()
        {
            selected.RemoveAll(s => !s.OnField);
            if (KeyboardEnabled)
                ReadInput();

            switch (Phase)
            {
                case CombatPhase.Planning when Remaining <= 0:
                    BeginBattle();
                    break;
                case CombatPhase.Battle:
                    Field.Advance(Time.unscaledDeltaTime);
                    if (Field.Finished)
                    {
                        Field.EndBattle();
                        Field.SettleResults();
                        Phase = CombatPhase.Results;
                        phaseStarted = Time.realtimeSinceStartupAsDouble;
                        Log($"round {Round} results; merit {string.Join(" ", Field.Ledger.MeritMilli.Select(m => $"{m.Key.Value}:{m.Value / 1000f:0.###}"))}");
                    }
                    break;
            }
        }

        private void ReadInput()
        {
            if (switchSide.WasPressedThisFrame())
                Control(new PlayerSlotId(Controlled.Value % players + 1));
            if (reveal.WasPressedThisFrame())
                RevealAll = !RevealAll;
            if (startBattle.WasPressedThisFrame())
                BeginBattle();
            if (nextRound.WasPressedThisFrame())
                NextRound();
            if (selectAll.WasPressedThisFrame())
                Select(Field.Squads.Where(s => s.Owner.Equals(Controlled) && s.IsActive));

            if (view == null)
                view = Camera.main;
            if (view == null)
                return;
            Vector2 pointer = point.ReadValue<Vector2>();
            bool add = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            if (select.WasPressedThisFrame() && TryGround(pointer, out Vector2 ground))
            {
                CombatSquad hit = Pick(ground, s => s.Owner.Equals(Controlled));
                if (hit != null) Select(new[] { hit }, add);
                else if (!add) selected.Clear();
            }
            if (command.WasPressedThisFrame() && selected.Count > 0 && TryGround(pointer, out Vector2 destination))
            {
                CombatSquad enemy = Pick(destination, s => !s.Owner.Equals(Controlled) && s.IsActive && Sees(s));
                for (int i = 0; i < selected.Count; i++)
                {
                    if (enemy != null)
                        Order(selected[i], SquadOrder.Attack, enemy.Position, enemy.Id);
                    else
                        Order(selected[i], SquadOrder.Move, destination + Spread(i, selected.Count));
                }
            }
            if (hold.WasPressedThisFrame())
                foreach (CombatSquad squad in selected) Order(squad, SquadOrder.Hold, squad.Position);
            if (retreat.WasPressedThisFrame())
                foreach (CombatSquad squad in selected) Order(squad, SquadOrder.Retreat, squad.Position);
        }

        /// <summary>Several squads ordered to one point fan out so they do not stack.</summary>
        public static Vector2 Spread(int index, int count)
        {
            if (count <= 1) return Vector2.zero;
            float angle = index / (float)count * Mathf.PI * 2;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.4f;
        }

        public bool TryGround(Vector2 screen, out Vector2 ground)
        {
            ground = default;
            if (view == null) view = Camera.main;
            if (view == null) return false;
            Ray ray = view.ScreenPointToRay(screen);
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return false;
            float distance = -ray.origin.y / ray.direction.y;
            if (distance <= 0) return false;
            Vector3 hit = ray.origin + ray.direction * distance;
            ground = new Vector2(hit.x, hit.z);
            return true;
        }

        private CombatSquad Pick(Vector2 ground, Func<CombatSquad, bool> filter) =>
            Field.Squads.Where(s => s.OnField && filter(s) && Vector2.Distance(s.Position, ground) <= 1.6f)
                .OrderBy(s => Vector2.Distance(s.Position, ground)).FirstOrDefault();

        private static void Log(string message) => Debug.Log("[Saban Combat] " + message);
    }
}
