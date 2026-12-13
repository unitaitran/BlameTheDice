using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private static readonly Vector3[] Houses =
        {
            new Vector3(60.5f,28,7), new Vector3(65,-22,9.7f), new Vector3(62,-12,13.3f),
            new Vector3(44,14,-4.8f), new Vector3(39,-17,-5.6f), new Vector3(8,-9,41f),
            new Vector3(13,32,42), new Vector3(-4.1f,-24,22), new Vector3(-5.6f,11,17),
            new Vector3(37,21,41), new Vector3(42,-7,42)
        };

        private static bool HousePlot(Vector3 p)
        {
            foreach (var h in Houses)
                if ((p.x-h.x)*(p.x-h.x)+(p.z-h.z)*(p.z-h.z)<8.5f) return true;
            return false;
        }

        // Village houses are beyond the playable edge. Use pitched, overlapping
        // courses so eaves have depth and the ridges catch the key light.
        private void Pavilion(int roof, int trim)
        {
            const int wood = 0x825436, dark = 0x513421;
            for (int side=-1; side<=1; side+=2)
            {
                for (int j=-1; j<=1; j+=2)
                    Twig(P(side*.82f,-.72f,j*.51f),P(side*.82f,1.45f,j*.51f),.077f,.069f,wood,5);
                Beam(P(0,.47f,side*.55f),P(1.96f,.14f,.12f),dark);
                Beam(P(0,1.38f,side*.61f),P(2.28f,.115f,.11f),wood);
                for (int j=0; j<5; j++)
                {
                    float v = j*.19f;
                    Beam(P(0,1.93f-v*.69f,side*(.095f+v)),P(2.41f+v*.10f,.068f,.263f),
                        j%2==0 ? roof : trim,0,side*34);
                    Beam(P(0,1.87f-v*.69f,side*(.195f+v)),P(2.42f+v*.10f,.047f,.052f),dark,0,side*34);
                }
                for (int k=-2; k<=2; k++)
                {
                    Beam(P(k*.526f,1.69f,side*.47f),P(.045f,.058f,1.17f),wood,0,side*34);
                    Beam(P(k*.406f,.57f,side*.83f),P(.39f,.11f,.63f),wood);
                }
                Beam(P(side*.942f,1.56f,0),P(.105f,.74f,.103f),wood);
                for (int j=-1; j<=1; j+=2)
                    Twig(P(side*1.17f,1.29f,j*.94f),P(side*1.17f,2.01f,0),.049f,.041f,dark);
                Beam(P(side*.878f,.86f,-.83f),P(.066f,.51f,.062f),wood);
                Beam(P(side*.678f,1.056f,-.83f),P(.52f,.075f,.078f),wood);
            }
            Beam(P(0,2.034f,0),P(2.71f,.115f,.13f),wood);
            Beam(P(0,.544f,0),P(1.97f,.128f,1.36f),wood);
            Beam(P(0,.981f,0),P(1.61f,.749f,1.06f),0xbc8e58);
            Beam(P(-.21f,.89f,-.54f),P(.46f,.62f,.04f),dark);
            Beam(P(.443f,1.05f,-.54f),P(.38f,.33f,.041f),0x513830);
            for (int i=0; i<3; i++) Beam(P(.30f+i*.137f,1.05f,-.572f),P(.027f,.35f,.032f),0xd5a05b);
            for (int i=0; i<5; i++)
                Beam(P(-.13f,.54f-i*.118f,-1.166f-i*.104f),P(.72f,.101f,.16f),wood);
        }

        private void Village()
        {
            int seed=0;
            foreach (var house in Houses)
            {
                Vector3 p = Ground(house.x,house.z);
                pose = Matrix4x4.TRS(p,Quaternion.Euler(0,house.y,0),Vector3.one*(1.31f+R(seed)*.46f));
                if (seed%3==0) Pavilion(0x975332,0xb56a43);
                else if (seed%3==1) Pavilion(0xab7940,0xc8984d);
                else Pavilion(0x615744,0x756e59);
                Dab(p,3.7f,3.0f,.95f);
                Dab(p,4.7f,3.6f,.98f,Glade);
                pose = Matrix4x4.identity;
                for (int i=0; i<5; i++)
                {
                    Vector3 q = Ground(p.x-2.44f,p.z+(i-2)*.79f);
                    Twig(q-Up*.07f,q+Up*.78f,.061f,.061f,0x895d3e,5,true);
                    if (i<4)
                    {
                        Vector3 next = Ground(p.x-2.44f,p.z+(i-1)*.79f);
                        for (int j=0; j<2; j++)
                            Twig(q+Up*(.27f+j*.35f),next+Up*(.27f+j*.35f),.053f,.049f,0xab8156);
                    }
                    Grass(q,seed*143+i,.44f);
                }
                seed++;
            }
            // A riverside water wheel, entirely beyond the playable bank. Its
            // silhouette gives the south end a different identity from the north.
            pose = Matrix4x4.TRS(P(28.76f,1.17f,-2.83f),Quaternion.Euler(0,19,0),Vector3.one);
            for (int ring=-1; ring<=1; ring+=2)
            {
                Vector3 hub = P(ring*.31f,0,0);
                for (int i=0; i<12; i++)
                {
                    float a = i*Mathf.PI/6, b = (i+1)*Mathf.PI/6;
                    Vector3 arm = P(0,Mathf.Sin(a),Mathf.Cos(a));
                    Vector3 tip = hub+arm*1.04f;
                    Twig(hub,tip,.046f,.035f,0x875333);
                    Twig(tip,hub+P(0,Mathf.Sin(b),Mathf.Cos(b))*1.04f,.067f,.067f,0x64402e);
                    if (ring<0) Beam(arm*1.09f,P(.83f,.22f,.083f),0xb07842,0,-a*Mathf.Rad2Deg);
                }
            }
            Twig(P(-.61f,0,0),P(1.56f,0,0),.118f,.113f,0x643d21,7,true);
            for (int i=0; i<7; i++)
                Beam(P(1.40f,-.94f,(i-3)*.26f),P(1.64f,.095f,.246f),i%2==1 ? 0x9c6740 : 0xb68250);
            for (int i=-1; i<=1; i+=2)
                Twig(P(.92f,-1.16f,.78f*i),P(.92f,.16f,0),.104f,.089f,0x70442b,5);
            Flush("Stilt houses and water wheel beyond the clearings");
        }

        public void Camp(Transform parent, Color32 faction)
        {
            int accent = faction.r<<16 | faction.g<<8 | faction.b;
            const int wood = 0x866044;
            pose = Matrix4x4.TRS(P(-1.18f,0,.95f),Quaternion.Euler(0,23,0),Vector3.one*.81f);
            Pavilion(accent,accent);
            pose = Matrix4x4.TRS(P(1.28f,0,-.91f),Quaternion.Euler(0,-23,0),Vector3.one);
            // Small fabric shelter with rolled entrance, battens and guy ropes.
            for (int side=-1; side<=1; side+=2)
            {
                Beam(P(0,.478f,side*.326f),P(1.58f,.054f,1.13f),accent,0,side*55);
                for (int i=-1; i<=1; i++)
                {
                    Twig(P(.748f*i,.026f,side*.696f),P(.748f*i,.942f,0),.037f,.032f,0xe6c285);
                    if (i!=0) Twig(P(.762f*i,.835f,0),P(i*.974f,.021f,side*.81f),.016f,.017f,0xb89b71);
                }
                Color32 c = Ink(0x553a28);
                Vector3 a = P(side*.722f,.024f,side*.62f), b = P(side*.722f,.024f,-side*.62f);
                Tri(a,P(side*.722f,.90f,0),b,c,c,c);
            }
            Twig(P(-.89f,.94f,0),P(.89f,.94f,0),.039f,.039f,wood,5,true);
            pose = Matrix4x4.identity;
            for (int j=0; j<3; j++)
            {
                Vector3 p = P(.94f+j*.41f,.207f,1.02f+j%2*.31f);
                Beam(p,P(.40f,.42f,.47f),wood);
                for (int sign=-1; sign<=1; sign+=2)
                {
                    Beam(p+P(sign*.133f,.213f,0),P(.046f,.034f,.49f),0xd3ac6c);
                    Beam(p+P(sign*.133f,0,-.239f),P(.046f,.47f,.034f),0xdebd7b);
                }
            }
            Twig(Vector3.zero,Up*2.42f,.071f,.041f,0xf3d595,6,true);
            Rock(P(0,2.39f,0),P(.102f,.164f,.102f),8,0xffcb67);
            for (int i=0; i<4; i++)
            {
                Vector3 a = P(.018f+i*.24f,2.34f-i*.036f,Mathf.Sin(i*1.7f)*.087f);
                Vector3 b = P(.018f+(i+1)*.24f,2.304f-i*.036f,Mathf.Sin((i+1)*1.7f)*.087f);
                Quad(a-Up*.537f,a,b,b-Up*.537f,Ink(accent,1.23f));
                Quad(a-Up*.537f,b-Up*.537f,b,a,Ink(accent,1.23f));
                Quad(a-Up*.57f,a-Up*.535f,b-Up*.535f,b-Up*.57f,Ink(0xffdc8e));
            }
            Flush("Camp",true,parent);
        }

        public Transform Bridge(float z,float width,bool collapsed)
        {
            const int rail = 0x69422f;
            for (int i=0; i<15; i++)
            {
                bool loose = collapsed && i>=3 && i<=11;
                if (loose && i%2==0) continue;
                float x = 28+(i-7)*.246f;
                float yaw = loose ? 21 : R(i+7)*2-1;
                float y = loose ? .067f : .105f+R(i)*.019f;
                Beam(P(x,y,z),P(.229f,.095f,width),i%3==0 ? 0xb78147 : i%3==1 ? 0xa3683e : 0xc8945d,
                    yaw,loose ? -10 : 0,loose ? -17 : 0);
                if (!loose) Beam(P(x-.058f,y+.052f,z),P(.021f,.013f,width*.77f),0x895934,yaw);
            }
            for (int sign=-1; sign<=1; sign+=2)
            {
                float edge = z+sign*width*.474f;
                if (!collapsed) Beam(P(28,.17f,edge),P(3.81f,.148f,.13f),rail);
                else Beam(P(28+sign*2.20f,.39f,z),P(.20f,.34f,width),0xe6ae38);
                for (int i=0; i<=4; i++)
                {
                    Vector3 p = P(26.22f+i*.89f,.02f,edge);
                    if (collapsed && i!=0 && i!=4) continue;
                    Twig(p,p+Up*.57f,.086f,.068f,rail,6,true);
                    Twig(p+Up*.38f,p+Up*.49f,.08f,.08f,0xd0a05e,6,true);
                    if (collapsed || i==4) continue;
                    Vector3 sag = p+P(.445f,.337f,0);
                    Twig(p+Up*.429f,sag,.031f,.031f,0xc79e64);
                    Twig(sag,p+P(.89f,.429f,0),.031f,.031f,0xc79e64);
                }
            }
            return Flush(collapsed ? "Bridge blocked" : "Bridge intact", project:z!=10);
        }
    }
}
