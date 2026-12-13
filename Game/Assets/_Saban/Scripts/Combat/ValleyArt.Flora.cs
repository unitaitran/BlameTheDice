using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private static readonly int[] Leaves = { 0x457449, 0x50844c, 0x648549, 0x38725a, 0x788747, 0x658a45, 0x428365 };
        private static readonly int[] Stone = { 0x79796b, 0x98917a, 0xb3a684, 0x73766e, 0x999688 };

        // A creased leaf with dark root and bright, curled tip.
        private void Frond(Vector3 p, Vector3 direction, float rise, float width, int c)
        {
            Vector3 side = P(-direction.z,0,direction.x).normalized*width;
            Vector3 tip = p+direction+Up*rise, mid = p+direction*.48f+Up*(rise*.71f+width*.35f);
            Color32 a = Ink(c,.47f), b = Ink(c,.89f), d = Ink(c,1.31f);
            Tri(p,mid+side,tip,a,b,d);
            Tri(p,tip,mid-side-Up*width*.29f,a,d,Ink(c,1.08f));
        }

        private void Grass(Vector3 root,int seed,float height,bool reeds = false)
        {
            int color = reeds ? 0x92a957 : seed%5==0 ? 0xc5a855 : seed%3==0 ? 0x738d39 : 0x9cac43;
            for (int l=0; l<7; l++)
            {
                Vector3 dir = Radial(l*2.4f+seed);
                float h = height*(.41f+.72f*R(seed+37*l));
                Frond(root+dir*height*.17f,dir*h*(reeds ? .44f : .94f),h,height*.155f,color);
            }
            if (seed%9==1)
            {
                Vector3 top = root+P(.05f,height*1.32f,0);
                Twig(root,top,.016f,.011f,0x829a48,3);
                Rock(top,P(.081f,.082f,.086f),seed,seed%2==0 ? 0xf4d862 : 0xffeec6,4);
            }
            Dab(root,height*.97f,height*.87f,.58f);
        }

        // A single broken fan on a fork: irregular scalloped rim, ridge, sunlit
        // leaf tips, cool underside. No sphere instances or alpha-cutout cards.
        private void Fan(Vector3 center, float radius, float crown, int c, int seed, int n, bool fronds)
        {
            Vector3 peak = center+Up*crown+P(.09f,0,-.13f)*radius;
            Vector3 low = center-Up*(radius*.28f);
            Color32 cap = Ink(c,1.34f), root = Ink(c,.44f);
            Vector3 End(int k)
            {
                float h = R(seed+k*13);
                float theta = k*6.283185f/n + h*.17f + seed%5;
                return center + Radial(theta)*(radius*(.77f+.26f*R(seed+k*41))) + Up*(radius*(.28f*h-.15f));
            }
            Vector3 a = End(n-1);
            for (int j=0; j<n; j++)
            {
                Vector3 b = End(j);
                float light = .78f+R(seed+79*j)*.36f;
                Color32 rim = Ink(c,light);
                Tri(peak,b,a,cap,rim,Ink(c,light*.84f));
                Tri(low,a,b,root,rim,rim);
                if (fronds && j%2==0)
                {
                    Vector3 outer = (a+b)*.5f-center;
                    Frond(center+outer*.64f+Up*crown*.48f,outer*.94f,-radius*.27f,radius*.29f,c);
                    Frond(center+outer*.73f+Up*crown*.35f,(a-center)*.71f,-radius*.11f,radius*.26f,c);
                }
                a = b;
            }
        }

        private void Tree(Vector3 p,float h,int seed,bool detailed)
        {
            int bark = seed%3==1 ? 0x684831 : 0x725439;
            int c = Leaves[seed%Leaves.Length];
            bool cedar = seed%4==1;
            Vector3 lean = Radial(seed)*h*(.035f+R(seed)*.097f);
            Vector3 elbow = p+Up*(h*.32f)+lean;
            Vector3 top = p+Up*(h*.85f)+lean*1.4f;
            Twig(p-Up*.12f,elbow,h*.066f,h*.043f,bark,5);
            Twig(elbow,top,h*.047f,h*.013f,bark);
            Dab(p,h*.87f,h*.66f,.58f);
            Dab(p,h*.21f,h*.18f,.96f);
            Dab(p+P(-.24f,0,.32f)*h,h*.59f,h*.62f,.47f);
            if (detailed)
            {
                for (int i=0; i<4; i++)
                {
                    Vector3 end = p+Radial(i*1.57f+seed)*h*.18f;
                    Twig(end, p+Up*h*.134f,h*.012f,h*.047f,bark);
                }
                Grass(p+P(-.22f,0,-.13f),seed,.28f);
            }

            if (cedar)
            {
                int pine = seed%3==0 ? 0x387454 : 0x416345;
                for (int k=0; k<4; k++)
                {
                    float r = h*(.34f-.056f*k);
                    Vector3 branch = Vector3.Lerp(elbow,top,k*.298f);
                    Fan(branch,r,h*(.22f-.009f*k),pine,seed+109*k,9,detailed);
                }
                return;
            }

            int count = detailed ? 6 : 4;
            for (int k=0; k<count; k++)
            {
                Vector3 dir = Radial(2.40f*k+seed*.71f);
                Vector3 start = Vector3.Lerp(elbow,top,k*.084f);
                Vector3 fork = start+dir*(h*.154f)+Up*h*.055f;
                Vector3 end = fork + dir*(h*.096f)+Up*h*(.059f+.12f*R(seed+k));
                if (detailed)
                {
                    Twig(start,fork,h*.037f,h*.023f,bark);
                    Twig(fork,end,h*.024f,h*.011f,bark);
                    Twig(fork, end+P(-dir.z,0,dir.x)*h*.105f,h*.015f,h*.006f,bark);
                }
                else Twig(start,end,h*.033f,h*.012f,bark);
                float size = h*(.205f+R(seed+k*65)*.116f);
                Fan(end+Up*h*.055f,size,size*.70f,c,seed+k*31,detailed ? 7 : 6,detailed || k==2);
            }
            Fan(top,h*.29f,h*.18f,c,seed*3,8,true);
        }

        private void Shrub(Vector3 p, int seed, float radius)
        {
            Dab(p,radius*1.65f,radius*1.43f,.72f);
            for (int i=0; i<3; i++)
            {
                Vector3 center = p+Radial(i*2.34f+seed)*radius*.51f+Up*radius*(.28f+.14f*i);
                Fan(center,radius*(.66f+.22f*R(seed+i)),radius*.45f,Leaves[(seed+i)%Leaves.Length],seed+16*i,6,true);
            }
        }

        private void Hilltops()
        {
            int k = 0;
            foreach (var area in map.Obstacles)
            {
                if (map.IsRiver(area)) continue;
                Vector3 center = At(area.Center);
                float x = area.Size.x, z = area.Size.y;
                Dab(center,x*.92f,z*.92f,.86f);
                Rock(center,P(x*.53f,1.32f,z*.54f),k,0x727062,9);
                // Facets of an outcrop, turf shelves and wind-shaped trees confined
                // to the existing footprint. They do not create game obstacles.
                int count = z>5 ? 15 : 9;
                Shrub(center+Up*1.14f,k+311,.49f);
                Rock(center+P(.33f,1.02f,-.34f),P(.62f,.48f,.47f),k+619,0x827f70);
                for (int i=0; i<count; i++)
                {
                    int seed = k*721+i*139;
                    Vector3 edge = center + Vector3.Scale(Radial(i*6.283185f/count),P(x,1,z))*.40f;
                    float h = .36f+R(seed)*.98f;
                    Rock(edge,P(.53f,h,.64f),seed,Stone[seed%Stone.Length]);
                    if (i%3==1) Shrub(edge+Up*(h*.73f),seed,.43f);
                    else Grass(edge+Up*h*.91f,seed,.22f);
                }
                for (int j=0; j<(z>5 ? 5 : 2); j++)
                {
                    Vector3 root = center+P(j%2==0 ? -.55f : .53f,.92f, z>5 ? (j-2)*1.24f : .23f*j);
                    Tree(root,1.4f+.86f*R(k+j),k*173+j*71,true);
                }
                k++;
            }
            Flush("Crags with woodland shelves");
        }

        private void Forest()
        {
            // A close bank of trees and a more economical distant silhouette.
            // Cluster the trunks in groves instead of distributing them as a grid.
            for (int side=0; side<4; side++)
            {
                int length = side<2 ? 36 : 56;
                for (int row=0; row<3; row++)
                for (int group=0; group<(length+28)/(row==2 ? 5 : 4); group++)
                {
                    int s = 1+side*6701+row*1123+group*59;
                    float along = -13+group*(row==2 ? 5 : 4)+R(s)*2.6f;
                    float depth = row==0 ? 2.2f+R(s+1)*4 : row==1 ? 7.4f+R(s+2)*4 : 13.4f+R(s)*9;
                    if (row==0 && s%6==2 && side!=2) continue;
                    for (int j=0; j<4; j++)
                    {
                        int seed = s+j*1543;
                        float a = along+(R(seed+1)-.5f)*5.36f;
                        float b = depth+(R(seed+2)-.5f)*4f;
                        Vector3 p = side==0 ? Ground(-b,a) : side==1 ? Ground(56+b,a)
                            : side==2 ? Ground(a,-b) : Ground(a,36+b);
                        if (Mathf.Abs(p.x-28)<2.95f || HousePlot(p)) continue;
                        float h = 2.6f+row*.61f+R(seed)*1.94f;
                        if (side==2 && b<3.5f) h *= .67f;
                        Tree(p,h,seed,row==0 || (row==1 && j==1));
                        if (row==0)
                        {
                            Vector3 q = Ground(p.x+.78f,p.z-.61f);
                            Shrub(q,seed,.47f+R(seed+49)*.48f);
                            Rock(Ground(p.x-.89f,p.z+.37f),P(.7f,.51f,.67f),seed,Stone[seed%Stone.Length]);
                        }
                    }
                }
                Flush("Ridge groves "+(side+1));
            }
        }
    }
}
