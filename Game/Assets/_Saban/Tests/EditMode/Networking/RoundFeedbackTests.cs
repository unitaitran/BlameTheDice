using System;
using System.Linq;
using NUnit.Framework;
using Saban.Combat;
using Saban.Core;
using Saban.Networking;
using UnityEngine;

namespace Saban.Tests
{
    public sealed class RoundFeedbackTests
    {
        [Test]
        public void NonzeroLossCaptureCapAndRoundFilteringSurviveWireRoundtrip()
        {
            var roster = new MatchRoster(new[] {new PlayerSlotId(1),new PlayerSlotId(2),new PlayerSlotId(3)}, MatchRules.Mvp);
            var id = new MatchId(Guid.NewGuid());
            var army = new Recruitment(id,roster,MatchRules.Mvp,UnitCatalog.Mvp,11);
            var ledger = new ScoreLedger(id,roster,MatchRules.Mvp,UnitCatalog.Mvp);
            var field = new CombatField(DienBienLayout.Create(.6f),CombatRules.Mvp,army,ledger,roster);
            var p = roster.Slots[0]; var enemy = roster.Slots[1]; var r = new RoundId(1);
            Assert.That(army.BeginDraft(MatchPhase.Draft,r,roster.Slots.ToDictionary(s=>s,_=>0)),Is.True);
            for(int turn=0;turn<army.Plan.Turns.Count;turn++)
                Assert.That(army.Choose(MatchPhase.Draft,r,army.Plan.Turns[turn],turn,Guid.NewGuid(),null),Is.EqualTo(DraftActionResult.Applied));
            foreach(var u in army.Units.Values.Where(u=>u.Owner.HasValue).ToArray())
                Assert.That(army.Deploy(MatchPhase.Planning,r,u.Owner.Value,u.Id,true),Is.True);
            var victims=army.Units.Values.Where(u=>u.Owner.HasValue&&!u.Owner.Value.Equals(p)).Take(4).ToArray();
            foreach(var u in victims)
            {
                Assert.That(army.SetSurrendered(MatchPhase.Battle,r,u.Id,true),Is.True);
                Assert.That(army.Capture(MatchPhase.Battle,r,u.Id),Is.True);
                Assert.That(ledger.RecordCapture(r,new EventId(Guid.NewGuid()),army.Units[u.Id],p),Is.True);
            }
            var own=army.Units.Values.Where(u=>u.Owner.Equals(p)).ToArray();
            Assert.That(ledger.RecordDefeat(r,new EventId(Guid.NewGuid()),own[0],100,new[]{new DamageCredit(enemy,100,100)},false),Is.True);
            Assert.That(ledger.RecordDefeat(r,new EventId(Guid.NewGuid()),own[1],100,Array.Empty<DamageCredit>(),true),Is.True);
            ledger.RecordRaid(new RoundId(2),new EventId(Guid.NewGuid()),enemy,p);
            var frame=CombatNetFrame.Project(field,p,MatchPhase.RoundResults,7,1);
            Assert.That(frame.Feedback,Is.EqualTo(new[]{0,0,6000,1,1}),"Capture awards stop at cap; distinct nonzero loss causes");
            using var writer=new Unity.Netcode.FastBufferWriter(4096,Unity.Collections.Allocator.Temp);
            writer.WriteNetworkSerializable(frame);
            using var reader=new Unity.Netcode.FastBufferReader(writer,Unity.Collections.Allocator.Temp);
            reader.ReadNetworkSerializable(out CombatNetFrame decoded);
            Assert.That(decoded.Feedback,Is.EqualTo(frame.Feedback));
            Assert.That(decoded.Round,Is.EqualTo(1));
            Assert.That(CombatNetFrame.Project(field,p,MatchPhase.RoundResults,8,2).Feedback,Is.EqualTo(new[]{0,5000,0,0,0}));
        }
        [Test]
        public void FrameExplainsActualAwardsAndDistinguishesEnvironmentLossWithoutLeakingEnemyPositions()
        {
            var roster = new MatchRoster(new[] {new PlayerSlotId(1),new PlayerSlotId(2)}, MatchRules.Mvp);
            var id = new MatchId(Guid.NewGuid());
            var army = new Recruitment(id,roster,MatchRules.Mvp,UnitCatalog.Mvp,11);
            var ledger = new ScoreLedger(id,roster,MatchRules.Mvp,UnitCatalog.Mvp);
            var field = new CombatField(DienBienLayout.Create(.6f),CombatRules.Mvp,army,ledger,roster);
            var p = roster.Slots[0]; var r = new RoundId(1);
            ledger.RecordObjectiveHeld(r,new EventId(Guid.NewGuid()),1,p);
            ledger.RecordRaid(r,new EventId(Guid.NewGuid()),roster.Slots[1],p);
            var frame=CombatNetFrame.Project(field,p,MatchPhase.RoundResults,1,1);
            var report=typeof(CombatNetFrame).GetField("Feedback");
            Assert.That(report,Is.Not.Null,"UI needs authoritative per-round sources, not guessed totals");
            int[] values=(int[])report.GetValue(frame);
            Assert.That(values.Take(3),Is.EqualTo(new[]{2000,5000,0}));
            Assert.That(values.Skip(3).Take(2),Is.EqualTo(new[]{0,0}));
            Assert.That(frame.Squads.All(s=>s.Owner==p.Value),Is.True);
        }
    }
}
