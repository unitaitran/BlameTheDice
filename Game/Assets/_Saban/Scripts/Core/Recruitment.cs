using System;
using System.Collections.Generic;
using System.Linq;

namespace Saban.Core
{
    public enum UnitState { Available, PendingDeployment, Deployed, Surrendered, Captured, Repairing }

    public sealed class UnitRecord
    {
        public MatchId Match { get; }
        public UnitId Id { get; }
        public UnitKind Kind { get; }
        public PlayerSlotId? HomePlayer { get; }
        public PlayerSlotId? Owner { get; }
        public UnitState State { get; }
        public RoundId? RoundAvailable { get; }

        internal UnitRecord(MatchId match, UnitId id, UnitKind kind)
            : this(match, id, kind, null, null, UnitState.Available, null) { }

        private UnitRecord(MatchId match, UnitId id, UnitKind kind, PlayerSlotId? home,
            PlayerSlotId? owner, UnitState state, RoundId? roundAvailable)
        {
            Match = match;
            Id = id;
            Kind = kind;
            HomePlayer = home;
            Owner = owner;
            State = state;
            RoundAvailable = roundAvailable;
        }

        internal UnitRecord AssignBase(PlayerSlotId home) =>
            new UnitRecord(Match, Id, Kind, home, home, UnitState.PendingDeployment, null);

        internal UnitRecord Change(UnitState state, PlayerSlotId? owner = null, RoundId? roundAvailable = null) =>
            new UnitRecord(Match, Id, Kind, HomePlayer, owner, state, roundAvailable);
    }

    public enum DraftActionResult
    {
        Applied, WrongPhaseOrRound, WrongTurn, Unavailable, InsufficientTickets, CapacityExceeded
    }

    public sealed class Recruitment
    {
        private readonly MatchRules rules;
        private readonly UnitCatalog catalog;
        private readonly MatchRoster roster;
        private readonly DraftRanking ranking;
        private readonly Dictionary<UnitId, UnitRecord> units = new Dictionary<UnitId, UnitRecord>();
        private readonly Dictionary<PlayerSlotId, int> tickets = new Dictionary<PlayerSlotId, int>();
        private readonly Dictionary<(PlayerSlotId, Guid), DraftActionResult> handledRequests =
            new Dictionary<(PlayerSlotId, Guid), DraftActionResult>();

        public MatchId Match { get; }
        public IReadOnlyDictionary<UnitId, UnitRecord> Units { get; }
        public IReadOnlyDictionary<PlayerSlotId, int> Tickets { get; }
        public RoundId? DraftRound { get; private set; }
        public DraftPlan Plan { get; private set; }
        public int NextTurnIndex { get; private set; }

        public Recruitment(MatchId match, MatchRoster roster, MatchRules rules, UnitCatalog catalog, uint seed)
        {
            if (match.Value == Guid.Empty)
                throw new ArgumentException("A match ID must be nonempty.", nameof(match));

            Match = match;
            this.roster = roster;
            this.rules = rules;
            this.catalog = catalog;
            ranking = new DraftRanking(roster, rules, seed);
            Units = new System.Collections.ObjectModel.ReadOnlyDictionary<UnitId, UnitRecord>(units);
            Tickets = new System.Collections.ObjectModel.ReadOnlyDictionary<PlayerSlotId, int>(tickets);
            foreach (UnitDefinition definition in catalog.Units)
            {
                for (int index = 0; index < definition.StockPerPlayer * roster.Slots.Count; index++)
                {
                    var id = new UnitId(units.Count + 1);
                    units.Add(id, new UnitRecord(match, id, definition.Kind));
                }
            }

            foreach (PlayerSlotId slot in roster.Slots)
            {
                tickets.Add(slot, 0);
                for (int index = 0; index < rules.BaseInfantry; index++)
                {
                    UnitRecord unit = FirstAvailable(UnitKind.Infantry);
                    units[unit.Id] = unit.AssignBase(slot);
                }

                for (int index = 0; index < rules.StartingScouts; index++)
                {
                    UnitRecord unit = FirstAvailable(UnitKind.Scout);
                    units[unit.Id] = unit.Change(UnitState.PendingDeployment, slot);
                }
            }
        }

        public bool BeginDraft(MatchPhase phase, RoundId round, IReadOnlyDictionary<PlayerSlotId, int> flagScores)
        {
            if (phase != MatchPhase.Draft || round.Value != (DraftRound?.Value ?? 0) + 1 ||
                (Plan != null && NextTurnIndex != Plan.Turns.Count))
                return false;

            DraftPlan plan = ranking.Create(round, flagScores);
            foreach (UnitRecord unit in units.Values.ToArray())
            {
                if (!unit.HomePlayer.HasValue && IsReady(unit, round))
                    units[unit.Id] = unit.Change(UnitState.Available);
            }

            foreach (var award in plan.TicketAwards)
                tickets[award.Key] = Math.Min(rules.TicketCap, tickets[award.Key] + award.Value);

            DraftRound = round;
            Plan = plan;
            NextTurnIndex = 0;
            return true;
        }

        // The caller supplies the server's phase and authenticated slot.
        public DraftActionResult Choose(MatchPhase phase, RoundId round, PlayerSlotId player, int turn,
            Guid requestId, UnitId? purchase)
        {
            if (requestId == Guid.Empty)
                throw new ArgumentException("A draft request ID must be nonempty.", nameof(requestId));

            var key = (player, requestId);
            if (handledRequests.TryGetValue(key, out DraftActionResult previous))
                return previous;

            DraftActionResult result = ApplyChoice(phase, round, player, turn, purchase);
            if (roster.Contains(player))
                handledRequests.Add(key, result);

            return result;
        }

        private DraftActionResult ApplyChoice(MatchPhase phase, RoundId round, PlayerSlotId player,
            int turn, UnitId? purchase)
        {
            if (phase != MatchPhase.Draft || !IsCurrentRound(round))
                return DraftActionResult.WrongPhaseOrRound;
            if (turn != NextTurnIndex || turn >= Plan.Turns.Count || !Plan.Turns[turn].Equals(player))
                return DraftActionResult.WrongTurn;

            if (purchase.HasValue)
            {
                if (!units.TryGetValue(purchase.Value, out UnitRecord unit) || unit.State != UnitState.Available)
                    return DraftActionResult.Unavailable;

                UnitDefinition definition = catalog[unit.Kind];
                if (tickets[player] < definition.Cost)
                    return DraftActionResult.InsufficientTickets;

                // Draft precedes Planning, so include base infantry due back this round.
                UnitRecord[] assigned = units.Values.Where(candidate => CountsTowardCapacity(candidate, player, round)).ToArray();
                if (assigned.Length >= rules.MaxSquads ||
                    assigned.Sum(candidate => catalog[candidate.Kind].Manpower) + definition.Manpower > rules.MaxManpower)
                    return DraftActionResult.CapacityExceeded;

                tickets[player] -= definition.Cost;
                units[unit.Id] = unit.Change(UnitState.PendingDeployment, player);
            }

            NextTurnIndex++;
            return DraftActionResult.Applied;
        }

        /// <summary>
        /// Returns a live supplemental unit to the shared stock without a refund. A unit still waiting for deployment
        /// stands in its base by definition; a deployed one needs the caller to confirm it is in its own base.
        /// </summary>
        public bool ReturnUnit(MatchPhase phase, RoundId round, PlayerSlotId player, UnitId id, bool atOwnBase)
        {
            if (phase != MatchPhase.Draft || !IsCurrentRound(round) ||
                !units.TryGetValue(id, out UnitRecord unit) || !unit.Owner.Equals(player) || unit.HomePlayer.HasValue ||
                !(unit.State == UnitState.PendingDeployment || unit.State == UnitState.Deployed && atOwnBase))
                return false;

            units[id] = unit.Change(UnitState.Available);
            return true;
        }

        public int RestoreBaseInfantry(MatchPhase phase, RoundId round)
        {
            if (phase != MatchPhase.Planning || !IsCurrentRound(round))
                return 0;

            int recovered = 0;
            foreach (UnitRecord unit in units.Values.ToArray())
            {
                if (!unit.HomePlayer.HasValue || !IsReady(unit, round))
                    continue;

                units[unit.Id] = unit.Change(UnitState.PendingDeployment, unit.HomePlayer);
                recovered++;
            }

            return recovered;
        }

        public bool Deploy(MatchPhase phase, RoundId round, PlayerSlotId player, UnitId id, bool validBasePosition)
        {
            if (phase != MatchPhase.Planning || !IsCurrentRound(round) || !validBasePosition ||
                !units.TryGetValue(id, out UnitRecord unit) || !unit.Owner.Equals(player) ||
                unit.State != UnitState.PendingDeployment)
                return false;

            units[id] = unit.Change(UnitState.Deployed, player);
            return true;
        }

        public bool SetSurrendered(MatchPhase phase, RoundId round, UnitId id, bool surrendered)
        {
            if (phase != MatchPhase.Battle || !IsCurrentRound(round) || !units.TryGetValue(id, out UnitRecord unit))
                return false;

            UnitState from = surrendered ? UnitState.Deployed : UnitState.Surrendered;
            if (unit.State != from)
                return false;

            units[id] = unit.Change(surrendered ? UnitState.Surrendered : UnitState.Deployed, unit.Owner);
            return true;
        }

        public bool Capture(MatchPhase phase, RoundId round, UnitId id)
        {
            if (phase != MatchPhase.Battle || !IsCurrentRound(round) || !units.TryGetValue(id, out UnitRecord unit) ||
                unit.State != UnitState.Surrendered)
                return false;

            units[id] = unit.Change(UnitState.Captured, unit.Owner, RecoveryRound(unit, round));
            return true;
        }

        public bool SettleCapture(MatchPhase phase, RoundId round, UnitId id)
        {
            if (phase != MatchPhase.RoundResults || !IsCurrentRound(round) ||
                !units.TryGetValue(id, out UnitRecord unit) || unit.State != UnitState.Captured)
                return false;

            units[id] = unit.Change(UnitState.Repairing, roundAvailable: unit.RoundAvailable);
            return true;
        }

        public bool Defeat(MatchPhase phase, RoundId round, UnitId id)
        {
            if ((phase != MatchPhase.Battle && phase != MatchPhase.RoundResults) || !IsCurrentRound(round) ||
                !units.TryGetValue(id, out UnitRecord unit) ||
                (unit.State != UnitState.Deployed && unit.State != UnitState.Surrendered))
                return false;

            units[id] = unit.Change(UnitState.Repairing, roundAvailable: RecoveryRound(unit, round));
            return true;
        }

        /// <summary>The stock unit a purchase of this kind takes: the lowest Available UnitId, so every peer agrees.</summary>
        public UnitId? NextAvailable(UnitKind kind)
        {
            UnitRecord unit = units.Values.Where(candidate => candidate.Kind == kind && candidate.State == UnitState.Available)
                .OrderBy(candidate => candidate.Id.Value).FirstOrDefault();
            return unit?.Id;
        }

        private UnitRecord FirstAvailable(UnitKind kind) =>
            units.Values.Where(unit => unit.Kind == kind && unit.State == UnitState.Available)
                .OrderBy(unit => unit.Id.Value).First();

        private bool IsCurrentRound(RoundId round) => DraftRound.HasValue && DraftRound.Value.Equals(round);

        private static bool IsReady(UnitRecord unit, RoundId round) =>
            unit.State == UnitState.Repairing && unit.RoundAvailable.Value.Value <= round.Value;

        private RoundId RecoveryRound(UnitRecord unit, RoundId round) =>
            round.After(unit.HomePlayer.HasValue ? rules.BaseRecoveryRounds : rules.ReserveRecoveryRounds);

        private static bool CountsTowardCapacity(UnitRecord unit, PlayerSlotId player, RoundId round) =>
            (unit.Owner.Equals(player) && (unit.State == UnitState.PendingDeployment || unit.State == UnitState.Deployed ||
                unit.State == UnitState.Surrendered)) || (unit.HomePlayer.Equals(player) && IsReady(unit, round));
    }
}
