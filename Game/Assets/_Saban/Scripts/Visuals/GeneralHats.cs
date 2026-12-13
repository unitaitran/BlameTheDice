using UnityEngine;
using static Saban.Visuals.GeneralHat;

namespace Saban.Visuals
{
    internal sealed partial class GeneralFigure
    {
        private void Hat(ToyMesh m)
        {
            void Band(int color, float y, float radius, float height) =>
                m.Rod(color,V(0,y,0),V(0,y+height,0),radius,radius-.009f,68);
            void Badge(float x, float y, float z, int color)
            {
                m.Puff(Brass,x,y,z,.117f,.117f,.037f,gloss:110);
                m.Puff(color,x,y,z+.024f,.1f,.1f,.032f);
                m.Star(Gold,x,y,z+.063f,.085f);
            }
            void Dome(int color)
            {
                m.Puff(color,0,2.112f,-.024f,.707f,.419f,.685f,0,.87f,66,floor:-.26f);
                Band(Dark(color,.78f),1.987f,.721f,.103f);
                m.Puff(color,0,1.992f,.022f,.763f,.064f,.779f,gloss:72);
            }
            switch (g.Hat)
            {
                case PithHelmet:
                    Dome(0x429655);
                    Band(0x276346,2.077f,.727f,.047f);
                    m.Puff(0x29724a,0,2.528f,-.02f,.098f,.047f,.095f);
                    foreach (int s in Signs)
                    {
                        m.Dot(Gold,s*.59f,2.109f,.39f,.035f);
                        m.Puff(0x285839,s*.522f,2.285f,.413f,.037f,.03f,.031f);
                    }
                    Badge(0,2.16f,.666f,Red);
                    break;
                case SteelHelmet:
                    Dome(0x736454);
                    Band(Leather,2.103f,.726f,.129f);
                    m.Puff(Leather,0,2.172f,.739f,.134f,.046f,.043f);
                    foreach (int s in Signs)
                    {
                        m.Puff(0x442e29,s*.216f,2.175f,.662f,.21f,.179f,.091f,s*9,.83f,36,s*17);
                        m.Puff(0xffb446,s*.224f,2.176f,.705f,.175f,.151f,.085f,s*9,.83f,88,s*17);
                        m.Puff(0x174969,s*.232f,2.176f,.747f,.139f,.114f,.065f,s*9,.84f,106,s*17);
                        m.Puff(0x66d4e7,s*.237f,2.136f,.803f,.079f,.029f,.017f,-6,gloss:90,yaw:s*17);
                        m.Dot(White,s*.232f+.036f,2.214f,.812f,.029f,0);
                    }
                    break;
                case Boonie:
                    m.Puff(0x659444,0,2.169f,-.05f,.688f,.291f,.67f,0,.62f);
                    Band(0x425c36,2.033f,.704f,.144f);
                    m.Puff(0x62893d,0,1.999f,0,.91f,.091f,.782f,0,.8f);
                    for (int i=-3;i<=3;i++)
                        m.Puff(i%2==0?0x8caa5d:0x51723a,i*.19f,2.113f,.712f-i*i*.032f,
                            .057f,.062f,.038f,0,.5f,32,i*17);
                    m.Curl(0xaacc4a,V(-.479f,2.075f,.502f),V(-.575f,2.411f,.495f),V(-.792f,2.47f,.449f),.101f,.037f);
                    m.Curl(0x79ad46,V(-.477f,2.119f,.509f),V(-.698f,2.277f,.5f),V(-.887f,2.223f,.463f),.073f,.037f);
                    break;
                case HardHat:
                    Dome(0xffb520);
                    m.Puff(0xffca34,0,2.163f,-.006f,.095f,.414f,.721f,0,.79f,96,floor:-.32f);
                    foreach (int s in Signs)
                        m.Puff(0xfe9820,s*.413f,2.194f,.022f,.047f,.279f,.551f,-s*17);
                    m.Puff(0xffce38,0,1.994f,.495f,.687f,.062f,.389f,gloss:94);
                    Badge(0,2.181f,.707f,Navy);
                    break;
                case SoftCap:
                    m.Puff(g.Coat,0,2.146f,-.026f,.691f,.349f,.659f,0,.75f,floor:-.45f);
                    m.Dot(Navy,0,2.49f,0,.053f);
                    m.Puff(0x125953,0,1.994f,.495f,.654f,.075f,.422f);
                    m.Puff(Cream,0,2.215f,.617f,.202f,.136f,.042f,0,.56f);
                    for (int i=-1;i<=1;i++)
                        m.Puff(g.Coat,.089f*i,2.215f,.658f,.023f,i==0?.081f:.048f,.014f);
                    foreach (int s in Signs)
                    {
                        m.Puff(Navy,s*.694f,1.579f,.03f,.125f,.225f,.212f);
                        m.Puff(0xff9134,s*.763f,1.579f,.03f,.083f,.177f,.164f,gloss:85);
                        m.Rod(Navy,V(s*.726f,1.7f,0),V(s*.608f,2.245f,0),.045f);
                    }
                    m.Path(Navy,.022f,V(-.737f,1.477f,.108f),V(-.621f,1.356f,.358f),V(-.355f,1.35f,.529f));
                    m.Puff(Ink,-.317f,1.35f,.539f,.09f,.046f,.054f,0,.67f);
                    break;
                case ConicalHat:
                    m.Rod(0xc97a33,V(0,1.968f,0),V(0,2.024f,0),.924f,.932f);
                    m.Rod(0xffdb84,V(0,2.018f,0),V(0,2.634f,0),.928f,.036f);
                    for (int i=1;i<=4;i++)
                    {
                        float r = .927f-i*.166f;
                        m.Rod(0xefb052,V(0,2.018f+.114f*i,0),V(0,2.03f+.114f*i,0),r+.008f,r-.009f);
                    }
                    m.Dot(Brass,0,2.623f,0,.046f);
                    foreach (int s in Signs)
                        m.Path(Red,.024f,V(s*.724f,1.995f,.245f),V(s*.583f,1.438f,.236f),V(s*.25f,1.147f,.129f));
                    break;
                case Beret:
                    Band(0x4a2430,1.984f,.68f,.122f);
                    m.Puff(0xcc3048,-.094f,2.215f,-.022f,.783f,.296f,.711f,12,.798f,38);
                    m.Dot(0x97293a,-.094f,2.504f,0,.048f);
                    Badge(.267f,2.206f,.629f,Navy);
                    break;
                case Headscarf:
                    m.Puff(0xe93d47,0,2.113f,-.032f,.714f,.376f,.684f,0,.777f,floor:-.235f);
                    Band(0xb72240,1.984f,.722f,.079f);
                    for (int j=0;j<2;j++)
                    for (int i=-3;i<=3;i++)
                    {
                        float a = (i+j*.5f)*.395f;
                        m.Dot(Cream,Mathf.Sin(a)*.71f,2.114f+j*.146f,Mathf.Cos(a)*(.683f-j*.016f)-.03f,.043f);
                    }
                    m.Puff(Red,-.514f,2.355f,.309f,.093f,.226f,.071f,-8);
                    m.Puff(Red,-.675f,2.214f,.304f,.086f,.226f,.072f,75);
                    m.Dot(0xff6351,-.505f,2.211f,.357f,.111f);
                    break;
                case VisorCap:
                case CaptainCap:
                    bool sailor = g.Hat == CaptainCap;
                    m.Puff(sailor ? White : 0xe44337,0,2.29f,.009f,.75f,.26f,.732f,0,.632f);
                    Band(sailor ? Navy : Leather,1.993f,.697f,.203f);
                    Band(Gold,2.028f,.71f,.033f);
                    m.Puff(Gold,0,1.992f,.497f,.647f,.055f,.418f);
                    m.Puff(Navy,0,2.016f,.501f,.65f,.058f,.417f,gloss:110);
                    if (sailor)
                    {
                        m.Puff(Navy,0,2.278f,.731f,.145f,.142f,.03f);
                        m.Dot(Gold,0,2.35f,.762f,.04f);
                        m.Path(Gold,.016f,V(0,2.323f,.766f),V(0,2.202f,.766f));
                        m.Path(Gold,.016f,V(-.083f,2.264f,.765f),V(-.069f,2.225f,.766f),
                            V(0,2.197f,.766f),V(.069f,2.225f,.766f),V(.083f,2.264f,.765f));
                    }
                    else
                    {
                        Badge(0,2.252f,.724f,Red);
                        m.Curl(Gold,V(.549f,2.29f,.361f),V(.751f,2.435f,.213f),V(.663f,2.69f,.125f),.094f,.083f);
                    }
                    break;
            }
        }
    }
}
