using System;
using System.Collections.Generic;

namespace Saban.Core
{
    // Fictional river board, not a reconstruction of historical routes.
    internal static class BachDangBoard
    {
        internal static readonly (float X,float Z)[] Cells={
            (-9f,26f),(-10f,33f),(-14f,39f),(-20f,42f),(-27f,43f),(-33f,41f),(-38f,36f),(-41f,30f),(-41f,22f),(-38f,16f),(-33f,11f),(-27f,9f),(-20f,10f),(-14f,13f),(-10f,19f),
            (9f,26f),(10f,19f),(14f,13f),(20f,10f),(27f,9f),(33f,11f),(38f,16f),(41f,22f),(41f,30f),(38f,36f),(33f,41f),(27f,43f),(20f,42f),(14f,39f),(10f,33f),
            (25f,-9f),(18f,-10f),(13f,-15f),(10f,-21f),(9f,-28f),(11f,-34f),(16f,-40f),(22f,-43f),(28f,-43f),(34f,-40f),(39f,-35f),(41f,-28f),(40f,-21f),(37f,-15f),(32f,-10f),
            (-9f,-26f),(-10f,-19f),(-14f,-13f),(-20f,-10f),(-27f,-9f),(-33f,-11f),(-38f,-16f),(-41f,-22f),(-41f,-30f),(-38f,-36f),(-33f,-41f),(-27f,-43f),(-20f,-42f),(-14f,-39f),(-10f,-33f)
        };
        private static readonly int[][] HighLinks=Build(true,false);
        private static readonly int[][] LowLinks=Build(false,true);
        private static readonly int[][] AllLinks=Build(true,true);
        internal static bool High(int round)=>Math.Max(1,round)%2==1;
        internal static int[] Next(int node,int round)=>(High(round)?HighLinks:LowLinks)[node];
        internal static int[] AllNext(int node)=>AllLinks[node];

        private static int[][] Build(bool ferry,bool flats){
            var result=new int[SupplyMap.CellCount][];
            for(int node=0;node<result.Length;node++){
                var edges=new List<int>{node%15==14?node-14:node+1};
                switch(node){
                    case 0: edges.Add(15);break;
                    case 19: edges.Add(30);break;
                    case 34: edges.Add(45);break;
                    case 49: edges.Add(11);break;
                    case 13 when ferry: edges.Add(18);break;
                    case 33 when flats: edges.Add(46);break;
                }
                result[node]=edges.ToArray();
            }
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
