using System;
using System.Linq;
using Saban.Core;
using UnityEngine;

namespace Saban.Combat
{
    public enum StrikeStage : byte { None, Forecast, Warning, Resolved }

    public readonly struct MapStatus
    {
        public int Corridor { get; }
        public StrikeStage Stage { get; }
        public float ImpactIn { get; }
        public bool BridgeOpen { get; }
        public int RepairSlot { get; }
        public float RepairFraction { get; }

        public MapStatus(int corridor, StrikeStage stage, float impactIn, bool bridgeOpen, int repairSlot, float repairFraction)
        {
            Corridor = corridor;
            Stage = stage;
            ImpactIn = impactIn;
            BridgeOpen = bridgeOpen;
            RepairSlot = repairSlot;
            RepairFraction = repairFraction;
        }
    }

    /// <summary>Round forecast and mutable map state. Stepped by the authoritative battle only.</summary>
    public sealed class MapRuleController
    {
        public const int StrikeDamage = 28;
        public const float StrikeAt = 45;
        public const float WarningSeconds = 12;
        public const float RepairSeconds = 4;
        public const float RepairRadius = 1.75f;

        private readonly CombatField field;
        private readonly uint seed;
        private int round, corridor;
        private UnitId? repairer;
        private int repairingSlot;
        private double repairStart;
        private StrikeStage stage;
        private float battleTime, repairProgress;

        public MapStatus Snapshot => new MapStatus(corridor, stage, Math.Max(0, StrikeAt - battleTime),
            field.Map.RoadOpen, repairingSlot, repairProgress);
        public int StrikeCount { get; private set; }

        public MapRuleController(CombatField field, uint seed)
        {
            this.field = field;
            this.seed = seed;
        }

        public bool PrepareRound(RoundId next)
        {
            if (next.Value <= round)
                return false;
            round = next.Value;
            uint hash = unchecked(seed ^ (uint)round * 0x9e3779b9u);
            hash ^= hash >> 16;
            hash = unchecked(hash * 0x85ebca6bu);
            hash ^= hash >> 13;
            corridor = (int)(hash % (uint)DienBienLayout.Corridors.Count) + 1;
            ClearRepair();
            battleTime = 0;
            stage = StrikeStage.Forecast;
            return true;
        }

        internal void Step(double now)
        {
            if (stage == StrikeStage.None)
                return;
            battleTime = (float)now;
            if (stage == StrikeStage.Forecast && now >= StrikeAt - WarningSeconds)
                stage = StrikeStage.Warning;
            if (stage == StrikeStage.Warning && now >= StrikeAt)
            {
                stage = StrikeStage.Resolved;
                StrikeCount++;
                MapRect area = DienBienLayout.Corridors[corridor - 1];
                foreach (CombatSquad squad in field.Squads.Where(s => s.IsActive && area.Contains(s.Position)).ToArray())
                {
                    float exposure = field.Rules.CoverArea(field.Map.CoverAt(squad.Position));
                    if (exposure > 0)
                        field.ApplyEnvironmentDamage(squad.Id, Mathf.RoundToInt(StrikeDamage * exposure), "oanh kích");
                }
            }

            if (!field.Map.RoadOpen)
                Repair(now);
        }

        private void Repair(double now)
        {
            CombatSquad candidate = repairer.HasValue ? field.Squad(repairer.Value) : null;
            if (!CanRepair(candidate) || candidate.LastHurt >= repairStart)
            {
                ClearRepair();
                candidate = field.Squads.Where(CanRepair).OrderBy(s => s.Id.Value).FirstOrDefault();
                if (candidate == null)
                    return;
                repairer = candidate.Id;
                repairingSlot = candidate.Owner.Value;
                repairStart = now;
            }

            repairProgress = Mathf.Clamp01((float)((now - repairStart) / RepairSeconds));
            if (repairProgress < 1)
                return;
            field.OpenRepairRoad();
            ClearRepair();
        }

        private static bool CanRepair(CombatSquad squad) =>
            squad != null && squad.IsActive && squad.Kind == UnitKind.Engineer && squad.Order == SquadOrder.Hold &&
            (Vector2.Distance(squad.Position, DienBienLayout.WestRepair) <= RepairRadius ||
             Vector2.Distance(squad.Position, DienBienLayout.EastRepair) <= RepairRadius);

        private void ClearRepair()
        {
            repairer = null;
            repairingSlot = 0;
            repairProgress = 0;
        }
    }
}
