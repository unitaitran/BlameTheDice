using Saban.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private SupplyFolkArenaArt arenaDrawing;

        private void BuildArenaArt(RectTransform parent)
        {
            var rect=UiKit.Box("Festival courtyard",parent,0,0,700,265);
            arenaDrawing=rect.gameObject.AddComponent<SupplyFolkArenaArt>();
            arenaDrawing.raycastTarget=false;
        }

        private void PaintArenaArt(SupplyView v,double elapsed,bool playing)
        {
            arenaDrawing.Show(v,elapsed,playing,PlayerInputGate.ReduceMotion);
        }
    }

    // One batched drawing, no per-object behaviours, textures or pointer targets.
    // Times are presentation-only samples from the same clock as the input meter.
    public sealed class SupplyFolkArenaArt : MaskableGraphic
    {
        private SupplyFolkKind kind;
        private int tick=-2,step,gate;
        private float seed;
        private bool live,reduced;
        private VertexHelper pen;
        private const int Navy=0x253C40,Wood=0x80442C,Beige=0xFFF0C6,Red=0xCA4031,
            Teal=0x137771,Gold=0xFFC557,Skin=0xFFBF83,Hair=0x362730;

        internal void Show(SupplyView v,double elapsed,bool playing,bool reduce)
        {
            bool active=playing&&elapsed>=0&&elapsed<v.CurrentMiniDuration;
            int door=0;
            // A masked parallel sample must never reveal anything through animation.
            if(active&&v.FolkKind==SupplyFolkKind.BlindmansBuff&&elapsed<SupplyFolkRules.RevealTime)
                door=v.ParallelMini?v.MiniGoatGate:SupplyFolkRules.GoatGate(v.MiniTarget);
            float key=active&&v.FolkKind!=SupplyFolkKind.BlindmansBuff?v.MiniTarget:0;
            int moment=-1;
            if(active&&v.FolkKind==SupplyFolkKind.JumpRope)
                moment=reduce?(int)(elapsed/SupplyFolkRules.JumpBeatLength):(int)(elapsed*36);
            if(active&&v.FolkKind==SupplyFolkKind.ThrowCon)
                moment=reduce?(elapsed<SupplyFolkRules.ThrowAimTime?0:1):(int)(elapsed*36);
            if(tick==moment&&gate==door&&kind==v.FolkKind&&step==v.MiniStep&&
                seed==key&&live==active&&reduced==reduce)return;
            gate=door;tick=moment;seed=key;kind=v.FolkKind;step=v.MiniStep;live=active;reduced=reduce;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(tick==-2)return;
            pen=vh;
            Courtyard();
            switch(kind){
                case SupplyFolkKind.JumpRope: Ropes();break;
                case SupplyFolkKind.TugOfWar: Tug();break;
                case SupplyFolkKind.MandarinSquares: Pits();break;
                case SupplyFolkKind.BlindmansBuff: Gates();break;
                case SupplyFolkKind.ThrowCon: Ribbon();break;
            }
            pen=null;
        }

        private void Point(float x,float y,int c,byte alpha=255)=>
            pen.AddVert(new Vector3(x,-y,0),new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,alpha),Vector2.zero);
        private void Tri(float x,float y,float a,float b,float u,float v,int c)
        {
            int n=pen.currentVertCount;
            Point(x,y,c);Point(a,b,c);Point(u,v,c);pen.AddTriangle(n,n+1,n+2);
        }
        private void Box(float x,float y,float w,float h,int c,int bottom=-1)
        {
            int n=pen.currentVertCount;
            if(bottom<0)bottom=c;
            Point(x,y,c);Point(x+w,y,c);Point(x+w,y+h,bottom);Point(x,y+h,bottom);
            pen.AddTriangle(n,n+1,n+2);pen.AddTriangle(n,n+2,n+3);
        }
        private void Line(float x,float y,float a,float b,float width,int c)
        {
            int n=pen.currentVertCount;
            float f=.5f*width/Mathf.Max(.01f,Mathf.Sqrt((x-a)*(x-a)+(y-b)*(y-b)));
            float dx=(b-y)*f,dy=(x-a)*f;
            Point(x+dx,y+dy,c);Point(a+dx,b+dy,c);Point(a-dx,b-dy,c);Point(x-dx,y-dy,c);
            pen.AddTriangle(n,n+1,n+2);pen.AddTriangle(n,n+2,n+3);
        }
        private void Oval(float x,float y,float w,float h,int c,int count=16)
        {
            int n=pen.currentVertCount;
            Point(x,y,c);
            for(int i=0;i<=count;i++){
                float a=i*(Mathf.PI*2/count),u=Mathf.Cos(a),v=Mathf.Sin(a);
                Point(x+w*u,y+h*v,c);Point(x+(w+.9f)*u,y+(h+.9f)*v,c,0);
                if(i==0)continue;
                int k=n+i*2-1;
                pen.AddTriangle(n,k,k+2);pen.AddTriangle(k,k+1,k+3);pen.AddTriangle(k,k+3,k+2);
            }
        }
        private void Courtyard()
        {
            Box(0,0,700,158,0x76C2C8,0xFFF2B5);
            Oval(517,65,38,38,0xFFF1AC,36);
            for(int j=0;j<3;j++){
                float x=100+j*235,y=j==1?60:43;
                Oval(x,y,54,6,0xFDF3CF);Oval(x-12,y-6,19,11,0xFDF3CF);
                Oval(x+13,y-3,16,9,0xFDF3CF);
            }
            for(int k=0;k<6;k++){
                float x=60+116*k;
                Tri(Mathf.Max(0,x-133),150,x,68+(k*31)%43,Mathf.Min(700,x+133),150,0x75A99A);
            }
            Box(0,120,700,42,0x579884,0x407969);
            for(int i=0;i<21;i++)
                Oval(22+i*32.8f,130,21,11+(i*13)%19,0x48866A);
            Box(0,150,700,115,0xCEA167,0xF4C384);
            Box(0,150,700,13,0x95784D,0xCFA368);
            for(int k=0;k<16;k++){
                float x=24+43*k;
                Box(x-3,119,6,39,Wood);Box(x-3,119,3,37,0xDFAD62);
                Box(x-4,119,8,4,0xF5CA78);
            }
            Box(0,128,700,6,0xC48B4C,0x8D5A39);
            Box(0,141,700,5,0xB67C41);
            for(int j=0;j<24;j++)
                Oval(12+(j*179)%674,171+(j*23)%83,3+j%6,1.3f,j%3==1?0xD7A165:0xF4D09A,8);
            for(int j=0;j<20;j++){
                float x=j*35,y=7+17*Mathf.Sin(j*Mathf.PI/20);
                Line(x,y,x+35,7+17*Mathf.Sin((j+1)*Mathf.PI/20),2,Wood);
                Tri(x+5,y,x+29,y,x+16,y+16,j%3==0?Red:j%3==1?Gold:Teal);
            }
            for(int side=0;side<2;side++){
                int d=side==0?1:-1,x=side==0?28:672;
                Line(x,161,x+8*d,49,14,Wood);Line(x,120,x+46*d,89,6,Wood);
                Oval(x+31*d,78,28,24,0x377652);Oval(x,68,27,37,0x3F8352);
                Oval(x+16*d,51,27,20,0x70A74F);Oval(x+33*d,67,19,14,0x8EB654);
                for(int k=0;k<9;k++){
                    int a=x+d*(k*9-17),b=257-k%3*8;
                    Tri(a-8,265,a,b-15,a+8,265,k%2==0?0x477349:0x779E45);
                    if(k%3==1)Oval(a,b-11,4,4,Beige,8);
                }
            }
        }
        private void Child(float x,float y,float s,int face,int cloth,float lean=0)
        {
            float body=x+s*lean,head=body+s*lean*.45f,eye=head+s*face*5;
            for(int j=-1;j<=1;j+=2){
                Line(body+j*7*s,y-30*s,x+j*15*s,y-6*s,13*s,Navy);
                Oval(x+(j*15+face*3)*s,y-5*s,10*s,5*s,Hair);
            }
            Oval(body,y-39*s,21*s,25*s,Navy);
            Oval(body,y-42*s,21*s,23*s,cloth);
            Box(body-17*s,y-33*s,34*s,5*s,Gold);
            Tri(body-13*s,y-56*s,body+12*s,y-56*s,body,y-39*s,Beige);
            Oval(head,y-81*s,34*s,33*s,Hair,24);
            for(int j=-1;j<=1;j+=2)
                Oval(head+j*28*s,y-71*s,6*s,7*s,Skin);
            Oval(head,y-74*s,29*s,24*s,Skin,26);
            Oval(head-4*s,y-92*s,26*s,9*s,Hair);
            Tri(head-23*s,y-92*s,head-14*s,y-91*s,head-25*s,y-75*s,Hair);
            Tri(head+23*s,y-93*s,head+12*s,y-91*s,head+25*s,y-78*s,Hair);
            Oval(head,y-102*s,34*s,13*s,cloth,24);
            Box(head-32*s,y-103*s,64*s,6*s,cloth);
            Line(head-28*s,y-98*s,head+29*s,y-98*s,3*s,Gold);
            Oval(head-25*face*s,y-110*s,7*s,7*s,Gold);
            for(int j=-1;j<=1;j+=2){
                Oval(eye+j*11*s,y-75*s,3.6f*s,5.3f*s,Hair);
                Oval(eye+(j*11+1)*s,y-77*s,1.3f*s,1.5f*s,Beige,8);
                Oval(eye+j*17*s,y-67*s,5*s,2.4f*s,0xE88062);
            }
            Line(eye-4*s,y-66*s,eye,y-63*s,2*s,Hair);
            Line(eye,y-63*s,eye+4*s,y-66*s,2*s,Hair);
        }

        private void Arm(float x,float y,float a,float b,int cloth)
        {
            Line(x,y,a,b,12,cloth);Oval(x,y,6,6,cloth);
            Oval(a,b,7,7,Wood);Oval(a,b-1,6,6,Skin);
        }
        private void RopeLoop(float y)
        {
            for(int pass=0;pass<2;pass++)
                for(int k=0;k<40;k++){
                    float t=k/40f,u=(k+1)/40f;
                    Line(176+348*t,150+(y-150)*4*t*(1-t),176+348*u,150+(y-150)*4*u*(1-u),
                        pass==0?7:3.6f,pass==0?Wood:Gold);
                }
        }
        private void Ropes()
        {
            int beat=live?(reduced?tick:(int)(tick/36.0/SupplyFolkRules.JumpBeatLength)):0;
            bool jumped=live&&(step&(1<<beat))!=0;
            float loop=225;
            if(live&&!reduced){
                float angle=(float)((tick/36.0-SupplyFolkRules.JumpBeatCenter(seed,beat))/SupplyFolkRules.JumpBeatLength);
                loop=138+84*Mathf.Cos(2*Mathf.PI*angle);
            }else if(live&&!jumped)loop=72;
            Oval(350,223,54,10,0xB87D4E);
            for(int i=-1;i<=1;i+=2){
                int shirt=i==-1?Teal:0x3D69A0;
                float x=350+225*i;
                Oval(x,202,41,9,0xB87D4E);
                Child(x,201,.89f,-i,shirt);
                Arm(x+14*i,160,x+26*i,175,shirt);
                Arm(x-11*i,160,x-51*i,150,shirt);
            }
            if(loop<150)RopeLoop(loop);
            float feet=!live||jumped?185:220;
            Child(350,feet,1.07f,0,Red);
            Arm(335,feet-46,308,feet-65,Red);Arm(365,feet-46,392,feet-65,Red);
            if(loop>=150)RopeLoop(loop);
        }
        private void Tug()
        {
            float shift=live?-Mathf.Clamp(step,0,8)*6:0;
            Box(347,160,6,83,Beige);
            Oval(350+shift,217,29,5,0xBC814E);
            for(int j=-1;j<=1;j+=2)
            for(int k=0;k<2;k++){
                float x=350+j*(141+90*k)+shift*.62f;
                Oval(x,211,48,10,0xB87D4E);
                Child(x,211,k==0?1.11f:.94f,-j,j<0?Teal:Red,j*(12+step%2*5));
            }
            Line(66,169,634,169,13,Wood);Line(66,168,634,168,8,Gold);
            for(int j=0;j<47;j++)Line(68+12*j,171,74+12*j,164,2,0xCA8334);
            for(int j=-1;j<=1;j+=2)
            for(int k=0;k<2;k++){
                int shirt=j<0?Teal:Red;
                float x=350+j*(141+90*k)+shift*.62f;
                Arm(x+j*27,164,x-j*4,171,shirt);
                Arm(x+j*5,159,x-j*27,168,shirt);
            }
            Tri(339+shift,170,363+shift,172,368+shift,209,Red);
            Tri(347+shift,170,328+shift,203,358+shift,177,0xE75332);
            Oval(350+shift,168,12,9,0xE94B37);
        }
        private void Pits()
        {
            Oval(350,220,285,20,0xBB8050,40);
            Oval(127,149,57,72,Wood);Oval(573,149,57,72,Wood);
            Box(127,77,446,144,Wood);
            Box(124,73,452,134,0xE2A651,0xB36632);
            Oval(124,140,48,67,0xCC8846);Oval(576,140,48,67,0xCC8846);
            for(int i=-1;i<=1;i+=2)Oval(350+221*i,139,35,53,0x91502E);
            Box(114,83,472,114,0xB36B3B);
            for(int k=0;k<5;k++){
                int x=350+101*(k-2);
                int edge=k<3?Gold:0xCF9355;
                Oval(x,139,48,54,edge,30);
                Oval(x,139,44,50,0x713F2C,28);
                Oval(x,144,41,44,k<3?0x38605A:0x78503B,28);
                if(k<3){
                    Tri(x-11,59,x+11,59,x,77,Navy);
                    Tri(x-7,62,x+7,62,x,73,Gold);
                }
                int total=live?SupplyFolkRules.Pit(seed,k):0;
                for(int n=0;n<total;n++){
                    float a=x+(total==1||total==3&&n==2?0:(n%2*2-1)*15);
                    float b=140+(total<=2?0:(n<2?-14:14));
                    Oval(a,b+4,12,12,0x382924);Oval(a,b,12,11,0xE7C381);
                    Oval(a-2,b-2,9,8,Beige);Oval(a-4,b-4,3,2,0xFFFFFF,10);
                }
            }
        }
        private void KidGoat(float x)
        {
            for(int j=-1;j<=1;j+=2){
                Line(x+j*14,172,x+j*18,201,11,Beige);Oval(x+j*18,201,7,4,Hair);
            }
            Oval(x,164,28,25,0xDFBC86);
            for(int j=-1;j<=1;j+=2){
                Line(x+j*15,120,x+j*23,100,8,0xC27E47);
                Line(x+j*22,103,x+j*14,94,5,Gold);
                Oval(x+j*34,135,14,8,Beige);Oval(x+j*35,135,10,4,0xE3946A);
            }
            Oval(x,136,30,31,Beige,28);
            Oval(x,155,18,13,0xF2AE80);
            Tri(x-6,164,x+6,164,x,178,Beige);
            for(int j=-1;j<=1;j+=2){
                Oval(x+j*11,135,4,6,Navy);Oval(x+j*11+1,133,1.5f,2,Beige,9);
                Oval(x+j*6,154,2,2,Wood,9);
            }
        }
        private void Gates()
        {
            for(int k=1;k<=3;k++){
                float x=350+(k-2)*190;
                Oval(x,212,89,12,0xB88150);
                Box(x-65,90,130,115,Navy);
                bool open=gate==k;
                if(open)KidGoat(x);
                for(int j=-1;j<=1;j+=2){
                    Box(x+j*69-6,78,12,135,0xA86032,Wood);
                    Box(x+j*69-9,198,18,14,0x735345);
                    float w=open?14:65;
                    Box(x+(j<0?-65:65-w),88,w,110,0x207772,0x135052);
                    Box(x+(j<0?-65:65-w),189,w,5,Gold);
                    if(!open)for(int t=0;t<3;t++)Box(x+j*(t*19+12),90,4,99,0x165D5F);
                }
                if(!open){
                    Oval(x,144,18,18,Gold);Oval(x,144,14,14,Teal);
                    Tri(x-7,144,x,136,x+7,144,Beige);Tri(x-7,144,x,152,x+7,144,Beige);
                }
                Tri(x-90,87,x,47,x+90,87,Wood);
                Tri(x-86,81,x,46,x+86,81,0xC45535);
                Box(x-85,81,170,8,0x803B2B);
                Box(x-78,89,156,4,Gold);
                for(int i=0;i<k;i++)Oval(x+12*(i-(k-1)*.5f),70,4,4,Beige,10);
            }
        }
        private void Ribbon()
        {
            bool power=live&&(reduced?tick>0:tick/36.0>=SupplyFolkRules.ThrowAimTime);
            Oval(528,218,41,7,0xAD764A);
            Line(528,218,528,111,12,Wood);
            Line(530,218,530,111,5,0xD78E3E);
            Oval(528,95,53,53,Wood,40);Oval(528,95,49,49,Red,40);
            Oval(528,95,43,43,Gold,40);Oval(528,95,38,38,Teal,40);
            Oval(528,95,31,31,0xC2DDB3,40);
            for(int j=-1;j<=1;j+=2){
                Tri(528+47*j,95,528+58*j,93,528+73*j,171,Red);
                Tri(528+43*j,101,528+50*j,105,528+51*j,160,Gold);
            }
            Oval(164,222,54,8,0xB98055);
            Child(164,220,1.14f,1,Teal,-5);
            Arm(140,175,112,185,Teal);
            Arm(181,172,203,133,Teal);
            // The ribbon is held at the hand until a power sample; no simulated hit.
            for(int j=1;j<15;j++){
                float t=j/15f;
                Oval(204+324*t,117-22*t-54*4*t*(1-t),3,3,0xFFF6D3,10);
            }
            float lift=power&&!reduced?(float)SupplyFolkRules.ThrowPower(tick/36.0):0;
            float angle=live&&!reduced&&!power?(float)SupplyFolkRules.ThrowAim(tick/36.0):0;
            float x=205+14*lift,y=115-13*angle-12*lift;
            Line(203,134,x,y,3,Wood);
            Tri(x-6,y,x+4,y,x-14,y+50,Red);
            Tri(x,y,x+8,y,x+14,y+47,Gold);
            Oval(x,y,17,17,Wood);Oval(x,y,15,15,Red);
            Tri(x-13,y,x,y-13,x+13,y,Gold);Tri(x-13,y,x,y+13,x+13,y,0xFFEFA1);
            Oval(x,y,5,5,Teal);
        }
    }
}
