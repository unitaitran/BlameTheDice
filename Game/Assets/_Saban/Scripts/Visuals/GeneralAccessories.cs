using UnityEngine;
using static Saban.Visuals.GeneralProp;

namespace Saban.Visuals
{
    internal sealed partial class GeneralFigure
    {
        private void Arm(ToyMesh m,int s,Vector3 grip,bool closed)
        {
            Vector3 shoulder = V(s*.322f,1.019f,.018f);
            Vector3 elbow = V(s*.438f,.779f,.114f);
            Vector3 wrist = Vector3.Lerp(elbow,grip,.67f);
            m.Rod(g.Coat,shoulder,elbow,.137f,.119f);
            m.Dot(g.Coat,shoulder.x,shoulder.y,shoulder.z,.139f);
            m.Dot(g.Coat,elbow.x,elbow.y,elbow.z,.119f);
            m.Rod(g.Coat,elbow,wrist,.119f,.127f);
            m.Rod(Dark(g.Coat),Vector3.Lerp(elbow,grip,.53f),wrist,.134f);
            m.Rod(prop==Spyglass?Cream:Gold,Vector3.Lerp(elbow,grip,.566f),
                Vector3.Lerp(elbow,grip,.629f),.136f);
            m.Puff(g.Face,grip.x,grip.y,grip.z,.118f,.124f,.113f,0,.82f);
            m.Dot(g.Face,grip.x-.077f*s,grip.y+.039f,grip.z+.067f,.06f);
            if (closed)
                for (int i=-1;i<2;i++)
                    m.Puff(g.Face,grip.x+.017f*s,grip.y+.046f*i,grip.z+.083f,.079f,.031f,.043f);
        }

        private static void Lens(ToyMesh m,float x,float y,float z,float r)
        {
            m.Puff(0x172f4c,x,y,z,r,r,r*.205f,gloss:136);
            m.Puff(0x288ba2,x,y-.18f*r,z+.119f*r,.878f*r,.653f*r,.154f*r,gloss:99);
            m.Puff(0x67ebf2,x-.187f*r,y-.34f*r,z+.234f*r,.48f*r,.202f*r,.071f*r,20);
            m.Dot(White,x+.3f*r,y+.344f*r,z+.211f*r,.151f*r,0);
        }

        private void Accessory(ToyMesh m)
        {
            Vector3 left = V(.479f,.587f,.214f), right = V(-.458f,.586f,.192f);
            switch (prop)
            {
                case Flag:
                    left = V(.661f,.886f,.361f);
                    m.Rod(Wood,V(.551f,.132f,.352f),V(.867f,2.337f,.35f),.034f);
                    m.Rod(Gold,V(.839f,2.17f,.352f),V(.871f,2.371f,.35f),.042f);
                    m.Dot(Gold,.876f,2.377f,.35f,.066f,108);
                    m.Flag(Red,V(.823f,1.858f,.349f));
                    m.Star(0xffdd42,1.128f,2.072f,.441f,.153f);
                    break;
                case Mortar:
                    // Painted toy prop, with two wide bands and a star decal.
                    left = V(.618f,.832f,.458f);
                    m.Puff(Navy,.49f,.161f,.203f,.279f,.071f,.236f,0,.48f);
                    m.Rod(0x415570,V(.478f,.192f,.258f),V(.921f,1.508f,.29f),.143f,.161f,68);
                    m.Rod(Navy,V(.502f,.29f,.262f),V(.549f,.422f,.269f),.161f);
                    m.Rod(0xff952e,V(.781f,1.092f,.279f),V(.808f,1.175f,.282f),.172f);
                    m.Rod(Navy,V(.889f,1.403f,.284f),V(.931f,1.536f,.292f),.192f);
                    m.Star(Gold,.842f,1.284f,.465f,.093f);
                    break;
                case Binoculars:
                    m.Puff(Leather,0,.826f,.481f,.216f,.054f,.072f);
                    foreach (int s in Signs)
                    {
                        m.Rod(Navy,V(.148f*s,.897f,.361f),V(.167f*s,.782f,.709f),.127f,.15f);
                        m.Rod(0x516578,V(.167f*s,.801f,.666f),V(.167f*s,.769f,.756f),.158f);
                        Lens(m,.167f*s,.767f,.754f,.13f);
                    }
                    left = V(.334f,.816f,.506f);
                    right = V(-.334f,.816f,.506f);
                    break;
                case Shovel:
                    left = V(.62f,.805f,.343f);
                    m.Rod(Wood,V(.531f,.313f,.34f),V(.82f,1.486f,.34f),.046f);
                    m.Puff(0x436184,.55f,.311f,.355f,.19f,.229f,.066f,-14,.705f,89);
                    m.Puff(0xacc9d8,.548f,.331f,.389f,.169f,.182f,.049f,-14,.708f,81);
                    m.Rod(Navy,V(.559f,.377f,.434f),V(.615f,.622f,.385f),.038f);
                    m.Path(Red,.035f,V(.815f,1.447f,.345f),V(.756f,1.665f,.344f),V(1.002f,1.606f,.34f),V(.815f,1.447f,.345f));
                    break;
                case Radio:
                    left = V(.491f,.767f,.41f);
                    m.Puff(Navy,.51f,.995f,.488f,.152f,.277f,.083f,-8,.33f);
                    m.Rod(Navy,V(.637f,1.17f,.486f),V(.749f,1.595f,.483f),.019f);
                    m.Dot(Red,.749f,1.595f,.483f,.031f);
                    m.Puff(0x83f7c8,.529f,1.128f,.568f,.104f,.052f,.013f,-8,.39f,67);
                    m.Dot(Gold,.44f,1.234f,.531f,.043f);
                    for (int i=0;i<4;i++)
                        m.Puff(0x6686a2,.494f+i*.008f,.924f+i*.038f,.574f,.096f,.011f,.012f,-8);
                    break;
                case Bamboo:
                    left = V(.661f,.841f,.32f);
                    m.Rod(0x95c848,V(.528f,.096f,.311f),V(.856f,1.936f,.319f),.038f);
                    for (int i=0;i<6;i++)
                        m.Dot(0x598531,.55f+i*.056f,.212f+i*.316f,.316f,.049f);
                    m.Curl(0x388450,V(.813f,1.721f,.318f),V(1.062f,1.862f,.299f),V(1.132f,1.653f,.363f),.077f,.035f);
                    m.Curl(0x8db82d,V(.792f,1.571f,.304f),V(1.002f,1.543f,.298f),V(1.027f,1.38f,.346f),.053f,.033f);
                    break;
                case Rifle:
                    left = V(.435f,.959f,.519f);
                    right = V(-.332f,.654f,.484f);
                    m.Puff(Wood,-.337f,.648f,.415f,.339f,.101f,.075f,21,.459f);
                    m.Rod(Leather,V(-.088f,.732f,.418f),V(.996f,1.18f,.417f),.06f);
                    m.Puff(Wood,.302f,.856f,.423f,.38f,.085f,.079f,22,.619f);
                    m.Rod(Red,V(.923f,1.15f,.417f),V(1.024f,1.191f,.417f),.079f);
                    m.Star(Cream,.069f,.766f,.508f,.048f);
                    break;
                case Pack:
                    m.Puff(Leather,0,.871f,-.329f,.564f,.454f,.288f,0,.41f);
                    m.Rod(0xf0b363,V(-.631f,1.074f,-.309f),V(.629f,1.074f,-.309f),.16f);
                    foreach (int s in Signs)
                    {
                        m.Puff(Wood,s*.533f,.757f,-.202f,.148f,.232f,.169f,0,.42f);
                        m.Puff(0xe39448,s*.532f,.858f,-.04f,.145f,.093f,.047f,0,.61f);
                        m.Dot(Gold,s*.548f,.82f,.009f,.03f);
                    }
                    // A leaf-wrapped parcel tied with two strips of straw.
                    m.Puff(0x518b3d,0,.792f,.507f,.251f,.186f,.151f,0,.34f);
                    for (int i=-1;i<=1;i+=2)
                    {
                        m.Puff(Cream,.109f*i,.792f,.507f,.015f,.192f,.154f,0,.291f);
                        m.Puff(Cream,0,.792f+.08f*i,.507f,.255f,.014f,.154f,0,.3f);
                    }
                    left = V(.257f,.747f,.516f);
                    right = V(-.257f,.747f,.516f);
                    break;
                case HobbyHorse:
                    left = V(.62f,.77f,.34f);
                    m.Rod(Wood,V(.526f,.089f,.321f),V(.706f,1.251f,.32f),.042f);
                    m.Puff(Wood,.739f,1.188f,.33f,.128f,.28f,.079f,-12,.68f);
                    m.Puff(Wood,.848f,1.307f,.338f,.228f,.144f,.113f,-14,.624f);
                    m.Puff(Cream,1.015f,1.257f,.335f,.088f,.121f,.118f,-14);
                    m.Puff(Wood,.721f,1.459f,.344f,.051f,.119f,.061f,13);
                    for (int i=0;i<4;i++) m.Dot(Leather,.585f+i*.018f,1.151f+i*.079f,.316f,.065f);
                    m.Dot(Ink,.819f,1.342f,.448f,.031f);
                    m.Dot(Ink,1.037f,1.28f,.444f,.017f);
                    m.Path(Red,.018f,V(.953f,1.394f,.396f),V(.919f,1.186f,.433f),V(.618f,1.154f,.426f));
                    break;
                case Spyglass:
                    left = V(.358f,.871f,.457f);
                    right = V(-.304f,.665f,.435f);
                    m.Rod(Leather,V(-.414f,.643f,.396f),V(.494f,.939f,.494f),.069f,.122f);
                    m.Rod(Gold,V(-.18f,.723f,.427f),V(.18f,.833f,.461f),.103f,.109f,111);
                    m.Rod(Gold,V(.451f,.925f,.48f),V(.625f,.978f,.545f),.153f,.16f,103);
                    m.Puff(0x347186,.626f,.981f,.562f,.043f,.123f,.129f,17,gloss:126,yaw:-18);
                    m.Dot(White,.651f,1.017f,.642f,.024f,0);
                    break;
            }
            Arm(m,1,left,true);
            Arm(m,-1,right,right.z>.39f);
        }
    }
}
