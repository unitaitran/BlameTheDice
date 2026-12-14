using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Saban.Core;
using Saban.Combat;
using UnityEngine;

namespace Saban.Tests
{
    public sealed class QuangTriBoardTests
    {
        private const int Map=SupplyRoomRules.QuangTriMap;
        private static SupplyGame Game(int dice=1,bool folk=false,int seats=2){
            var game=new SupplyGame(1972,()=>dice);
            game.Start(Enumerable.Range(0,seats).Select(i=>"Player "+i).ToArray(),
                Enumerable.Repeat(true,seats).ToArray(),new SupplyRoomRules{Map=Map,Rounds=8},folk:folk);
            return game;
        }

        [TestCase(2,12)]
        [TestCase(3,10)]
        public void EachWeatherKeepsAllGardensReachableAndBranchesDistinct(int round,int forks){
            int choices=0;
            for(int n=0;n<60;n++){
                var seen=new HashSet<int>{n};var queue=new Queue<int>();queue.Enqueue(n);
                while(queue.Count>0)
                    foreach(int dest in SupplyRoomRules.Next(Map,queue.Dequeue(),round))
                        if(seen.Add(dest))queue.Enqueue(dest);
                Assert.That(seen.Count,Is.EqualTo(60),"Unreachable garden from "+n);
                var exits=SupplyRoomRules.Next(Map,n,round);
                Assert.That(exits.Length,Is.InRange(1,2));
                if(exits.Length<2)continue;
                choices++;
                var first=exits[0];var second=exits[1];
                Assert.That(SupplyRoomRules.Tile(Map,first)!=SupplyRoomRules.Tile(Map,second)||
                    SupplyRoomRules.ArchiveAt(Map,first)!=SupplyRoomRules.ArchiveAt(Map,second),Is.True,"Same payoff at "+n);
                Assert.That(SupplyRoomRules.Next(Map,first,round).Intersect(SupplyRoomRules.Next(Map,second,round)),Is.Empty);
            }
            Assert.That(choices,Is.EqualTo(forks));
            var game=Game(seats:6);
            Assert.That(game.View.Players.Select(p=>p.Node),Is.EqualTo(new[]{0,30,15,45,40,55}));
            Assert.That(game.View.Players.All(p=>game.View.Tile(p.Node)==SupplyTile.Trail&&p.ArchiveKinds==0),Is.True);
        }

        [Test]
        public void GardenWalksKeepMarkerClearanceAndArchiveCounts(){
            var cells=SupplyGeometry.BoardCells(Map).Select(p=>new Vector2(p.X,p.Z)).ToArray();
            Assert.That(cells.Distinct().Count(),Is.EqualTo(60));
            float clearance=float.MaxValue;
            foreach(int i in Enumerable.Range(0,cells.Length)){
                foreach(int j in SupplyRoomRules.AllNext(Map,i)){
                    var path=ValleyArt.GalleryCourse(cells,i,j);
                    Assert.That(path[0],Is.EqualTo(cells[i]));
                    Assert.That(path[path.Length-1],Is.EqualTo(cells[j]));
                    foreach(var p in path){
                        for(int k=0;k<cells.Length;k++)if(k!=i&&k!=j)
                            clearance=Mathf.Min(clearance,(p-cells[k]).sqrMagnitude);
                    }
                }
            }
            Assert.That(clearance,Is.GreaterThan(4f*4f));
            var ids=Enumerable.Range(0,60);
            Assert.That(ids.Count(i=>SupplyRoomRules.Tile(Map,i)==SupplyTile.Delivery),Is.EqualTo(12));
            Assert.That(ids.Count(i=>SupplyRoomRules.Tile(Map,i)==SupplyTile.Trail),Is.EqualTo(8));
            Assert.That(new[]{1,2,4}.Select(k=>ids.Count(i=>SupplyRoomRules.ArchiveAt(Map,i)==k)),Is.EqualTo(new[]{13,14,13}));
        }

        [TestCase(12,20)]
        [TestCase(34,42)]
        public void AClosedGateRejectsHostCommandWithoutSpendingPip(int fork,int shortcut){
            var game=Game();var v=game.View;
            v.Players[0].Node=fork;v.Phase=SupplyPhase.Fork;v.Left=1;v.Round=3;
            Assert.That(SupplyRoomRules.RainRound(v.Round),Is.True);
            Assert.That(game.Command(0,SupplyMove.Branch,shortcut),Is.False);
            Assert.That(v.Left,Is.EqualTo(1));
            Assert.That(SupplyGeometry.BranchTrace(Map,v.Round,fork,shortcut,1,out _),Is.Empty);
            Assert.That(v.Next(fork),Is.EqualTo(new[]{fork+1}));
            v.Round=4;
            Assert.That(game.ViewFor(1).Next(fork),Does.Contain(shortcut));
            Assert.That(game.Command(0,SupplyMove.Branch,shortcut),Is.True);
            Assert.That(v.Players[0].Node,Is.EqualTo(shortcut));
        }

        private static void Walk(SupplyGame game,int from){
            var v=game.View;v.Active=0;v.Players[0].Node=from;v.Phase=SupplyPhase.Roll;
            Assert.That(game.Command(0,SupplyMove.Roll),Is.True);
            if(v.Phase==SupplyPhase.Fork)Assert.That(game.Command(0,SupplyMove.Branch,v.Next(from)[0]),Is.True);
            while(v.Phase==SupplyPhase.Walking)Assert.That(game.StepAutomatic(),Is.True);
        }

        [Test]
        public void LandingsCopyOneOfEachPrivatelyAndExhibitsScoreOnlyFullAlbum(){
            var game=Game();var v=game.View;var a=v.Players[0];
            Walk(game,1); // Photo at 2.
            Assert.That(a.ArchiveKinds,Is.EqualTo(1));
            Assert.That(game.ViewFor(0).Players[0].ArchiveKinds,Is.EqualTo(1));
            Assert.That(game.ViewFor(1).Players[0].ArchiveKinds,Is.Zero);
            Assert.That(game.CanAct(0,SupplyMove.TakeRice),Is.False);
            a.Item=SupplyItem.Sand;a.HasBox=true;
            Assert.That(game.CanAct(0,SupplyMove.PlaceSand),Is.False);
            Assert.That(game.CanAct(0,SupplyMove.OpenBox),Is.False);
            Walk(game,6); // Same photo kind at 7.
            Assert.That(a.ArchiveKinds,Is.EqualTo(1));
            Walk(game,45); // Exhibit at 46, incomplete.
            Assert.That(game.CanAct(0,SupplyMove.Deliver),Is.False);
            Walk(game,15); // Sketch at 16.
            Walk(game,31); // Postcard at 32.
            Walk(game,45); // Now a valid exhibit.
            Assert.That(a.ArchiveKinds,Is.EqualTo(7));
            Assert.That(game.Command(0,SupplyMove.Deliver),Is.True);
            Assert.That(game.Command(0,SupplyMove.Deliver),Is.False);
            Assert.That(a.ArchiveKinds,Is.Zero);
            Assert.That(game.ViewFor(1).Players[0].Delivered,Is.EqualTo(1));
        }

        [Test]
        public void PassingAnArchiveOrExhibitDoesNotTriggerIt(){
            var game=Game(dice:2);var a=game.View.Players[0];
            Walk(game,1); // Pass Photo at 2, stop at trail 3.
            Assert.That(a.ArchiveKinds,Is.Zero);
            a.ArchiveKinds=7;
            Walk(game,45); // Pass Exhibit at 46, stop at Archive 47.
            Assert.That(a.ArchiveKinds,Is.EqualTo(7));
            Assert.That(game.CanAct(0,SupplyMove.Deliver),Is.False);
        }

        [Test]
        public void FinalWinnerUsesHeldCountOnlyToBreakSetTiesAndDoesNotPublishInventory(){
            var game=Game(folk:true);var v=game.View;
            v.Delivered=2;v.Round=8;
            v.Players[0].Delivered=1;v.Players[0].ArchiveKinds=3;
            v.Players[1].Delivered=1;v.Players[1].ArchiveKinds=4;
            v.Phase=SupplyPhase.Action;game.Command(0,SupplyMove.End);
            v.Phase=SupplyPhase.Action;game.Command(1,SupplyMove.End);
            Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Minigame));Assert.That(v.ArchiveWinnerMask,Is.Zero);
            Assert.That(game.SkipMini(),Is.True);Assert.That(game.SkipMini(),Is.True);
            Assert.That(v.Phase,Is.EqualTo(SupplyPhase.Finished));
            Assert.That(v.ArchiveWinnerMask,Is.EqualTo(1));
            Assert.That(game.ViewFor(1).Players.All(p=>p.ArchiveKinds==0),Is.True);
        }
    }
}
