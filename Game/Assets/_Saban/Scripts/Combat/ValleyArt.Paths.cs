using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        private void Verges(Vector2 a, Vector2 b, float width, int seed)
        {
            Trail(a,b,width);
            Vector2 f = (b-a).normalized, side = new Vector2(f.y,-f.x);
            int n = Mathf.CeilToInt((b-a).magnitude*3.7f);
            for (int i=0; i<n; i++)
            {
                int s = seed+i*313;
                Vector2 along = Vector2.Lerp(a,b,(i+R(s))/n);
                Vector2 p = along+side*(width+.19f+R(s+5)*.51f)*(i%2==0 ? 1 : -1);
                if (!muongThanh && !map.IsWalkable(p)) continue;
                if (muongThanh && Mathf.Abs(p.x-SupplyRiverX(p.y)) < SupplyRiverHalf(p.y)+.30f) continue;
                if (i%3==0) Grass(muongThanh?Ground(p.x,p.y):At(p),s,.14f+R(s+3)*.14f);
                else
                {
                    float scale = .065f+R(s+17)*.13f;
                    Rock(muongThanh?Ground(p.x,p.y):At(p),P(scale,scale*.56f,scale*.73f),s,Stone[s%Stone.Length],4);
                    Dab(At(p),scale*1.8f,scale*1.6f,.52f);
                }
            }
        }

        private void Approaches()
        {
            Verges(new Vector2(1,18),new Vector2(55,18),1.05f,377);
            Verges(new Vector2(10,10),new Vector2(46,10),.72f,73);
            Verges(new Vector2(11.5f,27),new Vector2(44.5f,27),.68f,157);
            foreach (Vector2 point in map.Objectives)
            {
                Dab(At(point),3.30f,3.30f,.79f,Glade);
                Dab(At(point),.90f,.78f,.82f);
            }

            // Begin with the south-east bend. Use the same clearance and tree
            // anchors at every glade; the marks still point along BaseApproach.
            for (int i=0; i<map.Bases.Count; i++)
            {
                int camp = (i+2)%map.Bases.Count;
                var path = DienBienLayout.BaseApproach(map,camp);
                if (path.Count<2) continue;
                Vector2 home = path[0], forward = (path[1]-home).normalized;
                Dab(At(home),4.45f,4.17f,1,Glade);
                for (int j=1; j<path.Count; j++)
                {
                    Vector2 start = path[j-1], end = path[j];
                    Verges(start,end,.79f,991*camp+101*j);
                    Vector2 direction = (end-start).normalized;
                    Vector3 along = At(direction), side = P(along.z,0,-along.x);
                    if ((end-start).sqrMagnitude<4.84f) continue;
                    Vector3 at = At(Vector2.Lerp(start,end,.72f),.041f);
                    for (int sign=-1; sign<=1; sign+=2)
                    {
                        Vector3 a = at+along*.23f, b = at+side*(.47f*sign)-along*.19f;
                        Vector3 d = along*.21f;
                        if (sign<0) (a,b) = (b,a);
                        Quad(a,b,b-d,a-d,Ink(0x825333));
                        Quad(a+Up*.009f,b+Up*.009f,b-d+Up*.009f,a-d+Up*.009f,Ink(0xffecaa));
                    }
                }
                for (int t=0; t<7; t++)
                {
                    int seed = camp*47+t*13;
                    float jitter = R(seed+11);
                    float angle = Mathf.Deg2Rad*(110+t*23+(jitter-.5f)*9);
                    Vector2 away = new Vector2(forward.x*Mathf.Cos(angle)-forward.y*Mathf.Sin(angle),
                        forward.x*Mathf.Sin(angle)+forward.y*Mathf.Cos(angle));
                    Vector2 p = home+away*(4.4f+.42f*(t%2)+jitter*.28f);
                    if (p.x<1.15f || p.x>map.Size.x-1.15f || p.y<1.15f ||
                        p.y>map.Size.y-1.15f || !map.IsWalkable(p)) continue;
                    bool near = false;
                    for (int j=1; j<path.Count; j++)
                    {
                        Vector2 a = path[j-1], delta = path[j]-a;
                        Vector2 q = a+delta*Mathf.Clamp01(Vector2.Dot(p-a,delta)/delta.sqrMagnitude);
                        if ((q-p).sqrMagnitude<4.84f) { near=true; break; }
                    }
                    if (near) continue;
                    Tree(At(p),1.78f+jitter*.91f,seed,true);
                    Vector3 under = At(p+away*.49f);
                    Shrub(under,seed,.43f);
                    for (int g=0; g<4; g++)
                    {
                        Vector3 center = under+Radial(g*2.4f+seed)*(.59f+.37f*R(seed+g));
                        Grass(center,seed+53*g,.15f+.22f*R(seed+41*g));
                    }
                }
            }
            Flush("Woodland glades and inlaid chevrons");

            // Low detail tufts only, away from the lanes and key interaction areas.
            for (int i=0; i<740; i++)
            {
                int s = i*97+425;
                Vector3 p = P(R(s)*56,0,R(s+1)*36);
                if (Mathf.Abs(p.x-28)<1.75f) continue;
                int k = (int)((p.z+12)*Density)*Width+(int)((p.x+12)*Density);
                if (mask[k].r>.12f*255 || mask[k].g>.38f*255 || mask[k].b>100) continue;
                bool covered = false;
                foreach (var cover in map.Covers)
                    if (cover.Area.Contains(new Vector2(p.x,p.z),.48f)) { covered=true; break; }
                if (covered) continue;
                Grass(p,s,.11f+R(s+4)*.16f);
                if (i%3==0) Grass(p+P(.18f,0,.14f),s+69,.23f);
            }
            foreach (var cover in map.Covers)
            {
                Vector3 center = At(cover.Area.Center);
                Vector2 size = cover.Area.Size;
                Dab(center,size.x*.99f,size.y*1.27f,.79f);
                if (cover.Kind == CoverKind.Trench)
                {
                    int n = Mathf.CeilToInt(size.x/.32f);
                    for (int i=0; i<n; i++)
                    {
                        float x = size.x*((i+.5f)/n-.5f);
                        Beam(center+P(x,.024f,0),P(size.x/n*.88f,.014f,size.y*.82f),
                            i%3==0 ? 0x81573c : 0x986942,R(i)*6-3);
                    }
                }
                else
                {
                    // Separate the old flat cap visually into weathered stone slabs.
                    for (int i=0; i<6; i++)
                        Beam(center+P((i-2.5f)*.43f,.878f,0),P(.413f,.059f,2.21f),i%2==0 ? 0x9e947c : 0xb0a68c);
                    for (int i=-1; i<=1; i+=2)
                    {
                        Beam(center+P(0,.93f,i*1.01f),P(2.60f,.061f,.105f),0x6f614e);
                        Beam(center+P(i*1.19f,.92f,0),P(.092f,.096f,2.16f),0x7c694e);
                    }
                }
            }
            // Short staggered plots of upland rice; keep the centre quiet and
            // leave the pathways and their junctions untouched.
            RicePlot(53.3f,9.6f,.29f,271);
            RicePlot(40.4f,2.7f,-.17f,811);
            RicePlot(4.6f,26.8f,-.34f,589);
            RicePlot(17.9f,32.8f,.13f,161);
            Flush("Meadow grasses and weathered wood",false);
        }

        private void RicePlot(float x,float z,float angle,int seed)
        {
            Vector3 u = Radial(angle), v = P(-u.z,0,u.x);
            for (int row=0; row<6; row++)
            for (int k=0; k<17; k++)
            {
                int s=seed+37*row+111*k;
                float along = (k-8)*.232f;
                if (R(s+4)<.12f || (k<2 && row<2) || (k>13 && row>3)) continue;
                Vector3 p = P(x,0,z)+u*along+v*((row-2.5f)*.43f+along*along*.067f+R(s)*.085f);
                int color = row%2==1 ? 0xb69f46 : 0xb9af57;
                for (int l=0; l<5; l++)
                    Frond(p,Radial(s+l*2.4f)*.17f,.11f+R(s+l)*.17f,.036f,color);
                Dab(p,.28f,.22f,.49f);
            }
        }

        private void Banks()
        {
            for (int i=0; i<228; i++)
            {
                int s = 163*i+131;
                float z = (i+R(s))*56/228-10;
                if (Mathf.Abs(z-10)<1.39f || Mathf.Abs(z-27)<1.72f || Mathf.Abs(z-18)<2.03f) continue;
                float t = Mathf.SmoothStep(0,1,Mathf.Max(-z,z-36)/6.5f);
                float offset = t*(.86f*Mathf.Sin(z*.174f)+.31f*Mathf.Sin(z*.29f));
                float x = 28-offset+(1.28f+.43f*R(s+2))*(i%2==0 ? 1 : -1);
                Vector3 p = Ground(x,z);
                float r = .092f+.27f*R(s+1);
                Rock(p,P(r,r*.83f,r*1.22f),s,Stone[s%Stone.Length]);
                Dab(p,r*1.62f,r*1.89f,.78f);
                if (i%3!=0) Grass(p+P(.12f,0,.21f),s,.37f+R(s+7)*.44f,true);
                if (i%3==0)
                {
                    Vector3 water = P(28-offset+(R(s+5)-.5f)*2,.008f,z);
                    Vector3 d = P(.027f,0,.25f+.48f*R(s+9));
                    Vector3 w = P(.047f,0,0);
                    Tri(water-w,water+d,water+w,Ink(0x7cc7bb),Ink(0x369891),Ink(0xb4e0c6));
                }
            }
            Flush("Worn cobbles and reed beds");
        }
    }
}

