using UnityEngine;
using static Saban.Visuals.GeneralProp;

namespace Saban.Visuals
{
    // A figure has a separate head, eyelids and arms. The map uses a single,
    // lower-resolution mesh with the same costume, hair and accessories.
    internal sealed partial class GeneralFigure
    {
        private const int Cream = 0xfff3ce, White = 0xfffefd, Ink = 0x291e2a, Gold = 0xffc131,
            Navy = 0x253754, Red = 0xf34536, Leather = 0x81402c, Brass = 0xcf742a, Wood = 0xc47942;
        private readonly General g;
        private readonly GeneralProp prop;
        public readonly Transform Root;
        private readonly Transform head, eyes, arms;
        private static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        private static readonly int[] Signs = { -1, 1 };
        private static int Dark(int rgb, float ratio = .72f) => ToyMesh.Rgb(Generals.Darker(ToyMesh.Ink(rgb),ratio));

        public GeneralFigure(General general, Transform parent, bool miniature, bool boardRig = false)
        {
            g = general;
            prop = g.Prop;
            Root = new GameObject(g.Name).transform;
            Root.SetParent(parent,false);
            var body = new ToyMesh(miniature ? 8 : 20);
            Body(body,boardRig);
            if(boardRig){
                foreach(int side in Signs){
                    var leg=new ToyMesh(8);
                    BootLeg(leg,side,Dark(g.Coat,.78f),0x57302b);
                    leg.Emit(side<0?"Board leg L":"Board leg R",Root,V(.184f*side,.51f,0));
                }
                Face(body);
                Eyes(body);
                Hat(body);
                body.Emit("Board torso",Root);
                var hands=new ToyMesh(8);
                Accessory(hands);
                arms=hands.Emit("Board hands",Root,V(0,1,0));
                return;
            }
            if (miniature)
            {
                Face(body);
                Eyes(body);
                Hat(body);
                Accessory(body);
                body.Emit("Figurine",Root);
                return;
            }
            body.Emit("Uniform",Root);
            var skull = new ToyMesh(24);
            Face(skull);
            Hat(skull);
            head = skull.Emit("Head",Root,V(0,1.17f,0));
            var gaze = new ToyMesh(24);
            Eyes(gaze);
            eyes = gaze.Emit("Eyes",Root,V(0,1.613f,0));
            eyes.SetParent(head,false);
            eyes.localPosition -= head.localPosition;
            var gear = new ToyMesh();
            Accessory(gear);
            arms = gear.Emit("Hands and gear",Root,V(0,1,0));
        }

        public void Pose(float time, float sincePick, bool portrait)
        {
            float phase = time*2.55f + (int)prop;
            float breath = portrait ? 0 : Mathf.Sin(phase);
            float hop = portrait ? 0 : Mathf.Sin(Mathf.Clamp01(sincePick/.46f)*Mathf.PI);
            float wave = portrait ? 0 : Mathf.Sin(phase*.53f);
            Root.localPosition = V(0,hop*.09f,0);
            Root.localScale = V(1-.023f*hop,1+.014f*breath+.03f*hop,1);
            head.localRotation = Quaternion.Euler(-4+breath*2,wave*4,(portrait ? 3 : 3*wave)+hop*4);
            arms.localRotation = Quaternion.Euler(-breath*3,0,1.2f*breath+hop*4);
            float blink = sincePick < 1.05f ? 1 : Mathf.Abs(Mathf.Repeat(time + .51f*(int)prop,3.8f)-3.45f);
            eyes.localScale = V(1,portrait ? 1 : Mathf.Lerp(.07f,1,Mathf.SmoothStep(0,1,blink/.105f)),1);
        }

        private void BootLeg(ToyMesh m,int s,int trousers,int boot)
        {
            float x = .184f*s;
            m.Puff(trousers,x,.448f,0,.15f,.244f,.163f,s*5,.8f);
            m.Puff(0x38252b,x,.145f,.066f,.176f,.063f,.234f,0,.57f);
            m.Puff(boot,x,.211f,.058f,.173f,.123f,.221f,0,.72f,68);
            m.Rod(boot,V(x,.2f,0),V(x,.365f,0),.15f,.166f);
            m.Rod(0x9d5530,V(x,.313f,0),V(x,.362f,0),.172f);
            m.Puff(Gold,x+.065f*s,.337f,.152f,.04f,.028f,.013f,0,.5f,85,s*22);
            for (int k=0;k<2;k++)
                m.Puff(0xd49958,x,.255f+k*.038f,.269f-k*.028f,.064f,.012f,.016f);
        }

        private void Body(ToyMesh m,bool separateLegs=false)
        {
            int trousers = Dark(g.Coat,.78f), boot = prop == Shovel || prop == Spyglass ? Navy : 0x57302b;
            if(!separateLegs)foreach(int s in Signs)BootLeg(m,s,trousers,boot);
            m.Rod(trousers,V(0,.493f,0),V(0,.56f,0),.368f,.353f);
            m.Rod(g.Coat,V(0,.527f,0),V(0,1.107f,0),.371f,.311f);
            m.Puff(g.Coat,0,1.08f,0,.33f,.136f,.315f);
            m.Rod(Leather,V(0,.627f,0),V(0,.733f,0),.383f,.375f);
            m.Puff(Gold,0,.677f,.381f,.098f,.067f,.022f,0,.46f,104);
            m.Puff(Leather,0,.677f,.403f,.055f,.032f,.012f,0,.46f);
            for (int i=0;i<2;i++) m.Dot(Gold,0,.81f+i*.109f,.346f,.026f);
            foreach (int s in Signs)
            {
                m.Puff(Dark(g.Coat,.9f),s*.165f,.855f,.291f,.092f,.084f,.033f,0,.38f,28,s*28);
                m.Puff(g.Coat,s*.165f,.901f,.31f,.096f,.035f,.032f,0,.51f,35,s*28);
                m.Dot(Gold,s*.168f,.892f,.345f,.017f);
                m.Puff(Leather,s*.283f,.919f,.205f,.044f,.207f,.033f,-s*9,.52f,34,s*42);
                m.Puff(Gold,s*.292f,.86f,.246f,.047f,.038f,.014f,-s*9,.52f,89,s*42);
                m.Puff(g.Scarf,s*.109f,1.072f,.259f,.073f,.132f,.057f,-s*51,.54f);
                if (prop==Spyglass || prop==Flag || prop==HobbyHorse)
                    m.Puff(Gold,s*.334f,1.113f,.027f,.161f,.052f,.148f,-s*14,.74f,94);
            }
            m.Puff(g.Scarf,0,1.15f,0,.385f,.091f,.363f,0,.78f);
            m.Puff(g.Scarf,0,1.055f,.355f,.069f,.064f,.057f,0,.74f);
            m.Curl(g.Scarf,V(-.276f,1.15f,0),V(-.523f,1.04f,-.2f),V(-.736f,1.081f,-.26f),.078f,.036f);
            if (prop==Flag || prop==Spyglass || prop==Rifle)
            {
                m.Puff(Red,-.156f,.994f,.315f,.059f,.048f,.015f,0,.36f,36,-20);
                m.Dot(Gold,-.156f,.949f,.346f,.048f);
                m.Star(Cream,-.156f,.949f,.396f,.031f);
            }
        }

        private void Eyes(ToyMesh m)
        {
            foreach (int s in Signs)
            {
                float x = s*.231f;
                const float y=1.613f;
                m.Puff(0xfff6e7,x,y,.523f,.122f,.143f,.042f,-s*6,.92f,15,s*21);
                m.Puff(Ink,x,y+.01f,.543f,.099f,.135f,.047f,-s*5,.94f,8,s*18);
                m.Puff(prop==Bamboo || prop==Spyglass ? 0x336175 : 0x955032,x,y-.038f,.568f,.077f,.076f,.03f,
                    0,1,10,s*16);
                m.Puff(0x211925,x,y+.021f,.577f,.075f,.092f,.026f,0,1,8,s*13);
                m.Dot(White,x+.027f,y+.063f,.605f,.035f,0);
                m.Dot(Cream,x-.032f,y-.052f,.601f,.015f,0);
                m.Curl(Ink,V(x-s*.075f,y+.09f,.57f),V(x+s*.014f,y+.205f,.582f),
                    V(x+s*.145f,y+.089f,.516f),.018f,.015f);
                if (prop==Pack || prop==Shovel || prop==Bamboo)
                    m.Curl(Ink,V(x+s*.061f,y+.108f,.566f),V(x+s*.136f,y+.079f,.53f),
                        V(x+s*.163f,y+.136f,.49f),.02f,.021f);
            }
        }

        private void Face(ToyMesh m)
        {
            int hair = g.Locks;
            m.Puff(hair,0,1.766f,-.123f,.665f,.621f,.552f,0,.93f,68);
            m.Puff(g.Face,0,1.69f,0,.625f,.559f,.556f,0,.862f,21);
            foreach (int s in Signs)
            {
                m.Puff(g.Face,s*.609f,1.529f,0,.126f,.151f,.102f,-s*12);
                m.Puff(0xe97e59,s*.641f,1.538f,.076f,.068f,.085f,.029f,-s*12);
                m.Puff(0xff8371,s*.381f,1.464f,.435f,.094f,.046f,.023f,s*7,1,8,s*35,-17);
                if (prop==Mortar || prop==Shovel || prop==Pack)
                    for (int i=0;i<3;i++) m.Dot(0xbc5936,s*(.335f+i*.041f),1.468f+(i%2)*.024f,.486f-.027f*i,.011f);
                if (prop==Radio)
                {
                    var rim = new Vector3[33];
                    for (int i=0;i<rim.Length;i++)
                    {
                        float a = i*Mathf.PI/16;
                        float dx = Mathf.Cos(a)*.187f;
                        rim[i] = V(s*(.233f+dx),1.612f+Mathf.Sin(a)*.183f,.64f-dx*.29f);
                    }
                    m.Path(0x463045,.016f,rim);
                    m.Path(0x463045,.015f,V(.417f*s,1.615f,.588f),V(.632f*s,1.624f,.132f));
                    m.Dot(Gold,s*.421f,1.615f,.589f,.024f);
                }
                float brow = prop==Rifle || prop==Flag || prop==HobbyHorse ? .042f : .006f;
                m.Curl(hair,V(s*.135f,1.816f-brow*.51f,.548f),V(s*.226f,1.866f,.553f),
                    V(s*.342f,1.8f+brow,.465f),.025f,.021f);
                m.Curl(hair,V(s*.514f,2.041f,.247f),V(s*.628f,1.812f,.277f),
                    V(s*.55f,1.546f,.299f),.106f,.077f);
            }
            if (prop==Radio) m.Path(0x463045,.016f,V(-.048f,1.627f,.692f),V(0,1.646f,.694f),V(.048f,1.627f,.692f));
            m.Puff(Dark(g.Face,.957f),0,1.501f,.557f,.041f,.03f,.029f,gloss:46);
            bool grin = prop==Flag || prop==Radio || prop==Shovel || prop==HobbyHorse;
            if (grin)
            {
                m.Smile(prop==HobbyHorse ? .13f : .111f,prop==Radio ? .113f : .141f);
            }
            else
            {
                var smile = new Vector3[11];
                for (int i=0;i<smile.Length;i++)
                {
                    float t = (i-5)*.2f;
                    float rise = .047f*t*t + (prop==Rifle ? t*.019f : 0);
                    smile[i] = V(.105f*t,1.369f+rise,.505f+.36f*rise);
                }
                m.Path(0x692932,.014f,smile);
            }
            Hair(m);
        }

        private void Hair(ToyMesh m)
        {
            int hair = g.Locks;
            if (prop==Shovel || prop==Pack || prop==Bamboo)
            {
                foreach (int s in Signs)
                {
                    float y = prop==Shovel ? 1.79f : 1.428f;
                    m.Dot(hair,s*.641f,y,-.209f,.21f);
                    m.Puff(g.Scarf,s*.636f,y-.128f,-.155f,.151f,.059f,.16f,-s*23);
                    if (prop==Shovel)
                        m.Curl(hair,V(s*.688f,y-.152f,-.188f),V(s*.913f,1.39f,-.154f),
                            V(s*.739f,1.199f,-.052f),.133f,.12f);
                    else
                    {
                        for (int k=0;k<4;k++)
                            m.Dot(hair,s*(.648f+.048f*(k%2)),1.263f-.118f*k,-.109f,.109f-k*.009f);
                        m.Dot(g.Scarf,s*.672f,.847f,-.099f,.065f);
                    }
                }
            }
            if (prop==Binoculars || prop==Radio)
            {
                for (int i=-3;i<=3;i++)
                    m.Puff(hair,.154f*i,1.99f+.016f*(i%2),.48f-.021f*i*i,.148f,.158f,.132f,
                        i*12,gloss:64);
                return;
            }
            int dir = prop==Spyglass || prop==Rifle || prop==Mortar ? -1 : 1;
            for (int i=0;i<5;i++)
            {
                float x=(i-2)*.194f;
                float tip = (prop==Pack || prop==Shovel) ? x-.044f : x-.143f*dir;
                float y = 1.863f + .039f*Mathf.Sin(i*2+(int)prop);
                m.Curl(hair,V(x+.071f*dir,2.075f,.478f-x*x*.82f),V(x,1.98f,.654f-x*x*.86f),
                    V(tip,y,.578f-tip*tip*.72f),.153f,.096f);
            }
        }
    }
}
