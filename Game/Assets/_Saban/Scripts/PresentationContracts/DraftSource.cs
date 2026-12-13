using System;
using System.Collections.Generic;
using Saban.Core;
using UnityEngine;

namespace Saban.Presentation
{
    /// <summary>Server answer to one draft request of the local player.</summary>
    public enum DraftReply
    {
        None, Bought, Passed, Returned, WrongTurn, SoldOut, NotEnoughTickets, ArmyFull, Closed, ReturnRefused, Late
    }

    /// <summary>One unit record as the server last published it. UnitId is the domain identity, not a view object.</summary>
    public readonly struct DraftUnitView
    {
        public int Id { get; }
        public UnitKind Kind { get; }
        public UnitState State { get; }
        /// <summary>Current owner slot, 0 for the shared stock.</summary>
        public int Owner { get; }
        /// <summary>Slot of a base infantry squad's fixed home, 0 for supplemental units.</summary>
        public int Home { get; }
        /// <summary>Round in which a repairing unit becomes usable again, 0 if not repairing.</summary>
        public int RoundAvailable { get; }

        public DraftUnitView(int id, UnitKind kind, UnitState state, int owner, int home, int roundAvailable)
        {
            Id = id;
            Kind = kind;
            State = state;
            Owner = owner;
            Home = home;
            RoundAvailable = roundAvailable;
        }
    }

    public readonly struct DraftSnapshot
    {
        public static readonly DraftSnapshot Empty = new DraftSnapshot(false, 0, 0, Array.Empty<int>(), 0, 0, 0,
            new int[7], new int[7], new int[7], Array.Empty<DraftUnitView>());

        /// <summary>True while the Draft phase of <see cref="Round"/> runs.</summary>
        public bool Active { get; }
        public int Round { get; }
        public int LocalSlot { get; }
        /// <summary>Snake order of slots: ranks 1..N then N..1.</summary>
        public IReadOnlyList<int> Turns { get; }
        /// <summary>Index into <see cref="Turns"/>; equal to its count once every turn is resolved.</summary>
        public int Turn { get; }
        public double TurnStartsAt { get; }
        public double TurnEndsAt { get; }
        /// <summary>Tickets each slot holds now, indexed by slot (1..6).</summary>
        public IReadOnlyList<int> Tickets { get; }
        /// <summary>Tickets awarded this round, indexed by slot.</summary>
        public IReadOnlyList<int> Awards { get; }
        /// <summary>Flags delivered in this round's Capture the Flag, indexed by slot.</summary>
        public IReadOnlyList<int> Flags { get; }
        public IReadOnlyList<DraftUnitView> Units { get; }

        public DraftSnapshot(bool active, int round, int localSlot, IReadOnlyList<int> turns, int turn,
            double turnStartsAt, double turnEndsAt, IReadOnlyList<int> tickets, IReadOnlyList<int> awards,
            IReadOnlyList<int> flags, IReadOnlyList<DraftUnitView> units)
        {
            Active = active;
            Round = round;
            LocalSlot = localSlot;
            Turns = turns ?? Array.Empty<int>();
            Turn = turn;
            TurnStartsAt = turnStartsAt;
            TurnEndsAt = turnEndsAt;
            Tickets = tickets ?? new int[7];
            Awards = awards ?? new int[7];
            Flags = flags ?? new int[7];
            Units = units ?? Array.Empty<DraftUnitView>();
        }

        public bool TurnsDone => Turn >= Turns.Count;
        public int CurrentSlot => TurnsDone ? 0 : Turns[Turn];
        public bool LocalTurn => Active && !TurnsDone && CurrentSlot == LocalSlot && LocalSlot > 0;
    }

    /// <summary>
    /// Draft presentation contract. The UI reads <see cref="Snapshot"/> and sends intents; the server decides prices,
    /// stock, turn order and capacity. Purchases name a kind; the server picks the UnitId.
    /// </summary>
    public abstract class DraftSource : MonoBehaviour
    {
        public event Action Changed;
        /// <summary>Raised once per answered local request.</summary>
        public event Action<DraftReply> Answered;

        public abstract DraftSnapshot Snapshot { get; }
        public abstract double ServerTime { get; }
        public abstract void Buy(UnitKind kind);
        public abstract void Pass();
        public abstract void Return(int unitId);

        protected void NotifyChanged() => Changed?.Invoke();
        protected void NotifyAnswered(DraftReply reply) => Answered?.Invoke(reply);
    }
}
