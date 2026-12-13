using System;
using System.Collections.Generic;
using System.Linq;
using Saban.Core;
using UnityEngine;

namespace Saban.Ctf
{
    /// <summary>Single-writer simulation. Call with a trusted clock and a slot resolved by the authority.</summary>
    public sealed class CtfRound
    {
        private sealed class Player
        {
            public string Name;
            public Vector2 Position, Facing, Input;
            public int CarriedFlag;
            public bool Connected = true;
            public double StunnedUntil, TagAvailableAt, InputUntil;
        }

        private sealed class Flag
        {
            public CtfFlagState State;
            public Vector2 Position;
            public int Carrier, PreviousCarrier;
            public double TransitionAt, RegrabAt;
        }

        private const double MaxStep = 1.0 / 60;
        public const double InputLifetime = .35;
        private readonly MatchRoster roster;
        private readonly CtfRules rules;
        private readonly Player[] players = new Player[MatchRules.Mvp.MaxPlayers + 1];
        private readonly Flag[] flags = new Flag[CtfArena.FlagCount + 1];
        private readonly CtfScore score;
        private double simulatedAt;

        public event Action<int, int> PickedUp; // Flag ID, slot.
        public event Action<int, int> Delivered; // Flag ID, slot.
        public event Action<int, int, int> Tagged; // Tagger, carrier, dropped flag ID.
        public double SimulatedAt => simulatedAt;
        public double StartsAt { get; }
        public double EndsAt { get; }
        public IReadOnlyDictionary<PlayerSlotId, int> Result { get; private set; }
        public bool Finished => Result != null;

        public CtfRound(RoundId round, MatchRoster roster, IReadOnlyDictionary<int, string> names,
            double startsAt, CtfRules rules = null)
        {
            if (!double.IsFinite(startsAt))
                throw new ArgumentOutOfRangeException(nameof(startsAt));
            this.roster = roster ?? throw new ArgumentNullException(nameof(roster));
            this.rules = rules ?? CtfRules.Mvp;
            simulatedAt = StartsAt = startsAt;
            EndsAt = startsAt + this.rules.Duration;
            score = new CtfScore(round, roster, MatchRules.Mvp);
            foreach (PlayerSlotId slot in roster.Slots)
            {
                Vector2 home = CtfArena.Home(slot.Value);
                players[slot.Value] = new Player
                {
                    Name = names != null && names.TryGetValue(slot.Value, out string name) ? name : $"Phe {slot.Value}",
                    Position = home, Facing = -home.normalized
                };
            }

            for (int id = 1; id < flags.Length; id++)
                flags[id] = new Flag { Position = CtfArena.Spawn(id) };
        }

        public void Advance(double now)
        {
            if (!double.IsFinite(now) || Finished || now <= simulatedAt)
                return;

            double cap = Math.Min(now, EndsAt);
            while (simulatedAt < cap)
            {
                double next = Math.Min(simulatedAt + MaxStep, cap);
                if (next <= simulatedAt)
                    throw new InvalidOperationException("Clock resolution too low for CTF.");

                foreach (PlayerSlotId slot in roster.Slots)
                {
                    Player player = players[slot.Value];
                    if (!player.Connected || player.Input == Vector2.zero)
                        continue;

                    double step = Math.Min(next, player.InputUntil) - Math.Max(simulatedAt, player.StunnedUntil);
                    if (step <= 0)
                        continue;

                    player.Facing = player.Input.normalized;
                    float speed = player.CarriedFlag == 0 ? rules.FreeSpeed : rules.CarrierSpeed;
                    player.Position = CtfArena.Move(player.Position, player.Input * (speed * (float)step));
                }

                simulatedAt = next;
                if (next < EndsAt)
                    UpdateFlagsAndDeliveries(next);
            }

            if (now >= EndsAt)
                Result = score.FinalizeScores();
        }

        public bool Move(int slot, Vector2 input, double now)
        {
            if (!TryActive(slot, now, out Player player) ||
                !float.IsFinite(input.x) || !float.IsFinite(input.y))
                return false;

            // Divide by the largest component first to avoid overflow when validating a vector.
            float largest = Mathf.Max(Mathf.Abs(input.x), Mathf.Abs(input.y));
            if (largest > 1)
                input /= largest;
            player.Input = Vector2.ClampMagnitude(input, 1);
            player.InputUntil = now + InputLifetime;
            if (player.Input != Vector2.zero)
                player.Facing = player.Input.normalized;
            return true;
        }

        public bool Act(int slot, CtfAction action, double now)
        {
            if (!TryActive(slot, now, out Player player) || player.CarriedFlag != 0)
                return false;
            return action switch
            {
                CtfAction.Pickup => Pickup(slot, player, now),
                CtfAction.Tag => Tag(slot, player, now),
                _ => false
            };
        }

        public void Disconnect(int slot, double now)
        {
            if (!double.IsFinite(now) || slot < 1 || slot >= players.Length || players[slot] == null)
                return;

            Advance(now);
            Player player = players[slot];
            player.Connected = false;
            player.Input = Vector2.zero;
            if (!Finished && player.CarriedFlag != 0)
                Drop(slot, player, Math.Max(now, simulatedAt));
        }

        public void Reconnect(int slot, double now)
        {
            if (!double.IsFinite(now) || slot < 1 || slot >= players.Length || players[slot] == null) return;
            Advance(now);
            Player player = players[slot];
            player.Connected = true;
            player.Input = Vector2.zero;
            player.InputUntil = 0;
        }

        public bool IsConnected(int slot) =>
            slot >= 1 && slot < players.Length && players[slot] != null && players[slot].Connected;

        public CtfSnapshot Snapshot(int localSlot)
        {
            var views = new CtfPlayerView[roster.Slots.Count];
            for (int index = 0; index < views.Length; index++)
            {
                PlayerSlotId slot = roster.Slots[index];
                Player player = players[slot.Value];
                int points = score.Flags[slot];
                int rank = 1 + roster.Slots.Count(other => score.Flags[other] > points);
                views[index] = new CtfPlayerView(slot.Value, player.Name, player.Position, player.Facing, player.CarriedFlag,
                    points, rank, player.Connected, simulatedAt < player.StunnedUntil);
            }

            var visibleFlags = new CtfFlagView[CtfArena.FlagCount];
            for (int id = 1; id < flags.Length; id++)
            {
                Flag flag = flags[id];
                Vector2 position = flag.Carrier == 0 ? flag.Position : players[flag.Carrier].Position;
                visibleFlags[id - 1] = new CtfFlagView(id, flag.State, position, flag.Carrier);
            }
            return new CtfSnapshot(EndsAt, Finished, localSlot, views, visibleFlags);
        }

        private bool TryActive(int slot, double now, out Player player)
        {
            player = null;
            if (!double.IsFinite(now) || now < simulatedAt || slot < 1 || slot >= players.Length)
                return false;
            Advance(now);
            player = players[slot];
            return !Finished && player != null && player.Connected && now >= player.StunnedUntil;
        }

        private bool Pickup(int slot, Player player, double now)
        {
            float nearest = rules.PickupRange * rules.PickupRange;
            int target = 0;
            for (int id = 1; id < flags.Length; id++)
            {
                Flag flag = flags[id];
                if (!(flag.State == CtfFlagState.AtSpawn || flag.State == CtfFlagState.Dropped) ||
                    (flag.PreviousCarrier == slot && now < flag.RegrabAt))
                    continue;

                float distance = (flag.Position - player.Position).sqrMagnitude;
                if ((target == 0 ? distance <= nearest : distance < nearest) &&
                    CtfArena.ClearBetween(player.Position, flag.Position))
                {
                    nearest = distance;
                    target = id;
                }
            }

            if (target == 0)
                return false;
            Flag picked = flags[target];
            picked.State = CtfFlagState.Carried;
            picked.Carrier = slot;
            player.CarriedFlag = target;
            PickedUp?.Invoke(target, slot);
            return true;
        }

        private bool Tag(int slot, Player player, double now)
        {
            if (now < player.TagAvailableAt)
                return false;
            player.TagAvailableAt = now + rules.TagCooldown;
            float nearest = rules.TagRange * rules.TagRange;
            float arc = Mathf.Cos(rules.TagArcDegrees * .5f * Mathf.Deg2Rad);
            int target = 0;
            foreach (PlayerSlotId other in roster.Slots)
            {
                Player opponent = players[other.Value];
                if (other.Value == slot || !opponent.Connected || opponent.CarriedFlag == 0)
                    continue;

                Vector2 relative = opponent.Position - player.Position;
                float distance = relative.sqrMagnitude;
                if ((target == 0 ? distance <= nearest : distance < nearest) &&
                    Vector2.Dot(player.Facing, relative) >= arc * Mathf.Sqrt(distance) &&
                    CtfArena.ClearBetween(player.Position, opponent.Position))
                {
                    nearest = distance;
                    target = other.Value;
                }
            }
            if (target == 0)
                return false;

            Player carrier = players[target];
            int dropped = carrier.CarriedFlag;
            Drop(target, carrier, now);
            carrier.StunnedUntil = now + rules.StunSeconds;
            carrier.Input = Vector2.zero;
            Tagged?.Invoke(slot, target, dropped);
            return true;
        }

        private void Drop(int slot, Player player, double now)
        {
            int id = player.CarriedFlag;
            Flag flag = flags[id];
            flag.State = CtfFlagState.Dropped;
            flag.Position = CtfArena.ValidDrop(player.Position, id);
            flag.Carrier = 0;
            flag.PreviousCarrier = slot;
            flag.RegrabAt = now + rules.RegrabDelay;
            flag.TransitionAt = now + rules.DropTimeout;
            player.CarriedFlag = 0;
        }

        private void UpdateFlagsAndDeliveries(double now)
        {
            for (int id = 1; id < flags.Length; id++)
            {
                Flag flag = flags[id];
                if (flag.State == CtfFlagState.Carried)
                {
                    Player carrier = players[flag.Carrier];
                    if ((carrier.Position - CtfArena.Home(flag.Carrier)).sqrMagnitude >
                        CtfArena.HomeRadius * CtfArena.HomeRadius)
                        continue;

                    if (!score.RecordDelivery(new EventId(Guid.NewGuid()), new PlayerSlotId(flag.Carrier)))
                        throw new InvalidOperationException("Invalid CTF delivery.");
                    int deliveredBy = flag.Carrier;
                    carrier.CarriedFlag = 0;
                    flag.Carrier = flag.PreviousCarrier = 0;
                    flag.State = CtfFlagState.Respawning;
                    flag.Position = CtfArena.Spawn(id);
                    flag.TransitionAt = now + rules.RespawnDelay;
                    Delivered?.Invoke(id, deliveredBy);
                }
                else if ((flag.State == CtfFlagState.Dropped || flag.State == CtfFlagState.Respawning) &&
                    now >= flag.TransitionAt)
                {
                    flag.State = CtfFlagState.AtSpawn;
                    flag.Position = CtfArena.Spawn(id);
                    flag.PreviousCarrier = 0;
                }
            }
        }
    }
}
