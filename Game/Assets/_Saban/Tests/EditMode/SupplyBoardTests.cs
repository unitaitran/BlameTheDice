using NUnit.Framework;
using System.Linq;
using System.Collections.Generic;
using Saban.Core;

namespace Saban.Tests
{
    public sealed class SupplyBoardTests
    {
        private static SupplyGame Game(int roll=4){
            var g=new SupplyGame(1954,()=>roll);g.Start(new[]{"An","Bình","Cúc"},new[]{true,true,true});return g;
        }
        [Test] public void AllFolkRanksOrderTheNextBoardRoundWithoutMovingSeats(){
            var g=new SupplyGame(1954,()=>1);
            g.Start(new[]{"An","Binh","Chi"},new[]{true,true,true},folk:true);
            for(int i=0;i<3;i++){
                Assert.That(g.View.Active,Is.EqualTo(i));
                g.View.Phase=SupplyPhase.Action;
                Assert.That(g.Command(i,SupplyMove.End),Is.True);
            }
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Minigame));
            foreach(int points in new[]{25000,8000,54000}){
                g.View.MiniPoints=points;
                Assert.That(g.SkipMini(),Is.True);
            }
            Assert.That(g.View.MiniRanks,Is.EqualTo(new[]{2,3,1}));
            Assert.That(g.View.Players.Select(p=>p.Name),Is.EqualTo(new[]{"An","Binh","Chi"}));
            Assert.That(g.View.Round,Is.EqualTo(2));
            foreach(int seat in new[]{2,0,1}){
                Assert.That(g.View.Active,Is.EqualTo(seat));
                Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Roll));
                g.View.Phase=SupplyPhase.Action;
                Assert.That(g.Command(seat,SupplyMove.End),Is.True);
            }
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Minigame));
            Assert.That(g.View.Round,Is.EqualTo(2));
        }
        [Test] public void FolkBoardPlaysNamedMinigameAfterBothTurnsIncludingTheLastRound(){
            var g=new SupplyGame(1954);g.Start(new[]{"An","Binh"},new[]{true,true},new SupplyRoomRules{Rounds=3},folk:true);
            for(int round=1;round<=3;round++){
                Assert.That(g.View.Round,Is.EqualTo(round));
                g.View.Phase=SupplyPhase.Action;
                Assert.That(g.Command(g.View.Active,SupplyMove.End),Is.True);
                Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Roll));
                g.View.Phase=SupplyPhase.Action;
                Assert.That(g.Command(g.View.Active,SupplyMove.End),Is.True);
                Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Minigame));
                Assert.That(g.View.Notice,Is.EqualTo(SupplyFolkRules.DisplayName(SupplyFolkRules.ForRound(round))));
                var counts=g.View.Players.Select(p=>p.Gifts.Length+(p.HasBox?1:0)+(p.Item==SupplyItem.None?0:1)).ToArray();
                Assert.That(g.SkipMini(),Is.True);
                Assert.That(g.SkipMini(),Is.True);
                if(round==3){
                    Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Finished));
                    Assert.That(g.View.Round,Is.EqualTo(3));
                    Assert.That(g.View.GoalMet,Is.False);
                    Assert.That(g.View.MiniRanks.OrderBy(x=>x),Is.EqualTo(new[]{1,2}));
                    Assert.That(g.View.Players.Select(p=>p.Gifts.Length+(p.HasBox?1:0)+(p.Item==SupplyItem.None?0:1)),Is.EqualTo(counts));
                }
            }
        }
        [Test] public void MinigameOnlyFinishesAtConfiguredRoundAndCarriesCharacter()
        {
            var g=new SupplyGame(1954);
            g.Start(new[]{"An","Bình"},new[]{true,true},new SupplyRoomRules{Rounds=3,MiniOnly=true},new[]{4,2});
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Minigame));
            Assert.That(g.ViewFor(1).Players[0].Character,Is.EqualTo(4));
            int seats=0;
            while(g.View.Phase==SupplyPhase.Minigame&&seats<10){
                int who=g.View.Active;
                g.MiniReady(who,10+seats*4);
                g.PressMini(who,g.View.MiniStart+SupplyGame.MiniDuration*g.View.MiniTarget);
                seats++;
            }
            Assert.That(seats,Is.EqualTo(6));
            Assert.That(g.View.Round,Is.EqualTo(3));
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Finished));
            Assert.That(g.View.Players[0].MiniTotal,Is.EqualTo(300000));
        }

        [Test] public void NamRomRoomPresetChangesLiveTileRole()
        {
            var g=new SupplyGame(1954,()=>2);
            g.Start(new[]{"An","Bình"},new[]{true,true},new SupplyRoomRules{Map=1,Rounds=5});
            Assert.That(g.ViewFor(1).MapId,Is.EqualTo(1));
            Assert.That(g.ViewFor(1).RoundLimit,Is.EqualTo(5));
            Assert.That(g.View.Tile(2),Is.EqualTo(SupplyTile.Mud));
            g.Command(0,SupplyMove.Roll);
            g.StepAutomatic();g.StepAutomatic();
            Assert.That(g.View.Players[0].Slow,Is.EqualTo(1));
        }

        [Test] public void HazardCostsOneHeartAndZeroReturnsHomeWithoutLosingRice()
        {
            var g=Game(1);var p=g.View.Players[0];
            p.Node=5;p.Health=2;
            Assert.That(g.Command(0,SupplyMove.Roll),Is.True);
            Assert.That(g.StepAutomatic(),Is.True);
            Assert.That(p.Health,Is.EqualTo(1));
            Assert.That(g.View.RescuePending,Is.False);
            Assert.That(g.ViewFor(1).Players[0].Health,Is.Zero);
            g.View.Active=0;g.View.Phase=SupplyPhase.Roll;p.Node=5;p.Cargo=2;p.Item=SupplyItem.Sand;
            g.Command(0,SupplyMove.Roll);g.StepAutomatic();
            Assert.That(g.View.RescuePending,Is.True);
            Assert.That(g.Command(0,SupplyMove.PlaceSand),Is.False);
            Assert.That(g.Command(0,SupplyMove.End),Is.True);
            Assert.That(p.Node,Is.EqualTo(SupplyMap.HomeNode));
            Assert.That(p.Health,Is.EqualTo(SupplyMap.MaxHealth));
            Assert.That(p.Cargo,Is.EqualTo(2));
            Assert.That(g.View.Active,Is.EqualTo(1));
        }

        [Test] public void WalkingPastHazardDoesNotCostHearts()
        {
            var g=Game(2);var p=g.View.Players[0];p.Node=5;
            g.Command(0,SupplyMove.Roll);
            g.StepAutomatic();
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Walking));
            g.StepAutomatic();
            Assert.That(p.Node,Is.EqualTo(7));
            Assert.That(p.Health,Is.EqualTo(SupplyMap.MaxHealth));
            Assert.That(g.View.BurstSerial,Is.Zero);
        }

        [Test] public void BasinBranchesSeparateInSpaceAndDontRejoinInsideOneRoll()
        {
            var board=SupplyGeometry.Cells;
            Assert.That(board.Max(x=>x.X)-board.Min(x=>x.X),Is.GreaterThanOrEqualTo(100));
            Assert.That(board.Max(x=>x.Z)-board.Min(x=>x.Z),Is.GreaterThanOrEqualTo(85));
            for(int root=0;root<SupplyMap.CellCount;root++){
                var paths=SupplyMap.Next[root];
                if(paths.Length!=2)continue;
                Assert.That(SupplyGeometry.Distance(paths[0],paths[1]),Is.GreaterThanOrEqualTo(7.5));
                var a=SupplyGeometry.BranchTrace(root,paths[0],6,out _);
                var b=SupplyGeometry.BranchTrace(root,paths[1],6,out _);
                Assert.That(a.Intersect(b),Is.Empty,$"Fork {root} merges before two routes form distinct choices");
            }
        }

        [Test] public void JunctionPreviewSeparatesShortAndOuterBranches()
        {
            Assert.That(SupplyGeometry.BranchTrace(4,5,3,out bool shortDecision),Is.EqualTo(new[]{5,6,7}));
            Assert.That(shortDecision,Is.False);
            Assert.That(SupplyRoomRules.Tile(0,7),Is.EqualTo(SupplyTile.Tools));
            Assert.That(SupplyGeometry.BranchTrace(4,50,3,out bool outerDecision),Is.EqualTo(new[]{50,51,52}));
            Assert.That(outerDecision,Is.False);
            Assert.That(SupplyRoomRules.Tile(0,52),Is.EqualTo(SupplyTile.Mud));
            Assert.That(SupplyGeometry.BranchTrace(15,16,3,out bool secondFork),Is.EqualTo(new[]{16}));
            Assert.That(secondFork,Is.True);
            Assert.That(SupplyGeometry.BranchTrace(4,13,3,out _),Is.Empty);
        }

        [Test] public void RollsOnlyOnceAndMustFollowConnectedBranch(){
            var g=Game();Assert.That(g.Command(1,SupplyMove.Roll),Is.False);
            Assert.That(g.Command(0,SupplyMove.Roll),Is.True);Assert.That(g.Command(0,SupplyMove.Roll),Is.False);
            g.StepAutomatic();g.StepAutomatic();
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Fork));
            Assert.That(g.View.Left,Is.EqualTo(2));
            Assert.That(g.Command(0,SupplyMove.Branch,14),Is.False);
            Assert.That(g.Command(0,SupplyMove.Branch,3),Is.True);
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Walking));
            Assert.That(g.StepAutomatic(),Is.True);
            Assert.That(g.View.Players[0].Node,Is.EqualTo(4));
            Assert.That(g.View.Left,Is.Zero);
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Action));
            Assert.That(g.Command(0,SupplyMove.End),Is.True);
            Assert.That(g.View.Players[0].Node,Is.EqualTo(4));
        }
        [Test] public void BicycleCapacityAndDeliveryAreOneAction(){
            var g=Game();var v=g.View;var p=v.Players[0];
            v.Phase=SupplyPhase.Action;p.Item=SupplyItem.Bicycle;p.Node=5;
            Assert.That(g.Command(0,SupplyMove.TakeRice),Is.True);
            Assert.That(p.Cargo,Is.EqualTo(2));Assert.That(g.Command(0,SupplyMove.TakeRice),Is.False);
            v.Active=0;v.Phase=SupplyPhase.Action;p.Node=8;
            Assert.That(g.Command(0,SupplyMove.Deliver),Is.True);
            Assert.That(v.Delivered,Is.EqualTo(2));Assert.That(p.Delivered,Is.EqualTo(2));Assert.That(p.Cargo,Is.Zero);
            Assert.That(g.Command(0,SupplyMove.Deliver),Is.False);
        }
        [Test] public void SlowAlwaysLeavesOneStepAndCannotBeStacked(){
            var g=Game(1);var v=g.View;
            v.Phase=SupplyPhase.Action;v.Players[0].Item=SupplyItem.Priority;
            Assert.That(g.Command(0,SupplyMove.Slow,1),Is.True);
            Assert.That(v.Players[1].Immunity,Is.EqualTo(1));
            Assert.That(g.Command(1,SupplyMove.Roll),Is.True);
            Assert.That(v.Left,Is.EqualTo(1));
            Assert.That(v.Players[1].Slow,Is.Zero);
            g.StepAutomatic();g.Command(1,SupplyMove.End);
            Assert.That(v.Players[1].Immunity,Is.Zero);
        }
        [Test] public void SendRestRequiresSharedTileAndNeverDropsGoods(){
            var g=Game();var v=g.View;v.Phase=SupplyPhase.Action;
            var a=v.Players[0];var b=v.Players[1];a.Item=SupplyItem.RestChit;b.Node=2;
            Assert.That(g.Command(0,SupplyMove.SendRest,1),Is.False);
            a.Node=1;b.Node=1;b.Cargo=1;
            Assert.That(g.Command(0,SupplyMove.SendRest,1),Is.True);
            Assert.That(b.Node,Is.EqualTo(SupplyMap.HomeNode));Assert.That(b.Cargo,Is.EqualTo(1));
            Assert.That(v.Active,Is.EqualTo(1));Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Roll));
        }
        [Test] public void BasinHas60ReachableCellsAndTenDistinctForks()
        {
            Assert.That(SupplyMap.Tiles.Length,Is.EqualTo(60));
            Assert.That(SupplyMap.Next.Length,Is.EqualTo(SupplyMap.CellCount));
            Assert.That(SupplyMap.Next.Count(n=>n.Length==2),Is.EqualTo(10));
            Assert.That(SupplyMap.Next.All(n=>n.Length is 1 or 2),Is.True);
            Assert.That(SupplyMap.Tiles.Count(t=>t==SupplyTile.Depot),Is.GreaterThanOrEqualTo(6));
            Assert.That(SupplyMap.Tiles.Count(t=>t==SupplyTile.Delivery),Is.GreaterThanOrEqualTo(6));
            for(int node=0;node<SupplyMap.CellCount;node++){
                var visited=new HashSet<int>{node};
                var queue=new Queue<int>();
                queue.Enqueue(node);
                while(queue.Count>0){
                    int at=queue.Dequeue();
                    foreach(int next in SupplyMap.Next[at]){
                        Assert.That(next,Is.InRange(0,SupplyMap.CellCount-1));
                        Assert.That(next,Is.Not.EqualTo(at));
                        if(visited.Add(next))queue.Enqueue(next);
                    }
                }
                Assert.That(visited.Count,Is.EqualTo(SupplyMap.CellCount),$"Starting at {node}");
            }
        }

        [Test] public void LinkedWestBranchCanRejoinMainWithoutTakingExtraSteps()
        {
            var g=Game(3);
            g.View.Players[0].Node=31;
            Assert.That(g.Command(0,SupplyMove.Roll),Is.True);
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Fork));
            Assert.That(g.Command(0,SupplyMove.Branch,36),Is.True);
            Assert.That(g.StepAutomatic(),Is.True);
            Assert.That(g.View.Players[0].Node,Is.EqualTo(37));
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Fork));
            Assert.That(g.Command(0,SupplyMove.Branch,39),Is.True);
            Assert.That(g.View.Left,Is.Zero);
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Action));
        }

        [Test] public void SeatCapRejectsSevenAndAllSixGetTheSameNumberOfTurns()
        {
            var g=new SupplyGame(12,()=>3);
            Assert.Throws<System.ArgumentException>(()=>g.Start(new string[7],new bool[7]));
            g.Start(new string[6],new bool[6]);
            var rolls=new int[6];
            for(int i=0;i<1200&&g.View.Phase!=SupplyPhase.Finished;i++){
                if(g.View.Phase==SupplyPhase.Roll)rolls[g.View.Active]++;
                if(!g.StepAutomatic())g.Bot();
            }
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Finished));
            Assert.That(rolls.All(n=>n==g.View.Round),Is.True);
        }

        [Test] public void LanSnapshotsRevealInventoryOnlyToRecipientDuringTheirTurn()
        {
            var g=Game();
            var v=g.View; v.Phase=SupplyPhase.Action;
            var first=v.Players[0];var second=v.Players[1];
            first.Item=SupplyItem.Priority;first.Cargo=2;first.Delivered=2;
            second.Item=SupplyItem.Bicycle;second.Cargo=1;second.Immunity=0;
            var mine=g.ViewFor(0);var other=g.ViewFor(1);
            Assert.That(mine.Players[0].Cargo,Is.EqualTo(2));
            Assert.That(mine.Players[0].Item,Is.EqualTo(SupplyItem.Priority));
            Assert.That(mine.PrivateTargetMask & (1<<1),Is.Not.Zero);
            Assert.That(mine.Players[1].Item,Is.EqualTo(SupplyItem.None));
            Assert.That(other.Players.All(x=>x.Item==SupplyItem.None&&x.Cargo==0),Is.True);
            Assert.That(other.Players[0].Delivered,Is.EqualTo(2));
            Assert.That(other.PrivateTargetMask,Is.Zero);
            Assert.That(g.Command(0,SupplyMove.End),Is.True);
            Assert.That(g.ViewFor(0).Players[0].Cargo,Is.Zero);
            Assert.That(g.ViewFor(1).Players[1].Item,Is.EqualTo(SupplyItem.Bicycle));
            v.Phase=SupplyPhase.Finished;
            Assert.That(g.ViewFor(1).Players[1].Item,Is.EqualTo(SupplyItem.None));
            Assert.That(second.Item,Is.EqualTo(SupplyItem.Bicycle));
        }

        [Test] public void LandingEffectIsStampedOnlyOnTheFinalStep()
        {
            var g=Game(2);
            g.Command(0,SupplyMove.Roll);
            g.StepAutomatic();
            Assert.That(g.View.LandingSerial,Is.Zero);
            g.StepAutomatic();
            Assert.That(g.View.LandingSerial,Is.EqualTo(1));
            Assert.That(g.View.LandingNode,Is.EqualTo(2));
        }
        [Test] public void RegularLootIsUniformPoolAndNeverABox(){
            var expected=new[]{SupplyItem.Bicycle,SupplyItem.Priority,SupplyItem.Sand,SupplyItem.Swap,SupplyItem.Plank,SupplyItem.Pull};
            for(int i=0;i<expected.Length;i++){
                int draw=i;
                var g=new SupplyGame(14,()=>2,(a,b)=>draw);
                g.Start(new[]{"An","Bình"},new[]{true,true});
                g.Command(0,SupplyMove.Roll);g.StepAutomatic();g.StepAutomatic();
                Assert.That(g.View.Players[0].Node,Is.EqualTo(2));
                Assert.That(g.View.Players[0].Item,Is.EqualTo(expected[i]));
                Assert.That(g.View.Players[0].HasBox,Is.False);
            }
        }

        [Test] public void PassingThroughToolsAndStoppedBySandCannotDraw(){
            var g=new SupplyGame(5,()=>4,(a,b)=>0);
            g.Start(new[]{"An","Bình"},new[]{true,true});
            var v=g.View;v.Traps=1L<<2;
            g.Command(0,SupplyMove.Roll);g.StepAutomatic();g.StepAutomatic();
            Assert.That(v.Players[0].Node,Is.EqualTo(2));Assert.That(v.ForcedStop,Is.True);Assert.That(v.Traps,Is.Zero);
            Assert.That(v.Players[0].Item,Is.EqualTo(SupplyItem.None));
            Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Action));
            var next=v.Players[1];next.Item=SupplyItem.Plank;
            v.Traps=1L<<2;g.Command(0,SupplyMove.End);
            g.Command(1,SupplyMove.Roll);g.StepAutomatic();g.StepAutomatic();
            Assert.That(next.Item,Is.EqualTo(SupplyItem.None));Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Fork));
            Assert.That(v.Left,Is.EqualTo(2));
        }

        [Test] public void RangedPullAllowsParallelLaneButDoesNotCrossRiver(){
            Assert.That(SupplyGeometry.InRange(11,36),Is.True);
            Assert.That(SupplyGeometry.InRange(10,14),Is.False);
            int dest=SupplyGeometry.PullDestination(11,36);
            Assert.That(dest,Is.Not.EqualTo(-1));
            Assert.That(SupplyGeometry.Distance(11,dest),Is.LessThan(SupplyGeometry.Distance(11,36)));
            Assert.That(SupplyGeometry.PullDestination(21,20),Is.Not.EqualTo(21));
            var g=Game();var v=g.View;v.Phase=SupplyPhase.Action;
            v.Players[0].Node=11;v.Players[0].Item=SupplyItem.Pull;v.Players[1].Node=36;
            Assert.That(g.ViewFor(0).PrivatePull[1],Is.EqualTo(dest));
            Assert.That(g.ViewFor(1).PrivatePull,Is.Empty);
            Assert.That(g.Command(0,SupplyMove.Pull,1),Is.True);
            Assert.That(v.Players[1].Node,Is.EqualTo(dest));Assert.That(v.Players[1].Cargo,Is.EqualTo(1));
        }

        [Test] public void BoxEligibleOnlyForRandomFirstPlaceRewardFromRoundThree(){
            var g=new SupplyGame(55,()=>2,(a,b)=>1);g.Start(new[]{"An","Bình"},new[]{true,true});
            var v=g.View;
            for(int round=1;round<=2;round++){
                v.Active=1;v.Phase=SupplyPhase.Action;g.Command(1,SupplyMove.End);
                Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Minigame));
                for(int i=0;i<2;i++){
                    g.MiniReady(i,10+i*6);g.PressMini(i,v.MiniStart+SupplyGame.MiniDuration*(i==0?v.MiniTarget:.08f));
                }
                Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Roll));
                Assert.That(v.Players.All(p=>!p.HasBox),Is.True);
            }
            v.Active=1;v.Phase=SupplyPhase.Action;g.Command(1,SupplyMove.End);
            Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Minigame));Assert.That(v.Round,Is.EqualTo(3));
            Assert.That(g.MiniReady(1,40),Is.False);
            g.MiniReady(0,40);
            Assert.That(g.PressMini(0,v.MiniStart-.1),Is.False);
            g.PressMini(0,v.MiniStart+SupplyGame.MiniDuration*v.MiniTarget);
            g.MiniReady(1,60);g.PressMini(1,v.MiniStart+.01);
            Assert.That(v.MiniWinner,Is.Zero);Assert.That(v.MiniWinnerRound,Is.EqualTo(3));
            Assert.That(v.Round,Is.EqualTo(4));
            Assert.That(g.ViewFor(0).Players[0].HasBox,Is.True);
            Assert.That(g.ViewFor(1).Players[0].HasBox,Is.False);
            v.Phase=SupplyPhase.Action;g.Command(0,SupplyMove.OpenBox);
            Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Flight));
            Assert.That(g.Command(0,SupplyMove.ChooseFlight,SupplyMap.CellCount),Is.False);
            Assert.That(g.Command(0,SupplyMove.ChooseFlight,49),Is.True);
            Assert.That(v.Players[0].Node,Is.EqualTo(49));
            Assert.That(v.FlightSerial,Is.EqualTo(1));
            Assert.That(v.LandingSerial,Is.Zero);
            Assert.That(v.Active,Is.EqualTo(1));
        }

        [Test] public void BadBoxReturnsHomeLosesCargoButKeepsScore(){
            var g=new SupplyGame(55,()=>2,(a,b)=>0);g.Start(new[]{"An","Bình"},new[]{true,true});
            var v=g.View;var p=v.Players[0];
            p.HasBox=true;p.Node=34;p.Cargo=2;p.Delivered=3;v.Delivered=3;v.Phase=SupplyPhase.Action;
            Assert.That(g.Command(0,SupplyMove.OpenBox),Is.True);
            Assert.That(p.Node,Is.Zero);Assert.That(p.Cargo,Is.Zero);Assert.That(p.Delivered,Is.EqualTo(3));
            Assert.That(p.HasBox,Is.False);Assert.That(v.Active,Is.EqualTo(1));
        }

        [Test] public void RankRewardsDrawRandomlyAndFourthStartsInSeven(){
            foreach(int round in new[]{6,7}){
                var g=new SupplyGame(71,()=>3,(lo,hi)=>hi-1);
                g.Start(new[]{"A","B","C","D","E","F"},new[]{true,true,true,true,true,true});
                var v=g.View;v.Round=round;v.Active=5;v.Phase=SupplyPhase.Action;
                g.Command(5,SupplyMove.End);
                for(int i=0;i<6;i++){
                    g.MiniReady(i,100+5*i);
                    g.PressMini(i,v.MiniStart+SupplyGame.MiniDuration*(v.MiniTarget-.06f*i));
                }
                Assert.That(v.MiniRanks,Is.EqualTo(new[]{1,2,3,4,5,6}));
                Assert.That(v.Players[0].HasBox,Is.False);
                Assert.That(v.Players[0].Item,Is.EqualTo(SupplyItem.Plank));
                Assert.That(v.Players[1].Item,Is.EqualTo(SupplyItem.Pull));
                Assert.That(v.Players[2].Item,Is.EqualTo(SupplyItem.Pull));
                Assert.That(v.Players[3].Item,Is.EqualTo(round==7?SupplyItem.Pull:SupplyItem.None));
                Assert.That(v.Players[4].Item,Is.EqualTo(SupplyItem.None));
            }
        }

        [Test] public void FirstCanWinTwoButOthersOnlyOneIntoPrivateQueue(){
            var g=new SupplyGame(14,()=>3,(lo,hi)=>0);
            g.Start(new[]{"A","B","C","D"},new[]{true,true,true,true});
            var v=g.View;v.Round=7;v.Active=3;v.Phase=SupplyPhase.Action;
            v.Players[0].HasBox=true;
            foreach(var p in v.Players)p.Item=SupplyItem.Priority;
            g.Command(3,SupplyMove.End);
            for(int i=0;i<4;i++){
                g.MiniReady(i,30+i*4);
                g.PressMini(i,v.MiniStart+SupplyGame.MiniDuration*(v.MiniTarget-.06f*i));
            }
            Assert.That(v.Players[0].Gifts.Length,Is.EqualTo(2));
            Assert.That(v.Players.Skip(1).All(p=>p.Gifts.Length==1),Is.True);
            Assert.That(g.ViewFor(1).Players.All(p=>p.Gifts.Length==0),Is.True);
            Assert.That(g.ViewFor(0).Players[0].Gifts.Length,Is.EqualTo(2));
            v.Phase=SupplyPhase.Action;
            Assert.That(g.Command(0,SupplyMove.ClaimGift),Is.True);
            Assert.That(v.Players[0].Gifts.Length,Is.EqualTo(1));
        }

        [Test] public void AllSixBotsCompleteAMatchAndScoresReconcile(){
            var g=new SupplyGame(23);
            g.Start(new[]{"An","Bình","Cúc","Dũng","Em","Giang"},new bool[6]);
            for(int i=0;i<1000&&g.View.Phase!=SupplyPhase.Finished;i++){
                if(!g.StepAutomatic())g.Bot();
            }
            Assert.That(g.View.Phase,Is.EqualTo(SupplyPhase.Finished));
            Assert.That(g.View.Round,Is.InRange(1,SupplyMap.MaxRounds));
            Assert.That(g.View.Delivered,Is.EqualTo(g.View.Players.Sum(p=>p.Delivered)));
            Assert.That(g.View.Delivered,Is.GreaterThan(0));
        }
    }
}







