using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        public const float SummitDeckY=4.12f;
        private Vector2[] gradeSpaces;
        private float[] gradePads;
        private readonly List<GradeSegment> hillLanes=new();
        private readonly Dictionary<long,float> sculptedSamples=new();

        private readonly struct GradeSegment
        {
            public readonly Vector2 A, B;
            public readonly float First, Last;
            public GradeSegment(Vector2 a,Vector2 b,float first,float last){
                A=a;B=b;First=first;Last=last;
            }
            public float DistanceSquared(Vector2 p,out float grade){
                var d=B-A;
                float t=Mathf.Clamp01(Vector2.Dot(p-A,d)/Mathf.Max(.000001f,d.sqrMagnitude));
                grade=Mathf.Lerp(First,Last,t);
                return (p-A-d*t).sqrMagnitude;
            }
        }

        // The three mountain spaces share one continuous upper bench. All other
        // spaces have a small constant-height ground patch under the entire base.
        private void ConfigureGrade(Vector2[] spaces,int[][] links,Func<int,int,Vector2[]> route)
        {
            gradeSpaces=spaces;
            gradePads=new float[spaces.Length];
            for(int i=0;i<spaces.Length;i++)
                gradePads[i]=i switch {
                    21 or 22 or 45=>SummitDeckY,
                    19 or 20=>.43f, 23=>.15f, 44=>.24f,
                    _=>NaturalMuongThanhHeight(spaces[i].x,spaces[i].y)
                };
            for(int i=0;i<spaces.Length;i++)
                foreach(int j in links[i])
                    if((i is 19 or 20 or 21 or 22 or 23 or 43 or 44 or 45)){
                        var lane=route(i,j);
                        var lengths=new float[lane.Length];
                        for(int k=1;k<lane.Length;k++)
                            lengths[k]=lengths[k-1]+Vector2.Distance(lane[k-1],lane[k]);
                        float total=lengths[lengths.Length-1];
                        // Level entries/exits leave the space footprint undisturbed.
                        float slopeStart=Mathf.Min(1.65f,total*.20f);
                        float span=Mathf.Max(.03f,total-2*slopeStart);
                        float HeightFor(float len){
                            float t=Mathf.Clamp01((len-slopeStart)/span);
                            // Ease only close to the landings; the grade through the bend stays steady.
                            float ease=.16f;
                            if(t<ease)t=t*t/(2*ease*(1-ease));
                            else if(t>1-ease){float inv=1-t;t=1-inv*inv/(2*ease*(1-ease));}
                            else t=(t-ease*.5f)/(1-ease);
                            return Mathf.Lerp(gradePads[i],gradePads[j],t);
                        }
                        for(int k=1;k<lane.Length;k++)
                            hillLanes.Add(new GradeSegment(lane[k-1],lane[k],HeightFor(lengths[k-1]),HeightFor(lengths[k])));
                    }
        }

        private float MuongThanhHeight(int x,int z)
        {
            long key=((long)x<<32)|(uint)z;
            if(sculptedSamples.TryGetValue(key,out float known))return known;
            float h=NaturalMuongThanhHeight(x,z);
            if(gradeSpaces!=null && x>=-3 && x<=74 && z>=-10&&z<=55){
                var p=new Vector2(x,z);
                if(x>46&&z<31){
                    float nearest=99,desired=h;
                    foreach(var l in hillLanes){
                        float d=l.DistanceSquared(p,out float y);
                        if(d<nearest){nearest=d;desired=y;}
                    }
                    if(nearest<19f)h=Mathf.Lerp(h,desired,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.22f,4.35f,Mathf.Sqrt(nearest))));
                }

                // Do not allow a nearby tile to tint or tilt this one's footing.
                float closest=20f; int idx=-1;
                for(int i=0;i<gradeSpaces.Length;i++){
                    float d=(p-gradeSpaces[i]).sqrMagnitude;
                    if(d<closest){closest=d;idx=i;}
                }
                if(idx>=0){
                    float w=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.94f,4.05f,Mathf.Sqrt(closest)));
                    h=Mathf.Lerp(h,gradePads[idx],w);
                }
            }
            sculptedSamples[key]=h;
            return h;
        }

        public float SupplyFootprintDelta(Vector2 center,float radius)
        {
            float baseY=SupplyGroundY(center),delta=0;
            for(int ring=1;ring<=2;ring++)
                for(int i=0;i<32;i++){
                    float a=i*Mathf.PI*2/32;
                    var sample=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*(ring*.5f);
                    delta=Mathf.Max(delta,Mathf.Abs(SupplyGroundY(sample)-baseY));
                }
            return delta;
        }
    }
}


