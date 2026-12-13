using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Saban.Core
{
    public sealed class CtfScore
    {
        private readonly Dictionary<PlayerSlotId, int> flags = new Dictionary<PlayerSlotId, int>();
        private readonly HashSet<EventId> deliveries = new HashSet<EventId>();

        public RoundId Round { get; }
        public IReadOnlyDictionary<PlayerSlotId, int> Flags { get; }
        public bool IsFinal { get; private set; }

        public CtfScore(RoundId round, MatchRoster roster, MatchRules rules)
        {
            rules.RequireRound(round);
            Round = round;
            foreach (PlayerSlotId player in roster.Slots)
                flags.Add(player, 0);

            Flags = new ReadOnlyDictionary<PlayerSlotId, int>(flags);
        }

        public bool RecordDelivery(EventId id, PlayerSlotId player)
        {
            if (id.Value == Guid.Empty)
                throw new ArgumentException("A delivery ID must be nonempty.", nameof(id));
            if (IsFinal || !flags.ContainsKey(player) || !deliveries.Add(id))
                return false;

            flags[player]++;
            return true;
        }

        public IReadOnlyDictionary<PlayerSlotId, int> FinalizeScores()
        {
            IsFinal = true;
            return Flags;
        }
    }
}
