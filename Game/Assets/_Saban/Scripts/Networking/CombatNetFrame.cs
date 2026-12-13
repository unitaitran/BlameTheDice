using System;
using System.Collections.Generic;
using System.Linq;
using Saban.Combat;
using Saban.Core;
using Unity.Netcode;
using UnityEngine;

namespace Saban.Networking
{
    public struct CombatNetSquad : INetworkSerializable
    {
        public byte Id, Owner, Kind, Health, Suppression, Status, Order, Facing;
        public ushort X, Y;
        public bool Moving;
        public Vector2 Position => new Vector2(X * .01f, Y * .01f);
        public Vector2 Heading
        {
            get
            {
                float angle = Facing * Mathf.PI * 2 / 256;
                return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            }
        }

        internal CombatNetSquad(CombatSquad squad, PlayerSlotId viewer)
        {
            Id = (byte)squad.Id.Value;
            Owner = (byte)squad.Owner.Value;
            Kind = (byte)squad.Kind;
            X = (ushort)Mathf.RoundToInt(squad.Position.x * 100);
            Y = (ushort)Mathf.RoundToInt(squad.Position.y * 100);
            Facing = unchecked((byte)Mathf.RoundToInt(Mathf.Atan2(squad.Facing.x, squad.Facing.y) * 256 / (Mathf.PI * 2)));
            Health = (byte)squad.Health;
            Suppression = (byte)Mathf.Clamp(Mathf.RoundToInt(squad.Suppression), 0, 100);
            Status = (byte)squad.Status;
            Moving = squad.Moving;
            Order = (byte)(squad.Owner.Equals(viewer) ? squad.Order : SquadOrder.Hold);
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Owner);
            serializer.SerializeValue(ref Kind);
            serializer.SerializeValue(ref Health);
            serializer.SerializeValue(ref Suppression);
            serializer.SerializeValue(ref Status);
            serializer.SerializeValue(ref Order);
            serializer.SerializeValue(ref Facing);
            serializer.SerializeValue(ref X);
            serializer.SerializeValue(ref Y);
            serializer.SerializeValue(ref Moving);
        }
    }

    public struct CombatNetObjective : INetworkSerializable
    {
        public byte Owner, Capturing, Progress;
        public bool Contested;
        internal CombatNetObjective(ObjectiveState state)
        {
            Owner = (byte)(state.Owner?.Value ?? 0);
            Capturing = (byte)(state.Capturing?.Value ?? 0);
            Progress = (byte)Mathf.Clamp(Mathf.RoundToInt(state.Progress * 20), 0, 255);
            Contested = state.Contested;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Owner);
            serializer.SerializeValue(ref Capturing);
            serializer.SerializeValue(ref Progress);
            serializer.SerializeValue(ref Contested);
        }
    }

    /// <summary>Per-slot full frame. No position, route, shot or target of a concealed unit is serialized.</summary>
    public struct CombatNetFrame : INetworkSerializable
    {
        public uint Sequence;
        public byte Round, Phase;
        public double BattleTime;
        public byte ProtectedBases;
        public byte Corridor, Strike, RepairSlot;
        public float ImpactIn, RepairFraction;
        public bool BridgeOpen;
        public int[] Merit;
        // Private to viewer: actual round awards (objective, raid, elimination), enemy/environment losses.
        public int[] Feedback;
        public CombatNetSquad[] Squads;
        public CombatNetObjective[] Objectives;

        public static CombatNetFrame Project(CombatField field, PlayerSlotId viewer, MatchPhase phase, uint sequence, int roundOverride = 0)
        {
            var merit = new int[MatchRules.Mvp.MaxPlayers + 1];
            foreach (KeyValuePair<PlayerSlotId, int> entry in field.Ledger.MeritMilli)
                merit[entry.Key.Value] = entry.Value;

            byte protection = 0;
            foreach (BaseState home in field.Bases)
                if (home.Protected)
                    protection |= (byte)(1 << (home.Slot.Value - 1));

            MapStatus map = field.MapStatus;
            int round = roundOverride == 0 ? field.Round?.Value ?? 0 : roundOverride;
            var feedback = new int[5];
            foreach (var entry in field.Ledger.Events.Values.Where(e => e.Round.Value == round))
            {
                entry.AwardsMilli.TryGetValue(viewer, out int award);
                if (entry.Kind == MeritKind.ObjectiveHeld) feedback[0] += award;
                if (entry.Kind == MeritKind.Raid) feedback[1] += award;
                if (entry.Kind == MeritKind.UnitDefeated || entry.Kind == MeritKind.UnitCaptured) feedback[2] += award;
                if ((entry.Kind == MeritKind.UnitDefeated || entry.Kind == MeritKind.UnitCaptured || entry.Kind == MeritKind.EnvironmentLoss) &&
                    entry.VictimOwner == viewer.Value)
                    feedback[entry.Kind == MeritKind.EnvironmentLoss ? 4 : 3]++;
            }
            return new CombatNetFrame
            {
                Sequence = sequence,
                Round = (byte)(roundOverride == 0 ? field.Round?.Value ?? 0 : roundOverride),
                Corridor = (byte)map.Corridor, Strike = (byte)map.Stage,
                ImpactIn = map.ImpactIn, BridgeOpen = map.BridgeOpen,
                RepairSlot = (byte)map.RepairSlot, RepairFraction = map.RepairFraction,
                Phase = (byte)phase,
                BattleTime = field.Time,
                ProtectedBases = protection,
                Merit = merit,
                Feedback = feedback,
                Objectives = field.Objectives.Select(o => new CombatNetObjective(o)).ToArray(),
                Squads = field.Squads.Where(s => s.OnField && (s.Owner.Equals(viewer) ||
                        (phase == MatchPhase.Battle && field.CanSeeCurrentPosition(viewer, s))))
                    .OrderBy(s => s.Id.Value).Select(s => new CombatNetSquad(s, viewer)).ToArray()
            };
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Sequence);
            serializer.SerializeValue(ref Round);
            serializer.SerializeValue(ref Phase);
            serializer.SerializeValue(ref BattleTime);
            serializer.SerializeValue(ref ProtectedBases);
            serializer.SerializeValue(ref Corridor);
            serializer.SerializeValue(ref Strike);
            serializer.SerializeValue(ref BridgeOpen);
            serializer.SerializeValue(ref RepairSlot);
            serializer.SerializeValue(ref ImpactIn);
            serializer.SerializeValue(ref RepairFraction);

            if (serializer.IsReader)
                Merit = new int[MatchRules.Mvp.MaxPlayers + 1];
            for (int j = 1; j < Merit.Length; j++)
                serializer.SerializeValue(ref Merit[j]);
            if (serializer.IsReader) Feedback = new int[5];
            for (int j = 0; j < 5; j++) serializer.SerializeValue(ref Feedback[j]);

            byte count = serializer.IsReader ? (byte)0 : (byte)Squads.Length;
            serializer.SerializeValue(ref count);
            if (count > MatchRules.Mvp.MaxPlayers * MatchRules.Mvp.MaxSquads)
                throw new InvalidOperationException("Invalid combat frame squad count.");

            if (serializer.IsReader)
            {
                Squads = new CombatNetSquad[count];
                Objectives = new CombatNetObjective[3];
            }

            for (int j = 0; j < count; j++)
                Squads[j].NetworkSerialize(serializer);
            for (int j = 0; j < Objectives.Length; j++)
                Objectives[j].NetworkSerialize(serializer);
        }
    }
}
