using NUnit.Framework;
using Saban.Core;

namespace Saban.Tests
{
    public sealed class AbsentForkFallbackTests
    {
        private static SupplyGame At(int node,int roll,SupplyItem held=SupplyItem.None,int map=0)
        {
            var game=new SupplyGame(1954,()=>roll,(_,__)=>0);
            game.Start(new[]{"An","Binh"},new[]{true,true},new SupplyRoomRules{Map=map});
            var pawn=game.View.Players[0];
            pawn.Node=node;pawn.Item=held;
            Assert.That(game.Command(0,SupplyMove.Roll),Is.True);
            return game;
        }

        [TestCase(SupplyItem.None)]
        [TestCase(SupplyItem.Plank)]
        [TestCase(SupplyItem.Bicycle)]
        public void PublicTrapChoosesIdenticalLegalExitRegardlessOfEquipment(SupplyItem held)
        {
            var game=At(4,3,held);
            var view=game.View;
            Assert.That(view.Phase,Is.EqualTo(SupplyPhase.Fork));
            Assert.That(view.Next(4),Is.EqualTo(new[]{5,50}));
            view.Traps=1L<<5;

            Assert.That(game.StepMainPathWithoutItems(),Is.True);

            Assert.That(view.Players[0].Node,Is.EqualTo(50));
            Assert.That(view.Players[0].Item,Is.EqualTo(held));
            Assert.That(view.Traps,Is.EqualTo(1L<<5));
            Assert.That(view.Left,Is.EqualTo(2));
            Assert.That(view.LandingSerial,Is.Zero);
        }

        [Test]
        public void UnavoidableSandStopsOnceWithoutSpendingPlankOrDrawingLoot()
        {
            var game=At(1,2,SupplyItem.Plank);
            var view=game.View;
            var pawn=view.Players[0];
            view.Traps=1L<<2;

            Assert.That(game.StepMainPathWithoutItems(),Is.True);

            Assert.That(pawn.Node,Is.EqualTo(2));
            Assert.That(pawn.Item,Is.EqualTo(SupplyItem.Plank));
            Assert.That(pawn.Offer,Is.EqualTo(SupplyItem.None));
            Assert.That(view.ForcedStop,Is.True);
            Assert.That(view.Traps,Is.Zero);
            Assert.That(view.Left,Is.Zero);
            Assert.That(view.LandingSerial,Is.EqualTo(1));
            Assert.That(view.LandingNode,Is.EqualTo(2));
            Assert.That(game.StepMainPathWithoutItems(),Is.False);
            Assert.That(view.LandingSerial,Is.EqualTo(1));
        }

        [Test]
        public void FinalMudAppliesNormalSlowWithoutSpendingPlank()
        {
            var game=At(1,1,SupplyItem.Plank,map:1);
            var view=game.View;

            Assert.That(game.StepMainPathWithoutItems(),Is.True);

            Assert.That(view.Tile(2),Is.EqualTo(SupplyTile.Mud));
            Assert.That(view.LandingNode,Is.EqualTo(2));
            Assert.That(view.LandingSerial,Is.EqualTo(1));
            Assert.That(view.Players[0].Item,Is.EqualTo(SupplyItem.Plank));
            Assert.That(view.Players[0].Slow,Is.EqualTo(1));
        }

        [TestCase(SupplyItem.None)]
        [TestCase(SupplyItem.Plank)]
        public void SafePrimaryRouteAppliesOneOrdinaryLootRollAtFinalTile(SupplyItem held)
        {
            int lootDraws=0;
            var game=new SupplyGame(1954,()=>3,(_,__)=>{lootDraws++;return 0;});
            game.Start(new[]{"An","Binh"},new[]{true,true});
            var view=game.View;var pawn=view.Players[0];
            pawn.Node=4;pawn.Item=held;
            Assert.That(game.Command(0,SupplyMove.Roll),Is.True);
            int before=lootDraws;

            foreach(int expected in new[]{5,6,7}){
                Assert.That(game.StepMainPathWithoutItems(),Is.True);
                Assert.That(pawn.Node,Is.EqualTo(expected));
                if(expected!=7)Assert.That(lootDraws,Is.EqualTo(before));
            }

            Assert.That(view.Tile(7),Is.EqualTo(SupplyTile.Tools));
            Assert.That(lootDraws,Is.EqualTo(before+1));
            Assert.That(view.LandingSerial,Is.EqualTo(1));
            Assert.That(view.LandingNode,Is.EqualTo(7));
            if(held==SupplyItem.None)Assert.That(pawn.Item,Is.EqualTo(SupplyItem.Bicycle));
            else{
                Assert.That(pawn.Item,Is.EqualTo(held));
                Assert.That(pawn.Offer,Is.EqualTo(SupplyItem.Bicycle));
            }
            Assert.That(game.StepMainPathWithoutItems(),Is.False);
            Assert.That(lootDraws,Is.EqualTo(before+1));
            Assert.That(view.LandingSerial,Is.EqualTo(1));
        }

        [Test]
        public void AutomaticArchiveCopyRemainsPartOfOrdinaryLanding()
        {
            var game=At(59,1,map:SupplyRoomRules.CuChiMap);
            var view=game.View;

            Assert.That(game.StepMainPathWithoutItems(),Is.True);

            Assert.That(view.LandingSerial,Is.EqualTo(1));
            Assert.That(view.LandingNode,Is.Zero);
            Assert.That(view.Players[0].ArchiveKinds,Is.EqualTo(1));
            Assert.That(view.Players[0].Delivered,Is.Zero);
        }
    }
}
