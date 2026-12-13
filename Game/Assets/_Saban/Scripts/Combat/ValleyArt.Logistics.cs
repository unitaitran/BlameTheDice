using System;
using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        // Scenery for the fictional board, not a vehicle or site reconstruction.
        private static readonly Vector2 WestTruck=new(3.70f,14.3f);
        private static readonly Vector2 EastTruck=new(39.0f,9.3f);
        private static readonly Vector2 CargoYard=new(34.8f,11.3f);
        private static readonly Vector2 QuietHull=new(34.6f,31.0f);
        private static readonly Vector2 FlightApron=new(10.45f,49.7f);
        public static readonly Vector3 CargoYardFocus=new(36.5f,.55f,10.7f);
        public static readonly Vector3 StaticHullFocus=new(34.9f,.5f,31.2f);
        public static readonly Vector3 FlightApronFocus=new(12.3f,.6f,50.2f);

        private static bool LogisticsFootprint(Vector2 point)=>
            (point-WestTruck).sqrMagnitude<8.8f||(point-EastTruck).sqrMagnitude<12.2f||
            (point-CargoYard).sqrMagnitude<16.1f||(point-QuietHull).sqrMagnitude<14.0f||
            (point-FlightApron).sqrMagnitude<18.5f||
            (point-new Vector2(15.4f,53.8f)).sqrMagnitude<13.9f;

        private void LogisticsTableaux(Func<Vector2,float,bool> near){
            void Ruts(Vector2 point,float yaw,float length,float width){
                var basis=Quaternion.Euler(0,yaw,0);
                for(int j=0;j<24;j++){
                    float z=(j/23f-.5f)*length;
                    for(int side=-1;side<=1;side+=2){
                        float seed=j*11+side*7+82;
                        var q=basis*new Vector3(side*width*.5f+Mathf.Sin(z*.7f)*.21f,0,z);
                        var p=Ground(point.x+q.x,point.y+q.z);
                        Dab(p,.31f,.41f,.40f+.17f*R((int)seed));
                        if(j%3==0){
                            var left=basis*P(-.105f,0,-.026f);
                            var fwd=basis*P(0,0,.11f);
                            var t=basis*P(.20f,0,0);
                            var a=p+left+Up*.023f;
                            var b=a+t;
                            var c=b+fwd;
                            var d=a+fwd;
                            Quad(a,d,c,b,Ink(0x514636,1.05f));
                        }
                    }
                }
            }
            void Crate(Vector3 p,float scale,int tone){
                Beam(p+Up*.28f*scale,P(.54f,.56f,.50f)*scale,tone);
                foreach(float x in new[]{-.19f,.19f}){
                    Beam(p+P(x,.285f,-.258f)*scale,P(.065f,.57f,.04f)*scale,0x564b38);
                    Beam(p+P(x,.564f,0)*scale,P(.068f,.034f,.53f)*scale,0x7b6846);
                }
                for(int j=1;j<4;j++)Beam(p+P(0,j*.14f,-.270f)*scale,P(.53f,.012f,.024f)*scale,0x554a35);
            }
            void Truck(Vector2 at,float yaw,float k,bool covered){
                if(near(at,2.62f))return;
                var p=Ground(at.x,at.y);Dab(p,2.58f,2.58f,.84f,Glade);
                pose=Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,0),Vector3.one*k);
                const int iron=0x45463c,paint=0x535948;
                Beam(P(0,.47f,-.04f),P(1.19f,.21f,2.91f),iron);
                Beam(P(0,.76f,-.68f),P(1.48f,.19f,1.83f),0x645b42);
                Beam(P(0,.90f,1.06f),P(1.19f,.51f,.94f),paint);
                Beam(P(0,1.17f,.35f),P(1.40f,1.02f,.77f),paint);
                Beam(P(0,1.70f,.35f),P(1.47f,.11f,.86f),0x616553);
                Beam(P(0,1.45f,.741f),P(.98f,.31f,.027f),0x364941);
                Beam(P(0,1.45f,.755f),P(.046f,.33f,.02f),0x70715a);
                Beam(P(0,.66f,1.56f),P(1.48f,.11f,.14f),iron);
                for(int i=-1;i<=1;i+=2){
                    Beam(P(i*.714f,1.43f,.33f),P(.018f,.31f,.45f),0x35453e);
                    Beam(P(i*.69f,.99f,-.64f),P(.098f,.42f,1.69f),0x6c6249);
                    Beam(P(i*.61f,.93f,1.49f),P(.16f,.17f,.055f),0xa98b59);
                    for(int j=-1;j<=1;j+=2){
                        var c=P(i*.68f,.366f,j*.98f);
                        Twig(c-P(.14f,0,0),c+P(.14f,0,0),.324f,.324f,0x33372e,14,true);
                        var cap=c+P(i*.159f,0,0);
                        Twig(cap-P(.028f,0,0),cap+P(.029f,0,0),.137f,.137f,0x5b5f4b,10,true);
                    }
                }
                if(covered){
                    for(int n=0;n<7;n++){
                        float a=Mathf.PI*n/7,b=Mathf.PI*(n+1)/7;
                        Vector3 Arc(float angle,float z)=>P(Mathf.Cos(angle)*.731f,1.13f+Mathf.Sin(angle)*.60f,z);
                        Face(Arc(a,-1.57f),Arc(b,-1.57f),Arc(b,.025f),Arc(a,.025f),
                             Ink(0x77745b,.83f),Ink(0x7b785d),Ink(0x706f54),Ink(0x69674e));
                        Twig(Arc(a,-1.56f),Arc(b,-1.56f),.029f,.027f,0xa19769,6);
                    }
                }else{
                    Crate(P(-.34f,.85f,-.79f),.88f,0x8c754e);
                    Crate(P(.31f,.85f,-1.10f),1.0f,0x746448);
                    Crate(P(.27f,.85f,-.44f),.83f,0x7d6a4b);
                }
                pose=Matrix4x4.identity;
            }
            Ruts(WestTruck,6,6.0f,1.3f);Ruts(EastTruck,22,5.0f,1.3f);
            Truck(WestTruck,6,1.03f,true);Truck(EastTruck,22,.99f,false);
            if(!near(CargoYard,3.1f)){
                var p=Ground(CargoYard.x,CargoYard.y);Dab(p,3.72f,3.21f,.87f,Glade);Dab(p,3.5f,2.6f,.66f);
                pose=Matrix4x4.TRS(p,Quaternion.Euler(0,-12,0),Vector3.one);
                for(int side=-1;side<=1;side+=2){
                    for(int j=-1;j<=1;j++)Twig(P(side*1.58f,0,j*1.14f),P(side*1.58f,1.68f,j*1.14f),.067f,.054f,0x554936,7,true);
                    for(int j=0;j<9;j++){
                        float z=-1.16f+j*.272f;float sag=.034f*Mathf.Sin(j);
                        Face(P(0,2.39f,z),P(side*1.87f,1.44f+sag,z),
                             P(side*1.87f,1.44f+sag,z+.274f),P(0,2.39f,z+.274f),
                             Ink(0x767459),Ink(0x615e47),Ink(0x6c694e),Ink(0x7b785a));
                        Twig(P(0,2.398f,z),P(side*1.87f,1.45f+sag,z),.021f,.025f,0x9c9270,5);
                    }
                    Beam(P(side*1.57f,.92f,.14f),P(.13f,1.52f,2.00f),0x645940);
                }
                for(int i=0;i<9;i++){
                    float x=(i%4-1.5f)*.64f,z=-.71f+(i/4)*.63f;
                    Crate(P(x,0,z),.98f+(i%3)*.1f,i%2==0?0x8a7452:0x776246);
                    if(i%3==0)Crate(P(x,.64f,z),.82f,0x70634a);
                }
                pose=Matrix4x4.identity;
            }
            Flush("Supply relief | trucks and covered cargo yard");
            if(!near(QuietHull,3.12f)){
                var p=Ground(QuietHull.x,QuietHull.y);Dab(p,3.3f,3.7f,.89f,Glade);
                pose=Matrix4x4.TRS(p,Quaternion.Euler(0,29,0),Vector3.one);
                Beam(P(0,.64f,0),P(1.98f,.57f,2.93f),0x525747);
                Beam(P(0,.89f,.87f),P(1.9f,.38f,1.33f),0x626853,0,0,-13);
                Beam(P(0,1.18f,-.37f),P(1.38f,.48f,1.46f),0x61634e);
                Beam(P(0,1.45f,-.38f),P(1.22f,.17f,1.25f),0x6c6d55);
                Beam(P(.27f,1.57f,-.40f),P(.43f,.095f,.44f),0x504f41);
                Beam(P(0,1.13f,.47f),P(.38f,.25f,.38f),0x4e543f);
                for(int side=-1;side<=1;side+=2){
                    Beam(P(side*1.02f,.345f,0),P(.48f,.57f,2.99f),0x36392f);
                    for(int k=0;k<12;k++){
                        float z=(k-5.5f)*.253f;
                        Beam(P(side*1.02f,.663f,z),P(.52f,.07f,.16f),0x494b3a);
                        Beam(P(side*1.274f,.37f,z),P(.046f,.41f,.10f),0x484a3b);
                    }
                    for(int k=0;k<5;k++){
                        var center=P(side*1.272f,.35f,(k-2)*.54f);
                        Twig(center,center+P(side*.075f,0,0),.198f,.198f,0x666c54,10,true);
                    }
                }
                pose=Matrix4x4.identity;
                Grass(p+P(.87f,0,1.35f),799,.55f);Grass(p+P(-.84f,0,-1.33f),771,.49f);
                Flush("Inactive tracked vehicle | scenic silhouette");
            }

            void Transport(Vector2 point,float yaw,float size){
                var p=Ground(point.x,point.y);Dab(p,2.95f,3.5f,.82f,Glade);
                pose=Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,0),Vector3.one*size);
                const int skin=0x777f76,shade=0x5d6b67;
                Twig(P(0,.83f,-2.10f),P(0,1.02f,-.58f),.16f,.43f,shade,10,true);
                Twig(P(0,1.02f,-.60f),P(0,1.10f,1.39f),.43f,.42f,skin,12,true);
                Twig(P(0,1.10f,1.38f),P(0,1.07f,1.87f),.42f,.21f,skin,12,true);
                Beam(P(0,1.39f,1.33f),P(.48f,.13f,.38f),0x465b5b,0,0,-12);
                for(int side=-1;side<=1;side+=2){
                    Vector3 a=P(side*.20f,.94f,.71f), b=P(side*2.8f,.85f,.18f), c=P(side*2.73f,.83f,-.24f),d=P(side*.25f,.90f,-.71f);
                    if(side>0)Face(a,d,c,b,Ink(skin,1.06f),Ink(shade,1.05f),Ink(skin),Ink(skin,1.03f));
                    else Face(b,c,d,a,Ink(skin),Ink(shade),Ink(skin),Ink(skin,1.06f));
                    Twig(P(side*1.15f,.95f,-.44f),P(side*1.15f,.97f,.76f),.16f,.25f,shade,8,true);
                    Beam(P(side*1.15f,.95f,.98f),P(.72f,.055f,.055f),0x565b50,0,0,25);
                    Twig(P(side*.96f,.88f,-.06f),P(side*.98f,.25f,-.14f),.051f,.048f,shade,7,true);
                    Twig(P(side*.81f,.23f,-.14f),P(side*1.14f,.23f,-.14f),.24f,.24f,0x363d36,11,true);
                    for(int i=0;i<4;i++)Beam(P(side*.401f,1.19f,.81f-i*.32f),P(.038f,.105f,.082f),0x465853);
                }
                Beam(P(0,1.03f,-1.87f),P(2.01f,.095f,.56f),shade);
                Beam(P(0,1.41f,-1.91f),P(.092f,.76f,.55f),shade,0,0,-17);
                pose=Matrix4x4.identity;
            }
            Transport(FlightApron,-13,1.21f);
            Transport(new Vector2(15.4f,53.8f),29,.89f);
            Flush("Static transports | airfield scenery");
            Debug.Log("[Logistics art] Cargo yard, parked supply trucks, inactive silhouette and airfield transports built");
        }
    }
}