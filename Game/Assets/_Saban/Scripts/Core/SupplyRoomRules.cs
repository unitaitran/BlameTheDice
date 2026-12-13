using System;

namespace Saban.Core
{
    // Presets identify actual match rules. Never trust incoming values without normalization.
    [Serializable] public sealed class SupplyRoomRules
    {
        public const int CharacterCount=6,MapCount=4,MinRounds=3,MaxRounds=10;
        public const int BachDangMap=2,QuangTriMap=3;
        public static bool RainRound(int round)=>QuangTriBoard.Rain(round);
        public static int ArchiveAt(int node)=>QuangTriBoard.ArchiveAt(node);
        public static int StartNode(int map,int seat)=>map==QuangTriMap?QuangTriBoard.Starts[seat]:SupplyMap.HomeNode;
        public const int BoardCapacity=6, MiniCapacity=8;
        public int Capacity=>MiniOnly?MiniCapacity:BoardCapacity;
        public static bool TideHigh(int round)=>BachDangBoard.High(round);
        public static int[] Next(int map,int node,int round)=>map==QuangTriMap?QuangTriBoard.Next(node,round):map==BachDangMap?BachDangBoard.Next(node,round):SupplyMap.Next[node];
        public static int[] AllNext(int map,int node)=>map==QuangTriMap?QuangTriBoard.AllNext(node):map==BachDangMap?BachDangBoard.AllNext(node):SupplyMap.Next[node];
        public static int CrateAt(int node)=>BachDangBoard.CrateAt(node);
        public static int CrateCount(int mask)=>BachDangBoard.CountCrates(mask);
        public static bool CanTakeCrate(int node,int carriedMask,int deliveredMask,int capacity){
            int crate=CrateAt(node);
            return crate!=0&&((carriedMask|deliveredMask)&crate)==0&&CrateCount(carriedMask&~deliveredMask)<capacity;
        }
        public static bool CanDeliverCrate(int carriedMask,int deliveredMask)=>(carriedMask&~deliveredMask&7)!=0;
        public int Map, Rounds=10;
        public bool MiniOnly;
        public SupplyRoomRules Copy()=>new SupplyRoomRules{Map=Math.Max(0,Math.Min(MapCount-1,Map)),Rounds=Math.Max(MinRounds,Math.Min(MaxRounds,Rounds)),MiniOnly=MiniOnly};
        public static SupplyTile Tile(int map,int node){
            if(map==QuangTriMap)return QuangTriBoard.Tile(node);
            if(map==BachDangMap)return BachDangBoard.Tile(node);
            if(map!=1)return SupplyMap.Tiles[node];
            // Nậm Rốm is a second board layout on the same valley art. Exchange
            // playable tile roles along both banks without creating new crossings.
            int mirror=node switch{
                6=>11,11=>6,16=>14,14=>16,2=>3,3=>2,7=>8,8=>7,13=>17,17=>13,19=>20,20=>19,27=>28,28=>27,
                34=>35,35=>34,37=>39,39=>37,44=>46,46=>44,48=>47,47=>48,
                5=>4,4=>5,10=>12,12=>10,15=>24,24=>15,30=>29,29=>30,38=>40,40=>38,
                _=>node
            };
            return SupplyMap.Tiles[mirror];
        }
    }
}