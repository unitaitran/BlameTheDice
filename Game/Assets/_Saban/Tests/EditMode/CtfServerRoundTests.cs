using NUnit.Framework;
using Saban.Ctf;
using UnityEngine;
using Table = Saban.Tests.CtfRoundTests.Table;

namespace Saban.Tests
{
    /// <summary>The server gate in front of the CTF rules: ownership, duplicates, rate and deadline (step 06).</summary>
    public sealed class CtfServerRoundTests
    {
        private static readonly Vector2 EastLane = new Vector2(5.4f, -1.3f), WestLane = new Vector2(5.4f, 1.3f);
        private static readonly Vector2 SouthOfFlag3 = new Vector2(2.45f, -.95f), NorthOfFlag3 = new Vector2(2.45f, .95f);

        [Test]
        public void TwoClientsAskingForOneFlagAtTheSameServerTimeHaveExactlyOneWinner()
        {
            var table = new Table(1, 2, 3);
            var gate = new CtfServerRound(table.Round);
            table.Walk(2, EastLane, SouthOfFlag3);
            table.Walk(3, WestLane, NorthOfFlag3);

            // Both requests are handled on the same tick, in arrival order; the loser gets no other flag either.
            Assert.That(gate.Act(3, 3, CtfAction.Pickup, 31, table.Now), Is.EqualTo(CtfCommandResult.Accepted));
            Assert.That(gate.Act(2, 2, CtfAction.Pickup, 21, table.Now), Is.EqualTo(CtfCommandResult.Refused));
            Assert.That(table.Flag(3).Carrier, Is.EqualTo(3));
            Assert.That(table.Player(2).CarriedFlag, Is.Zero);
        }

        [Test]
        public void AReplayedRequestIdIsIgnoredEvenWhenItWouldNowSucceed()
        {
            var table = new Table(1, 2);
            var gate = new CtfServerRound(table.Round);
            Assert.That(gate.Act(2, 2, CtfAction.Pickup, 7, table.Now), Is.EqualTo(CtfCommandResult.Refused), "out of range");
            table.Walk(2, EastLane, SouthOfFlag3);

            Assert.That(gate.Act(2, 2, CtfAction.Pickup, 7, table.Now), Is.EqualTo(CtfCommandResult.Replay));
            Assert.That(gate.Act(2, 2, CtfAction.Pickup, 0, table.Now), Is.EqualTo(CtfCommandResult.Replay), "id 0 is never valid");
            Assert.That(table.Flag(3).State, Is.EqualTo(CtfFlagState.AtSpawn));
            Assert.That(gate.Act(2, 2, CtfAction.Pickup, 8, table.Now), Is.EqualTo(CtfCommandResult.Accepted));
            Assert.That(gate.Act(2, 2, CtfAction.Pickup, 8, table.Now), Is.EqualTo(CtfCommandResult.Replay));
            Assert.That(table.Flag(3).Carrier, Is.EqualTo(2));
        }

        [Test]
        public void ARequestForAnotherAvatarOrFromAnAbsentSlotChangesNothing()
        {
            var table = new Table(1, 2);
            var gate = new CtfServerRound(table.Round);
            table.Walk(2, EastLane, SouthOfFlag3);

            Assert.That(gate.Act(1, 2, CtfAction.Pickup, 1, table.Now), Is.EqualTo(CtfCommandResult.WrongOwner));
            Assert.That(gate.Act(4, 4, CtfAction.Pickup, 2, table.Now), Is.EqualTo(CtfCommandResult.WrongOwner), "not on roster");
            Assert.That(gate.Move(4, Vector2.right, 1, table.Now), Is.EqualTo(CtfCommandResult.WrongOwner));
            Assert.That(table.Flag(3).State, Is.EqualTo(CtfFlagState.AtSpawn));

            table.Round.Disconnect(2, table.Now);
            Assert.That(gate.Act(2, 2, CtfAction.Pickup, 3, table.Now), Is.EqualTo(CtfCommandResult.WrongOwner));
            Assert.That(gate.Move(2, Vector2.left, 1, table.Now), Is.EqualTo(CtfCommandResult.WrongOwner));
            Assert.That(table.Flag(3).State, Is.EqualTo(CtfFlagState.AtSpawn));
        }

        [Test]
        public void ACarrierWalkingHomeAfterTheDeadlineIsRefusedAndScoresNothing()
        {
            var table = new Table(1, 2);
            var gate = new CtfServerRound(table.Round);
            table.Walk(2, EastLane, SouthOfFlag3);
            Assert.That(gate.Act(2, 2, CtfAction.Pickup, 1, table.Now), Is.EqualTo(CtfCommandResult.Accepted));
            // Stop just outside the home zone, then let the clock run out.
            Vector2 home = CtfArena.Home(2);
            table.Walk(2, EastLane, home + (EastLane - home).normalized * (CtfArena.HomeRadius + .3f));
            table.Wait(table.Round.EndsAt - table.Now);

            Assert.That(gate.Move(2, (home - table.Player(2).Position).normalized, 100, table.Now),
                Is.EqualTo(CtfCommandResult.Late));
            Assert.That(gate.Act(2, 2, CtfAction.Tag, 2, table.Now), Is.EqualTo(CtfCommandResult.Late));
            table.Wait(1);
            Assert.That(table.Round.Finished, Is.True);
            Assert.That(table.Round.Result[new Saban.Core.PlayerSlotId(2)], Is.Zero);
        }

        [Test]
        public void MovesMustAdvanceTheirSequenceAndBothChannelsAreRateLimited()
        {
            var table = new Table(1, 2);
            var gate = new CtfServerRound(table.Round);
            Assert.That(gate.Move(2, Vector2.up, 5, table.Now), Is.EqualTo(CtfCommandResult.Accepted));
            Assert.That(gate.Move(2, Vector2.down, 5, table.Now), Is.EqualTo(CtfCommandResult.Stale));
            Assert.That(gate.Move(2, Vector2.down, 4, table.Now), Is.EqualTo(CtfCommandResult.Stale));

            uint sequence = 5;
            int moved = 1;
            while (gate.Move(2, Vector2.up, ++sequence, table.Now) == CtfCommandResult.Accepted)
                moved++;
            Assert.That(moved, Is.EqualTo((int)CtfServerRound.MoveBurst));

            int acted = 0;
            ulong id = 100;
            while (gate.Act(2, 2, CtfAction.Tag, ++id, table.Now) != CtfCommandResult.RateLimited)
                acted++;
            Assert.That(acted, Is.EqualTo((int)CtfServerRound.ActionBurst));

            // Tokens refill with server time: half a second brings back four actions.
            table.Wait(.5);
            Assert.That(gate.Act(2, 2, CtfAction.Tag, ++id, table.Now), Is.Not.EqualTo(CtfCommandResult.RateLimited));
            Assert.That(gate.Move(2, Vector2.up, ++sequence, table.Now), Is.EqualTo(CtfCommandResult.Accepted));
        }
    }
}
