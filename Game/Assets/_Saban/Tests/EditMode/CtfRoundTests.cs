using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Saban.Core;
using Saban.Ctf;
using UnityEngine;

namespace Saban.Tests
{
    public sealed class CtfRoundTests
    {
        private static readonly CtfRules Rules = CtfRules.Mvp;
        // Routes around the benches; flag 2 is at the centre and flags 1 and 3 sit 2.45 m either side.
        private static readonly Vector2 SouthLane = new Vector2(1.6f, -4.3f);
        private static readonly Vector2 BelowFlag3 = new Vector2(2.45f, -.7f);
        private static readonly Vector2 EastLane = new Vector2(5.4f, -1.3f);
        private static readonly Vector2 EastOfFlag3 = new Vector2(2.45f, -.85f);

        internal sealed class Table
        {
            public readonly CtfRound Round;
            public double Now = 100;

            public Table(params int[] slots)
            {
                var roster = new MatchRoster(slots.Select(slot => new PlayerSlotId(slot)), MatchRules.Mvp);
                Round = new CtfRound(new RoundId(1), roster, null, Now, Rules);
            }

            public CtfPlayerView Player(int slot) => Round.Snapshot(0).Players.Single(player => player.Slot == slot);
            public CtfFlagView Flag(int id) => Round.Snapshot(0).Flags.Single(flag => flag.Id == id);
            public int Score(int slot) => Player(slot).Score;

            public void Wait(double seconds)
            {
                Now += seconds;
                Round.Advance(Now);
            }

            /// <summary>Steers through waypoints with ordinary move requests, scaling the last step to land exactly.</summary>
            public void Walk(int slot, params Vector2[] points)
            {
                const float step = 1 / 30f;
                foreach (Vector2 point in points)
                {
                    for (int i = 0; i < 3000; i++)
                    {
                        Vector2 gap = point - Player(slot).Position;
                        if (gap.magnitude < .01f)
                            break;
                        float speed = Player(slot).CarriedFlag == 0 ? Rules.FreeSpeed : Rules.CarrierSpeed;
                        Assert.That(Round.Move(slot, gap / Mathf.Max(gap.magnitude, speed * step), Now), Is.True);
                        Wait(step);
                    }
                    Assert.That((point - Player(slot).Position).magnitude, Is.LessThan(.01f),
                        $"slot {slot} stuck before {point}");
                }
                Round.Move(slot, Vector2.zero, Now);
            }

            public void Face(int slot, Vector2 direction) =>
                Assert.That(Round.Move(slot, direction.normalized * 1e-4f, Now), Is.True);
        }

        [Test]
        public void DeliveryScoresOnceAndTheFlagReturnsToSpawnAfterTwoSeconds()
        {
            var table = new Table(1, 2);
            table.Walk(1, SouthLane, BelowFlag3);
            Assert.That(table.Round.Act(1, CtfAction.Pickup, table.Now), Is.True);
            Assert.That(table.Flag(3).State, Is.EqualTo(CtfFlagState.Carried));
            Assert.That(table.Flag(3).Carrier, Is.EqualTo(1));

            // Carrying blocks a second pickup and any tag.
            Assert.That(table.Round.Act(1, CtfAction.Pickup, table.Now), Is.False);
            Assert.That(table.Round.Act(1, CtfAction.Tag, table.Now), Is.False);

            table.Walk(1, SouthLane, CtfArena.Home(1) + new Vector2(0, 1.2f));
            Assert.That(table.Score(1), Is.Zero, "outside the home zone");
            // Delivery happens on crossing the 1.13 m edge; stop just inside so the respawn clock is known.
            table.Walk(1, CtfArena.Home(1) + new Vector2(0, 1.1f));
            Assert.That(table.Score(1), Is.EqualTo(1));
            Assert.That(table.Player(1).CarriedFlag, Is.Zero);
            Assert.That(table.Flag(3).State, Is.EqualTo(CtfFlagState.Respawning));
            Assert.That(table.Score(2), Is.Zero);

            table.Wait(Rules.RespawnDelay - .15);
            Assert.That(table.Flag(3).State, Is.EqualTo(CtfFlagState.Respawning));
            table.Wait(.2);
            Assert.That(table.Flag(3).State, Is.EqualTo(CtfFlagState.AtSpawn));
            Assert.That(table.Flag(3).Position, Is.EqualTo(CtfArena.Spawn(3)));
            Assert.That(table.Score(1), Is.EqualTo(1), "standing in the zone does not score again");
        }

        [Test]
        public void TagNeedsRangeFrontArcAndCooldown()
        {
            var table = CarrierAndChaser();
            table.Walk(1, new Vector2(2.45f, -2.2f));
            table.Face(1, Vector2.up);
            Assert.That(table.Round.Act(1, CtfAction.Tag, table.Now), Is.False, "1.35 m is out of range");

            table.Wait(Rules.TagCooldown + .05);
            table.Walk(1, new Vector2(2.45f, -1.9f));
            table.Face(1, Vector2.down);
            Assert.That(table.Round.Act(1, CtfAction.Tag, table.Now), Is.False, "carrier is behind");

            table.Wait(Rules.TagCooldown - .2);
            table.Face(1, Vector2.up);
            Assert.That(table.Round.Act(1, CtfAction.Tag, table.Now), Is.False, "a miss still starts the cooldown");
            table.Wait(.25);
            table.Face(1, new Vector2(.6f, 1));
            Assert.That(table.Round.Act(1, CtfAction.Tag, table.Now), Is.True, "31 degrees off centre is inside 90");
        }

        [Test]
        public void TagDropsTheFlagStunsAndOnlyDelaysTheFormerCarrier()
        {
            var table = TaggedTable();
            CtfFlagView dropped = table.Flag(3);
            Assert.That(dropped.State, Is.EqualTo(CtfFlagState.Dropped));
            Assert.That(dropped.Carrier, Is.Zero);
            Assert.That((dropped.Position - EastOfFlag3).magnitude, Is.LessThan(.01f));
            Assert.That(table.Player(2).CarriedFlag, Is.Zero);
            Assert.That(table.Player(2).Stunned, Is.True);
            Assert.That(table.Round.Move(2, Vector2.right, table.Now), Is.False);

            table.Wait(Rules.StunSeconds + .05);
            Assert.That(table.Player(2).Stunned, Is.False);
            Assert.That(table.Round.Act(2, CtfAction.Pickup, table.Now), Is.False, "former carrier within 1 s");
            table.Wait(Rules.RegrabDelay - Rules.StunSeconds);
            Assert.That(table.Round.Act(2, CtfAction.Pickup, table.Now), Is.True);

            var other = TaggedTable();
            Assert.That(other.Round.Act(1, CtfAction.Pickup, other.Now), Is.True, "the tagger may take it at once");
            Assert.That(other.Flag(3).Carrier, Is.EqualTo(1));
        }

        [Test]
        public void UntouchedDroppedFlagReturnsAfterTenSeconds()
        {
            var table = TaggedTable();
            table.Wait(Rules.DropTimeout - .1);
            Assert.That(table.Flag(3).State, Is.EqualTo(CtfFlagState.Dropped));
            table.Wait(.15);
            Assert.That(table.Flag(3).State, Is.EqualTo(CtfFlagState.AtSpawn));
            Assert.That(table.Flag(3).Position, Is.EqualTo(CtfArena.Spawn(3)));
        }

        [Test]
        public void SameTickPickupGoesToTheFirstValidRequest()
        {
            foreach (int first in new[] { 1, 2 })
            {
                var table = new Table(1, 2);
                table.Walk(1, SouthLane, BelowFlag3);
                table.Walk(2, EastLane + new Vector2(0, 2.6f), new Vector2(2.45f, .85f));
                int second = 3 - first;
                Assert.That(table.Round.Act(first, CtfAction.Pickup, table.Now), Is.True);
                Assert.That(table.Round.Act(second, CtfAction.Pickup, table.Now), Is.False);
                Assert.That(table.Flag(3).Carrier, Is.EqualTo(first));
                Assert.That(table.Player(second).CarriedFlag, Is.Zero);
            }
        }

        [Test]
        public void TimeoutWhileCarryingDoesNotScoreAndTheResultIsFinalOnce()
        {
            foreach (bool late in new[] { false, true })
            {
                var table = new Table(1, 2);
                table.Walk(1, SouthLane, BelowFlag3);
                Assert.That(table.Round.Act(1, CtfAction.Pickup, table.Now), Is.True);
                // 1.2 m from the zone centre: one or two simulation steps from the 1.13 m edge.
                table.Walk(1, SouthLane, CtfArena.Home(1) + new Vector2(0, 1.2f));
                double start = table.Round.EndsAt - (late ? .01 : .2);
                table.Wait(start - table.Now);
                Assert.That(table.Round.Move(1, Vector2.down, table.Now), Is.True);
                table.Wait(table.Round.EndsAt + .5 - table.Now);

                Assert.That(table.Round.Finished, Is.True);
                IReadOnlyDictionary<PlayerSlotId, int> result = table.Round.Result;
                Assert.That(result[new PlayerSlotId(1)], Is.EqualTo(late ? 0 : 1));
                Assert.That(table.Flag(3).State, Is.EqualTo(late ? CtfFlagState.Carried : CtfFlagState.Respawning));

                // Nothing after the end changes the result.
                Assert.That(table.Round.Move(1, Vector2.down, table.Now), Is.False);
                Assert.That(table.Round.Act(2, CtfAction.Pickup, table.Now), Is.False);
                table.Round.Disconnect(1, table.Now);
                table.Wait(30);
                Assert.That(table.Round.Result, Is.SameAs(result));
                Assert.That(result[new PlayerSlotId(1)], Is.EqualTo(late ? 0 : 1));
            }
        }

        [Test]
        public void RejoiningWithADroppedFlagKeepsPositionAndPreviouslyBankedScore()
        {
            var table = new Table(1, 2);
            table.Walk(1, SouthLane, BelowFlag3);
            Assert.That(table.Round.Act(1, CtfAction.Pickup, table.Now), Is.True);
            table.Walk(1, SouthLane, CtfArena.Home(1));
            Assert.That(table.Score(1), Is.EqualTo(1));
            table.Wait(2.1);
            table.Walk(1, SouthLane, BelowFlag3);
            Assert.That(table.Round.Act(1, CtfAction.Pickup, table.Now), Is.True);
            Vector2 position = table.Player(1).Position;
            Assert.That(table.Round.Move(1, Vector2.down, table.Now), Is.True);
            table.Round.Disconnect(1, table.Now);
            table.Wait(.25);
            table.Round.Reconnect(1, table.Now);
            Assert.That(table.Round.IsConnected(1), Is.True);
            Assert.That(table.Player(1).Position, Is.EqualTo(position));
            Assert.That(table.Player(1).CarriedFlag, Is.Zero);
            Assert.That(table.Flag(3).State, Is.EqualTo(CtfFlagState.Dropped));
            Assert.That(table.Flag(3).Carrier, Is.Zero);
            Assert.That(table.Score(1), Is.EqualTo(1), "rejoin must not add a second flag");
            table.Walk(1, position + Vector2.down * .35f);
        }

        [Test]
        public void EqualFlagCountsShareARank()
        {
            var table = new Table(1, 2, 3);
            table.Walk(1, SouthLane, new Vector2(1.4f, -2.2f), new Vector2(.6f, -.6f));
            Assert.That(table.Round.Act(1, CtfAction.Pickup, table.Now), Is.True);
            Assert.That(table.Flag(2).Carrier, Is.EqualTo(1));
            table.Walk(1, new Vector2(1.4f, -2.2f), SouthLane, CtfArena.Home(1));

            Vector2 north = new Vector2(5.4f, 1.3f);
            table.Walk(3, north, new Vector2(2.45f, .85f));
            Assert.That(table.Round.Act(3, CtfAction.Pickup, table.Now), Is.True);
            table.Walk(3, north, CtfArena.Home(3));

            Assert.That(new[] { table.Score(1), table.Score(2), table.Score(3) }, Is.EqualTo(new[] { 1, 0, 1 }));
            Assert.That(new[] { table.Player(1).Rank, table.Player(2).Rank, table.Player(3).Rank },
                Is.EqualTo(new[] { 1, 3, 1 }));
        }

        [Test]
        public void MoveInputIsBoundedAndNonFiniteInputIsRejected()
        {
            var table = new Table(1, 2);
            Vector2 start = table.Player(1).Position;
            Assert.That(table.Round.Move(1, new Vector2(float.NaN, 0), table.Now), Is.False);
            Assert.That(table.Round.Move(1, new Vector2(1e30f, 1e30f), table.Now), Is.True);
            table.Wait(.2);
            float travelled = (table.Player(1).Position - start).magnitude;
            Assert.That(travelled, Is.LessThanOrEqualTo(Rules.FreeSpeed * .2f + 1e-3f));
            Assert.That(travelled, Is.GreaterThan(Rules.FreeSpeed * .2f * .9f));

            // Input expires, so a client that stops sending cannot keep moving.
            table.Wait(5);
            Assert.That((table.Player(1).Position - start).magnitude,
                Is.LessThanOrEqualTo(Rules.FreeSpeed * (float)CtfRound.InputLifetime + 1e-3f));
        }

        [TestCase(30f, 2f)]
        [TestCase(-40f, -20f)]
        [TestCase(-4f, 0f)]
        [TestCase(.1f, 3.3f)]
        public void DropPointsOutsideTheArenaOrInsideCoverAreMovedToTheNearestLegalSpot(float x, float y)
        {
            Vector2 drop = CtfArena.ValidDrop(new Vector2(x, y), 2);
            Assert.That(CtfArena.IsWalkable(drop, 0), Is.True, drop.ToString());
            Assert.That(Mathf.Abs(drop.x), Is.LessThanOrEqualTo(CtfArena.HalfWidth));
            Assert.That(Mathf.Abs(drop.y), Is.LessThanOrEqualTo(CtfArena.HalfDepth));
            Assert.That(CtfArena.ValidDrop(new Vector2(float.NaN, y), 2), Is.EqualTo(CtfArena.Spawn(2)));
        }

        [TestCase(1)]
        [TestCase(7)]
        [TestCase(2026)]
        public void FlagsNeverHaveTwoOwnersOrVanishUnderRandomPlay(int seed)
        {
            var random = new System.Random(seed);
            var table = new Table(1, 2, 3, 4, 5, 6);
            int pickups = 0, deliveries = 0, tags = 0;
            table.Round.PickedUp += (flag, slot) => pickups++;
            table.Round.Delivered += (flag, slot) => deliveries++;
            table.Round.Tagged += (tagger, carrier, flag) => tags++;

            for (int tick = 0; table.Now < table.Round.EndsAt + 1; tick++)
            {
                CtfSnapshot state = table.Round.Snapshot(0);
                foreach (CtfPlayerView player in state.Players)
                {
                    Vector2 target = player.CarriedFlag != 0
                        ? CtfArena.Home(player.Slot)
                        : random.NextDouble() < .5
                            ? state.Flags.OrderBy(f => (f.Position - player.Position).sqrMagnitude).First().Position
                            : state.Players.Where(p => p.CarriedFlag != 0).Select(p => p.Position).DefaultIfEmpty(Vector2.zero).First();
                    var noise = new Vector2((float)random.NextDouble() - .5f, (float)random.NextDouble() - .5f);
                    table.Round.Move(player.Slot, (target - player.Position).normalized + noise, table.Now);
                    if (random.NextDouble() < .3)
                        table.Round.Act(player.Slot, CtfAction.Pickup, table.Now);
                    if (random.NextDouble() < .3)
                        table.Round.Act(player.Slot, CtfAction.Tag, table.Now);
                }
                if (tick == 400)
                    table.Round.Disconnect(6, table.Now);
                table.Wait(.05);
                AssertConsistent(table.Round.Snapshot(0), deliveries);
            }

            Assert.That(table.Round.Finished, Is.True);
            Assert.That(table.Round.Result.Values.Sum(), Is.EqualTo(deliveries));
            Assert.That(pickups, Is.GreaterThan(0));
            Assert.That(deliveries, Is.GreaterThan(0));
            Assert.That(tags, Is.GreaterThan(0));
        }

        private static void AssertConsistent(CtfSnapshot state, int deliveries)
        {
            Assert.That(state.Flags.Select(flag => flag.Id), Is.EqualTo(new[] { 1, 2, 3 }));
            foreach (CtfFlagView flag in state.Flags)
            {
                bool carried = flag.State == CtfFlagState.Carried;
                Assert.That(flag.Carrier != 0, Is.EqualTo(carried), $"flag {flag.Id} {flag.State}");
                if (carried)
                    Assert.That(state.Players.Single(p => p.Slot == flag.Carrier).CarriedFlag, Is.EqualTo(flag.Id));
                else
                    Assert.That(CtfArena.IsWalkable(flag.Position, 0), Is.True, $"flag {flag.Id} at {flag.Position}");
            }
            foreach (CtfPlayerView player in state.Players)
            {
                Assert.That(CtfArena.IsWalkable(player.Position, CtfArena.PlayerRadius), Is.True);
                if (player.CarriedFlag != 0)
                    Assert.That(state.Flags.Single(f => f.Id == player.CarriedFlag).Carrier, Is.EqualTo(player.Slot));
                if (!player.Connected)
                    Assert.That(player.CarriedFlag, Is.Zero);
            }
            Assert.That(state.Players.Sum(player => player.Score), Is.EqualTo(deliveries));
        }

        private static Table CarrierAndChaser()
        {
            var table = new Table(1, 2);
            table.Walk(2, EastLane, EastOfFlag3);
            Assert.That(table.Round.Act(2, CtfAction.Pickup, table.Now), Is.True);
            table.Walk(1, SouthLane);
            return table;
        }

        private static Table TaggedTable()
        {
            var table = CarrierAndChaser();
            table.Walk(1, new Vector2(2.45f, -1.9f));
            table.Face(1, Vector2.up);
            Assert.That(table.Round.Act(1, CtfAction.Tag, table.Now), Is.True);
            return table;
        }
    }
}
