using System;
using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private static readonly (Vector2 p,float r)[] ScarFields={
            (new Vector2(4.0f,21.5f),3.2f),(new Vector2(12.9f,42.1f),4.0f),
            (new Vector2(24.5f,32.2f),3.8f),(new Vector2(35.0f,25.7f),3.2f),
            (new Vector2(46.9f,34.0f),3.4f),(new Vector2(59.0f,20.0f),4.0f),
            (new Vector2(42.7f,1.9f),3.5f),(new Vector2(56.8f,1.7f),3.3f)
        };
        private static bool ScarField(Vector2 p){
            foreach(var a in ScarFields)if((a.p-p).sqrMagnitude<a.r*a.r)return true;
            return false;
        }
        private void ValleyScars(Func<Vector2,float,bool> route){
            int zone=0,broken=0,marks=0;
            foreach(var field in ScarFields){
                int baseSeed=5159+zone++*2211;
                for(int k=0;k<34;k++){
                    int seed=baseSeed+k*218;
                    float theta=R(seed)*Mathf.PI*2;
                    float spread=Mathf.Sqrt(R(seed+1))*field.r;
                    Vector2 q=field.p+new Vector2(Mathf.Cos(theta),Mathf.Sin(theta))*spread;
                    if(CampaignFootprint(q)||route(q,1.95f)||Mathf.Abs(q.x-SupplyRiverX(q.y))<2.30f)continue;
                    float radius=.33f+R(seed+3)*.63f;
                    Vector3 p=Ground(q.x,q.y);
                    if(k%4==0&&!route(q,2.42f)){
                        // Ground-conformed, decorative scars; no physical hazard.
                        float angle=R(seed+4)*.7f;
                        Vector3 Puck(float a,float r){
                            float x=q.x+Mathf.Cos(a+angle)*r,z=q.y+Mathf.Sin(a+angle)*r*.76f;
                            return Ground(x,z)+Up*.020f;
                        }
                        for(int n=0;n<12;n++){
                            float a=n*Mathf.PI/6,b=(n+1)*Mathf.PI/6;
                            var inner=Puck(a,radius*.68f);var next=Puck(b,radius*.68f);
                            Tri(p+Up*.028f,next,inner,Ink(0x48443a),Ink(0x625747),Ink(0x555346));
                            Face(inner,next,Puck(b,radius),Puck(a,radius),Ink(0x635544),Ink(0x675a49),Ink(0x80725c,.91f),Ink(0x766b53,.95f));
                        }
                        Dab(p,radius*1.32f,radius,.46f);
                        marks++;
                    }else if(k%3==0&&!route(q,2.95f)){
                        float h=.55f+R(seed+7)*.78f;
                        float heading=R(seed+8)*Mathf.PI*2;
                        var line=new Vector3(Mathf.Cos(heading),0,Mathf.Sin(heading));
                        var tip=Ground(q.x+line.x*1.65f,q.y+line.z*1.65f);
                        if(route(new Vector2(tip.x,tip.z),1.77f))continue;
                        Twig(p,p+Up*h,.17f,.112f,0x554638,8,true);
                        for(int n=0;n<4;n++){
                            Vector3 f=Radial(heading+n*1.51f);
                            Twig(p+Up*(h-.18f)+f*.08f,p+Up*(h+.06f+R(seed+n)*.31f)+f*.12f,.044f,.006f,0x86684a,6);
                        }
                        Twig(p+line*.30f+Up*.11f,tip+Up*.17f,.127f,.051f,0x685641,8,true);
                        if(k%2==0)Twig(p+line*.94f+Up*.15f,p+line*1.22f+Up*.63f,.037f,.012f,0x594b3a,5);
                        broken++;
                    }else{
                        Rock(p,P(.20f,.10f,.22f),seed,0x686258,6);
                        if(k%2==0)Beam(p+Up*.047f,P(.40f,.085f,.105f),0x6e5942,R(seed+2)*360);
                    }
                }
            }
            Flush("Valley damage | shattered timber and weathered hollows",false);
            Debug.Log($"[Valley damage] broken trunks={broken} ground marks={marks}");
        }
    }
}