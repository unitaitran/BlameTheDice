using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Saban.Core;

namespace Saban.Tests
{
    public sealed class CoreRulesTests
    {
        private static readonly MatchRules Rules = MatchRules.Mvp;
        private static readonly UnitCatalog Catalog = UnitCatalog.Mvp;
        private static readonly RoundId First = new RoundId(1);
        private static readonly PlayerSlotId A = new PlayerSlotId(1);
        private static readonly PlayerSlotId B = new PlayerSlotId(2);
        private static readonly PlayerSlotId C = new PlayerSlotId(3);
        private static readonly PlayerSlotId D = new PlayerSlotId(4);

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void StartingRosterDrawsFromTheSameFiniteStock(int playerCount)
        {
            var roster = Roster(playerCount);
            Recruitment army = Army(roster);
            Assert.That(army.Units.Count, Is.EqualTo(playerCount * 7));
            Assert.That(army.Units.Values.Select(unit => unit.Id).Distinct().Count(), Is.EqualTo(playerCount * 7));
            Assert.That(army.Units.Values.Count(unit => unit.State == UnitState.Available), Is.EqualTo(playerCount * 4));
            Assert.That(army.Units.Values.Count(unit => unit.Kind == UnitKind.Scout && unit.State == UnitState.Available),
                Is.Zero);

            foreach (PlayerSlotId player in roster.Slots)
            {
                UnitRecord[] owned = Owned(army, player);
                Assert.That(owned.Select(unit => unit.Kind),
                    Is.EquivalentTo(new[] { UnitKind.Infantry, UnitKind.Infantry, UnitKind.Scout }));
                Assert.That(owned.Where(unit => unit.HomePlayer.Equals(player)).Select(unit => unit.Kind),
                    Is.EqualTo(new[] { UnitKind.Infantry, UnitKind.Infantry }));
            }
        }

        [Test]
        public void RosterRejectsASeventhPlayerAndDuplicateSlots()
        {
            Assert.Throws<ArgumentException>(() => Roster(7));
            Assert.Throws<ArgumentException>(() => new MatchRoster(new[] { A, A }, Rules));
        }

        [Test]
        public void ThreeLeadersSplitOccupiedAwardsAndTheTwelveTurnsFollowSnakeOrder()
        {
            MatchRoster roster = Roster(6);
            var ranking = new DraftRanking(roster, Rules, 42);
            Dictionary<PlayerSlotId, int> flags = Flags(roster);
            flags[A] = flags[B] = flags[C] = 2;
            flags[D] = 1;
            DraftPlan plan = ranking.Create(First, flags);
            Assert.That(plan.TicketAwards.Values, Is.EquivalentTo(new[] { 3, 3, 3, 3, 2, 2 }));
            Assert.That(plan.Turns.Take(3), Is.EquivalentTo(new[] { A, B, C }));
            Assert.That(plan.Turns[3], Is.EqualTo(D));
            Assert.That(plan.Turns.Count, Is.EqualTo(12));
            Assert.That(plan.Turns.Skip(6), Is.EqualTo(plan.Turns.Take(6).Reverse()));
            Assert.That(Rules.PhaseSeconds(MatchPhase.Draft), Is.EqualTo(70));
        }

        [Test]
        public void SeededTieOrderIgnoresInputOrderAndEachSlotLeadsOnce()
        {
            MatchRoster roster = Roster(6);
            var reordered = new MatchRoster(roster.Slots.Reverse(), Rules);
            var ranking = new DraftRanking(roster, Rules, 5);
            var secondRanking = new DraftRanking(reordered, Rules, 5);
            DraftPlan first = ranking.Create(First, Flags(roster));
            Assert.That(first.Turns, Is.EqualTo(secondRanking.Create(First, Flags(reordered)).Turns));
            Assert.That(Enumerable.Range(1, 6).Select(round => ranking.Create(new RoundId(round), Flags(roster)).Turns[0]),
                Is.EquivalentTo(roster.Slots));
            Assert.That(first.TicketAwards.Values, Is.All.EqualTo(3));
        }

        [Test]
        public void CtfDeliveryIsOnceOnlyAndRoundScoresFreezeIndependentlyFromMerit()
        {
            MatchRoster roster = Roster(2);
            Recruitment army = Army(roster);
            var score = new ScoreLedger(army.Match, roster, Rules, Catalog);
            var ctf = new CtfScore(First, roster, Rules);
            EventId delivery = NextEvent();
            Assert.That(ctf.RecordDelivery(delivery, A), Is.True);
            Assert.That(ctf.RecordDelivery(delivery, B), Is.False);
            Assert.That(ctf.FinalizeScores()[A], Is.EqualTo(1));
            Assert.That(ctf.RecordDelivery(NextEvent(), A), Is.False);
            Assert.That(army.BeginDraft(MatchPhase.Draft, First, ctf.Flags), Is.True);
            Assert.That(army.Tickets[A], Is.EqualTo(4));
            Assert.That(score.MeritMilli.Values, Is.All.Zero);
            Assert.That(new CtfScore(First.After(1), roster, Rules).Flags.Values, Is.All.Zero);
        }

        [Test]
        public void BuyingIsAtomicAndRequestReplayCannotPurchaseAnotherUnitOrConsumeAnotherTurn()
        {
            MatchRoster roster = Roster(2);
            Recruitment army = Army(roster);
            StartDraft(army, roster, First);
            UnitId unit = Available(army, UnitKind.Mortar);
            PlayerSlotId buyer = army.Plan.Turns[0];
            PlayerSlotId other = army.Plan.Turns[1];
            Guid request = Guid.NewGuid();

            Assert.That(army.Choose(MatchPhase.Draft, First, other, 0, Guid.NewGuid(), unit),
                Is.EqualTo(DraftActionResult.WrongTurn));
            Assert.That(army.Tickets[buyer], Is.EqualTo(4));
            Assert.That(army.Choose(MatchPhase.Draft, First, buyer, 0, request, unit),
                Is.EqualTo(DraftActionResult.Applied));
            Assert.That(army.Choose(MatchPhase.Draft, First, buyer, 1, request, Available(army, UnitKind.Infantry)),
                Is.EqualTo(DraftActionResult.Applied));
            Assert.That(army.Choose(MatchPhase.Draft, First, other, 1, Guid.NewGuid(), unit),
                Is.EqualTo(DraftActionResult.Unavailable));
            Assert.That(army.Units[unit].Owner, Is.EqualTo(buyer));
            Assert.That(army.Tickets[buyer], Is.EqualTo(1));
            Assert.That(army.Tickets[other], Is.EqualTo(4));
            Assert.That(army.NextTurnIndex, Is.EqualTo(1));
            Assert.That(army.Units.Count, Is.EqualTo(14));
        }

        [Test]
        public void TicketsCarryAcrossRoundsAndAwardsCannotBeRepeated()
        {
            MatchRoster roster = Roster(2);
            Recruitment army = Army(roster);
            StartDraft(army, roster, First);
            PassRemaining(army, First);
            RoundId second = First.After(1);
            StartDraft(army, roster, second);
            Assert.That(army.Tickets.Values, Is.All.EqualTo(6));
            UnitId infantry = Available(army, UnitKind.Infantry);
            PlayerSlotId buyer = army.Plan.Turns[0];
            Assert.That(Choose(army, second, infantry), Is.EqualTo(DraftActionResult.Applied));
            Assert.That(army.BeginDraft(MatchPhase.Draft, second, Flags(roster)), Is.False);
            Assert.That(army.Tickets[buyer], Is.EqualTo(5));
        }

        [Test]
        public void BaseAndSupplementalCaptureRecoverOnTheirOwnSchedules()
        {
            MatchRoster roster = Roster(2);
            Recruitment army = Army(roster);
            StartDraft(army, roster, First);
            PassRemaining(army, First);
            DeployStarting(army);
            UnitRecord soldier = Owned(army, A).First(unit => unit.HomePlayer.HasValue);
            UnitRecord scout = Owned(army, A).Single(unit => unit.Kind == UnitKind.Scout);

            Assert.That(army.Defeat(MatchPhase.Battle, First, soldier.Id), Is.True);
            Assert.That(army.SetSurrendered(MatchPhase.Battle, First, scout.Id, true), Is.True);
            Assert.That(army.Capture(MatchPhase.Battle, First, scout.Id), Is.True);
            Assert.That(army.Defeat(MatchPhase.RoundResults, First, scout.Id), Is.False);
            Assert.That(army.SettleCapture(MatchPhase.Battle, First, scout.Id), Is.False);
            Assert.That(army.SettleCapture(MatchPhase.RoundResults, First, scout.Id), Is.True);

            RoundId second = First.After(1);
            StartDraft(army, roster, second);
            Assert.That(army.Units[soldier.Id].State, Is.EqualTo(UnitState.Repairing));
            Assert.That(army.Units[scout.Id].State, Is.EqualTo(UnitState.Repairing));
            PassRemaining(army, second);
            Assert.That(army.RestoreBaseInfantry(MatchPhase.Planning, second), Is.EqualTo(1));
            Assert.That(army.RestoreBaseInfantry(MatchPhase.Planning, second), Is.Zero);
            Assert.That(army.Units[soldier.Id].Owner, Is.EqualTo(A));
            Assert.That(army.Units[soldier.Id].State, Is.EqualTo(UnitState.PendingDeployment));

            StartDraft(army, roster, First.After(2));
            Assert.That(army.Units[scout.Id].State, Is.EqualTo(UnitState.Available));
            Assert.That(army.Units[scout.Id].Owner, Is.Null);
            Assert.That(army.Units.Count, Is.EqualTo(14));
        }

        [Test]
        public void UpcomingBaseRecoveryReservesCapacityEvenBeforePlanning()
        {
            MatchRoster roster = Roster(2);
            Recruitment army = Army(roster);
            StartDraft(army, roster, First);
            BuyOnTurns(army, First, A, UnitKind.Infantry, UnitKind.Infantry);
            DeployStarting(army);
            UnitRecord soldier = Owned(army, A).First(unit => unit.HomePlayer.HasValue);
            Assert.That(army.Defeat(MatchPhase.Battle, First, soldier.Id), Is.True);
            RoundId second = First.After(1);
            StartDraft(army, roster, second);
            while (!army.Plan.Turns[army.NextTurnIndex].Equals(A))
                Assert.That(Choose(army, second), Is.EqualTo(DraftActionResult.Applied));

            Assert.That(Choose(army, second, Available(army, UnitKind.Infantry)), Is.EqualTo(DraftActionResult.Applied));
            while (!army.Plan.Turns[army.NextTurnIndex].Equals(A))
                Assert.That(Choose(army, second), Is.EqualTo(DraftActionResult.Applied));

            Assert.That(Choose(army, second, Available(army, UnitKind.Engineer)), Is.EqualTo(DraftActionResult.CapacityExceeded));
            PassRemaining(army, second);
            Assert.That(army.RestoreBaseInfantry(MatchPhase.Planning, second), Is.EqualTo(1));
            Assert.That(Owned(army, A).Length, Is.EqualTo(6));
        }

        [Test]
        public void ReturningSupplementalUnitNeedsDraftAndBaseAndDoesNotRefundTickets()
        {
            MatchRoster roster = Roster(2);
            Recruitment army = Army(roster);
            StartDraft(army, roster, First);
            PassRemaining(army, First);
            DeployStarting(army);
            UnitRecord soldier = Owned(army, A).First(unit => unit.HomePlayer.HasValue);
            UnitRecord scout = Owned(army, A).Single(unit => unit.Kind == UnitKind.Scout);

            Assert.That(army.ReturnUnit(MatchPhase.Battle, First, A, scout.Id, true), Is.False);
            RoundId second = First.After(1);
            StartDraft(army, roster, second);
            Assert.That(army.ReturnUnit(MatchPhase.Draft, second, A, soldier.Id, true), Is.False);
            Assert.That(army.ReturnUnit(MatchPhase.Draft, second, A, scout.Id, false), Is.False);
            Assert.That(army.ReturnUnit(MatchPhase.Draft, second, B, scout.Id, true), Is.False);
            Assert.That(army.ReturnUnit(MatchPhase.Draft, second, A, scout.Id, true), Is.True);
            Assert.That(army.ReturnUnit(MatchPhase.Draft, second, A, scout.Id, true), Is.False);
            Assert.That(army.Tickets[A], Is.EqualTo(6));
            Assert.That(army.Units[scout.Id].State, Is.EqualTo(UnitState.Available));
        }

        [Test]
        public void ManpowerLimitCanRejectASixthSquad()
        {
            MatchRoster roster = Roster(3);
            Recruitment army = Army(roster);
            Dictionary<PlayerSlotId, int> flags = Flags(roster);
            flags[A] = 1;
            Assert.That(army.BeginDraft(MatchPhase.Draft, First, flags), Is.True);
            Assert.That(Choose(army, First, Available(army, UnitKind.Mortar)), Is.EqualTo(DraftActionResult.Applied));
            while (!army.Plan.Turns[army.NextTurnIndex].Equals(A))
                Assert.That(Choose(army, First), Is.EqualTo(DraftActionResult.Applied));

            Assert.That(Choose(army, First, Available(army, UnitKind.Mortar)),
                Is.EqualTo(DraftActionResult.InsufficientTickets));
            PassRemaining(army, First);

            RoundId second = First.After(1);
            Assert.That(army.BeginDraft(MatchPhase.Draft, second, flags), Is.True);
            Assert.That(Choose(army, second, Available(army, UnitKind.Mortar)), Is.EqualTo(DraftActionResult.Applied));
            PassRemaining(army, second);

            RoundId third = First.After(2);
            Assert.That(army.BeginDraft(MatchPhase.Draft, third, flags), Is.True);
            Assert.That(Owned(army, A).Length, Is.EqualTo(5));
            Assert.That(Choose(army, third, Available(army, UnitKind.Mortar)),
                Is.EqualTo(DraftActionResult.CapacityExceeded));
            Assert.That(army.Tickets[A], Is.EqualTo(6));
            Assert.That(Choose(army, third, Available(army, UnitKind.Infantry)),
                Is.EqualTo(DraftActionResult.Applied));
        }

        [Test]
        public void DefeatUsesRecentDamageAndConservesMilliPointsWithoutDoubleBooking()
        {
            MatchRoster roster = Roster(4);
            Recruitment army = Army(roster);
            StartDraft(army, roster, First);
            PassRemaining(army, First);
            DeployStarting(army);
            UnitRecord victim = Owned(army, D).First();
            var ledger = new ScoreLedger(army.Match, roster, Rules, Catalog);
            EventId id = NextEvent();
            var damage = new[]
            {
                new DamageCredit(A, 10000, 1), new DamageCredit(B, 15000, 1), new DamageCredit(C, 20000, 1),
                new DamageCredit(C, 9999, 90), new DamageCredit(B, 20001, 90), new DamageCredit(D, 20000, 90)
            };

            Assert.That(ledger.RecordDefeat(First, id, victim, 20000, damage, false), Is.True);
            Assert.That(ledger.RecordDefeat(First, id, victim, 20000, damage, false), Is.False);
            Assert.That(ledger.RecordDefeat(First, NextEvent(), victim, 20000, damage, false), Is.False);
            Assert.That(ledger.MeritMilli[A], Is.EqualTo(334));
            Assert.That(ledger.MeritMilli[B], Is.EqualTo(333));
            Assert.That(ledger.MeritMilli[C], Is.EqualTo(333));
            Assert.That(ledger.ManpowerLost[D], Is.EqualTo(1));
        }

        [Test]
        public void CapturesCapIndependentlyOfRaidsAndExcludeKillCredit()
        {
            MatchRoster roster = Roster(4);
            Recruitment army = Army(roster);
            StartDraft(army, roster, First);
            PassRemaining(army, First);
            DeployStarting(army);
            var ledger = new ScoreLedger(army.Match, roster, Rules, Catalog);
            UnitRecord[] victims = Owned(army, B).Concat(Owned(army, C)).Take(4).ToArray();
            foreach (UnitRecord unit in victims)
            {
                Assert.That(army.SetSurrendered(MatchPhase.Battle, First, unit.Id, true), Is.True);
                Assert.That(army.Capture(MatchPhase.Battle, First, unit.Id), Is.True);
                Assert.That(ledger.RecordCapture(First, NextEvent(), army.Units[unit.Id], A), Is.True);
                Assert.That(ledger.RecordDefeat(First, NextEvent(), unit, 1000, new[] { new DamageCredit(D, 1000, 10) }, false),
                    Is.False);
            }

            Assert.That(ledger.MeritMilli[A], Is.EqualTo(6000));
            Assert.That(ledger.MeritMilli[D], Is.Zero);
            Assert.That(ledger.RecordRaid(First, NextEvent(), B, A), Is.True);
            Assert.That(ledger.RecordRaid(First, NextEvent(), B, D), Is.False);
            Assert.That(ledger.RecordRaid(First.After(1), NextEvent(), B, D), Is.True);
            Assert.That(ledger.RecordObjectiveHeld(First, NextEvent(), 1, A), Is.True);
            Assert.That(ledger.RecordObjectiveHeld(First, NextEvent(), 1, B), Is.False);
            Assert.That(ledger.MeritMilli[A], Is.EqualTo(13000));
            Assert.That(ledger.MeritMilli[D], Is.EqualTo(5000));
        }

        [Test]
        public void EnvironmentalLossRecordsManpowerWithoutAwardingCombatMerit()
        {
            MatchRoster roster = Roster(2);
            Recruitment army = Army(roster);
            StartDraft(army, roster, First);
            PassRemaining(army, First);
            DeployStarting(army);
            UnitRecord victim = Owned(army, B).First();
            var ledger = new ScoreLedger(army.Match, roster, Rules, Catalog);
            EventId loss = NextEvent();
            Assert.That(ledger.RecordDefeat(First, loss, victim, 100, new[] { new DamageCredit(A, 100, 1) }, true), Is.True);
            Assert.That(ledger.Events[loss].Kind, Is.EqualTo(MeritKind.EnvironmentLoss));
            Assert.That(ledger.MeritMilli.Values, Is.All.Zero);
            Assert.That(ledger.ManpowerLost[B], Is.EqualTo(1));
        }

        private static MatchRoster Roster(int count) =>
            new MatchRoster(Enumerable.Range(1, count).Select(index => new PlayerSlotId(index)), Rules);

        private static Recruitment Army(MatchRoster roster) =>
            new Recruitment(new MatchId(Guid.NewGuid()), roster, Rules, Catalog, 42);

        private static UnitRecord[] Owned(Recruitment army, PlayerSlotId player) =>
            army.Units.Values.Where(unit => unit.Owner.Equals(player)).ToArray();

        private static UnitId Available(Recruitment army, UnitKind kind) =>
            army.Units.Values.First(unit => unit.State == UnitState.Available && unit.Kind == kind).Id;

        private static EventId NextEvent() => new EventId(Guid.NewGuid());

        private static Dictionary<PlayerSlotId, int> Flags(MatchRoster roster) =>
            roster.Slots.ToDictionary(player => player, player => 0);

        private static void StartDraft(Recruitment army, MatchRoster roster, RoundId round) =>
            Assert.That(army.BeginDraft(MatchPhase.Draft, round, Flags(roster)), Is.True);

        private static DraftActionResult Choose(Recruitment army, RoundId round, UnitId? purchase = null) =>
            army.Choose(MatchPhase.Draft, round, army.Plan.Turns[army.NextTurnIndex], army.NextTurnIndex,
                Guid.NewGuid(), purchase);

        private static void PassRemaining(Recruitment army, RoundId round)
        {
            while (army.NextTurnIndex < army.Plan.Turns.Count)
                Assert.That(Choose(army, round), Is.EqualTo(DraftActionResult.Applied));
        }

        private static void BuyOnTurns(Recruitment army, RoundId round, PlayerSlotId player, params UnitKind[] kinds)
        {
            int purchase = 0;
            while (army.NextTurnIndex < army.Plan.Turns.Count)
            {
                UnitId? id = army.Plan.Turns[army.NextTurnIndex].Equals(player) && purchase < kinds.Length
                    ? Available(army, kinds[purchase++]) : (UnitId?)null;
                Assert.That(Choose(army, round, id), Is.EqualTo(DraftActionResult.Applied));
            }

            Assert.That(purchase, Is.EqualTo(kinds.Length));
        }

        private static void DeployStarting(Recruitment army)
        {
            foreach (UnitRecord unit in army.Units.Values.Where(unit => unit.State == UnitState.PendingDeployment).ToArray())
                Assert.That(army.Deploy(MatchPhase.Planning, First, unit.Owner.Value, unit.Id, true), Is.True);
        }
    }
}
