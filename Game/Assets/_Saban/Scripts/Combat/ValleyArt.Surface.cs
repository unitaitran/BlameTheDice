using UnityEngine;

namespace Saban.Combat
{
    public sealed partial class ValleyArt
    {
        // Linear texture, 12 samples/m in the immediate play area only. The exterior
        // uses metre-scale tiled pigment, not a second huge unique texture.
        private int Density=>tidal?8:muongThanh?9:12;
        private int Width=>(tidal?128:muongThanh?132:80)*Density;
        private int Height=>(tidal?128:muongThanh?112:60)*Density;
        private float WashX=>tidal?64f:muongThanh?34f:12f;
        private float WashZ=>tidal?64f:muongThanh?26f:12f;
        private const int Glade = 1, Shade = 2;

        private void Initialise(Shader shader)
        {
            mask = new Color32[Width*Height];
            if (brush == null)
            {
                const int size = 256;
                var pixels = new Color32[size*size];
                // Simple wrapping value noise. The four layers span leaves, grit and
                // pigment; hardware mipmaps damp the finer marks in the distance.
                byte Noise(int x,int z,int stride)
                {
                    int w = size/stride;
                    int i = x/stride, j = z/stride;
                    float dx = (x%stride)/(float)stride, dz = (z%stride)/(float)stride;
                    float N(int a,int b) => R((a%w)+(b%w)*w+stride*102401);
                    float h = Mathf.Lerp(Mathf.Lerp(N(i,j),N(i+1,j),dx),
                        Mathf.Lerp(N(i,j+1),N(i+1,j+1),dx),dz);
                    return (byte)(255*h);
                }
                for (int z=0; z<size; z++)
                for (int x=0; x<size; x++)
                    pixels[z*size+x] = new Color32(Noise(x,z,6),Noise(x,z,3),Noise(x,z,2),(byte)(255*R(z*size+x)));
                brush = new Texture2D(size,size,TextureFormat.RGBA32,true,true)
                    { name = "Valley pigment", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                brush.SetPixels32(pixels);
                brush.Apply(true,true);
            }
            timber = new Material(shader) { name = "Painted wood, grass and stone" };
            timber.SetTexture("_Brush",brush);
            earth = new Material(timber) { name = "Worn tracks and river banks" };
            earth.SetFloat("_Ground",1);
        }

        private void Dab(Vector3 p, float rx, float rz, float value, int channel = Shade)
        {
            float cx = (p.x+WashX)*Density-.5f, cz = (p.z+WashZ)*Density-.5f;
            rx *= Density; rz *= Density;
            int left = Mathf.Max(0,Mathf.FloorToInt(cx-rx)), right = Mathf.Min(Width-1,Mathf.CeilToInt(cx+rx));
            int bottom = Mathf.Max(0,Mathf.FloorToInt(cz-rz)), top = Mathf.Min(Height-1,Mathf.CeilToInt(cz+rz));
            for (int z=bottom; z<=top; z++)
            for (int x=left; x<=right; x++)
            {
                float dx = (x-cx)/rx, dz = (z-cz)/rz;
                float weight = 1-dx*dx-dz*dz;
                if (weight <= 0) continue;
                int i = z*Width+x;
                byte v = (byte)(value*255*(channel == Shade ? weight*weight : weight));
                if (channel == Shade && mask[i].b < v) mask[i].b = v;
                if (channel == Glade && mask[i].g < v) mask[i].g = v;
            }
        }

        private void Trail(Vector2 a, Vector2 b, float width)
        {
            float radius = width*1.56f;
            Vector2 lo = (Vector2.Min(a,b)+new Vector2(WashX-radius,WashZ-radius))*Density;
            Vector2 hi = (Vector2.Max(a,b)+new Vector2(WashX+radius,WashZ+radius))*Density;
            Vector2 d = b-a;
            float inv = 1/Mathf.Max(.0001f,d.sqrMagnitude);
            for (int z=Mathf.Max(0,(int)lo.y); z<Height && z<hi.y; z++)
            for (int x=Mathf.Max(0,(int)lo.x); x<Width && x<hi.x; x++)
            {
                Vector2 p = new Vector2((x+.5f)/Density-WashX,(z+.5f)/Density-WashZ)-a;
                float dist = (p-d*Mathf.Clamp01(Vector2.Dot(d,p)*inv)).magnitude;
                if (dist > radius) continue;
                byte v = (byte)(255*(1-dist/radius));
                if (mask[z*Width+x].r < v) mask[z*Width+x].r = v;
            }
        }

        private float Ridge(int x, int z)
        {
            if(museum) return MuseumHeight(x,z);
            if(gallery) return GardenHeight(x,z);
            if(tidal) return TidalHeight(x,z);
            if(muongThanh) return MuongThanhHeight(x,z);
            int edge = Mathf.Max(Mathf.Max(-x,x-56),Mathf.Max(-z,z-36));
            if (edge<=1) return -.012f;
            float rim = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,19,edge));
            float river = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.9f,6,Mathf.Abs(x-28)));
            float hills = Mathf.PerlinNoise(x*.037f+9,z*.048f+17);
            float spurs = Mathf.PerlinNoise(x*.111f+28,z*.136f+51);
            return -.012f+river*rim*(.36f+7.9f*hills+1.55f*spurs);
        }

        // Same two triangles as the field mesh, so roots stay planted even on slopes.
        private Vector3 Ground(float x,float z)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(z);
            float u=x-i, v=z-j;
            float y = u+v <= 1
                ? Ridge(i,j)*(1-u-v)+Ridge(i+1,j)*u+Ridge(i,j+1)*v
                : Ridge(i+1,j+1)*(u+v-1)+Ridge(i,j+1)*(1-u)+Ridge(i+1,j)*(1-v);
            return P(x,y,z);
        }

        // The sun angle never changes on this field. Bake a soft projected silhouette
        // of the permanent scenery into the spare alpha channel. This anchors roofs,
        // trunks and rock edges beyond the realtime shadow cascade as well. No moving
        // units or switchable bridge parts are ever included.
        private readonly System.Collections.Generic.List<Vector2> projected =
            new System.Collections.Generic.List<Vector2>(32000);
        private void ProjectShade(Vector3 offset)
        {
            projected.Clear();
            for (int i=0; i<points.Count; i++)
            {
                Vector3 p = points[i]+offset;
                float outside = tidal?Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z))-52:Mathf.Max(Mathf.Abs(p.x-28)-28, Mathf.Abs(p.z-18)-18);
                if (outside > (muongThanh?42:16)) { projected.Add(new Vector2(-999,-999)); continue; }
                float altitude = museum?Mathf.Max(0,p.y-MuseumRoadY(new Vector2(p.x,p.z))):gallery?Mathf.Max(0,p.y-GalleryRoadY(new Vector2(p.x,p.z))):tidal?Mathf.Max(0,p.y-TideBench(p.x,p.z)):Mathf.Max(0,p.y-3.06f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,19,outside)));
                projected.Add(new Vector2((p.x+WashX-.51f*altitude)*Density-.5f,
                    (p.z+WashZ+.823f*altitude)*Density-.5f));
            }
            for (int i=0; i<indices.Count; i+=3)
            {
                Vector2 a=projected[indices[i]], b=projected[indices[i+1]], c=projected[indices[i+2]];
                if (a.x < -900 || b.x < -900 || c.x < -900) continue;
                Vector2 u=b-a, v=c-a;
                if (u.x*v.y-u.y*v.x >= -.04f) continue;
                int loX=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x))));
                int hiX=Mathf.Min(Width-1,Mathf.FloorToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))));
                int loZ=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y))));
                int hiZ=Mathf.Min(Height-1,Mathf.FloorToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))));
                if (loX>hiX || loZ>hiZ) continue;
                for (int z=loZ; z<=hiZ; z++)
                {
                    float aa = u.x*(z-a.y)-u.y*(loX-a.x);
                    float bb = (c.x-b.x)*(z-b.y)-(c.y-b.y)*(loX-b.x);
                    float cc = v.y*(loX-c.x)-v.x*(z-c.y);
                    for (int x=loX; x<=hiX; x++)
                    {
                        if (aa<=0 && bb<=0 && cc<=0) mask[z*Width+x].a=255;
                        aa-=u.y; bb-=c.y-b.y; cc+=v.y;
                    }
                }
            }
        }

        private void Terrain()
        {
            wash = new Texture2D(Width,Height,TextureFormat.RGBA32,true,true)
                { name="Approach map and contact shade", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear };
            wash.SetPixels32(mask);
            wash.Apply(true,true);
            earth.SetTexture("_Wash",wash);
            mask = null;
            // One-metre patches at the hills. Continue far enough to fill the widest
            // desktop framing, including a fully zoomed out, corner-panned camera.
            const int rim=12;
            int xMin=tidal?-64:muongThanh?-42:-25,xMax=tidal?64:muongThanh?104:81;
            int zMin=tidal?-64:muongThanh?-36:-25,zMax=tidal?64:muongThanh?96:61;
            int w=xMax-xMin+rim*2,h=zMax-zMin+rim*2;
            int Axis(int k,int lo,int hi)=>k<lo?lo+(k-lo)*(tidal?12:5):k>hi?hi+(k-hi)*(tidal?12:5):k;
            var vertices = new Vector3[(w+1)*(h+1)];
            var triangles = new int[w*h*6];
            int t=0;
            for (int j = 0; j<=h; j++)
            for (int i = 0; i<=w; i++)
            {
                int a = i+j*(w+1), b=a+1, c=a+w+1;
                int x=Axis(xMin+i-rim,xMin,xMax),z=Axis(zMin+j-rim,zMin,zMax);
                vertices[a] = P(x,Ridge(x,z),z);
                if (i==w || j==h) continue;
                triangles[t++]=a; triangles[t++]=c; triangles[t++]=b;
                triangles[t++]=b; triangles[t++]=c; triangles[t++]=c+1;
            }
            var land = new Mesh {name=museum?"Museum garden and cutaway floor":tidal?"Tidal terraces and marsh":"Valley and outer ridges", vertices=vertices, triangles=triangles};
            land.RecalculateNormals();
            Attach(land,earth,false,null);
        }
    }
}
