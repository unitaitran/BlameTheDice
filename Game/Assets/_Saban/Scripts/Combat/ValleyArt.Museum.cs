using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.Combat
{
    // Lamplight Stories: an open, fictional visitor exhibit. There is just one
    // continuous floor. A three-quarter view looks into its lower southern half.
    public sealed partial class ValleyArt
    {
        private bool museum;
        private float landing1,landing2,gardenLevel;
        private readonly List<Vector2> museumSpine=new();
        private int deskMask;
        private Vector3 lampsFrom,lampsTo;
        private float lampChange;
        private const string MuseumGlow="_DeskGlow";

        public static Vector2[] MuseumCourse(Vector2[] spaces,int a,int b)
        {
            var p=spaces[a];var q=spaces[b];var d=q-p;
            float bend=b==(a+1)%spaces.Length?0:a switch {
                4=>5.5f,13=>8,21=>5.8f,41=>6,_=>6.5f
            };
            int cuts=Mathf.Max(16,Mathf.CeilToInt((d.magnitude+bend)*4f));
            var path=new Vector2[cuts+1];
            var inside=new Vector2(-d.y,d.x).normalized*bend;
            for(int i=0;i<cuts;i++){
                float t=i/(float)cuts;
                path[i]=p+d*t+inside*Mathf.Sin(t*Mathf.PI);
            }
            path[cuts]=q;
            return path;
        }

        // Side ramps have flat landings around each tile. Their steepest slope
        // is below .53 per metre. The central section is cut away behind the exhibits.
        private float MuseumHeight(int x,int z)
        {
            float az=Mathf.Abs(z);
            float slope=landing1*Mathf.InverseLerp(1,3,az)
                    +(landing2-landing1)*Mathf.InverseLerp(5,7,az)
                    +(gardenLevel-landing2-.093f)*Mathf.InverseLerp(9,10,az)
                    +.093f*Mathf.InverseLerp(10,11,az);
            float level=Mathf.Lerp(z<=-5?-gardenLevel:gardenLevel,
                Mathf.Sign(z)*slope,Ramp(Mathf.Abs(x),36,44));
            float outside=Mathf.Max(Mathf.Abs(x)-58,z-47);
            return level+Ramp(outside,0,24)*(2+7*Mathf.PerlinNoise(8+x*.046f,7+z*.046f));
        }
        public float MuseumRoadY(Vector2 p)=>Ground(p.x,p.y).y;
        public float MuseumDelta(Vector2 p,float radius)
        {
            float y=MuseumRoadY(p),delta=0;
            for(int k=0;k<48;k++){
                float a=k*Mathf.PI/24;
                var sample=p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                delta=Mathf.Max(delta,Mathf.Abs(MuseumRoadY(sample)-y));
            }
            return delta;
        }
        private bool MuseumClear(float x,float z,float r)
        {
            for(int i=0;i<museumSpine.Count;i++){
                var q=museumSpine[i];
                float a=x-q.x,b=z-q.y;
                if(a*a+b*b<r*r)return false;
            }
            return true;
        }
        public static ValleyArt PaintMuseum(Transform parent,Shader shader,Vector2[] cells,
            float[] heights,int[][] links,int[] desks,Func<int,int,Vector2[]> route)
        {
            var art=new GameObject("Củ Chi • Chuyện dưới ánh đèn").AddComponent<ValleyArt>();
            art.transform.SetParent(parent,false);
            art.museum=true;art.tidal=true;
            art.landing1=heights[1];art.landing2=heights[2];art.gardenLevel=heights[3];
            art.Initialise(shader);
            for(int i=0;i<cells.Length;i++){
                foreach(int b in links[i]){
                    var course=route(i,b);
                    for(int k=1;k<course.Length;k++){
                        art.Trail(course[k-1],course[k],1.65f);
                        if((k&1)!=0)art.museumSpine.Add(course[k-1]);
                    }
                }
                if(desks[i]!=0)art.BonusInlay(cells[i],desks[i]);
            }
            art.Flush("Bàn thưởng • double rim and light stamps",false);
            art.MuseumScenes(cells);
            art.museumSpine.Clear();art.museumSpine.TrimExcess();
            art.Finish();
            art.timber.SetTexture("_Wash",art.wash);
            return art;
        }

        // Material channels are keyed to the replicated, public spotlight state
        // only. The shape is visible in monochrome; no private collection is read.
        private void BonusInlay(Vector2 point,int theme)
        {
            var color=new Color32(255,219,112,(byte)(theme*32));
            Vector3 p=At(point,MuseumRoadY(point)+.026f);
            Vector3 Rim(Vector3 d,float radius){
                Vector3 v=p+d*radius;
                v.y=MuseumRoadY(new Vector2(v.x,v.z))+.026f;
                return v;
            }
            const int n=40;
            for(int i=0;i<n;i++){
                var a=Radial(i*2*Mathf.PI/n);var b=Radial((i+1)*2*Mathf.PI/n);
                Quad(Rim(a,1.241f),Rim(b,1.241f),Rim(b,1.296f),Rim(a,1.296f),color);
                if(i%10!=6&&i%10!=7&&i%10!=8)
                    Quad(Rim(a,1.367f),Rim(b,1.367f),Rim(b,1.436f),Rim(a,1.436f),color);
            }
            // Two four-point stars clear the decorative rim; never above the head.
            for(int j=-1;j<=1;j+=2){
                Vector3 center=p+P(j*1.34f,.091f,-.15f);
                for(int i=0;i<8;i++){
                    Vector3 Star(int k)=>center+Radial(Mathf.PI*k/4)*(k%2==0?.257f:.096f);
                    Tri(center,Star(i+1),Star(i),color,color,color);
                }
            }
        }

        public void SetMuseumLamps(int value,bool reduce)
        {
            if(value!=deskMask){
                bool immediate=deskMask==0||reduce;
                lampsFrom=lampsTo;
                lampsTo=P(value&1,(value>>1)&1,(value>>2)&1);
                deskMask=value;
                lampChange=Time.unscaledTime;
                if(immediate)lampsFrom=lampsTo;
                timber.SetVector(MuseumGlow,lampsFrom);
                Debug.Log($"[Củ Chi] spotlight={value} reducedMotion={reduce} routes=open");
            }
            if(reduce&&lampsTo!=lampsFrom){lampsFrom=lampsTo;timber.SetVector(MuseumGlow,lampsTo);}
        }
        public void AnimateMuseumLamps()
        {
            if(lampsTo==lampsFrom)return;
            float f=Mathf.Clamp01((Time.unscaledTime-lampChange)*4);
            timber.SetVector(MuseumGlow,Vector3.Lerp(lampsFrom,lampsTo,f));
            if(f>=1)lampsFrom=lampsTo;
        }
    }
}
