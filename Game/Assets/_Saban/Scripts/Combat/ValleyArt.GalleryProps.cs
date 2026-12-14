using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private void RiverPromenade(Vector2[] path)
        {
            Vector3 lastL=default,lastR=default;
            bool prev=false;
            float post=0;
            for(int i=1;i<path.Length;i++){
                Vector2 p=path[i-1],q=path[i],mid=(p+q)*.5f;
                if(Channel(mid.x,mid.y)>5.1f){prev=false;continue;}
                var vector=(q-p).normalized;
                var side=At(new Vector2(vector.y,-vector.x));
                float yaw=Mathf.Atan2(vector.x,vector.y)*Mathf.Rad2Deg;
                float a=GalleryRoadY(p),b=GalleryRoadY(q),len=(q-p).magnitude;
                var center=At(mid,(a+b)*.5f);
                float pitch=-Mathf.Atan2(b-a,len)*Mathf.Rad2Deg;
                // The board surface uses the sampled grid. Only the low fascia and supports
                // are drawn here, keeping both feet clear even across the longest branches.
                Beam(center-Up*.25f,P(2.94f,.347f,len+.052f),0xA59481,yaw,pitch);
                post+=len;
                if(post<1.84f)continue;
                post=0;
                if(i<5||i>path.Length-5)continue;
                for(int j=-1;j<=1;j+=2){
                    var rail=center+side*(1.6f*j);
                    Twig(rail-Up*(rail.y+1),rail+Up*.55f,.113f,.093f,0xB2AB95,6,true);
                    Twig(rail+Up*.48f,rail+Up*.61f,.126f,.126f,0xE5DBC3,6,true);
                    if(prev)Twig((j<0?lastL:lastR)+Up*.36f,rail+Up*.36f,.044f,.044f,0xB9AB91);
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

        // A public garden landmark, not part of the route graph. The vault is open
        // through the wall, with a shaded soffit and a lighter ring of wedge stones.
        private void GalleryGate(Matrix4x4 frame)
        {
            var origin=frame.MultiplyPoint3x4(Vector3.zero);
            Dab(origin,6.3f,3.8f,.96f,Glade);
            Dab(origin,5.1f,2.6f,.87f);
            pose=frame;
            const int limestone=0xFAF3E0,brick=0xB2B5AD;
            const float radius=1.44f,spring=1.51f,face=1.29f;
            Vector3 Arc(float t,float r,float z)=>P(r*Mathf.Cos(t),spring+r*Mathf.Sin(t),z);
            for(int i=0;i<17;i++){
                float a=i*Mathf.PI/17,b=(i+1)*Mathf.PI/17;
                var u=Arc(a,radius,-face);var v=Arc(b,radius,-face);
                var w=Arc(a,radius,face);var q=Arc(b,radius,face);
                Quad(u,v,P(v.x,3.54f,-face),P(u.x,3.54f,-face),Ink(brick));
                Quad(q,w,P(w.x,3.54f,face),P(q.x,3.54f,face),Ink(0x898C88));
                Quad(v,u,w,q,Ink(0x555955));
                float outer=i==8?1.93f:1.79f;
                Quad(Arc(a,radius,-1.35f),Arc(b,radius,-1.35f),Arc(b,outer,-1.35f),Arc(a,outer,-1.35f),
                    Ink(i==8?0xF4EFD8:i%2==0?limestone:0xC4C0B0));
            }
            // Running bond on the sunlit faces only. Use the existing painted
            // batch so these weathered bricks never become individual renderers.
            void Bond(float x,float width,float z,int rows,int seed){
                for(int j=0;j<rows;j++)for(int k=0;k<=Mathf.CeilToInt(width/.69f);k++){
                    float u=x+.69f*k-.345f*(j%2),a=Mathf.Max(u,x)+.013f,b=Mathf.Min(u+.69f,x+width)-.013f;
                    if(b<=a)continue;
                    float y=.24f+j*.246f,r=R(seed+j*31+k);
                    int tint=j<3&&r<.26f?0x858F73:r<.31f?0xA3A89E:r<.7f?0xB3B8B0:0xC2C4BA;
                    Quad(P(a,y,z),P(a,y+.221f,z),P(b,y+.221f,z),P(b,y,z),Ink(tint));
                }
            }
            for(int s=-1;s<=1;s+=2){
                Beam(P(s*2.62f,1.52f,0),P(2.36f,4.04f,2*face),0x727569);
                Bond(s<0?-3.8f:1.44f,2.36f,-1.31f,13,312+s);
                Beam(P(s*1.615f,.77f,-1.32f),P(.35f,1.52f,.13f),limestone);
                Beam(P(s*1.63f,1.5f,-1.36f),P(.52f,.13f,.21f),0xDCD8C9);
                Beam(P(s*3.54f,1.65f,-1.3f),P(.36f,3.54f,.24f),0xD2CEBE);
                Beam(P(s*3.54f,3.28f,-1.32f),P(.59f,.23f,.37f),limestone);
                Beam(P(s*6.95f,.76f,.28f),P(6.4f,3.06f,1.6f),0x747668);
                Bond(s<0?-10.15f:3.75f,6.4f,-.54f,8,911+s);
                Beam(P(s*6.95f,2.27f,.28f),P(6.53f,.2f,1.79f),0xB4AA92);
                for(int k=0;k<13;k++){
                    float x=s*(3.97f+.496f*k),r=R(53+k*9+s);
                    Beam(P(x,2.42f,.28f),P(.488f,.16f,1.76f),r<.54f?0x747758:0x9A9581);
                    if(r<.54f)Beam(P(x,2.36f-.44f*r,-.63f),P(.42f,.17f+.88f*r,.097f),0x718254);
                }
                // Recessed panels and squared pilasters make the weathered
                // pale gate readable even under the cooler rain lighting.
                Beam(P(s*2.64f,1.81f,-1.33f),P(1.08f,2.76f,.16f),0xBFC1B6);
                Beam(P(s*2.64f,1.84f,-1.43f),P(.83f,2.24f,.07f),0x777F79);
                Beam(P(s*2.64f,1.84f,-1.47f),P(.66f,2.07f,.05f),0xA7ACA3);
                Beam(P(s*2.64f,2.57f,-1.52f),P(.41f,.41f,.064f),limestone,0,0,45);
                Beam(P(s*2.64f,.37f,-1.37f),P(1.47f,.27f,.4f),0x999D8D);
                Beam(P(s*1.31f,4.54f,0),P(1.35f,1.54f,1.78f),0xD1D3C8);
                Beam(P(s*1.77f,4.58f,-.89f),P(.23f,1.53f,.18f),limestone);
                Beam(P(s*1.21f,4.54f,-.9f),P(.52f,.85f,.12f),0x858D87);
                Beam(P(s*1.21f,4.54f,-.98f),P(.37f,.7f,.06f),0xA4ABA3);
            }
            Beam(P(0,-.1f,0),P(7.93f,.7f,3.13f),0x8D9089);
            Beam(P(0,.02f,-1.7f),P(3.82f,.28f,.56f),0xB4ABA1);
            Beam(P(0,3.52f,0),P(7.98f,.23f,2.98f),limestone);
            Beam(P(0,3.76f,0),P(7.76f,.26f,2.82f),0x888E87);
            Beam(P(0,3.90f,0),P(4.44f,.18f,2.04f),limestone);
            Beam(P(0,5.26f,0),P(4.38f,.23f,2.05f),limestone);
            Beam(P(0,5.57f,0),P(3.34f,.55f,1.49f),0x828882);
            // Layered ceramic roof, upturned ridgelines and pale stone drip edges.
            void Canopy(float width,float rise,float depth,float baseY){
                for(int s=-1;s<=1;s+=2){
                    Vector3 Eave(float t)=>P(t*width,baseY+.19f*Mathf.Pow(t,6),s*depth);
                    Vector3 Peak(float t)=>P(t*width*.76f,baseY+rise+.09f*Mathf.Pow(t,6),0);
                    for(int k=-10;k<10;k++){
                        float a=s*k/10f,b=s*(k+1)/10f;
                        Quad(Eave(a),Eave(b),Peak(b),Peak(a),Ink(k%2==0?0x673F34:0x92472E));
                        Twig(Eave(a),Peak(a),.033f,.03f,0xAF7951);
                        Twig(Eave(a),Eave(b),.066f,.066f,limestone,5);
                    }
                    for(int edge=-1;edge<=1;edge+=2){
                        Twig(Eave(edge),Peak(edge),.085f,.08f,0xDCD6C4,6);
                        Twig(Eave(edge),Eave(edge)+P(edge*.21f,.23f,s*.06f),.091f,.019f,limestone,6);
                    }
                    Twig(P(0,baseY+rise+.025f,0),Peak(s)+Up*.045f,.1f,.12f,0xE4DDC8,7,true);
                }
            }
            Canopy(2.56f,.47f,1.39f,5.25f);
            Canopy(2.01f,.49f,1.07f,5.82f);
            pose=Matrix4x4.identity;
        }

        // Four flights of shallow steps approach a planted octagon. The bronze
        // offering bowl stays below the projected sight line to the far pavement.
        private void MemorialCourt()
        {
            var p=Ground(0,0);
            Dab(p,12,12,1,Glade);
            void Band(float y,float h,float a,float b,int tint,int sides=48)=>
                Twig(p+Up*y,p+Up*(y+h),a,b,tint,sides,true);
            Band(-.08f,.18f,9.18f,9.18f,0xD3BEA0);
            Band(.1f,.11f,8.86f,8.86f,0x997560);
            Band(.21f,.092f,8.61f,8.61f,0xE9D1AF);
            // Keep the slope inside the rear edge of each tread on all four axes.
            Band(.302f,.32f,6.94f,6.58f,0x955236,8);
            Band(.622f,.99f,6.58f,3.97f,0x74A042,8);
            Band(1.61f,.14f,4.01f,3.96f,0xE1CBA7,8);
            Band(1.75f,.08f,3.91f,3.91f,0xAA674B,8);
            for(int side=0;side<4;side++){
                pose=Matrix4x4.TRS(p,Quaternion.Euler(0,side*90,0),Vector3.one);
                for(int k=0;k<10;k++){
                    float top=.47f+.153f*k;
                    Beam(P(0,(top+.28f)*.5f,-7.26f+.37f*k),P(2.56f,top-.28f,.388f),k%2==0?0xE2CFAE:0xCFBB9C);
                }
                for(int s=-1;s<=1;s+=2){
                    Beam(P(s*1.31f,1.18f,-5.63f),P(.27f,.32f,4.14f),0xB57751,0,-22.5f);
                    Beam(P(s*1.31f,1.34f,-5.63f),P(.34f,.11f,4.14f),0xF3DDBA,0,-22.5f);
                    Beam(P(s*1.31f,.56f,-7.47f),P(.41f,.57f,.45f),0x974F39);
                    Beam(P(s*1.31f,.9f,-7.47f),P(.5f,.13f,.54f),0xE6CCA0);
                }
                pose=Matrix4x4.identity;
            }
            for(int k=0;k<64;k++){
                float angle=k*Mathf.PI/32;
                var d=Radial(angle);
                if(Mathf.Min(Mathf.Abs(d.x),Mathf.Abs(d.z))<.23f)continue;
                var at=p+d*7.92f+Up*.53f;
                Fan(at,.57f,.29f,k%2==0?0x477744:0x689342,k+300,7,false);
                for(int i=0;i<3;i++)
                    Rock(at+Radial(angle+2.094f*i)*.26f+Up*.21f,P(.122f,.14f,.12f),k+i,
                        (k/8)%2==0?0xF3D793:0xCC5752,5);
            }
            Band(1.83f,.17f,2.33f,2.3f,0x843E30,16);
            Band(2,.16f,2.06f,1.88f,0xE3C18E,16);
            Band(2.16f,.45f,1.4f,1.07f,0x754B34,16);
            Band(2.61f,.84f,1.07f,1.68f,0xAB6841,24);
            Band(3.45f,.138f,1.73f,1.73f,0xE5AE62,24);
            Band(3.588f,.025f,1.48f,1.48f,0x5A392A,24);
            for(int i=0;i<16;i++){
                var d=Radial(i*Mathf.PI/8);
                Twig(p+d*1.22f+Up*2.84f,p+d*1.61f+Up*3.38f,.053f,.107f,0xDA9B5C,5,true);
            }
            for(int j=0;j<7;j++){
                var stick=p+Radial(j*2.4f)*.36f;
                Twig(stick+Up*3.6f,stick+Up*(4.34f+.19f*R(j)),.032f,.025f,0x982E29,5,true);
            }
        }

        private void GardenPalm(Vector3 p,float height,int seed)
        {
            var top=p+Up*height+Radial(seed)*.25f;
            Twig(p-Up*.08f,top,.194f,.097f,0x887458,7,true);
            for(int j=0;j<7;j++){
                var ring=Vector3.Lerp(p,top,.12f*j+.10f);
                Twig(ring,ring+Up*.07f,.194f-j*.013f,.181f-j*.013f,0xB0976A,6);
            }
            for(int i=0;i<12;i++){
                var d=Radial(i*2.39996f+seed);
                var side=P(-d.z,0,d.x);
                float length=height*(.34f+.13f*R(seed+i));
                float lift=i%3==0?.78f:.08f;
                Vector3 Leaf(float t)=>top+d*(length*t)+Up*(length*t*(1.29f+lift-1.54f*t));
                for(int j=0;j<7;j++){
                    float t=j/7f;
                    var stem=Leaf(t);var tip=Leaf(t+.143f);
                    Twig(stem,tip,.035f,.021f,0x96A44A,3);
                    float spread=length*(.14f-.074f*t);
                    int tint=i%2==0?0x488348:0x629A48;
                    for(int s=-1;s<=1;s+=2)Frond(stem,d*.27f+s*spread*side,-.22f,.122f,tint);
                }
            }
            Dab(p,1.48f,1.57f,.69f);
        }

        private void GateApproach()
        {
            var basePoint=P(0,1.435f,-31);
            // The ornamental approach crosses the water beyond the lawn. It
            // has pale stone and no chevrons, unlike every playable walk.
            Beam(basePoint-Up*1.10f,P(20.7f,2.2f,3.66f),0x837868);
            Beam(P(0,1.112f,-36.6f),P(4.86f,.59f,9.94f),0xA39D8B);
            Beam(P(0,1.423f,-36.6f),P(5.1f,.105f,9.94f),0xC3BCAB);
            for(int s=-1;s<=1;s+=2){
                Beam(P(s*2.33f,1.95f,-37),P(.17f,.13f,8.6f),0xC7C4B4);
                for(int j=0;j<=10;j++){
                    float z=-32.7f-j*.86f;
                    Beam(P(s*2.33f,1.75f,z),P(.185f,.66f,.2f),0xADAFA1);
                    if(j%2!=0)continue;
                    Beam(P(s*2.33f,2.11f,z),P(.29f,.145f,.29f),0xE3DAC8);
                    Beam(P(s*2.01f,.51f,z),P(.59f,1.64f,.52f),0x838477);
                }
            }
            GalleryGate(Matrix4x4.TRS(basePoint,Quaternion.identity,Vector3.one*.95f));
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<4;j++){
                    var p=Ground(s*3.76f,-22.23f-j*1.82f);
                    Shrub(p,447+j,.82f);
                    Fan(p+Up*.64f,.51f,.28f,j%2==0?0xBC5348:0xE8BA49,427+j,7,false);
                }
                for(int i=0;i<6;i++){
                    var p=Ground(s*(4.7f+i*2.23f),-42f);
                    GardenPalm(p,3.73f+.27f*(i%2),127+i);
                }
            }
        }

        // Low flowers and clipped shrubs shape the formal lawns. The paths
        // between them are the game's own; these never create additional links.
        private void CourtGarden(Vector3 p,int seed)
        {
            Dab(p,4.1f,2.04f,.86f,Glade);
            Beam(p+Up*.1f,P(4.7f,.37f,1.91f),0xD1C3A8);
            Beam(p+Up*.306f,P(4.39f,.115f,1.67f),0x56523C);
            for(int j=0;j<14;j++){
                var root=p+P((j%7-3)*.579f,.36f,j<7?-.39f:.39f);
                Fan(root+Up*.21f,.51f,.23f,0x4C7839,seed+j,7,false);
                for(int k=0;k<3;k++){
                    var pos=root+Radial(j+2.094f*k)*.17f+Up*(.35f+.13f*R(seed+j+k));
                    Rock(pos,P(.113f,.134f,.118f),seed+j+k,(j+seed)%3==0?0xF5DAA3:0xD95655,5);
                }
            }
        }

        private void ParkTown(Vector3 p,int k)
        {
            // Distant residential eaves frame the park without crowding the paths.
            float h=2.48f+1.49f*R(437+k);
            int tile=k%3==0?0x74443B:k%3==1?0x746F61:0xA4563D;
            Beam(p+Up*(h*.5f-.3f),P(4.96f,h+.6f,3.44f),k%3==1?0xD5BB91:0xE1D7BD);
            for(int side=-1;side<=1;side+=2){
                Beam(p+P(0,h+.17f,side*.96f),P(5.5f,.17f,2.29f),tile,0,side*26);
                Beam(p+P(1.47f*side,1.49f,-1.75f),P(.94f,1.08f,.09f),0x3F5856);
                Beam(p+P(1.47f*side,2.07f,-1.79f),P(1.21f,.11f,.32f),0xF1DAA9);
            }
            Beam(p+P(0,h+.69f,0),P(5.61f,.15f,.23f),0x6D4A40);
            Beam(p+P(0,.95f,-1.77f),P(.97f,2.06f,.09f),0x6C4938);
        }

        private void GardenProps()
        {
            MemorialCourt();
            GateApproach();
            Flush("Central memorial, stone pavilion and ceremonial approach");
            Vector2[] beds={new(29,23),new(-31,-24),new(27,-22),new(-27,22),
                new(26,-7),new(-26,7),new(1,25)};
            for(int i=0;i<beds.Length;i++)
                CourtGarden(Ground(beds[i].x,beds[i].y),i*93+7);
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<4;i++)GardenPalm(Ground(s*(4.6f+i*2.18f),26.7f),4.58f+i*.15f,47+i*23);
                for(int i=0;i<12;i++)ParkTown(Ground(s*(55.8f+1.35f*R(412+i)),i*7.51f-42),76+i);
            }
            for(int i=-8;i<=8;i++)
                ParkTown(Ground(i*6.4f,49.2f+R(716+i)*2f),110+i);
            Flush("Avenues, landscaped beds and neighbourhood eaves");

            bool Open(float x,float z,float r){
                int i=Mathf.RoundToInt(x*2)+GCenter,j=Mathf.RoundToInt(z*2)+GCenter;
                return i<0||j<0||i>=GSize||j>=GSize||grid.dist[i+j*GSize]>r*r;
            }
            bool Outside(float x,float z,float r){
                if(x*x+z*z<(11+r)*(11+r))return false;
                if(Mathf.Abs(x)<12+r&&(Mathf.Abs(z+32)<11+r||Mathf.Abs(z-26)<3+r))return false;
                foreach(var b in beds)
                    if(Mathf.Abs(x-b.x)<2.4f+r&&Mathf.Abs(z-b.y)<1+r)return false;
                return true;
            }
            // Preserve a clear silhouette above all 60 markers and their
            // projected camera footprint, even on the two dry-only links.
            for(int k=0;k<815;k++){
                int seed=103+k*31;
                float x=R(seed)*106-53,z=R(seed+1)*96-50,h=3.16f+R(seed+2)*3.19f;
                if(Channel(x,z)<4.25f||!Outside(x,z,2.2f)||!Open(x,z,4.32f)||
                    !Open(x+.17f*h,z+.73f*h,4.3f)||!Open(x+.31f*h,z+1.49f*h,4.29f))continue;
                if(k%6==0)GardenPalm(Ground(x,z),h,seed);
                else Tree(Ground(x,z),h,seed+(seed%4==1?1:0),k%5==0);
                if(points.Count>53000)Flush("Canopy over the gardens");
            }
            if(points.Count>0)Flush("Moat tree line");
            for(int k=0;k<4900;k++){
                int s=235+k*19;float x=R(s)*111-55.5f,z=R(s+1)*99-52;
                if(!Open(x,z,2.34f)||!Outside(x,z,.57f))continue;
                var p=Ground(x,z);
                if(p.y<.207f){
                    // Short pads float on the moat, not on the bridges.
                    if(k%4==0&&Channel(x,z)>1.6f&&Open(x,z,3.93f)){
                        var leaf=P(x,.349f,z);
                        Twig(leaf,leaf+Up*.021f,.37f,.38f,0x4B8461,8,true);
                        if(k%12==0)Rock(leaf+Up*.063f,P(.138f,.129f,.138f),s,0xF4B3B0,6);
                    }
                    continue;
                }
                if(Channel(x,z)<4.65f)Grass(p,s,.32f+R(s+5)*.37f,true);
                else if(k%5==1&&Open(x,z,3.05f))Shrub(p,s,.4f+.62f*R(s+4));
                else if(k%7==2)Rock(p,P(.24f,.19f,.23f),s,0x978775,5);
                else Grass(p,s,.18f+R(s+4)*.15f);
                if(points.Count>54000)Flush("Water gardens and lawns",false);
            }
            if(points.Count>0)Flush("Banks and verge",false);
        }
    }
}
