using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Saban.Core;
using Saban.Combat;
using UnityEngine;

namespace Saban.Tests
{
    public sealed class BachDangBoardTests
    {
        private const int Map=SupplyRoomRules.BachDangMap;
        private static SupplyGame Game(){
            var game=new SupplyGame(938,()=>1);
            game.Start(new[]{"An","Binh"},new[]{true,true},new SupplyRoomRules{Map=Map});
            return game;
        }

        [TestCase(1)]
        [TestCase(2)]
        public void TideBoardHasSixtyDistinctTilesWithoutStrandingAnyone(int round){
            var cells=SupplyGeometry.BoardCells(Map);
            Assert.That(cells.Distinct().Count(),Is.EqualTo(60));
            for(int from=0;from<cells.Length;from++){
                var seen=new HashSet<int>{from};
                var q=new Queue<int>();q.Enqueue(from);
                while(q.Count>0){
                    int[] next=SupplyRoomRules.Next(Map,q.Dequeue(),round);
                    Assert.That(next,Is.Not.Empty);
                    foreach(int n in next){
                        Assert.That(n,Is.InRange(0,59));
                        if(seen.Add(n))q.Enqueue(n);
                    }
                }
                Assert.That(seen.Count,Is.EqualTo(60),$"Reachability from {from}, round {round}");
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void BankWalksHaveRealChoicesEvenWithoutTheTideShortcut(int round){
            var cells=SupplyGeometry.BoardCells(Map);
            var crossings=new List<(int,int)>();
            foreach(bool west in new[]{true,false}){
                int choices=0;
                for(int i=0;i<cells.Length;i++){
                    if((cells[i].X<0)!=west)continue;
                    var next=SupplyRoomRules.Next(Map,i,round);
                    if(next.Length>1)choices++;
                    foreach(int j in next)if((cells[j].X<0)!=west)crossings.Add((i,j));
                }
                Assert.That(choices,Is.GreaterThanOrEqualTo(5),"Each continuous bank needs its own decisions.");
            }
            CollectionAssert.AreEquivalent(new[]{(0,15),(34,45),round==1?(13,18):(33,46)},crossings);
        }

        [Test]
        public void WindingLanesAreSeparatedAndDoNotCrossUnrelatedTiles(){
            var cells=SupplyGeometry.BoardCells(Map).Select(c=>new Vector2(c.X,c.Z)).ToArray();
            var lanes=new List<(int a,int b,Vector2[] points)>();
            for(int i=0;i<cells.Length;i++){
                for(int k=0;k<i;k++)Assert.That(Vector2.Distance(cells[i],cells[k]),Is.GreaterThan(6f),$"Tiles {i}/{k}");
                foreach(int j in SupplyRoomRules.AllNext(Map,i)){
                    var course=ValleyArt.EstuaryCourse(cells,i,j);
                    Assert.That(course[0],Is.EqualTo(cells[i]));
                    Assert.That(course[course.Length-1],Is.EqualTo(cells[j]));
                    for(int k=1;k<course.Length;k++)
                        Assert.That((course[k]-course[k-1]).sqrMagnitude,Is.LessThan(.36f));
                    foreach(var lane in lanes){
                        if(lane.a==i||lane.a==j||lane.b==i||lane.b==j)continue;
                        float nearest=float.MaxValue;
                        foreach(var p in course)foreach(var q in lane.points)
                            nearest=Mathf.Min(nearest,(p-q).sqrMagnitude);
                        Assert.That(nearest,Is.GreaterThan(4.5f*4.5f),$"{i}→{j} overlaps {lane.a}→{lane.b}");
                    }
                    lanes.Add((i,j,course));
                }
            }
        }

        [TestCase(1,13,18,33,46)]
        [TestCase(2,33,46,13,18)]
        public void HostAndPreviewAgreeAboutTide(int round,int openFork,int openMove,int closedFork,int closedMove){
            var game=Game();var view=game.View;
            view.Round=round;view.Phase=SupplyPhase.Fork;view.Left=1;
            view.Players[0].Node=closedFork;
            Assert.That(game.Command(0,SupplyMove.Branch,closedMove),Is.False);
            Assert.That(view.Left,Is.EqualTo(1));
            Assert.That(SupplyGeometry.BranchTrace(Map,round,closedFork,closedMove,1,out _),Is.Empty);
            Assert.That(SupplyRoomRules.AllNext(Map,closedFork),Does.Contain(closedMove));
            view.Players[0].Node=openFork;
            Assert.That(SupplyGeometry.BranchTrace(Map,round,openFork,openMove,1,out _),Is.EqualTo(new[]{openMove}));
            Assert.That(game.Command(0,SupplyMove.Branch,openMove),Is.True);
            Assert.That(view.Players[0].Node,Is.EqualTo(openMove));
            Assert.That(game.ViewFor(1).Next(openFork),Does.Contain(openMove));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void BranchDestinationsRemainDifferentForEveryDieDistance(int round){
            int[] Reach(int start,int steps){
                var nodes=new[]{start};
                for(int i=0;i<steps;i++)nodes=nodes.SelectMany(node=>SupplyRoomRules.Next(Map,node,round)).Distinct().ToArray();
                return nodes;
            }
            for(int n=0;n<60;n++){
                var exits=SupplyRoomRules.Next(Map,n,round);
                if(exits.Length<2)continue;
                for(int d=0;d<6;d++)
                    Assert.That(Reach(exits[0],d).Intersect(Reach(exits[1],d)),Is.Empty,$"Fork {n}, {d+1} steps");
            }
        }

        [Test]
        public void DifferentCratesCountOnceAndCargoRemainsPrivate(){
            var game=Game();var view=game.View;var a=view.Players[0];var b=view.Players[1];
            Assert.That(view.Goal,Is.EqualTo(3));
            Assert.That(a.Cargo,Is.Zero);
            a.Node=3;a.Item=SupplyItem.Bicycle;
            view.Phase=SupplyPhase.Action;
            Assert.That(game.Command(0,SupplyMove.TakeRice),Is.True);
            view.Active=0;view.Phase=SupplyPhase.Action;a.Node=12;
            Assert.That(game.CanAct(0,SupplyMove.TakeRice),Is.False);
            a.Node=16;
            Assert.That(game.Command(0,SupplyMove.TakeRice),Is.True);
            view.Active=0;view.Phase=SupplyPhase.Action;
            Assert.That(game.ViewFor(0).Players[0].CargoKinds,Is.EqualTo(3));
            Assert.That(game.ViewFor(1).Players[0].CargoKinds,Is.Zero);
            a.Node=48;
            Assert.That(game.Command(0,SupplyMove.Deliver),Is.True);
            Assert.That(view.Delivered,Is.EqualTo(2));
            Assert.That(game.ViewFor(1).DeliveredKinds,Is.EqualTo(3));
            b.Cargo=1;b.CargoKinds=1;b.Node=53;view.Phase=SupplyPhase.Action;
            Assert.That(game.Command(1,SupplyMove.Deliver),Is.False);
            b.Node=36;
            Assert.That(game.Command(1,SupplyMove.TakeRice),Is.True,"Replacement at a depot remains possible after another player delivered the same kind.");
            b.Node=57;view.Active=1;view.Phase=SupplyPhase.Action;
            Assert.That(game.Command(1,SupplyMove.Deliver),Is.True);
            Assert.That(view.DeliveredKinds,Is.EqualTo(7));
            Assert.That(view.GoalMet,Is.True);
        }

        [Test]
        public void ItemsDoNotMovePlayersAcrossTheWater(){
            Assert.That(SupplyGeometry.InRange(Map,0,15),Is.False);
            Assert.That(SupplyGeometry.PullDestination(Map,0,15),Is.EqualTo(-1));
            Assert.That(SupplyGeometry.InRange(Map,0,1),Is.True);
            Assert.That(SupplyGeometry.PullDestination(Map,0,1),Is.EqualTo(0));
        }
    }
}
