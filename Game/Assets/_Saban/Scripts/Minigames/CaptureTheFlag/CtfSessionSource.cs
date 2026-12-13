using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.Ctf
{
    public enum CtfFlagState : byte { AtSpawn, Carried, Dropped, Respawning }
    public enum CtfAction : byte { Pickup, Tag }

    public readonly struct CtfPlayerView
    {
        public int Slot { get; }
        public string Name { get; }
        public Vector2 Position { get; }
        public Vector2 Facing { get; }
        public int CarriedFlag { get; }
        public int Score { get; }
        public int Rank { get; }
        public bool Connected { get; }
        public bool Stunned { get; }

        public CtfPlayerView(int slot, string name, Vector2 position, Vector2 facing, int carriedFlag,
            int score, int rank, bool connected, bool stunned)
        {
            Slot = slot;
            Name = name;
            Position = position;
            Facing = facing;
            CarriedFlag = carriedFlag;
            Score = score;
            Rank = rank;
            Connected = connected;
            Stunned = stunned;
        }
    }

    public readonly struct CtfFlagView
    {
        public int Id { get; }
        public CtfFlagState State { get; }
        public Vector2 Position { get; }
        public int Carrier { get; }

        public CtfFlagView(int id, CtfFlagState state, Vector2 position, int carrier)
        {
            Id = id;
            State = state;
            Position = position;
            Carrier = carrier;
        }
    }

    public sealed class CtfSnapshot
    {
        public static CtfSnapshot Empty { get; } =
            new CtfSnapshot(0, true, 0, Array.Empty<CtfPlayerView>(), Array.Empty<CtfFlagView>());

        public double EndsAt { get; }
        public bool Finished { get; }
        public int LocalSlot { get; }
        public IReadOnlyList<CtfPlayerView> Players { get; }
        public IReadOnlyList<CtfFlagView> Flags { get; }

        public CtfSnapshot(double endsAt, bool finished, int localSlot,
            CtfPlayerView[] players, CtfFlagView[] flags)
        {
            EndsAt = endsAt;
            Finished = finished;
            LocalSlot = localSlot;
            Players = Array.AsReadOnly(players);
            Flags = Array.AsReadOnly(flags);
        }
    }

    public abstract class CtfSessionSource : MonoBehaviour
    {
        public event Action Changed;
        public abstract CtfSnapshot Snapshot { get; }
        public abstract double Now { get; }
        public abstract bool IsLocalPractice { get; }
        public abstract void Restart();
        /// <summary>General (0–9) whose figure represents the slot; lobby choice over the network, slot order locally.</summary>
        public virtual int GeneralOf(int slot) => slot - 1;

        protected void NotifyChanged() => Changed?.Invoke();
    }
}
