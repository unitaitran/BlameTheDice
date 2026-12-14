using System;
using System.Linq;
using NUnit.Framework;
using Saban.Core;

namespace Saban.Tests
{
    public sealed class FolkParallelGameTests
    {
        private static readonly string[] Names = Enumerable.Range(1,8).Select(i=>$"Player {i}").ToArray();
        private static readonly bool[] Humans = Enumerable.Repeat(true,8).ToArray();

        [Test]
        public void CapacityIsSelectedByModeAndLegacyLanesStaySeparate()
        {
            var game=new SupplyGame(81);
            Assert.That(new SupplyRoomRules().Capacity,Is.EqualTo(6));
            Assert.That(new SupplyRoomRules{MiniOnly=true}.Capacity,Is.EqualTo(8));
            Assert.Throws<ArgumentException>(()=>game.Start(Names,Humans,folk:true,parallel:true));
            game.Start(Names.Take(6).ToArray(),Humans.Take(6).ToArray(),folk:true,parallel:true);
            Assert.That(game.View.ParallelMini,Is.False);
            Assert.That(game.View.Phase,Is.EqualTo(SupplyPhase.Roll));

            game.Start(Names,Humans,new SupplyRoomRules{MiniOnly=true},folk:true);
            Assert.That(game.View.ParallelMini,Is.False);
            Assert.That(game.MiniReady(0,2),Is.True);
        }

        [Test]
        public void EightSeatRoundsPublishOnceKeepPrivateStateAndFinish()
        {
            var game=new SupplyGame(101);
            game.Start(Names,Humans,new SupplyRoomRules{MiniOnly=true,Rounds=3},folk:true,parallel:true);
            Assert.That(game.View.ParallelMini,Is.True);
            Assert.That(game.MiniReady(0,2),Is.False);
            Assert.That(game.SkipMini(),Is.False);
            double now=30;
            int priorId=0;
            for(int round=1;round<=3;round++){
                Assert.That(game.TickParallel(now),Is.True);
                var v=game.View;
                int id=v.MiniId;
                Assert.That(id,Is.GreaterThan(priorId));priorId=id;
                Assert.That(v.Round,Is.EqualTo(round));
                Assert.That(v.MiniSeatStatuses.All(s=>s==FolkSeatStatus.Waiting),Is.True);
                Assert.That(game.ViewFor(0).MiniHasChallenge,Is.False);
                Assert.That(game.PressParallel(7,id,0,0,now),Is.False);

                double start=v.MiniStart;
                game.TickParallel(start);
                Assert.That(v.MiniSeatStatuses.All(s=>s==FolkSeatStatus.Playing),Is.True);
                Assert.That(game.ViewFor(-1).MiniHasChallenge,Is.False);
                Assert.That(game.ViewFor(7).MiniHasChallenge,Is.True);
                if(round==1){
                    var own=game.ViewFor(7);
                    double beat=start+SupplyFolkRules.JumpBeatCenter(own.MiniTarget,0);
                    Assert.That(game.PressParallel(7,id,12,0,beat),Is.True);
                    Assert.That(game.ViewFor(7).MiniStep,Is.EqualTo(1));
                    Assert.That(game.ViewFor(7).MiniInputSequence,Is.EqualTo(12));
                    Assert.That(game.ViewFor(6).MiniStep,Is.Zero);
                    Assert.That(game.ViewFor(6).MiniInputSequence,Is.EqualTo(-1));
                    Assert.That(game.PressParallel(7,id,12,0,beat+1),Is.False);
                }

                Assert.That(v.MiniRanks,Is.Empty);
                now=v.MiniDeadline;
                game.TickParallel(now);
                Assert.That(v.MiniRanks,Is.EquivalentTo(Enumerable.Range(1,8)));
                Assert.That(v.MiniScores.All(s=>s>=0),Is.True);
                if(round==1)Assert.That(v.MiniRanks[7],Is.EqualTo(1));
                int total=v.Players.Sum(p=>p.MiniTotal);
                Assert.That(total,Is.EqualTo(25000));
                Assert.That(game.ViewFor(7).MiniHasChallenge,Is.False);
                Assert.That(game.TickParallel(now+1),Is.False);
                Assert.That(v.Players.Sum(p=>p.MiniTotal),Is.EqualTo(total));
                now+=3;
                Assert.That(game.TickParallel(now),Is.True);
            }
            Assert.That(game.View.Phase,Is.EqualTo(SupplyPhase.Finished));
            Assert.That(game.View.Players[7].MiniTotal,Is.EqualTo(25000));
        }

        [Test]
        public void BotsScoreAndLegacyCommandsCannotTakeOverBotSeat()
        {
            var game=new SupplyGame(31);
            var roster=Humans.ToArray();
            roster[7]=false;
            game.Start(Names,roster,new SupplyRoomRules{MiniOnly=true},folk:true,parallel:true);
            game.TickParallel(0);
            game.TickParallel(game.View.MiniStart);
            int id=game.View.MiniId;
            Assert.That(game.PressParallel(7,id,0,0,game.View.MiniStart+1),Is.False);
            Assert.That(game.PressMini(0,game.View.MiniStart+1),Is.False);
            double deadline=game.View.MiniDeadline;
            game.TickParallel(deadline);
            Assert.That(game.View.MiniScores[7],Is.GreaterThan(0));
            Assert.That(game.View.MiniSeatStatuses[7],Is.EqualTo(FolkSeatStatus.Submitted));
        }
    }
}
