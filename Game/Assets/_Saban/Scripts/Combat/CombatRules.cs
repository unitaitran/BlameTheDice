using System;
using Saban.Core;

namespace Saban.Combat
{
    /// <summary>One squad type's combat numbers. Damage is whole hit points and always lands: no crits, no misses.</summary>
    public readonly struct SquadStats
    {
        public UnitKind Kind { get; }
        public int Health { get; }
        /// <summary>Metres per second on open ground.</summary>
        public float Speed { get; }
        public float Sight { get; }
        public float Range { get; }
        /// <summary>Mortars cannot drop shells closer than this.</summary>
        public float MinRange { get; }
        public float FireInterval { get; }
        public int Damage { get; }
        /// <summary>Above zero for area fire: every enemy squad within this radius of the impact is hit.</summary>
        public float Splash { get; }
        public float ShellFlight { get; }
        public bool CanCapture { get; }
        /// <summary>Toy soldiers drawn for the squad; cosmetic only.</summary>
        public int Soldiers { get; }

        public bool IsArea => Splash > 0;

        internal SquadStats(UnitKind kind, int health, float speed, float sight, float range, float minRange,
            float fireInterval, int damage, float splash, float shellFlight, bool canCapture, int soldiers)
        {
            Kind = kind;
            Health = health;
            Speed = speed;
            Sight = sight;
            Range = range;
            MinRange = minRange;
            FireInterval = fireInterval;
            Damage = damage;
            Splash = splash;
            ShellFlight = shellFlight;
            CanCapture = canCapture;
            Soldiers = soldiers;
        }
    }

    public enum CoverKind { None, Trench, Bunker }

    /// <summary>
    /// First prototype combat table (D028). Values are hypotheses to tune in playtests; they live here and nowhere else.
    /// </summary>
    public sealed class CombatRules
    {
        public static CombatRules Mvp { get; } = new CombatRules();

        /// <summary>The fixed simulation step; the server always advances whole steps.</summary>
        public double Step { get; } = 0.1;
        public float BattleSeconds { get; } = 90;
        /// <summary>Hits scheduled before the end of Battle still land if they are due within this window.</summary>
        public float SettlementSeconds { get; } = 2;
        public float SquadRadius { get; } = 0.6f;
        public float OrderCooldown { get; } = 2;
        public float RetreatSpeed { get; } = 1.25f;
        public float RepathSeconds { get; } = 1;
        public int MaxQueuedOrders { get; } = 3;
        public float EscortDistance { get; } = 2.5f;
        public float AmbushRangeFraction { get; } = .7f;

        // Suppression: damage raises it, two quiet seconds let it fall; at the threshold the squad surrenders.
        public float SuppressionPerDamage { get; } = 1.6f;
        public float SuppressionQuietSeconds { get; } = 3;
        public float SuppressionDecay { get; } = 15;
        public float SurrenderAt { get; } = 100;
        /// <summary>From half the threshold a squad moves slower and hits softer.</summary>
        public float PinnedAt { get; } = 50;
        public float PinnedSpeed { get; } = 0.6f;
        public float PinnedDamage { get; } = 0.5f;
        public float SurrenderSeconds { get; } = 15;
        public float RecoveredSuppression { get; } = 40;

        public float CaptureSeconds { get; } = 3;
        public float CaptureRange { get; } = 2.5f;
        public float RescueSeconds { get; } = 3;
        public float RescueRange { get; } = 2.5f;
        /// <summary>A rescue needs no fighting enemy squad this close to the surrendered squad.</summary>
        public float RescueSafeRadius { get; } = 8;

        public float ObjectiveSeconds { get; } = 5;
        public float ObjectiveRadius { get; } = 4;
        public float RaidSeconds { get; } = 5;
        /// <summary>The flag zone a raider must stand in.</summary>
        public float RaidRadius { get; } = 2.5f;
        /// <summary>The base area: deployment happens here, and any defender inside stops a raid.</summary>
        public float BaseRadius { get; } = 7;

        public float CoverDirect(CoverKind cover) => cover switch
        {
            CoverKind.Trench => 0.6f,
            CoverKind.Bunker => 0.4f,
            _ => 1
        };

        public float CoverArea(CoverKind cover) => cover switch
        {
            CoverKind.Trench => 0.5f,
            CoverKind.Bunker => 0,
            _ => 1
        };

        private readonly SquadStats[] stats =
        {
            //               kind              hp  speed sight range min  every dmg splash flight capture men
            new SquadStats(UnitKind.Infantry, 100, 2.4f, 14,   9,    0,   1.5f, 12, 0,     0,     true,   4),
            new SquadStats(UnitKind.Scout,     70, 3.2f, 24,   8,    0,   1.5f,  7, 0,     0,     false,  2),
            new SquadStats(UnitKind.Engineer,  90, 2.2f, 12,   7,    0,   1.5f, 10, 0,     0,     true,   3),
            new SquadStats(UnitKind.Mortar,    80, 1.6f, 10,  28,    6,   6,    35, 3,     2,     false,  3)
        };

        public SquadStats this[UnitKind kind]
        {
            get
            {
                foreach (SquadStats entry in stats)
                    if (entry.Kind == kind)
                        return entry;
                throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
