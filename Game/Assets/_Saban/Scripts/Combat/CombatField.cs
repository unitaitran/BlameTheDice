using System;
using System.Collections.Generic;
using System.Linq;
using Saban.Core;
using UnityEngine;

namespace Saban.Combat
{
    public enum OrderResult { Accepted, NotOwner, UnknownSquad, NotActive, TooSoon, Unreachable, InvalidTarget, Closed,
        QueueFull, InvalidPlacement, HiddenTarget }

    public enum CombatEventKind
    {
        Deployed, ShellLaunched, ShellLanded, ShellCancelled, Surrendered, Recovered, Rescued, Captured, Defeated,
        ObjectiveTaken, ObjectiveHeld, Raided
    }

    /// <summary>What happened and why, for the event feed and logs. Scores live in the <see cref="ScoreLedger"/>.</summary>
    public readonly struct CombatEvent
    {
        public int Sequence { get; }
        public CombatEventKind Kind { get; }
        public double Time { get; }
        public UnitId? Unit { get; }
        public UnitId? Other { get; }
        /// <summary>The player credited or acting: captor, taker, raider, holder or main damage dealer.</summary>
        public PlayerSlotId? Player { get; }
        public int Index { get; }
        public Vector2 Position { get; }
        public int Amount { get; }
        public bool Environment { get; }
        public string Cause { get; }

        internal CombatEvent(int sequence, CombatEventKind kind, double time, UnitId? unit, UnitId? other,
            PlayerSlotId? player, int index, Vector2 position, int amount, bool environment, string cause)
        {
            Sequence = sequence;
            Kind = kind;
            Time = time;
            Unit = unit;
            Other = other;
            Player = player;
            Index = index;
            Position = position;
            Amount = amount;
            Environment = environment;
            Cause = cause;
        }

        public override string ToString() =>
            $"#{Sequence} t={Time:F1} {Kind} unit={Unit?.Value} other={Other?.Value} player={Player?.Value} " +
            $"index={Index} amount={Amount}{(Environment ? " environment" : "")}{(Cause != null ? " cause=" + Cause : "")}";
    }

    public sealed class ObjectiveState
    {
        public int Index { get; }
        public Vector2 Position { get; }
        public PlayerSlotId? Owner { get; internal set; }
        public PlayerSlotId? Capturing { get; internal set; }
        public float Progress { get; internal set; }
        public bool Contested { get; internal set; }

        internal ObjectiveState(int index, Vector2 position)
        {
            Index = index;
            Position = position;
        }
    }

    public sealed class BaseState
    {
        public PlayerSlotId Slot { get; }
        public Vector2 Position { get; }
        /// <summary>Raided this Battle: no second reward until the next Battle.</summary>
        public bool Protected { get; internal set; }
        public PlayerSlotId? Raider { get; internal set; }
        public float RaidProgress { get; internal set; }

        internal BaseState(PlayerSlotId slot, Vector2 position)
        {
            Slot = slot;
            Position = position;
        }
    }

    public sealed class Shell
    {
        public UnitId Squad { get; }
        public PlayerSlotId Owner { get; }
        public Vector2 From { get; }
        public Vector2 Target { get; }
        public double LaunchedAt { get; }
        public double LandsAt { get; }

        internal Shell(UnitId squad, PlayerSlotId owner, Vector2 from, Vector2 target, double launchedAt, double landsAt)
        {
            Squad = squad;
            Owner = owner;
            From = from;
            Target = target;
            LaunchedAt = launchedAt;
            LandsAt = landsAt;
        }
    }

    /// <summary>
    /// The authoritative sand-table battle for one match (step 08, D028). Squads keep position and health between
    /// rounds; each Battle is advanced in fixed steps of <see cref="CombatRules.Step"/>. Lifecycle changes go to
    /// <see cref="Recruitment"/> and merit to <see cref="ScoreLedger"/>, so a kill and a capture of the same UnitId,
    /// or a second raid reward on one base in a round, are impossible. Hits are scheduled by the simulation:
    /// views and effects never decide them.
    /// </summary>
    public sealed class CombatField : ICombatBoard
    {
        private const int EventHistory = 96;
        private readonly Recruitment army;
        private readonly ScoreLedger ledger;
        private readonly MatchRoster roster;
        private readonly SortedDictionary<int, CombatSquad> squads = new SortedDictionary<int, CombatSquad>();
        private readonly ObjectiveState[] objectives;
        private readonly BaseState[] bases;
        private readonly List<Shell> shells = new List<Shell>();
        private readonly List<CombatEvent> events = new List<CombatEvent>();
        private readonly Dictionary<int, HashSet<int>> vision = new Dictionary<int, HashSet<int>>();
        private readonly List<Vector2> scratchPath = new List<Vector2>();
        private double accumulated;
        private int sequence, eventCounter;
        private bool settling;
        private double resultsAt;
        private bool resultsClosed;

        public CombatMap Map { get; }
        public CombatRules Rules { get; }
        public RoundId? Round => army.DraftRound;
        public bool Running { get; private set; }
        /// <summary>Seconds since the current Battle began; stops at <see cref="CombatRules.BattleSeconds"/>.</summary>
        public double Time { get; private set; }
        public bool Finished => Running && Time >= Rules.BattleSeconds;
        public IEnumerable<CombatSquad> Squads => squads.Values;
        public IReadOnlyList<ObjectiveState> Objectives => objectives;
        public IReadOnlyList<BaseState> Bases => bases;
        public IReadOnlyList<Shell> Shells => shells;
        /// <summary>The latest events, oldest first; <see cref="CombatEvent.Sequence"/> keeps counting.</summary>
        public IReadOnlyList<CombatEvent> Events => events;
        public ScoreLedger Ledger => ledger;
        public Recruitment Army => army;
        public MatchRoster Roster => roster;
        public MapRuleController MapRules { get; }
        public MapStatus MapStatus => MapRules?.Snapshot ?? default;

        public CombatField(CombatMap map, CombatRules rules, Recruitment army, ScoreLedger ledger, MatchRoster roster,
            IReadOnlyDictionary<PlayerSlotId, int> spawnPoints = null, uint mapSeed = 0)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            this.army = army ?? throw new ArgumentNullException(nameof(army));
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            this.roster = roster ?? throw new ArgumentNullException(nameof(roster));
            objectives = Enumerable.Range(0, map.Objectives.Count)
                .Select(i => new ObjectiveState(i + 1, map.Objectives[i])).ToArray();
            bases = roster.Slots.Select(slot => new BaseState(slot,
                map.Bases[spawnPoints == null ? slot.Value - 1 : spawnPoints[slot]])).ToArray();
            if (map.IsDienBien)
                MapRules = new MapRuleController(this, mapSeed);
        }

        internal void OpenRepairRoad()
        {
            if (!Map.OpenRoad())
                return;
            foreach (CombatSquad squad in squads.Values)
            {
                if (!squad.IsActive)
                    continue;
                if (squad.Order == SquadOrder.Attack)
                    squad.NextRepath = Time;
                else if ((squad.Order == SquadOrder.Move || squad.Order == SquadOrder.Retreat) &&
                    Map.TryFindPath(squad.Position, squad.Destination, scratchPath))
                    SetPath(squad, scratchPath);
            }
        }

        public bool RemoveReturnedSquad(UnitId id)
        {
            return !Running && army.Units.TryGetValue(id, out UnitRecord record) &&
                record.State == UnitState.Available && squads.Remove(id.Value);
        }

        public CombatSquad Squad(UnitId id) => squads.TryGetValue(id.Value, out CombatSquad squad) ? squad : null;

        public BaseState BaseOf(PlayerSlotId slot) => bases.FirstOrDefault(b => b.Slot.Equals(slot));

        public bool IsInOwnBase(PlayerSlotId player, Vector2 position)
        {
            BaseState home = BaseOf(player);
            return home != null && Vector2.Distance(home.Position, position) <= Rules.BaseRadius &&
                Map.IsWalkable(position);
        }

        /// <summary>True if any active squad of <paramref name="team"/> sees the squad (its own squads always count).</summary>
        public bool IsVisibleTo(PlayerSlotId team, UnitId id)
        {
            CombatSquad squad = Squad(id);
            if (squad == null || !squad.OnField)
                return false;
            if (squad.Owner.Equals(team))
                return true;
            return vision.TryGetValue(team.Value, out HashSet<int> seen) && seen.Contains(id.Value);
        }

        public bool CanSeeCurrentPosition(PlayerSlotId viewer, CombatSquad subject)
        {
            if (subject == null || !subject.OnField)
                return false;
            if (subject.Owner.Equals(viewer))
                return true;
            return squads.Values.Any(observer => observer.IsActive && observer.Owner.Equals(viewer) &&
                (observer.Position - subject.Position).sqrMagnitude <= observer.Stats.Sight * observer.Stats.Sight &&
                Map.HasLineOfSight(observer.Position, subject.Position));
        }

        // ---- Planning ---------------------------------------------------------------------------------

        /// <summary>Places a PendingDeployment unit inside its owner's base during Planning.</summary>
        public bool Deploy(PlayerSlotId player, UnitId id, Vector2 position)
        {
            if (Running || !Round.HasValue || squads.ContainsKey(id.Value) || !ValidPlacement(player, position) ||
                !army.Deploy(MatchPhase.Planning, Round.Value, player, id, true))
                return false;

            UnitRecord unit = army.Units[id];
            squads.Add(id.Value, new CombatSquad(id, player, unit.Kind, Rules[unit.Kind], position));
            Emit(CombatEventKind.Deployed, id, null, player, 0, position, 0);
            return true;
        }

        /// <summary>
        /// End of Planning: every unit of <paramref name="player"/> still waiting is placed on a free safe point in
        /// its base. If no point is free it stays PendingDeployment; nothing is lost. Returns how many were placed.
        /// </summary>
        public OrderResult PlaceReserve(PlayerSlotId player, UnitId id, Vector2 position)
        {
            if (Running)
                return OrderResult.Closed;
            if (!army.Units.TryGetValue(id, out UnitRecord record))
                return OrderResult.UnknownSquad;
            if (!record.Owner.Equals(player))
                return OrderResult.NotOwner;
            if (record.State != UnitState.PendingDeployment)
                return OrderResult.NotActive;
            if (!ValidPlacement(player, position))
                return OrderResult.InvalidPlacement;
            return Deploy(player, id, position) ? OrderResult.Accepted : OrderResult.InvalidPlacement;
        }

        private bool ValidPlacement(PlayerSlotId player, Vector2 position) =>
            float.IsFinite(position.x) && float.IsFinite(position.y) && IsInOwnBase(player, position) &&
            squads.Values.All(s => !s.OnField || Vector2.Distance(s.Position, position) >= Rules.SquadRadius * 2);

        public int DeployPending(PlayerSlotId player)
        {
            BaseState home = BaseOf(player);
            if (home == null)
                return 0;
            int placed = 0;
            foreach (UnitRecord unit in army.Units.Values.Where(u => u.Owner.Equals(player) &&
                         u.State == UnitState.PendingDeployment).OrderBy(u => u.Id.Value).ToArray())
            {
                Vector2? spot = FreeSpot(player, home.Position);
                if (spot.HasValue && Deploy(player, unit.Id, spot.Value))
                    placed++;
            }
            return placed;
        }

        private Vector2? FreeSpot(PlayerSlotId player, Vector2 centre)
        {
            if (ValidPlacement(player, centre))
                return centre;
            for (int ring = 1; ring <= 4; ring++)
                for (int i = 0; i < ring * 6; i++)
                {
                    float angle = (i + 0.5f * ring) / (ring * 6f) * Mathf.PI * 2;
                    Vector2 point = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (ring * 1.5f);
                    if (ValidPlacement(player, point))
                        return point;
                }
            return null;
        }

        // ---- Battle -----------------------------------------------------------------------------------

        public void BeginBattle()
        {
            if (Running || !Round.HasValue)
                throw new InvalidOperationException("A Battle needs a round and must not already be running.");

            Running = true;
            settling = false;
            resultsClosed = false;
            Time = 0;
            accumulated = 0;
            shells.Clear();
            foreach (BaseState home in bases)
            {
                home.Protected = false;
                home.Raider = null;
                home.RaidProgress = 0;
            }
            foreach (ObjectiveState objective in objectives)
            {
                objective.Capturing = null;
                objective.Progress = 0;
                objective.Contested = false;
            }
            foreach (CombatSquad squad in squads.Values)
            {
                squad.LastHurt = squad.LastOrder = double.NegativeInfinity;
                squad.NextFire = squad.NextRepath = 0;
                squad.Damage.Clear();
                squad.Firing = null;
                squad.LastShot = double.NegativeInfinity;
            }
            UpdateVision();
        }

        /// <summary>
        /// An order from <paramref name="player"/>. The caller supplies the authenticated slot; the field checks
        /// ownership, phase, the squad's state, the 2-second change limit, the target and that a route exists.
        /// </summary>
        public OrderResult Order(PlayerSlotId player, UnitId id, SquadOrder order, Vector2 destination,
            UnitId? target = null, bool append = false)
        {
            if (!Running || Finished)
                return OrderResult.Closed;
            CombatSquad squad = Squad(id);
            if (squad == null)
                return OrderResult.UnknownSquad;
            if (!squad.Owner.Equals(player))
                return OrderResult.NotOwner;
            if (!squad.IsActive)
                return OrderResult.NotActive;
            if (Time - squad.LastOrder < Rules.OrderCooldown)
                return OrderResult.TooSoon;

            // Escort is persistent: queued orders wait until its target is lost (or an explicit non-append order).
            bool busy = squad.Order is SquadOrder.Move or SquadOrder.Retreat or SquadOrder.Attack or SquadOrder.Escort || squad.Orders.Count > 0;
            if (append && busy)
            {
                if (squad.Orders.Count >= Rules.MaxQueuedOrders)
                    return OrderResult.QueueFull;
                OrderResult queued = ConfigureOrder(squad, order, destination, target, false);
                if (queued == OrderResult.Accepted)
                {
                    squad.Orders.Enqueue((order, destination, target));
                    squad.LastOrder = Time;
                }
                return queued;
            }

            OrderResult result = ConfigureOrder(squad, order, destination, target, true);
            if (result == OrderResult.Accepted)
            {
                squad.Orders.Clear();
                squad.LastOrder = Time;
            }
            return result;
        }

        private OrderResult ConfigureOrder(CombatSquad squad, SquadOrder order, Vector2 destination, UnitId? target, bool apply)
        {
            PlayerSlotId player = squad.Owner;
            switch (order)
            {
                case SquadOrder.Move:
                    if (!Map.TryFindPath(squad.Position, destination, scratchPath))
                        return OrderResult.Unreachable;
                    if (!apply) return OrderResult.Accepted;
                    SetPath(squad, scratchPath);
                    squad.Destination = destination;
                    squad.Target = null;
                    break;
                case SquadOrder.Retreat:
                    Vector2 home = BaseOf(player).Position;
                    if (!Map.TryFindPath(squad.Position, home, scratchPath))
                        return OrderResult.Unreachable;
                    if (!apply) return OrderResult.Accepted;
                    SetPath(squad, scratchPath);
                    squad.Destination = home;
                    squad.Target = null;
                    break;
                case SquadOrder.Attack:
                    CombatSquad victim = target.HasValue ? Squad(target.Value) : null;
                    if (victim == null || victim.Owner.Equals(player) || !victim.IsActive)
                        return OrderResult.InvalidTarget;
                    if (!CanSeeCurrentPosition(player, victim))
                        return OrderResult.HiddenTarget;
                    if (!Map.TryFindPath(squad.Position, victim.Position, scratchPath))
                        return OrderResult.Unreachable;
                    if (!apply) return OrderResult.Accepted;
                    squad.Target = victim.Id;
                    squad.TargetSeenAt = victim.Position;
                    squad.Path.Clear();
                    squad.NextRepath = Time;
                    break;
                case SquadOrder.Escort:
                    CombatSquad ally = target.HasValue ? Squad(target.Value) : null;
                    if (ally == null || ally == squad || !ally.Owner.Equals(player) || !ally.IsActive)
                        return OrderResult.InvalidTarget;
                    if (!Map.TryFindPath(squad.Position, ally.Position, scratchPath))
                        return OrderResult.Unreachable;
                    if (!apply) return OrderResult.Accepted;
                    squad.Target = ally.Id;
                    squad.NextRepath = Time;
                    squad.Path.Clear();
                    break;
                case SquadOrder.Hold:
                case SquadOrder.Ambush:
                    if (!apply) return OrderResult.Accepted;
                    squad.Path.Clear();
                    squad.Target = null;
                    squad.Destination = squad.Position;
                    squad.Moving = false;
                    break;
                default:
                    return OrderResult.InvalidTarget;
            }
            squad.Order = order;
            return OrderResult.Accepted;
        }

        /// <summary>Advances the Battle by wall-clock seconds, in whole fixed steps, never past its end.</summary>
        public void Advance(double seconds)
        {
            if (!Running || seconds <= 0)
                return;
            accumulated += seconds;
            while (accumulated >= Rules.Step - 1e-9 && !Finished)
            {
                accumulated -= Rules.Step;
                Step((float)Rules.Step);
            }
        }

        /// <summary>
        /// Closes the Battle at its end: surrendered squads recover, held objectives score, then shells due within
        /// the settlement window land and later ones are cancelled. Call once when <see cref="Finished"/>.
        /// </summary>
        public void BeginResults()
        {
            if (!Running) return;
            resultsAt = Time;
            Running = false;
            settling = true;
        }

        /// <summary>Only pre-existing hits can land in the first two server-clock seconds of Results.</summary>
        public void AdvanceResults(double elapsed)
        {
            if (!settling || resultsClosed || !double.IsFinite(elapsed) || elapsed < 0) return;
            double deadline = resultsAt + Rules.SettlementSeconds;
            double at = resultsAt + Math.Min(elapsed, Rules.SettlementSeconds);
            foreach (Shell shell in shells.OrderBy(s => s.LandsAt).ThenBy(s => s.Squad.Value).ToArray())
            {
                if (shell.LandsAt <= at && shell.LandsAt <= deadline)
                {
                    Time = shell.LandsAt;
                    Land(shell);
                    shells.Remove(shell);
                }
            }
            if (elapsed < Rules.SettlementSeconds) return;
            foreach (Shell shell in shells)
                Emit(CombatEventKind.ShellCancelled, shell.Squad, null, shell.Owner, 0, shell.Target, 0);
            shells.Clear();
            Time = deadline;
            foreach (CombatSquad squad in squads.Values.Where(s => s.Status == SquadStatus.Surrendered).ToArray())
                Recover(squad, false);
            foreach (ObjectiveState objective in objectives)
                if (objective.Owner.HasValue && !objective.Contested &&
                    ledger.RecordObjectiveHeld(Round.Value, NextEventId(), objective.Index, objective.Owner.Value))
                    Emit(CombatEventKind.ObjectiveHeld, null, null, objective.Owner, objective.Index, objective.Position,
                        MatchRules.Mvp.ObjectivePoints);
            resultsClosed = true;
            settling = false;
        }

        // Local prototype compatibility. Network matches use BeginResults/AdvanceResults with the server clock.
        public void EndBattle()
        {
            BeginResults();
            AdvanceResults(Rules.SettlementSeconds);
        }

        /// <summary>RoundResults: captured units go to repair; defeated and captured squads leave the field.</summary>
        public void SettleResults()
        {
            if (Running || !Round.HasValue)
                return;
            // Raid protection lasts until the end of the round (D028).
            foreach (BaseState home in bases)
            {
                home.Protected = false;
                home.Raider = null;
                home.RaidProgress = 0;
            }
            foreach (CombatSquad squad in squads.Values.ToArray())
            {
                if (squad.Status == SquadStatus.Captured)
                    army.SettleCapture(MatchPhase.RoundResults, Round.Value, squad.Id);
                if (squad.Status == SquadStatus.Captured || squad.Status == SquadStatus.Defeated)
                    squads.Remove(squad.Id.Value);
            }
        }

        /// <summary>Damage from the battlefield itself (shelling, collapse): no merit for any player.</summary>
        public int ApplyEnvironmentDamage(UnitId id, int amount, string cause)
        {
            CombatSquad squad = Squad(id);
            if (!Running || squad == null || amount <= 0)
                return 0;
            int dealt = Hurt(squad, null, amount, cause);
            CheckSurrender(squad);
            return dealt;
        }

        // ---- simulation step --------------------------------------------------------------------------

        private void Step(float dt)
        {
            Time = Math.Round(Time + dt, 4);
            UpdateVision();
            foreach (CombatSquad squad in squads.Values.ToArray())
                if (squad.IsActive)
                    Act(squad, dt);
            foreach (Shell shell in shells.Where(s => s.LandsAt <= Time + 1e-6).OrderBy(s => s.LandsAt)
                         .ThenBy(s => s.Squad.Value).ToArray())
            {
                shells.Remove(shell);
                Land(shell);
            }
            foreach (CombatSquad squad in squads.Values.ToArray())
            {
                if (squad.IsActive)
                {
                    if (Time - squad.LastHurt >= Rules.SuppressionQuietSeconds)
                        squad.Suppression = Mathf.Max(0, squad.Suppression - Rules.SuppressionDecay * dt);
                    CheckSurrender(squad);
                }
                else if (squad.Status == SquadStatus.Surrendered)
                {
                    Hold(squad, dt);
                }
            }
            UpdateObjectives(dt);
            UpdateRaids(dt);
            MapRules?.Step(Time);
        }

        private void UpdateVision()
        {
            vision.Clear();
            foreach (PlayerSlotId team in roster.Slots)
                vision[team.Value] = new HashSet<int>();
            CombatSquad[] active = squads.Values.Where(s => s.IsActive).ToArray();
            foreach (CombatSquad watcher in active)
                foreach (CombatSquad other in squads.Values)
                    if (other.OnField && !other.Owner.Equals(watcher.Owner) &&
                        Vector2.Distance(watcher.Position, other.Position) <= watcher.Stats.Sight &&
                        Map.HasLineOfSight(watcher.Position, other.Position))
                        vision[watcher.Owner.Value].Add(other.Id.Value);
        }

        private void Act(CombatSquad squad, float dt)
        {
            squad.Firing = null;
            while (squad.Order == SquadOrder.Hold && squad.Orders.Count > 0)
            {
                var next = squad.Orders.Dequeue();
                if (ConfigureOrder(squad, next.order, next.position, next.target, true) == OrderResult.Accepted)
                    break;
            }
            float pinned = squad.Suppression >= Rules.PinnedAt ? Rules.PinnedSpeed : 1;
            switch (squad.Order)
            {
                case SquadOrder.Move:
                    Walk(squad, squad.Stats.Speed * pinned * dt);
                    if (!squad.Moving)
                        squad.Order = SquadOrder.Hold;
                    break;
                case SquadOrder.Retreat:
                    Walk(squad, squad.Stats.Speed * Rules.RetreatSpeed * pinned * dt);
                    if (!squad.Moving)
                        squad.Order = SquadOrder.Hold;
                    break;
                case SquadOrder.Attack:
                    CombatSquad target = squad.Target.HasValue ? Squad(squad.Target.Value) : null;
                    if (target == null || !target.IsActive)
                    {
                        squad.Order = SquadOrder.Hold;
                        squad.Target = null;
                        squad.Path.Clear();
                        squad.Moving = false;
                        TryFire(squad, null);
                        break;
                    }
                    bool seen = IsVisibleTo(squad.Owner, target.Id);
                    if (seen)
                        squad.TargetSeenAt = target.Position;
                    if (seen && InRange(squad, target))
                    {
                        squad.Path.Clear();
                        squad.Moving = false;
                        TryFire(squad, target);
                        break;
                    }
                    if (Time >= squad.NextRepath || squad.PathIndex >= squad.Path.Count)
                    {
                        squad.NextRepath = Time + Rules.RepathSeconds;
                        if (Map.TryFindPath(squad.Position, squad.TargetSeenAt, scratchPath))
                            SetPath(squad, scratchPath);
                    }
                    Walk(squad, squad.Stats.Speed * pinned * dt);
                    if (!squad.Moving && !seen)
                    {
                        // Lost the target at its last known position: hold and fight whatever is there.
                        squad.Order = SquadOrder.Hold;
                        squad.Target = null;
                    }
                    break;
                case SquadOrder.Escort:
                    Escort(squad, dt, pinned);
                    break;
                case SquadOrder.Ambush:
                    Hold(squad, dt);
                    TryFire(squad, null, Mathf.Max(squad.Stats.MinRange, squad.Stats.Range * Rules.AmbushRangeFraction));
                    break;
                default:
                    Hold(squad, dt);
                    TryFire(squad, null);
                    break;
            }
        }

        private void Escort(CombatSquad squad, float dt, float pinned)
        {
            CombatSquad ally = squad.Target.HasValue ? Squad(squad.Target.Value) : null;
            if (ally == null || !ally.IsActive)
            {
                squad.Order = SquadOrder.Hold;
                squad.Target = null;
                Hold(squad, dt);
                return;
            }

            Vector2 anchor = ally.Position - ally.Facing * Rules.EscortDistance;
            if (Vector2.Distance(squad.Position, ally.Position) <= Rules.EscortDistance)
                Hold(squad, dt);
            else
            {
                if (Time >= squad.NextRepath)
                {
                    squad.NextRepath = Time + Rules.RepathSeconds;
                    if (Map.TryFindPath(squad.Position, anchor, scratchPath) ||
                        Map.TryFindPath(squad.Position, ally.Position, scratchPath))
                        SetPath(squad, scratchPath);
                }
                Walk(squad, squad.Stats.Speed * pinned * dt);
            }
            TryFire(squad, null);
        }

        private void Hold(CombatSquad squad, float dt)
        {
            squad.Moving = false;
            squad.Path.Clear();
        }

        private bool InRange(CombatSquad shooter, CombatSquad target)
        {
            float distance = Vector2.Distance(shooter.Position, target.Position);
            if (shooter.Stats.IsArea)
                return distance >= shooter.Stats.MinRange && distance <= shooter.Stats.Range &&
                    IsVisibleTo(shooter.Owner, target.Id);
            return distance <= shooter.Stats.Range && Map.HasLineOfSight(shooter.Position, target.Position);
        }

        private void TryFire(CombatSquad squad, CombatSquad target, float limit = float.PositiveInfinity)
        {
            if (target == null)
                target = squads.Values.Where(other => other.IsActive && !other.Owner.Equals(squad.Owner) &&
                        (other.Position - squad.Position).sqrMagnitude <= limit * limit && InRange(squad, other))
                    .OrderBy(other => Vector2.Distance(squad.Position, other.Position)).ThenBy(other => other.Id.Value)
                    .FirstOrDefault();
            if (target == null)
                return;

            Vector2 aim = target.Position - squad.Position;
            if (aim.sqrMagnitude > 1e-6f)
                squad.Facing = aim.normalized;
            if (Time + 1e-6 < squad.NextFire)
            {
                squad.Firing = target.Id;
                return;
            }

            squad.NextFire = Time + squad.Stats.FireInterval;
            squad.Firing = target.Id;
            squad.LastShot = Time;
            if (squad.Stats.IsArea)
            {
                var shell = new Shell(squad.Id, squad.Owner, squad.Position, target.Position, Time,
                    Time + squad.Stats.ShellFlight);
                shells.Add(shell);
                Emit(CombatEventKind.ShellLaunched, squad.Id, target.Id, squad.Owner, 0, target.Position, 0);
                return;
            }

            float scale = Rules.CoverDirect(Map.CoverAt(target.Position)) *
                (squad.Suppression >= Rules.PinnedAt ? Rules.PinnedDamage : 1);
            Hurt(target, squad.Owner, Mathf.Max(1, Mathf.RoundToInt(squad.Stats.Damage * scale)), null);
        }

        private void Land(Shell shell)
        {
            CombatSquad mortar = Squad(shell.Squad);
            int damage = mortar != null ? mortar.Stats.Damage : Rules[UnitKind.Mortar].Damage;
            float splash = mortar != null ? mortar.Stats.Splash : Rules[UnitKind.Mortar].Splash;
            Emit(CombatEventKind.ShellLanded, shell.Squad, null, shell.Owner, 0, shell.Target, 0);
            foreach (CombatSquad victim in squads.Values.ToArray())
            {
                if (!victim.IsActive || victim.Owner.Equals(shell.Owner) ||
                    Vector2.Distance(victim.Position, shell.Target) > splash)
                    continue;
                int dealt = Mathf.RoundToInt(damage * Rules.CoverArea(Map.CoverAt(victim.Position)));
                if (dealt > 0)
                    Hurt(victim, shell.Owner, dealt, null);
            }
        }

        /// <summary>Applies damage once and records only the health actually lost. Surrendered squads are immune.</summary>
        private int Hurt(CombatSquad victim, PlayerSlotId? attacker, int amount, string cause)
        {
            if (!victim.IsActive || amount <= 0)
                return 0;
            int dealt = Math.Min(amount, victim.Health);
            victim.Health -= dealt;
            victim.LastHurt = Time;
            victim.Suppression = Mathf.Min(Rules.SurrenderAt * 1.5f, victim.Suppression + dealt * Rules.SuppressionPerDamage);
            if (attacker.HasValue)
                victim.Damage.Add(new DamageCredit(attacker.Value, Milliseconds, dealt));
            if (victim.Health == 0)
                Defeat(victim, !attacker.HasValue, cause ?? (attacker.HasValue ? "fire" : "environment"));
            return dealt;
        }

        private long Milliseconds => (long)Math.Round(Time * 1000);

        private void Defeat(CombatSquad victim, bool environment, string cause)
        {
            RoundId round = Round.Value;
            UnitRecord before = army.Units[victim.Id];
            ledger.RecordDefeat(round, NextEventId(), before, Milliseconds, victim.Damage, environment);
            army.Defeat(settling ? MatchPhase.RoundResults : MatchPhase.Battle, round, victim.Id);
            victim.Status = SquadStatus.Defeated;
            victim.Moving = false;
            victim.Path.Clear();
            PlayerSlotId? main = environment ? null : victim.Damage.Where(hit => hit.HitTimeMs >= Milliseconds - 10000)
                .GroupBy(hit => hit.Attacker.Value).OrderByDescending(g => g.Sum(hit => hit.ActualDamage)).ThenBy(g => g.Key)
                .Select(g => (PlayerSlotId?)new PlayerSlotId(g.Key)).FirstOrDefault();
            Emit(CombatEventKind.Defeated, victim.Id, null, main, 0, victim.Position,
                UnitCatalog.Mvp[victim.Kind].Manpower, environment, cause);
        }

        private void CheckSurrender(CombatSquad squad)
        {
            if (settling || !squad.IsActive || squad.Suppression < Rules.SurrenderAt ||
                !army.SetSurrendered(MatchPhase.Battle, Round.Value, squad.Id, true))
                return;
            squad.Status = SquadStatus.Surrendered;
            squad.SurrenderedAt = Time;
            squad.Order = SquadOrder.Hold;
            squad.Target = null;
            squad.Path.Clear();
            squad.Moving = false;
            squad.Firing = null;
            squad.Captor = null;
            squad.CaptureProgress = squad.RescueProgress = 0;
            Emit(CombatEventKind.Surrendered, squad.Id, null, squad.Owner, 0, squad.Position, 0);
        }

        private void Recover(CombatSquad squad, bool rescued)
        {
            if (!army.SetSurrendered(MatchPhase.Battle, Round.Value, squad.Id, false))
                return;
            squad.Status = SquadStatus.Active;
            squad.Suppression = Rules.RecoveredSuppression;
            squad.LastHurt = Time;
            squad.Captor = null;
            squad.CaptureProgress = squad.RescueProgress = 0;
            Emit(rescued ? CombatEventKind.Rescued : CombatEventKind.Recovered, squad.Id, null, squad.Owner, 0,
                squad.Position, 0);
        }

        /// <summary>Capture, rescue and the surrender timer for every surrendered squad.</summary>
        private void UpdatePrisoners(float dt)
        {
            foreach (CombatSquad prisoner in squads.Values.Where(s => s.Status == SquadStatus.Surrendered).ToArray())
            {
                CombatSquad captor = prisoner.Captor.HasValue ? Squad(prisoner.Captor.Value) : null;
                bool keeps = captor != null && captor.IsActive && captor.LastHurt < prisoner.CaptureStarted &&
                    Vector2.Distance(captor.Position, prisoner.Position) <= Rules.CaptureRange;
                if (!keeps)
                {
                    captor = squads.Values.Where(s => s.IsActive && s.Stats.CanCapture && !s.Owner.Equals(prisoner.Owner) &&
                            s.LastHurt < Time && Vector2.Distance(s.Position, prisoner.Position) <= Rules.CaptureRange)
                        .OrderBy(s => Vector2.Distance(s.Position, prisoner.Position)).ThenBy(s => s.Id.Value)
                        .FirstOrDefault();
                    prisoner.Captor = captor?.Id;
                    prisoner.CaptureProgress = 0;
                    prisoner.CaptureStarted = Time;
                }
                if (captor != null)
                {
                    prisoner.CaptureProgress += dt;
                    if (prisoner.CaptureProgress >= Rules.CaptureSeconds - 1e-4f)
                    {
                        Capture(prisoner, captor);
                        continue;
                    }
                }

                bool friendNear = squads.Values.Any(s => s.IsActive && s.Owner.Equals(prisoner.Owner) &&
                    Vector2.Distance(s.Position, prisoner.Position) <= Rules.RescueRange);
                bool enemyNear = squads.Values.Any(s => s.IsActive && !s.Owner.Equals(prisoner.Owner) &&
                    Vector2.Distance(s.Position, prisoner.Position) <= Rules.RescueSafeRadius);
                prisoner.RescueProgress = friendNear && !enemyNear ? prisoner.RescueProgress + dt : 0;
                if (prisoner.RescueProgress >= Rules.RescueSeconds - 1e-4f)
                    Recover(prisoner, true);
                else if (Time - prisoner.SurrenderedAt >= Rules.SurrenderSeconds - 1e-4f && captor == null)
                    Recover(prisoner, false);
            }
        }

        private void Capture(CombatSquad prisoner, CombatSquad captor)
        {
            RoundId round = Round.Value;
            if (!army.Capture(MatchPhase.Battle, round, prisoner.Id))
                return;
            ledger.RecordCapture(round, NextEventId(), army.Units[prisoner.Id], captor.Owner);
            prisoner.Status = SquadStatus.Captured;
            Emit(CombatEventKind.Captured, prisoner.Id, captor.Id, captor.Owner, 0, prisoner.Position,
                UnitCatalog.Mvp[prisoner.Kind].Manpower + MatchRules.Mvp.CaptureBonusPoints);
        }

        private void UpdateObjectives(float dt)
        {
            UpdatePrisoners(dt);
            foreach (ObjectiveState objective in objectives)
            {
                int[] teams = squads.Values.Where(s => s.IsActive && s.Stats.CanCapture &&
                        Vector2.Distance(s.Position, objective.Position) <= Rules.ObjectiveRadius)
                    .Select(s => s.Owner.Value).Distinct().OrderBy(v => v).ToArray();
                objective.Contested = teams.Length > 1;
                if (teams.Length == 0)
                {
                    objective.Capturing = null;
                    objective.Progress = 0;
                    continue;
                }
                if (teams.Length > 1)
                    continue; // contested: progress pauses, nobody is picked

                var team = new PlayerSlotId(teams[0]);
                if (team.Equals(objective.Owner))
                {
                    objective.Capturing = null;
                    objective.Progress = 0;
                    continue;
                }
                if (!team.Equals(objective.Capturing))
                {
                    objective.Capturing = team;
                    objective.Progress = 0;
                }
                objective.Progress += dt;
                if (objective.Progress >= Rules.ObjectiveSeconds - 1e-4f)
                {
                    objective.Owner = team;
                    objective.Capturing = null;
                    objective.Progress = 0;
                    ledger.RecordObjectiveTaken(Round.Value, NextEventId(), objective.Index, team);
                    Emit(CombatEventKind.ObjectiveTaken, null, null, team, objective.Index, objective.Position, 0);
                }
            }
        }

        private void UpdateRaids(float dt)
        {
            foreach (BaseState home in bases)
            {
                if (home.Protected)
                    continue;
                CombatSquad[] raiders = squads.Values.Where(s => s.IsActive && s.Stats.CanCapture &&
                    !s.Owner.Equals(home.Slot) && Vector2.Distance(s.Position, home.Position) <= Rules.RaidRadius).ToArray();
                bool defended = squads.Values.Any(s => s.IsActive && s.Owner.Equals(home.Slot) &&
                    Vector2.Distance(s.Position, home.Position) <= Rules.BaseRadius);
                int[] teams = raiders.Select(s => s.Owner.Value).Distinct().ToArray();
                if (raiders.Length == 0 || defended)
                {
                    home.Raider = null;
                    home.RaidProgress = 0;
                    continue;
                }
                if (teams.Length > 1)
                    continue;

                var team = new PlayerSlotId(teams[0]);
                if (!team.Equals(home.Raider) || raiders.Any(s => s.LastHurt >= Time - 1e-6))
                {
                    // A new raider, or a raider hit this step: the interaction starts over.
                    home.Raider = team;
                    home.RaidProgress = 0;
                    if (raiders.Any(s => s.LastHurt >= Time - 1e-6))
                        continue;
                }
                home.RaidProgress += dt;
                if (home.RaidProgress < Rules.RaidSeconds - 1e-4f)
                    continue;

                home.RaidProgress = 0;
                home.Protected = true;
                if (ledger.RecordRaid(Round.Value, NextEventId(), home.Slot, team))
                    Emit(CombatEventKind.Raided, null, null, team, home.Slot.Value, home.Position,
                        MatchRules.Mvp.RaidPoints);
            }
        }

        // ---- helpers ----------------------------------------------------------------------------------

        private static void SetPath(CombatSquad squad, List<Vector2> path)
        {
            squad.Path.Clear();
            squad.Path.AddRange(path);
            squad.PathIndex = 0;
            squad.Moving = squad.Path.Count > 0;
        }

        private static void Walk(CombatSquad squad, float distance)
        {
            while (distance > 1e-5f && squad.PathIndex < squad.Path.Count)
            {
                Vector2 next = squad.Path[squad.PathIndex];
                Vector2 delta = next - squad.Position;
                float length = delta.magnitude;
                if (length > 1e-5f)
                    squad.Facing = delta / length;
                if (length <= distance)
                {
                    squad.Position = next;
                    distance -= length;
                    squad.PathIndex++;
                }
                else
                {
                    squad.Position += delta / length * distance;
                    distance = 0;
                }
            }
            squad.Moving = squad.PathIndex < squad.Path.Count;
        }

        private EventId NextEventId()
        {
            byte[] bytes = army.Match.Value.ToByteArray();
            int counter = ++eventCounter;
            bytes[12] ^= (byte)counter;
            bytes[13] ^= (byte)(counter >> 8);
            bytes[14] ^= (byte)(counter >> 16);
            bytes[15] ^= (byte)(counter >> 24);
            bytes[11] ^= 0x5A; // never equal to the match ID itself
            return new EventId(new Guid(bytes));
        }

        private void Emit(CombatEventKind kind, UnitId? unit, UnitId? other, PlayerSlotId? player, int index,
            Vector2 position, int amount, bool environment = false, string cause = null)
        {
            events.Add(new CombatEvent(++sequence, kind, Time, unit, other, player, index, position, amount,
                environment, cause));
            if (events.Count > EventHistory)
                events.RemoveAt(0);
        }
    }
}
