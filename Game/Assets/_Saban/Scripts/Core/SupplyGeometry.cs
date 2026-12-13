using System;
namespace Saban.Core
{
    public static class SupplyGeometry
    {
        // Coordinates are board units, not measurements of the historical site.
        public static readonly (float X,float Z)[] Cells={
            (6f,-13f),(3f,-5f),(1f,3f),(-8f,8f),(-14f,18f),(-16f,29f),(-14f,41f),(-9f,52f),
            (0f,60f),(10f,62f),(19f,55f),(21f,45f),(22f,33f),(23f,18f),(34f,18f),(42f,29f),
            (50f,41f),(60f,47f),(72f,44f),(81f,34f),(80f,22f),(75f,14f),(71f,7f),(62f,-7f),
            (54f,-15f),(45f,-15f),(34f,-11f),(23f,-11f),(15f,-14f),(12f,5f),(17f,12f),(16f,22f),
            (42f,18f),(47f,16f),(51f,10f),(53f,2f),(15f,32f),(13f,42f),(10f,51f),(3f,45f),
            (49f,32f),(56f,27f),(60f,19f),(59f,8f),(58f,-1f),(67f,13f),(18f,-1f),(11f,-1f),
            (6f,-1f),(-2f,50f),(-22f,24f),(-25f,36f),(-23f,49f),(-15f,62f),(-5f,70f),(7f,72f),
            (38f,40f),(45f,54f),(60f,58f),(86f,0f)
        };
        public static (float X,float Z)[] BoardCells(int map)=>map==SupplyRoomRules.CuChiMap?CuChiBoard.Cells:map==SupplyRoomRules.QuangTriMap?QuangTriBoard.Cells:map==SupplyRoomRules.BachDangMap?BachDangBoard.Cells:Cells;
        public static string District(int map,int node)=>map==SupplyRoomRules.CuChiMap?CuChiBoard.District(node):map==SupplyRoomRules.QuangTriMap?QuangTriBoard.District(node):map==SupplyRoomRules.BachDangMap?BachDangBoard.District(node):District(node);
        public static float QuangTriWalkHeight(int node)=>QuangTriBoard.Heights[node];
        public static float CuChiGroundHeight(float z)=>CuChiBoard.Height(z);
        public static float CuChiWalkHeight(int node)=>CuChiGroundHeight(CuChiBoard.Cells[node].Z);
        public static string District(int node)=>node switch{
            3 or 4 or 5 or 6 or 50 or 51 or 52 or 53 => "Rừng sườn tây",
            7 or 8 or 9 or 10 or 38 or 39 or 49 or 54 or 55 => "Bãi cao phía bắc",
            11 or 12 or 13 or 14 => "Bờ sông và cầu",
            15 or 16 or 17 or 18 or 19 or 20 or 56 or 57 or 58 or 59 => "Rừng sườn đông",
            21 or 22 or 45 => "Sống đồi phía đông",
            23 or 24 or 25 or 26 or 27 or 28 => "Đường vòng phía nam",
            32 or 33 or 34 or 35 or 40 or 41 or 42 or 43 or 44 => "Ruộng thấp bờ đông",
            _ => "Ruộng thấp bờ tây"
        };

        public static int[] BranchTrace(int fork,int first,int steps,out bool anotherChoice)
            =>BranchTrace(0,1,fork,first,steps,out anotherChoice);

        public static int[] BranchTrace(int map,int round,int fork,int first,int steps,out bool anotherChoice){
            anotherChoice=false;
            if(steps<1||fork<0||fork>=SupplyMap.CellCount||Array.IndexOf(SupplyRoomRules.Next(map,fork,round),first)<0)
                return Array.Empty<int>();
            int[] result=new int[Math.Min(steps,6)];
            int count=0,node=first;
            while(count<result.Length){
                result[count++]=node;
                if(count==result.Length)break;
                var links=SupplyRoomRules.Next(map,node,round);
                if(links.Length!=1){anotherChoice=true;break;}
                node=links[0];
            }
            if(count!=result.Length)Array.Resize(ref result,count);
            return result;
        }

        private static readonly bool[,] ThreeLinks=BuildReach();
        private static bool[,] BuildReach(){
            int count=SupplyMap.CellCount;
            var adj=new bool[count,count];var reachable=new bool[count,count];
            for(int i=0;i<count;i++)
                foreach(int j in SupplyMap.Next[i])adj[i,j]=adj[j,i]=true;
            for(int i=0;i<count;i++){
                reachable[i,i]=true;
                for(int j=0;j<count;j++)if(adj[i,j]){
                    reachable[i,j]=true;
                    for(int k=0;k<count;k++)if(adj[j,k]){
                        reachable[i,k]=true;
                        for(int l=0;l<count;l++)if(adj[k,l])reachable[i,l]=true;
                    }
                }
            }
            return reachable;
        }
        private static bool Top(int i)=>i is 21 or 22 or 45;
        private static bool SameLayer(int a,int b)=>(Cells[a].X<28f)==(Cells[b].X<28f)&&Top(a)==Top(b)&&(Cells[a].X<-7f)==(Cells[b].X<-7f)&&(Cells[a].X>74f)==(Cells[b].X>74f);
        public static float Distance(int a,int b){
            var p=Cells[a];var q=Cells[b];float dx=p.X-q.X,dz=p.Z-q.Z;
            return (float)Math.Sqrt(dx*dx+dz*dz);
        }
        public static bool InRange(int a,int b){
            if(a<0||b<0||a>=Cells.Length||b>=Cells.Length)return false;
            // A nearby parallel lane also counts, but never through the river or
            // between foot and summit unless the actual playable route connects them.
            return ThreeLinks[a,b] || SameLayer(a,b)&&Distance(a,b)<=16.4f;
        }
        public static int PullDestination(int actor,int other){
            if(!InRange(actor,other)||actor==other)return -1;
            int best=-1;float start=Distance(actor,other),bestDistance=start-.12f;
            for(int i=0;i<Cells.Length;i++){
                if(i==other||!SameLayer(other,i)||Distance(i,other)>12.2f)continue;
                float distance=Distance(actor,i);
                if(distance<bestDistance){best=i;bestDistance=distance;}
            }
            return best;
        }

        private static bool SameRiverBank((float X,float Z) a,(float X,float Z) b)=>(a.X<0f)==(b.X<0f);
        private static float BoardDistance((float X,float Z) a,(float X,float Z) b){
            float x=a.X-b.X,z=a.Z-b.Z;return (float)Math.Sqrt(x*x+z*z);
        }
        public static bool InRange(int map,int a,int b){
            if(map!=SupplyRoomRules.BachDangMap)return InRange(a,b);
            var cells=BoardCells(map);
            return a>=0&&b>=0&&a<cells.Length&&b<cells.Length&&SameRiverBank(cells[a],cells[b])&&BoardDistance(cells[a],cells[b])<=18f;
        }
        public static int PullDestination(int map,int actor,int other){
            if(map!=SupplyRoomRules.BachDangMap)return PullDestination(actor,other);
            if(actor==other||!InRange(map,actor,other))return -1;
            var cells=BoardCells(map);
            int best=-1;float bestDistance=BoardDistance(cells[actor],cells[other])-.12f;
            for(int i=0;i<cells.Length;i++){
                if(i==other||!SameRiverBank(cells[other],cells[i])||BoardDistance(cells[other],cells[i])>12.2f)continue;
                float distance=BoardDistance(cells[actor],cells[i]);
                if(distance<bestDistance){bestDistance=distance;best=i;}
            }
            return best;
        }

        public static SupplyMove ItemMove(SupplyItem item)=>item switch{
            SupplyItem.Priority=>SupplyMove.Slow,SupplyItem.Sand=>SupplyMove.PlaceSand,
            SupplyItem.Swap=>SupplyMove.Swap,SupplyItem.Pull=>SupplyMove.Pull,
            SupplyItem.RestChit=>SupplyMove.SendRest,_=>SupplyMove.End
        };
    }
}

