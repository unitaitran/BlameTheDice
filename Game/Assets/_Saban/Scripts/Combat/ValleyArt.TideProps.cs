using System.Collections.Generic;
using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private void PortDistricts(Vector2[] cells,int[][] links)
        {
            Mooring(-1,30.3f,.75f);Mooring(-1,21.9f,.75f);
            Mooring(-1,-14.5f,.63f);Mooring(-1,-33f,.63f);
            Mooring(1,-31.9f,.525f);
            // Woven roofs, ochre and indigo awnings inside the market and the landing.
            Vector2[] stalls={
                new(-15,28),new(-20,29),new(-26,28),new(-31,29),new(-27,21),
                new(-16,-26),new(-21,-25),new(-26,-24),new(-31,-25),
                new(-20,-32),new(-26,-31),new(-30,-31),new(-24,-18),
                new(22,24),new(28,25),new(35,27)
            };
            for(int k=0;k<stalls.Length;k++){
                var spot=stalls[k];var at=Ground(spot.x,spot.y);
                Dab(at,3.2f,2.11f,.81f);
                Booth(at,k*7+91);
            }
            for(int i=0;i<12;i++){
                float z=15+i*2.72f;
                var p=Ground(6.75f,z);
                if(Mathf.Abs(z-26)<2.5f)continue;
                for(int row=0;row<3;row++)
                    for(int j=0;j<3;j++)
                        Rock(P(5.55f+row*.32f,.08f+row*.73f,z+j*.84f),P(.67f,.99f,.63f),i*7+j+row,((i+j)%2==0)?0x807863:0x797B6D);
                if(i%2!=0)Twig(p-Up*.28f,p+Up*.68f,.109f,.084f,0x6A5036,6,true);
            }
            var pond=Matrix4x4.TRS(P(26,0,-26.6f),Quaternion.Euler(0,-9,0),Vector3.one);
            PondLiftNet(pond);
            Flush("Landings, lift net, riverside market and stone embankment");

            // Watercraft move with the water, independently of the solid board.
            RiverBoat(-2,30.9f,-83,1.02f,true,0xDC923D);
            RiverBoat(-1.9f,21.7f,85,.94f,false,0xB54A30);
            RiverBoat(2.3f,36,92,.83f,true,0xCD6236);
            RiverBoat(-1.6f,41.5f,-97,.84f,false,0xAA4737);
            RiverBoat(1.8f,14.9f,-79,.78f,false,0x33908C);
            RiverBoat(2.1f,-32.6f,-89,.9f,true,0xBC5831);
            RiverBoat(-1.8f,-33.5f,91,.8f,false,0xD89741);
            RiverBoat(-1.7f,-13.6f,91,.84f,true,0xC95032);
            RiverBoat(20,.2f,-8,.93f,false,0xC5802F);
            RiverBoat(-16,-.63f,4,1.12f,true,0xC8442D);
            RiverBoat(-34,.9f,-7,.88f,false,0x24675F);
            RiverBoat(39,.3f,11,.82f,true,0xBF6037);
            riverBoats=Flush("Rattan skiffs and lateen sails",true,null,false);

            // Keep both the stem and its projected crown off every playable link,
            // including the two that only exist during one of the tides.
            var segments=new List<(Vector2 p,Vector2 d,float inv)>();
            for(int i=0;i<cells.Length;i++)
                foreach(int j in links[i]){
                    var trace=EstuaryCourse(cells,i,j);
                    int step=5;
                    for(int k=0;k<trace.Length-1;k+=step){
                        Vector2 d=trace[Mathf.Min(k+step,trace.Length-1)]-trace[k];
                        segments.Add((trace[k],d,1/Mathf.Max(.0001f,d.sqrMagnitude)));
                    }
                }
            bool Clear(Vector2 p,float radius){
                foreach(var line in segments){
                    var delta=p-line.p;
                    if((delta-line.d*Mathf.Clamp01(Vector2.Dot(delta,line.d)*line.inv)).sqrMagnitude<radius*radius)return false;
                }
                return true;
            }
            bool FreeOfRoofs(Vector2 p,float r){
                foreach(var at in stalls)if((p-at).sqrMagnitude<r*r)return false;
                return true;
            }
            for(int k=1;k<=395;k++){
                int seed=791+k*23;
                float x=(R(seed)-.5f)*105,z=(R(seed+1)-.5f)*105;
                Vector2 p=new(x,z);Vector3 at=Ground(x,z);
                float h=2.6f+R(seed+3)*2.45f;
                if(at.y<.4f||Mathf.Min(Mathf.Abs(x),Mathf.Abs(z))<8||!FreeOfRoofs(p,4.15f))continue;
                if(x>0&&z<0&&x<44&&z>-45)continue;
                if(!Clear(p,2.15f+h*.32f)||!Clear(p+new Vector2(.16f,.72f)*h,1.74f+h*.32f)||
                    !Clear(p+new Vector2(.32f,1.43f)*h,1.5f+h*.32f))continue;
                Tree(at,h,seed+((seed%4==1)?1:0),k%3!=0);
                if(points.Count>56000)Flush("Tamarind groves");
            }
            Flush("Riverside shade");
            var toPond=pond.inverse;
            bool OnLanding(float x,float z){
                var local=toPond.MultiplyPoint3x4(P(x,0,z));
                return Mathf.Abs(local.x+7)<2.7f&&Mathf.Abs(local.z)<1.58f;
            }
            bool OnJetty(float x,float z)=>Mathf.Abs(x)<8.42f&&
                (x>0?Mathf.Abs(z+31.9f)<1.87f:
                Mathf.Abs(z+33)<1.87f||Mathf.Abs(z+14.5f)<1.87f||Mathf.Abs(z-21.9f)<1.87f||Mathf.Abs(z-30.3f)<1.87f);
            for(int k=0;k<990;k++){
                int s=k*19+51;
                float a=R(s)*100-50,b=(R(s+1)<.5f?-1:1)*(4.2f+3.4f*R(s+2));
                float x=k%2==0?a:b,z=k%2==0?b:a;
                if(k%5==0){x=26+Mathf.Cos(k)*(6.9f+2*R(s+4));z=-26+Mathf.Sin(k)*(6.3f+2*R(s+5));}
                var at=Ground(x,z);
                if(OnJetty(x,z)||OnLanding(x,z)||at.y<-.24f||at.y>1.05f||!Clear(new Vector2(x,z),2f))continue;
                float h=.46f+R(s+3)*.91f;
                Grass(at,s,h,true);
                if(k%3!=0){
                    var tip=at+P(.29f*h,h*1.12f,.057f);
                    Twig(at,tip,.021f,.013f,0x839648,3);
                    Twig(tip,tip+P(.16f,h*.24f,0),.062f,.023f,k%4==0?0xC68F4A:0xEAD69F,5,true);
                }
                Dab(at,.54f,.38f,.42f);
            }
            Flush("Foxtails and golden reed beds",false);
            for(int k=1;k<=3000;k++){
                int s=4011+k*13;
                float x=(R(s)-.5f)*99,z=(R(s+1)-.5f)*99;
                Vector2 p=new(x,z);Vector3 at=Ground(x,z);
                if(OnJetty(x,z)||OnLanding(x,z)||at.y<.21f||!Clear(p,1.88f)||!FreeOfRoofs(p,2.21f))continue;
                if(k%8==0&&Clear(p,2.76f))Shrub(at,s,.48f+R(s+2)*.47f);
                else if(k%5==1||x>0&&z<0&&k%3==1){
                    Dab(at,.45f,.35f,.68f);
                    Rock(at,P(.19f+R(s+8)*.21f,.097f+R(s+5)*.20f,.24f),s,k%2==0?0x9A896E:0x9E9A82,5);
                }else Grass(at,s,.16f+R(s+2)*.25f);
                if(points.Count>58000)Flush("Banks and ground cover",false);
            }
            Flush("Grass tufts and gravel",false);
        }

        // These helpers use local coordinates so each prop is assembled once into
        // the district mesh. No independent renderer, rigidbody or update per plank.
        // A still fishing tableau on the inner pond. Only the skiffs ride the tide;
        // the platform is rooted into the bed and the lifted weave clears high water.
        private void PondLiftNet(Matrix4x4 frame)
        {
            pose=frame;
            const int cane=0xD9A450,bind=0x6C4531,flax=0xE8CA8D;
            for(int i=0;i<14;i++)
                Beam(P(-9.13f+i*.33f,.71f,0),P(.319f,.145f,2.41f),i%3==0?0xAC7647:0x976138);
            for(int s=-1;s<=1;s+=2){
                Beam(P(-7,.579f,s*.87f),P(4.55f,.16f,.14f),0x684331);
                for(int i=0;i<3;i++){
                    var foot=P(-9+i*1.98f,0,s*.93f);
                    var world=frame.MultiplyPoint3x4(foot);
                    Twig(foot+Up*(Ground(world.x,world.z).y-.15f),foot+Up*.98f,.13f,.11f,bind,7,true);
                    Twig(foot+Up*.82f,foot+Up*.93f,.126f,.126f,flax,7);
                }
                Twig(P(-5.04f,.85f,s*.92f),P(-5.04f,2.64f,s*.07f),.113f,.089f,cane,6,true);
                Twig(P(-6.24f,.78f,s*.69f),P(-5.04f,2.38f,s*.19f),.08f,.061f,bind,6);
            }
            var basket=P(-7.29f,.785f,-.61f);
            Basket(basket,0x93C2AE);
            for(int i=0;i<16;i++){
                float a=i*Mathf.PI/8;
                Twig(basket+Radial(a)*.238f,basket+Radial(a+.17f)*.34f+Up*.345f,.017f,.018f,flax);
            }
            var pivot=P(-5.04f,2.57f,0);
            var hub=P(0,4.08f,0);
            Twig(pivot+(pivot-hub)*.65f,hub,.132f,.081f,cane,7,true);
            Twig(pivot-Up*.115f,pivot+Up*.13f,.203f,.19f,bind,8,true);
            Twig(hub-Up*.22f,hub+Up*.12f,.156f,.129f,bind,7,true);

            // Parabolic ribs meet four raised corners. A sparse open lattice
            // leaves the tide colour visible without a transparent material.
            Vector3 Net(float u,float v)=>P(3.29f*u*(.87f+.13f*v*v),
                .47f+.32f*(u*u+v*v)+.53f*u*u*v*v,2.73f*v*(.87f+.13f*u*u));
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
                var tip=Net(x,z);
                var last=hub;
                for(int k=1;k<=9;k++){
                    float t=k/9f;
                    var next=Vector3.Lerp(hub,tip,t)+Up*(2.14f*t*(1-t));
                    Twig(last,next,.083f-.038f*t,.08f-.038f*t,k==2||k==6?0xA07335:cane,6);
                    last=next;
                }
                Twig(tip-Up*.075f,tip+Up*.09f,.087f,.077f,bind,6,true);
            }
            for(int i=-5;i<=5;i++)for(int j=-5;j<5;j++){
                float t=i*.2f,a=j*.2f,b=(j+1)*.2f;
                bool rim=Mathf.Abs(i)==5;
                float r=rim?.048f:.021f;
                Twig(Net(t,a),Net(t,b),r,r,rim?cane:flax);
                Twig(Net(a,t),Net(b,t),r,r,rim?cane:flax);
            }
            pose=Matrix4x4.identity;
        }

        private void Mooring(int bank,float z,float h)
        {
            var p=P(5.54f*bank,h,z);
            for(int k=0;k<13;k++)
                Beam(p+P((k-6)*.335f,.01f,0),P(.321f,.168f,2.26f),k%2==0?0x936343:0xAC8455);
            for(int j=-1;j<=1;j+=2){
                for(int k=-1;k<=1;k++){
                    var foot=p+P(k*1.87f,0,j*1.04f);
                    Twig(foot-Up*2,foot+Up*.45f,.11f,.119f,0x684638,7,true);
                    Twig(foot+Up*.25f,foot+Up*.34f,.145f,.145f,0xE4BA77,7,true);
                }
                Basket(p+P(.7f*bank,.1f,.53f*j),j>0?0xD58441:0x8FAA58);
            }
            var post=p+P(-1.74f*bank,0,1.06f);
            Twig(post,post+Up*2.93f,.063f,.048f,0x624635,6,true);
            for(int i=0;i<2;i++)
                Beam(post+Up*(2.58f-.61f*i)+P(.34f,0,0),P(.6f,.37f,.04f),i==0?0xD1482A:0xF0AC39,9,0,-5);
        }

        private void Basket(Vector3 p,int harvest)
        {
            Twig(p,p+Up*.41f,.237f,.335f,0xAD7441,10,true);
            Twig(p+Up*.34f,p+Up*.401f,.355f,.356f,0xE6B464,10,true);
            Twig(p+Up*.16f,p+Up*.21f,.289f,.312f,0x724831,10);
            for(int j=0;j<6;j++)Rock(p+Up*.386f+Radial(j*1.0472f)*.184f,P(.12f,.148f,.12f),j+6,harvest,5);
            Rock(p+Up*.452f,P(.14f,.154f,.136f),14,harvest,5);
        }

        private void Booth(Vector3 at,int seed)
        {
            pose=Matrix4x4.TRS(at,Quaternion.Euler(0,27*R(seed)-13,0),Vector3.one);
            int pigment=seed%3==0?0xB5442B:seed%3==1?0xDA9236:0x33726D;
            Beam(P(0,.097f,.04f),P(3.64f,.194f,2.02f),0x74513B);
            Beam(P(0,.71f,-.52f),P(3.51f,.17f,.72f),0xA77547);
            for(int i=-1;i<=1;i+=2){
                for(int j=-1;j<=1;j+=2){
                    Twig(P(i*1.61f,.02f,j*.81f),P(i*1.61f,2.24f,j*.81f),.087f,.067f,0x573D2E,6,true);
                    Twig(P(i*1.61f,1.66f,j*.81f),P(i*1.61f,1.77f,j*.81f),.087f,.087f,0xD5B16F,6,true);
                }
                Beam(P(0,2.2f,i*.92f),P(4.12f,.13f,.15f),0x744430);
                for(int k=-4;k<=4;k++){
                    int cloth=(k+4)%3==1?0xF2D8A3:pigment;
                    Beam(P(k*.45f,2.30f,i*.68f),P(.452f,.082f,1.54f),cloth,0,i*24);
                    Beam(P(k*.45f,1.889f,i*1.37f),P(.45f,.232f,.06f),cloth);
                }
                Twig(P(i*1.9f,2.15f,-.94f),P(i*1.9f,1.45f,-.94f),.019f,.019f,0x614133);
                Rock(P(i*1.9f,1.40f,-.94f),P(.18f,.37f,.18f),seed,0xE4552C,8);
            }
            Beam(P(0,2.637f,0),P(4.22f,.115f,.14f),0x673E2B);
            Beam(P(0,.98f,.81f),P(3.32f,1.57f,.08f),0x9B6845);
            for(int i=-1;i<=1;i++)Basket(P(i*.94f,.79f,-.57f),i==-1?0xA4B45F:i==0?0xE79234:0xBF4F25);
            Basket(P(1.55f,0,-1.42f),0xD59D3A);
            pose=Matrix4x4.identity;
        }

        private void RiverBoat(float x,float z,float yaw,float scale,bool sail,int pigment)
        {
            pose=Matrix4x4.TRS(P(x,0,z),Quaternion.Euler(0,yaw,0),Vector3.one*scale);
            // Wrapped wooden gunwales, an upswept prow and stepped plank floor.
            Vector3 Hull(float t,int edge,bool top){
                float w=.786f-.645f*t*t;
                return P(t*(top?2.62f:2.28f),(top?.47f:-.26f)+.38f*t*t*t*t,edge*w*(top?1:.61f));
            }
            for(int k=0;k<12;k++){
                float t=k/6f-1,u=(k+1)/6f-1;
                var c=Ink(k%3==0?0xA26942:0x895338);
                var lo=Ink(0x432E28);
                Face(Hull(t,-1,false),Hull(t,-1,true),Hull(u,-1,true),Hull(u,-1,false),lo,c,c,lo);
                Face(Hull(u,1,false),Hull(u,1,true),Hull(t,1,true),Hull(t,1,false),lo,c,c,lo);
                Quad(Hull(t,-1,true),Hull(t,1,true),Hull(u,1,true),Hull(u,-1,true),Ink(0xAF7E51,k%2==0?.92f:1));
                for(int j=-1;j<=1;j+=2)
                    Twig(Hull(t,j,true),Hull(u,j,true),.072f,.072f,pigment,6);
            }
            for(int k=-2;k<=2;k++)Beam(P(k*.81f,.543f,0),P(.162f,.126f,1.38f-k*k*.096f),0x624231);
            Basket(P(-1.42f,.54f,.2f),0xA2A34A);
            Basket(P(-.7f,.54f,-.22f),0xD49248);
            if(sail){
                Twig(P(.26f,.4f,0),P(.26f,4.64f,0),.072f,.041f,0x653F2A,7,true);
                Vector3 Canvas(int k,float side){
                    float t=k/6f;
                    return P(.24f+side*(1.40f-.89f*t)+.28f*t,1.02f+3.12f*t+.21f*side,.07f+Mathf.Sin(t*Mathf.PI)*.35f);
                }
                for(int k=0;k<6;k++){
                    Color32 cloth=Ink(k==1||k==5?pigment:0xF0D29A);
                    Quad(Canvas(k,-1),Canvas(k+1,-1),Canvas(k+1,1),Canvas(k,1),cloth);
                    Quad(Canvas(k,1),Canvas(k+1,1),Canvas(k+1,-1),Canvas(k,-1),cloth);
                    Twig(Canvas(k,-1),Canvas(k,1),.021f,.021f,0xA77848);
                }
                Twig(P(.26f,4.42f,0),P(-2.52f,.84f,0),.014f,.014f,0x704C37);
                Beam(P(.68f,4.5f,0),P(.78f,.301f,.05f),0xD5452E,0,0,-6);
            }else{
                for(int k=0;k<7;k++){
                    var radial=Quaternion.Euler(k*25-75,0,0)*Up;
                    Beam(P(.67f,.64f,0)+radial*.63f,P(1.63f,.062f,.296f),k%3==0?0xE7C080:pigment,0,k*25-75);
                }
            }
            pose=Matrix4x4.identity;
        }
    }
}
