using System;
using System.Collections.Generic;

namespace Saban.Core
{
    public enum FolkSeatStatus { Waiting, Playing, Submitted, TimedOut }
    public enum FolkInputResult { Rejected, Accepted, CompletedSeat }

    /// <summary>A single host-owned contest. Call from the host game loop; not a network or Unity component.</summary>
    public sealed class FolkParallelRound
    {
        public const int MinSeats = 2, MaxSeats = 8;

        public readonly struct SeatView
        {
            public readonly int SeatId;
            public readonly FolkSeatStatus Status;
            internal SeatView(int id, FolkSeatStatus status) { SeatId = id; Status = status; }
        }

        public readonly struct Challenge
        {
            public readonly int Step, LastSequence;
            public readonly float Seed; // Never set for Blindman's Buff; render the transient GoatGate instead.
            public readonly int GoatGate; // Zero outside this seat's reveal interval.

            internal Challenge(int step, float seed, int gate, int lastSequence)
            {
                Step = step; Seed = seed; GoatGate = gate; LastSequence = lastSequence;
            }
        }

        public readonly struct RankedSeat
        {
            public readonly int SeatId, Rank, Score;
            public readonly FolkSeatStatus Status;

            internal RankedSeat(int id, int rank, int score, FolkSeatStatus status)
            {
                SeatId = id; Rank = rank; Score = score; Status = status;
            }
        }

        public sealed class SeatSnapshot
        {
            public readonly int MiniId;
            public readonly SupplyFolkKind Kind;
            public readonly double StartAt, Deadline;
            public readonly SeatView[] Seats;
            public readonly Challenge? OwnChallenge;
            public readonly RankedSeat[] Results;

            internal SeatSnapshot(int id, SupplyFolkKind kind, double startAt, double deadline,
                SeatView[] seats, Challenge? ownChallenge, RankedSeat[] results)
            {
                MiniId = id; Kind = kind; StartAt = startAt; Deadline = deadline;
                Seats = seats; OwnChallenge = ownChallenge; Results = results;
            }
        }

        private sealed class Seat
        {
            public int Id, Step, Points, LastSequence = -1, BotScore = -1;
            public float Seed;
            public uint Tie;
            public FolkSeatStatus Status;
        }

        private readonly Seat[] seats;
        private readonly Dictionary<int, Seat> byId;
        private RankedSeat[] results;
        private double latestTime = double.NegativeInfinity;

        public int MiniId { get; }
        public SupplyFolkKind Kind { get; }
        public double StartAt { get; }
        public double Deadline { get; }
        public bool Finished => results != null;

        public FolkParallelRound(int miniId, SupplyFolkKind kind, IReadOnlyList<int> seatIds, double startAt, uint roundSeed)
        {
            if (miniId < 0) throw new ArgumentOutOfRangeException(nameof(miniId));
            if (seatIds == null) throw new ArgumentNullException(nameof(seatIds));
            if (seatIds.Count < MinSeats || seatIds.Count > MaxSeats) throw new ArgumentOutOfRangeException(nameof(seatIds));
            double duration = SupplyFolkRules.Duration(kind);
            if (duration <= 0) throw new ArgumentOutOfRangeException(nameof(kind));
            if (!IsFinite(startAt) || !IsFinite(startAt + duration) || startAt + duration <= startAt)
                throw new ArgumentOutOfRangeException(nameof(startAt));

            MiniId = miniId; Kind = kind; StartAt = startAt; Deadline = startAt + duration;
            seats = new Seat[seatIds.Count];
            byId = new Dictionary<int, Seat>(seatIds.Count);

            uint seed = Mix(roundSeed ^ (uint)miniId);
            for (int i = 0; i < seats.Length; i++)
            {
                int id = seatIds[i];
                if (id < 0 || byId.ContainsKey(id)) throw new ArgumentException("Seat IDs must be unique and nonnegative.", nameof(seatIds));

                // Only memory needs a different answer per player. Otherwise use the same challenge for fair simultaneous play.
                uint challenge = kind == SupplyFolkKind.BlindmansBuff ? Mix(seed ^ (uint)id ^ 0xBBC132BDu) : seed;
                var seat = new Seat
                {
                    Id = id, Seed = (challenge & 65535u) / 65535f,
                    Tie = Mix(seed ^ (uint)id ^ 0xCF236EA9u)
                };
                seats[i] = seat;
                byId.Add(id, seat);
            }
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        private static uint Mix(uint x)
        {
            unchecked
            {
                x ^= x >> 16;
                x *= 0x7FEB352Du;
                x ^= x >> 15;
                x *= 0x846CA68Bu;
                return x ^ (x >> 16);
            }
        }

        /// <summary>Advance trusted host time. Returns true exactly once, on the call that publishes the ranking.</summary>
        public bool Advance(double hostNow)
        {
            if (Finished || !IsFinite(hostNow) || hostNow < latestTime) return false;
            latestTime = hostNow;
            if (hostNow >= Deadline)
            {
                foreach (var seat in seats)
                    if (seat.Status != FolkSeatStatus.Submitted)
                        seat.Status = FolkSeatStatus.TimedOut;
                PublishRanking();
                return true;
            }

            if (hostNow >= StartAt)
                foreach (var seat in seats)
                    if (seat.Status == FolkSeatStatus.Waiting)
                        seat.Status = FolkSeatStatus.Playing;
            return false;
        }

        /// <summary>Sender must be mapped to an authenticated seat by the caller. Never pass a client timestamp.</summary>
        public FolkInputResult Submit(int authenticatedSeatId, int miniId, int sequence, int arg, double hostNow)
        {
            if (!IsFinite(hostNow) || hostNow < latestTime || Finished || miniId != MiniId || sequence < 0 ||
                !byId.TryGetValue(authenticatedSeatId, out Seat seat) || seat.Status == FolkSeatStatus.Submitted)
                return FolkInputResult.Rejected;
            if (hostNow < StartAt || hostNow >= Deadline || sequence <= seat.LastSequence || !ValidArg(arg))
                return FolkInputResult.Rejected;

            Advance(hostNow);
            seat.LastSequence = sequence;
            var result = SupplyFolkRules.Step(Kind, seat.Seed, hostNow - StartAt, arg, ref seat.Step, ref seat.Points);
            if (result == SupplyFolkResult.Ignored) return FolkInputResult.Rejected;
            if (result != SupplyFolkResult.Finished) return FolkInputResult.Accepted;

            Complete(seat);
            return FolkInputResult.CompletedSeat;
        }

        internal bool SubmitBot(int seatId, double hostNow, double skill)
        {
            if (Finished || !IsFinite(hostNow) || hostNow < latestTime || hostNow < StartAt || hostNow >= Deadline ||
                !byId.TryGetValue(seatId, out Seat seat) || seat.Status == FolkSeatStatus.Submitted)
                return false;
            Advance(hostNow);
            seat.BotScore = SupplyFolkRules.BotScore(Kind, seat.Seed, skill);
            Complete(seat);
            return true;
        }

        private void Complete(Seat seat)
        {
            seat.Status = FolkSeatStatus.Submitted;
            foreach (var other in seats)
                if (other.Status != FolkSeatStatus.Submitted) return;
            PublishRanking();
        }

        private bool ValidArg(int arg)
        {
            switch (Kind)
            {
                case SupplyFolkKind.TugOfWar: return arg == 1 || arg == 2;
                case SupplyFolkKind.BlindmansBuff:
                case SupplyFolkKind.MandarinSquares: return arg >= 1 && arg <= 3;
                default: return arg == 0;
            }
        }

        /// <summary>Recipient receives only their own challenge; spectators have no challenge, points or result before publication.</summary>
        public SeatSnapshot SnapshotFor(int? authenticatedSeatId)
        {
            var publicSeats = new SeatView[seats.Length];
            for (int i = 0; i < seats.Length; i++)
                publicSeats[i] = new SeatView(seats[i].Id, seats[i].Status);

            Challenge? challenge = null;
            if (!Finished && authenticatedSeatId.HasValue && byId.TryGetValue(authenticatedSeatId.Value, out Seat seat) &&
                seat.Status == FolkSeatStatus.Playing)
            {
                if (Kind == SupplyFolkKind.BlindmansBuff)
                {
                    int gate = latestTime - StartAt < SupplyFolkRules.RevealTime
                        ? SupplyFolkRules.GoatGate(seat.Seed) : 0;
                    challenge = new Challenge(seat.Step, 0, gate, seat.LastSequence);
                }
                else challenge = new Challenge(seat.Step, seat.Seed, 0, seat.LastSequence);
            }

            return new SeatSnapshot(MiniId, Kind, StartAt, Deadline, publicSeats, challenge, GetResults());
        }

        public RankedSeat[] GetResults() => results == null ? Array.Empty<RankedSeat>() : (RankedSeat[])results.Clone();

        private int Score(Seat seat) => seat.BotScore >= 0 ? seat.BotScore : SupplyFolkRules.Score(Kind, seat.Step, seat.Points);

        private void PublishRanking()
        {
            var sorted = (Seat[])seats.Clone();
            Array.Sort(sorted, (a, b) =>
            {
                int rank = Score(b).CompareTo(Score(a));
                if (rank != 0) return rank;
                // A completed/partial attempt beats an absent seat at equal score.
                bool aTried = a.Status == FolkSeatStatus.Submitted || a.Step != 0;
                bool bTried = b.Status == FolkSeatStatus.Submitted || b.Step != 0;
                rank = bTried.CompareTo(aTried);
                return rank != 0 ? rank : a.Tie.CompareTo(b.Tie);
            });
            results = new RankedSeat[sorted.Length];
            for (int i = 0; i < sorted.Length; i++)
                results[i] = new RankedSeat(sorted[i].Id, i + 1, Score(sorted[i]), sorted[i].Status);
        }
    }
}
