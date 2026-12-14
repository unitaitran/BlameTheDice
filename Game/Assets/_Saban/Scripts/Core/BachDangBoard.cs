using System;
using System.Collections.Generic;

namespace Saban.Core
{
    // Fictional river board, not a reconstruction of historical routes.
    internal static class BachDangBoard
    {
        internal static readonly (float X,float Z)[] Cells={
            (-10f,32f),(-19f,35f),(-28f,41f),(-39f,43f),(-49f,37f),
            (-50f,27f),(-43f,20f),(-49f,12f),(-52f,2f),(-44f,-5f),
            (-36f,-3f),(-31f,26f),(-21f,22f),(-6f,8f),(-7f,19f),
            (14f,32f),(16f,23f),(19f,16f),(16f,8f),(15f,0f),
            (42f,6f),(49f,13f),(52f,23f),(45f,31f),(39f,40f),
            (28f,43f),(17f,40f),(34f,23f),(26f,29f),(30f,11f),
            (8f,-8f),(19f,-16f),(24f,-29f),(4f,-18f),(11f,-32f),
            (21f,-39f),(31f,-41f),(42f,-39f),(49f,-31f),(47f,-21f),
            (51f,-13f),(46f,-5f),(33f,-15f),(32f,-1f),(23f,-5f),
            (-14f,-32f),(-20f,-18f),(-24f,-9f),(-18f,-3f),(-10f,1f),
            (-34f,-13f),(-44f,-16f),(-49f,-25f),(-44f,-34f),(-34f,-38f),
            (-23f,-37f),(-33f,10f),(-21f,9f),(-34f,-24f),(-24f,-27f)
        };
        private static readonly int[][] HighLinks=Build(true,false);
        private static readonly int[][] LowLinks=Build(false,true);
        private static readonly int[][] AllLinks=Build(true,true);
        internal static bool High(int round)=>Math.Max(1,round)%2==1;
        internal static int[] Next(int node,int round)=>(High(round)?HighLinks:LowLinks)[node];
        internal static int[] AllNext(int node)=>AllLinks[node];

        private static int[][] Build(bool ferry,bool flats){
            // Two continuous, asymmetric bank walks. The upper and lower
            // bridges form a permanent circuit; the ferry and the exposed
            // shallows are optional. Interior lanes visit different cargo.
            var exits=new List<int>[SupplyMap.CellCount];
            for(int i=0;i<exits.Length;i++)exits[i]=new List<int>(2);
            void Walk(params int[] path){
                for(int i=1;i<path.Length;i++)exits[path[i-1]].Add(path[i]);
            }
            Walk(0,1,2,3,4,5,6,7,8,9,10,50,51,52,53,54,55,45,46,47,48,49,13,14,0);
            Walk(1,12,11,6);
            Walk(6,56,57,13);
            Walk(10,56);
            Walk(50,58,59,46);
            Walk(15,16,17,18,19,30,33,34,35,36,37,38,39,40,41,20,21,22,23,24,25,26,15);
            Walk(15,28,27,29,18);
            Walk(25,28);
            Walk(29,20);
            Walk(19,44,43,20);
            Walk(43,42,39);
            Walk(42,31,32,36);
            Walk(30,31);
            Walk(0,15);
            Walk(34,45);
            if(ferry)Walk(13,18);
            if(flats)Walk(33,46);
            var result=new int[exits.Length][];
            for(int i=0;i<result.Length;i++)result[i]=exits[i].ToArray();
            return result;
        }

        internal static string District(int node)=> node<15?"Bến ven sông":node<30?"Đê cao":node<45?"Bãi triều":"Chợ ven sông";
        internal static int CrateAt(int node)=>node switch{3 or 5 or 10 or 12 or 13=>1,16 or 17 or 22 or 24 or 27=>2,18 or 23 or 29 or 31 or 36 or 39 or 41 or 43=>4,_=>0};
        internal static int CountCrates(int mask)=>(mask&1)+((mask>>1)&1)+((mask>>2)&1);
        internal static SupplyTile Tile(int node)=>node switch{
            _ when CrateAt(node)!=0=>SupplyTile.Depot,
            6 or 9 or 20 or 21 or 26 or 38 or 44 or 48 or 53 or 57=>SupplyTile.Delivery,
            4 or 28 or 32 or 40 or 47 or 55=>SupplyTile.Tools,
            51 or 25 or 54=>SupplyTile.Rest,
            8 or 35 or 56=>SupplyTile.Mud,
            _=>SupplyTile.Trail
        };
    }
}
