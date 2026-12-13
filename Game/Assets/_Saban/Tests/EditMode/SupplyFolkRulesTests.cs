using NUnit.Framework;
using Saban.Core;

namespace Saban.Tests
{
    public sealed class SupplyFolkRulesTests
    {
        private const float Seed = .507f;

        [Test]
        public void RotationUsesAllFiveFolkGames()
        {
            var seen = new System.Collections.Generic.HashSet<SupplyFolkKind>();
            for (int round = 1; round <= 5; round++) seen.Add(SupplyFolkRules.ForRound(round));
            Assert.That(seen.Count, Is.EqualTo(5));
            Assert.That(SupplyFolkRules.ForRound(6), Is.EqualTo(SupplyFolkRules.ForRound(1)));
        }

        [Test]
        public void RopeCountsOneJumpPerBeatAndRewardsPreciseJumps()
        {
            int step = 0, points = 0;
            var kind = SupplyFolkKind.JumpRope;
            Assert.That(SupplyFolkRules.Step(kind, Seed, -.1, 0, ref step, ref points), Is.EqualTo(SupplyFolkResult.Ignored));
            for (int i = 0; i < SupplyFolkRules.JumpBeatCount; i++)
            {
                double time = SupplyFolkRules.JumpBeatCenter(Seed, i);
                var outcome = SupplyFolkRules.Step(kind, Seed, time, 0, ref step, ref points);
                Assert.That(outcome, Is.EqualTo(i == 3 ? SupplyFolkResult.Finished : SupplyFolkResult.Continue));
                Assert.That(SupplyFolkRules.Step(kind, Seed, time + .05, 0, ref step, ref points), Is.EqualTo(SupplyFolkResult.Ignored));
            }
            Assert.That(SupplyFolkRules.Score(kind, step, points), Is.EqualTo(100000));
        }

        [Test]
        public void TugRejectsWrongSideAndRapidInput()
        {
            int step = 0, points = 0;
            var kind = SupplyFolkKind.TugOfWar;
            Assert.That(SupplyFolkRules.Step(kind, Seed, .8, 2, ref step, ref points), Is.EqualTo(SupplyFolkResult.Ignored));
            Assert.That(SupplyFolkRules.Step(kind, Seed, .8, 1, ref step, ref points), Is.EqualTo(SupplyFolkResult.Continue));
            Assert.That(SupplyFolkRules.Step(kind, Seed, .81, 2, ref step, ref points), Is.EqualTo(SupplyFolkResult.Ignored));
            Assert.That(SupplyFolkRules.Step(kind, Seed, 1.08, 2, ref step, ref points), Is.EqualTo(SupplyFolkResult.Continue));
            Assert.That(SupplyFolkRules.Score(kind, step, points), Is.GreaterThan(24000));
        }

        [Test]
        public void SowingRewardsTheBestPitRatherThanTheFastestClick()
        {
            var kind = SupplyFolkKind.MandarinSquares;
            int best = 1, worst = 1;
            for (int i = 2; i <= 3; i++)
            {
                if (SupplyFolkRules.PitYield(Seed, i) > SupplyFolkRules.PitYield(Seed, best)) best = i;
                if (SupplyFolkRules.PitYield(Seed, i) < SupplyFolkRules.PitYield(Seed, worst)) worst = i;
            }
            Assert.That(best, Is.Not.EqualTo(worst));
            int step = 0, points = 0;
            Assert.That(SupplyFolkRules.Step(kind, Seed, .3, 4, ref step, ref points), Is.EqualTo(SupplyFolkResult.Ignored));
            Assert.That(SupplyFolkRules.Step(kind, Seed, .3, worst, ref step, ref points), Is.EqualTo(SupplyFolkResult.Finished));
            int lowerScore = SupplyFolkRules.Score(kind, step, points);
            step = points = 0;
            SupplyFolkRules.Step(kind, Seed, 4, best, ref step, ref points);
            Assert.That(SupplyFolkRules.Score(kind, step, points), Is.GreaterThan(lowerScore));
        }

        [Test]
        public void MandarinSowingWrapsForEverySeedAndPit()
        {
            for (int key = 0; key <= ushort.MaxValue; key++)
            {
                var seed = key / (float)ushort.MaxValue;
                for (int pit = 1; pit <= 3; pit++)
                {
                    int yield = SupplyFolkRules.PitYield(seed, pit);
                    if (yield < 1 || yield > 8) Assert.Fail($"Seed {key}, choice {pit}, yield {yield}");
                }
            }
        }

        [Test]
        public void GoatGateCannotBeChosenWhileItIsVisible()
        {
            int step = 0, points = 0;
            var kind = SupplyFolkKind.BlindmansBuff;
            int choice = SupplyFolkRules.GoatGate(Seed);
            Assert.That(SupplyFolkRules.Step(kind, Seed, 1, choice, ref step, ref points), Is.EqualTo(SupplyFolkResult.Ignored));
            Assert.That(SupplyFolkRules.Step(kind, Seed, 1.50, choice, ref step, ref points), Is.EqualTo(SupplyFolkResult.Finished));
            Assert.That(SupplyFolkRules.Score(kind, step, points), Is.GreaterThan(98000));
        }

        [Test]
        public void ThrowNeedsTwoTimedPressesForFullPoints()
        {
            int step = 0, points = 0;
            var kind = SupplyFolkKind.ThrowCon;
            double aim = SupplyFolkRules.ThrowAimTarget(Seed) * SupplyFolkRules.ThrowAimTime;
            double power = SupplyFolkRules.ThrowAimTime + SupplyFolkRules.ThrowPowerTarget(Seed) * SupplyFolkRules.ThrowPowerTime;
            Assert.That(SupplyFolkRules.Step(kind, Seed, aim, 0, ref step, ref points), Is.EqualTo(SupplyFolkResult.Continue));
            Assert.That(SupplyFolkRules.Step(kind, Seed, aim + .03, 0, ref step, ref points), Is.EqualTo(SupplyFolkResult.Ignored));
            Assert.That(SupplyFolkRules.Score(kind, step, points), Is.EqualTo(50000));
            Assert.That(SupplyFolkRules.Step(kind, Seed, power, 0, ref step, ref points), Is.EqualTo(SupplyFolkResult.Finished));
            Assert.That(SupplyFolkRules.Score(kind, step, points), Is.EqualTo(100000));
        }

        [TestCase(SupplyFolkKind.JumpRope)]
        [TestCase(SupplyFolkKind.TugOfWar)]
        [TestCase(SupplyFolkKind.MandarinSquares)]
        [TestCase(SupplyFolkKind.BlindmansBuff)]
        [TestCase(SupplyFolkKind.ThrowCon)]
        public void BotCanScoreInEveryMode(SupplyFolkKind kind)
        {
            int first = SupplyFolkRules.BotScore(kind, Seed, .8);
            int repeated = SupplyFolkRules.BotScore(kind, Seed, .8);
            Assert.That(first, Is.InRange(50000, 100000));
            Assert.That(repeated, Is.EqualTo(first));
        }
    }
}
