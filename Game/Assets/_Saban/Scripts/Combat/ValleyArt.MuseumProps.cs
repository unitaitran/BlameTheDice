using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        // Domestic objects drawn for the exhibition. No roof above a path,
        // no hidden walkways, and nothing here participates in input or physics.
        private void ReadingLight(Vector3 p,float s)
        {
            void Turn(float a,float b,float r,float t,int color)=>
                Twig(p+Up*(a*s),p+Up*(b*s),r*s,t*s,color,12,true);
            Turn(0,.104f,.36f,.33f,0x472A23);
            Turn(.104f,.28f,.29f,.254f,0xC38A3D);
            Turn(.28f,.37f,.254f,.33f,0xF8B850);
            Turn(.37f,.72f,.24f,.177f,0xFFCA5B);
            Turn(.72f,.96f,.177f,.168f,0xFFEF9A);
            Turn(.96f,1.052f,.29f,.22f,0x7A502C);
            Turn(1.052f,1.147f,.184f,.133f,0xD59A43);
            Turn(1.147f,1.23f,.114f,.115f,0x543522);
            for(int i=-1;i<=1;i+=2){
                var a=p+P(i*.27f,.28f,0)*s;
                var b=p+P(i*.31f,.73f,0)*s;
                var c=p+P(i*.183f,1.077f,0)*s;
                Twig(a,b,.035f*s,.032f*s,0x674128);
                Twig(b,c,.032f*s,.026f*s,0xA47637);
            }
            for(int i=0;i<9;i++){
                Vector3 Handle(float a)=>p+P(Mathf.Cos(a)*.328f,1.036f+Mathf.Sin(a)*.52f,0)*s;
                Twig(Handle(i*Mathf.PI/9),Handle((i+1)*Mathf.PI/9),.019f*s,.02f*s,0x493323);
            }
        }

        private void WovenBowl(Vector3 p,float s)
        {
            Twig(p,p+Up*(.57f*s),.338f*s,.58f*s,0x925530,14,true);
            for(int i=0;i<8;i++){
                float y=.071f*i;
                Twig(p+Up*(y*s),p+Up*((y+.049f)*s),(.346f+y*.422f)*s,
                    (.368f+y*.422f)*s,i%2==0?0xE8B063:0xBF823A,14);
            }
            for(int k=0;k<14;k++){
                var d=Radial(k*2*Mathf.PI/14);
                Twig(p+d*(.344f*s),p+(d*.591f+Up*.566f)*s,.027f*s,.024f*s,0x9D6634);
                Twig(p+(d*.591f+Up*.571f)*s,p+(Radial((k+1)*2*Mathf.PI/14)*.591f+Up*.571f)*s,
                    .046f*s,.048f*s,0xE9B75C,5,true);
            }
            for(int i=-3;i<=3;i++){
                var tip=p+P(i*.119f,.776f+.274f*R(i+65),.18f*s)*s;
                Twig(p+P(i*.104f,.553f,-.192f)*s,tip,.091f*s,.087f*s,0xC1803D,6,true);
                Twig(tip,tip+Up*(.02f*s),.075f*s,.075f*s,0xFFE7A4,6,true);
            }
        }

        private void Album(Vector3 p,float s)
        {
            for(int k=-1;k<=1;k+=2){
                var a=p+P(k*.39f,.055f,0)*s;
                Beam(a,P(.765f,.112f,1.03f)*s,0x914C30,0,0,-k*6);
                Beam(a+Up*.075f*s,P(.71f,.105f,.94f)*s,0xF4CE88,0,0,-k*6);
                for(int i=0;i<5;i++)
                    Beam(a+P(0,.138f,(i-2)*.132f)*s,P((i==0?.32f:.54f),.022f,.04f)*s,0x906037,0,0,-k*6);
            }
        }

        private void CassavaPlant(Vector3 p,int seed,float s)
        {
            var stem=p+Up*s;
            Twig(p,stem,.042f*s,.023f*s,0x784A33,5);
            for(int k=0;k<7;k++){
                var d=Radial(seed+k*2.4f);
                var a=p+Up*((.34f+.10f*k)*s);
                var b=a+(d*(.38f+.15f*R(seed+k))+Up*.20f)*s;
                Twig(a,b,.024f*s,.012f*s,0xB96C45);
                for(int j=-3;j<=3;j++){
                    var blade=Quaternion.Euler(0,j*24,0)*d;
                    Frond(b,blade*((.425f-.046f*Mathf.Abs(j))*s),.075f*s,.083f*s,
                        k>=5?0x9ABB47:j%2==0?0x4F8B42:0x668D35);
                }
            }
        }

        // A single, solid, painted earthen relief. The supper setting is a
        // civilian museum vignette, not a playable room or an extra path.
        private void CassavaSupper()
        {
            var basePt=P(0,-gardenLevel,-11.15f);
            Dab(basePt,7.1f,6.2f,.87f);
            Dab(basePt,6.6f,6.1f,.72f,Glade);
            // A continuous scalloped face returning into the existing soil
            // section. Its grassy top and burnt-clay bands frame a lit centre.
            Vector2[] lip={new(0,.25f),new(1.37f,.21f),new(2.78f,.03f),new(3.71f,-.32f),
                new(4.32f,-1.19f),new(4.84f,-2.48f),new(5.36f,-2.81f),new(5.87f,-2.16f),
                new(6.13f,.48f),new(6.23f,3.35f),new(6.24f,6.29f)};
            Vector3 Bank(int k,int row){
                var q=lip[Mathf.Abs(k)];
                float r=R(301+k*37+row*13);
                float crest=4.04f+.62f*Mathf.SmoothStep(0,1,Mathf.Abs(k)/5f)+.28f*r;
                float y=row==6?crest:row==0?-.09f:row*.731f+r*.19f-.08f;
                return basePt+P(Mathf.Sign(k)*q.x,y,q.y-.26f*Mathf.Pow(row/6f,4)+.062f*r);
            }
            int[] strata={0x533531,0x9C5231,0xCD7540,0xBD6034,0x91432E,0x60342B};
            for(int k=1-lip.Length;k<lip.Length-1;k++){
                float warm=Mathf.Clamp01(1-Mathf.Abs(k+.5f)/5.5f);
                for(int j=0;j<6;j++){
                    var tint=Ink(strata[j],.87f+warm*.34f);
                    Face(Bank(k,j),Bank(k,j+1),Bank(k+1,j+1),Bank(k+1,j),tint,
                        Ink(strata[j],.91f+warm*.39f),Ink(strata[j],.98f+warm*.36f),tint);
                }
                Vector3 a=Bank(k,6),b=Bank(k+1,6);
                Quad(a,basePt+P(a.x,4.48f,7.12f),basePt+P(b.x,4.48f,7.12f),b,Ink(k%3==0?0x64783C:0x516C3A));
                Twig(a,b,.103f,.11f,0x826038,6);
                if(k%2==0)Shrub((a+b)*.5f+P(0,-.025f,.28f),317+k,.6f);
                if(Mathf.Abs(k)<4)continue;
                var root=Vector3.Lerp(a,b,.54f)-Up*.04f;
                var fork=root+P(.095f,-.49f,-.14f);
                Twig(root,fork,.056f,.044f,0x784021,5);
                for(int s=-1;s<=1;s+=2)
                    Twig(fork,fork+P(s*.12f,-.33f-R(k+s+89)*.63f,-.07f),.043f,.009f,0xB16A35,5);
            }
            for(int i=-2;i<=2;i++)CassavaPlant(basePt+P(i*1.96f,4.13f,2.9f+.51f*Mathf.Cos(i*4)),529+i,1.38f);

            // One round woven tray on the solid back, above a low bamboo
            // table. The tablecloth and the bowls share an indigo accent.
            var tray=basePt+P(.23f,2.76f,-.17f);
            Twig(tray,tray-Vector3.forward*.11f,1.18f,1.24f,0xE8A150,24,true);
            for(int i=0;i<24;i++){
                Vector3 Rim(int n,float r)=>tray+P(Mathf.Cos(n*Mathf.PI/12)*r,Mathf.Sin(n*Mathf.PI/12)*r,-.14f);
                Twig(Rim(i,1.22f),Rim(i+1,1.22f),.066f,.066f,0x794328,6);
                Twig(Rim(i,.94f),Rim(i+1,.94f),.038f,.038f,0x9B4F27,5);
                if(i%2==0)Twig(Rim(i,.17f),Rim(i,.93f),.022f,.035f,0xB46536,4);
            }
            var table=basePt+P(0,0,-2.62f);
            Beam(table+Up*.088f,P(8.16f,.18f,4.53f),0x754328);
            for(int k=-8;k<=8;k++)
                Beam(table+P(k*.464f,.201f,0),P(.455f,.066f,4.32f),k%2==0?0xC48642:0xB8743C);
            for(int side=-1;side<=1;side+=2){
                for(int j=-1;j<=1;j+=2){
                    var leg=table+P(side*2.14f,.21f,j*.78f);
                    Twig(leg,leg+Up*1.04f,.143f,.124f,0x784327,8,true);
                    Twig(leg+Up*.72f,leg+Up*.9f,.148f,.148f,0xE0AD60,8);
                }
                var stool=table+P(side*3.27f,.23f,-.87f);
                Twig(stool,stool+Up*.47f,.48f,.35f,0x593525,10);
                Twig(stool+Up*.47f,stool+Up*.63f,.59f,.61f,0xCA813B,12,true);
            }
            Beam(table+Up*1.11f,P(4.94f,.22f,2.13f),0x65341F);
            for(int k=-4;k<=4;k++)
                Beam(table+P(0,1.275f,k*.24f),P(5.12f,.125f,.228f),k%3==1?0xCF8C42:0xE2A854);
            Beam(table+P(.25f,1.357f,0),P(1.86f,.052f,2.21f),0x28636B);
            Beam(table+P(.25f,.969f,-1.102f),P(1.86f,.806f,.054f),0x235761);
            for(int k=-2;k<=2;k++)
                Beam(table+P(.25f+k*.334f,.786f,-1.141f),P(.145f,.145f,.033f),0xF9CC83,0,0,45);
            ReadingLight(table+P(-1.77f,1.34f,.08f),1.29f);
            WovenBowl(table+P(1.78f,1.34f,.16f),1.16f);
            for(int i=0;i<2;i++){
                var bowl=table+P(-.36f+.97f*i,1.389f,-.24f+.38f*i);
                Twig(bowl,bowl+Up*.36f,.19f,.436f,0xFFE4B0,14,true);
                Twig(bowl+Up*.29f,bowl+Up*.346f,.407f,.439f,0x235761,14);
                for(int j=0;j<2;j++)
                    Twig(bowl+P(.37f,.395f,.16f+j*.08f),bowl+P(-.59f,.395f,-.28f+j*.08f),.026f,.033f,0x653620,5);
            }
        }

        // Carve the PARTY BOARD in a painted stage block. Negative values below
        // mark the open part of the set; this mesh never participates in physics.
        // The eye-facing edge is cut down using the pawn camera's view cone,
        // rather than hiding a roof, changing the camera or fading a pawn.
        private struct ClayPoint
        {
            internal Vector3 p;
            internal Vector2 toLane;
            internal float field;
            internal Color32 tint;
        }

        private void CarveMuseum()
        {
            const int w=128,h=104,halfX=w/2,halfZ=h/2;
            var grid=new ClayPoint[w+1,h+1];
            for(int i=0;i<=w;i++)for(int j=0;j<=h;j++){
                int x=i-halfX,z=j-halfZ;
                grid[i,j].field=900f;
                float ridge=Mathf.PerlinNoise(24+x*.084f,28+z*.103f);
                grid[i,j].p=P(x,4.36f+1.18f*ridge+2.28f*Ramp(z,-2,21),z);
            }

            // One pass for both the path distance field and the clearance
            // envelope. Each route sample affects only its immediate patch.
            for(int k=0;k<museumSpine.Count;k++){
                var pt=museumSpine[k];
                float deck=MuseumRoadY(pt);
                int cx=Mathf.RoundToInt(pt.x)+halfX,cz=Mathf.RoundToInt(pt.y)+halfZ;
                int minX=Mathf.Max(0,cx-19),maxX=Mathf.Min(w,cx+18);
                int minZ=Mathf.Max(0,cz-23),maxZ=Mathf.Min(h,cz+5);
                for(int j=minZ;j<=maxZ;j++){
                    float dz=pt.y-(j-halfZ);
                    float clearance=1.28f+Mathf.Max(0,dz)*.46f;
                    float back=Mathf.Max(0,-dz-.53f)*2.3f;
                    for(int i=minX;i<=maxX;i++){
                        ref var a=ref grid[i,j];
                        float dx=pt.x-(i-halfX),r2=dx*dx+dz*dz;
                        if(r2<a.field){
                            a.field=r2;
                            a.toLane=new Vector2(dx,dz);
                        }
                        float side=Mathf.Max(0,Mathf.Abs(dx-.19f*dz)-clearance);
                        float clip=deck+.426f*(Mathf.Sqrt(r2)-1.44f)+1.68f*side+back;
                        if(a.p.y>clip)a.p.y=clip;
                    }
                }
            }

            for(int i=0;i<=w;i++)for(int j=0;j<=h;j++){
                int x=i-halfX,z=j-halfZ;
                ref var a=ref grid[i,j];
                float d=Mathf.Sqrt(a.field);
                float jitter=Mathf.PerlinNoise(x*.261f+28,z*.261f+27);
                float wall=2.71f+.55f*(jitter-.5f);
                // The visitor gate and meal are sculptural bays open to the
                // same floor, never another entrance into the walking graph.
                float door=1-Ramp(Mathf.Abs(z-10),.1f,3.4f);
                if(x>40)wall-=.25f*door;
                a.field=d-wall;
                float relief=Mathf.Max(Mathf.Abs(x)-5.93f,Mathf.Abs(z+14)-3.55f);
                if(relief<a.field){
                    a.field=relief;
                    a.toLane=new Vector2(-x,-14-z);
                }
                a.toLane.Normalize();
                float edge=Mathf.Max(Mathf.Abs(x)-57,Mathf.Abs(z)-45);
                float baseY=MuseumHeight(x,z);
                a.p.y=Mathf.Lerp(Mathf.Max(baseY+.32f,a.p.y),baseY-.35f,Ramp(edge,0,7));
                // Dark, cool cut faces frame warm walkable ground. Only the
                // high far rim reaches the sliver of daylight and foliage.
                float rim=1-Ramp(a.field,0,3.3f);
                int soil=x<0?0x523435:0x513731;
                var cap=Ink(soil,.64f+.42f*rim+.23f*jitter);
                var moss=Ink(0x627442,.64f+.45f*jitter);
                a.tint=Color32.Lerp(cap,moss,Ramp(z,34,40)*Ramp(a.p.y,5.7f,6.8f));
                a.tint.a=228;
            }

            // Clip each triangle against the reveal. Neighbours meet on the
            // exact same interpolant. The rolled lip returns to that edge, so
            // there is no crack between the side layers and the dark cap.
            ClayPoint Hit(ClayPoint a,ClayPoint b){
                float f=a.field/(a.field-b.field);
                return new ClayPoint{
                    p=Vector3.Lerp(a.p,b.p,f),
                    toLane=Vector2.Lerp(a.toLane,b.toLane,f).normalized,
                    tint=Color32.Lerp(a.tint,b.tint,f)
                };
            }
            void Cut(ClayPoint a,ClayPoint b,ClayPoint c){
                bool ia=a.field>0,ib=b.field>0,ic=c.field>0;
                if(ia==ib&&ib==ic){
                    if(ia)Tri(a.p,b.p,c.p,a.tint,b.tint,c.tint);
                    return;
                }
                // Put the unmatched vertex first, retaining clockwise winding.
                if(ia==ib){var swap=a;a=c;c=b;b=swap;}
                else if(ia==ic){var swap=a;a=b;b=c;c=swap;}
                var u=Hit(a,b);var v=Hit(a,c);
                if(a.field>0){
                    Tri(a.p,u.p,v.p,a.tint,u.tint,v.tint);
                    ClayFace(v,u);
                }else{
                    Face(u.p,b.p,c.p,v.p,u.tint,b.tint,c.tint,v.tint);
                    ClayFace(u,v);
                }
            }
            for(int j=0;j<h;j++){
                for(int i=0;i<w;i++){
                    var a=grid[i,j];var b=grid[i+1,j];
                    var c=grid[i,j+1];var d=grid[i+1,j+1];
                    Cut(a,c,b);Cut(b,c,d);
                }
                if(points.Count>47500)FlushSet("Mặt cắt • vân đất");
            }
            if(points.Count>0)FlushSet("Tầng đất • vòm mở");

            // Beyond the cut, leave only a thin skyline of roots and canopy.
            for(int i=0;i<94;i++){
                int seed=1724+i*83;
                int x=Mathf.RoundToInt(R(seed)*108f)-54;
                int z=39+Mathf.RoundToInt(6.3f*R(seed+2));
                var p=grid[x+halfX,z+halfZ].p;
                if(grid[x+halfX,z+halfZ].field<.45f)continue;
                if(i%3==0)Tree(p-Up*.16f,3.05f+R(seed+3)*2.8f,seed,i%2==0);
                else Shrub(p-Up*.08f,seed,.67f+R(seed+3)*.6f);
                if(points.Count>46000)FlushSet("Tán lá • rìa sáng");
            }
            if(points.Count>0)FlushSet("Đường chân trời • rìa sáng");
        }

        // Alternating ochre and fired-clay seams, a shadowed toe, curled
        // clay at the brow. Low edges are deliberately sawn off to the viewer.
        private static readonly int[] ClayBands={0x422327,0x753F36,0xA95C3A,0xD28048,
            0xBA6039,0x91432E,0x6D3531,0x512F31,0xA66640};
        private static readonly float[] ClayRows={0,.11f,.27f,.45f,.50f,.66f,.77f,.86f,.964f,1};
        private static readonly float[] ClayBrow={.17f,.10f,.026f,-.091f,-.074f,.035f,.22f,.49f,.64f,0};

        private Vector3 ClayVertex(ClayPoint a,int row,float floor,float taste)
        {
            if(row==ClayBands.Length)return a.p;
            float f=ClayRows[row];
            float roll=Ramp(a.p.y-floor,.66f,3.3f);
            float wobble=Mathf.Sin(f*7.1f+a.p.x*.81f+a.p.z*.57f)*.019f;
            float y=Mathf.Lerp(floor-.19f,a.p.y,f+(row==0?0:wobble+.013f*taste));
            float reach=ClayBrow[row]*(.35f+.65f*roll);
            return P(a.p.x+reach*a.toLane.x,y,a.p.z+reach*a.toLane.y);
        }
        private void ClayFace(ClayPoint a,ClayPoint b)
        {
            float fa=Ground(a.p.x,a.p.z).y,fb=Ground(b.p.x,b.p.z).y;
            float ra=Mathf.Sin(a.p.x*.83f+a.p.z*.506f);
            float rb=Mathf.Sin(b.p.x*.83f+b.p.z*.506f);
            var u=ClayVertex(a,0,fa,ra);var v=ClayVertex(b,0,fb,rb);
            var mid=(a.p+b.p)*.5f;
            int seed=Mathf.Abs(Mathf.RoundToInt(mid.x*731+mid.z*317))+997;
            float lit=.88f+.15f*R(seed);
            for(int row=0;row<ClayBands.Length;row++){
                var c=ClayVertex(a,row+1,fa,ra);
                var d=ClayVertex(b,row+1,fb,rb);
                var lo=Ink(ClayBands[row],lit*.90f);lo.a=201;
                var hi=Ink(ClayBands[row],lit*1.07f);hi.a=201;
                Face(u,c,d,v,lo,hi,hi,lo);
                u=c;v=d;
            }
            if((b.p-a.p).sqrMagnitude<.26f||mid.y-(fa+fb)*.5f<2.38f)return;
            var toward=At((a.toLane+b.toLane).normalized);
            var along=Vector3.Cross(Up,toward);
            if(R(seed+37)<.18f){
                var root=mid+toward*.59f-Up*.11f;
                for(int i=0;i<4;i++){
                    var next=root+along*(R(seed+i*9)*.37f-.18f)-Up*(.23f+R(seed+i+51)*.28f);
                    Twig(root,next,.074f-i*.015f,.054f-i*.015f,0x6A3B2A,5);
                    if(i==1||i==2)Twig(next,next+along*.22f-Up*.31f,.032f,.01f,0x97502F,4);
                    root=next;
                }
            }
            if(R(seed+6)<.62f){
                var pos=Vector3.Lerp(a.p,b.p,.35f);
                pos.y=Mathf.Lerp((fa+fb)*.5f,mid.y,.23f+.43f*R(seed+17));
                Rock(pos+toward*.071f,P(.18f,.106f,.176f),seed,seed%3==0?0x7A4231:0xD08C56);
            }
        }

        // The split arch is scenery, not a roof: even the die and the next
        // fork remain visible through the gap. A faint light pool marks the
        // same passage on the floor, not an additional square.
        private void LanternGate()
        {
            var foot=Ground(45.31f,10);
            Dab(foot,4.7f,4.1f,.96f,Glade);
            for(int j=-1;j<=1;j+=2){
                // Stagger the cut side downstage to clear the whole footprint at 3.
                var p=j<0?Ground(43.14f,9.38f):foot+P(2.01f,0,0);
                float s=j<0?.54f:1;
                for(int i=0;i<5;i++){
                    float f=i/4f;
                    var lo=p+P(-j*.15f*f*f,(i*.48f-.14f)*s,0);
                    var hi=p+P(-j*.15f*(f+.25f)*(f+.25f),((i+1)*.48f-.14f)*s,0);
                    Twig(lo,hi,.43f-i*.019f,.407f-i*.014f,
                        i==0?0x734639:i%2==1?0xBD6C3B:0xA45635,10,true);
                }
                var top=p+P(-j*.236f,2.26f*s,0);
                var bend=top+P(-j*.229f,.342f*s,0);
                Twig(top,bend,.345f,.24f,0xBC7044,10,true);
                Twig(bend,bend+P(-j*.139f,.052f,0),.217f,.141f,0xFAD47F,8,true);
                Beam(p+P(-j*.067f,.74f*s,-.45f),P(.69f,.12f,.57f),0x653127);
                ReadingLight(p+P(-j*.067f,.8f*s,-.43f),.8f);
            }
        }

        private void MuseumScenes(Vector2[] cells,int[][] links,System.Func<int,int,Vector2[]> route)
        {
            CarveMuseum();
            CassavaSupper();
            LanternGate();
            FlushSet("Cửa đèn và bữa cơm sắn • sân khấu mở");

            // The displays sit against the far wall rather than on the path.
            // Light and silhouettes provide landmarks even without hover text.
            var lamps=new System.Collections.Generic.List<Vector2>();
            void Lamp(Vector2 center,Vector2 side,int seed,int prop)
            {
                var q=center+side*2.03f;
                if(!MuseumClear(q.x,q.y,1.82f))return;
                if(Mathf.Abs(q.x)<6.8f&&q.y>-17.6f&&q.y< -10)return;
                if(Mathf.Abs(q.x-45)<3.3f&&Mathf.Abs(q.y-10)<3.8f)return;
                foreach(var prior in lamps)if((q-prior).sqrMagnitude<14)return;
                lamps.Add(q);
                var p=Ground(q.x,q.y);
                Dab(p,1.54f,1.3f,.90f);
                Dab(p,4.68f,4.11f,.87f,Glade);
                float scale=.76f+.14f*R(seed);
                Twig(p-Up*.08f,p+Up*.28f,.42f,.37f,0x552F26,9,true);
                Twig(p+Up*.28f,p+Up*.34f,.39f,.4f,0xBA753D,9,true);
                if(prop==1)WovenBowl(p+Up*.34f,scale*.95f);
                else if(prop==2)Album(p+Up*.34f,scale*.67f);
                else ReadingLight(p+Up*.34f,scale);
            }
            for(int i=0;i<cells.Length;i++){
                var pt=cells[i];
                var tangent=(cells[(i+1)%cells.Length]-cells[(i+cells.Length-1)%cells.Length]).normalized;
                var side=new Vector2(-tangent.y,tangent.x);
                if(side.y<0)side=-side;
                if(i%3!=1||i==52||i==23)Lamp(pt,side,3100+i,i==52?2:i==23||i==24?1:0);
                if(links[i].Length>1){
                    var bypass=route(i,links[i][1]);
                    for(int k=1;k<=3;k++){
                        int ix=k*bypass.Length/4;
                        var dir=(bypass[ix+1]-bypass[ix-1]).normalized;
                        var where=new Vector2(-dir.y,dir.x);
                        Lamp(bypass[ix],where.y<0?-where:where,3500+i*13+k,0);
                    }
                }
                if(points.Count>45000)FlushSet("Lối đèn • gốm và cói");
            }
            if(points.Count>0)FlushSet("Đèn đồng • vách cong");

            // Several families of embedded stone near the feet give scale to
            // the cut surfaces without becoming little false gameplay tokens.
            for(int i=1;i<museumSpine.Count-1;i+=2){
                var here=museumSpine[i];int seed=5700+i*37;
                var d=(museumSpine[i+1]-museumSpine[i-1]).normalized;
                var q=here+new Vector2(-d.y,d.x)*((i%4==1?-1:1)*(2.05f+.41f*R(seed)));
                if(!MuseumClear(q.x,q.y,1.88f))continue;
                var p=Ground(q.x,q.y);
                Dab(p,.78f,.69f,.77f);
                for(int k=0;k<3;k++){
                    float r=(.103f+.16f*R(seed+22+k))*(1-k*.16f);
                    var a=p+At(d)*(.243f*k);
                    Rock(a,P(1.24f,.54f,1.19f)*r,seed+k, k==0?0x744936:0xA26A42);
                }
            }
            if(points.Count>0)FlushSet("Đá vụn • viền đường");
        }
    }
}
