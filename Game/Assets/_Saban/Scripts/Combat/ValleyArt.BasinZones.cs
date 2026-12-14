using System;
using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private void BasinZones(Func<Vector2,float,bool> near)
        {
            var fields=new[]{
                (new Vector2(1,10),new Vector2(11,12),121),
                (new Vector2(6,25),new Vector2(9,12),937),
                (new Vector2(14,37),new Vector2(7,8),182),
                (new Vector2(32,-4),new Vector2(11,10),714),
                (new Vector2(34,26),new Vector2(14,11),616),
                (new Vector2(44,3),new Vector2(11,10),349),
                (new Vector2(10,-11),new Vector2(5,8),209)
            };
            foreach(var plot in fields)
                PaddyMosaic(plot.Item1,plot.Item2,plot.Item3,near,(p,r)=>!CampaignFootprint(p)&&!ScarField(p)&&SupplyGroundY(p)<.64f);
            Flush("Low-basin paddies and terrace margins",false);
            for(int i=0;i<275;i++){
                int k=6128+i*197;
                bool west=i%2==0;
                float z=-1+R(k+9)*75;
                float x=west?-32+R(k+6)*26:61+R(k+6)*31;
                var p=new Vector2(x,z);
                var shift=new Vector2(.55f,1.9f);
                bool onPass=(x>62&&x<77&&z>4&&z<20);
                if(onPass||near(p,2.45f)||near(p+shift,2.57f)||near(p-shift*.56f,2.15f)||CampaignFootprint(p)||ScarField(p))continue;
                var root=Ground(x,z);
                float length=1.55f+2.4f*R(k+26);
                Tree(root,length,k,R(k+19)>.34f);
                if(i%4==0)Shrub(root+P(.4f,0,-.29f),k+13,.47f+R(k+33)*.46f);
                if(i%11==0)Rock(root+P(-.51f,0,.21f),P(.43f,.31f,.37f),k+84,0x777868,5);
            }
            Flush("Wooded rim | west hillside and northeast ridge");
            for(int i=0;i<135;i++){
                int k=4303+i*191;
                float z=-21+98f*R(k+9),x=SupplyRiverX(z)+(i%2==0?1:-1)*(SupplyRiverHalf(z)+.45f+R(k+3)*.36f);
                var at=new Vector2(x,z);
                if(near(at,2.18f)||z>-4&&z<43)continue;
                var p=Ground(x,z);
                if(i%3==0)Rock(p,P(.24f,.16f,.25f),k,0x777461,5);else Grass(p,k,.32f,true);
            }
            Flush("Outer banks and reeds",false);
        }
    }
}