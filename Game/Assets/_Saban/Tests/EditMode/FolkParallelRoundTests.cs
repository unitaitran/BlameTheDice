using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Saban.Core;

namespace Saban.Tests
{
    public sealed class FolkParallelRoundTests
    {
        private const int Mini = 14;
        private const double Start = 100;
        private static readonly int[] Ids = { 19, 3, 7, 0, 41, 66, 29, 15 };

        private static FolkParallelRound Round(SupplyFolkKind kind, int seats = 8, uint seed = 707)
            => new FolkParallelRound(Mini, kind, Ids.Take(seats).ToArray(), Start, seed);

        [TestCase(SupplyFolkKind.JumpRope)]
        [TestCase(SupplyFolkKind.TugOfWar)]
        [TestCase(SupplyFolkKind.MandarinSquares)]
        [TestCase(SupplyFolkKind.BlindmansBuff)]
        [TestCase(SupplyFolkKind.ThrowCon)]
        public void EightSimultaneousSeatsScoreAndAppearExactlyOnce(SupplyFolkKind kind)
        {
            var round = Round(kind);
            round.Advance(Start);
            var sequence = new int[8];
            var gates = Ids.Select(seat => round.SnapshotFor(seat).OwnChallenge.Value.GoatGate).ToArray();

            for (int tick = 0; !round.Finished && Start + tick * .02 < round.Deadline; tick++)
            {
                double elapsed = tick * .02;
                round.Advance(Start + elapsed);
                for (int i = 0; i < Ids.Length; i++)
                {
                    var own = round.SnapshotFor(Ids[i]).OwnChallenge;
                    if (!own.HasValue) continue; // Already submitted.
                    int arg = kind == SupplyFolkKind.BlindmansBuff
                        ? elapsed >= SupplyFolkRules.RevealTime + .04 ? gates[i] : -1
                        : SupplyFolkRules.BotInput(kind, own.Value.Seed, elapsed, own.Value.Step, .78 + i * .02);
                    if (arg >= 0) round.Submit(Ids[i], Mini, ++sequence[i], arg, Start + elapsed);
                }
                if (!round.Finished) Assert.That(round.GetResults(), Is.Empty);
            }

            if (!round.Finished) Assert.That(round.Advance(round.Deadline), Is.True);
            var results = round.GetResults();
            Assert.That(results.Select(r => r.SeatId), Is.EquivalentTo(Ids));
            Assert.That(results.Select(r => r.Rank), Is.EqualTo(Enumerable.Range(1, 8)));
            Assert.That(results.All(r => r.Status == FolkSeatStatus.Submitted && r.Score > 50000), Is.True);
            Assert.That(results.Select(r => r.Score), Is.Ordered.Descending);
            Assert.That(round.Advance(round.Deadline + 1), Is.False);
        }

        [TestCase(2)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        public void DeadlineClosesEverySeatAndTiesAreDeterministic(int seats)
        {
            var a = Round(SupplyFolkKind.JumpRope, seats);
            var b = new FolkParallelRound(Mini, a.Kind, Ids.Take(seats).Reverse().ToArray(), Start, 707);
            Assert.That(a.Advance(a.Deadline - .01), Is.False);
            Assert.That(a.GetResults(), Is.Empty);
            Assert.That(a.Advance(a.Deadline), Is.True);
            Assert.That(b.Advance(b.Deadline), Is.True);
            Assert.That(a.GetResults().Select(v => v.SeatId), Is.EqualTo(b.GetResults().Select(v => v.SeatId)));
            Assert.That(a.GetResults().All(v => v.Status == FolkSeatStatus.TimedOut && v.Score == 0), Is.True);

            var outcomes = new HashSet<int>();
            for (uint s = 1; s <= 16; s++)
            {
                var r = Round(a.Kind, seats, s);
                r.Advance(r.Deadline);
                outcomes.Add(r.GetResults()[0].SeatId);
            }
            Assert.That(outcomes.Count, Is.GreaterThan(1));
        }

        [Test]
        public void SnapshotOnlyDisclosesOwnGoatDuringRevealAndNoEarlyScore()
        {
            var round = Round(SupplyFolkKind.BlindmansBuff, 2);
            Assert.That(round.SnapshotFor(Ids[0]).OwnChallenge.HasValue, Is.False);
            round.Advance(Start);
            Assert.That(round.SnapshotFor(null).OwnChallenge.HasValue, Is.False);
            Assert.That(round.SnapshotFor(999).OwnChallenge.HasValue, Is.False);
            var reveal = round.SnapshotFor(Ids[0]).OwnChallenge.Value;
            Assert.That(reveal.GoatGate, Is.InRange(1, 3));
            Assert.That(reveal.Seed, Is.Zero);

            double now = Start + SupplyFolkRules.RevealTime + .02;
            round.Advance(now);
            Assert.That(round.SnapshotFor(Ids[0]).OwnChallenge.Value.GoatGate, Is.Zero);
            Assert.That(round.Submit(Ids[0], Mini, 1, reveal.GoatGate, now), Is.EqualTo(FolkInputResult.CompletedSeat));
            var other = round.SnapshotFor(Ids[1]);
            Assert.That(other.Seats[0].Status, Is.EqualTo(FolkSeatStatus.Submitted));
            Assert.That(other.Results, Is.Empty);
            Assert.That(other.OwnChallenge.Value.GoatGate, Is.Zero);
        }

        [Test]
        public void RejectsInvalidMovesAndKeepsValidPartialScoreOnTimeout()
        {
            var round = Round(SupplyFolkKind.JumpRope, 2);
            int id = Ids[0];
            Assert.That(round.Submit(id, Mini, 0, 0, Start - .01), Is.EqualTo(FolkInputResult.Rejected));
            round.Advance(Start);
            float seed = round.SnapshotFor(id).OwnChallenge.Value.Seed;
            double beat = Start + SupplyFolkRules.JumpBeatCenter(seed, 0);
            Assert.That(round.Submit(999, Mini, 0, 0, beat), Is.EqualTo(FolkInputResult.Rejected));
            Assert.That(round.Submit(id, Mini - 1, 0, 0, beat), Is.EqualTo(FolkInputResult.Rejected));
            Assert.That(round.Submit(id, Mini, 0, 2, beat), Is.EqualTo(FolkInputResult.Rejected));
            Assert.That(round.Submit(id, Mini, 0, 0, double.NaN), Is.EqualTo(FolkInputResult.Rejected));
            Assert.That(round.Submit(id, Mini, 4, 0, beat), Is.EqualTo(FolkInputResult.Accepted));
            Assert.That(round.Submit(id, Mini, 3, 0, beat + .9), Is.EqualTo(FolkInputResult.Rejected));
            Assert.That(round.Submit(id, Mini, 4, 0, beat + .9), Is.EqualTo(FolkInputResult.Rejected));
            Assert.That(round.Submit(id, Mini, 5, 0, beat - .01), Is.EqualTo(FolkInputResult.Rejected));
            Assert.That(round.Submit(id, Mini, 6, 0, round.Deadline), Is.EqualTo(FolkInputResult.Rejected));
            round.Advance(round.Deadline);
            var results = round.GetResults();
            Assert.That(results[0].SeatId, Is.EqualTo(id));
            Assert.That(results[0].Score, Is.EqualTo(25000));
            Assert.That(results[0].Status, Is.EqualTo(FolkSeatStatus.TimedOut));
            Assert.That(results[1].Score, Is.Zero);
            results[0] = default;
            Assert.That(round.GetResults()[0].SeatId, Is.EqualTo(id));
        }

        [Test]
        public void RejectsInvalidRosterConstruction()
        {
            var kind = SupplyFolkKind.ThrowCon;
            Assert.Throws<ArgumentOutOfRangeException>(() => new FolkParallelRound(Mini, kind, new[] { 0 }, Start, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FolkParallelRound(Mini, kind, Enumerable.Range(0, 9).ToArray(), Start, 1));
            Assert.Throws<ArgumentException>(() => new FolkParallelRound(Mini, kind, new[] { 0, 0 }, Start, 1));
            Assert.Throws<ArgumentException>(() => new FolkParallelRound(Mini, kind, new[] { 0, -1 }, Start, 1));
        }
    }
}
