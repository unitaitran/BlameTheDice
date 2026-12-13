using System;

namespace Saban.Core
{
    /// <summary>
    /// Server clock for one Draft phase (MVP_RULES §3): a short intro showing the awarded tickets, 2N snake turns of
    /// at most <see cref="MatchRules.DraftTurnSeconds"/> each, then a short outro, never past the 70-second phase.
    /// A turn ends early when its player picks or passes, and passes automatically when it times out or the player
    /// is disconnected, so nobody can stall the room. Purchases go through <see cref="Recruitment"/>, which stays the
    /// single writer of tickets and units.
    /// </summary>
    public sealed class DraftSession
    {
        public const double IntroSeconds = 4, OutroSeconds = 3;

        private readonly Recruitment army;
        private readonly MatchRules rules;
        private readonly Func<PlayerSlotId, bool> connected;

        public RoundId Round { get; }
        public double StartsAt { get; }
        /// <summary>Hard end of the phase: start + Draft phase length.</summary>
        public double Deadline { get; }
        public double TurnStartsAt { get; private set; }
        public double TurnEndsAt { get; private set; }
        public double? TurnsDoneAt { get; private set; }
        public DraftPlan Plan => army.Plan;
        public int Turn => army.NextTurnIndex;
        public bool TurnsDone => Turn >= Plan.Turns.Count;
        public PlayerSlotId? Current => TurnsDone ? (PlayerSlotId?)null : Plan.Turns[Turn];
        public double EndsAt => TurnsDoneAt.HasValue ? Math.Min(Deadline, TurnsDoneAt.Value + OutroSeconds) : Deadline;

        /// <summary>Turn index, player, result, unit bought (null for a pass), whether the server passed for them.</summary>
        public event Action<int, PlayerSlotId, DraftActionResult, UnitId?, bool> Resolved;

        private DraftSession(Recruitment army, MatchRules rules, RoundId round, double startsAt,
            Func<PlayerSlotId, bool> connected)
        {
            this.army = army;
            this.rules = rules;
            this.connected = connected;
            Round = round;
            StartsAt = startsAt;
            Deadline = startsAt + rules.PhaseSeconds(MatchPhase.Draft).Value;
            TurnStartsAt = startsAt + IntroSeconds;
            TurnEndsAt = TurnStartsAt + rules.DraftTurnSeconds;
            if (IntroSeconds + Plan.Turns.Count * rules.DraftTurnSeconds + OutroSeconds > Deadline - startsAt)
                throw new InvalidOperationException("Draft turns do not fit in the Draft phase.");
        }

        /// <summary>Awards this round's tickets and opens the draft; null if that round's draft already began.</summary>
        public static DraftSession Begin(Recruitment army, MatchRules rules, RoundId round,
            System.Collections.Generic.IReadOnlyDictionary<PlayerSlotId, int> flagScores, double startsAt,
            Func<PlayerSlotId, bool> connected)
        {
            if (army == null || rules == null || connected == null)
                throw new ArgumentNullException(army == null ? nameof(army) : rules == null ? nameof(rules) : nameof(connected));
            if (!double.IsFinite(startsAt))
                throw new ArgumentOutOfRangeException(nameof(startsAt));
            return army.BeginDraft(MatchPhase.Draft, round, flagScores)
                ? new DraftSession(army, rules, round, startsAt, connected)
                : null;
        }

        /// <summary>Passes every turn that has timed out or belongs to a disconnected player, up to <paramref name="now"/>.</summary>
        public void Advance(double now)
        {
            if (!double.IsFinite(now))
                return;
            while (!TurnsDone && now >= TurnStartsAt && (now >= TurnEndsAt || !connected(Current.Value)))
                Resolve(Current.Value, Turn, null, Math.Min(now, TurnEndsAt), true);
        }

        /// <summary>Buys one unit of <paramref name="kind"/>, or passes when it is null. The slot comes from the transport.</summary>
        public DraftActionResult Choose(PlayerSlotId player, int turn, Guid requestId, UnitKind? kind, double now)
        {
            Advance(now);
            if (!double.IsFinite(now) || now >= EndsAt)
                return DraftActionResult.WrongPhaseOrRound;
            if (now < TurnStartsAt && turn == Turn)
                return DraftActionResult.WrongTurn;

            UnitId? unit = null;
            if (kind.HasValue)
            {
                unit = army.NextAvailable(kind.Value);
                if (!unit.HasValue)
                    unit = new UnitId(int.MaxValue); // Sold out: Recruitment answers Unavailable and records the request.
            }
            int before = Turn;
            DraftActionResult result = army.Choose(MatchPhase.Draft, Round, player, turn, requestId, unit);
            if (Turn != before)
                Resolve(player, before, result, now, false, unit);
            return result;
        }

        /// <summary>Returns a live supplemental unit to stock; allowed any time during the turns, not a turn action.</summary>
        public bool Return(PlayerSlotId player, UnitId unit, double now, bool atOwnBase = false)
        {
            Advance(now);
            return double.IsFinite(now) && now < EndsAt &&
                army.ReturnUnit(MatchPhase.Draft, Round, player, unit, atOwnBase);
        }

        private void Resolve(PlayerSlotId player, int turn, DraftActionResult? applied, double at, bool automatic,
            UnitId? unit = null)
        {
            DraftActionResult result = applied ?? army.Choose(MatchPhase.Draft, Round, player, turn, Guid.NewGuid(), null);
            TurnStartsAt = at;
            TurnEndsAt = at + rules.DraftTurnSeconds;
            if (TurnsDone)
                TurnsDoneAt = at;
            Resolved?.Invoke(turn, player, result, automatic ? null : unit, automatic);
        }
    }
}
