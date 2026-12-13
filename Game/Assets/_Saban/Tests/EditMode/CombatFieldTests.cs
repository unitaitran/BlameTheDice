using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Saban.Combat;
using Saban.Core;
using UnityEngine;

namespace Saban.Tests
{
    public sealed class CombatFieldTests
    {
        private static readonly CombatRules Rules = CombatRules.Mvp;
        private static readonly PlayerSlotId One = new PlayerSlotId(1), Two = new PlayerSlotId(2), Three = new PlayerSlotId(3);

        /// <summary>A small open test field: base 1 at (8,10), base 2 at (20,10), base 3 at (14,21).</summary>
        private static CombatMap Field(params MapRect[] obstacles) => Field(obstacles, Array.Empty<CoverArea>());

        private static CombatMap Field(MapRect[] obstacles, CoverArea[] covers) => new CombatMap(new Vector2(40, 24),
            obstacles, covers,
            new[] { new Vector2(14, 4), new Vector2(14, 10), new Vector2(30, 20) },
            new[] { new Vector2(8, 10), new Vector2(20, 10), new Vector2(14, 21), new Vector2(2, 2),
                new Vector2(38, 2), new Vector2(38, 22) },
            Rules.SquadRadius);

        private static readonly MapRect Wall = new MapRect(13.6f, 12.5f, 14.4f, 15.5f);

        /// <summary>Match, round 1 draft with the listed purchases, and a field ready for Planning.</summary>
        private sealed class Skirmish
        {
            public readonly Recruitment Army;
            public readonly ScoreLedger Ledger;
            public readonly CombatField Field;
            private readonly MatchRoster roster;

            public Skirmish(CombatMap map, int players, params (int slot, UnitKind kind)[] buys)
            {
                roster = new MatchRoster(Enumerable.Range(1, players).Select(i => new PlayerSlotId(i)), MatchRules.Mvp);
                var match = new MatchId(new Guid("6b7c3f1e-5a1d-4a7a-9f63-2f1c0e8d7a51"));
                Army = new Recruitment(match, roster, MatchRules.Mvp, UnitCatalog.Mvp, 11);
                Ledger = new ScoreLedger(match, roster, MatchRules.Mvp, UnitCatalog.Mvp);
                Draft(1, buys);
                Field = new CombatField(map, Rules, Army, Ledger, roster);
            }

            private void Draft(int round, (int slot, UnitKind kind)[] buys)
            {
                var id = new RoundId(round);
                Assert.That(Army.BeginDraft(MatchPhase.Draft, id, roster.Slots.ToDictionary(s => s, s => 0)), Is.True);
                var wanted = buys.ToList();
                for (int turn = 0; turn < Army.Plan.Turns.Count; turn++)
                {
                    PlayerSlotId player = Army.Plan.Turns[turn];
                    int index = wanted.FindIndex(buy => buy.slot == player.Value);
                    UnitId? unit = null;
                    if (index >= 0)
                    {
                        unit = Army.NextAvailable(wanted[index].kind);
                        wanted.RemoveAt(index);
                    }
                    Assert.That(Army.Choose(MatchPhase.Draft, id, player, turn, Guid.NewGuid(), unit),
                        Is.EqualTo(DraftActionResult.Applied));
                }
                Assert.That(wanted, Is.Empty, "every purchase fits the snake order");
                Army.RestoreBaseInfantry(MatchPhase.Planning, id);
            }

            public CombatSquad Place(int slot, UnitKind kind, float x, float y, int nth = 0)
            {
                UnitId id = Army.Units.Values.Where(u => u.Owner.Equals(new PlayerSlotId(slot)) && u.Kind == kind)
                    .OrderBy(u => u.Id.Value).ElementAt(nth).Id;
                Assert.That(Field.Deploy(new PlayerSlotId(slot), id, new Vector2(x, y)), Is.True, $"deploy {kind} at {x},{y}");
                return Field.Squad(id);
            }

            /// <summary>Ends the current Battle and runs an all-pass Draft for the next round.</summary>
            public void NextRound()
            {
                if (Field.Running)
                    Field.EndBattle();
                Field.SettleResults();
                Draft(Army.DraftRound.Value.Value + 1, Array.Empty<(int, UnitKind)>());
            }

            public void Run(double seconds) => Field.Advance(seconds);

            public int Merit(PlayerSlotId player) => Ledger.MeritMilli[player];
        }

        [Test]
        public void ResultsLandsOnlyScheduledHitsAtTheirClockTimeAndCancelsLateShellsOnce()
        {
            var game = new Skirmish(Field(), 2, (1, UnitKind.Mortar));
            var mortar = game.Place(1, UnitKind.Mortar, 8, 10);
            var victim = game.Place(2, UnitKind.Infantry, 20, 10);
            game.Field.BeginBattle();
            game.Run(.1);
            var pending = (List<Shell>)typeof(CombatField).GetField("shells", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(game.Field);
            foreach(double delay in new[] {.5,1.5,2.1})
                pending.Add((Shell)Activator.CreateInstance(typeof(Shell), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                    null, new object[] {mortar.Id, One, mortar.Position, victim.Position, game.Field.Time, game.Field.Time+delay}, null));
            game.Field.BeginResults();
            Assert.That(victim.Health, Is.EqualTo(100));
            game.Field.AdvanceResults(.49);
            Assert.That(victim.Health, Is.EqualTo(100));
            game.Field.AdvanceResults(.5);
            Assert.That(victim.Health, Is.EqualTo(65));
            game.Field.AdvanceResults(1.5);
            Assert.That(victim.Health, Is.EqualTo(30));
            game.Field.AdvanceResults(2);
            game.Field.AdvanceResults(200);
            game.Field.EndBattle();
            Assert.That(victim.Health, Is.EqualTo(30));
            Assert.That(game.Field.Shells, Is.Empty);
            Assert.That(game.Field.Events.Count(e=>e.Kind==CombatEventKind.ShellLanded), Is.EqualTo(2));
            Assert.That(game.Field.Events.Count(e=>e.Kind==CombatEventKind.ShellCancelled), Is.EqualTo(1));
        }

        [Test]
        public void ResultsClockFreezesOrdersAndPreservesSuppressionAcrossRounds()
        {
            var game = new Skirmish(Field(), 2);
            var unit = game.Place(1, UnitKind.Infantry, 8, 10);
            game.Field.BeginBattle();
            game.Field.ApplyEnvironmentDamage(unit.Id, 10, "test");
            float suppression = unit.Suppression;
            var close = typeof(CombatField).GetMethod("BeginResults");
            var advance = typeof(CombatField).GetMethod("AdvanceResults");
            Assert.That(close, Is.Not.Null, "Results needs clock-driven settlement, not instant future hits");
            close.Invoke(game.Field, null);
            Assert.That(game.Field.Running, Is.False);
            Assert.That(game.Field.Order(One, unit.Id, SquadOrder.Hold, Vector2.zero), Is.EqualTo(OrderResult.Closed));
            advance.Invoke(game.Field, new object[] { 2d });
            game.NextRound();
            game.Field.BeginBattle();
            Assert.That(unit.Health, Is.EqualTo(90));
            Assert.That(unit.Suppression, Is.EqualTo(suppression), "morale is persistent match state");
        }

        [Test]
        public void PendingSquadsCanOnlyDeployOnceInsideAFreePartOfTheirOwnBase()
        {
            var game = new Skirmish(Field(), 2);
            UnitId[] pending = game.Army.Units.Values.Where(u => u.Owner.Equals(One)).Select(u => u.Id).ToArray();
            Vector2 home = game.Field.BaseOf(One).Position;
            Assert.That(game.Field.PlaceReserve(Two, pending[0], home), Is.EqualTo(OrderResult.NotOwner));
            Assert.That(game.Field.PlaceReserve(One, pending[0], new Vector2(-1, -1)), Is.EqualTo(OrderResult.InvalidPlacement));
            Assert.That(game.Field.PlaceReserve(One, pending[0], home), Is.EqualTo(OrderResult.Accepted));
            Assert.That(game.Field.PlaceReserve(One, pending[1], home), Is.EqualTo(OrderResult.InvalidPlacement));
            Assert.That(game.Field.PlaceReserve(One, pending[0], home + Vector2.up * 2), Is.EqualTo(OrderResult.NotActive));
            Assert.That(game.Field.DeployPending(One), Is.EqualTo(pending.Length - 1));
            game.Field.BeginBattle();
            Assert.That(game.Field.PlaceReserve(One, pending[1], home), Is.EqualTo(OrderResult.Closed));
            Assert.That(game.Field.Squad(pending[0]).Position, Is.EqualTo(home));
        }

        [Test]
        public void PlacementRejectsOffCentreWallOverlapAndAutoRestorationUsesTheSameClearance()
        {
            var game = new Skirmish(DienBienLayout.Create(Rules.SquadRadius), 2);
            UnitId id = game.Army.Units.Values.First(u => u.Owner.Equals(One)).Id;
            Vector2 overlapping = new Vector2(13.49f, 9);
            Assert.That(game.Field.PlaceReserve(One, id, overlapping), Is.EqualTo(OrderResult.InvalidPlacement));
            Assert.That(game.Field.Deploy(One, id, overlapping), Is.False);
            Assert.That(game.Army.Units[id].State, Is.EqualTo(UnitState.PendingDeployment));
            Assert.That(game.Field.PlaceReserve(One, id, new Vector2(13.39f, 9)), Is.EqualTo(OrderResult.Accepted));
            game.Field.BeginBattle();
            game.Field.ApplyEnvironmentDamage(id, 200, "fixture");
            game.NextRound();
            Assert.That(game.Field.PlaceReserve(One, id, overlapping), Is.EqualTo(OrderResult.InvalidPlacement));
            game.Field.DeployPending(One);
            foreach (CombatSquad s in game.Field.Squads)
            {
                Assert.That(s.Position.x, Is.InRange(Rules.SquadRadius, game.Field.Map.Size.x - Rules.SquadRadius));
                Assert.That(s.Position.y, Is.InRange(Rules.SquadRadius, game.Field.Map.Size.y - Rules.SquadRadius));
                Assert.That(game.Field.Map.Obstacles.Any(o => o.Contains(s.Position, Rules.SquadRadius)), Is.False);
            }
        }

        [Test]
        public void WalkabilityChecksActualBoundsAndClosedRepairRoadNotOnlyCellCentres()
        {
            CombatMap map = DienBienLayout.Create(Rules.SquadRadius);
            Assert.That(map.IsWalkable(new Vector2(.51f, 7)), Is.False);
            Assert.That(map.IsWalkable(new Vector2(55.49f, 7)), Is.False);
            Assert.That(map.IsWalkable(new Vector2(26.11f, 10)), Is.False, "closed bridge clearance reaches west approach");
            Assert.That(map.IsWalkable(new Vector2(float.NaN, 10)), Is.False);
            typeof(CombatMap).GetMethod("OpenRoad", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(map, null);
            Assert.That(map.IsWalkable(new Vector2(26.11f, 10)), Is.True);
            Assert.That(map.TryFindPath(DienBienLayout.WestRepair, DienBienLayout.EastRepair, new List<Vector2>()), Is.True);
        }

        [Test]
        public void DirectDeploymentCannotBypassCollisionValidation()
        {
            var game = new Skirmish(Field(), 2);
            UnitId[] ids = game.Army.Units.Values.Where(u => u.Owner.Equals(One)).Select(u => u.Id).ToArray();
            Vector2 home = game.Field.BaseOf(One).Position;
            Assert.That(game.Field.Deploy(One, ids[0], home), Is.True);
            Assert.That(game.Field.Deploy(One, ids[1], home), Is.False,
                "initial/base-restored deployment must use the same clearance as manual placement");
            Assert.That(game.Army.Units[ids[1]].State, Is.EqualTo(UnitState.PendingDeployment));
        }

        [Test]
        public void AutoPlacementCarriesBlockedReservesForwardWithoutLosingIdentityOrTickets()
        {
            // Every base/goal is valid, but the tiny ground has no clearance for any auto-placement candidate.
            Vector2 centre = Vector2.one;
            var map = new CombatMap(Vector2.one * 2, Array.Empty<MapRect>(), Array.Empty<CoverArea>(),
                Enumerable.Repeat(centre, 3), Enumerable.Repeat(centre, 6), Rules.SquadRadius);
            var game = new Skirmish(map, 2, (1, UnitKind.Infantry));
            UnitId occupied = game.Army.Units.Values.First(u => u.Owner.Equals(One)).Id;
            Assert.That(game.Field.Deploy(One, occupied, centre), Is.True);
            UnitId[] ids = game.Army.Units.Values.Where(u => u.Owner.Equals(One)).Select(u => u.Id).ToArray();
            int tickets = game.Army.Tickets[One];
            Assert.That(game.Field.DeployPending(One), Is.Zero);
            game.NextRound();
            Assert.That(game.Field.DeployPending(One), Is.Zero);
            Assert.That(game.Army.Units.Values.Where(u => u.Owner.Equals(One)).Select(u => u.Id), Is.EquivalentTo(ids));
            Assert.That(ids.Where(id => !id.Equals(occupied)).All(id => game.Army.Units[id].State == UnitState.PendingDeployment), Is.True);
            Assert.That(game.Army.Tickets[One], Is.GreaterThanOrEqualTo(tickets));
            Assert.That(game.Field.Squads.Single().Id, Is.EqualTo(occupied));
        }

        [Test]
        public void NewPlanningNeverTeleportsAFrontlineSquadAndRestoresBaseInfantryOnce()
        {
            var game = new Skirmish(Field(), 2);
            CombatSquad alive = game.Place(1, UnitKind.Infantry, 8, 10);
            CombatSquad lost = game.Place(1, UnitKind.Infantry, 8, 12, 1);
            game.Field.BeginBattle();
            game.Field.Order(One, alive.Id, SquadOrder.Move, new Vector2(35, 20));
            game.Field.ApplyEnvironmentDamage(lost.Id, 200, "fixture");
            game.Run(15);
            Vector2 frontline = alive.Position;
            game.NextRound();
            Assert.That(game.Army.Units[lost.Id].State, Is.EqualTo(UnitState.PendingDeployment));
            Assert.That(game.Field.PlaceReserve(One, alive.Id, new Vector2(8, 10)), Is.EqualTo(OrderResult.NotActive));
            game.Field.DeployPending(One);
            game.Field.DeployPending(One);
            Assert.That(alive.Position, Is.EqualTo(frontline));
            Assert.That(game.Field.Squads.Count(s => s.Id.Equals(lost.Id)), Is.EqualTo(1));
            Assert.That(game.Field.Squad(lost.Id).Health, Is.EqualTo(100));
        }

        [Test]
        public void AttackRejectsVisibleButUnreachableTargets()
        {
            // Sight fits through a narrow slit, but a squad's clearance does not.
            var map = new CombatMap(new Vector2(40, 24),
                new[] { new MapRect(13.6f, 0, 14.4f, 9.7f), new MapRect(13.6f, 10.3f, 14.4f, 24) },
                Array.Empty<CoverArea>(), new[] { new Vector2(5, 4), new Vector2(5, 10), new Vector2(30, 20) },
                new[] { new Vector2(8, 10), new Vector2(20, 10), new Vector2(5, 21),
                    new Vector2(2, 2), new Vector2(38, 2), new Vector2(38, 22) }, Rules.SquadRadius);
            var game = new Skirmish(map, 2);
            CombatSquad mine = game.Place(1, UnitKind.Infantry, 10, 10);
            CombatSquad enemy = game.Place(2, UnitKind.Infantry, 18, 10);
            game.Field.BeginBattle();
            Assert.That(game.Field.CanSeeCurrentPosition(One, enemy), Is.True);
            Assert.That(game.Field.Order(One, mine.Id, SquadOrder.Attack, default, enemy.Id), Is.EqualTo(OrderResult.Unreachable));
        }

        [Test]
        public void ShiftMoveKeepsEscortUntilItsTargetIsLostThenDequeues()
        {
            var game = new Skirmish(Field(), 2);
            CombatSquad follower = game.Place(1, UnitKind.Scout, 8, 8);
            CombatSquad leader = game.Place(1, UnitKind.Infantry, 8, 12);
            game.Field.BeginBattle();
            Assert.That(game.Field.Order(One, follower.Id, SquadOrder.Escort, default, leader.Id), Is.EqualTo(OrderResult.Accepted));
            game.Run(2.1);
            Assert.That(game.Field.Order(One, follower.Id, SquadOrder.Move, new Vector2(8, 20), append: true), Is.EqualTo(OrderResult.Accepted));
            Assert.That(follower.Order, Is.EqualTo(SquadOrder.Escort), "append must keep a persistent escort, even while its leader is stationary");
            game.Run(2);
            Assert.That(follower.Order, Is.EqualTo(SquadOrder.Escort));
            game.Field.ApplyEnvironmentDamage(leader.Id, 200, "fixture");
            game.Run(.2);
            Assert.That(follower.Order, Is.EqualTo(SquadOrder.Move), "lost escort target completes the current order before dequeue");
            Assert.That(follower.Destination, Is.EqualTo(new Vector2(8, 20)));
        }

        [Test]
        public void EscortRepathsImmediatelyInNewRoundWithoutResettingPositionOrQueue()
        {
            var game = new Skirmish(Field(), 2);
            CombatSquad follower = game.Place(1, UnitKind.Scout, 8, 8);
            CombatSquad leader = game.Place(1, UnitKind.Infantry, 8, 12);
            game.Field.BeginBattle();
            game.Run(80);
            game.Field.Order(One, follower.Id, SquadOrder.Escort, default, leader.Id);
            game.Run(2.1);
            game.Field.Order(One, follower.Id, SquadOrder.Move, new Vector2(8, 20), append: true);
            game.Run(7.9);
            Vector2 before = follower.Position;
            game.NextRound();
            game.Field.BeginBattle();
            Assert.That(follower.Position, Is.EqualTo(before));
            Assert.That(follower.Order, Is.EqualTo(SquadOrder.Escort));
            game.Field.Order(One, leader.Id, SquadOrder.Move, new Vector2(8, 21));
            game.Run(5);
            Assert.That(Vector2.Distance(follower.Position, before), Is.GreaterThan(1), "round-local repath deadline cannot retain t=80 from the previous Battle");
            Assert.That(follower.Order, Is.EqualTo(SquadOrder.Escort));
            game.Field.ApplyEnvironmentDamage(leader.Id, 200, "fixture");
            game.Run(.2);
            Assert.That(follower.Destination, Is.EqualTo(new Vector2(8, 20)), "queued order survives the round boundary");
        }

        [Test]
        public void OrdersQueueDoesNotInterruptTheMarchAndRejectsAFourthEntry()
        {
            var game = new Skirmish(Field(), 2);
            CombatSquad soldier = game.Place(1, UnitKind.Infantry, 8, 10);
            game.Field.BeginBattle();
            Assert.That(game.Field.Order(One, soldier.Id, SquadOrder.Move, new Vector2(38, 10)), Is.EqualTo(OrderResult.Accepted));
            for (int i = 0; i < 4; i++)
            {
                game.Run(2.1);
                OrderResult result = game.Field.Order(One, soldier.Id, SquadOrder.Move, new Vector2(35 - i, 16), append: true);
                Assert.That(result, Is.EqualTo(i < 3 ? OrderResult.Accepted : OrderResult.QueueFull));
                Assert.That(soldier.Position.y, Is.EqualTo(10).Within(.01f), "still marching on the first leg");
            }
            game.Run(20);
            Assert.That(Vector2.Distance(soldier.Position, new Vector2(33, 16)), Is.LessThan(.02f));
        }

        [Test]
        public void AmbushWaitsForCloserContactWhileEscortFollowsItsOwnTeam()
        {
            var game = new Skirmish(Field(), 2);
            CombatSquad ambush = game.Place(1, UnitKind.Infantry, 10, 10);
            CombatSquad enemy = game.Place(2, UnitKind.Infantry, 18, 10);
            CombatSquad escort = game.Place(1, UnitKind.Scout, 8, 8);
            CombatSquad leader = game.Place(1, UnitKind.Infantry, 8, 11, nth: 1);
            game.Field.BeginBattle();
            Assert.That(game.Field.Order(One, ambush.Id, SquadOrder.Ambush, default), Is.EqualTo(OrderResult.Accepted));
            Assert.That(game.Field.Order(One, escort.Id, SquadOrder.Escort, default, enemy.Id), Is.EqualTo(OrderResult.InvalidTarget));
            Assert.That(game.Field.Order(One, escort.Id, SquadOrder.Escort, default, leader.Id), Is.EqualTo(OrderResult.Accepted));
            Assert.That(game.Field.Order(One, leader.Id, SquadOrder.Move, new Vector2(8, 21)), Is.EqualTo(OrderResult.Accepted));
            game.Run(2.1);
            Assert.That(ambush.LastShot, Is.EqualTo(double.NegativeInfinity));
            Assert.That(game.Field.Order(Two, enemy.Id, SquadOrder.Move, new Vector2(15, 10)), Is.EqualTo(OrderResult.Accepted));
            game.Run(6);
            Assert.That(ambush.LastShot, Is.GreaterThan(0), "fires after the enemy enters the ambush range");
            Assert.That(Vector2.Distance(escort.Position, leader.Position), Is.LessThan(3.4f));
            Assert.That(escort.Position.y, Is.GreaterThan(16));
        }

        [Test]
        public void PathsOnTheDevFieldNeverCrossAnObstacle()
        {
            CombatMap map = CombatMap.DevField(Rules.SquadRadius);
            var random = new System.Random(5);
            var path = new List<Vector2>();
            int found = 0;
            for (int i = 0; i < 300; i++)
            {
                Vector2 from = Walkable(map, random), to = Walkable(map, random);
                if (!map.TryFindPath(from, to, path))
                    continue;
                found++;
                Assert.That(path.Last(), Is.EqualTo(to));
                Vector2 previous = from;
                foreach (Vector2 point in path)
                {
                    Assert.That(map.CanWalkStraight(previous, point), Is.True, $"leg {previous}→{point}");
                    for (int s = 0; s <= 20; s++)
                    {
                        Vector2 sample = Vector2.Lerp(previous, point, s / 20f);
                        Assert.That(map.Obstacles.Any(o => o.Contains(sample)), Is.False, $"{sample} inside a wall");
                    }
                    previous = point;
                }
            }
            Assert.That(found, Is.GreaterThan(270), "the dev field is one connected area");
            Assert.That(map.TryFindPath(new Vector2(5, 5), new Vector2(13, 12), path), Is.False, "a wall is no destination");
        }

        private static Vector2 Walkable(CombatMap map, System.Random random)
        {
            while (true)
            {
                var point = new Vector2((float)random.NextDouble() * map.Size.x, (float)random.NextDouble() * map.Size.y);
                if (map.IsWalkable(point)) return point;
            }
        }

        [Test]
        public void OrdersAreCheckedAndAMarchGoesAroundTheWall()
        {
            var game = new Skirmish(Field(Wall), 2);
            CombatSquad mine = game.Place(1, UnitKind.Infantry, 10, 14);
            CombatSquad theirs = game.Place(2, UnitKind.Infantry, 18, 14);
            Assert.That(game.Field.Order(One, mine.Id, SquadOrder.Hold, mine.Position), Is.EqualTo(OrderResult.Closed));

            game.Field.BeginBattle();
            Assert.That(game.Field.Order(Two, mine.Id, SquadOrder.Hold, mine.Position), Is.EqualTo(OrderResult.NotOwner));
            Assert.That(game.Field.Order(One, mine.Id, SquadOrder.Move, new Vector2(14, 14)), Is.EqualTo(OrderResult.Unreachable));
            Assert.That(game.Field.Order(One, mine.Id, SquadOrder.Attack, default, theirs.Id), Is.EqualTo(OrderResult.HiddenTarget),
                "the wall hides the enemy");
            Assert.That(game.Field.Order(One, mine.Id, SquadOrder.Move, new Vector2(18, 17.5f)), Is.EqualTo(OrderResult.Accepted));
            Assert.That(game.Field.Order(One, mine.Id, SquadOrder.Hold, mine.Position), Is.EqualTo(OrderResult.TooSoon));

            game.Run(1.9);
            Assert.That(game.Field.Order(One, mine.Id, SquadOrder.Move, new Vector2(18, 17.5f)), Is.EqualTo(OrderResult.TooSoon));
            for (int step = 0; step < 120 && mine.Order == SquadOrder.Move; step++)
            {
                game.Run(Rules.Step);
                Assert.That(game.Field.Map.IsWalkable(mine.Position), Is.True);
                Assert.That(Wall.Contains(mine.Position), Is.False, $"{mine.Position} cut the wall");
            }
            Assert.That(Vector2.Distance(mine.Position, new Vector2(18, 17.5f)), Is.LessThan(0.01f));
            game.Run(0.2);
            Assert.That(theirs.Health, Is.LessThan(100), "once round the wall the squads see and shoot each other");
        }

        [Test]
        public void DirectFireIsPredictableAndRespectsCoverAndWalls()
        {
            var game = new Skirmish(Field(new[] { Wall }, new[] { new CoverArea(new MapRect(14.2f, 5.5f, 16.2f, 7.5f), CoverKind.Trench) }), 2);
            CombatSquad open = game.Place(1, UnitKind.Infantry, 11, 6.5f);
            CombatSquad dug = game.Place(2, UnitKind.Infantry, 15.2f, 6.5f);
            CombatSquad hidden = game.Place(1, UnitKind.Infantry, 10, 14, 1);
            CombatSquad other = game.Place(2, UnitKind.Infantry, 18, 14, 1);
            game.Field.BeginBattle();
            game.Run(1.65);

            Assert.That(open.Health, Is.EqualTo(100 - 2 * 12), "two hits at 0.1 s and 1.6 s");
            Assert.That(dug.Health, Is.EqualTo(100 - 2 * Mathf.RoundToInt(12 * 0.6f)), "trench cuts direct fire");
            Assert.That(hidden.Health, Is.EqualTo(100), "no shot through the wall");
            Assert.That(other.Health, Is.EqualTo(100));
            Assert.That(open.Suppression, Is.EqualTo(24 * Rules.SuppressionPerDamage).Within(0.01f));
        }

        [Test]
        public void MortarsNeedTheirSideToSeeAndHitAnAreaButNotBunkers()
        {
            Skirmish Setup(bool scout, out CombatSquad near, out CombatSquad aim, out CombatSquad bunker, out CombatSquad far)
            {
                var game = new Skirmish(Field(Array.Empty<MapRect>(),
                    new[] { new CoverArea(new MapRect(24.8f, 10.8f, 26.2f, 12.2f), CoverKind.Bunker) }), 2,
                    (1, UnitKind.Mortar), (2, UnitKind.Infantry), (2, UnitKind.Engineer));
                game.Place(1, UnitKind.Mortar, 8, 10);
                if (scout) game.Place(1, UnitKind.Scout, 4, 10);
                aim = game.Place(2, UnitKind.Infantry, 22.5f, 11.5f);
                near = game.Place(2, UnitKind.Infantry, 24, 10, 1);
                bunker = game.Place(2, UnitKind.Infantry, 25.5f, 11.5f, 2);
                far = game.Place(2, UnitKind.Engineer, 24, 14.5f);
                game.Field.BeginBattle();
                return game;
            }

            Skirmish blind = Setup(false, out CombatSquad a, out CombatSquad b, out _, out _);
            blind.Run(3);
            Assert.That(blind.Field.Events.Any(e => e.Kind == CombatEventKind.ShellLaunched), Is.False,
                "the mortar alone sees 10 m");
            Assert.That(a.Health + b.Health, Is.EqualTo(200));

            Skirmish spotted = Setup(true, out CombatSquad near, out CombatSquad aim, out CombatSquad bunker, out CombatSquad far);
            spotted.Run(2.05);
            Assert.That(aim.Health, Is.EqualTo(100), "the shell is still in the air");
            spotted.Run(0.1);
            Assert.That(aim.Health, Is.EqualTo(65));
            Assert.That(near.Health, Is.EqualTo(65), "splash");
            Assert.That(bunker.Health, Is.EqualTo(100), "a bunker stops shells");
            Assert.That(far.Health, Is.EqualTo(90), "outside the splash");
        }

        [Test]
        public void ASurrenderedSquadIsCapturedOnceForCapturePointsOnly()
        {
            var game = new Skirmish(Field(), 2);
            CombatSquad captor = game.Place(1, UnitKind.Infantry, 12.8f, 14.5f);
            CombatSquad prisoner = game.Place(2, UnitKind.Infantry, 15, 14);
            game.Field.BeginBattle();
            game.Field.ApplyEnvironmentDamage(prisoner.Id, 63, "test shelling");
            Assert.That(prisoner.Status, Is.EqualTo(SquadStatus.Surrendered));
            Assert.That(game.Army.Units[prisoner.Id].State, Is.EqualTo(UnitState.Surrendered));

            game.Run(2.0);
            game.Field.ApplyEnvironmentDamage(captor.Id, 1, "test splinter");
            game.Run(2.9);
            Assert.That(prisoner.Status, Is.EqualTo(SquadStatus.Surrendered), "damage to the captor restarted the 3 seconds");
            game.Run(0.1);
            Assert.That(prisoner.Status, Is.EqualTo(SquadStatus.Captured));
            Assert.That(game.Army.Units[prisoner.Id].State, Is.EqualTo(UnitState.Captured));
            Assert.That(game.Merit(One), Is.EqualTo((1 + MatchRules.Mvp.CaptureBonusPoints) * ScoreLedger.MilliPerPoint));

            game.Run(5);
            game.Field.EndBattle();
            game.Field.SettleResults();
            Assert.That(game.Field.Squad(prisoner.Id), Is.Null);
            Assert.That(game.Army.Units[prisoner.Id].State, Is.EqualTo(UnitState.Repairing));
            Assert.That(game.Ledger.Events.Values.Count(e => e.Subject == prisoner.Id.Value &&
                (e.Kind == MeritKind.UnitCaptured || e.Kind == MeritKind.UnitDefeated)), Is.EqualTo(1));
            Assert.That(game.Merit(One), Is.EqualTo(2 * ScoreLedger.MilliPerPoint), "no kill points on top");
        }

        [Test]
        public void ScoutsCannotCaptureAndFriendsRescueOrTimeFrees()
        {
            var watched = new Skirmish(Field(), 2);
            watched.Place(1, UnitKind.Scout, 13, 10);
            CombatSquad prisoner = watched.Place(2, UnitKind.Infantry, 15, 10);
            watched.Field.BeginBattle();
            watched.Field.ApplyEnvironmentDamage(prisoner.Id, 63, "test");
            watched.Run(14.9);
            Assert.That(prisoner.Status, Is.EqualTo(SquadStatus.Surrendered), "a scout cannot take prisoners");
            watched.Run(0.2);
            Assert.That(prisoner.Status, Is.EqualTo(SquadStatus.Active), "released after 15 s");
            Assert.That(watched.Field.Events.Any(e => e.Kind == CombatEventKind.Recovered && e.Unit.Equals(prisoner.Id)), Is.True);

            var rescued = new Skirmish(Field(), 2);
            CombatSquad down = rescued.Place(2, UnitKind.Infantry, 15, 10);
            rescued.Place(2, UnitKind.Infantry, 17, 10, 1);
            rescued.Field.BeginBattle();
            rescued.Field.ApplyEnvironmentDamage(down.Id, 63, "test");
            rescued.Run(2.95);
            Assert.That(down.Status, Is.EqualTo(SquadStatus.Surrendered));
            rescued.Run(0.1);
            Assert.That(down.Status, Is.EqualTo(SquadStatus.Active));
            Assert.That(down.Suppression, Is.EqualTo(Rules.RecoveredSuppression));
            Assert.That(rescued.Army.Units[down.Id].State, Is.EqualTo(UnitState.Deployed));
        }

        [Test]
        public void ObjectivesTakeFiveUncontestedSecondsKeepTheirOwnerAndScoreOnlyUncontested()
        {
            var game = new Skirmish(Field(), 2);
            CombatSquad mine = game.Place(1, UnitKind.Infantry, 13, 10);
            CombatSquad theirs = game.Place(2, UnitKind.Infantry, 15, 10);
            game.Field.BeginBattle();
            game.Run(5);
            ObjectiveState centre = game.Field.Objectives[1];
            Assert.That(centre.Contested, Is.True);
            Assert.That(centre.Owner, Is.Null, "nobody takes a contested point");

            Assert.That(game.Field.Order(Two, theirs.Id, SquadOrder.Retreat, default), Is.EqualTo(OrderResult.Accepted));
            game.Run(9);
            Assert.That(centre.Owner, Is.EqualTo(One));
            Assert.That(game.Ledger.ObjectiveTakes[One], Is.EqualTo(1));

            Assert.That(game.Field.Order(One, mine.Id, SquadOrder.Move, new Vector2(9, 10)), Is.EqualTo(OrderResult.Accepted));
            game.Run(3);
            Assert.That(centre.Owner, Is.EqualTo(One), "the owner keeps a point it walked away from");
            int before = game.Merit(One);
            game.Field.EndBattle();
            Assert.That(game.Merit(One) - before, Is.EqualTo(MatchRules.Mvp.ObjectivePoints * ScoreLedger.MilliPerPoint));

            var held = new Skirmish(Field(), 2);
            held.Place(1, UnitKind.Infantry, 13, 10);
            CombatSquad late = held.Place(2, UnitKind.Infantry, 19, 10);
            held.Field.BeginBattle();
            held.Run(5);
            Assert.That(held.Field.Objectives[1].Owner, Is.EqualTo(One));
            held.Field.Order(Two, late.Id, SquadOrder.Move, new Vector2(16, 10));
            held.Run(2);
            Assert.That(held.Field.Objectives[1].Contested, Is.True);
            held.Field.EndBattle();
            Assert.That(held.Ledger.Events.Values.Any(e => e.Kind == MeritKind.ObjectiveHeld), Is.False,
                "a point contested at the end scores nothing");

            var scouting = new Skirmish(Field(), 2);
            scouting.Place(1, UnitKind.Scout, 13, 5.5f);
            scouting.Field.BeginBattle();
            scouting.Run(10);
            Assert.That(scouting.Field.Objectives[0].Owner, Is.Null, "a scout alone does not take a point");
        }

        [Test]
        public void ABaseRewardsOneRaidPerRoundAndDefendersStopIt()
        {
            var game = new Skirmish(Field(), 2, (1, UnitKind.Infantry));
            CombatSquad first = game.Place(1, UnitKind.Infantry, 13, 10);
            CombatSquad second = game.Place(1, UnitKind.Infantry, 12, 9, 1);
            game.Field.BeginBattle();
            game.Field.Order(One, first.Id, SquadOrder.Move, new Vector2(20, 10));
            game.Field.Order(One, second.Id, SquadOrder.Move, new Vector2(19.5f, 10.5f));
            game.Run(12);
            Assert.That(game.Field.BaseOf(Two).Protected, Is.True);
            Assert.That(game.Merit(One), Is.EqualTo(MatchRules.Mvp.RaidPoints * ScoreLedger.MilliPerPoint),
                "two raiders, one base, one reward");

            game.NextRound();
            Assert.That(game.Field.BaseOf(Two).Protected, Is.False, "protection lasts until the end of the round");
            game.Field.BeginBattle();
            game.Run(5.05);
            Assert.That(game.Ledger.Events.Values.Count(e => e.Kind == MeritKind.Raid), Is.EqualTo(2), "a new round, a new raid");

            var guarded = new Skirmish(Field(), 2);
            CombatSquad raider = guarded.Place(1, UnitKind.Infantry, 13, 10);
            guarded.Place(2, UnitKind.Infantry, 22, 14);
            guarded.Field.BeginBattle();
            guarded.Field.Order(One, raider.Id, SquadOrder.Move, new Vector2(20, 10));
            guarded.Run(9);
            Assert.That(guarded.Ledger.Events.Values.Any(e => e.Kind == MeritKind.Raid), Is.False);
        }

        [Test]
        public void KillCreditIsSharedByRecentDamageAcrossFactionsAndRounds()
        {
            var game = new Skirmish(Field(), 3);
            CombatSquad left = game.Place(1, UnitKind.Infantry, 9, 13);
            CombatSquad victim = game.Place(2, UnitKind.Infantry, 16, 13);
            CombatSquad right = game.Place(3, UnitKind.Infantry, 16, 20);
            game.Field.BeginBattle();
            game.Field.ApplyEnvironmentDamage(victim.Id, 60, "test shelling");
            Assert.That(victim.Status, Is.EqualTo(SquadStatus.Active), "96 suppression is below the threshold");

            // Isolate damage-sharing from persistent morale (covered by ResultsClock... above).
            // Keep all existing death, lifecycle, 600/400 credit and loss assertions.
            game.NextRound();
            Assert.That(victim.Health, Is.EqualTo(40), "health carries over between rounds");
            game.Field.BeginBattle();
            typeof(CombatSquad).GetProperty("Suppression").SetValue(victim, 0f);
            game.Run(1.65);

            Assert.That(victim.Status, Is.EqualTo(SquadStatus.Defeated));
            Assert.That(game.Army.Units[victim.Id].State, Is.EqualTo(UnitState.Repairing));
            Assert.That(game.Merit(One), Is.EqualTo(600), "24 of the 40 damage");
            Assert.That(game.Merit(Three), Is.EqualTo(400), "16 of the 40, the killing blow counts only what it removed");
            Assert.That(game.Merit(Two), Is.EqualTo(0));
            Assert.That(game.Ledger.ManpowerLost[Two], Is.EqualTo(1));
            Assert.That(left.IsActive && right.IsActive, Is.True);
            CombatEvent defeat = game.Field.Events.Single(e => e.Kind == CombatEventKind.Defeated);
            Assert.That(defeat.Player, Is.EqualTo(One));
            Assert.That(defeat.Environment, Is.False);
        }

        [Test]
        public void AnEnvironmentKillGivesNobodyMerit()
        {
            var game = new Skirmish(Field(), 2);
            game.Place(1, UnitKind.Infantry, 12, 8);
            CombatSquad victim = game.Place(2, UnitKind.Scout, 16, 8);
            game.Field.BeginBattle();
            game.Run(0.15);
            Assert.That(victim.Health, Is.EqualTo(70 - 12));
            game.Field.ApplyEnvironmentDamage(victim.Id, 200, "collapse");
            Assert.That(victim.Status, Is.EqualTo(SquadStatus.Defeated));
            Assert.That(game.Merit(One), Is.EqualTo(0));
            Assert.That(game.Field.Events.Last(e => e.Kind == CombatEventKind.Defeated).Cause, Is.EqualTo("collapse"));
        }

        [Test]
        public void TheSameBattleReplaysIdentically()
        {
            string[] Play()
            {
                var game = new Skirmish(CombatMap.DevField(Rules.SquadRadius), 2, (1, UnitKind.Mortar), (2, UnitKind.Engineer));
                CombatSquad a = game.Place(1, UnitKind.Infantry, 7, 7);
                game.Place(1, UnitKind.Mortar, 4, 4);
                game.Place(1, UnitKind.Scout, 9, 4);
                CombatSquad b = game.Place(2, UnitKind.Infantry, 49, 29);
                game.Place(2, UnitKind.Engineer, 50, 27);
                game.Field.BeginBattle();
                game.Field.Order(One, a.Id, SquadOrder.Move, new Vector2(28, 16));
                game.Field.Order(Two, b.Id, SquadOrder.Move, new Vector2(28, 20));
                for (int i = 0; i < 400; i++)
                    game.Run(0.137);
                game.Field.EndBattle();
                return game.Field.Events.Select(e => e.ToString())
                    .Concat(game.Field.Squads.Select(s => $"{s.Id.Value} {s.Position.x:F4},{s.Position.y:F4} {s.Health} {s.Status}"))
                    .Concat(game.Ledger.MeritMilli.Select(m => $"{m.Key.Value}:{m.Value}")).ToArray();
            }

            string[] first = Play();
            Assert.That(Play(), Is.EqualTo(first));
            Assert.That(first.Length, Is.GreaterThan(8));
        }
    }
}
