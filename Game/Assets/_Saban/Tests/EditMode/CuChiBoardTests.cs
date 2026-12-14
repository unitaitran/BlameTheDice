using System.Linq;
using NUnit.Framework;
using Saban.Core;
using Saban.Combat;
using UnityEngine;

namespace Saban.Tests
{
    public sealed class CuChiBoardTests
    {
        private const int Map=SupplyRoomRules.CuChiMap;
        private static SupplyGame Game(int seats=2,bool folk=false){
            var game=new SupplyGame(1972,()=>1);
            game.Start(Enumerable.Range(0,seats).Select(i=>"Player "+i).ToArray(),new bool[seats],
                new SupplyRoomRules{Map=Map,Rounds=9},folk:folk);
            return game;
        }

        [Test]
        public void CutawayPetalsStaySeparateAndMissEveryUnrelatedTile(){
            var cells=SupplyGeometry.BoardCells(Map).Select(p=>new Vector2(p.X,p.Z)).ToArray();
            var curves=Enumerable.Range(0,cells.Length).SelectMany(a=>
                SupplyRoomRules.AllNext(Map,a).Select(b=>
                    (a,b,path:ValleyArt.MuseumCourse(cells,a,b)))).ToArray();
            // Distances are evaluated on the actual arc samples used for movement.
            // Compare independent strokes, not the shared throats of a fork.
            float clearance=float.PositiveInfinity;
            for(int i=0;i<curves.Length;i++){
                var (a,b,path)=curves[i];
                Assert.That(path.First(),Is.EqualTo(cells[a]));
                Assert.That(path.Last(),Is.EqualTo(cells[b]));
                foreach(var p in path)
                    for(int j=0;j<cells.Length;j++)if(j!=a&&j!=b)
                        clearance=Mathf.Min(clearance,(p-cells[j]).sqrMagnitude);
                for(int j=0;j<i;j++){
                    var other=curves[j];
                    if(a==other.a||b==other.a||a==other.b||b==other.b)continue;
                    foreach(var p in path)foreach(var q in other.path)
                        clearance=Mathf.Min(clearance,(p-q).sqrMagnitude);
                }
            }
            Assert.That(Mathf.Sqrt(clearance),Is.GreaterThan(3.1f));
        }
        [TestCase(1,3)]
        [TestCase(2,6)]
        [TestCase(3,5)]
        [TestCase(9,5)]
        public void SpotlightDoesNotChangeTopologyAndForksStayDifferent(int round,int mask){
            Assert.That(SupplyRoomRules.SpotlightForRound(round),Is.EqualTo(mask));
            var cells=SupplyGeometry.BoardCells(Map);
            Assert.That(cells.Distinct().Count(),Is.EqualTo(60));
            var links=Enumerable.Range(0,60).Select(i=>SupplyRoomRules.Next(Map,i,round)).ToArray();
            int[] Reach(int start,int steps){
                var ends=new[]{start};
                for(int i=0;i<steps;i++)ends=ends.SelectMany(n=>links[n]).Distinct().ToArray();
                return ends;
            }
            for(int n=0;n<60;n++){
                Assert.That(links[n],Is.EqualTo(SupplyRoomRules.AllNext(Map,n)));
                Assert.That(links[n],Does.Contain((n+1)%60)); // Always one full directed ring.
                if(links[n].Length<2)continue;
                Assert.That(SupplyRoomRules.Tile(Map,links[n][0])==SupplyRoomRules.Tile(Map,links[n][1])&&
                    SupplyRoomRules.ArchiveAt(Map,links[n][0])==SupplyRoomRules.ArchiveAt(Map,links[n][1]),Is.False);
                for(int hops=0;hops<6;hops++)
                    Assert.That(Reach(links[n][0],hops).Intersect(Reach(links[n][1],hops)),Is.Empty);
            }
            Assert.That(links.Sum(x=>x.Length),Is.EqualTo(66));
        }

        [Test]
        public void GalleryAndGardenHaveDifferentElevationsWithTwoContinuousRamps(){
            Assert.That(SupplyGeometry.CuChiWalkHeight(15),Is.EqualTo(2.2f).Within(.01f));
            Assert.That(SupplyGeometry.CuChiWalkHeight(45),Is.EqualTo(-2.2f).Within(.01f));
            foreach(int start in new[]{28,58})for(int i=0;i<3;i++){
                int a=(start+i)%60,b=(a+1)%60;
                var cells=SupplyGeometry.BoardCells(Map);
                float dx=cells[a].X-cells[b].X,dz=cells[a].Z-cells[b].Z;
                float dist=(float)System.Math.Sqrt(dx*dx+dz*dz);
                float dy=System.Math.Abs(SupplyGeometry.CuChiWalkHeight(a)-SupplyGeometry.CuChiWalkHeight(b));
                Assert.That(dy/dist,Is.InRange(.001f,.21f));
            }
            var game=Game(seats:6);
            Assert.That(game.View.Players.Select(p=>p.Node),Is.EqualTo(new[]{3,33,14,44,25,55}));
        }

        [Test]
        public void LitAndUnlitDesksBothAcceptFullShowcaseButOnlyLitGrantsPublicMark(){
            var game=Game();var v=game.View;var a=v.Players[0];var b=v.Players[1];
            Assert.That(v.SpotlightMask,Is.EqualTo(3));
            Assert.That(game.ViewFor(1).SpotlightMask,Is.EqualTo(3));
            v.Phase=SupplyPhase.Action;a.Node=7;a.ArchiveKinds=7;
            Assert.That(game.ViewFor(1).Players[0].ArchiveKinds,Is.Zero);
            Assert.That(game.CanAct(0,SupplyMove.PlaceSand),Is.False);
            Assert.That(game.Command(0,SupplyMove.Deliver),Is.True);
            Assert.That(a.ArchiveKinds,Is.Zero);
            Assert.That(game.ViewFor(1).Players[0].LampMarks,Is.EqualTo(1));
            Assert.That(game.Command(0,SupplyMove.Deliver),Is.False);
            v.Phase=SupplyPhase.Action;b.Node=22;b.ArchiveKinds=7;
            Assert.That(game.Command(1,SupplyMove.Deliver),Is.True);
            Assert.That(b.Delivered,Is.EqualTo(1));
            Assert.That(b.LampMarks,Is.Zero);
            Assert.That(v.SpotlightMask,Is.EqualTo(3)); // Still the first round, now at its minigame.
            game.SkipMini();game.SkipMini();
            Assert.That(v.SpotlightMask,Is.EqualTo(6));
        }

        [Test]
        public void AnUnlitCollectionStillAwardsItsCardOnLanding(){
            var game=Game();var v=game.View;v.Players[0].Node=1;
            Assert.That(v.SpotlightMask&4,Is.Zero);
            Assert.That(game.Command(0,SupplyMove.Roll),Is.True);
            Assert.That(game.StepAutomatic(),Is.True);
            Assert.That(v.Players[0].ArchiveKinds,Is.EqualTo(4));
            Assert.That(game.ViewFor(1).Players[0].ArchiveKinds,Is.Zero);
        }

        [Test]
        public void ShowcaseCountsOutrankLampsWhichOutrankHeldCardsWithSharedTies(){
            var game=Game(seats:4,folk:true);var v=game.View;v.Round=9;
            var p=v.Players;
            p[0].Delivered=1;p[0].LampMarks=1;p[0].ArchiveKinds=7; // Held cards cannot overtake one complete showcase.
            p[1].Delivered=2;p[1].LampMarks=0;p[1].ArchiveKinds=7; // Held cards cannot overtake an equal-score Lamp.
            p[2].Delivered=2;p[2].LampMarks=1;p[2].ArchiveKinds=1;
            p[3].Delivered=2;p[3].LampMarks=1;p[3].ArchiveKinds=2;
            v.Delivered=7;
            for(int i=0;i<4;i++){v.Phase=SupplyPhase.Action;Assert.That(game.Command(i,SupplyMove.End),Is.True);}
            for(int i=0;i<4;i++)Assert.That(game.SkipMini(),Is.True);
            Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Finished));
            Assert.That(v.ArchiveWinnerMask,Is.EqualTo((1<<2)|(1<<3)));
            Assert.That(game.ViewFor(0).Players.All(x=>x.ArchiveKinds==0),Is.True);
        }
    }
}
