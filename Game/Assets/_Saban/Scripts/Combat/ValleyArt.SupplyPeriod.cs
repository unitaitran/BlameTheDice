using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private void ForestEdges(System.Func<Vector2,float,bool> near,
            System.Func<Vector2,float,bool> free)
        {
            // Wooded shoulders frame, rather than replace, the open rice basin.
            // A projected-canopy check also clears the camera's line to the road.
            var belts=new[]{
                new Vector4(-9,-4,13,42),   // west foreground and approach
                new Vector4(-12,32,27,25), // north-west slope
                new Vector4(33,42,34,20),  // north-east slope
                new Vector4(64,-6,21,56),  // eastern ridge
                new Vector4(3,-10,19,13),  // south foreground
                new Vector4(39,-9,29,11),  // south-east verge
                new Vector4(0,-20,25,10),  // distant slope
                new Vector4(69,33,17,28)
            };
            int total=0;
            for(int patch=0;patch<belts.Length;patch++){
                var b=belts[patch];
                int seed=531+patch*6379;
                for(int i=0;i<112;i++){
                    int s=seed+i*157;
                    Vector2 q=new Vector2(b.x+R(s)*b.z,b.y+R(s+37)*b.w);
                    float canopy=Mathf.PerlinNoise(q.x*.122f+5,q.y*.102f+12);
                    if(canopy<.38f&&R(s+7)<.84f)continue;
                    if(Mathf.Abs(q.x-SupplyRiverX(q.y))<3.7f||!free(q,.82f))continue;
                    bool far=q.x<-7||q.x>74||q.y>46||q.y<-9;
                    float h=(2.12f+R(s+21)*1.85f)*(far?1.20f:.96f);
                    float radius=h*.47f;
                    Vector2 back=new Vector2(.29f,1.04f)*h;
                    if(near(q,1.40f+radius)||near(q+back*.55f,1.4f+radius)||
                        near(q+back,1.25f+radius))continue;
                    // Outside the inner lane keep clumps, not an evenly spaced plantation.
                    Vector3 p=Ground(q.x,q.y);
                    Tree(p,h,s,!far&&i%2==0);
                    if(!far && i%3==0){
                        Shrub(p+P(.51f,0,.18f),s,.55f+R(s+22)*.43f);
                        Fern(p+P(-.42f,.008f,.55f),s,.48f);
                    }
                    if(!far&&i%9==0)Rock(Ground(q.x-.72f,q.y-.62f),P(.62f,.33f,.58f),s,0x817865,7);
                    total++;
                }
                Flush("Basin forest belt "+patch,patch<6,project:patch<6);
            }
            Debug.Log($"[Muong Thanh scenery] {total} additional belt trees");
        }

        private void Fern(Vector3 p,int seed,float size)
        {
            for(int i=0;i<7;i++){
                var dir=Radial(i*6.283185f/7+seed*.09f);
                var side=P(-dir.z,0,dir.x);
                for(int k=1;k<=6;k++){
                    float a=k/7f;
                    Vector3 basePoint=p+dir*(a*size)+Up*(Mathf.Sin(a*2.6f)*.46f*size);
                    float width=size*(1-a)*.28f;
                    Frond(basePoint,(dir*.11f+side*.86f)*width,.029f,.032f,0x668553);
                    Frond(basePoint,(dir*.11f-side*.86f)*width,.029f,.032f,0x769159);
                }
                Twig(p,p+dir*size*.99f+Up*size*.26f,.013f,.006f,0x808e52,3);
            }
        }

        private void RiverVerge(System.Func<Vector2,float,bool> near)
        {
            for(int i=0;i<135;i++){
                int s=5011+i*193;
                float z=R(s)*57-5f, sign=i%2==0?-1:1;
                float x=SupplyRiverX(z)+sign*(SupplyRiverHalf(z)+.21f+R(s+19)*.93f);
                var q=new Vector2(x,z);
                if(near(q,1.75f))continue;
                Vector3 p=Ground(x,z);
                if(i%5==0)Fern(p,s,.24f+.29f*R(s+71));
                else Grass(p,s,.21f+R(s+57)*.44f,true);
                if(i%7==0)Rock(p,P(.23f,.12f,.37f),s,Stone[s%Stone.Length],6);
                if(i%13==0 && !near(q,2.6f)){
                    Vector3 dir=Radial(s*.46f)*(.35f+.29f*R(s));
                    Twig(p+Up*.055f,p+dir+Up*.09f,.068f,.035f,0x685742,6,true);
                    Twig(p+dir*.45f+Up*.07f,p+dir*.67f+P(.028f,.18f,-.04f),.024f,.013f,0x80694a,4);
                }
            }
            Flush("Riparian fern, shingle and driftwood");
        }

        // Static, fictionalized traces of disturbance, not locations or layouts of real works.
        private void WornClearing(Vector2 q,int seed,float size)
        {
            Vector3 p=Ground(q.x,q.y);
            Dab(p,1.67f*size,1.35f*size,.87f,Glade);
            Dab(p,1.43f*size,1.06f*size,.88f);
            const int n=15;
            for(int k=0;k<n;k++){
                float a=k*6.283185f/n,b=(k+1)*6.283185f/n;
                Vector3 On(float angle,float factor,float y,int s){
                    var x=p+Vector3.Scale(Radial(angle),P(.99f,0,.71f))*
                        (size*factor*(.82f+.21f*R(seed+s)));
                    return Ground(x.x,x.z)+Up*y;
                }
                Vector3 l=On(a,.34f,.020f,k),r=On(b,.34f,.020f,(k+1)%n);
                var A=On(a,.72f,.14f*size,k);var B=On(b,.72f,.14f*size,(k+1)%n);
                var O=On(a,1.02f,.035f,k);var T=On(b,1.02f,.035f,(k+1)%n);
                var color=Ink(0x775939,.89f+R(seed+k*13)*.23f);
                Face(l,r,B,A,Ink(0x66513a),Ink(0x6a523a),color,color);
                Face(A,B,T,O,color,color,Ink(0x876d47),Ink(0x958052));
                Tri(p+Up*.026f,r,l,Ink(0x5c4938),Ink(0x745c3f),Ink(0x6a5339));
            }
            for(int i=0;i<10;i++){
                Vector3 p0=p+Radial(i*2.39996f+seed)*size*(.83f+.43f*R(seed+i));
                p0=Ground(p0.x,p0.z);
                Rock(p0,P(.14f+.20f*R(seed+i*17),.093f,.17f),seed+i*77,0x887657,5);
            }
            for(int i=0;i<3;i++){
                float angle=seed+i*1.47f;
                Vector3 u=Radial(angle);
                Vector3 at=p+u*size*(.79f+.20f*R(seed+i*2));
                at=Ground(at.x,at.z);
                Twig(at+Up*.035f,at+Radial(angle+1.77f)*(.55f+.15f*R(seed+i))+Up*.085f,
                    .063f,.045f,i%2==0?0x65523e:0x805b3f,5,true);
            }
        }

        private void SupplyBike(Vector3 p,float yaw,int seed)
        {
            pose=Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,8f),Vector3.one*.92f);
            const int rubber=0x3e3b32,metal=0x6e6c59,frame=0x615e42;
            for(int w=-1;w<=1;w+=2)
            {
                Vector3 hub=P(w*.59f,.36f,0);
                for(int k=0;k<18;k++){
                    float a=k*6.283185f/18,b=(k+1)*6.283185f/18;
                    var l=hub+P(Mathf.Cos(a),Mathf.Sin(a),0)*.318f;
                    var r=hub+P(Mathf.Cos(b),Mathf.Sin(b),0)*.318f;
                    Twig(l,r,.025f,.025f,rubber,4);
                    if(k%2==0)Twig(hub,l,.009f,.008f,metal,3);
                }
            }
            var bottom=P(-.09f,.43f,0);var seat=P(-.27f,.80f,0);var front=P(.44f,.82f,0);
            Twig(bottom,front,.037f,.034f,frame);Twig(front,seat,.033f,.035f,frame);
            Twig(seat,bottom,.033f,.035f,frame);Twig(seat,P(-.59f,.36f,0),.030f,.025f,frame);
            Twig(bottom,P(-.59f,.36f,0),.023f,.025f,frame);Twig(front,P(.59f,.36f,0),.036f,.023f,frame);
            Beam(seat+P(-.035f,.075f,0),P(.22f,.061f,.18f),0x6f533d);
            Twig(front,front+P(.09f,.14f,0),.024f,.023f,metal);
            Twig(front+P(.09f,.14f,-.13f),front+P(.09f,.14f,.13f),.025f,.024f,frame);
            Beam(P(-.60f,.70f,0),P(.57f,.052f,.27f),0x96714e);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 sack=P(-.604f,.58f,side*.19f);
                Twig(sack-Up*.17f,sack+Up*.03f,.13f,.18f,0xd4b780,7,true);
                Twig(sack+Up*.03f,sack+Up*.205f,.18f,.13f,0xc5a978,7,true);
                Beam(sack+Up*.076f,P(.325f,.041f,.35f),0x7d633e);
            }
            pose=Matrix4x4.identity;
            Dab(p,.92f,.71f,.64f);
        }

        private void PeriodDetails(System.Func<Vector2,float,bool> near,
            System.Func<Vector2,float,bool> free)
        {
            bool Spot(Vector2 q,float radius,float height){
                if(!free(q,radius)||Mathf.Abs(q.x-SupplyRiverX(q.y))<SupplyRiverHalf(q.y)+radius+.35f)return false;
                return !near(q,1.34f+radius)&&!near(q+new Vector2(.27f,1.04f)*height,1.41f+radius);
            }
            foreach(var q in new[]{new Vector2(57.6f,10.4f),new Vector2(53.7f,12.7f),
                new Vector2(55.7f,15.1f),new Vector2(52.0f,16.1f),new Vector2(59.5f,9.4f),
                new Vector2(35.0f,9.2f),new Vector2(49.4f,15.2f)})
                if(Spot(q,.95f,.27f))WornClearing(q,Mathf.RoundToInt(q.x*123+q.y*179),.93f+R((int)(q.x*91))*.36f);
            foreach(var q in new[]{new Vector2(11.8f,6.65f),new Vector2(12.9f,11.8f),new Vector2(14.3f,17.85f),
                new Vector2(34.8f,13.3f),new Vector2(39.5f,8.3f),new Vector2(22.9f,23.3f),
                new Vector2(46.1f,27.1f),new Vector2(54.0f,32.5f)})
                if(Spot(q,.72f,.93f))SupplyBike(Ground(q.x,q.y),q.x*11+q.y*3,Mathf.RoundToInt(q.x*164));
            Flush("Period rice bicycles and weathered ground");
        }
    }
}


