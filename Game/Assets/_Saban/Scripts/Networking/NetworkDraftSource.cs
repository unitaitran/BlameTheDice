using System;
using System.Collections.Generic;
using Saban.Core;
using Saban.Presentation;
using UnityEngine;

namespace Saban.Networking
{
    /// <summary>Draft contract for the UI: reads the server's latest snapshot and forwards intents with fresh RequestIds.</summary>
    public sealed class NetworkDraftSource : DraftSource
    {
        [SerializeField] private NetworkBootstrap bootstrap;
        [SerializeField] private DraftNetworkState state;

        private DraftSnapshot snapshot = DraftSnapshot.Empty;
        private readonly HashSet<(ulong, ulong)> pending = new HashSet<(ulong, ulong)>();

        public override DraftSnapshot Snapshot => snapshot;
        public override double ServerTime => bootstrap != null ? bootstrap.ServerTime : 0;

        public void Configure(NetworkBootstrap source, DraftNetworkState draft)
        {
            bootstrap = source;
            state = draft;
        }

        private void OnEnable()
        {
            if (state == null || bootstrap == null)
                return;
            state.SnapshotReceived += Rebuild;
            state.ReplyReceived += OnReply;
            bootstrap.Changed += Rebuild;
            Rebuild();
        }

        private void OnDisable()
        {
            if (state == null || bootstrap == null)
                return;
            state.SnapshotReceived -= Rebuild;
            state.ReplyReceived -= OnReply;
            bootstrap.Changed -= Rebuild;
        }

        public override void Buy(UnitKind kind) => Send(0, kind, 0);
        public override void Pass() => Send(1, UnitKind.Infantry, 0);
        public override void Return(int unitId) => Send(2, UnitKind.Infantry, unitId);

        private void Send(byte action, UnitKind kind, int unit)
        {
            if (!bootstrap.MatchInputReady || !snapshot.Active) return;
            Guid id = Guid.NewGuid();
            byte[] bytes = id.ToByteArray();
            pending.Add((BitConverter.ToUInt64(bytes, 0), BitConverter.ToUInt64(bytes, 8)));
            state.Send(action, kind, unit, snapshot.Turn, id);
        }

        private void OnReply(ulong low, ulong high, DraftReply reply)
        {
            if (pending.Remove((low, high)))
                NotifyAnswered(reply);
        }

        private void Rebuild()
        {
            DraftNetSnapshot net = state.Latest;
            LanSessionSnapshot session = bootstrap.Snapshot;
            if (net.Kind == null || !session.MatchStarted ||
                session.Status == LanSessionStatus.Idle || session.Status == LanSessionStatus.Leaving)
            {
                pending.Clear();
                snapshot = DraftSnapshot.Empty;
                NotifyChanged();
                return;
            }
            var units = new DraftUnitView[net.Kind.Length];
            for (int i = 0; i < units.Length; i++)
                units[i] = new DraftUnitView(i + 1, (UnitKind)net.Kind[i], (UnitState)net.State[i], net.Owner[i], net.Home[i],
                    net.RoundAvailable[i]);
            snapshot = new DraftSnapshot(net.Active && session.Phase == MatchPhase.Draft, net.Round, session.LocalSlot,
                Array.ConvertAll(net.Turns, t => (int)t), net.Turn, net.TurnStartsAt, net.TurnEndsAt,
                Array.ConvertAll(net.Tickets, t => (int)t), Array.ConvertAll(net.Awards, t => (int)t),
                Array.ConvertAll(net.Flags, t => (int)t), units);
            NotifyChanged();
        }
    }
}
