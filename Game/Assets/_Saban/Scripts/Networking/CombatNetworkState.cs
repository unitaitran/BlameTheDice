using System;
using System.Collections.Generic;
using Saban.Combat;
using Saban.Core;
using Unity.Netcode;
using UnityEngine;

namespace Saban.Networking
{
    public sealed class CombatNetworkState : NetworkBehaviour
    {
        private const double Cadence = .1;
        private const byte PlacementIntent = byte.MaxValue;
        private const double OrdersPerSecond = 10;
        private const double OrderBurst = 12;
        [SerializeField] private NetworkBootstrap bootstrap;

        private readonly Dictionary<PlayerSlotId, (uint sequence, double remaining, double at)> requests =
            new Dictionary<PlayerSlotId, (uint sequence, double remaining, double at)>();
        private uint sequence, inputSequence;
        private double lastAdvance, nextFrame, battleDeadline, resultsStarted;
        private bool resultsSettled;

        private readonly NetworkVariable<Unity.Collections.FixedString512Bytes> finalResult = new NetworkVariable<Unity.Collections.FixedString512Bytes>();
        public string FinalResult => finalResult.Value.ToString();
        public CombatNetFrame Latest { get; private set; }
        internal uint InputSequence => inputSequence;
        internal CombatField Field { get; private set; }
        public event Action<CombatNetFrame> FrameReceived;
        public event Action<OrderResult> ReplyReceived;

        internal void BeginMatch(LobbyMatchStart started, Recruitment army)
        {
            var rules = CombatRules.Mvp;
            Field = new CombatField(DienBienLayout.Create(rules.SquadRadius), rules, army,
                new ScoreLedger(started.Match, started.Roster, MatchRules.Mvp, UnitCatalog.Mvp),
                started.Roster, started.SpawnPoints, started.Seed);
            requests.Clear();
            finalResult.Value = default;
            nextFrame = 0;
        }

        internal void ResetConnectionOrderCursor(PlayerSlotId slot)
        {
            requests.Remove(slot);
            nextFrame = 0;
        }

        internal void EndMatch()
        {
            if (IsServer && IsSpawned) finalResult.Value = default;
            Field = null;
            requests.Clear();
            Latest = default;
        }

        public override void OnNetworkDespawn()
        {
            EndMatch();
            sequence = 0;
            inputSequence = 0;
        }

        internal void PrepareBriefing(int round)
        {
            if (Field.MapRules.PrepareRound(new RoundId(round)))
            {
                MapStatus map = Field.MapStatus;
                Debug.Log($"[Saban Dien Bien] round={round} corridor={map.Corridor} forecast");
                previousMapStatus = map;
            }
            nextFrame = 0;
        }

        private MapStatus previousMapStatus;

        internal void PreparePlanning(double now)
        {
            nextFrame = now;
        }

        internal void BeginBattle(double now)
        {
            // Anything that could not fit when Planning opened gets one last chance.
            foreach (PlayerSlotId slot in Field.Roster.Slots)
                Field.DeployPending(slot);
            Field.BeginBattle();
            lastAdvance = now;
            battleDeadline = now + bootstrap.Coordinator.BattleSeconds;
            nextFrame = now;
        }

        private void Advance(double now)
        {
            double at = Math.Min(now, battleDeadline);
            Field.Advance(Math.Max(0, at - lastAdvance));
            lastAdvance = at;
        }


        internal void BeginResults(double now)
        {
            Advance(battleDeadline);
            Field.BeginResults();
            resultsStarted = now;
            resultsSettled = false;
            nextFrame = 0;
        }
        internal void PublishFinal()
        {
            if (finalResult.Value.Length != 0) return;
            int[] ranks = Field.Ledger.FinalRanks();
            finalResult.Value = new Unity.Collections.FixedString512Bytes(string.Join(";", System.Linq.Enumerable.Select(Field.Roster.Slots,
                slot => $"{slot.Value},{ranks[slot.Value]},{Field.Ledger.MeritMilli[slot]},{Field.Ledger.ObjectiveTakes[slot]},{Field.Ledger.ManpowerLost[slot]}")));
            Debug.Log("[Saban Final] " + FinalResult);
        }

        internal void Tick(DevPhaseState phase, double now, IEnumerable<KeyValuePair<ulong, PlayerSlotId>> clients)
        {
            if (Field == null || phase.Loading || !ShowsBoard(phase.Phase))
                return;
            if (phase.Phase == MatchPhase.RoundResults && !resultsSettled)
            {
                Field.AdvanceResults(now - resultsStarted);
                if (now - resultsStarted >= MatchRules.Mvp.ResultSettlementSeconds)
                {
                    Field.SettleResults();
                    resultsSettled = true;
                    Debug.Log("[Saban Combat Net] settled merit " + string.Join(",", Field.Ledger.MeritMilli.Values));
                }
            }
            if (phase.Phase == MatchPhase.Battle)
            {
                Advance(now);
                MapStatus current = Field.MapStatus;
                if (current.Stage != previousMapStatus.Stage)
                    Debug.Log($"[Saban Dien Bien] round={phase.Round} corridor={current.Corridor} stage={current.Stage} time={Field.Time:F1}");
                if (current.BridgeOpen && !previousMapStatus.BridgeOpen)
                    Debug.Log($"[Saban Dien Bien] round={phase.Round} bridge repaired time={Field.Time:F1}");
                previousMapStatus = current;
            }
            if (now < nextFrame)
                return;

            nextFrame = now + Cadence;
            uint frameSequence = ++sequence;
            foreach (var client in clients)
                FrameRpc(CombatNetFrame.Project(Field, client.Value, phase.Phase, frameSequence, phase.Round),
                    RpcTarget.Single(client.Key, RpcTargetUse.Temp));
        }

        public static bool ShowsBoard(MatchPhase phase) => phase == MatchPhase.Briefing || phase == MatchPhase.Planning || phase == MatchPhase.Battle ||
            phase == MatchPhase.RoundResults || phase == MatchPhase.FinalResults;

        public void SendOrder(int round, UnitId unit, SquadOrder order, Vector2 point, UnitId? target = null, bool append = false)
        {
            SendOrderWithSequence(round, ++inputSequence, unit, order, point, target, append);
        }

        internal void SendOrderWithSequence(int round, uint request, UnitId unit, SquadOrder order, Vector2 point, UnitId? target,
            bool append = false)
        {
            inputSequence = Math.Max(inputSequence, request);
            if (IsSpawned)
                RequestRpc(round, request, unit.Value, (byte)order, point, target?.Value ?? 0, append);
        }

        public void SendPlacement(int round, UnitId unit, Vector2 point) =>
            SendPlacementWithSequence(round, ++inputSequence, unit, point);

        internal void SendPlacementWithSequence(int round, uint request, UnitId unit, Vector2 point)
        {
            inputSequence = Math.Max(inputSequence, request);
            if (IsSpawned)
                RequestRpc(round, request, unit.Value, PlacementIntent, point, 0, false);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void RequestRpc(int round, uint request, int unit, byte order, Vector2 point, int target, bool append,
            RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            OrderResult result = Receive(sender, round, request, unit, order, point, target, append);
            ReplyRpc(result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        private OrderResult Receive(ulong sender, int round, uint request, int unit, byte order, Vector2 point, int target, bool append)
        {
            double now = bootstrap.ServerTime;
            bool placement = order == PlacementIntent;
            MatchPhase phase = placement ? MatchPhase.Planning : MatchPhase.Battle;
            if (Field == null || !bootstrap.TryGetCombatSlot(sender, round, now, phase, out PlayerSlotId slot))
                return OrderResult.Closed;
            var previous = requests.TryGetValue(slot, out var bucket) ? bucket : (0u, OrderBurst, now);
            double allowed = Math.Min(OrderBurst, previous.Item2 + (now - previous.Item3) * OrdersPerSecond);
            if (request <= previous.Item1 || allowed < 1)
                return OrderResult.TooSoon;
            requests[slot] = (request, allowed - 1, now);

            int max = Field.Army.Units.Count;
            if (unit < 1 || unit > max)
                return OrderResult.UnknownSquad;
            if ((!placement && order > (byte)SquadOrder.Escort) || target < 0 || target > max ||
                !float.IsFinite(point.x) || !float.IsFinite(point.y))
                return OrderResult.InvalidTarget;

            if (placement)
            {
                if (!Field.Army.Units.TryGetValue(new UnitId(unit), out UnitRecord reserve) || !reserve.Owner.Equals(slot))
                    return OrderResult.UnknownSquad;
                OrderResult result = Field.PlaceReserve(slot, reserve.Id, point);
                if (result == OrderResult.Accepted)
                {
                    nextFrame = 0;
                    Debug.Log($"[Saban Placement] round={round} slot={slot.Value} unit={unit}");
                }
                return result;
            }

            Advance(now);
            // Mask the existence/ownership of out-of-sight IDs from callers who guess an ID.
            CombatSquad squad = Field.Squad(new UnitId(unit));
            if (squad != null && !squad.Owner.Equals(slot) && !Field.CanSeeCurrentPosition(slot, squad))
                return OrderResult.UnknownSquad;

            if (order == (byte)SquadOrder.Attack && (target == 0 ||
                !Field.CanSeeCurrentPosition(slot, Field.Squad(new UnitId(target)))))
                return OrderResult.HiddenTarget;

            return Field.Order(slot, new UnitId(unit), (SquadOrder)order, point,
                target == 0 ? (UnitId?)null : new UnitId(target), append);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server, Delivery = RpcDelivery.Unreliable)]
        private void FrameRpc(CombatNetFrame frame, RpcParams rpcParams = default)
        {
            if (Latest.Sequence >= frame.Sequence)
                return;
            Latest = frame;
            FrameReceived?.Invoke(frame);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void ReplyRpc(OrderResult result, RpcParams rpcParams = default) => ReplyReceived?.Invoke(result);
    }
}
