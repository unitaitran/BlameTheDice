using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Saban.Combat;
using Saban.Core;
using UnityEngine;

namespace Saban.Tests
{
    public sealed class DienBienMapTests
    {
        private static readonly MatchRules Match = MatchRules.Mvp;
        private static readonly CombatRules Rules = CombatRules.Mvp;

        [Test]
        public void AllSixForestTrailsPointIntoWalkableGroundWithoutChangingTheMap()
        {
            var map = DienBienLayout.Create(Rules.SquadRadius);
            for (int camp = 0; camp < map.Bases.Count; camp++)
            {
                var trail = DienBienLayout.BaseApproach(map, camp);
                Assert.That(trail[0], Is.EqualTo(map.Bases[camp]));
                Assert.That(trail.Count, Is.GreaterThan(1), $"camp {camp} has no visible exit");
                Assert.That(Length(trail[0], trail.Skip(1).ToList()), Is.InRange(5f, 24f),
                    $"camp {camp} should reach the central lane without a cross-map detour");
                Vector2 exit = trail[trail.Count - 1];
                Assert.That(exit.y, Is.EqualTo(18f), $"camp {camp} joins the same road");
                Assert.That(exit.x < DienBienLayout.WestBank, Is.EqualTo(trail[0].x < DienBienLayout.WestBank),
                    $"camp {camp} reaches the road without crossing the river");
                for (int i = 1; i < trail.Count; i++)
                    Assert.That(map.CanWalkStraight(trail[i - 1], trail[i]), Is.True, $"camp {camp} segment {i}");
            }
            Assert.That(map.RoadOpen, Is.False, "wayfinding never opens the bridge");
        }

        [Test]
        public void SpawnSetsHaveSafeConnectedBasesAndShortRoutesOutOfEachCorridor()
        {
            CombatMap map = DienBienLayout.Create(Rules.SquadRadius);
            var path = new List<Vector2>();
            float[] closest = new float[6];
            for (int index = 0; index < map.Bases.Count; index++)
            {
                Vector2 home = map.Bases[index];
                closest[index] = float.PositiveInfinity;
                foreach (MapRect hazard in DienBienLayout.Corridors)
                {
                    Vector2 nearest = new Vector2(Mathf.Clamp(home.x, hazard.Min.x, hazard.Max.x),
                        Mathf.Clamp(home.y, hazard.Min.y, hazard.Max.y));
                    Assert.That(Vector2.Distance(home, nearest), Is.GreaterThan(Rules.BaseRadius), $"safe base {index}");
                }
                foreach (Vector2 objective in map.Objectives)
                {
                    Assert.That(map.TryFindPath(home, objective, path), Is.True, $"base {index} route to {objective}");
                    float length = Length(home, path);
                    closest[index] = Mathf.Min(closest[index], length);
                }
            }
            for (int count = 2; count <= 6; count++)
                for (int rotation = 0; rotation < 6; rotation++)
                {
                    float[] selected = SpawnLayout.Pattern(count).Select(i => closest[(i + rotation) % 6]).ToArray();
                    Assert.That(selected.Max() / selected.Min(), Is.LessThan(1.65f), $"relative nearest route, N={count}");
                }

            float slowAllowance = Rules[UnitKind.Mortar].Speed * Rules.PinnedSpeed * MapRuleController.WarningSeconds;
            foreach (MapRect region in DienBienLayout.Corridors)
                for (float x = region.Min.x + .5f; x < region.Max.x; x += 1)
                    for (float y = region.Min.y + .5f; y < region.Max.y; y += 1)
                    {
                        Vector2 at = new Vector2(x, y);
                        if (!map.IsWalkable(at))
                            continue;
                        Vector2[] exits = { new Vector2(x, region.Min.y - .7f), new Vector2(x, region.Max.y + .7f),
                            new Vector2(region.Min.x - .7f, y), new Vector2(region.Max.x + .7f, y) };
                        Assert.That(exits.Any(exit => map.TryFindPath(at, exit, path) && Length(at, path) < slowAllowance),
                            Is.True, $"slow squad can exit from {at}");
                    }
        }

        [Test]
        public void ForecastCannotRerollOrHitTwiceAndUsesCoverAtTheInstantOfImpact()
        {
            CombatField field = NewField(UnitKind.Scout, out var red, out _);
            uint matchingSeed = Enumerable.Range(0, 64).Select(i => (uint)i).First(seed =>
            {
                var check = new MapRuleController(field, seed);
                check.PrepareRound(new RoundId(1));
                return check.Snapshot.Corridor == 3;
            });
            field = NewField(UnitKind.Scout, out red, out _, matchingSeed);
            UnitId first = Units(field, red, UnitKind.Infantry).First();
            UnitId second = Units(field, red, UnitKind.Infantry).Last();
            Vector2 home = field.BaseOf(red).Position;
            Assert.That(field.Deploy(red, first, home), Is.True);
            Assert.That(field.Deploy(red, second, home + Vector2.up * 1.5f), Is.True);
            Assert.That(field.MapRules.PrepareRound(new RoundId(1)), Is.True);
            Assert.That(field.MapStatus.Corridor, Is.EqualTo(3));
            Assert.That(field.MapRules.PrepareRound(new RoundId(1)), Is.False);
            field.BeginBattle();
            Assert.That(field.Order(red, first, SquadOrder.Move, new Vector2(23.6f, 17.7f)), Is.EqualTo(OrderResult.Accepted));
            Assert.That(field.Order(red, second, SquadOrder.Move, new Vector2(25.2f, 18.4f)), Is.EqualTo(OrderResult.Accepted));

            field.Advance(32.9);
            Assert.That(field.MapStatus.Stage, Is.EqualTo(StrikeStage.Forecast));
            field.Advance(.1);
            Assert.That(field.MapStatus.Stage, Is.EqualTo(StrikeStage.Warning));
            Assert.That(field.MapStatus.ImpactIn, Is.EqualTo(12));
            field.Advance(11.2);
            Assert.That(field.Order(red, first, SquadOrder.Move, new Vector2(25.2f, 17.7f)), Is.EqualTo(OrderResult.Accepted));
            Assert.That(field.Order(red, second, SquadOrder.Move, new Vector2(23.6f, 18.4f)), Is.EqualTo(OrderResult.Accepted));
            field.Advance(.8);
            Assert.That(field.MapStatus.Stage, Is.EqualTo(StrikeStage.Resolved));
            Assert.That(field.Squad(first).Health, Is.EqualTo(100));
            Assert.That(field.Squad(second).Health, Is.EqualTo(72));
            field.Advance(20);
            Assert.That(field.MapRules.StrikeCount, Is.EqualTo(1));
            Assert.That(field.Squad(second).Health, Is.EqualTo(72));
            Assert.That(field.Ledger.MeritMilli.Values.Sum(), Is.Zero);
        }

        [Test]
        public void TwoEngineersRepairOneBridgeAndItsShortcutStaysOpenBetweenRounds()
        {
            CombatField field = NewField(UnitKind.Engineer, out var red, out var blue);
            UnitId west = Units(field, red, UnitKind.Engineer).Single();
            UnitId east = Units(field, blue, UnitKind.Engineer).Single();
            Assert.That(field.Deploy(red, west, field.BaseOf(red).Position), Is.True);
            Assert.That(field.Deploy(blue, east, field.BaseOf(blue).Position), Is.True);
            Vector2 a = DienBienLayout.WestRepair, b = DienBienLayout.EastRepair;
            Assert.That(field.Map.CanWalkStraight(a, b), Is.False);
            field.MapRules.PrepareRound(new RoundId(1));
            field.BeginBattle();
            Assert.That(field.Order(red, west, SquadOrder.Move, a), Is.EqualTo(OrderResult.Accepted));
            Assert.That(field.Order(blue, east, SquadOrder.Move, b), Is.EqualTo(OrderResult.Accepted));
            while (field.MapStatus.RepairSlot == 0 && field.Time < 30)
                field.Advance(.1);
            Assert.That(field.MapStatus.RepairSlot, Is.GreaterThan(0));
            field.Advance(3.8);
            Assert.That(field.Map.RoadOpen, Is.False);
            field.Advance(.3);
            Assert.That(field.Map.RoadOpen, Is.True);
            Assert.That(field.Map.CanWalkStraight(a, b), Is.True);
            field.EndBattle();
            field.SettleResults();
            Assert.That(field.MapRules.PrepareRound(new RoundId(2)), Is.True);
            Assert.That(field.MapStatus.BridgeOpen, Is.True);
        }

        private static CombatField NewField(UnitKind buy, out PlayerSlotId one, out PlayerSlotId two, uint seed = 123)
        {
            one = new PlayerSlotId(1);
            two = new PlayerSlotId(2);
            var roster = new MatchRoster(new[] { one, two }, Match);
            var id = new MatchId(Guid.NewGuid());
            var army = new Recruitment(id, roster, Match, UnitCatalog.Mvp, seed);
            var ledger = new ScoreLedger(id, roster, Match, UnitCatalog.Mvp);
            var round = new RoundId(1);
            army.BeginDraft(MatchPhase.Draft, round, roster.Slots.ToDictionary(p => p, p => 0));
            for (int turn = 0; turn < army.Plan.Turns.Count; turn++)
                army.Choose(MatchPhase.Draft, round, army.Plan.Turns[turn], turn, Guid.NewGuid(),
                    buy == UnitKind.Engineer && turn < 2 ? army.NextAvailable(buy) : null);
            return new CombatField(DienBienLayout.Create(Rules.SquadRadius), Rules, army, ledger, roster,
                new Dictionary<PlayerSlotId, int> { [one] = 1, [two] = 2 }, seed);
        }

        private static IEnumerable<UnitId> Units(CombatField field, PlayerSlotId slot, UnitKind kind) =>
            field.Army.Units.Values.Where(unit => unit.Owner.Equals(slot) && unit.Kind == kind).Select(unit => unit.Id);

        private static float Length(Vector2 start, List<Vector2> path)
        {
            float length = 0;
            foreach (Vector2 point in path)
            {
                length += Vector2.Distance(start, point);
                start = point;
            }
            return length;
        }
    }
}
