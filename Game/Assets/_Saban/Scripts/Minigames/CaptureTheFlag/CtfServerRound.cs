using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.Ctf
{
    public enum CtfCommandResult : byte { Accepted, Refused, WrongOwner, Replay, RateLimited, Late, Stale }

    /// <summary>
    /// Server-side front of a networked round. Every request carries the sender slot resolved by the transport
    /// layer; the gate checks ownership, duplicates, rate and deadline before the rules see it.
    /// </summary>
    public sealed class CtfServerRound
    {
        public const double ActionsPerSecond = 8, ActionBurst = 4;
        public const double MovesPerSecond = 40, MoveBurst = 12;

        private sealed class Sender
        {
            public readonly HashSet<ulong> Requests = new HashSet<ulong>();
            public uint LastMove;
            public double ActionTokens = ActionBurst, MoveTokens = MoveBurst, RefilledAt;
        }

        private readonly Dictionary<int, Sender> senders = new Dictionary<int, Sender>();

        public CtfRound Round { get; }

        public CtfServerRound(CtfRound round)
        {
            Round = round ?? throw new ArgumentNullException(nameof(round));
        }

        public void Reconnect(int slot, double now)
        {
            Round.Reconnect(slot, now);
            if (senders.TryGetValue(slot, out Sender state)) state.LastMove = 0;
        }

        public CtfCommandResult Move(int sender, Vector2 input, uint sequence, double now)
        {
            if (!TryGet(sender, now, out Sender state))
                return CtfCommandResult.WrongOwner;
            if (sequence <= state.LastMove)
                return CtfCommandResult.Stale;
            if (Round.Finished || now >= Round.EndsAt)
                return CtfCommandResult.Late;
            if (state.MoveTokens < 1)
                return CtfCommandResult.RateLimited;

            state.MoveTokens--;
            state.LastMove = sequence;
            return Round.Move(sender, input, now) ? CtfCommandResult.Accepted : CtfCommandResult.Refused;
        }

        /// <param name="avatar">The avatar the client claims to act for; it must be the sender's own.</param>
        public CtfCommandResult Act(int sender, int avatar, CtfAction action, ulong requestId, double now)
        {
            if (!TryGet(sender, now, out Sender state) || avatar != sender)
                return CtfCommandResult.WrongOwner;
            if (requestId == 0 || !state.Requests.Add(requestId))
                return CtfCommandResult.Replay;
            if (Round.Finished || now >= Round.EndsAt)
                return CtfCommandResult.Late;
            if (state.ActionTokens < 1)
                return CtfCommandResult.RateLimited;

            state.ActionTokens--;
            return Round.Act(sender, action, now) ? CtfCommandResult.Accepted : CtfCommandResult.Refused;
        }

        private bool TryGet(int slot, double now, out Sender state)
        {
            state = null;
            if (!double.IsFinite(now) || !Round.IsConnected(slot))
                return false;
            if (!senders.TryGetValue(slot, out state))
                senders[slot] = state = new Sender { RefilledAt = now };

            double elapsed = Math.Max(0, now - state.RefilledAt);
            state.RefilledAt = Math.Max(state.RefilledAt, now);
            state.ActionTokens = Math.Min(ActionBurst, state.ActionTokens + elapsed * ActionsPerSecond);
            state.MoveTokens = Math.Min(MoveBurst, state.MoveTokens + elapsed * MovesPerSecond);
            return true;
        }
    }
}
