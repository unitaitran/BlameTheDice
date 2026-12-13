using System;
using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        // Art anchors on the compressed board. They are not a period survey.
        public static readonly Vector3 AirfieldPoint=new(12.55f,.5f,48.75f);
        public static readonly Vector3 HistoricRoofPoint=new(19.75f,1.12f,20.8f);
        public static readonly Vector3 SupplyShelterPoint=new(9.90f,1.0f,7.05f);

        private static bool CampaignFootprint(Vector2 p)
        {
            if(LogisticsFootprint(p))return true;
            if(p.x>9.35f&&p.x<16.5f&&p.y>43.2f&&p.y<62.2f)return true;
            if((p-new Vector2(HistoricRoofPoint.x,HistoricRoofPoint.z)).sqrMagnitude<7.3f)return true;
            return (p-new Vector2(SupplyShelterPoint.x,SupplyShelterPoint.z)).sqrMagnitude<6.7f;
        }

        private void CampaignTableaux(Func<Vector2,float,bool> near)
        {
            // Steel-panel texture references the 1954 airfield; no modern markings,
            // working aircraft, flight systems, or connection to the board route.
            Vector2 field=new(AirfieldPoint.x,AirfieldPoint.z);
            for(int row=0;row<39;row++){
                float z=44.1f+row*.44f;
                for(int k=-2;k<=2;k++){
                    int seed=515+row*81+k*17;
                    float x=field.x+k*.64f+Mathf.Sin(row*.11f)*.14f;
                    if(near(new Vector2(x,z),1.9f))continue;
                    Vector3 Foot(float dx,float dz,float y)=>Ground(x+dx,z+dz)+Up*y;
                    int color=R(seed)>.48f?0x756d5b:0x6b695d;
                    if(k==2&&R(seed+7)<.13f)continue;
                    Face(Foot(-.31f,-.21f,.034f),Foot(-.31f,.21f,.034f),
                         Foot(.31f,.21f,.034f),Foot(.31f,-.21f,.034f),
                         Ink(color,.86f),Ink(color,1.07f),Ink(color,1.12f),Ink(color,.93f));
                    for(int slot=-1;slot<=1;slot++)
                    for(int col=-1;col<=1;col++){
                        float dx=slot*.165f,dz=col*.112f;
                        var q=Foot(dx,dz,.041f);
                        if((row+k+slot)%3!=0)
                            Quad(q+P(-.056f,0,-.019f),q+P(-.056f,0,.019f),q+P(.056f,0,.019f),q+P(.056f,0,-.019f),Ink(0x4e4b3e));
                    }
                    if(k<0)Dab(Foot(-.3f,0,0),.41f,.42f,.57f,Glade);
                }
                if(row%3==0){
                    Vector3 shoulder=Ground(field.x+(row%2==0?-2.16f:2.14f),z);
                    Dab(shoulder,.85f,1.03f,.88f,Glade);
                    Grass(shoulder,831+row*47,.31f);
                    if(row%6==0){
                        var anchor=shoulder+P(.11f,.09f,-.30f);
                        Beam(anchor,P(.52f,.086f,.175f),0x806245,12+row);
                        Rock(shoulder,P(.28f,.19f,.24f),row+39,0x827660,6);
                    }
                }
            }
            Flush("Historical steel-mat airfield",false);

            // Exterior-only scenery. The low arch and weathered sack silhouettes
            // distinguish this historical landmark from a village house.
            var qRoof=new Vector2(HistoricRoofPoint.x,HistoricRoofPoint.z);
            var roof=Ground(qRoof.x,qRoof.y);
            pose=Matrix4x4.TRS(roof,Quaternion.Euler(0,21,0),Vector3.one);
            const float span=1.47f;
            for(int z=-7;z<7;z++)
            for(int arc=0;arc<12;arc++){
                float t0=arc*Mathf.PI/12,t1=(arc+1)*Mathf.PI/12;
                float za=z*.255f,zb=(z+1)*.255f;
                Vector3 L(float angle,float zz,float bias)=>P(Mathf.Cos(angle)*(span+bias),.19f+Mathf.Sin(angle)*(.91f+bias),zz);
                int steel=z%3==0?0x626456:0x6d6b5a;
                Face(L(t0,za,0),L(t1,za,0),L(t1,zb,0),L(t0,zb,0),
                    Ink(steel,.95f),Ink(steel,1.06f),Ink(steel,1.12f),Ink(steel,.88f));
                Twig(L(t0,za,.018f),L(t1,za,.018f),.035f,.035f,0x53574d,4);
            }
            for(int end=-1;end<=1;end+=2){
                Vector3 mid=P(0,.22f,end*1.785f);
                for(int k=0;k<10;k++){
                    float u=k*Mathf.PI/10,v=(k+1)*Mathf.PI/10;
                    var a=mid+P(Mathf.Cos(u)*span,Mathf.Sin(u)*.88f,0);
                    var b=mid+P(Mathf.Cos(v)*span,Mathf.Sin(v)*.88f,0);
                    if(end>0)Tri(mid,a,b,Ink(0x4d5146),Ink(0x666653),Ink(0x646353));
                    else Tri(mid,b,a,Ink(0x4d5146),Ink(0x666653),Ink(0x646353));
                }
                // Closed silhouettes; no interior or real layout.
                Beam(P(-.24f,.39f,end*1.80f),P(.49f,.67f,.056f),0x3d4038);
                Beam(P(-.24f,.71f,end*1.83f),P(.60f,.074f,.072f),0x76725a);
            }
            for(int side=-1;side<=1;side+=2){
                for(int k=0;k<8;k++){
                    int seed=751+k*49+side*73;
                    Vector3 p=P(side*(1.14f+.13f*R(seed)),.43f+(k%3==0?.09f:0),(-3.5f+k)*.47f);
                    Rock(p,P(.28f,.23f,.31f),seed,k%3==0?0xa29775:0x8e8467,7);
                    if(k%2==0)Rock(p+P(-side*.24f,.20f,.12f),P(.24f,.15f,.28f),seed+33,0x8b8065,6);
                }
            }
            pose=Matrix4x4.identity;
            Dab(roof,2.85f,2.54f,.89f,Glade);
            Dab(roof,2.5f,2.11f,.84f);
            Flush("Historical exterior silhouette");

            // A fictional supply pause, built from details of the material culture:
            // woven carrying baskets, shoulder pole, sacks and a laden bicycle.
            var spot=Ground(SupplyShelterPoint.x,SupplyShelterPoint.z);
            pose=Matrix4x4.TRS(spot,Quaternion.Euler(0,-19,0),Vector3.one*.87f);
            for(int x=-1;x<=1;x+=2)
            for(int z=-1;z<=1;z+=2){
                Vector3 p=P(x*1.08f,0,z*.67f);
                Twig(p,p+Up*(x>0?1.57f:1.24f),.058f,.044f,0x785740,6,true);
                Twig(p+Up*.94f,p+P(-x*.42f,1.34f,0),.031f,.025f,0x9a7248);
            }
            for(int k=0;k<8;k++){
                float x=(k-3.5f)*.316f;
                float y=1.41f+x*.135f;
                Beam(P(x,y,0),P(.331f,.09f,1.79f),k%2==0?0x98805b:0xa38b62,0,0,7.3f);
                Beam(P(x,y-.02f,-.88f),P(.312f,.093f,.071f),0x73654a,0,0,7.3f);
            }
            Beam(P(0,.31f,.40f),P(1.41f,.114f,.42f),0x8c643f);
            Beam(P(-.48f,.18f,.41f),P(.20f,.34f,.22f),0x634c35);
            Beam(P(.48f,.18f,.44f),P(.22f,.34f,.22f),0x634c35);
            for(int k=0;k<2;k++){
                var p=P(.55f+k*.45f,0,-.43f);
                Twig(p,p+Up*.36f,.16f,.23f,0x98734b,11,true);
                for(int j=1;j<6;j++){
                    float t=j/6f;
                    Twig(p+Up*(.36f*t),p+Up*(.36f*t+.019f),.171f+.068f*t,.174f+.068f*t,0xb49560,11);
                }
                Twig(p+Up*.36f,p+Up*.372f,.222f,.225f,0x634f35,12,true);
                for(int i=0;i<10;i++){
                    var side=Radial(i*Mathf.PI*.2f);
                    Twig(p+side*.159f,p+side*.225f+Up*.38f,.008f,.007f,0xa28251,3);
                }
            }
            Twig(P(-.82f,.44f,-.47f),P(1.34f,.44f,-.36f),.033f,.027f,0xbb975f,5);
            Beam(P(-.42f,.14f,-.44f),P(.56f,.26f,.51f),0x96724e);
            pose=Matrix4x4.identity;
            Dab(spot,2.11f,1.69f,.9f,Glade);
            SupplyBike(Ground(9.22f,10.3f),-28,1954);
            Flush("Dân công supply stop and woven baskets");
            LogisticsTableaux(near);
        }
    }
}


