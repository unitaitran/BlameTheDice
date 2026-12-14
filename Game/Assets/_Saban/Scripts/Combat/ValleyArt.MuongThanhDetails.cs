using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private void BambooClump(Vector3 p,int seed,float scale)
        {
            for(int i=0;i<6;i++){
                int s=seed+i*131;
                Vector3 a=p+Radial(i*2.39996f+seed)*(.15f+.42f*R(s));
                float h=(1.5f+R(s+32)*1.18f)*scale;
                Vector3 tip=a+Up*h+Radial(s*.007f)*(.11f+.22f*R(s+13))*scale;
                float radius=(.046f+.012f*R(s+57))*scale;
                for(int rung=0;rung<6;rung++){
                    float t0=rung/6f,t1=(rung+1)/6f;
                    Vector3 a0=Vector3.Lerp(a,tip,t0);
                    Vector3 a1=Vector3.Lerp(a,tip,t1);
                    int bark=rung%3==0?0x8a9a52:0x647844;
                    Twig(a0,a1,radius*(1-t0*.64f),radius*(1-t1*.64f),bark,5);
                    Twig(a0-Up*.025f,Vector3.Lerp(a0,a1,.12f),radius*(1.18f-t0*.64f),radius*(1.11f-t0*.64f),0xa6a761,5);
                }
                for(int k=0;k<4;k++){
                    Vector3 basePoint=Vector3.Lerp(a,tip,.50f+.138f*k);
                    Vector3 outwards=Radial(k*2.39996f+s*.007f);
                    Vector3 stem=basePoint+outwards*(.42f+.23f*R(s+k))*scale+Up*.12f;
                    Twig(basePoint,stem,.018f*scale,.009f*scale,0x968b51);
                    for(int d=0;d<7;d++){
                        float sign=(d&1)==0?-1:1;
                        Vector3 leaf=Vector3.Lerp(basePoint,stem,.29f+d*.11f);
                        Vector3 leafDirection=Quaternion.Euler(0,sign*(26f+d*6f),0)*outwards;
                        Frond(leaf,leafDirection*(.17f+.16f*R(s+d*11))*scale,
                            .062f+.044f*R(s+d*49),.067f*scale,d%3==0?0x9a9e58:0x637e47);
                    }
                }
            }
        }

        private void BanTree(Vector3 p,int seed,float scale)
        {
            var trunk=p+Up*(1.14f*scale);
            Twig(p,trunk,.114f*scale,.058f*scale,0x72573c,7);
            for(int i=0;i<6;i++){
                var u=Radial(i*2.39996f+seed*.014f);
                float h=(.39f+.44f*R(seed+i*83))*scale;
                Vector3 end=trunk+u*(.52f+R(seed+i)*.39f)*scale+Up*h;
                Vector3 mid=Vector3.Lerp(trunk,end,.47f);
                Twig(trunk-Up*.18f,mid,.054f*scale,.039f*scale,0x795c40,5);
                Twig(mid,end,.044f*scale,.015f*scale,0x836448,4);
                Fan(end,.40f*scale,.20f*scale,0x788650,seed+91*i,7,true);
                for(int k=0;k<11;k++){
                    int s=seed+127*i+k*57;
                    Vector3 q=end+Radial(s*.247f)*(.12f+.33f*R(s))*scale+Up*(.06f+.22f*R(s+90))*scale;
                    var petal=Ink(k%3==0?0xf2ced5:k%3==1?0xe9dbb8:0xf0e4cd);
                    for(int d=0;d<5;d++){
                        Vector3 f=Radial(k+i*2.2f+d*1.2566f)*(.085f*scale);
                        Vector3 e=Vector3.Cross(Up,f)*.42f;
                        Tri(q,q+f+e+Up*.043f,q+f-e+Up*.048f,Ink(0xb17783),petal,petal);
                    }
                }
            }
            Dab(p,1.11f,1.09f,.61f);
        }

        private void BambooFence(Vector3 a,Vector3 b,int seed)
        {
            Vector3 dir=(b-a).normalized;
            int count=Mathf.Max(2,Mathf.CeilToInt(Vector3.Distance(a,b)/.43f));
            for(int i=0;i<count;i++)
            {
                Vector3 p=Vector3.Lerp(a,b,i/(float)count);
                float lean=.08f+.02f*R(seed+i);
                var top=p+Up*(.52f+R(seed+i*21)*.09f)+dir*(i%2==0?lean:-lean);
                Twig(p-Up*.035f,top,.034f,.026f,i%2==0?0x726946:0x988151,4,true);
            }
            for(int i=1;i<3;i++)Twig(a+Up*(.19f*i),b+Up*(.19f*i),.026f,.025f,0xa2875a,5,true);
        }

        // A decorative bamboo irrigation wheel for the stylised valley, not
        // a surveyed landmark. Static vertex colours share the village batch.
        private void PaddyWheel(Vector2 bend)
        {
            Vector3 basePt=Ground(bend.x,bend.y);
            Vector3 axis=P(.8660254f,0,.5f),along=P(-.5f,0,.8660254f);
            Vector3 hub=basePt+Up*2.13f;
            const int pieces=24;
            Vector3 Rim(int i,float radius,float offset){
                float a=i*(2*Mathf.PI/pieces);
                return hub+axis*offset+(along*Mathf.Cos(a)+Up*Mathf.Sin(a))*radius;
            }
            for(int s=-1;s<=1;s+=2){
                var joint=hub+axis*(s*.88f);
                for(int j=-1;j<=1;j+=2){
                    var foot=basePt+axis*(s*1.06f)+along*(j*1.24f);
                    Twig(foot-Up*.16f,joint+Up*.11f,.119f,.084f,0x78422A,7,true);
                    Dab(foot,.53f,.41f,.5f);
                }
                Twig(joint-Up*.17f,joint+Up*.17f,.176f,.159f,0xD9A55C,8,true);
                Twig(hub,hub+axis*(1.08f*s),.237f,.172f,0x603421,10,true);
                Twig(hub+axis*(.24f*s),hub+axis*(.51f*s),.326f,.31f,0xB95F2B,12,true);
                Twig(hub+axis*(.41f*s),hub+axis*(.465f*s),.337f,.337f,0xE8B567,12);
                float face=s*.35f;
                for(int i=0;i<pieces;i++){
                    Twig(Rim(i,2.11f,face),Rim(i+1,2.11f,face),.077f,.079f,0xE5A54C,6);
                    Twig(Rim(i,1.67f,face),Rim(i+1,1.67f,face),.055f,.055f,0xA66834,5);
                    if(i%2!=0)continue;
                    Twig(Rim(i,.22f,face),Rim(i,2.21f,face),.068f,.046f,0xD3994D,6,true);
                    Twig(Rim(i,1.6f,face),Rim(i,1.74f,face),.085f,.085f,0x804522,6);
                }
            }
            // Hollow, tilted bamboo cups and their darker bindings.
            for(int i=0;i<pieces;i+=2){
                var a=Rim(i,2.14f,.46f);
                var b=Rim(i,2.14f,-.54f)+along*.11f+Up*.12f;
                Twig(a,b,.128f,.148f,0xB57536,8,true);
                Twig(Vector3.Lerp(a,b,.72f),Vector3.Lerp(a,b,.82f),.159f,.16f,0x764126,8);
                Twig(b,b-axis*.024f,.105f,.108f,0x4B2D20,8,true);
                Twig(Rim(i+1,2.10f,-.39f),Rim(i+1,2.10f,.39f),.094f,.093f,0x90522B,6,true);
            }

            // A narrow raised flume slopes into one small seed bed. Reuse the
            // same low rice parcels as the larger fields further up the river.
            var inlet=basePt+P(-1.52f,2.81f,.89f);
            var outlet=basePt+P(-4.76f,1.56f,3.17f);
            var side=Vector3.Cross(Up,outlet-inlet).normalized*.163f;
            for(int j=-1;j<=1;j+=2)
                Twig(inlet+side*j,outlet+side*j,.091f,.085f,0xD8A151,7,true);
            Twig(inlet-Up*.074f,outlet-Up*.074f,.15f,.144f,0x885129,7,true);
            Twig(inlet+Up*.034f,outlet+Up*.034f,.069f,.07f,0x78B6A6,6,true);
            for(int i=0;i<3;i++){
                var p=Vector3.Lerp(inlet,outlet,.12f+i*.395f);
                Twig(Ground(p.x,p.z)-Up*.08f,p-Up*.12f,.093f,.068f,0x70412A,6);
                Twig(p-side*1.57f-Up*.137f,p+side*1.57f-Up*.137f,.069f,.069f,0xA96E34,6,true);
            }
            Twig(outlet,outlet-Up*1.49f,.057f,.027f,0xA6CEBD,5);
        }

        private void SmallVillageDetails(System.Func<Vector2,float,bool> near,System.Func<Vector2,float,bool> free)
        {
            bool Safe(Vector2 q,float radius,float height)
            {
                if(!free(q,radius)||Mathf.Abs(q.x-SupplyRiverX(q.y))<SupplyRiverHalf(q.y)+radius+.24f)return false;
                Vector2 tip=new Vector2(.30f,1.02f)*height;
                return !near(q,1.4f+radius)&&!near(q+tip*.5f,1.4f+radius)&&!near(q+tip,1.4f+radius);
            }
            foreach(var q in new[]{new Vector2(14.5f,10.2f),new Vector2(3.25f,14.0f),new Vector2(13.2f,25.1f),
                new Vector2(22.4f,22.1f),new Vector2(33.8f,31.8f),new Vector2(39.2f,9.2f),new Vector2(58.7f,18.1f)})
            {
                if(Safe(q,.94f,1.95f))
                    BanTree(Ground(q.x,q.y),Mathf.RoundToInt(q.x*61+q.y*29),.91f);
            }
            foreach(var q in new[]{new Vector2(4.1f,6.8f),new Vector2(15.2f,18.7f),new Vector2(4.3f,27.9f),
                new Vector2(25.1f,14.1f),new Vector2(36.8f,11.0f),new Vector2(50.1f,24.4f),new Vector2(34.3f,35.8f),
                new Vector2(61.9f,29.4f),new Vector2(18.8f,24.1f)})
            {
                if(Safe(q,.69f,2.15f))
                    BambooClump(Ground(q.x,q.y),Mathf.RoundToInt(q.x*251+q.y*359),.91f);
            }
            foreach(var q in new[]{new Vector2(13f,7.48f),new Vector2(14.6f,21.7f),new Vector2(41.5f,26.9f),
                new Vector2(47.9f,20.5f),new Vector2(52.4f,33.1f),new Vector2(54.7f,14f)})
            {
                Vector2 a=q+Vector2.left*1.05f,b=q+Vector2.right*1.05f;
                if(Safe(a,.27f,.51f)&&Safe(q,.27f,.51f)&&Safe(b,.27f,.51f))
                    BambooFence(Ground(a.x,a.y),Ground(b.x,b.y),Mathf.RoundToInt(q.x*97+q.y*21));
            }
            Flush("Flowering ban trees, bamboo and woven boundaries");
        }
    }
}


