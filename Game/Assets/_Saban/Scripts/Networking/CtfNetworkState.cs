using System;
using System.Collections.Generic;
using System.Linq;
using Saban.Core;
using Saban.Ctf;
using Unity.Netcode;
using UnityEngine;

namespace Saban.Networking
{
    /// <summary>Authoritative CTF state broadcast by the server about 20 times a second.</summary>
    public struct CtfNetSnapshot : INetworkSerializable
    {
        public uint Sequence;
        public int Round;
        public double ServerTime, EndsAt;
        public bool Finished;
        public CtfNetPlayer[] Players;
        public CtfNetFlag[] Flags;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Sequence);
            serializer.SerializeValue(ref Round);
            serializer.SerializeValue(ref ServerTime);
            serializer.SerializeValue(ref EndsAt);
            serializer.SerializeValue(ref Finished);
            int players = Players?.Length ?? 0, flags = Flags?.Length ?? 0;
            serializer.SerializeValue(ref players);
            serializer.SerializeValue(ref flags);
            if (serializer.IsReader)
            {
                // Bounded so a malformed message cannot ask for huge arrays.
                Players = new CtfNetPlayer[Mathf.Clamp(players, 0, MatchRules.Mvp.MaxPlayers)];
                Flags = new CtfNetFlag[Mathf.Clamp(flags, 0, CtfArena.FlagCount)];
            }
            for (int i = 0; i < Players.Length; i++)
                serializer.SerializeValue(ref Players[i]);
            for (int i = 0; i < Flags.Length; i++)
                serializer.SerializeValue(ref Flags[i]);
        }
    }

    public struct CtfNetPlayer : INetworkSerializable
    {
        public byte Slot, Carried, Score, Rank;
        public bool Connected, Stunned;
        public Vector2 Position, Facing;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Slot);
            serializer.SerializeValue(ref Carried);
            serializer.SerializeValue(ref Score);
            serializer.SerializeValue(ref Rank);
            serializer.SerializeValue(ref Connected);
            serializer.SerializeValue(ref Stunned);
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Facing);
        }
    }

    public struct CtfNetFlag : INetworkSerializable
    {
        public byte Id, Carrier;
        public CtfFlagState State;
        public Vector2 Position;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Carrier);
            serializer.SerializeValue(ref State);
            serializer.SerializeValue(ref Position);
        }
    }

    /// <summary>Final flag counts, sent reliably once the server closes the round. Index = slot - 1.</summary>
    public struct CtfNetResult : INetworkSerializable, IEquatable<CtfNetResult>
    {
        public int Round;
        public byte Present;
        public int S1, S2, S3, S4, S5, S6;

        public int Score(int slot) => slot switch { 1 => S1, 2 => S2, 3 => S3, 4 => S4, 5 => S5, 6 => S6, _ => 0 };
        public bool Has(int slot) => slot >= 1 && slot <= 6 && (Present & (1 << (slot - 1))) != 0;

        public void Set(int slot, int score)
        {
            Present |= (byte)(1 << (slot - 1));
            switch (slot)
            {
                case 1: S1 = score; break;
                case 2: S2 = score; break;
                case 3: S3 = score; break;
                case 4: S4 = score; break;
                case 5: S5 = score; break;
                default: S6 = score; break;
            }
        }

        public override string ToString()
        {
            var parts = new List<string>(6);
            for (int slot = 1; slot <= 6; slot++)
                if (Has(slot))
                    parts.Add($"{slot}:{Score(slot)}");
            return string.Join(",", parts);
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Round);
            serializer.SerializeValue(ref Present);
            serializer.SerializeValue(ref S1);
            serializer.SerializeValue(ref S2);
            serializer.SerializeValue(ref S3);
            serializer.SerializeValue(ref S4);
            serializer.SerializeValue(ref S5);
            serializer.SerializeValue(ref S6);
        }

        public bool Equals(CtfNetResult other) => Round == other.Round && Present == other.Present &&
            S1 == other.S1 && S2 == other.S2 && S3 == other.S3 && S4 == other.S4 && S5 == other.S5 && S6 == other.S6;
    }

    /// <summary>
    /// Carries the networked Capture the Flag round. The server owns the <see cref="CtfServerRound"/>; every peer,
    /// host included, sends intents through the same RPCs and draws the broadcast snapshots.
    /// </summary>
    public sealed class CtfNetworkState : NetworkBehaviour
    {
        private const double BroadcastInterval = .05;

        [SerializeField] private NetworkBootstrap bootstrap;
        private readonly NetworkVariable<CtfNetResult> result = new NetworkVariable<CtfNetResult>();
        private CtfServerRound server;
        private uint broadcastSequence, moveSequence;
        private ulong nextRequest;
        private double nextBroadcast;
        private bool dirty;

        public event Action SnapshotReceived;
        public event Action<ulong, CtfCommandResult> ActionAnswered;

        /// <summary>Newest and previous snapshot received; clients interpolate between them.</summary>
        public CtfNetSnapshot Latest { get; private set; }
        public CtfNetSnapshot Previous { get; private set; }
        public CtfNetResult Result => result.Value;
        public bool Running => server != null && !server.Round.Finished;
        internal CtfRound Round => server?.Round;

        public void Configure(NetworkBootstrap source) => bootstrap = source;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
                result.Value = default;
            ClearClientView();
        }

        public override void OnNetworkDespawn()
        {
            server = null;
            ClearClientView();
        }

        // ---- server ----------------------------------------------------------------------------

        internal void Begin(int round, MatchRoster roster, IReadOnlyDictionary<int, string> names, double startsAt,
            CtfRules rules)
        {
            var simulation = new CtfRound(new RoundId(round), roster, names, startsAt, rules);
            simulation.PickedUp += (flag, slot) => Log($"slot {slot} won pickup of flag {flag}");
            simulation.Delivered += (flag, slot) => Log($"slot {slot} delivered flag {flag}");
            simulation.Tagged += (tagger, carrier, flag) => Log($"slot {tagger} tagged slot {carrier}; flag {flag} dropped");
            server = new CtfServerRound(simulation);
            CurrentRound = round;
            result.Value = default;
            broadcastSequence = 0;
            dirty = true;
            Log($"round {round} begins with slots {string.Join(",", roster.Slots.Select(s => s.Value))}, ends {simulation.EndsAt:F3}");
        }

        /// <summary>Clears the round so nothing carries into the next run; the last result stays readable.</summary>
        internal void Stop()
        {
            server = null;
            if (IsSpawned)
                ClearClientRpc();
        }

        internal void Reconnect(int slot, double now)
        {
            server?.Reconnect(slot, now);
            dirty = true;
        }

        internal void Disconnect(int slot, double now)
        {
            if (server == null)
                return;
            server.Round.Disconnect(slot, now);
            dirty = true;
            Log($"slot {slot} disconnected; any carried flag dropped");
        }

        /// <summary>Advances the round; returns true on the call that finalises it.</summary>
        internal bool Tick(double now)
        {
            if (server == null)
                return false;
            bool wasFinished = server.Round.Finished;
            server.Round.Advance(now);
            bool finishing = !wasFinished && server.Round.Finished;
            if (finishing)
            {
                var final = new CtfNetResult { Round = CurrentRound };
                foreach (KeyValuePair<PlayerSlotId, int> pair in server.Round.Result)
                    final.Set(pair.Key.Value, pair.Value);
                result.Value = final;
                Log($"round {final.Round} final {final}");
                dirty = true;
            }
            if (dirty || now >= nextBroadcast)
            {
                dirty = false;
                nextBroadcast = now + BroadcastInterval;
                SnapshotRpc(Pack(now));
            }
            return finishing;
        }

        public int CurrentRound { get; private set; }

        private CtfNetSnapshot Pack(double now)
        {
            CtfSnapshot state = server.Round.Snapshot(0);
            var players = new CtfNetPlayer[state.Players.Count];
            for (int i = 0; i < players.Length; i++)
            {
                CtfPlayerView p = state.Players[i];
                players[i] = new CtfNetPlayer
                {
                    Slot = (byte)p.Slot, Carried = (byte)p.CarriedFlag, Score = (byte)Mathf.Min(p.Score, 255),
                    Rank = (byte)p.Rank, Connected = p.Connected, Stunned = p.Stunned, Position = p.Position, Facing = p.Facing
                };
            }
            var flags = new CtfNetFlag[state.Flags.Count];
            for (int i = 0; i < flags.Length; i++)
            {
                CtfFlagView f = state.Flags[i];
                flags[i] = new CtfNetFlag { Id = (byte)f.Id, Carrier = (byte)f.Carrier, State = f.State, Position = f.Position };
            }
            return new CtfNetSnapshot
            {
                Sequence = ++broadcastSequence, Round = CurrentRound, ServerTime = now, EndsAt = state.EndsAt,
                Finished = state.Finished, Players = players, Flags = flags
            };
        }

        // ---- client intents (host included) ----------------------------------------------------

        /// <summary>Sends a movement intent; magnitude is clamped and quantised before it leaves.</summary>
        public void SendMove(Vector2 direction)
        {
            if (!IsSpawned)
                return;
            direction = Vector2.ClampMagnitude(direction, 1);
            MoveRpc((sbyte)Mathf.RoundToInt(direction.x * 127), (sbyte)Mathf.RoundToInt(direction.y * 127), ++moveSequence);
        }

        /// <summary>Sends a pickup or tag for the given avatar and returns its RequestId.</summary>
        public ulong SendAction(CtfAction action, int avatar)
        {
            ulong id = NewRequestId();
            SendAction(action, avatar, id);
            return id;
        }

        /// <summary>Diagnostics: resends a chosen RequestId to prove the server ignores duplicates.</summary>
        public void SendAction(CtfAction action, int avatar, ulong requestId)
        {
            if (IsSpawned)
                ActionRpc(action, avatar, requestId);
        }

        private ulong NewRequestId() => unchecked(((ulong)(uint)Environment.TickCount << 32) | ++nextRequest);

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Everyone)]
        private void MoveRpc(sbyte x, sbyte y, uint sequence, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (server == null || !bootstrap.TryGetCtfSlot(sender, out int slot))
                return;
            server.Move(slot, new Vector2(x, y) / 127f, sequence, bootstrap.ServerTime);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void ActionRpc(CtfAction action, int avatar, ulong requestId, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            CtfCommandResult outcome = server == null || !bootstrap.TryGetCtfSlot(sender, out int slot)
                ? CtfCommandResult.Late
                : server.Act(slot, avatar, action, requestId, bootstrap.ServerTime);
            if (outcome == CtfCommandResult.Accepted)
                dirty = true;
            Log($"client {sender} {action} avatar={avatar} request={requestId} -> {outcome}");
            ActionOutcomeRpc(requestId, outcome, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void ActionOutcomeRpc(ulong requestId, CtfCommandResult outcome, RpcParams rpcParams = default) =>
            ActionAnswered?.Invoke(requestId, outcome);

        [Rpc(SendTo.Everyone, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Server)]
        private void SnapshotRpc(CtfNetSnapshot snapshot)
        {
            // Unreliable packets may arrive out of order; keep only newer ones of the current round.
            if (Latest.Players != null && (snapshot.Round < Latest.Round ||
                    snapshot.Round == Latest.Round && snapshot.Sequence <= Latest.Sequence))
                return;
            Previous = Latest.Players != null && snapshot.Round == Latest.Round ? Latest : snapshot;
            Latest = snapshot;
            SnapshotReceived?.Invoke();
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ClearClientRpc() => ClearClientView();

        private void ClearClientView()
        {
            // The move sequence stays monotonic across rounds; each round's gate starts from zero.
            Latest = Previous = default;
            SnapshotReceived?.Invoke();
        }

        private static void Log(string message) => Debug.Log("[Saban CTF Net] " + message);
    }
}
