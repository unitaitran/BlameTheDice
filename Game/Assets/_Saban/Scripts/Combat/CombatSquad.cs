using System.Collections.Generic;
using Saban.Core;
using UnityEngine;

namespace Saban.Combat
{
    public enum SquadOrder { Hold, Move, Attack, Retreat, Ambush, Escort }

    public enum SquadStatus { Active, Surrendered, Captured, Defeated }

    /// <summary>
    /// One squad on the field: the simulation unit behind a <see cref="UnitRecord"/>. Views draw it; only
    /// <see cref="CombatField"/> changes it.
    /// </summary>
    public sealed class CombatSquad
    {
        internal readonly List<Vector2> Path = new List<Vector2>();
        internal readonly List<DamageCredit> Damage = new List<DamageCredit>();
        internal readonly Queue<(SquadOrder order, Vector2 position, UnitId? target)> Orders =
            new Queue<(SquadOrder, Vector2, UnitId?)>();
        internal int PathIndex;
        internal double NextFire, LastHurt = double.NegativeInfinity, LastOrder = double.NegativeInfinity, NextRepath;
        internal Vector2 TargetSeenAt;
        internal double CaptureStarted;

        public UnitId Id { get; }
        public PlayerSlotId Owner { get; }
        public UnitKind Kind { get; }
        public SquadStats Stats { get; }
        public Vector2 Position { get; internal set; }
        public Vector2 Facing { get; internal set; } = Vector2.up;
        public int Health { get; internal set; }
        public float Suppression { get; internal set; }
        public SquadOrder Order { get; internal set; } = SquadOrder.Hold;
        public Vector2 Destination { get; internal set; }
        public UnitId? Target { get; internal set; }
        public SquadStatus Status { get; internal set; } = SquadStatus.Active;
        public bool Moving { get; internal set; }
        /// <summary>The squad this one shot at most recently, for tracer views.</summary>
        public UnitId? Firing { get; internal set; }
        /// <summary>Battle time of the latest shot or shell launch, for muzzle and tracer effects.</summary>
        public double LastShot { get; internal set; } = double.NegativeInfinity;
        public double SurrenderedAt { get; internal set; }
        /// <summary>The enemy squad taking this surrendered squad prisoner, and its progress in seconds.</summary>
        public UnitId? Captor { get; internal set; }
        public float CaptureProgress { get; internal set; }
        public float RescueProgress { get; internal set; }

        public bool IsActive => Status == SquadStatus.Active;
        public bool OnField => Status == SquadStatus.Active || Status == SquadStatus.Surrendered;
        public float HealthFraction => Health / (float)Stats.Health;
        public IReadOnlyList<Vector2> Waypoints => Path;
        /// <summary>Index in <see cref="Waypoints"/> of the point the squad is walking to.</summary>
        public int NextWaypoint => PathIndex;

        internal CombatSquad(UnitId id, PlayerSlotId owner, UnitKind kind, SquadStats stats, Vector2 position)
        {
            Id = id;
            Owner = owner;
            Kind = kind;
            Stats = stats;
            Position = position;
            Destination = position;
            Health = stats.Health;
        }
    }
}
