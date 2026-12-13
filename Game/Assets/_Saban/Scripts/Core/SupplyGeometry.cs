using System;
namespace Saban.Core
{
    public static class SupplyGeometry
    {
        // Coordinates are board units, not measurements of the historical site.
        public static readonly (float X,float Z)[] Cells={
            (8f,4f),(6f,8.5f),(7f,13.4f),(7f,18.8f),(8.5f,24.1f),(9.5f,29.1f),(11.2f,34.5f),(15.3f,39.4f),(21.2f,42.3f),(24.3f,37.1f),
            (21.7f,31.7f),(21.4f,25.7f),(23.8f,18f),(33f,18f),(35.4f,22.7f),(40.2f,27f),(45.8f,30f),(51.4f,29.2f),(57.2f,26.5f),(63.4f,26.1f),
            (65.5f,21.65f),(61.6f,13.5f),(58.15f,8.45f),(52.15f,0.75f),(47.7f,4.2f),(40f,4f),(34f,4f),(21.9f,4f),(15.1f,4f),(12f,15.2f),
            (17f,14.6f),(20.9f,17f),(37.8f,16.5f),(42.1f,13.4f),(46f,10.2f),(50.5f,7.1f),(12.4f,20.7f),(16.3f,23.4f),(13.8f,28.1f),(17.2f,33.9f),
            (39.7f,21.9f),(44.7f,23.6f),(48.9f,23.8f),(54.8f,22.3f),(50.7f,17.2f),(56.6f,13.05f),(20.4f,8.5f),(15.9f,9.1f),(11.8f,10.5f),(20f,38.2f),
            (1.4f,18.7f),(1.1f,25.8f),(4.1f,32.3f),(6.6f,38f),(16.8f,46f),(23f,46.6f),(38.8f,34.8f),(46.2f,38.3f),(58.2f,35f),(46.7f,-5.5f)
        };

        public static int[] BranchTrace(int fork,int first,int steps,out bool anotherChoice){
            anotherChoice=false;
            if(steps<1||fork<0||fork>=SupplyMap.CellCount||Array.IndexOf(SupplyMap.Next[fork],first)<0)
                return Array.Empty<int>();
            int[] result=new int[Math.Min(steps,6)];
            int count=0,node=first;
            while(count<result.Length){
                result[count++]=node;
                if(count==result.Length)break;
                var links=SupplyMap.Next[node];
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
        private static bool SameLayer(int a,int b)=>(Cells[a].X<28f)==(Cells[b].X<28f)&&Top(a)==Top(b);
        public static float Distance(int a,int b){
            var p=Cells[a];var q=Cells[b];float dx=p.X-q.X,dz=p.Z-q.Z;
            return (float)Math.Sqrt(dx*dx+dz*dz);
        }
        public static bool InRange(int a,int b){
            if(a<0||b<0||a>=Cells.Length||b>=Cells.Length)return false;
            // A nearby parallel lane also counts, but never through the river or
            // between foot and summit unless the actual playable route connects them.
            return ThreeLinks[a,b] || SameLayer(a,b)&&Distance(a,b)<=12.9f;
        }
        public static int PullDestination(int actor,int other){
            if(!InRange(actor,other)||actor==other)return -1;
            int best=-1;float start=Distance(actor,other),bestDistance=start-.12f;
            for(int i=0;i<Cells.Length;i++){
                if(i==other||!SameLayer(other,i)||Distance(other,i)>6.2f)continue;
                float distance=Distance(actor,i);
                if(distance<bestDistance){best=i;bestDistance=distance;}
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

