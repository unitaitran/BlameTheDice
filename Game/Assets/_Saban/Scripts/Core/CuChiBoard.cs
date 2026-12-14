using System;

namespace Saban.Core
{
    // A fictional six-petal party board, not the plan of a real place. The
    // six bypasses close the petals. Both ramps still have six short links,
    // centred at 0 and 30; each marker sits on a flat landing.
    internal static class CuChiBoard
    {
        internal static readonly (float X,float Z)[] Cells={
            (45f,0f),(44f,4f),(45.5f,8f),(45f,12f),(43f,16f),(48f,19f),(50f,24f),(47f,29f),(41f,31f),(34f,30f),
            (30f,25f),(29f,19f),(23f,16f),(17f,17f),(16f,23f),(13f,29f),(9f,34f),(2f,36f),(-5f,34f),(-9f,28f),
            (-10f,21f),(-17f,19f),(-20f,25f),(-26f,29f),(-32f,30f),(-39f,27f),(-44f,20f),(-45f,12f),(-42f,8f),(-40f,4f),
            (-40f,0f),(-42f,-4f),(-42f,-8f),(-47f,-12f),(-49f,-18f),(-47f,-25f),(-42f,-29f),(-36f,-29f),(-30f,-25f),(-27f,-19f),
            (-21f,-16f),(-14f,-18f),(-14f,-24f),(-12f,-30f),(-6f,-34f),(1f,-36f),(8f,-34f),(12f,-29f),(13f,-23f),(19f,-19f),
            (25f,-17f),(27f,-23f),(31f,-28f),(37f,-30f),(43f,-29f),(48f,-25f),(49f,-18f),(45f,-12f),(43f,-8f),(44f,-4f)
        };
        internal static readonly int[] Starts={3,33,14,44,25,55};
        private static readonly int[][] Links=Build();
        internal static int[] Next(int node)=>Links[node];
        internal static int Spotlight(int round)=>((Math.Max(1,round)-1)%3) switch{0=>3,1=>6,_=>5};
        internal static float Height(float z)=>Math.Max(-2.2f,Math.Min(2.2f,z*.20f));

        private static int[][] Build(){
            var result=new int[SupplyMap.CellCount][];
            for(int i=0;i<result.Length;i++){
                int next=(i+1)%SupplyMap.CellCount;
                int option=i switch{4=>11,13=>20,21=>28,32=>39,41=>48,50=>57,_=>-1};
                result[i]=option<0?new[]{next}:new[]{next,option};
            }
            return result;
        }

        internal static string District(int node)=>node<15?"Cửa Đèn":node<30?"Góc Đan Lát":node<45?"Gian Đất Đỏ":"Vòm Ánh Sáng";
        internal static int ArchiveAt(int node)=>node switch{
            0 or 4 or 8 or 12 or 15 or 19 or 23 or 27 or 28 or 30 or 34 or 38 or 42 or 45 or 49 or 53=>1,
            1 or 5 or 9 or 13 or 16 or 20 or 24 or 31 or 35 or 43 or 46 or 50 or 54 or 58=>2,
            2 or 6 or 10 or 11 or 17 or 21 or 29 or 32 or 36 or 40 or 47 or 51 or 59=>4,
            _=>0
        };
        internal static int DeskTheme(int node)=>node switch{
            7 or 26 or 41 or 56=>1,
            18 or 37 or 48 or 57=>2,
            22 or 39 or 52=>4,
            _=>0
        };
        internal static SupplyTile Tile(int node)=>DeskTheme(node)!=0?SupplyTile.Delivery:ArchiveAt(node)!=0?SupplyTile.Depot:SupplyTile.Trail;
    }
}
