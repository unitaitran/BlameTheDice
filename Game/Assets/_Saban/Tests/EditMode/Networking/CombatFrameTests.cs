using System;
using System.Linq;
using NUnit.Framework;
using Saban.Combat;
using Saban.Core;
using Saban.Networking;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Saban.Tests
{
    public sealed class CombatFrameTests
    {
        private static readonly MatchRules Rules = MatchRules.Mvp;
        private static readonly PlayerSlotId Red = new PlayerSlotId(1);
        private static readonly PlayerSlotId Blue = new PlayerSlotId(2);

        [Test]
        public void HiddenEnemyIsAbsentFromBytesEvenWhileMovingAndAppearsAfterClearSight()
        {
            var wall = new MapRect(24, 0, 25, 19);
            var map = new CombatMap(new Vector2(56, 36), new[] { wall }, Array.Empty<CoverArea>(),
                new[] { new Vector2(16, 24), new Vector2(28, 24), new Vector2(40, 24) },
                new[] { new Vector2(21, 15), new Vector2(28, 15), new Vector2(5, 31), new Vector2(51, 5),
                    new Vector2(28, 3.5f), new Vector2(28, 32.5f) }, CombatRules.Mvp.SquadRadius);
            CombatField field = NewField(map, 2);
            Draft(field, 1, 0);
            UnitId red = field.Army.Units.Values.First(u => u.Owner.Equals(Red) && u.Kind == UnitKind.Scout).Id;
            UnitId blue = field.Army.Units.Values.First(u => u.Owner.Equals(Blue) && u.Kind == UnitKind.Scout).Id;
            Assert.That(field.Deploy(Red, red, new Vector2(21, 15)), Is.True);
            Assert.That(field.Deploy(Blue, blue, new Vector2(28, 15)), Is.True);
            field.BeginBattle();

            CombatNetFrame concealed = Roundtrip(field, Red, out _);
            Assert.That(concealed.Squads.Select(s => (int)s.Id), Is.EqualTo(new[] { red.Value }));
            Assert.That(field.Order(Blue, blue, SquadOrder.Move, new Vector2(26, 18)), Is.EqualTo(OrderResult.Accepted));
            field.Advance(1);
            Assert.That(field.Squad(blue).Position, Is.Not.EqualTo(new Vector2(28, 15)));
            concealed = Roundtrip(field, Red, out _);
            Assert.That(concealed.Squads.Select(s => (int)s.Id), Is.EqualTo(new[] { red.Value }));
            Assert.That(Roundtrip(field, Blue, out _).Squads.Select(s => (int)s.Id), Is.EqualTo(new[] { blue.Value }));

            field.Advance(2);
            Assert.That(field.Order(Red, red, SquadOrder.Move, new Vector2(21, 24)), Is.EqualTo(OrderResult.Accepted));
            Assert.That(field.Order(Blue, blue, SquadOrder.Move, new Vector2(28, 24)), Is.EqualTo(OrderResult.Accepted));
            field.Advance(4);
            CombatNetSquad observed = Roundtrip(field, Red, out _).Squads.Single(s => s.Id == blue.Value);
            Assert.That(Vector2.Distance(observed.Position, field.Squad(blue).Position), Is.LessThan(.015f));
            Assert.That(field.Order(Red, red, SquadOrder.Move, new Vector2(21, 14)), Is.EqualTo(OrderResult.Accepted));
            Assert.That(field.Order(Blue, blue, SquadOrder.Move, new Vector2(28, 14)), Is.EqualTo(OrderResult.Accepted));
            field.Advance(4);
            Assert.That(Roundtrip(field, Red, out _).Squads.All(s => s.Id != blue.Value), Is.True,
                "A known unit that returns behind the wall must stop emitting updates.");
        }

        [Test]
        public void PlanningPacketsNeverExposeEnemyOrdersOrPositionsAndBattleMasksEnemyStances()
        {
            var map = new CombatMap(new Vector2(40, 24), Array.Empty<MapRect>(), Array.Empty<CoverArea>(),
                new[] { new Vector2(8, 4), new Vector2(20, 4), new Vector2(30, 20) },
                new[] { new Vector2(8, 10), new Vector2(16, 10), new Vector2(5, 21),
                    new Vector2(2, 2), new Vector2(38, 2), new Vector2(38, 22) }, .6f);
            CombatField field = NewField(map, 2);
            Draft(field, 1, 0);
            field.DeployPending(Red);
            field.DeployPending(Blue);
            CombatNetFrame privatePlan = Roundtrip(field, Red, out _, MatchPhase.Planning);
            Assert.That(privatePlan.Squads.All(s => s.Owner == Red.Value), Is.True);
            // The constructor also masks a visible opponent's stance, not just concealed positions.
            CombatSquad enemy = field.Squads.First(s => s.Owner.Equals(Blue));
            field.BeginBattle();
            field.Order(Blue, enemy.Id, SquadOrder.Ambush, default);
            Assert.That(Roundtrip(field, Blue, out _).Squads.Single(s => s.Id == enemy.Id.Value).Order,
                Is.EqualTo((byte)SquadOrder.Ambush));
            Assert.That(Roundtrip(field, Red, out _).Squads.Single(s => s.Id == enemy.Id.Value).Order,
                Is.EqualTo((byte)SquadOrder.Hold), "visible opponents still cannot read the stance");
            Assert.That(privatePlan.Squads.All(s => s.Id != enemy.Id.Value), Is.True);
        }

        [Test]
        public void SixTeamsWithThirtySixSquadsFitAndShareThePublicOutcome()
        {
            var map = new CombatMap(new Vector2(56, 36), Array.Empty<MapRect>(), Array.Empty<CoverArea>(),
                new[] { new Vector2(18, 16), new Vector2(28, 18), new Vector2(38, 20) },
                new[] { new Vector2(17, 15), new Vector2(26, 12), new Vector2(34, 12), new Vector2(39, 18),
                    new Vector2(33, 24), new Vector2(22, 24) }, CombatRules.Mvp.SquadRadius);
            CombatField field = NewField(map, 6);
            Draft(field, 1, 2);
            Draft(field, 2, 1);
            foreach (PlayerSlotId slot in field.Roster.Slots)
                Assert.That(field.DeployPending(slot), Is.EqualTo(6));
            Assert.That(field.Squads.Count(), Is.EqualTo(36));

            field.BeginBattle();
            CombatNetFrame frame = Roundtrip(field, Blue, out int bytes);
            Assert.That(frame.Squads.Length, Is.GreaterThan(6));
            Assert.That(bytes, Is.LessThan(1024));
            foreach (CombatSquad squad in field.Squads)
                field.Order(squad.Owner, squad.Id, SquadOrder.Move, map.Objectives[squad.Owner.Value % 3]);
            field.Advance(90);
            field.EndBattle();
            field.SettleResults();

            foreach (PlayerSlotId slot in field.Roster.Slots)
            {
                CombatNetFrame result = Roundtrip(field, slot, out _, MatchPhase.RoundResults);
                Assert.That(result.Merit.Skip(1), Is.EqualTo(field.Roster.Slots.Select(s => field.Ledger.MeritMilli[s])));
                Assert.That(result.Objectives.Select(o => (int)o.Owner),
                    Is.EqualTo(field.Objectives.Select(o => o.Owner?.Value ?? 0)));
                Assert.That(result.Squads.All(s => s.Owner == slot.Value), Is.True);
            }
        }

        private static CombatField NewField(CombatMap map, int players)
        {
            var roster = new MatchRoster(Enumerable.Range(1, players).Select(v => new PlayerSlotId(v)), Rules);
            var id = new MatchId(Guid.NewGuid());
            var army = new Recruitment(id, roster, Rules, UnitCatalog.Mvp, 11);
            return new CombatField(map, CombatRules.Mvp, army, new ScoreLedger(id, roster, Rules, UnitCatalog.Mvp), roster);
        }

        private static void Draft(CombatField field, int index, int buysPerSlot)
        {
            var round = new RoundId(index);
            Recruitment army = field.Army;
            Assert.That(army.BeginDraft(MatchPhase.Draft, round, field.Roster.Slots.ToDictionary(s => s, _ => 0)), Is.True);
            for (int indexInDraft = 0; indexInDraft < army.Plan.Turns.Count; indexInDraft++)
            {
                PlayerSlotId slot = army.Plan.Turns[indexInDraft];
                UnitId? unit = indexInDraft >= field.Roster.Slots.Count * buysPerSlot
                    ? null : army.NextAvailable(index == 1 ? UnitKind.Infantry : UnitKind.Engineer);
                Assert.That(army.Choose(MatchPhase.Draft, round, slot, indexInDraft, Guid.NewGuid(), unit),
                    Is.EqualTo(DraftActionResult.Applied));
            }
        }

        private static CombatNetFrame Roundtrip(CombatField field, PlayerSlotId slot, out int size,
            MatchPhase phase = MatchPhase.Battle)
        {
            using var writer = new FastBufferWriter(1024, Allocator.Temp);
            writer.WriteNetworkSerializable(CombatNetFrame.Project(field, slot, phase, 1));
            size = writer.Length;
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out CombatNetFrame frame);
            return frame;
        }
    }
}
