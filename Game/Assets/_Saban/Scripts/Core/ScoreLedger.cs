using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Saban.Core
{
    public enum MeritKind { ObjectiveHeld, ObjectiveTaken, Raid, UnitDefeated, UnitCaptured, EnvironmentLoss }

    public readonly struct DamageCredit
    {
        public PlayerSlotId Attacker { get; }
        public long HitTimeMs { get; }
        public int ActualDamage { get; }

        public DamageCredit(PlayerSlotId attacker, long hitTimeMs, int actualDamage)
        {
            if (hitTimeMs < 0 || actualDamage <= 0)
                throw new ArgumentOutOfRangeException(hitTimeMs < 0 ? nameof(hitTimeMs) : nameof(actualDamage));

            Attacker = attacker;
            HitTimeMs = hitTimeMs;
            ActualDamage = actualDamage;
        }
    }

    public sealed class MeritEvent
    {
        public MatchId Match { get; }
        public RoundId Round { get; }
        public EventId Id { get; }
        public MeritKind Kind { get; }
        public int Subject { get; }
        public int VictimOwner { get; internal set; }
        public IReadOnlyDictionary<PlayerSlotId, int> AwardsMilli { get; }

        internal MeritEvent(MatchId match, RoundId round, EventId id, MeritKind kind, int subject,
            IReadOnlyDictionary<PlayerSlotId, int> awards)
        {
            Match = match;
            Round = round;
            Id = id;
            Kind = kind;
            Subject = subject;
            AwardsMilli = awards;
        }
    }

    public sealed class ScoreLedger
    {
        public const int MilliPerPoint = 1000;
        private readonly MatchRules rules;
        private readonly UnitCatalog catalog;
        private readonly MatchRoster roster;
        private readonly Dictionary<EventId, MeritEvent> events = new Dictionary<EventId, MeritEvent>();
        private readonly HashSet<(RoundId, UnitId)> terminalUnits = new HashSet<(RoundId, UnitId)>();
        private readonly HashSet<(RoundId, int)> heldObjectives = new HashSet<(RoundId, int)>();
        private readonly HashSet<(RoundId, PlayerSlotId)> raidedBases = new HashSet<(RoundId, PlayerSlotId)>();
        private readonly Dictionary<(RoundId, PlayerSlotId), int> eliminationPoints =
            new Dictionary<(RoundId, PlayerSlotId), int>();
        private readonly Dictionary<PlayerSlotId, int> merit = new Dictionary<PlayerSlotId, int>();
        private readonly Dictionary<PlayerSlotId, int> objectiveTakes = new Dictionary<PlayerSlotId, int>();
        private readonly Dictionary<PlayerSlotId, int> manpowerLost = new Dictionary<PlayerSlotId, int>();

        public MatchId Match { get; }
        public IReadOnlyDictionary<EventId, MeritEvent> Events { get; }
        public IReadOnlyDictionary<PlayerSlotId, int> MeritMilli { get; }
        public IReadOnlyDictionary<PlayerSlotId, int> ObjectiveTakes { get; }
        public IReadOnlyDictionary<PlayerSlotId, int> ManpowerLost { get; }

        public ScoreLedger(MatchId match, MatchRoster roster, MatchRules rules, UnitCatalog catalog)
        {
            if (match.Value == Guid.Empty)
                throw new ArgumentException("A match ID must be nonempty.", nameof(match));

            Match = match;
            this.rules = rules;
            this.catalog = catalog;
            this.roster = roster;
            Events = new ReadOnlyDictionary<EventId, MeritEvent>(events);
            MeritMilli = new ReadOnlyDictionary<PlayerSlotId, int>(merit);
            ObjectiveTakes = new ReadOnlyDictionary<PlayerSlotId, int>(objectiveTakes);
            ManpowerLost = new ReadOnlyDictionary<PlayerSlotId, int>(manpowerLost);
            foreach (PlayerSlotId player in roster.Slots)
            {
                merit.Add(player, 0);
                objectiveTakes.Add(player, 0);
                manpowerLost.Add(player, 0);
            }
        }

        public int[] FinalRanks()
        {
            var ranks = new int[rules.MaxPlayers + 1];
            foreach (PlayerSlotId player in roster.Slots)
                ranks[player.Value] = 1 + roster.Slots.Count(other => merit[other] > merit[player] ||
                    (merit[other] == merit[player] && (objectiveTakes[other] > objectiveTakes[player] ||
                    (objectiveTakes[other] == objectiveTakes[player] && manpowerLost[other] < manpowerLost[player]))));
            return ranks;
        }

        public bool RecordObjectiveTaken(RoundId round, EventId id, int objective, PlayerSlotId player)
        {
            RequirePlayer(player);
            RequireObjective(objective);
            if (!IsNew(round, id))
                return false;

            objectiveTakes[player]++;
            Record(round, id, MeritKind.ObjectiveTaken, objective, player, 0);
            return true;
        }

        public bool RecordObjectiveHeld(RoundId round, EventId id, int objective, PlayerSlotId owner)
        {
            RequirePlayer(owner);
            RequireObjective(objective);
            if (!IsNew(round, id) || !heldObjectives.Add((round, objective)))
                return false;

            Record(round, id, MeritKind.ObjectiveHeld, objective, owner, rules.ObjectivePoints * MilliPerPoint);
            return true;
        }

        public bool RecordRaid(RoundId round, EventId id, PlayerSlotId targetBase, PlayerSlotId attacker)
        {
            RequirePlayer(targetBase);
            RequirePlayer(attacker);
            if (targetBase.Equals(attacker) || !IsNew(round, id) || !raidedBases.Add((round, targetBase)))
                return false;

            Record(round, id, MeritKind.Raid, targetBase.Value, attacker, rules.RaidPoints * MilliPerPoint);
            return true;
        }

        // Settle this award in Results using the snapshot after capture, before repair.
        public bool RecordCapture(RoundId round, EventId id, UnitRecord victim, PlayerSlotId captor)
        {
            PlayerSlotId owner = RequireVictim(victim);
            RequirePlayer(captor);
            if (victim.State != UnitState.Captured || owner.Equals(captor) ||
                !IsNew(round, id) || !terminalUnits.Add((round, victim.Id)))
                return false;

            int manpower = catalog[victim.Kind].Manpower;
            int award = ApplyEliminationCap(round, captor, (manpower + rules.CaptureBonusPoints) * MilliPerPoint);
            manpowerLost[owner] += manpower;
            Commit(round, id, MeritKind.UnitCaptured, victim.Id.Value,
                new Dictionary<PlayerSlotId, int> { { captor, award } });
            events[id].VictimOwner = owner.Value;
            return true;
        }

        // Supply the pre-defeat snapshot and actual server-applied HP loss, including the fatal hit.
        public bool RecordDefeat(RoundId round, EventId id, UnitRecord victim, long timeMs,
            IEnumerable<DamageCredit> damage, bool environment)
        {
            PlayerSlotId owner = RequireVictim(victim);
            if (timeMs < 0)
                throw new ArgumentOutOfRangeException(nameof(timeMs));
            if ((victim.State != UnitState.Deployed && victim.State != UnitState.Surrendered) ||
                !IsNew(round, id) || terminalUnits.Contains((round, victim.Id)))
                return false;

            int manpower = catalog[victim.Kind].Manpower;
            var awards = new Dictionary<PlayerSlotId, int>();
            if (!environment)
            {
                long beginning = timeMs - rules.KillCreditSeconds * (long)MilliPerPoint;
                var shares = damage.Where(hit => hit.HitTimeMs >= beginning && hit.HitTimeMs <= timeMs &&
                        hit.ActualDamage > 0 && roster.Contains(hit.Attacker) && !hit.Attacker.Equals(owner))
                    .GroupBy(hit => hit.Attacker)
                    .Select(hits => (Player: hits.Key, Damage: hits.Sum(hit => (long)hit.ActualDamage)))
                    .ToArray();

                long totalDamage = shares.Sum(share => share.Damage);
                int pool = manpower * MilliPerPoint;
                var quotas = shares.Select(share =>
                {
                    long weighted = share.Damage * pool;
                    return (share.Player, Whole: (int)(weighted / totalDamage), Remainder: weighted % totalDamage);
                }).OrderByDescending(share => share.Remainder).ThenBy(share => share.Player.Value).ToArray();

                int leftovers = pool - quotas.Sum(share => share.Whole);
                for (int index = 0; index < quotas.Length; index++)
                {
                    var quota = quotas[index];
                    int award = quota.Whole + (index < leftovers ? 1 : 0);
                    awards.Add(quota.Player, ApplyEliminationCap(round, quota.Player, award));
                }
            }

            terminalUnits.Add((round, victim.Id));
            manpowerLost[owner] += manpower;
            Commit(round, id, environment ? MeritKind.EnvironmentLoss : MeritKind.UnitDefeated, victim.Id.Value, awards);
            events[id].VictimOwner = owner.Value;
            return true;
        }

        private int ApplyEliminationCap(RoundId round, PlayerSlotId player, int award)
        {
            var key = (round, player);
            eliminationPoints.TryGetValue(key, out int already);
            int granted = Math.Min(award, rules.KillCapturePointCap * MilliPerPoint - already);
            eliminationPoints[key] = already + granted;
            return granted;
        }

        private void Record(RoundId round, EventId id, MeritKind kind, int subject, PlayerSlotId player, int points)
        {
            var awards = new Dictionary<PlayerSlotId, int>();
            if (points != 0)
                awards.Add(player, points);

            Commit(round, id, kind, subject, awards);
        }

        private void Commit(RoundId round, EventId id, MeritKind kind, int subject, Dictionary<PlayerSlotId, int> awards)
        {
            foreach (var award in awards)
                merit[award.Key] += award.Value;

            events.Add(id, new MeritEvent(Match, round, id, kind, subject, new ReadOnlyDictionary<PlayerSlotId, int>(awards)));
        }

        private bool IsNew(RoundId round, EventId id)
        {
            rules.RequireRound(round);
            if (id.Value == Guid.Empty)
                throw new ArgumentException("An event ID must be nonempty.", nameof(id));

            return !events.ContainsKey(id);
        }

        private PlayerSlotId RequireVictim(UnitRecord victim)
        {
            if (victim == null)
                throw new ArgumentNullException(nameof(victim));
            if (!victim.Match.Equals(Match) || !victim.Owner.HasValue)
                throw new ArgumentException("Supply an owned unit from this match.", nameof(victim));

            RequirePlayer(victim.Owner.Value);
            return victim.Owner.Value;
        }

        private static void RequireObjective(int objective)
        {
            if (objective < 1)
                throw new ArgumentOutOfRangeException(nameof(objective));
        }

        private void RequirePlayer(PlayerSlotId player)
        {
            if (!roster.Contains(player))
                throw new ArgumentException("Player is not in the match roster.", nameof(player));
        }
    }
}
