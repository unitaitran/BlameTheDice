using System.Collections.Generic;

namespace Saban.Core
{
    // Fictional public-facing archive streets, not a recreation of historical grounds.
    internal static class QuangTriBoard
    {
        internal static readonly (float X,float Z)[] Cells={
            (49.7f,0f),
            (51.7f,4.4f),
            (52.5f,9f),
            (51.3f,13.5f),
            (48.2f,17.3f),
            (43.8f,20.4f),
            (38.9f,22.8f),
            (34.5f,25.1f),
            (30.8f,27.6f),
            (27.3f,30.3f),
            (23.6f,33f),
            (19.4f,35.1f),
            (14.6f,36.1f),
            (9.5f,36.2f),
            (4.7f,35.7f),
            (0f,35.4f),
            (-4.7f,35.8f),
            (-9.7f,36.8f),
            (-15.2f,37.9f),
            (-21.1f,38.2f),
            (-26.6f,37.1f),
            (-31.1f,34.6f),
            (-34.6f,31f),
            (-37.3f,27.1f),
            (-39.6f,23.2f),
            (-42.2f,19.7f),
            (-45f,16.2f),
            (-47.5f,12.4f),
            (-48.9f,8.4f),
            (-48.7f,4.1f),
            (-47f,0f),
            (-44.5f,-3.8f),
            (-42.1f,-7.2f),
            (-40.7f,-10.7f),
            (-40.2f,-14.4f),
            (-40f,-18.6f),
            (-39.3f,-23f),
            (-37.3f,-27.1f),
            (-33.9f,-30.4f),
            (-29.5f,-32.8f),
            (-24.7f,-34.5f),
            (-20f,-36.2f),
            (-15.3f,-38f),
            (-10.6f,-40.1f),
            (-5.5f,-41.9f),
            (0f,-42.6f),
            (5.4f,-41.8f),
            (10.4f,-39.5f),
            (14.6f,-36.3f),
            (18.3f,-33.1f),
            (21.8f,-30.5f),
            (25.7f,-28.5f),
            (30.1f,-27f),
            (34.6f,-25.1f),
            (38.6f,-22.6f),
            (41.5f,-19.3f),
            (43.3f,-15.6f),
            (44.5f,-11.7f),
            (45.7f,-7.8f),
            (47.5f,-4f)
        };
        internal static readonly float[] Heights={2f,2f,2f,2f,2f,2f,2f,2f,2f,2f,2f,2f,2f,2f,2f,2.6f,2.6f,2.6f,2.6f,3.2f,3.2f,3.2f,3.2f,3.2f,3.2f,3.2f,3.2f,3.2f,3.2f,3.2f,1.3f,1.3f,1.3f,1.3f,1.3f,1.3f,1.3f,1.3f,1.3f,1.3f,1.3f,1.3f,1.3f,1.3f,1.3f,1.8f,1.8f,1.8f,1.8f,1.8f,1.8f,1.8f,1.8f,1.8f,1.8f,1.8f,1.8f,1.8f,1.8f,1.8f};
        internal static readonly int[] Starts={0,30,15,45,40,55};
        private static readonly int[][] DryLinks=Build(true);
        private static readonly int[][] RainLinks=Build(false);
        internal static bool Rain(int round)=>round>0&&round%3==0;
        internal static int[] Next(int node,int round)=>(Rain(round)?RainLinks:DryLinks)[node];
        internal static int[] AllNext(int node)=>DryLinks[node];

        private static int[][] Build(bool dry){
            var output=new int[SupplyMap.CellCount][];
            for(int i=0;i<output.Length;i++){
                var exits=new List<int>{(i+1)%SupplyMap.CellCount};
                switch(i){
                    case 4:exits.Add(11);break;
                    case 12 when dry:exits.Add(20);break;
                    case 24:exits.Add(31);break;
                    case 34 when dry:exits.Add(42);break;
                    case 44:exits.Add(51);break;
                    case 52:exits.Add(59);break;
                }
                output[i]=exits.ToArray();
            }
            return output;
        }

        internal static string District(int node)=>node<15?"Phố Đèn":node<30?"Vườn Gạch":node<45?"Lối Ven Sông":"Quảng Trường Triển Lãm";
        internal static int ArchiveAt(int node)=>node switch{
            2 or 4 or 7 or 8 or 12 or 19 or 23 or 27 or 34 or 38 or 49 or 53 or 57=>1,
            5 or 9 or 13 or 16 or 20 or 24 or 28 or 31 or 35 or 39 or 43 or 50 or 54 or 58=>2,
            6 or 10 or 14 or 17 or 21 or 25 or 29 or 32 or 36 or 44 or 47 or 51 or 59=>4,
            _=>0
        };
        internal static SupplyTile Tile(int node)=>node switch{
            _ when ArchiveAt(node)!=0=>SupplyTile.Depot,
            11 or 18 or 22 or 26 or 33 or 37 or 41 or 42 or 46 or 48 or 52 or 56=>SupplyTile.Delivery,
            _=>SupplyTile.Trail
        };
    }
}
