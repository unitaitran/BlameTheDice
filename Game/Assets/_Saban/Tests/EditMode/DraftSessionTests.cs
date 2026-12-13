using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Saban.Core;

namespace Saban.Tests
{
    /// <summary>Draft phase clock and transactions on top of Recruitment (step 07).</summary>
    public sealed class DraftSessionTests
    {
        private static readonly MatchRules Rules = MatchRules.Mvp;
        private const double Start = 1000;

        private sealed class Table
        {
            public readonly MatchRoster Roster;
            public readonly Recruitment Army;
            public readonly HashSet<int> Offline = new HashSet<int>();
            public DraftSession Session;

            public Table(int players)
            {
                Roster = new MatchRoster(Enumerable.Range(1, players).Select(slot => new PlayerSlotId(slot)), Rules);
                Army = new Recruitment(new MatchId(Guid.NewGuid()), Roster, Rules, UnitCatalog.Mvp, 12345);
            }

            public DraftSession Begin(int round, double at, params int[] flags)
            {
                var scores = Roster.Slots.ToDictionary(slot => slot, slot => flags.Length >= slot.Value ? flags[slot.Value - 1] : 0);
                Session = DraftSession.Begin(Army, Rules, new RoundId(round), scores, at, slot => !Offline.Contains(slot.Value));
                return Session;
            }

            public DraftActionResult Act(UnitKind? kind, double at, Guid? request = null) =>
                Session.Choose(Session.Current.Value, Session.Turn, request ?? Guid.NewGuid(), kind, at);

            public int Owned(int slot) => Army.Units.Values.Count(unit => unit.Owner.Equals(new PlayerSlotId(slot)));
        }

        [Test]
        public void SixPlayersGetTwelveTurnsAndIdlePlayersCannotStallThePhase()
        {
            var table = new Table(6);
            DraftSession draft = table.Begin(1, Start);
            Assert.That(draft.Plan.Turns.Count, Is.EqualTo(12));
            Assert.That(draft.Plan.Turns.Take(6), Is.EqualTo(draft.Plan.Turns.Skip(6).Reverse()), "snake order");
            Assert.That(draft.Deadline, Is.EqualTo(Start + 70));

            draft.Advance(Start + DraftSession.IntroSeconds + 4.9);
            Assert.That(draft.Turn, Is.Zero, "a turn lasts five seconds");
            draft.Advance(Start + 200);
            Assert.That(draft.TurnsDone, Is.True);
            Assert.That(draft.TurnsDoneAt, Is.EqualTo(Start + DraftSession.IntroSeconds + 12 * Rules.DraftTurnSeconds));
            Assert.That(draft.EndsAt, Is.LessThanOrEqualTo(Start + 70));
            Assert.That(table.Army.Tickets.Values.Sum(), Is.EqualTo(Rules.RankTickets.Sum() / 6 * 6), "all tied: 3 tickets each");
            Assert.That(table.Army.Units.Count, Is.EqualTo(42));
        }

        [Test]
        public void APickEndsTheTurnEarlyAndADisconnectedPlayerIsPassedAtOnce()
        {
            var table = new Table(3);
            DraftSession draft = table.Begin(1, Start, 2, 1, 0);
            PlayerSlotId[] order = draft.Plan.Turns.ToArray();
            Assert.That(order.Take(3).Select(slot => slot.Value), Is.EqualTo(new[] { 1, 2, 3 }), "ranked by flags");
            table.Offline.Add(2);

            double open = Start + DraftSession.IntroSeconds;
            Assert.That(table.Act(UnitKind.Infantry, open - 0.5), Is.EqualTo(DraftActionResult.WrongTurn), "before the intro ends");
            Assert.That(table.Act(UnitKind.Infantry, open + 1), Is.EqualTo(DraftActionResult.Applied));
            // Slot 2 is offline: its turn passes as soon as it starts, so slot 3 is up at once with a full five seconds.
            draft.Advance(open + 1);
            Assert.That(draft.Current, Is.EqualTo(new PlayerSlotId(3)));
            Assert.That(draft.TurnStartsAt, Is.EqualTo(open + 1));
            Assert.That(draft.TurnEndsAt, Is.EqualTo(open + 1 + Rules.DraftTurnSeconds));
            Assert.That(table.Owned(2), Is.EqualTo(3), "nothing bought for the absent player");
        }

        [Test]
        public void ARequestAfterItsTurnTimedOutOrAReplayBuysNothing()
        {
            var table = new Table(2);
            DraftSession draft = table.Begin(1, Start, 1, 0);
            double open = Start + DraftSession.IntroSeconds;
            PlayerSlotId first = draft.Current.Value;
            Guid request = Guid.NewGuid();

            Assert.That(draft.Choose(first, 0, request, UnitKind.Scout, open + Rules.DraftTurnSeconds + .01),
                Is.EqualTo(DraftActionResult.WrongTurn), "turn 0 already timed out");
            Assert.That(draft.Turn, Is.EqualTo(1));
            Assert.That(table.Army.Tickets[first], Is.EqualTo(4));

            PlayerSlotId second = draft.Current.Value;
            Guid buy = Guid.NewGuid();
            double now = open + Rules.DraftTurnSeconds + 1;
            Assert.That(draft.Choose(second, 1, buy, UnitKind.Engineer, now), Is.EqualTo(DraftActionResult.Applied));
            Assert.That(draft.Choose(second, 1, buy, UnitKind.Engineer, now + .1), Is.EqualTo(DraftActionResult.Applied), "same answer");
            Assert.That(draft.Choose(second, 2, buy, UnitKind.Engineer, now + .1), Is.EqualTo(DraftActionResult.Applied), "same answer");
            Assert.That(table.Army.Tickets[second], Is.EqualTo(4 - 2));
            Assert.That(table.Owned(second.Value), Is.EqualTo(4));
            Assert.That(draft.Turn, Is.EqualTo(2), "the replay used no turn");
        }

        [Test]
        public void SoldOutStockAndTheTicketCapAreEnforced()
        {
            var table = new Table(2);
            DraftSession draft = table.Begin(1, Start, 0, 0);
            double now = Start + DraftSession.IntroSeconds;
            Assert.That(table.Act(UnitKind.Mortar, now), Is.EqualTo(DraftActionResult.Applied));
            Assert.That(table.Act(UnitKind.Mortar, now), Is.EqualTo(DraftActionResult.Applied));
            Assert.That(table.Act(UnitKind.Mortar, now), Is.EqualTo(DraftActionResult.Unavailable), "two mortars for two players");
            Assert.That(table.Act(UnitKind.Infantry, now), Is.EqualTo(DraftActionResult.Applied));
            Assert.That(table.Act(null, now), Is.EqualTo(DraftActionResult.Applied));
            Assert.That(draft.TurnsDone, Is.True);
            Assert.That(table.Army.Tickets.Values, Is.EquivalentTo(new[] { 1, 0 }));

            // Passing two more rounds: 1 + 4 + 4 and 0 + 4 + 4 tickets are both capped at six.
            for (int round = 2; round <= 3; round++)
            {
                Assert.That(table.Begin(round, Start + round * 100, 0, 0), Is.Not.Null);
                table.Session.Advance(Start + round * 100 + 70);
            }
            Assert.That(table.Army.Tickets.Values, Is.All.EqualTo(Rules.TicketCap));
            Assert.That(table.Begin(3, Start + 500), Is.Null, "a round's tickets are awarded once");
        }

        [Test]
        public void ReturningAPendingSupplementalUnitRefundsNothingAndKeepsTheUnitId()
        {
            var table = new Table(2);
            DraftSession draft = table.Begin(1, Start, 1, 0);
            double now = Start + DraftSession.IntroSeconds;
            PlayerSlotId buyer = draft.Current.Value;
            Assert.That(table.Act(UnitKind.Engineer, now), Is.EqualTo(DraftActionResult.Applied));
            UnitRecord engineer = table.Army.Units.Values.Single(unit => unit.Kind == UnitKind.Engineer && unit.Owner.Equals(buyer));
            UnitRecord baseInfantry = table.Army.Units.Values.First(unit => unit.HomePlayer.Equals(buyer));

            Assert.That(draft.Return(buyer, baseInfantry.Id, now), Is.False, "base infantry never goes to stock");
            Assert.That(draft.Return(new PlayerSlotId(3 - buyer.Value), engineer.Id, now), Is.False, "not the owner");
            Assert.That(draft.Return(buyer, engineer.Id, now), Is.True);
            Assert.That(draft.Return(buyer, engineer.Id, now), Is.False, "already returned");
            Assert.That(table.Army.Units[engineer.Id].State, Is.EqualTo(UnitState.Available));
            Assert.That(table.Army.Units[engineer.Id].Owner, Is.Null);
            Assert.That(table.Army.Tickets[buyer], Is.EqualTo(2), "no refund");
            Assert.That(table.Army.Units.Count, Is.EqualTo(14));
            Assert.That(draft.Return(buyer, engineer.Id, draft.EndsAt), Is.False);
        }

        [Test]
        public void ManyRandomDraftsKeepEveryUnitIdInExactlyOnePlaceAndRespectLimits()
        {
            var random = new System.Random(7);
            var table = new Table(6);
            for (int round = 1; round <= Rules.Rounds; round++)
            {
                double at = round * 100;
                int[] flags = Enumerable.Range(0, 6).Select(_ => random.Next(0, 4)).ToArray();
                DraftSession draft = table.Begin(round, at, flags);
                Assert.That(draft, Is.Not.Null);
                double now = at + DraftSession.IntroSeconds;
                while (!draft.TurnsDone)
                {
                    now += random.NextDouble() * 2;
                    UnitKind? kind = random.Next(5) == 0 ? (UnitKind?)null : (UnitKind)random.Next(4);
                    draft.Choose(draft.Current.Value, draft.Turn, Guid.NewGuid(), kind, now);
                    if (random.Next(6) == 0)
                    {
                        UnitRecord pending = table.Army.Units.Values.FirstOrDefault(unit =>
                            !unit.HomePlayer.HasValue && unit.State == UnitState.PendingDeployment && unit.Owner.HasValue);
                        if (pending != null)
                            Assert.That(draft.Return(pending.Owner.Value, pending.Id, now), Is.True);
                    }
                    draft.Advance(now);
                }
                table.Army.RestoreBaseInfantry(MatchPhase.Planning, new RoundId(round));

                Assert.That(table.Army.Units.Count, Is.EqualTo(42));
                Assert.That(table.Army.Units.Keys.Select(id => id.Value).OrderBy(v => v), Is.EqualTo(Enumerable.Range(1, 42)));
                Assert.That(table.Army.Tickets.Values, Is.All.InRange(0, Rules.TicketCap));
                foreach (PlayerSlotId slot in table.Roster.Slots)
                {
                    UnitRecord[] owned = table.Army.Units.Values.Where(unit => unit.Owner.Equals(slot)).ToArray();
                    Assert.That(owned.Length, Is.LessThanOrEqualTo(Rules.MaxSquads));
                    Assert.That(owned.Sum(unit => UnitCatalog.Mvp[unit.Kind].Manpower), Is.LessThanOrEqualTo(Rules.MaxManpower));
                    Assert.That(owned.Count(unit => unit.HomePlayer.Equals(slot)), Is.EqualTo(Rules.BaseInfantry));
                }
                Assert.That(table.Army.Units.Values.Where(unit => unit.State == UnitState.Available).All(unit => !unit.Owner.HasValue));
            }
        }
    }
}
