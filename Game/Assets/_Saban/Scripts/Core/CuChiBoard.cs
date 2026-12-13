using System;

namespace Saban.Core
{
    // Fictional museum garden and cutaway gallery; no historical passage layout.
    internal static class CuChiBoard
    {
        internal static readonly (float X,float Z)[] Cells={
            (54f,0f),(54.95f,3.97f),(55.26f,7.9f),(54.88f,11.74f),(53.79f,15.46f),(51.96f,19f),(49.39f,22.34f),(46.1f,25.43f),(42.1f,28.24f),(37.45f,30.74f),
            (32.2f,32.91f),(26.42f,34.71f),(20.21f,36.14f),(13.67f,37.17f),(6.89f,37.79f),(0f,38f),(-6.89f,37.79f),(-13.67f,37.17f),(-20.21f,36.14f),(-26.42f,34.71f),
            (-32.2f,32.91f),(-37.45f,30.74f),(-42.1f,28.24f),(-46.1f,25.43f),(-49.39f,22.34f),(-51.96f,19f),(-53.79f,15.46f),(-54.88f,11.74f),(-55.26f,7.9f),(-54.95f,3.97f),
            (-54f,0f),(-52.46f,-3.97f),(-50.38f,-7.9f),(-47.83f,-11.74f),(-44.87f,-15.46f),(-41.57f,-19f),(-37.98f,-22.34f),(-34.16f,-25.43f),(-30.17f,-28.24f),(-26.03f,-30.74f),
            (-21.8f,-32.91f),(-17.5f,-34.71f),(-13.16f,-36.14f),(-8.79f,-37.17f),(-4.4f,-37.79f),(0f,-38f),(4.4f,-37.79f),(8.79f,-37.17f),(13.16f,-36.14f),(17.5f,-34.71f),
            (21.8f,-32.91f),(26.03f,-30.74f),(30.17f,-28.24f),(34.16f,-25.43f),(37.98f,-22.34f),(41.57f,-19f),(44.87f,-15.46f),(47.83f,-11.74f),(50.38f,-7.9f),(52.46f,-3.97f)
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

        internal static string District(int node)=>node<15?"Vườn Mì":node<30?"Sân Nghề":node<45?"Phòng Trưng Bày Đông":"Phòng Trưng Bày Tây";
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
