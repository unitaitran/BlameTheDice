using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Saban.Core;
using Saban.Combat;
using Saban.Presentation;
using Unity.Netcode;
using UnityEngine;

namespace Saban.Networking
{
    /// <summary>Everything a peer needs to draw the stock, tickets and turn order. Units are indexed by UnitId - 1.</summary>
    public struct DraftNetSnapshot : INetworkSerializable
    {
        public uint Sequence;
        public bool Active;
        public byte Round, Turn;
        public double TurnStartsAt, TurnEndsAt;
        public byte[] Turns, Tickets, Awards, Flags;
        public byte[] Kind, State, Owner, Home, RoundAvailable;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Sequence);
            serializer.SerializeValue(ref Active);
            serializer.SerializeValue(ref Round);
            serializer.SerializeValue(ref Turn);
            serializer.SerializeValue(ref TurnStartsAt);
            serializer.SerializeValue(ref TurnEndsAt);
            Bytes(serializer, ref Turns, 12);
            Bytes(serializer, ref Tickets, 7);
            Bytes(serializer, ref Awards, 7);
            Bytes(serializer, ref Flags, 7);
            Bytes(serializer, ref Kind, 42);
            Bytes(serializer, ref State, 42);
            Bytes(serializer, ref Owner, 42);
            Bytes(serializer, ref Home, 42);
            Bytes(serializer, ref RoundAvailable, 42);
        }

        private static void Bytes<T>(BufferSerializer<T> serializer, ref byte[] values, int max) where T : IReaderWriter
        {
            byte length = (byte)(values?.Length ?? 0);
            serializer.SerializeValue(ref length);
            if (serializer.IsReader)
                values = new byte[Math.Min((int)length, max)];
            for (int i = 0; i < length; i++)
            {
                byte value = i < values.Length ? values[i] : (byte)0;
                serializer.SerializeValue(ref value);
                if (serializer.IsReader && i < values.Length)
                    values[i] = value;
            }
        }
    }

    /// <summary>
    /// Recruitment over the network (step 07). The server keeps the match's <see cref="Recruitment"/> (tickets and
    /// all 7N UnitIds) for the whole match and runs one <see cref="DraftSession"/> per Draft phase. Clients send
    /// intents with a RequestId; the slot comes from the transport. Every change is published as one reliable snapshot.
    /// </summary>
    public sealed class DraftNetworkState : NetworkBehaviour
    {
        private const double RequestsPerSecond = 6, RequestBurst = 4;

        [SerializeField] private NetworkBootstrap bootstrap;

        private Recruitment army;
        private MatchRoster roster;
        private DraftSession session;
        private readonly int[] flags = new int[7], awards = new int[7];
        private readonly Dictionary<ulong, (double tokens, double at)> buckets = new Dictionary<ulong, (double, double)>();
        private uint sequence;
        private bool dirty;

        public event Action SnapshotReceived;
        /// <summary>Client: RequestId (two halves) and the server's answer.</summary>
        public event Action<ulong, ulong, DraftReply> ReplyReceived;

        public DraftNetSnapshot Latest { get; private set; }
        internal Recruitment Army => army;
        internal DraftSession Session => session;

        public void Configure(NetworkBootstrap source) => bootstrap = source;

        public override void OnNetworkDespawn()
        {
            EndMatch();
            Latest = default;
        }

        // ---- server ----------------------------------------------------------------------------

        internal void BeginMatch(MatchId match, MatchRoster matchRoster, uint seed)
        {
            roster = matchRoster;
            army = new Recruitment(match, roster, MatchRules.Mvp, UnitCatalog.Mvp, seed);
            session = null;
            Array.Clear(flags, 0, flags.Length);
            Array.Clear(awards, 0, awards.Length);
            buckets.Clear();
            Log($"match {match.Value:N} stock {army.Units.Count} units for {roster.Slots.Count} players");
            Publish();
        }

        internal void EndMatch()
        {
            army = null;
            roster = null;
            session = null;
            buckets.Clear();
        }

        /// <summary>Opens the round's Draft from the server-confirmed CTF result; false if it already ran.</summary>
        internal bool BeginDraft(int round, CtfNetResult result, double now, Func<PlayerSlotId, bool> connected)
        {
            if (army == null)
                return false;
            var scores = roster.Slots.ToDictionary(slot => slot, slot => result.Round == round ? result.Score(slot.Value) : 0);
            DraftSession next = DraftSession.Begin(army, MatchRules.Mvp, new RoundId(round), scores, now, connected);
            if (next == null)
                return false;

            session = next;
            session.Resolved += OnResolved;
            Array.Clear(flags, 0, flags.Length);
            Array.Clear(awards, 0, awards.Length);
            foreach (PlayerSlotId slot in roster.Slots)
            {
                flags[slot.Value] = scores[slot];
                awards[slot.Value] = session.Plan.TicketAwards[slot];
            }
            Log(string.Format(CultureInfo.InvariantCulture, "round {0} begins at {1:F3}; awards {2}; order {3}; tickets {4}",
                round, now, string.Join(",", roster.Slots.Select(s => $"{s.Value}:+{awards[s.Value]}")),
                string.Join(">", session.Plan.Turns.Select(s => s.Value)), Tickets()));
            Publish();
            return true;
        }

        /// <summary>Advances turn timers; returns the phase end, which moves earlier once every turn is resolved.</summary>
        internal double Tick(double now)
        {
            if (session == null)
                return 0;
            session.Advance(now);
            if (dirty)
                Publish();
            return session.EndsAt;
        }

        /// <summary>Closes the Draft and brings base infantry due this round back for Planning.</summary>
        internal void EndDraft(int round)
        {
            if (session == null)
                return;
            session = null;
            int restored = army.RestoreBaseInfantry(MatchPhase.Planning, new RoundId(round));
            Log($"round {round} ends; tickets {Tickets()}; armies {Armies()}; base infantry restored {restored}; " +
                $"units {army.Units.Count} (7N = {7 * roster.Slots.Count})");
            Publish();
        }

        private void OnResolved(int turn, PlayerSlotId player, DraftActionResult result, UnitId? unit, bool automatic)
        {
            string what = automatic ? "auto-pass" : unit.HasValue
                ? $"bought {army.Units[unit.Value].Kind} #{unit.Value.Value}" : "passed";
            Log($"turn {turn + 1}/{session.Plan.Turns.Count} slot {player.Value} {what}; tickets {army.Tickets[player]}");
            dirty = true;
        }

        private string Tickets() => string.Join(",", roster.Slots.Select(s => $"{s.Value}:{army.Tickets[s]}"));

        private string Armies() => string.Join(" ", roster.Slots.Select(s =>
        {
            UnitRecord[] owned = army.Units.Values.Where(u => u.Owner.Equals(s)).ToArray();
            return $"{s.Value}:{owned.Length}sq/{owned.Sum(u => UnitCatalog.Mvp[u.Kind].Manpower)}mp";
        }));

        internal void SendCurrentTo(ulong client) => Publish(client);

        private void Publish(ulong? client = null)
        {
            if (!client.HasValue) dirty = false;
            if (!IsSpawned || army == null)
                return;
            int count = army.Units.Count;
            var snapshot = new DraftNetSnapshot
            {
                Sequence = ++sequence, Active = session != null, Round = (byte)(session?.Round.Value ?? army.DraftRound?.Value ?? 0),
                Turn = (byte)(session?.Turn ?? 0), TurnStartsAt = session?.TurnStartsAt ?? 0, TurnEndsAt = session?.TurnEndsAt ?? 0,
                Turns = session?.Plan.Turns.Select(s => (byte)s.Value).ToArray() ?? Array.Empty<byte>(),
                Tickets = new byte[7], Awards = awards.Select(v => (byte)v).ToArray(), Flags = flags.Select(v => (byte)Mathf.Min(v, 255)).ToArray(),
                Kind = new byte[count], State = new byte[count], Owner = new byte[count], Home = new byte[count],
                RoundAvailable = new byte[count]
            };
            foreach (PlayerSlotId slot in roster.Slots)
                snapshot.Tickets[slot.Value] = (byte)army.Tickets[slot];
            foreach (UnitRecord unit in army.Units.Values)
            {
                int i = unit.Id.Value - 1;
                snapshot.Kind[i] = (byte)unit.Kind;
                snapshot.State[i] = (byte)unit.State;
                snapshot.Owner[i] = (byte)(unit.Owner?.Value ?? 0);
                snapshot.Home[i] = (byte)(unit.HomePlayer?.Value ?? 0);
                snapshot.RoundAvailable[i] = (byte)(unit.RoundAvailable?.Value ?? 0);
            }
            if (client.HasValue)
                RejoinSnapshotRpc(snapshot, RpcTarget.Single(client.Value, RpcTargetUse.Temp));
            else SnapshotRpc(snapshot);
        }

        // ---- client intents (host included) ----------------------------------------------------

        /// <summary>action 0 buys <paramref name="kind"/>, 1 passes, 2 returns <paramref name="unit"/>.</summary>
        public void Send(byte action, UnitKind kind, int unit, int turn, Guid requestId)
        {
            if (!IsSpawned)
                return;
            byte[] bytes = requestId.ToByteArray();
            RequestRpc(action, (byte)kind, (short)unit, (byte)turn, BitConverter.ToUInt64(bytes, 0), BitConverter.ToUInt64(bytes, 8));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void RequestRpc(byte action, byte kind, short unit, byte turn, ulong low, ulong high, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            DraftReply reply = Handle(sender, action, kind, unit, turn, low, high);
            Log($"client {sender} request {action}/{(UnitKind)Math.Min((int)kind, 3)}/{unit} turn {turn + 1} id {low:x}{high:x} -> {reply}");
            ReplyRpc(low, high, reply, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        private DraftReply Handle(ulong sender, byte action, byte kind, short unit, byte turn, ulong low, ulong high)
        {
            double now = bootstrap.ServerTime;
            if (session == null || !bootstrap.TryGetDraftSlot(sender, out int slot))
                return DraftReply.Closed;
            if (!Spend(sender, now))
                return DraftReply.Late;

            var player = new PlayerSlotId(slot);
            if (action == 2)
            {
                if (unit < 1 || unit > army.Units.Count)
                    return DraftReply.ReturnRefused;

                var id = new UnitId(unit);
                CombatField field = bootstrap.Combat?.Field;
                bool atBase = field?.Squad(id) is CombatSquad squad && field.IsInOwnBase(player, squad.Position);
                bool returned = session.Return(player, id, now, atBase);
                if (returned)
                {
                    field?.RemoveReturnedSquad(id);
                    Log($"slot {slot} returned #{unit} to stock");
                    Publish();
                }
                return returned ? DraftReply.Returned : DraftReply.ReturnRefused;
            }
            if (action > 1 || kind > (byte)UnitKind.Mortar)
                return DraftReply.Closed;

            var bytes = new byte[16];
            BitConverter.GetBytes(low).CopyTo(bytes, 0);
            BitConverter.GetBytes(high).CopyTo(bytes, 8);
            var request = new Guid(bytes);
            if (request == Guid.Empty)
                return DraftReply.Closed;

            DraftActionResult result = session.Choose(player, turn, request, action == 0 ? (UnitKind?)kind : null, now);
            if (dirty)
                Publish();
            return result switch
            {
                DraftActionResult.Applied => action == 0 ? DraftReply.Bought : DraftReply.Passed,
                DraftActionResult.WrongTurn => DraftReply.WrongTurn,
                DraftActionResult.Unavailable => DraftReply.SoldOut,
                DraftActionResult.InsufficientTickets => DraftReply.NotEnoughTickets,
                DraftActionResult.CapacityExceeded => DraftReply.ArmyFull,
                _ => DraftReply.Closed
            };
        }

        private bool Spend(ulong sender, double now)
        {
            (double tokens, double at) = buckets.TryGetValue(sender, out var bucket) ? bucket : (RequestBurst, now);
            tokens = Math.Min(RequestBurst, tokens + Math.Max(0, now - at) * RequestsPerSecond);
            bool allowed = tokens >= 1;
            buckets[sender] = (allowed ? tokens - 1 : tokens, now);
            return allowed;
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void ReplyRpc(ulong low, ulong high, DraftReply reply, RpcParams rpcParams = default) =>
            ReplyReceived?.Invoke(low, high, reply);

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void SnapshotRpc(DraftNetSnapshot snapshot) => ReceiveSnapshot(snapshot);

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void RejoinSnapshotRpc(DraftNetSnapshot snapshot, RpcParams rpcParams = default) => ReceiveSnapshot(snapshot);

        private void ReceiveSnapshot(DraftNetSnapshot snapshot)
        {
            if (Latest.Turns != null && snapshot.Sequence <= Latest.Sequence)
                return;
            Latest = snapshot;
            SnapshotReceived?.Invoke();
        }

        private static void Log(string message) => Debug.Log("[Saban Draft] " + message);
    }
}
