using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private void RiverPromenade(Vector2[] path,bool riverwalk)
        {
            Vector3 lastL=default,lastR=default;
            bool prev=false;
            float post=0;
            for(int i=1;i<path.Length;i++){
                Vector2 p=path[i-1],q=path[i],mid=(p+q)*.5f;
                if(Channel(mid.x,mid.y)>9.5f&&!riverwalk){prev=false;continue;}
                var vector=(q-p).normalized;
                var side=At(new Vector2(vector.y,-vector.x));
                float yaw=Mathf.Atan2(vector.x,vector.y)*Mathf.Rad2Deg;
                float a=GalleryRoadY(p),b=GalleryRoadY(q),len=(q-p).magnitude;
                var center=At(mid,(a+b)*.5f);
                float pitch=-Mathf.Atan2(b-a,len)*Mathf.Rad2Deg;
                // The board surface uses the sampled grid. Only the low fascia and supports
                // are drawn here, keeping both feet clear even across the longest branches.
                Beam(center-Up*.25f,P(2.94f,.347f,len+.052f),0x73473B,yaw,pitch);
                post+=len;
                if(post<1.84f)continue;
                post=0;
                if(i<5||i>path.Length-5)continue;
                for(int j=-1;j<=1;j+=2){
                    var rail=center+side*(1.6f*j);
                    Twig(rail-Up*(rail.y+1),rail+Up*.55f,.113f,.093f,0x604437,6,true);
                    Twig(rail+Up*.48f,rail+Up*.61f,.126f,.126f,0xCE9D55,6,true);
                    if(prev)Twig((j<0?lastL:lastR)+Up*.36f,rail+Up*.36f,.044f,.044f,0xB28D64);
                    if(j<0)lastL=rail;else lastR=rail;
                }
                prev=true;
            }
        }

        private void GalleryBarrier(Vector2[] path,bool rain)
        {
            for(int end=0;end<=1;end++){
                int i=end==0?0:path.Length-1,dir=end==0?1:-1;
                while(Vector2.Distance(path[i],path[end==0?0:path.Length-1])<4.68f)i+=dir;
                var p=path[i];Vector2 d=(path[i+1]-path[i-1]).normalized;
                var at=At(p,GalleryRoadY(p));
                float yaw=Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg;
                pose=Matrix4x4.TRS(at,Quaternion.Euler(0,yaw,0),Vector3.one);
                for(int j=-1;j<=1;j+=2){
                    var post=P(1.32f*j,0,0);
                    Twig(post-Up*.73f,post+Up*1.19f,.123f,.109f,0x563637,7,true);
                    Twig(post+Up*.93f,post+Up*1.32f,.18f,.18f,rain?0xF04732:0x6EE4A9,8,true);
                    Twig(post+Up*1.32f,post+Up*1.43f,.23f,.1f,0x563637,6,true);
                }
                if(rain){
                    Beam(P(0,.66f,0),P(2.83f,.36f,.23f),0xBE3828);
                    for(int k=-2;k<=2;k++)Beam(P(k*.53f,.66f,0),P(.22f,.35f,.25f),0xFFE8A1,0,0,-21);
                    Beam(P(0,1.36f,0),P(.99f,.99f,.24f),0xFFF0C4,0,0,45);
                    Beam(P(0,1.36f,0),P(.86f,.86f,.27f),0xAE2B1F,0,0,45);
                    Beam(P(0,1.36f,0),P(.88f,.185f,.315f),0xFFF3C3,0,0,45);
                }
                pose=Matrix4x4.identity;
            }
        }

        private void PaperLamp(Vector3 top,float s)
        {
            Twig(top,top-Up*(.24f*s),.026f,.018f,0x472C21);
            var p=top-Up*(.58f*s);
            Twig(p-Up*(.32f*s),p-Up*(.21f*s),.16f*s,.27f*s,0xD44621,8);
            Twig(p-Up*(.21f*s),p+Up*(.21f*s),.27f*s,.27f*s,0xFF9D33,8);
            Twig(p+Up*(.21f*s),p+Up*(.34f*s),.27f*s,.158f*s,0xF45726,8,true);
            Twig(p-Up*(.035f*s),p+Up*(.035f*s),.282f*s,.282f*s,0xFFE891,8);
            Twig(p-Up*(.32f*s),p-Up*(.57f*s),.04f*s,.068f*s,0xAE3121,6);
        }

        private void GalleryHouse(float x,float z,float yaw,bool exhibit,int seed)
        {
            var p=Ground(x,z);
            Dab(p,5.1f,5.5f,1,Glade);Dab(p,4.9f,3.3f,.81f);
            pose=Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,0),Vector3.one);
            Beam(P(0,-.22f,0),P(5.08f,.82f,4.55f),0xA15742);
            Beam(P(0,1.47f,.21f),P(4.55f,2.82f,2.79f),exhibit?0xE6BA7D:0xDBBC90);
            for(int i=-2;i<=2;i++){
                float a=i*1.03f;
                Beam(P(a,1.56f,-1.28f),P(.91f,2.44f,.14f),0x59352B);
                Beam(P(a,1.67f,-1.365f),P(.8f,1.68f,.049f),exhibit?0xFFE6A4:0xE89E52);
                if(exhibit){
                    Beam(P(a,1.68f,-1.414f),P(.63f,.79f,.048f),0x814D36);
                    Beam(P(a,1.68f,-1.45f),P(.55f,.69f,.047f),0xFFDB99);
                    Beam(P(a,1.57f,-1.48f),P(.44f,.22f,.03f),i%2==0?0x548E88:0xC47644);
                    Beam(P(a+.112f,1.83f,-1.48f),P(.129f,.137f,.034f),0xD05B35);
                }else{
                    Beam(P(a,1.67f,-1.42f),P(.067f,1.68f,.056f),0x7B4738);
                    Beam(P(a,1.87f,-1.42f),P(.8f,.073f,.06f),0x7B4738);
                }
            }
            int roof=exhibit?0x8D4336:0x2B485F;
            for(int j=-1;j<=1;j+=2){
                Beam(P(0,3.23f,.16f+j*1.04f),P(5.44f,.152f,2.36f),roof,0,j*24);
                Beam(P(j*2.17f,1.34f,-2.06f),P(.14f,2.54f,.15f),0x6B4135);
                PaperLamp(P(j*1.75f,2.52f,-2.42f),.94f);
                for(int k=-8;k<=8;k++)
                    Beam(P(k*.32f,3.334f,.16f+j*1.04f),P(.064f,.066f,2.36f),exhibit?0xB66847:0x456074,0,j*24);
            }
            Beam(P(0,3.77f,.15f),P(5.68f,.143f,.215f),0x754B39);
            for(int i=-5;i<=5;i++){
                int fabric=(i+seed)%3==0?0xE2B36D:roof;
                Beam(P(i*.457f,2.69f,-1.99f),P(.458f,.075f,1.48f),fabric,0,-14);
                Beam(P(i*.457f,2.44f,-2.692f),P(.448f,.19f,.066f),fabric);
            }
            pose=Matrix4x4.identity;
        }

        // A public garden landmark, not part of the route graph. The vault is open
        // through the wall, with a shaded soffit and a lighter ring of wedge stones.
        private void GalleryGate(Matrix4x4 frame)
        {
            var origin=frame.MultiplyPoint3x4(Vector3.zero);
            Dab(origin,6.3f,3.8f,.96f,Glade);
            Dab(origin,5.1f,2.6f,.87f);
            pose=frame;
            const int limestone=0xE4BA82,brick=0xAB573D,teak=0x633831;
            const float radius=1.44f,spring=1.51f,face=1.29f;
            Vector3 Arc(float t,float r,float z)=>P(r*Mathf.Cos(t),spring+r*Mathf.Sin(t),z);
            for(int i=0;i<17;i++){
                float a=i*Mathf.PI/17,b=(i+1)*Mathf.PI/17;
                var u=Arc(a,radius,-face);var v=Arc(b,radius,-face);
                var w=Arc(a,radius,face);var q=Arc(b,radius,face);
                Quad(u,v,P(v.x,3.54f,-face),P(u.x,3.54f,-face),Ink(brick));
                Quad(q,w,P(w.x,3.54f,face),P(q.x,3.54f,face),Ink(0x844032));
                Quad(v,u,w,q,Ink(0x593937));
                float outer=i==8?1.93f:1.79f;
                Quad(Arc(a,radius,-1.35f),Arc(b,radius,-1.35f),Arc(b,outer,-1.35f),Arc(a,outer,-1.35f),
                    Ink(i==8?0xFFE5A7:i%2==0?limestone:0xBE8A62));
            }
            // Running bond on the sunlit faces only. Use the existing painted
            // batch so these weathered bricks never become individual renderers.
            void Bond(float x,float width,float z,int rows,int seed){
                for(int j=0;j<rows;j++)for(int k=0;k<=Mathf.CeilToInt(width/.69f);k++){
                    float u=x+.69f*k-.345f*(j%2),a=Mathf.Max(u,x)+.013f,b=Mathf.Min(u+.69f,x+width)-.013f;
                    if(b<=a)continue;
                    float y=.24f+j*.246f,r=R(seed+j*31+k);
                    int tint=j<3&&r<.26f?0x736940:r<.31f?0xA04A35:r<.7f?0xB85E42:0xC37A50;
                    Quad(P(a,y,z),P(a,y+.221f,z),P(b,y+.221f,z),P(b,y,z),Ink(tint));
                }
            }
            for(int s=-1;s<=1;s+=2){
                Beam(P(s*2.62f,1.52f,0),P(2.36f,4.04f,2*face),0x834334);
                Bond(s<0?-3.8f:1.44f,2.36f,-1.31f,13,312+s);
                Beam(P(s*1.615f,.77f,-1.32f),P(.35f,1.52f,.13f),limestone);
                Beam(P(s*1.63f,1.5f,-1.36f),P(.52f,.13f,.21f),0xECC693);
                Beam(P(s*3.54f,1.65f,-1.3f),P(.36f,3.54f,.24f),0xB46C46);
                Beam(P(s*3.54f,3.28f,-1.32f),P(.59f,.23f,.37f),limestone);
                Beam(P(s*6.95f,.76f,.28f),P(6.4f,3.06f,1.6f),0x803E31);
                Bond(s<0?-10.15f:3.75f,6.4f,-.54f,8,911+s);
                Beam(P(s*6.95f,2.27f,.28f),P(6.53f,.2f,1.79f),0xD0A26F);
                for(int k=0;k<13;k++){
                    float x=s*(3.97f+.496f*k),r=R(53+k*9+s);
                    Beam(P(x,2.42f,.28f),P(.488f,.16f,1.76f),r<.54f?0x746B45:0x965C42);
                    if(r<.54f)Beam(P(x,2.36f-.44f*r,-.63f),P(.42f,.17f+.88f*r,.097f),0x768048);
                }
                for(int z=-1;z<=1;z+=2){
                    Beam(P(s*2.23f,4.56f,z*.98f),P(.34f,1.45f,.34f),teak);
                    Beam(P(s*1.04f,4.56f,z*.98f),P(.24f,1.45f,.24f),0x9B4331);
                    Beam(P(s*2.23f,4.96f,z*.98f),P(.65f,.19f,.49f),limestone);
                }
            }
            Beam(P(0,-.1f,0),P(7.93f,.7f,3.13f),0x877055);
            Beam(P(0,.02f,-1.7f),P(3.82f,.28f,.56f),0xB59670);
            Beam(P(0,3.52f,0),P(7.98f,.23f,2.98f),limestone);
            Beam(P(0,3.76f,0),P(7.76f,.26f,2.82f),0x9D5C41);
            Beam(P(0,5.14f,0),P(5.48f,.25f,2.51f),teak);
            Beam(P(0,5.28f,0),P(5.6f,.09f,2.62f),limestone);
            // Glazed ridges run up two concave roof slopes. Lift the gable
            // corners and outline the silhouette against both rain and foliage.
            for(int s=-1;s<=1;s+=2){
                Vector3 Eave(float t)=>P(t*3.11f,5.17f+.45f*Mathf.Pow(t,6),s*1.74f);
                Vector3 Knee(float t)=>P(t*2.73f,5.49f+.29f*Mathf.Pow(t,6),s*.84f);
                Vector3 Peak(float t)=>P(t*2.32f,6.13f+.12f*Mathf.Pow(t,6),0);
                for(int k=-12;k<12;k++){
                    float a=s*k/12f,b=s*(k+1)/12f;
                    var tile=Ink(k%2==0?0x426A69:0x35585D);
                    Quad(Eave(a),Eave(b),Knee(b),Knee(a),tile);
                    Quad(Knee(a),Knee(b),Peak(b),Peak(a),tile);
                    Twig(Eave(a),Knee(a),.036f,.035f,0x688783);
                    Twig(Knee(a),Peak(a),.035f,.033f,0x688783);
                    Twig(Eave(a),Eave(b),.074f,.074f,limestone,5);
                }
                for(int edge=-1;edge<=1;edge+=2){
                    Twig(Eave(edge),Knee(edge),.106f,.091f,0xBD8655,6);
                    Twig(Knee(edge),Peak(edge),.091f,.12f,0xBD8655,6);
                    Twig(Eave(edge),Eave(edge)+P(edge*.24f,.29f,s*.08f),.107f,.022f,limestone,6);
                }
                Twig(P(0,6.19f,0),Peak(s)+Up*.06f,.11f,.13f,0xD7A766,7,true);
                Twig(Peak(s),Peak(s)+P(.3f*s,.35f,0),.135f,.025f,limestone,7);
            }
            pose=Matrix4x4.identity;
            for(int i=0;i<24;i++){
                var p=frame.MultiplyPoint3x4(P((i%2==0?-1:1)*(3.14f+i*.32f),0,-1.1f-R(813+i)*.61f));
                Shrub(Ground(p.x,p.z),148+i,.33f+.47f*R(711+i));
            }
        }

        private void GardenProps()
        {
            Vector2[] row={new(53,20),new(48,24),new(42,28),new(36.5f,31),new(12,42),new(6,43),
                new(26,-9),new(14,-20),new(20,-18),new(49,-20),new(44,-26),new(38,-32)};
            for(int i=0;i<row.Length;i++){
                var a=row[i];
                GalleryHouse(a.x,a.y,i<4?32:i<6?5:i<9?-15:125,i>=6,i);
            }
            var gateFrame=Matrix4x4.TRS(Ground(-12,42.8f),Quaternion.Euler(0,6,0),Vector3.one);
            GalleryGate(gateFrame);
            var toGate=gateFrame.inverse;
            // Terraced planting beds with alternating brick bonds; no reconstruction.
            Vector2[] beds={new(-41,32),new(-29,21),new(-21,23),new(-25,16),new(-34,40),
                new(-38,36),new(-51,18),new(-55,9),new(-8,18),new(-18,15)};
            for(int i=0;i<beds.Length;i++){
                var a=beds[i];var p=Ground(a.x,a.y);
                Dab(p,4.3f,3.52f,.89f,Glade);
                pose=Matrix4x4.TRS(p,Quaternion.Euler(0,(i*17%26)-11,0),Vector3.one);
                Beam(P(0,.24f,0),P(4.91f,.57f,2.44f),0x655441);
                for(int j=-1;j<=1;j+=2){
                    for(int h=0;h<3;h++)for(int k=-3;k<=3;k++)
                        Beam(P(k*.789f+h%2*.154f,h*.224f+.095f,j*1.29f),P(.767f,.204f,.32f),
                            (h+k)%3==1?0xB66741:0x994A34);
                    Beam(P(j*2.69f,.24f,0),P(.31f,.71f,2.65f),0x9A4D39);
                }
                pose=Matrix4x4.identity;
                Tree(p+Up*.49f,3.1f+i%3*.5f,18+i,true);
                for(int k=0;k<9;k++)Shrub(p+P((k%5-2)*.83f,.52f,k%2==0?.64f:-.61f),i*31+k,.47f);
            }
            Flush("Brick gate, lantern street and exhibition gardens");
            bool Open(float x,float z,float r){
                int i=Mathf.RoundToInt(x*2)+GCenter,j=Mathf.RoundToInt(z*2)+GCenter;
                return i<0||j<0||i>=GSize||j>=GSize||grid.dist[i+j*GSize]>r*r;
            }
            bool Outside(float x,float z,float r){
                Vector2 p=new(x,z);
                var local=toGate.MultiplyPoint3x4(P(x,0,z));
                if(Mathf.Abs(local.x)<10.2f+r&&Mathf.Abs(local.z)<1.83f+.74f*r)return false;
                foreach(var b in row)if((p-b).sqrMagnitude<r*r)return false;
                foreach(var b in beds)if((p-b).sqrMagnitude<r*r*.74f)return false;
                return true;
            }
            for(int k=0;k<690;k++){
                int seed=103+k*31;
                float x=R(seed)*121-60,z=R(seed+1)*115-55,h=3.09f+R(seed+2)*3.31f;
                if(Channel(x,z)<8||!Outside(x,z,4.6f)||!Open(x,z,4.2f)||
                    !Open(x+.17f*h,z+.73f*h,4)||!Open(x+.31f*h,z+1.49f*h,4))continue;
                Tree(Ground(x,z),h,seed,k%5==0);
                if(points.Count>55000)Flush("Shade trees");
            }
            if(points.Count>0)Flush("Broadleaf clusters");
            for(int k=0;k<4010;k++){
                int s=235+k*19;float x=R(s)*114-57,z=R(s+1)*102-51;
                if(k%4==0)x=.91f*z-3+2.67f*Mathf.Sin(z*.134f)+(k%8==0?-1:1)*(5.7f+R(s+4)*1.87f);
                if(!Open(x,z,2.16f)||!Outside(x,z,3.3f))continue;
                var p=Ground(x,z);
                if(p.y<.14f)continue;
                if(Channel(x,z)<7.5f)Grass(p,s,.59f+R(s+5)*.71f,true);
                else if(k%7==1&&Open(x,z,2.92f))Shrub(p,s,.43f+.57f*R(s+4));
                else if(k%5==2)Rock(p,P(.24f,.19f,.23f),s,0x927E6C,5);
                else Grass(p,s,.21f+R(s+4)*.197f);
                if(points.Count>54000)Flush("Reeds and flowering banks",false);
            }
            if(points.Count>0)Flush("Verge details",false);
        }
    }
}
