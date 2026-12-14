using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private bool muongThanh;
        // Play-space scale is intentionally compressed. Geographic relationships are
        // readable: the Nậm Rốm runs through the low basin; the A1 form is east of it.
        public static readonly Vector3 MuongThanhBridgePoint = new Vector3(28,1.1f,18);
        public static readonly Vector3 NamRomPoint = new Vector3(30,.38f,31);
        public static readonly Vector3 A1Point = new Vector3(71.3f,7.9f,11.5f);

        public static float SupplyRiverX(float z)
        {
            float envelope=Mathf.Clamp01(Mathf.Abs(z-18)/5f)*Mathf.Clamp01(Mathf.Abs(z+11)/3f);
            return 28f+envelope*(1.55f*Mathf.Sin((z-1f)*.163f)+.64f*Mathf.Sin(z*.31f));
        }

        private static float SupplyRiverHalf(float z)
        {
            float bridge=1-Mathf.SmoothStep(0,1,Mathf.Abs(z-18)/3.4f);
            return 1.32f+.51f*bridge+.13f*Mathf.Sin(z*.3f);
        }

        public float SupplyGroundY(Vector2 p)=>Ground(p.x,p.y).y;
        private float NaturalMuongThanhHeight(float x,float z)
        {
            float n=Mathf.PerlinNoise(x*.044f+17,z*.052f+6);
            float broad=Mathf.PerlinNoise(x*.021f+31,z*.028f+42);
            float left=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,33,-x));
            float right=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,34,x-56));
            float north=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,46,z-39));
            float south=Mathf.SmoothStep(0,1,Mathf.InverseLerp(8,36,-z));
            float confine=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,10,Mathf.Abs(x-SupplyRiverX(z))));
            float rim=Mathf.Max(left,right);
            float ridge=rim*(5.2f+15.2f*n+3.35f*broad)+Mathf.Max(north,south)*(1.9f+6.1f*broad);
            float baseY=-.012f+ridge*confine;
            var rel=new Vector2((x-71.3f)/8.1f,(z-11.5f)/8.8f);
            float shelf=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1.54f,rel.magnitude));
            return Mathf.Lerp(baseY,SummitDeckY,shelf);
        }

        private void ThaiHouse(int wood,int thatch,int seed)
        {
            // Four gently sloping roof faces and crossed khau cút atop the ends.
            // Ground-floor posts and gallery are distinct from the old rectangular chalet.
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=-1;i<=1;i++)
                {
                    Vector3 p=P(i*.63f,0,s*.73f);
                    Twig(p,p+Up*1.24f,.071f,.064f,0x635139,6,true);
                    Beam(p+Up*.044f,P(.22f,.09f,.21f),0x82735a);
                }
                Beam(P(0,.65f,s*.70f),P(1.91f,.12f,.115f),wood);
                Beam(P(s*.93f,.76f,0),P(.109f,.12f,1.73f),wood);
                Beam(P(0,1.21f,s*.635f),P(1.89f,.86f,.14f),wood);
                for(int k=-4;k<=4;k++)Beam(P(k*.20f,1.21f,s*.718f),P(.025f,.82f,.024f),0x90704b);
                Beam(P(s*.88f,1.2f,0),P(.155f,.84f,1.24f),wood);
            }
            for(int i=0;i<11;i++)
                Beam(P((i-5)*.178f,.721f,0),P(.166f,.11f,1.96f),i%2==0?0x946947:0xb08354);
            Beam(P(.32f,1.21f,-.718f),P(.44f,.68f,.037f),0x443528);
            Beam(P(-.43f,1.30f,-.718f),P(.37f,.23f,.035f),0x50432e);
            for(int step=0;step<5;step++)
            {
                float t=step/5f;
                Beam(P(.32f,Mathf.Lerp(.66f,.09f,t),-1.03f-.11f*step),
                    P(.57f,.087f,.152f),step%2==0?0xb28a59:0x9a6d48);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 Surface(float t,float u)
                {
                    float e=Mathf.Lerp(.82f,1.36f,t);
                    return P(u*e,2.25f-.69f*Mathf.Pow(t,1.52f)-.11f*u*u,.014f*s+s*.97f*t);
                }
                for(int row=0;row<11;row++)
                for(int k=0;k<19;k++)
                {
                    float t0=row/11f,t1=(row+1)/11f,u0=k/9.5f-1,u1=(k+1)/9.5f-1;
                    float tone=.81f+.31f*R(seed+row*29+k*17);
                    Color32 a=Ink(thatch,tone);
                    Vector3 a0=Surface(t0,u0), a1=Surface(t0,u1), b0=Surface(t1,u0), b1=Surface(t1,u1);
                    if(s>0) Quad(a0,b0,b1,a1,a);
                    else Quad(a1,b1,b0,a0,a);
                    if(row==10||k%3==0)
                    {
                        Vector3 top=a1+Up*.017f, bottom=b1+Up*.026f;
                        Twig(top,bottom,.015f,.010f,0xae8047,3);
                    }
                }
                for(int s2=-1;s2<=1;s2+=2)
                {
                    var p=P(s2*.82f,2.13f,0);
                    Twig(p+P(0,-.36f,-s*.37f),p+P(s2*.13f,.39f,s*.34f),.048f,.033f,0x6b4d33,5,true);
                    Twig(p+P(s2*.13f,.39f,s*.34f),p+P(s2*.15f,.37f,s*.44f),.036f,.017f,0x8d6340,5,true);
                }
            }
            Beam(P(0,2.238f,0),P(1.71f,.066f,.093f),0x9f7545);
        }

        private void PaddyMosaic(Vector2 p,Vector2 size,int seed,System.Func<Vector2,float,bool> near,
            System.Func<Vector2,float,bool> free)
        {
            int nx=Mathf.CeilToInt(size.x/.62f),nz=Mathf.CeilToInt(size.y/.62f);
            for(int iz=0;iz<nz;iz++)
            for(int ix=0;ix<nx;ix++)
            {
                int s=seed+ix*281+iz*179;
                Vector2 q=p+new Vector2((ix+.5f)*.62f,(iz+.5f)*.62f);
                if(near(q,1.48f)||!free(q,.32f)||Mathf.Abs(q.x-SupplyRiverX(q.y))<2.35f)continue;
                if((ix==0||iz==0||ix==nx-1||iz==nz-1)&&R(s)<.11f)continue;
                bool levee=ix%9==0||iz%7==0;
                Vector3 v=Ground(q.x,q.y);
                int color=levee?(R(s)>.45f?0x747d46:0x80864c)
                    :(R(seed+ix/9*2+iz/7*31)>.50f?0x69794a:0x758253);
                var c=Ink(color,.93f+.13f*R(s));
                Quad(v+P(-.310f,.026f,-.310f),v+P(-.310f,.026f,.310f),
                    v+P(.310f,.026f,.310f),v+P(.310f,.026f,-.310f),c);
                if(levee)
                {
                    Beam(v+Up*(.044f+R(s)*.009f),P(.622f,.045f,.621f),color,0);
                    continue;
                }
                for(int k=0;k<2;k++)
                {
                    Vector3 b=v+P(-.20f+k*.29f+.055f*R(s+k),.034f,(R(s+k*67)-.5f)*.23f);
                    float height=.21f+.19f*R(s+17+k);
                    for(int j=0;j<5;j++)
                        Frond(b,Radial(s+j*2.39f)*(.106f+.075f*R(s+j)),height*(.74f+.26f*R(s+j*5)),.035f,
                            (ix/9+iz/7)%3==0?0xc1ad5d:0xa5a64e);
                }
            }
        }

        private void MuongThanhRidgeGroves(System.Func<Vector2,float,bool> near)
        {
            // The open eastern rice fields end against a low elongated hill; behind
            // it several taller outer ridges frame the basin without tree walls.
            for(int i=0;i<185;i++)
            {
                int s=714+i*261;
                float z=R(s+31)*73-11;
                float x=i%4==0?-2.6f-R(s+8)*29f:54+R(s+8)*29f;
                if(i%4==3&&z>1f&&z<20f&&x<63)continue;
                var point=new Vector2(x,z);
                if(near(point,2.5f)||near(point+new Vector2(1,2.9f),2.7f))continue;
                var p=Ground(x,z);
                Tree(p,1.45f+2.35f*R(s+13),s,i%4==0||x<64);
                if(i%5==0)Shrub(p+P(.49f,0,-.34f),s,.46f+R(s+24)*.55f);
            }
            Flush("Open eastern hill and wooded basin rim");
        }
    }
}





