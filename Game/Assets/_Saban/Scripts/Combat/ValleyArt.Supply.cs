using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        // Woodland presentation only. Routes are supplied by the board, not by
        // the previous game. The occupied space of each prop is checked twice:
        // on the ground and as it projects toward the road in the follow camera.
        public static ValleyArt PaintSupply(Transform parent, Shader shader, Vector2[] spaces, int[][] links,
            Func<int,int,Vector2[]> route)
        {
            var root = new GameObject("Woodland | supply scenery");
            root.transform.SetParent(parent,false);
            var art = root.AddComponent<ValleyArt>();
            art.map = DienBienLayout.Create(.24f);
            art.muongThanh=true;
            art.Initialise(shader);
            art.earth.SetFloat("_MuongThanh",1);art.timber.SetFloat("_MuongThanh",1);
            art.ConfigureGrade(spaces,links,route);
            var paths = new List<Vector2[]>();
            for(int i=0;i<spaces.Length;i++)
            {
                art.Dab(art.Ground(spaces[i].x,spaces[i].y),2.15f,1.82f,.86f,Glade);
                art.Dab(art.Ground(spaces[i].x,spaces[i].y),1.60f,1.46f,.82f);
                foreach(int j in links[i])
                {
                    var path=route(i,j);
                    paths.Add(path);
                    for(int k=1;k<path.Length;k++)
                        art.Verges(path[k-1],path[k],.91f,1321+i*109+j*11+k);
                }
            }

            bool NearPath(Vector2 p,float distance)
            {
                foreach(var path in paths)
                    for(int k=1;k<path.Length;k++)
                    {
                        Vector2 a=path[k-1], d=path[k]-a;
                        float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.00001f,d.sqrMagnitude));
                        if((a+d*t-p).sqrMagnitude<distance*distance)return true;
                    }
                return false;
            }
            bool Open(Vector2 p,float radius,float height)
            {
                // Keep the octagons and selectable rings out from under eaves,
                // even when the building is in front of the pawn on screen.
                Vector2 tip=new Vector2(.30f,1.02f)*height;
                float r=1.55f+radius;
                return !NearPath(p,r) && !NearPath(p+tip*.5f,r) && !NearPath(p+tip,r);
            }
            var occupied = new List<(Vector2 center,float radius)>();
            bool Free(Vector2 p,float r)
            {
                foreach(var item in occupied)
                    if((p-item.center).sqrMagnitude < (r+item.radius)*(r+item.radius))return false;
                return true;
            }

            // Keep homes on the village side of each bend, not on top of a track.
            void House(float x,float z,float yaw,float scale,int roof,int trim)
            {
                var q=new Vector2(x,z);
                if(CampaignFootprint(q)||!Open(q,1.65f*scale,2.10f*scale))return;
                occupied.Add((q,1.78f*scale));
                var p=art.Ground(q.x,q.y);
                art.pose=Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,0),Vector3.one*scale);
                art.ThaiHouse(roof,trim,Mathf.RoundToInt(x*631+z*197));
                for(int side=-1;side<=1;side+=2)
                {
                    // Small lanterns suspended from the eaves and a slatted porch.
                    var lantern=P(side*.92f,1.08f,-.77f);
                    art.Twig(lantern,lantern+Up*.33f,.015f,.015f,0x664730);
                    art.Twig(lantern-Up*.08f,lantern+Up*.065f,.072f,.096f,0xd97034,6,true);
                    art.Twig(lantern+Up*.063f,lantern+Up*.103f,.103f,.052f,0x754020,6,true);
                    art.Beam(P(side*.64f,.692f,-.87f),P(.50f,.057f,.063f),0xc49056);
                }
                art.pose=Matrix4x4.identity;
                art.Dab(p,2.78f,2.41f,.93f,Glade);
                art.Dab(p,2.18f,1.87f,.90f);
            }
            House(2.55f,8.4f,19,1.02f,0x8a6947,0xa68450);
            House(13,9,27,1.19f,0x9c724c,0xaa864d);
            House(13.7f,19.4f,-22,1.02f,0x876042,0xa37b4a);
            House(21.1f,28.3f,16,1.22f,0x8d704a,0xba8e54);
            House(33.3f,8.25f,24,1.09f,0x75583e,0x998354);
            House(39,25.2f,-16,1.12f,0xa3784a,0xbb935a);
            House(43.8f,14.8f,9,1.16f,0x8f6344,0xb18a51);
            House(16.5f,34.7f,14,1.14f,0x866342,0xad8751);
            House(55.5f,32.8f,-12,1.19f,0x8c6947,0xb28d54);

            // Food is the goal. A pallet, tied sacks, baskets and timber show
            // where rice is handled without adding text or another HUD layer.
            foreach(int i in new[]{0,5,8,12,15,17,22,24,29,33,38,39,40,47})
            {
                for(int k=0;k<12;k++)
                {
                    float a=(i==0 ? 1.04f : i*.87f)+k*2.40f;
                    Vector2 p=spaces[i]+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*3.17f;
                    float palletScale=i==0?1.20f:1.12f;
                    if(CampaignFootprint(p)||!Open(p,.91f*palletScale,1.02f*palletScale)||!Free(p,.94f*palletScale)||Mathf.Abs(p.x-28)<2.44f)continue;
                    art.SupplyPallet(art.Ground(p.x,p.y),i*29+13,palletScale);
                    occupied.Add((p,1.03f*palletScale));
                    break;
                }
            }
            // Reserve the wheel, trough and nursery separately. Sample the whole
            // projected silhouette of each footprint against every curved edge,
            // not just the nearest tile. The close view has a 4.6:14.3:20.4 offset.
            const float bendZ=-2.35f;
            var wheel=new Vector2(SupplyRiverX(bendZ)-.28f*SupplyRiverHalf(bendZ),bendZ);
            var trough=wheel+new Vector2(-3.14f,2.03f);
            var nursery=wheel+new Vector2(-4.2f,4.4f);
            bool WheelClear(Vector2 q,float radius,float height){
                if(CampaignFootprint(q)||ScarField(q)||!Free(q,radius)||!Open(q,radius,height))return false;
                var tip=new Vector2(4.6f,20.4f)*(height/14.3f);
                // The extra .40 covers half the spacing between projected samples.
                for(int i=0;i<=10;i++)
                    if(NearPath(q+tip*(i*.1f),radius+1.95f))return false;
                return true;
            }
            bool hasWheel=WheelClear(wheel,2.62f,4.75f)&&WheelClear(trough,2.35f,3.1f)&&WheelClear(nursery,2.4f,.65f);
            if(hasWheel){
                art.PaddyWheel(wheel);
                art.PaddyMosaic(nursery-new Vector2(1.55f,1.24f),new Vector2(3.08f,2.46f),743,NearPath,Free);
                occupied.Add((wheel,2.62f));occupied.Add((trough,2.35f));occupied.Add((nursery,2.4f));
            }
            bool WheelBank(Vector2 q)=>hasWheel&&(q-wheel).sqrMagnitude<2.65f*2.65f;
            art.Flush("Stilt houses and rice storeyards");

            var fields=new[]{
                (new Vector2(1.15f,24),new Vector2(5.5f,11.2f),117),
                (new Vector2(12.1f,29.7f),new Vector2(12.5f,5.7f),271),
                (new Vector2(31.6f,26.4f),new Vector2(17.0f,8.1f),211),
                (new Vector2(30.8f,20.5f),new Vector2(5.0f,5.0f),537),
                (new Vector2(11,5.95f),new Vector2(12.4f,3.25f),649),
                (new Vector2(49.6f,25.7f),new Vector2(3.1f,8.4f),78),
                (new Vector2(36.6f,21.75f),new Vector2(10.2f,3.6f),948),
                (new Vector2(5.3f,39.5f),new Vector2(8.7f,4.8f),449),
                (new Vector2(42.5f,36.1f),new Vector2(16f,5.1f),169)
            };
            foreach(var f in fields)art.PaddyMosaic(f.Item1,f.Item2,f.Item3,NearPath,(q,rad)=>Free(q,rad)&&!CampaignFootprint(q));
            art.Flush("Muong Thanh rice field parcels and dikes",false);
            bool Field(Vector2 p){
                foreach(var f in fields)
                    if(p.x>=f.Item1.x&&p.y>=f.Item1.y&&p.x<=f.Item1.x+f.Item2.x&&p.y<=f.Item1.y+f.Item2.y)return true;
                return false;
            }


            // Frame the opening, both forks and the two bridge approaches with
            // irregular groups. Keep the gaps empty for the moving characters.
            void Grove(float x,float z,int seed)
            {
                for(int k=0;k<8;k++)
                {
                    int s=seed+k*173;
                    Vector3 p=P(x,0,z)+Radial(k*2.4f+seed)*(.62f*Mathf.Sqrt(k));
                    var q=new Vector2(p.x,p.z);
                    if(CampaignFootprint(q)||Mathf.Abs(q.x-SupplyRiverX(q.y))<2.35f||Field(q)||!Free(q,.62f))continue;
                    float h=1.97f+R(s)*1.19f;
                    if(k<3&&Open(q,h*.55f,h))
                    {
                        art.Tree(p,h,s,true);
                        occupied.Add((q,.75f));
                    }
                    else if(Open(q,.54f,.67f))
                    {
                        if(k%3==1)art.Rock(p,P(.46f,.39f,.52f),s,Stone[s%Stone.Length]);
                        else art.Shrub(p,s,.35f+R(s+91)*.27f);
                        occupied.Add((q,.38f));
                    }
                }
            }
            Grove(3.32f,5.4f,227);
            Grove(4.12f,12.4f,279);
            Grove(15.9f,10.3f,349);
            Grove(6,23.5f,141);
            Grove(23.7f,24.5f,259);
            Grove(31.9f,12.2f,377);
            Grove(31.7f,21.9f,83);
            Grove(46.9f,27.7f,49);
            Grove(51.6f,10.8f,129);
            Grove(37.6f,8.1f,131);
            for(int i=0;i<1200;i++)
            {
                int s=i*177+715;
                Vector2 q=new Vector2(R(s)*65,R(s+1)*43);
                if(CampaignFootprint(q)||ScarField(q)||Mathf.Abs(q.x-SupplyRiverX(q.y))<2.18f||NearPath(q,1.59f)||Field(q)||!Free(q,.08f))continue;
                Vector3 p=art.Ground(q.x,q.y);
                art.Grass(p,s,.13f+R(s+57)*.21f);
                if(i%6==0)art.Grass(p+P(.30f,0,.15f),s+11,.30f);
                if(i%23==0 && Open(q,.67f,.69f)&&Free(q,.58f))
                    art.Shrub(p,s,.32f+R(s+29)*.32f);
                if(i%29==0 && Free(q,1.2f))
                {
                    float h=1.85f+1.7f*R(s+31);
                    if(Open(q,h*.55f,h))art.Tree(p,h,s,true);
                }
            }
            art.Flush("Valley glades and rice terraces");
            art.SmallVillageDetails(NearPath,(q,rad)=>Free(q,rad)&&!Field(q)&&!CampaignFootprint(q));

            // The old field had three crossings in different places. Keep river
            // decoration off the two supply bridges, including the southern deck.
            for(int i=0;i<226;i++)
            {
                int s=163*i+131;
                float z=(i+R(s))*52/226-8;
                float center=SupplyRiverX(z);
                float x=center+(SupplyRiverHalf(z)+.35f*R(s+2))*(i%2==0?1:-1);
                if(WheelBank(new Vector2(x,z))||NearPath(new Vector2(x,z),2.02f))continue;
                Vector3 p=art.Ground(x,z);
                float r=.092f+.26f*R(s+1);
                art.Rock(p,P(r,r*.84f,r*1.23f),s,Stone[s%Stone.Length]);
                art.Dab(p,r*1.63f,r*1.92f,.78f);
                if(i%3!=0)art.Grass(p+P(.12f,0,.19f),s,.36f+R(s+7)*.37f,true);
                else
                {
                    Vector3 water=P(center+(R(s+5)-.5f)*2,.008f,z);
                    art.Tri(water-P(.045f,0,0),water+P(.027f,0,.26f+.46f*R(s+9)),
                        water+P(.045f,0,0),Ink(0x7cc7bb),Ink(0x369891),Ink(0xb4e0c6));
                }
            }
            art.Flush("Riverbank and ripples");
            art.RiverVerge((q,r)=>WheelBank(q)||NearPath(q,r));
            art.MuongThanhRidgeGroves(NearPath);
            art.PeriodDetails(NearPath,(q,rad)=>Free(q,rad)&&!Field(q)&&!CampaignFootprint(q));
            art.ForestEdges(NearPath,(q,rad)=>Free(q,rad)&&!Field(q)&&!CampaignFootprint(q)&&!ScarField(q));
            art.CampaignTableaux(NearPath);
            art.ValleyScars(NearPath);
            art.SupplyBridge(18);
            art.Bridge(-11,2.78f,false);
            art.BasinZones(NearPath);
            art.Finish();
            return art;
        }

        private void SupplyPallet(Vector3 p,float yaw,float scale=1f)
        {
            Dab(p,1.8f,1.41f,.91f,Glade);
            Dab(p,1.08f,.86f,.83f);
            pose=Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,0),Vector3.one*scale);
            for(int i=-2;i<=2;i++)
                Beam(P(i*.266f,.087f,0),P(.251f,.168f,.91f),i%2==0?0x9f693e:0xb88b58);
            for(int i=0;i<3;i++)
            {
                Vector3 basePoint=P((i-1)*.38f,.17f,i%2==0?.12f:-.14f);
                float h=i%2==0?.55f:.47f;
                var neck=basePoint+Up*h;
                var waist=basePoint+Up*(h*.53f);
                Twig(basePoint,waist,.18f,.217f,0xd7af73,8);
                Twig(waist,neck,.217f,.063f,0xeac58c,8);
                Twig(neck,neck+Up*.085f,.058f,.126f,0xe0b57b,7,true);
                Twig(neck-Up*.032f,neck+Up*.022f,.089f,.083f,0x744326,7,true);
                Twig(waist-Up*.023f,waist+Up*.013f,.224f,.226f,0x95612e,8,true);
            }
            pose=Matrix4x4.identity;
        }

        private void SupplyBridge(float z)
        {
            const int steel=0x596356, edge=0x87917d;
            const float start=24.73f, pitch=.81f, width=1.30f;
            for(int i=0;i<33;i++)
                Beam(P(24.70f+i*.205f,.122f,z),P(.201f,.087f,width),i%2==0?0x8c795a:0xa58b63);
            for(int sign=-1;sign<=1;sign+=2)
            {
                float zz=z+width*.51f*sign;
                Beam(P(28,.16f,zz),P(6.65f,.13f,.11f),steel);
                Beam(P(28,.88f,zz),P(6.65f,.085f,.095f),edge);
                for(int i=0;i<=8;i++){
                    float x=start+i*pitch;
                    Beam(P(x,.51f,zz),P(.066f,.78f,.073f),steel);
                    Beam(P(x,.22f,zz),P(.142f,.12f,.15f),edge);
                    if(i==8)continue;
                    Twig(P(x,.23f,zz),P(x+pitch,.84f,zz),.033f,.033f,steel);
                    Twig(P(x,.84f,zz),P(x+pitch,.23f,zz),.031f,.031f,edge);
                    Beam(P(x+.4f,.07f,z),P(.10f,.095f,1.79f),0x52594f);
                }
                Beam(P(24.79f,.064f,zz),P(.46f,.17f,.21f),0x8e8770);
                Beam(P(31.18f,.064f,zz),P(.47f,.17f,.21f),0x8e8770);
            }

            Flush("Muong Thanh | Bailey steel truss");
        }
    }
}










