using System;
using System.Collections.Generic;
using Saban.Core;

namespace Saban.Networking
{
    public enum SampleResult : byte { Applied, WrongPhase, WrongOwner, Replay, LimitReached }

    public sealed class SampleAction
    {
        private const int MaxSamples = 100;
        private readonly HashSet<ulong> seen = new HashSet<ulong>();
        private uint lastSequence;

        public int Value { get; private set; }

        public SampleResult Apply(int authenticatedSlot, int targetSlot, ulong requestId, uint sequence,
            MatchPhase phase, bool sceneAcknowledged, double now, double phaseEnd)
        {
            if (authenticatedSlot <= 0 || authenticatedSlot != targetSlot)
                return SampleResult.WrongOwner;
            if (requestId == 0 || sequence <= lastSequence || seen.Contains(requestId))
                return SampleResult.Replay;
            if (phase != MatchPhase.Planning || !sceneAcknowledged || now >= phaseEnd)
                return SampleResult.WrongPhase;
            if (Value >= MaxSamples)
                return SampleResult.LimitReached;

            seen.Add(requestId);
            lastSequence = sequence;
            Value++;
            return SampleResult.Applied;
        }
    }
}
