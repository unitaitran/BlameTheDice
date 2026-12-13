using System.Collections.Generic;
using Saban.Core;
using UnityEngine;

namespace Saban.Combat
{
    public readonly struct CombatReserve
    {
        public int Id { get; }
        public UnitKind Kind { get; }
        public CombatReserve(int id, UnitKind kind)
        {
            Id = id;
            Kind = kind;
        }
    }

    public abstract class CombatHudSource : MonoBehaviour
    {
        public abstract bool Visible { get; }
        public virtual string FinalResult => string.Empty;
        public virtual IReadOnlyList<int> RoundFeedback => System.Array.Empty<int>();
        public virtual MapStatus MapStatus => default;
        public virtual IReadOnlyList<CombatReserve> Reserves => System.Array.Empty<CombatReserve>();
        public virtual int SelectedReserve => 0;
        public virtual string AimHint => string.Empty;
        public virtual void SelectReserve(int id) { }
        public virtual void AmbushSelection() { }
        public virtual void HoldSelection() { }
        public virtual void RetreatSelection() { }
        public abstract int LocalSlot { get; }
        public abstract MatchPhase Phase { get; }
        public abstract int Round { get; }
        public abstract double Remaining { get; }
        public abstract IReadOnlyList<ObjectiveState> Objectives { get; }
        public abstract IReadOnlyDictionary<int, int> MeritMilli { get; }
        public abstract IReadOnlyList<CombatSquad> Selected { get; }
        public abstract OrderResult? LastReply { get; }
        public abstract bool CanReturn { get; }
        public abstract void Leave();
        public abstract void ReturnToLobby();
    }
}
