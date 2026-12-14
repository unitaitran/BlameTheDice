using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.Combat
{
    // A present-day memorial park with invented game paths, not a survey.
    // The pavers and pawn soles use exactly the same two triangles per half metre.
    public sealed partial class ValleyArt
    {
        private bool gallery;
        private const int GSize=249,GCenter=124;
        private readonly struct WalkGrid
        {
            public readonly float[] grade,dist;
            public WalkGrid(int count){
                grade=new float[count];dist=new float[count];
                for(int i=0;i<count;i++)dist[i]=10000;
            }
        }
        private WalkGrid grid;
        private Transform rainyGates,clearGates;
        private int rainState=-1;

        public static Vector2[] GalleryCourse(Vector2[] spaces,int a,int b)
        {
            Vector2 p=spaces[a],q=spaces[b],d=q-p,side=new Vector2(d.y,-d.x).normalized;
            // The central circuit reads as a round plaza. The outer branches
            // travel through separate gardens instead of following its rim.
            float bend=(a,b) switch{
                (<12,<12)=>.43f,
                (12,20) or (34,42)=>1.65f,
                (25,30) or (47,52)=>1.5f,
                (33,34) or (55,12)=>1.3f,
                (22,23) or (44,45)=>-.78f,
                (19,20) or (41,42)=>.65f,
                (31,_) or (53,_)=>.72f,
                (0 or 3 or 6 or 9 or >=56,_)=>0,
                _=>.41f*Mathf.Sin(a%22*2.61f)
            };
            int cuts=Mathf.Max(14,Mathf.CeilToInt((d.magnitude+Mathf.Abs(bend))*3.7f));
            var path=new Vector2[cuts+1];
            for(int i=0;i<=cuts;i++){
                float t=i/(float)cuts;
                path[i]=p+d*t+side*(bend*Mathf.Sin(t*Mathf.PI));
            }
            path[cuts]=q;
            return path;
        }

        // Distance to a rounded rectangle gives the park an unbroken moat
        // with gentle bends, crossed only by the authored gallery bridges.
        private static float ParkRim(float x,float z){
            float a=Mathf.Abs(x)-34,b=Mathf.Abs(z)-25;
            return new Vector2(Mathf.Max(a,0),Mathf.Max(b,0)).magnitude+Mathf.Min(Mathf.Max(a,b),0)-8.7f;
        }
        private static float Channel(float x,float z)=>Mathf.Abs(ParkRim(x,z));
        private static float Banks(float x,float z)=>1.55f+.33f*(1-Ramp(x*x+z*z,180,315))
            -.21f*Ramp(ParkRim(x,z),2,5);
        private float GardenHeight(int x,int z)
        {
            float h=Banks(x,z);
            if(Mathf.Abs(x)<62&&Mathf.Abs(z)<62){
                int k=GCenter+x*2+(GCenter+z*2)*GSize;
                h=grid.grade[k];
                // The soil stays below the tessellated walk, even across the rain approaches.
                float low=h;
                if(grid.dist[k]<11)for(int j=-2;j<=2;j++)for(int a=-2;a<=2;a++)
                    low=Mathf.Min(low,grid.grade[k+a+j*GSize]);
                h=low;
            }
            float edge=Mathf.Max(Mathf.Abs(x)-52,Mathf.Abs(z)-46);
            h+=Ramp(edge,0,22)*(.62f+2.35f*Mathf.PerlinNoise(x*.033f+7,z*.038f+9));
            float bank=Ramp(Channel(x,z),2.5f,3.92f);
            return Mathf.Lerp(-.63f,h-.114f,bank);
        }
        public float GalleryRoadY(Vector2 p)
        {
            float x=p.x*2+GCenter,z=p.y*2+GCenter;
            if(x<0||z<0||x>=GSize-1||z>=GSize-1)return Banks(p.x,p.y);
            int i=(int)x,j=(int)z,k=i+GSize*j;
            float u=x-i,v=z-j;
            var h=grid.grade;
            return u+v<=1?h[k]*(1-u-v)+h[k+1]*u+h[k+GSize]*v:
                h[k+GSize+1]*(u+v-1)+h[k+GSize]*(1-u)+h[k+1]*(1-v);
        }
        public float GalleryDelta(Vector2 p,float radius)
        {
            float y=GalleryRoadY(p),error=0;
            for(int k=0;k<32;k++){
                float t=k*Mathf.PI/16;
                Vector2 edge=p+new Vector2(Mathf.Cos(t),Mathf.Sin(t))*radius;
                error=Mathf.Max(error,Mathf.Abs(y-GalleryRoadY(edge)));
            }
            return error;
        }
        private void StampWalk(Vector2[] trace,float first,float last,bool low)
        {
            float len=0;
            for(int i=1;i<trace.Length;i++)len+=Vector2.Distance(trace[i-1],trace[i]);
            float d=0;
            for(int i=0;i<trace.Length;i++){
                Vector2 p=trace[i];
                if(i>0){d+=Vector2.Distance(trace[i-1],p);Trail(trace[i-1],p,1.56f);}
                float h=Mathf.Lerp(first,last,Ramp(d,1.91f,len-1.91f));
                if(low)h=Mathf.Lerp(h,.905f,Ramp(Mathf.Min(d,len-d),2,11));
                int a=Mathf.RoundToInt(p.x*2)+GCenter,b=Mathf.RoundToInt(p.y*2)+GCenter;
                for(int j=b-10;j<=b+10;j++)for(int k=a-10;k<=a+10;k++){
                    float x=(k-GCenter)*.5f-p.x,z=(j-GCenter)*.5f-p.y;
                    float dd=x*x+z*z;int n=k+j*GSize;
                    if(dd>=grid.dist[n])continue;
                    grid.dist[n]=dd;grid.grade[n]=h;
                }
            }
        }
        private void Paving()
        {
            var v=new Vector3[GSize*GSize];
            var colors=new Color32[v.Length];
            var faces=new List<int>(50000);
            for(int i=0;i<v.Length;i++){
                float x=(i%GSize-GCenter)*.5f,z=(i/GSize-GCenter)*.5f;
                grid.grade[i]=Mathf.Lerp(grid.grade[i],Banks(x,z),Ramp(grid.dist[i],7.57f,24));
                v[i]=P(x,grid.grade[i],z);
                colors[i]=new Color32(255,255,255,99);
                if(grid.dist[i]>8.41f||i%GSize>=GSize-1||i/GSize>=GSize-1)continue;
                faces.Add(i);faces.Add(i+GSize);faces.Add(i+1);
                faces.Add(i+1);faces.Add(i+GSize);faces.Add(i+GSize+1);
            }
            var floor=new Mesh{name="Inlaid paving • archive walk",vertices=v,triangles=faces.ToArray(),colors32=colors};
            floor.RecalculateNormals();Attach(floor,timber,false,null);
        }

        public static ValleyArt PaintGallery(Transform parent,Shader shader,Vector2[] cells,float[] heights,
            int[][] links,Func<int,int,Vector2[]> route)
        {
            var art=new GameObject("Quảng Trị • Ký ức bên Thạch Hãn").AddComponent<ValleyArt>();
            art.transform.SetParent(parent,false);
            art.gallery=true;art.tidal=true;art.Initialise(shader);
            art.grid=new WalkGrid(GSize*GSize);
            for(int a=0;a<cells.Length;a++)
                foreach(int b in links[a])
                    art.StampWalk(route(a,b),heights[a],heights[b],(a==12&&b==20)||(a==34&&b==42));
            art.Paving();
            for(int a=0;a<cells.Length;a++)foreach(int b in links[a])
                if(a is 13 or 18 or 35 or 40)art.RiverPromenade(route(a,b));
            art.Flush("Garden bridges • carved stone");
            art.GardenProps();
            for(int i=0;i<=1;i++){
                art.GalleryBarrier(route(12,links[12][1]),i==1);
                art.GalleryBarrier(route(34,links[34][1]),i==1);
                var group=art.Flush(i==1?"Rain • 2 paths closed":"Dry • 2 low walks open",true,null,false);
                if(i==1)art.rainyGates=group;else art.clearGates=group;
            }
            var river=new Mesh{
                name="Quảng Trị • moat reflections",vertices=new[]{P(-210,.32f,-210),P(-210,.32f,210),P(210,.32f,210),P(210,.32f,-210)},
                triangles=new[]{0,1,2,0,2,3},colors32=new Color32[4]
            };
            river.RecalculateNormals();art.Attach(river,art.timber,false,null);
            art.Finish();
            art.timber.SetTexture("_Wash",art.wash);
            return art;
        }

        public void SetGalleryRain(bool rain,bool reduceMotion)
        {
            int key=rain?(reduceMotion?1:2):0;
            if(key==rainState)return;
            rainState=key;
            rainyGates.gameObject.SetActive(rain);
            clearGates.gameObject.SetActive(!rain);
            earth.SetFloat("_Weather",key);timber.SetFloat("_Weather",key);
            Debug.Log($"[Quảng Trị] Rain={rain} lowWalksOpen={!rain} reducedMotion={reduceMotion}");
        }
    }
}
