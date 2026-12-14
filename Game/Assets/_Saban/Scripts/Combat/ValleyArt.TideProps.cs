using System.Collections.Generic;
using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private void PortDistricts(Vector2[] cells,int[][] links)
        {
            // The clearances include the shore walks which are closed at
            // this tide. Screen the projected canopy as well as the trunk.
            var segments=new List<(Vector2 p,Vector2 d,float inv)>();
            for(int i=0;i<cells.Length;i++)
                foreach(int j in links[i]){
                    var trace=EstuaryCourse(cells,i,j);
                    const int step=4;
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
            bool Open(Vector2 p,float r,float h){
                var tip=new Vector2(.322f,1.43f)*h;
                for(int i=0;i<=4;i++)
                    if(!Clear(p+tip*(.25f*i),r+2.04f))return false;
                return true;
            }
            // One fishing lift at the sheltered inside bend. The jetty is
            // planted in the bank, not in a separate decorative pool.
            var fish=Matrix4x4.TRS(P(Channel(-9.8f),0,-9.8f),Quaternion.Euler(0,-8,0),Vector3.one);
            PondLiftNet(fish);
            var fromWorld=fish.inverse;
            var piers=new List<Vector2>();
            void Jetty(int bank,float z){
                Vector2 p=new(Shore(bank,z),z);
                if(!Open(p,2.55f,3.28f))return;
                piers.Add(p);
                Mooring(bank,z,.83f);
            }
            Jetty(-1,18);Jetty(-1,39);Jetty(1,40);Jetty(1,-27);Jetty(-1,-27);
            bool Frontage(Vector2 p,float r){
                var local=fromWorld.MultiplyPoint3x4(At(p));
                if(Mathf.Abs(local.x+7)<2.65f+r&&Mathf.Abs(local.z)<1.53f+r)return true;
                foreach(var pier in piers)
                    if(Mathf.Abs(p.x-pier.x)<2.4f+r&&Mathf.Abs(p.y-pier.y)<1.4f+r)return true;
                return false;
            }
            var stalls=new List<Vector2>();
            bool Free(Vector2 p,float r){
                if(Frontage(p,r*.52f))return false;
                foreach(var place in stalls)if((p-place).sqrMagnitude<r*r)return false;
                return true;
            }
            // Very different silhouettes at the bends: the village on high
            // ground, trading stalls below, and a rice terrace by the market.
            void Place(float x,float z,bool house=false){
                Vector2 q=new(x,z);
                if(!Open(q,house?3.12f:2.67f,house?3.65f:2.8f)||!Free(q,5.2f))return;
                var at=Ground(x,z);
                stalls.Add(q);
                Dab(at,3.3f,2.4f,.84f);
                if(house)RiverHouse(at,stalls.Count);
                else Booth(at,stalls.Count*11+3);
            }
            Place(-40,31,true);Place(-34,32);Place(-44,27);
            Place(-19,41);Place(5,41,true);Place(11,41);
            Place(-16,16);Place(36,29,true);Place(41,17,true);Place(40,23);Place(24,17);
            Place(-28,-2,true);Place(-23,0);Place(-29,-8);Place(-29,-18);
            Place(-41,-28,true);Place(-32,-33);Place(-52,-14,true);Place(-52,-20);
            Place(37,-32,true);Place(32,-28);Place(17,-30);Place(40,-13);Place(52,1,true);
            Flush("Riverside hamlets, moorings and bamboo lift net");

            // Follow the changing current, rather than lining up skiffs along
            // two perpendicular axes. Floating craft alone follow the water.
            void Skiff(float z,float offset,float turn,float scale,bool sail,int pigment){
                float dx=Channel(z+1)-Channel(z-1);
                var q=new Vector2(Channel(z)+offset,z);
                if(!Open(q,2.78f*scale,sail?4.91f*scale:1.3f*scale))return;
                RiverBoat(q.x,q.y,Mathf.Atan2(-2,dx)*Mathf.Rad2Deg+turn,scale,sail,pigment);
            }
            Skiff(-47,1.3f,-13,.89f,true,0xD68639);
            Skiff(-26.9f,-.8f,194,.83f,false,0x9F5131);
            Skiff(-3.8f,1.3f,-14,.95f,true,0xC6452E);
            Skiff(.7f,-1.8f,190,.78f,false,0x308680);
            Skiff(14,-1.46f,-19,.87f,false,0xD79844);
            Skiff(19.3f,1.46f,202,.91f,true,0xBE4C30);
            Skiff(25.1f,-.48f,-11,.81f,false,0x326B59);
            Skiff(39.7f,-.37f,166,.95f,true,0xC97034);
            Skiff(47.1f,1.47f,21,.91f,false,0xCD5427);
            riverBoats=Flush("River skiffs and ochre sails",true,null,false);

            // The eastern raised walk and the village gardens have their
            // own grain. No long decorative strips that resemble extra roads.
            for(int i=0;i<54;i++){
                float z=10+i*.31f,x=Shore(1,z)+.86f;
                var q=new Vector2(x,z);
                if(!Clear(q,2.6f)||Frontage(q,.6f))continue;
                var p=Ground(x,z);
                Rock(p,P(.62f,.56f+.26f*R(67+i),.53f),i+147,i%3==0?0x968E70:0x737B65);
            }
            foreach(var farm in new[]{new Vector2(-34,18),new Vector2(-41,3),new Vector2(-38,-31),
                new Vector2(-24,26),new Vector2(35,19),new Vector2(42,-28),new Vector2(13,-23)}){
                for(int i=-7;i<=7;i++)
                    for(int j=-4;j<=4;j++){
                        var q=farm+new Vector2(i*.58f+j*.19f,j*.61f+Mathf.Sin(i*.27f)*.46f);
                        if(!Free(q,2.94f)||!Clear(q,2.2f))continue;
                        var root=Ground(q.x,q.y);
                        Dab(root,.83f,.62f,.66f,Glade);
                        int seed=301+i*11+j*39;
                        for(int n=0;n<4;n++)
                            Frond(root,Radial(n*1.57f+seed)*.25f,.28f+R(seed+n)*.18f,.055f,
                                j%3==0?0xD8B348:0xADC15B);
                    }
            }
            Flush("Stone bank and small village rice plots");
            for(int k=1;k<=960;k++){
                int seed=791+k*23;
                float x=(R(seed)-.5f)*144,z=(R(seed+1)-.5f)*132;
                Vector2 p=new(x,z);Vector3 at=Ground(x,z);
                float edge=Mathf.Abs(x-Channel(z))-BankWidth(z,x<Channel(z)?-1:1);
                if(edge<2.64f||!Free(p,4.48f))continue;
                float h=2.57f+R(seed+3)*2.51f+Ramp(Mathf.Abs(x),49,65)*1.27f;
                if(!Open(p,h*.41f,h*1.09f))continue;
                Tree(at,h,seed+((seed%4==1)?1:0),k%3!=0);
                if(points.Count>56000)Flush("Riparian tree clusters");
            }
            if(points.Count>0)Flush("Upland groves");
            for(int k=0;k<930;k++){
                int s=k*19+51,sign=k%2==0?1:-1;
                float z=R(s)*115-57;
                float x=Shore(sign,z)+sign*(3.4f*R(s+1)-.61f);
                var at=Ground(x,z);var q=new Vector2(x,z);
                if(at.y<-.33f||Frontage(q,.44f)||!Clear(q,2.12f))continue;
                float h=.38f+R(s+3)*.76f;
                Grass(at,s,h,true);
                if(k%3!=0){
                    var tip=at+P(.29f*h,h*1.12f,.057f);
                    Twig(at,tip,.021f,.013f,0x839648,3);
                    Twig(tip,tip+P(.16f,h*.24f,0),.062f,.023f,k%4==0?0xC68F4A:0xEAD69F,5,true);
                }else Rock(at,P(.26f,.15f,.32f),s,0x8B876A,5);
                Dab(at,.54f,.38f,.42f);
            }
            Flush("Foxtails and golden reed beds",false);
            for(int k=1;k<=3800;k++){
                int s=4011+k*13;
                float x=(R(s)-.5f)*118,z=(R(s+1)-.5f)*106;
                Vector2 p=new(x,z);Vector3 at=Ground(x,z);
                if(at.y<.42f||!Clear(p,1.97f)||!Free(p,2.28f))continue;
                if(k%8==0&&Clear(p,2.80f))Shrub(at,s,.48f+R(s+2)*.47f);
                else if(k%5==1||x>0&&z<0&&k%3==1){
                    Dab(at,.45f,.35f,.68f);
                    Rock(at,P(.19f+R(s+8)*.21f,.097f+R(s+5)*.20f,.24f),s,k%2==0?0x9A896E:0x9E9A82,5);
                }else Grass(at,s,.16f+R(s+2)*.25f);
                if(points.Count>58000)Flush("Banks and ground cover",false);
            }
            if(points.Count>0)Flush("Grass tufts and gravel",false);
        }

        private void RiverHouse(Vector3 at,int seed)
        {
            pose=Matrix4x4.TRS(at,Quaternion.Euler(0,seed%2==0?-13:12,0),Vector3.one);
            Beam(P(0,.18f,0),P(4.12f,.67f,2.89f),0x665440);
            Beam(P(0,1.32f,.15f),P(3.92f,1.69f,2.44f),0xD7AD70);
            Beam(P(0,.56f,-1.48f),P(4.48f,.22f,1.15f),0x895536);
            for(int i=-2;i<=2;i++){
                Beam(P(i,1.37f,-1.45f),P(.118f,1.86f,.13f),0x69402D);
                if(i==0)continue;
                Beam(P(i*.74f,1.39f,-1.112f),P(.64f,1.44f,.115f),i%2==0?0x75503C:0x426056);
                for(int j=-2;j<=2;j++)Beam(P(i*.74f+.114f*j,1.39f,-1.184f),P(.043f,1.34f,.039f),0x8A6142);
            }
            for(int sign=-1;sign<=1;sign+=2){
                Beam(P(0,2.568f,.97f*sign),P(4.94f,.21f,2.25f),0x774132,0,sign*29);
                for(int i=-11;i<=11;i++){
                    float x=i*.22f;
                    Twig(P(x,3.21f,0),P(x,2.11f,sign*1.98f),.115f,.113f,i%4==0?0xAE5938:0x994E35,6,true);
                }
                Beam(P(sign*2.11f,3.26f,0),P(.98f,.18f,.23f),0x583B2B,0,0,sign*17);
                Beam(P(0,2.03f,sign*1.95f),P(4.89f,.20f,.153f),0x5B382C);
                for(int j=0;j<7;j++){
                    float h=j*.145f;
                    Beam(P(sign*1.94f,2.2f+h,.02f),P(.084f,.154f,3.14f-h*3.14f),0x935B37);
                }
            }
            Twig(P(-2.41f,3.21f,0),P(2.41f,3.21f,0),.15f,.15f,0x5B3927,8,true);
            Basket(P(-1.58f,.67f,-1.67f),0xE2AE43);
            pose=Matrix4x4.identity;
        }

        // These helpers use local coordinates so each prop is assembled once into
        // the district mesh. No independent renderer, rigidbody or update per plank.
        // A still fishing tableau on the river bend. Only the skiffs ride the tide;
        // the platform is rooted into the bed and the lifted weave clears high water.
        private void PondLiftNet(Matrix4x4 frame)
        {
            pose=frame;
            const int cane=0xD9A450,bind=0x6C4531,flax=0xE8CA8D;
            for(int i=0;i<14;i++)
                Beam(P(-9.13f+i*.33f,.77f,0),P(.319f,.145f,2.41f),i%3==0?0xAC7647:0x976138);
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
            var basket=P(-7.29f,.845f,-.61f);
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
            var p=P(Shore(bank,z),h,z);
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
