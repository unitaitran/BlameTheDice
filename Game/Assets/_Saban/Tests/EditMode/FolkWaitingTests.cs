using NUnit.Framework;
using Saban.Core;

namespace Saban.Tests
{
    public sealed class FolkWaitingTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void HumansMustReadyOnceAndDisconnectedSeatCannotBlock(bool parallel)
        {
            var game=new SupplyGame(7);
            game.Start(new[]{"Host","Guest","Bot"},new[]{true,true,false},
                new SupplyRoomRules{MiniOnly=true},folk:true,parallel:parallel,waiting:true);
            var v=game.View;
            Assert.That(v.Phase,Is.EqualTo(SupplyPhase.MiniWaiting));
            Assert.That(v.MiniAbsentSeats,Is.EqualTo(new[]{false,false,true}));
            Assert.That(game.MiniReady(0,10),Is.True);
            Assert.That(game.MiniReady(0,10),Is.False);
            Assert.That(game.MiniReady(2,10),Is.False);
            Assert.That(game.SkipMini(),Is.False);
            Assert.That(game.TickParallel(10),Is.False);
            Assert.That(game.ViewFor(1).MiniReadySeats,Is.EqualTo(new[]{true,false,false}));
            game.View.Players[1].Human=false;
            Assert.That(game.TickMiniWaiting(),Is.True);
            Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Minigame));
        }

        [Test]
        public void BoardEntersReadinessOnlyAfterEveryoneHasMoved()
        {
            var game=new SupplyGame(7,()=>1);
            game.Start(new[]{"One","Two"},new[]{false,false},folk:true,waiting:true);
            game.View.Players[0].Human=true;game.View.Players[1].Human=true;
            FinishTurn(game,0);
            Assert.That(game.View.Phase,Is.Not.EqualTo(SupplyPhase.MiniWaiting));
            FinishTurn(game,1);
            Assert.That(game.View.Phase,Is.EqualTo(SupplyPhase.MiniWaiting));
            Assert.That(game.MiniReady(1,10),Is.True);
            Assert.That(game.View.Phase,Is.EqualTo(SupplyPhase.MiniWaiting));
            Assert.That(game.MiniReady(0,10),Is.True);
            Assert.That(game.View.Phase,Is.EqualTo(SupplyPhase.Minigame));
        }

        private static void FinishTurn(SupplyGame g,int seat)
        {
            Assert.That(g.Command(seat,SupplyMove.Roll),Is.True);
            for(int i=0;i<8&&g.View.Active==seat;i++)
            {
                if(g.View.Phase==SupplyPhase.Walking)g.StepAutomatic();
                else if(g.View.Phase==SupplyPhase.Fork)g.Command(seat,SupplyMove.Branch,g.View.Next(g.View.Players[seat].Node)[0]);
                else if(g.View.Phase==SupplyPhase.Action)g.Command(seat,SupplyMove.End);
                else break;
            }
        }
    }
}
