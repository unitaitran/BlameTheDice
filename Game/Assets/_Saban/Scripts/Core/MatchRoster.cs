using System;
using System.Collections.Generic;
using System.Linq;

namespace Saban.Core
{
    public sealed class MatchRoster
    {
        private readonly HashSet<PlayerSlotId> players;
        public IReadOnlyList<PlayerSlotId> Slots { get; }

        public MatchRoster(IEnumerable<PlayerSlotId> slots, MatchRules rules)
        {
            if (slots == null)
                throw new ArgumentNullException(nameof(slots));

            PlayerSlotId[] sorted = slots.OrderBy(slot => slot.Value).ToArray();
            players = new HashSet<PlayerSlotId>(sorted);
            if (sorted.Length < rules.MinPlayers || sorted.Length > rules.MaxPlayers ||
                players.Count != sorted.Length || sorted.Any(slot => slot.Value < 1 || slot.Value > rules.MaxPlayers))
                throw new ArgumentException("Roster must contain distinct, valid match slots.", nameof(slots));

            Slots = Array.AsReadOnly(sorted);
        }

        public bool Contains(PlayerSlotId player) => players.Contains(player);
    }

    public sealed class DraftRanking
    {
        private readonly MatchRules rules;
        private readonly PlayerSlotId[] tieOrder;

        public DraftRanking(MatchRoster roster, MatchRules rules, uint seed)
        {
            this.rules = rules;
            tieOrder = roster.Slots.ToArray();

            // Keep the shuffle stable across runtime versions.
            for (int index = tieOrder.Length - 1; index > 0; index--)
            {
                seed = unchecked(seed * 1664525u + 1013904223u);
                int other = (int)(((ulong)seed * (uint)(index + 1)) >> 32);
                (tieOrder[index], tieOrder[other]) = (tieOrder[other], tieOrder[index]);
            }
        }

        public DraftPlan Create(RoundId round, IReadOnlyDictionary<PlayerSlotId, int> flagScores)
        {
            rules.RequireRound(round);
            if (flagScores == null || flagScores.Count != tieOrder.Length ||
                tieOrder.Any(slot => !flagScores.TryGetValue(slot, out int flags) || flags < 0))
                throw new ArgumentException("Provide one nonnegative CTF score per roster slot.", nameof(flagScores));

            int offset = (round.Value - 1) % tieOrder.Length;
            PlayerSlotId[] ranked = Enumerable.Range(0, tieOrder.Length)
                .Select(index => tieOrder[(index + offset) % tieOrder.Length])
                .OrderByDescending(slot => flagScores[slot]).ToArray();

            var tickets = new Dictionary<PlayerSlotId, int>();
            for (int first = 0; first < ranked.Length;)
            {
                int end = first + 1;
                int total = rules.RankTickets[first];
                while (end < ranked.Length && flagScores[ranked[end]] == flagScores[ranked[first]])
                {
                    total += rules.RankTickets[end];
                    end++;
                }

                int award = total / (end - first);
                for (int index = first; index < end; index++)
                    tickets.Add(ranked[index], award);

                first = end;
            }

            var turns = new List<PlayerSlotId>();
            for (int pass = 0; pass < rules.DraftPasses; pass++)
                turns.AddRange(pass % 2 == 0 ? ranked : ranked.Reverse());

            return new DraftPlan(turns.AsReadOnly(), new System.Collections.ObjectModel.ReadOnlyDictionary<PlayerSlotId, int>(tickets));
        }
    }

    public sealed class DraftPlan
    {
        public IReadOnlyList<PlayerSlotId> Turns { get; }
        public IReadOnlyDictionary<PlayerSlotId, int> TicketAwards { get; }

        internal DraftPlan(IReadOnlyList<PlayerSlotId> turns, IReadOnlyDictionary<PlayerSlotId, int> ticketAwards)
        {
            Turns = turns;
            TicketAwards = ticketAwards;
        }
    }
}
