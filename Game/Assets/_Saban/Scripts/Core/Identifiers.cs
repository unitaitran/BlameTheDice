using System;

namespace Saban.Core
{
    public readonly struct PlayerSlotId : IEquatable<PlayerSlotId>
    {
        public int Value { get; }
        public PlayerSlotId(int value)
        {
            if (value < 1)
                throw new ArgumentOutOfRangeException(nameof(value));

            Value = value;
        }

        public bool Equals(PlayerSlotId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is PlayerSlotId other && Equals(other);
        public override int GetHashCode() => Value;
    }

    public readonly struct UnitId : IEquatable<UnitId>
    {
        public int Value { get; }
        public UnitId(int value)
        {
            if (value < 1)
                throw new ArgumentOutOfRangeException(nameof(value));

            Value = value;
        }

        public bool Equals(UnitId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is UnitId other && Equals(other);
        public override int GetHashCode() => Value;
    }

    public readonly struct MatchId : IEquatable<MatchId>
    {
        public Guid Value { get; }
        public MatchId(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("A match ID must be nonempty.", nameof(value));

            Value = value;
        }

        public bool Equals(MatchId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is MatchId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
    }

    public readonly struct RoundId : IEquatable<RoundId>
    {
        public int Value { get; }
        public RoundId(int value)
        {
            if (value < 1)
                throw new ArgumentOutOfRangeException(nameof(value));

            Value = value;
        }

        public RoundId After(int rounds) => new RoundId(checked(Value + rounds));
        public bool Equals(RoundId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is RoundId other && Equals(other);
        public override int GetHashCode() => Value;
    }

    public readonly struct EventId : IEquatable<EventId>
    {
        public Guid Value { get; }
        public EventId(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("An event ID must be nonempty.", nameof(value));

            Value = value;
        }

        public bool Equals(EventId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is EventId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
    }
}
