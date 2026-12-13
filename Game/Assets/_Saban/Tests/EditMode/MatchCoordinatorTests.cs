using System;
using System.Reflection;
using NUnit.Framework;
using Saban.Core;

namespace Saban.Tests
{
    public sealed class MatchCoordinatorTests
    {
        [Test]
        public void DuplicateSceneCallbacksDoNotRestartTimersOrGrantAnotherRound()
        {
            var flow = new MatchCoordinator();
            int briefings=0, starts=0;
            flow.Transition += action => { if(action==MatchFlowAction.Briefing) briefings++; if(action==MatchFlowAction.StartCtf) starts++; };
            flow.Start(new MatchId(Guid.NewGuid()),0,true);
            flow.MatchLoaded(1); flow.MatchLoaded(2);
            Assert.That(briefings, Is.EqualTo(1));
            flow.Advance(2); flow.ArenaLoaded(4); double end=flow.EndsAt;
            flow.ArenaLoaded(5);
            Assert.That(flow.EndsAt, Is.EqualTo(end)); Assert.That(starts, Is.EqualTo(1));
            flow.Advance(7); flow.Advance(8); flow.ArenaUnloaded(9,79);
            flow.ArenaUnloaded(10,80);
            Assert.That(flow.Phase, Is.EqualTo(MatchPhase.Draft)); Assert.That(flow.EndsAt, Is.EqualTo(79));
            Assert.That(MatchRules.Mvp.PhaseSeconds(MatchPhase.Battle), Is.EqualTo(90));
            Assert.That(MatchRules.Mvp.PhaseSeconds(MatchPhase.RoundResults), Is.EqualTo(15));
            Assert.That(flow.BattleSeconds, Is.EqualTo(12));
        }

        [Test]
        public void FinalRankingUsesMeritThenTakesThenLowerLossAndKeepsSharedPlaces()
        {
            var roster = new MatchRoster(new[] { new PlayerSlotId(1), new PlayerSlotId(2), new PlayerSlotId(3) }, MatchRules.Mvp);
            var ledger = new ScoreLedger(new MatchId(Guid.NewGuid()), roster, MatchRules.Mvp, UnitCatalog.Mvp);
            var method = typeof(ScoreLedger).GetMethod("FinalRanks");
            Assert.That(method, Is.Not.Null, "Final result must use all three tie-breaks");
            var merit = (System.Collections.Generic.Dictionary<PlayerSlotId, int>)typeof(ScoreLedger).GetField("merit", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ledger);
            var takes = (System.Collections.Generic.Dictionary<PlayerSlotId, int>)typeof(ScoreLedger).GetField("objectiveTakes", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ledger);
            var lost = (System.Collections.Generic.Dictionary<PlayerSlotId, int>)typeof(ScoreLedger).GetField("manpowerLost", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ledger);
            int[] Ranks() => (int[])method.Invoke(ledger, null);
            Assert.That(Ranks()[3], Is.EqualTo(1));
            merit[new PlayerSlotId(3)] = 1;
            Assert.That(Ranks()[3], Is.EqualTo(1)); Assert.That(Ranks()[1], Is.EqualTo(2));
            merit[new PlayerSlotId(3)] = 0; takes[new PlayerSlotId(2)] = 1;
            Assert.That(Ranks()[2], Is.EqualTo(1));
            takes[new PlayerSlotId(2)] = 0; lost[new PlayerSlotId(1)] = 1;
            Assert.That(Ranks()[1], Is.EqualTo(3)); Assert.That(Ranks()[2], Is.EqualTo(1)); Assert.That(Ranks()[3], Is.EqualTo(1));
        }

        [Test]
        public void ServerFlowWaitsForBarriersAndRunsExactlySixRounds()
        {
            Type type = typeof(MatchRules).Assembly.GetType("Saban.Core.MatchCoordinator");
            Assert.That(type, Is.Not.Null, "Missing server match coordinator");
            object flow = Activator.CreateInstance(type);
            void Call(string method, params object[] args) => type.GetMethod(method).Invoke(flow, args);
            MatchPhase Phase() => (MatchPhase)type.GetProperty("Phase").GetValue(flow);
            int Round() => (int)type.GetProperty("Round").GetValue(flow);
            double End() => (double)type.GetProperty("EndsAt").GetValue(flow);
            Call("Start", new MatchId(Guid.NewGuid()), 10d, false);
            Assert.That(Phase(), Is.EqualTo(MatchPhase.Lobby));
            Call("MatchLoaded", 20d);
            Assert.That(End(), Is.EqualTo(35d));
            double now = 35;
            for (int round = 1; round <= 6; round++)
            {
                Assert.That(Round(), Is.EqualTo(round));
                Call("Advance", now);
                Assert.That(Phase(), Is.EqualTo(MatchPhase.CaptureTheFlag));
                Call("Advance", now + 1000);
                Assert.That(Phase(), Is.EqualTo(MatchPhase.CaptureTheFlag), "load barrier must not consume CTF time");
                Call("ArenaLoaded", now + 1000);
                Assert.That(End(), Is.EqualTo(now + 1060));
                Call("Advance", now + 1060);
                Call("Advance", now + 1064);
                Call("ArenaUnloaded", now + 1065, now + 1135);
                Assert.That(Phase(), Is.EqualTo(MatchPhase.Draft));
                Call("DraftEndsAt", now + 1070);
                Call("Advance", now + 1070);
                Assert.That(Phase(), Is.EqualTo(MatchPhase.Planning));
                Call("Advance", now + 1115);
                Assert.That(Phase(), Is.EqualTo(MatchPhase.Battle));
                Call("Advance", now + 1205);
                Assert.That(Phase(), Is.EqualTo(MatchPhase.RoundResults));
                Assert.That(End(), Is.EqualTo(now + 1220));
                Call("Advance", now + 1220);
                now += 1235;
            }
            Assert.That(Phase(), Is.EqualTo(MatchPhase.FinalResults));
            Assert.That(Round(), Is.EqualTo(6));
            Call("Reset");
            Assert.That(Phase(), Is.EqualTo(MatchPhase.Lobby));
            Assert.That(Round(), Is.Zero);
        }
    }
}
