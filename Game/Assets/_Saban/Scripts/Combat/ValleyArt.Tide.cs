using System;
using UnityEngine;

namespace Saban.Combat
{
    // Original, fictional four-district port. The water line, the deck and the pawns
    // share one height function; the board graph (not the art) decides legal moves.
    public sealed partial class ValleyArt
    {
        private bool tidal;
        private Transform tideSurface,ebbOnly,floodOnly,riverBoats;
        private int tideState=-1;

        public static Vector2[] EstuaryCourse(Vector2[] cells,int a,int b)
        {
            Vector2 p=cells[a],q=cells[b],d=q-p,side=new Vector2(d.y,-d.x).normalized;
            int steps=Mathf.Max(6,Mathf.CeilToInt(d.magnitude*2));
            var path=new Vector2[steps+1];
            // Keep crossings straight. On land, bow the two sides of a
            // fork apart rather than folding them back on top of each other.
            float bend=(a,b) switch {
                (0,15) or (13,18) or (33,46) or (34,45)=>0,
                (6,7)=>.90f,(15,28)=>-1.26f,(15,16)=>-.41f,(18,19)=>-.55f,
                (30,33)=>.12f,(41,20)=>-.28f,(49,13)=>.45f,(57,13)=>-.73f,(45,46)=>-1.62f,
                _=>Mathf.Sin(a*2.07f+b*.71f)*Mathf.Min(2.30f,d.magnitude*.134f)
            };
            for(int i=1;i<steps;i++){
                float t=i/(float)steps;
                path[i]=p+d*t+side*(bend*Mathf.Sin(t*Mathf.PI));
            }
            path[0]=p;path[steps]=q;
            return path;
        }

        private static float Ramp(float v,float low,float high)=>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(low,high,v));

        // An original, meandering channel, not a reconstruction. Left and
        // right banks vary separately; land continues out to the horizon.
        private static float Channel(float z)=>7.5f*Mathf.Sin((z+1)*.096f)-1.65f*Mathf.Sin((z-6)*.17f);
        private static float BankWidth(float z,int side)=>6.08f+1.39f*Mathf.Cos(z*.175f+.27f)
            +.64f*Mathf.Sin(z*.39f+side)+.48f*Mathf.Sin(z*.68f+side*.4f)+.33f*Mathf.Sin(z*.235f*side);
        private static float Shore(int side,float z)=>Channel(z)+side*BankWidth(z,side);
        private static float TideBench(float x,float z)
        {
            float ridge=Ramp(Mathf.Max(Mathf.Abs(x)-54,Mathf.Abs(z)-46),0,21);
            float cover=Ramp(Mathf.Abs(x-Channel(z)),8,22);
            return .78f+2.12f*Ramp(x,18,33)*Ramp(z,4,19)
                +1.29f*Ramp(-x,26,39)*Ramp(z,13,33)
                +cover*ridge*(2.2f+7.2f*Mathf.PerlinNoise(12+x*.043f,9+z*.037f));
        }

        private static float Riverbed(int x,int z)
        {
            float dx=x-Channel(z);
            float bank=Mathf.Abs(dx)-BankWidth(z,dx<0?-1:1);
            float h=Mathf.Lerp(-1.20f,TideBench(x,z),Ramp(bank,-2.28f,2.10f));
            // The low-tide walk is part of the bed, never a floating deck.
            float bar=(1-Ramp(Mathf.Abs(z+18),2,4))*(1-Ramp(bank,0,3.4f));
            return Mathf.Lerp(h,.086f,bar);
        }

        private const int BankExtent=64;
        private float[,] bankHeights;
        private float TidalHeight(int x,int z)=>Mathf.Abs(x)<=BankExtent&&Mathf.Abs(z)<=BankExtent
            ?bankHeights[x+BankExtent,z+BankExtent]:Riverbed(x,z);

        private void GradeBanks(Vector2[] cells)
        {
            const int size=BankExtent*2+1;
            bankHeights=new float[size,size];
            for(int x=-BankExtent;x<=BankExtent;x++)
                for(int z=-BankExtent;z<=BankExtent;z++)
                    bankHeights[x+BankExtent,z+BankExtent]=Riverbed(x,z);
            // Leave enough level ground for the whole marker, including
            // the neighbouring mesh vertices used for triangle sampling.
            foreach(var p in cells){
                int x0=Mathf.RoundToInt(p.x),z0=Mathf.RoundToInt(p.y);
                float y=TideBench(p.x,p.y);
                for(int x=x0-4;x<=x0+4;x++)
                    for(int z=z0-4;z<=z0+4;z++){
                        float t=Ramp((p-new Vector2(x,z)).magnitude,3,4.2f);
                        var old=bankHeights[x+BankExtent,z+BankExtent];
                        bankHeights[x+BankExtent,z+BankExtent]=Mathf.Lerp(y,old,t);
                    }
            }
        }

        public float TideRoadY(Vector2 p)
        {
            // Both banks meet the two bridges and the ferry at the same height.
            // Keep a wide allowance for side-by-side pawns on the walk surface.
            float crossing=Mathf.Abs(p.y-8)<1.93f?5:
                Mathf.Abs(p.y-32)<1.93f?2:Mathf.Abs(p.y+32)<1.93f?-1.5f:1000;
            float span=Mathf.Abs(p.x-crossing);
            float soil=Ground(p.x,p.y).y;
            return span>=9.21f?soil:Mathf.Max(soil,.78f+.21f*(1-Ramp(span,5.8f,9.2f)));
        }

        // A narrow, continuous ribbon, rather than a water plane around
        // islands. The mesh carries the real, bending bank edges to the shader.
        private Mesh RiverWater()
        {
            const int reach=124,cols=5;
            var vertices=new Vector3[(reach*2+1)*cols];
            var colors=new Color32[vertices.Length];
            var faces=new int[reach*2*(cols-1)*6];
            int index=0;
            for(int z=-reach;z<=reach;z++){
                float mid=Channel(z);
                int at=(z+reach)*cols;
                vertices[at]=P(mid-19,0,z);
                vertices[at+1]=P(Shore(-1,z),0,z);
                vertices[at+2]=P(mid,0,z);
                vertices[at+3]=P(Shore(1,z),0,z);
                vertices[at+4]=P(mid+19,0,z);
                colors[at+1]=colors[at+3]=new Color32(255,0,0,0);
                if(z==reach)break;
                for(int k=at;k<at+cols-1;k++){
                    faces[index++]=k;faces[index++]=k+cols;faces[index++]=k+1;
                    faces[index++]=k+1;faces[index++]=k+cols;faces[index++]=k+cols+1;
                }
            }
            var mesh=new Mesh{name="Bạch Đằng • river ribbon",vertices=vertices,colors32=colors,triangles=faces};
            mesh.RecalculateNormals();
            return mesh;
        }

        public static ValleyArt PaintEstuary(Transform parent,Shader shader,Vector2[] spaces,
            int[][] links,Func<int,int,Vector2[]> route)
        {
            var art=new GameObject("Bạch Đằng • tidal port").AddComponent<ValleyArt>();
            art.transform.SetParent(parent,false);
            art.tidal=true;
            art.GradeBanks(spaces);
            art.Initialise(shader);
            for(int i=0;i<spaces.Length;i++){
                foreach(int j in links[i]){
                    var path=route(i,j);
                    for(int k=1;k<path.Length;k++)art.Trail(path[k-1],path[k],1.43f);
                    if((i==0&&j==15)||(i==34&&j==45))art.Crossing(path,false);
                }
            }
            art.Flush("Two timber bridges");
            art.PortDistricts(spaces,links);
            var flood=route(13,18);var ebb=route(33,46);
            art.Crossing(flood,true);
            art.Gate(flood,false);
            art.Gate(ebb,true);
            art.floodOnly=art.Flush("Flood • ferry deck open, sandbar closed",true,null,false);
            art.Gate(ebb,false);
            art.Gate(flood,true);
            art.CollectShells(ebb);
            art.ebbOnly=art.Flush("Ebb • sandbar open, ferry closed",true,null,false);
            art.tideSurface=art.Attach(art.RiverWater(),art.timber,false,null);
            art.Finish();
            art.SetEstuaryTide(true);
            return art;
        }

        public void SetEstuaryTide(bool high)
        {
            int key=high?1:0;
            if(key==tideState)return;
            tideState=key;
            float level=high?.295f:-.124f;
            tideSurface.localPosition=riverBoats.localPosition=Up*level;
            earth.SetFloat("_Tide",level);
            ebbOnly.gameObject.SetActive(!high);
            floodOnly.gameObject.SetActive(high);
            Debug.Log($"[Estuary] high={high} water={level:F3} ferry={floodOnly.gameObject.activeSelf} flats={ebbOnly.gameObject.activeSelf}");
        }

        private void Crossing(Vector2[] path,bool ferry)
        {
            Vector3 lastL=default,lastR=default;
            int count=0;
            for(int k=1;k<path.Length;k++){
                Vector2 p=path[k],q=path[k-1];
                if(k<=4||k>=path.Length-4)continue;
                Vector2 d=(p-q).normalized;
                Vector3 side=At(new Vector2(d.y,-d.x));
                float len=(p-q).magnitude,ya=Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg;
                float a=TideRoadY(q),b=TideRoadY(p);
                Vector3 pos=At((p+q)*.5f,(a+b)*.5f);
                float tilt=-Mathf.Atan2(b-a,len)*Mathf.Rad2Deg;
                float width=ferry?1.72f:1.42f;
                bool onboard=ferry&&Mathf.Abs(pos.x-Channel(pos.z))<3.71f;
                int wood=(k%5) switch{0=>0xB7834D,2=>0x956139,3=>0xAA7048,_=>0xAE7F51};
                if(onboard)wood=k%3==0?0xC16B42:0xCC8F4D;
                Beam(pos-Up*.071f,P(2*width,.144f,len+.047f),wood,ya,tilt);
                for(int sign=-1;sign<=1;sign+=2){
                    var rail=pos+side*((width-.10f)*sign);
                    Beam(rail-Up*.18f,P(.26f,.31f,len+.09f),0x654232,ya,tilt);
                    if(count%4!=0)continue;
                    Twig(rail-Up*(onboard?.13f:rail.y+1),rail+Up*.65f,.115f,.086f,0x704735,7,true);
                    Twig(rail+Up*.49f,rail+Up*.59f,.109f,.109f,0xE4BC79,7,true);
                    if(count>0)Twig((sign<0?lastL:lastR)+Up*.43f,rail+Up*.43f,.038f,.039f,0xB78D60,5);
                    if(sign<0)lastL=rail;else lastR=rail;
                }
                count++;
            }
            if(ferry)MooredFerry(path);
        }

        // A moored ferry, not a second fixed bridge. The walk surface and centerline
        // remain exactly the same; the curved hull, sail and fenders sit outside it.
        private void MooredFerry(Vector2[] path)
        {
            int middle=1;
            for(int i=2;i<path.Length-1;i++)if(Mathf.Abs(path[i].x-Channel(path[i].y))<Mathf.Abs(path[middle].x-Channel(path[middle].y)))middle=i;
            Vector2 p=path[middle],d=(path[middle+1]-path[middle-1]).normalized;
            float yaw=Mathf.Atan2(-d.y,d.x)*Mathf.Rad2Deg;
            pose=Matrix4x4.TRS(At(p),Quaternion.Euler(0,yaw,0),Vector3.one);
            Vector3 Wall(float t,int sign,bool top){
                float deck=TideRoadY(p+d*(t*3.75f));
                return P(t*(top?3.75f:3.12f),top?deck+.085f:.12f,sign*(top?2.21f:1.80f)*(1-.27f*t*t));
            }
            for(int j=-1;j<=1;j+=2)
            for(int k=0;k<16;k++){
                float a=(k-8)/8f,b=(k-7)/8f;
                Vector3 lo=Wall(a,j,false),hi=Wall(a,j,true),lo2=Wall(b,j,false),hi2=Wall(b,j,true);
                Color32 bottom=Ink(0x492D24),rim=Ink(k%2==0?0xA0412B:0x8C3323);
                if(j<0)Face(lo,hi,hi2,lo2,bottom,rim,rim,bottom);
                else Face(lo2,hi2,hi,lo,bottom,rim,rim,bottom);
                Twig(hi,hi2,.095f,.095f,0xE2A457,6,true);
                Twig(Vector3.Lerp(hi,lo,.32f),Vector3.Lerp(hi2,lo2,.32f),.064f,.064f,0xE6AE5B);
                var seam=hi-P(0,.09f,j*.72f);
                var seam2=hi2-P(0,.09f,j*.72f);
                if(j<0)Quad(hi,seam,seam2,hi2,Ink(0xA05932));
                else Quad(hi2,seam2,seam,hi,Ink(0xA05932));
                if(k%3==1){
                    var floatAt=hi+P(0,-.29f,.14f*j);
                    Twig(floatAt-Up*.22f,floatAt+Up*.22f,.134f,.129f,0xE17B36,7,true);
                    Twig(floatAt-Up*.061f,floatAt+Up*.06f,.143f,.143f,0xFFEBB9,7);
                }
            }
            Twig(P(-.7f,.35f,2),P(-.7f,4.89f,2),.115f,.059f,0x663C27,8,true);
            for(int i=0;i<6;i++){
                float width=2.37f-.296f*i;
                Beam(P(-.92f+i*.052f,2.74f+i*.303f,1.92f),P(width,.319f,.051f),
                    i%3==1?0xC53922:0xFFDF9C,0,0,5);
            }
            Beam(P(-.11f,4.70f,2),P(1.18f,.36f,.07f),0xD23F22,0,0,-4);
            Twig(P(-3.31f,1.31f,1.59f),P(-.7f,4.82f,2),.022f,.021f,0xB28C55);
            pose=Matrix4x4.identity;
        }

        private void Gate(Vector2[] path,bool closed)
        {
            for(int end=0;end<=1;end++){
                int k=end==0?6:path.Length-7;
                var p=path[k];var d=(path[k+1]-path[k-1]).normalized;
                float yaw=Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg;
                var ground=At(p,TideRoadY(p));
                var side=At(new Vector2(d.y,-d.x));
                for(int j=-1;j<=1;j+=2){
                    var a=ground+side*(1.24f*j);
                    Twig(a-Up*.61f,a+Up*1.13f,.106f,.105f,0x713E2B,6,true);
                    Twig(a+Up*.90f,a+Up*1.22f,.19f,.17f,closed?0xEA4F38:0x73ED90,8,true);
                    Twig(a+Up*1.22f,a+Up*1.32f,.207f,.115f,0x5D412B,7,true);
                }
                if(!closed)continue;
                var center=ground+Up*.65f;
                Beam(center,P(2.6f,.29f,.16f),0xBF3522,yaw);
                for(int j=-2;j<=2;j++)
                    Beam(center+side*(j*.5f),P(.235f,.30f,.174f),0xFFF1BF,yaw);
                center+=Up*.55f;
                Beam(center,P(.88f,.88f,.16f),0xB52A23,yaw,0,45);
                for(int j=-1;j<=1;j+=2)Beam(center,P(.74f,.148f,.20f),0xFFF3CC,yaw,0,j*45);
            }
        }

        private void CollectShells(Vector2[] path)
        {
            for(int k=6;k<path.Length-6;k++)
                for(int j=-1;j<=1;j+=2){
                    float x=path[k].x,z=path[k].y+j*(.86f+.36f*R(k*11+j));
                    Rock(Ground(x,z),P(.11f,.051f,.076f),k+j,k%2==0?0xEEE6CA:0xAD9B70,5);
                }
        }
    }
}
