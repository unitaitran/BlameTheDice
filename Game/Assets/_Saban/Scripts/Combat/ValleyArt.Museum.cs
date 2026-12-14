using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.Combat
{
    // Lamplight Stories: a fictional below-grade party stage. There is one
    // continuous walk surface, visible in a three-quarter theatrical cutaway.
    public sealed partial class ValleyArt
    {
        private bool museum;
        private float landing1,landing2,gardenLevel;
        private readonly List<Vector2> museumSpine=new();
        private int deskMask;
        private Vector3 lampsFrom,lampsTo;
        private float lampChange;
        private const string MuseumGlow="_DeskGlow";

        // The movement rig, inlaid arrows and the sculpted reveal all follow
        // this same curve. The scallops between petals are independent of the
        // tangent on their bypass; choices stay legible at both ends.
        public static Vector2[] MuseumCourse(Vector2[] spaces,int a,int b)
        {
            int count=spaces.Length;
            var p=spaces[a];var q=spaces[b];var d=q-p;
            bool petal=b==(a+1)%count;
            bool Corner(int k)=>k is 4 or 11 or 13 or 20 or 21 or 28 or 32 or 39 or 41 or 48 or 50 or 57;
            var start=Corner(a)?d:(q-spaces[(a+count-1)%count]).normalized*d.magnitude;
            var end=Corner(b)?d:(spaces[(b+1)%count]-p).normalized*d.magnitude;
            var sideways=new Vector2(-d.y,d.x).normalized;
            float bend=a switch{4=>3.1f,13=>4.6f,21=>4.1f,32=>3.4f,41=>1.34f,_=>3.9f};
            int cuts=Mathf.Max(20,Mathf.CeilToInt(d.magnitude*4.3f));
            var path=new Vector2[cuts+1];
            for(int i=0;i<cuts;i++){
                float t=i/(float)cuts,u=1-t;
                path[i]=petal?
                    p+(3-2*t)*t*t*d+t*u*(u*start-t*end):
                    p+d*t+sideways*(Mathf.Sin(t*Mathf.PI)*(bend+.81f*Mathf.Sin(t*2*Mathf.PI)));
            }
            path[cuts]=q;
            return path;
        }

        // Same vertices as the play floor. Only scenic walls rise above this
        // plane, and none of them participates in picking or locomotion.
        private float MuseumHeight(int x,int z)
        {
            float az=Mathf.Abs(z);
            return Mathf.Sign(z)*(landing1*Mathf.InverseLerp(1,3,az)
                +(landing2-landing1)*Mathf.InverseLerp(5,7,az)
                +(gardenLevel-landing2)*Mathf.InverseLerp(9,11,az));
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
        // Only the offline cutaway proof retains a copy of the submitted
        // triangles. No physics objects, readback, or per-frame cost in play.
        private List<(Vector3[] verts,int[] tris)> museumProof;
        private void FlushSet(string title)
        {
            museumProof?.Add((points.ToArray(),indices.ToArray()));
            Flush(title,false);
        }

        public bool MuseumSceneryVisible(Vector3 eye,Vector3 target)
        {
            if(museumProof==null||museumProof.Count==0)return false;
            Vector3 ray=eye-target;
            var lo=Vector3.Min(eye,target);var hi=Vector3.Max(eye,target);
            foreach(var batch in museumProof){
                var ids=batch.tris;var verts=batch.verts;
                for(int k=0;k<ids.Length;k+=3){
                    var a=verts[ids[k]];var b=verts[ids[k+1]];var c=verts[ids[k+2]];
                    if((a.x<lo.x&&b.x<lo.x&&c.x<lo.x)||(a.x>hi.x&&b.x>hi.x&&c.x>hi.x)||
                       (a.z<lo.z&&b.z<lo.z&&c.z<lo.z)||(a.z>hi.z&&b.z>hi.z&&c.z>hi.z)||
                       (a.y<lo.y&&b.y<lo.y&&c.y<lo.y))continue;
                    var ab=b-a;var ac=c-a;var p=Vector3.Cross(ray,ac);
                    float det=Vector3.Dot(ab,p);
                    if(Mathf.Abs(det)<.00001f)continue;
                    var s=target-a;
                    float u=Vector3.Dot(s,p)/det;
                    if(u<0||u>1)continue;
                    var q=Vector3.Cross(s,ab);
                    float v=Vector3.Dot(ray,q)/det;
                    if(v<0||v+u>1)continue;
                    float t=Vector3.Dot(ac,q)/det;
                    if(t>0&&t<1)return false;
                }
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
                        art.Trail(course[k-1],course[k],1.47f);
                        if((k&1)!=0)art.museumSpine.Add(course[k-1]);
                    }
                }
                if(desks[i]!=0)art.BonusInlay(cells[i],desks[i]);
            }
            art.Flush("Bàn thưởng • double rim and light stamps",false);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-supply-cutaway-motion")>=0)
                art.museumProof=new List<(Vector3[],int[])>();
            art.MuseumScenes(cells,links,route);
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
