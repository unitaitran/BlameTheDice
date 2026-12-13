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

        // Four original focal groups. The two outdoor groups are sheltered
        // workbenches; the two lower rooms are freestanding open display backs.
        private void MuseumIsland(float x,float z,float yaw,int kind)
        {
            var pt=Ground(x,z);
            bool indoors=kind>=2;
            int accent=kind switch{0=>0x35785A,1=>0xBE7131,2=>0x9F4330,_=>0x246469};
            Dab(pt,10,7,.93f,Glade);
            Dab(pt,10,6,.78f);
            pose=Matrix4x4.TRS(pt,Quaternion.Euler(0,yaw,0),Vector3.one);
            Beam(P(0,.08f,0),P(14.8f,.24f,4.92f),0x3A2D26);
            Beam(P(0,.203f,0),P(14.65f,.069f,4.81f),0xC98A40);
            for(int i=-14;i<=14;i++)
                Beam(P(i*.50f,.266f,0),P(.482f,.06f,4.66f),i%3==0?0x885536:0x935F42);
            for(int k=-2;k<=2;k++){
                float a=k*2.77f;
                float h=4.24f-.47f*Mathf.Abs(k);
                Beam(P(a,h*.5f+.29f,1.42f),P(2.69f,h,.273f),0x422F2B);
                Beam(P(a,h*.5f+.34f,1.239f),P(2.44f,h-.26f,.13f),accent);
                Beam(P(a,h+.15f,1.01f),P(2.74f,.14f,.82f),0x5C3B2B);
                Beam(P(a,h+.057f,.87f),P(2.39f,.055f,.266f),0xFFE58A);
                for(int j=-1;j<=1;j+=2){
                    Beam(P(a+j*1.27f,h*.5f+.31f,1.167f),P(.092f,h,.065f),0xDDAC5E);
                    for(int d=0;d<3;d++)
                        Beam(P(a+j*.977f,h-.38f-d*.19f,1.131f),P(.129f,.126f,.075f),0xFFD78A,0,0,45);
                }
                float baseY=k==0?1.21f:.79f;
                Beam(P(a,.29f+baseY*.5f,0),P(2.14f,baseY,1.52f),0x47312C);
                for(int l=-5;l<=5;l++)
                    Beam(P(a+l*.18f,.31f+baseY*.5f,-.783f),P(.094f,baseY-.024f,.061f),0xA5683F);
                Beam(P(a,baseY+.311f,0),P(2.38f,.123f,1.72f),0xD89D56);
                var top=P(a,baseY+.378f,0);
                int subject=k==0?kind:(kind+(k<0?1:3)+Mathf.Abs(k))%4;
                float scale=k==0?1.59f:1.06f;
                if(subject==0)CassavaPlant(top,k+43,scale);
                if(subject==1)WovenBowl(top,scale);
                if(subject==2)ReadingLight(top,scale);
                if(subject==3)Album(top,scale*.85f);
                Beam(P(a,.66f,-1.283f),P(.094f,.71f,.08f),0xB07E45);
                Beam(P(a,1.018f,-1.283f),P(.84f,.074f,.52f),0xE9D598,0,-21);
                Beam(P(a,1.064f,-1.295f),P(.50f,.032f,.059f),accent,0,-21);
            }
            if(!indoors){
                for(int k=-3;k<=3;k++)
                    Twig(P(k*2.31f,.30f,1.73f),P(k*2.31f,4.93f,1.73f),.128f,.109f,0x72512C,7,true);
                for(int j=-1;j<=1;j+=2){
                    for(int k=-17;k<=17;k++){
                        Beam(P(k*.425f,4.68f,1.29f+j*1.59f),P(.419f,.115f,3.435f),k%5==0?0xAD6F37:0xB88143,0,j*21);
                        Beam(P(k*.425f,4.047f,1.29f+j*3.161f),P(.413f,.325f,.18f),k%4==0?0xFFD99A:accent);
                    }
                    Twig(P(j*7,.29f,-1.91f),P(j*7,4.11f,-1.91f),.133f,.124f,0x78442D,8,true);
                }
                Beam(P(0,5.273f,1.29f),P(15.06f,.18f,.25f),0x5F3C28);
            }
            pose=Matrix4x4.identity;
        }

        private void CutawayWall()
        {
            // Letterpress-like section through layered soil. The front is
            // deliberately open; a continuous shelf separates the garden edge.
            for(int k=-8;k<=8;k++){
                float x=4.16f*k;
                var foot=P(x,-gardenLevel,-5.03f);
                Dab(foot,4.1f,3.7f,.72f);
                int[] soil={0x583B35,0x9D5B3D,0xCA7851,0xAD6241,0xD69858,0x674B36};
                for(int i=0;i<soil.Length;i++){
                    float y=.37f+i*.734f;
                    Beam(foot+P(0,y,.448f),P(4.19f,.744f,1.03f+i%3*.055f),soil[i]);
                    for(int j=0;j<4;j++){
                        int s=570+k*37+i*149+j*3;
                        Beam(foot+P(j-.156f+R(s)*.62f-1.5f,y+R(s+1)*.53f-.25f,-.172f),
                            P(.15f+.30f*R(s+2),.08f,.033f),soil[(i+1)%6],0,0,R(s+3)*16-8);
                    }
                }
                Beam(foot+P(0,4.469f,.421f),P(4.16f,.157f,1.58f),0x426243);
                Beam(foot+P(0,4.374f,-.322f),P(4.16f,.113f,.18f),0xF4C975);
                Beam(foot+P(0,.29f,-.294f),P(4.16f,.57f,.778f),0x523C32);
                Beam(foot+P(0,.613f,-.36f),P(4.16f,.106f,.917f),0xC18D4C);
                if(k%2==0){
                    Dab(foot,3.1f,6,.91f,Glade);
                    ReadingLight(foot+P(0,.67f,-.42f),1.15f);
                }else{
                    for(int j=-1;j<=1;j+=2)
                        WovenBowl(foot+P(j*.69f,.674f,-.44f),.78f);
                }
                var root=foot+P(0,4.558f,.4f);
                for(int j=-2;j<=2;j++)Shrub(root+P(.81f*j,0,0),(k+9)*541+j,.46f+.29f*R(241+j));
                for(int sign=-1;sign<=1;sign+=2){
                    var top=root+P(1.53f*sign,-.066f,-.66f);
                    for(int r=0;r<4;r++){
                        var end=top+P((r%2==1?-.43f:.33f)*sign,-.36f-R(k*r+68)*.27f,-.057f);
                        Twig(top,end,.077f-r*.013f,.066f-r*.013f,0x6D482E,5);
                        var twig=end+P(sign*.23f,-.51f,-.09f);
                        Twig(end,twig,.031f,.009f,0x73462C);
                        top=end;
                    }
                }
            }
        }

        private void ExhibitVerge(Vector3 p,int seed)
        {
            Dab(p,1.87f,1.44f,.78f);
            if(seed%3==0){
                Dab(p,2.7f,3.2f,.71f,Glade);
                Twig(p,p+Up*.31f,.56f,.46f,0x714331,8,true);
                Twig(p+Up*.31f,p+Up*.385f,.49f,.50f,0xC2904A,8,true);
                ReadingLight(p+Up*.391f,.79f);
            }else if(seed%3==1){
                Twig(p,p+Up*.52f,.326f,.521f,0x9A5535,8,true);
                Twig(p+Up*.49f,p+Up*.571f,.538f,.536f,0xD49051,8,true);
                CassavaPlant(p+Up*.571f,seed,.78f);
            }else{
                Beam(p+Up*.22f,P(1.64f,.45f,.78f),0x6A493B);
                Beam(p+Up*.489f,P(1.72f,.114f,.85f),0xAC7B4D);
                for(int j=-1;j<=1;j++)Beam(p+P(j*.55f,.556f,0),P(.49f,.052f,.79f),0xD3A765);
            }
        }

        private void RampDetails(Vector2[] cells,int center)
        {
            for(int j=-1;j<=1;j+=2){
                var prev=Vector3.zero;
                for(int dx=-10;dx<=10;dx++){
                    int i=(int)Mathf.Floor(dx/4f);
                    int a=(center+i+60)%60,b=(a+1)%60;
                    var pt=Vector2.Lerp(cells[a],cells[b],Mathf.Repeat(dx/4f,1));
                    var x=pt.x+j*2.50f;
                    var here=Ground(x,pt.y);
                    if(!MuseumClear(x,pt.y,1.967f)){prev=Vector3.zero;continue;}
                    if(dx%2==0){
                        Beam(here+Up*.33f,P(.16f,.71f,.16f),0x684533);
                        Beam(here+Up*.72f,P(.218f,.106f,.218f),0xFFD87C);
                        Dab(here,1.1f,1.06f,.73f);
                    }
                    if(prev!=Vector3.zero){
                        Twig(prev+Up*.625f,here+Up*.625f,.085f,.085f,0xBA8645,6);
                        Twig(prev+Up*.131f,here+Up*.131f,.101f,.101f,0x65392C,6);
                    }
                    prev=here;
                }
            }
        }

        private void MuseumScenes(Vector2[] cells)
        {
            CutawayWall();
            Flush("Tầng đất • mặt cắt vườn và đường viền đồng");
            MuseumIsland(32,41.4f,18,0);
            MuseumIsland(-31,41.9f,-15,1);
            MuseumIsland(-14,-17,-8,2);
            MuseumIsland(14,-17,8,3);
            Flush("Bốn góc trưng bày • sắn, cói, đèn, sổ ảnh");
            RampDetails(cells,0);RampDetails(cells,30);
            // Paired lamp posts at the back of the visitor ramps. Low rails
            // stop before any branch mouth rather than blocking a choice.
            for(int sign=-1;sign<=1;sign+=2){
                for(int k=0;k<4;k++){
                    float x=sign*(43.8f+k*.86f),z=-1.6f+k*2.2f;
                    var p=Ground(x,z);
                    if(!MuseumClear(x,z,3.1f))continue;
                    Dab(p,2.3f,2.3f,.66f);
                    Beam(p+Up*.31f,P(.787f,.944f,.82f),0x80533A);
                    ReadingLight(p+Up*.786f,.98f);
                }
            }
            for(int i=0;i<60;i++){
                if(i<=32||i>=58)continue;
                var pt=cells[i];var tangent=(cells[i+1]-cells[i-1]).normalized;
                for(int j=-1;j<=1;j+=2){
                    var q=pt+new Vector2(tangent.y,-tangent.x)*(j*(3.34f+R(i+317)*.48f));
                    if(!MuseumClear(q.x,q.y,2.67f))continue;
                    ExhibitVerge(Ground(q.x,q.y),321+i*23+j);
                }
            }
            for(int sign=-1;sign<=1;sign+=2){
                var p=Ground(sign*10,-22.5f);
                for(int k=-3;k<=3;k++){
                    var a=p+P(k*2.21f,0,-.5f*Mathf.Cos(k*.73f));
                    if(!MuseumClear(a.x,a.z,3.1f))continue;
                    Dab(a,1.45f,1.67f,.68f);
                    Twig(a,a+Up*.685f,.125f,.091f,0x594033,8);
                    Twig(a+Up*.685f,a+Up*.801f,.139f,.13f,0xD69844,8,true);
                    if(k!=3){
                        var b=p+P((k+1)*2.21f,0,-.5f*Mathf.Cos((k+1)*.73f));
                        var mid=(a+b)*.5f;
                        Twig(a+Up*.694f,mid+Up*.449f,.046f,.046f,0xA6402D);
                        Twig(mid+Up*.449f,b+Up*.694f,.046f,.046f,0xA6402D);
                    }
                }
            }
            Flush("Lối dốc • lan can, đèn đồng và băng ghế");

            // A broad, dense vegetable garden behind the cut face. All tall
            // vegetation is screened both on the ground and in camera projection.
            for(int sign=-1;sign<=1;sign+=2){
                for(int k=0;k<3;k++){
                    var pt=Ground(sign*(9+k*11),5.6f+2.9f*k);
                    float w=8.54f;
                    Dab(pt,w*.85f,5.67f,.87f);
                    Beam(pt+Up*.153f,P(w,.352f,4.21f),0x73523C);
                    for(int side=-1;side<=1;side+=2){
                        Beam(pt+P(0,.253f,side*2.16f),P(w+.24f,.48f,.138f),0xAB7643);
                        Beam(pt+P(side*w*.5f,.254f,0),P(.14f,.48f,4.29f),0xB48759);
                    }
                    for(int i=0;i<10;i++){
                        var plant=pt+P(((i%5)-2)*1.63f,.317f,i<5?.993f:-1.01f);
                        CassavaPlant(plant,k*74+i,.88f+R(k*68+i)*.48f);
                    }
                    if(sign<0&&k!=2){
                        for(int i=-2;i<=2;i++)
                            WovenBowl(pt+P(i*1.27f,0,-2.98f),.8f);
                    }
                }
            }
            Flush("Vườn mì • luống cây và giỏ cói");
            bool ClearOfHalls(float x,float z)=>
                Mathf.Abs(Mathf.Abs(x)-31)>9.3f||Mathf.Abs(z-42)>5.8f;
            for(int k=0;k<296;k++){
                int seed=263+k*53;float x=R(seed)*123-61.5f,z=6+R(seed+1)*53f,h=3.25f+R(seed+2)*3.56f;
                if(!ClearOfHalls(x,z)||z<16&&Mathf.Abs(x)<40||!MuseumClear(x,z,4.2f)||
                    !MuseumClear(x+.165f*h,z+.75f*h,4.56f)||!MuseumClear(x+.31f*h,z+1.47f*h,4.98f))continue;
                Tree(Ground(x,z),h,seed,k%4==1);
                if(points.Count>54000)Flush("Tán cây • tầng cao");
            }
            if(points.Count>0)Flush("Mái lá • công viên");
            for(int k=0;k<1480;k++){
                int seed=k*139+1307;float x=R(seed)*118-59,z=1+R(seed+1)*49;
                if(!ClearOfHalls(x,z)||!MuseumClear(x,z,2.04f)||z<16&&Mathf.Abs(x)<39)continue;
                var pt=Ground(x,z);
                if(k%8==0&&MuseumClear(x,z,2.75f))Shrub(pt,seed,.42f+R(seed+4)*.39f);
                else if(k%7==4)Rock(pt,P(.26f,.19f,.238f),seed,0xA5825D);
                else Grass(pt,seed,.21f+.296f*R(seed+5));
                if(points.Count>51000)Flush("Ven cỏ",false);
            }
            if(points.Count>0)Flush("Vườn nắng",false);
        }
    }
}
