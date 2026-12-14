namespace Saban.Core
{
    // An original playable park, not a survey of the monument. The short inner
    // circuit feeds four gardens; two walks cross the moat to outer promenades.
    internal static class QuangTriBoard
    {
        internal static readonly (float X,float Z)[] Cells={
            (0f,-12.6f),(6.6f,-10.9f),(11.4f,-6.2f),(13.2f,0f),(11.4f,6.2f),(6.6f,10.9f),
            (0f,12.6f),(-6.6f,10.9f),(-11.4f,6.2f),(-13.2f,0f),(-11.4f,-6.2f),(-6.6f,-10.9f),
            (15f,23f),(22f,27f),(24f,40f),(33f,42f),(42f,40f),(49f,32f),
            (50f,22f),(36f,17f),(25f,13f),(24f,6f),(30f,0f),
            (36f,-5f),(37f,-12f),(35f,-19f),(35f,-26f),(29f,-28f),(22f,-27f),
            (18f,-22f),(21f,-15f),(15f,-13f),(10f,-19f),(0f,-17.5f),
            (-15f,-23f),(-22f,-27f),(-24f,-40f),(-33f,-42f),(-42f,-40f),(-49f,-32f),
            (-50f,-22f),(-36f,-17f),(-25f,-13f),(-24f,-6f),(-30f,0f),
            (-36f,5f),(-37f,12f),(-35f,19f),(-35f,26f),(-29f,28f),(-22f,27f),
            (-18f,22f),(-21f,15f),(-15f,13f),(-10f,19f),(0f,17.5f),
            (18f,7.3f),(21f,0f),(-18f,-7.3f),(-21f,0f)
        };
        internal static readonly float[] Heights=WalkLevels();
        private static float[] WalkLevels(){
            var heights=new float[Cells.Length];
            for(int i=0;i<heights.Length;i++)
                heights[i]=i<12?1.88f:i is 14 or 15 or 16 or 17 or 18 or 36 or 37 or 38 or 39 or 40?1.34f:1.55f;
            return heights;
        }
        internal static readonly int[] Starts={0,30,15,45,40,55};
        private static readonly int[][] DryLinks=Build(true);
        private static readonly int[][] RainLinks=Build(false);
        internal static bool Rain(int round)=>round>0&&round%3==0;
        internal static int[] Next(int node,int round)=>(Rain(round)?RainLinks:DryLinks)[node];
        internal static int[] AllNext(int node)=>DryLinks[node];

        private static int[][] Build(bool dry){
            var output=new int[Cells.Length][];
            for(int i=0;i<output.Length;i++){
                output[i]=i switch{
                    // Leave the plaza for the gate, east walk, north gardens or west walk.
                    0=>new[]{1,33},3=>new[]{4,57},6=>new[]{7,55},9=>new[]{10,59},11=>new[]{0},
                    // Only the two sunken garden paths close on a wet round.
                    12 when dry=>new[]{13,20},34 when dry=>new[]{35,42},
                    20=>new[]{21,56},25=>new[]{26,30},31=>new[]{32,2},
                    42=>new[]{43,58},47=>new[]{48,52},53=>new[]{54,8},55=>new[]{12},
                    56=>new[]{4},57=>new[]{22},58=>new[]{10},59=>new[]{44},
                    _=>new[]{i+1}
                };
            }
            return output;
        }

        internal static string District(int node)=>node switch{
            <12=>"Quảng trường tưởng niệm",
            13 or 14 or 15 or 16 or 17 or 18 or 19=>"Lối dạo ven hào",
            35 or 36 or 37 or 38 or 39 or 40 or 41=>"Vườn sen",
            32 or 33 or 34=>"Sân cổng",
            55 or 12=>"Hàng cau",
            56 or 57=>"Lối hoa phía đông",
            58 or 59=>"Lối hoa phía tây",
            _=>node<34?"Vườn ký ức":"Vườn lưu niệm"
        };
        internal static int ArchiveAt(int node)=>node switch{
            2 or 4 or 7 or 8 or 12 or 19 or 23 or 27 or 34 or 38 or 49 or 53 or 58=>1,
            5 or 9 or 13 or 16 or 24 or 28 or 31 or 35 or 39 or 43 or 50 or 54 or 57 or 59=>2,
            6 or 10 or 14 or 17 or 20 or 21 or 25 or 29 or 32 or 36 or 44 or 47 or 52=>4,
            _=>0
        };
        internal static SupplyTile Tile(int node)=>node switch{
            _ when ArchiveAt(node)!=0=>SupplyTile.Depot,
            11 or 18 or 22 or 26 or 33 or 37 or 41 or 42 or 46 or 48 or 51 or 56=>SupplyTile.Delivery,
            _=>SupplyTile.Trail
        };
    }
}
