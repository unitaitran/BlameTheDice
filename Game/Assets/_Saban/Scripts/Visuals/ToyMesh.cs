using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Saban.Visuals
{
    // One indexed, vertex-painted mesh per animated part. Coordinates face +Z.
    internal sealed class ToyMesh
    {
        private static Material vinyl;
        private readonly List<Vector3> positions = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Color32> paint = new List<Color32>();
        private readonly List<int> triangles = new List<int>();
        private readonly int detail;

        public ToyMesh(int detail = 20) => this.detail = detail;
        public static Color32 Ink(int rgb, byte gloss = 36) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, gloss);
        public static int Rgb(Color32 color) => (color.r << 16) | (color.g << 8) | color.b;

        private void Vertex(Vector3 p, Vector3 n, Color32 color)
        {
            positions.Add(p);
            normals.Add(n);
            paint.Add(color);
        }

        private void Tri(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        private void Band(int start, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int a = start + i, b = start + (i + 1) % count;
                Tri(a, a + count, b);
                Tri(b, a + count, b + count);
            }
        }

        private static float Power(float v, float p) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), p);

        // Rounded superellipsoids, including flattened patches and soft-cornered satchels.
        public void Puff(int color, float x, float y, float z, float rx, float ry, float rz,
            float tilt = 0, float round = 1, byte gloss = 36, float yaw = 0, float pitch = 0, float floor = -1)
        {
            var centre = new Vector3(x,y,z);
            var rotation = Quaternion.Euler(pitch,yaw,tilt);
            int n = Mathf.Max(8, detail * (Mathf.Max(rx,ry,rz) > .46f ? 2 : 1));
            if (Mathf.Max(rx,ry,rz) < .07f) n = Mathf.Min(n, 12);
            int rows = n / 2;
            Color32 tint = Ink(color,gloss);
            for (int j = 0; j <= rows; j++)
            {
                float angle = Mathf.PI * (j / (float)rows - .5f);
                float h = Mathf.Sin(angle), r = Mathf.Max(0, Mathf.Cos(angle));
                // Flatten the underside of a hat so it rests on its band, above the fringe.
                float height = Mathf.Max(floor,Power(h,round));
                int start = positions.Count;
                for (int k = 0; k < n; k++)
                {
                    float lon = 2 * Mathf.PI * k / n;
                    float u = r * Mathf.Cos(lon), v = r * Mathf.Sin(lon);
                    Vector3 offset = new Vector3(rx * Power(u,round), ry * height, rz * Power(v,round));
                    Vector3 normal = new Vector3(Power(u,2-round)/rx, Power(h,2-round)/ry, Power(v,2-round)/rz);
                    if (Power(h,round) < floor) normal = Vector3.down;
                    Vertex(centre + rotation * offset, rotation * normal.normalized, tint);
                }
                if (j > 0) Band(start - n,n);
            }
        }

        public void Dot(int color, float x, float y, float z, float r, byte gloss = 45) =>
            Puff(color,x,y,z,r,r,r,gloss:gloss);

        // Soft rolled lips on hats, straps, drum rims and handles.
        public void Rod(int color, Vector3 a, Vector3 b, float radius, float end = -1, byte gloss = 36)
        {
            if (end < 0) end = radius;
            Vector3 axis = b-a;
            float length = axis.magnitude;
            if (length < .0001f) return;
            var rotation = Quaternion.FromToRotation(Vector3.up,axis);
            int n = radius > .4f ? detail*2 : radius < .04f ? 8 : detail;
            float bevel = Mathf.Min(length*.32f, Mathf.Min(radius,end)*.25f, .025f);
            int start = positions.Count;
            void Ring(float r, float height, float vertical, float outward)
            {
                for (int i = 0; i < n; i++)
                {
                    float t = 2 * Mathf.PI * i/n;
                    Vector3 radial = new Vector3(Mathf.Cos(t),0,Mathf.Sin(t));
                    Vertex(a + rotation * (radial*r + Vector3.up*height),
                        rotation * (radial*outward + Vector3.up*vertical).normalized,Ink(color,gloss));
                }
            }
            Ring(radius-bevel,0,-1,0);
            Ring(radius,bevel,(radius-end)/length,1);
            Ring(end,length-bevel,(radius-end)/length,1);
            Ring(end-bevel,length,1,0);
            for (int i = 0; i < 3; i++) Band(start+i*n,n);
            int top = start + 3*n;
            for (int i = 1; i < n-1; i++)
            {
                Tri(start,start+i,start+i+1);
                Tri(top,top+i+1,top+i);
            }
        }

        public void Path(int color, float radius, params Vector3[] knots)
        {
            for (int i = 0; i < knots.Length; i++)
            {
                var p = knots[i];
                Dot(color,p.x,p.y,p.z,radius);
                if (i != 0) Rod(color,knots[i-1],p,radius);
            }
        }

        // A swept, tapered quadratic curve for locks of hair, ribbons and leaves.
        public void Curl(int color, Vector3 a, Vector3 b, Vector3 c, float width, float depth)
        {
            int steps = detail < 12 ? 5 : 14;
            for (int j = 0; j <= steps; j++)
            {
                float t = j/(float)steps;
                Vector3 u = Vector3.Lerp(a,b,t), v = Vector3.Lerp(b,c,t);
                Vector3 p = Vector3.Lerp(u,v,t);
                Vector3 side = Vector3.Cross(v-u,Vector3.forward).normalized;
                float size = Mathf.Sqrt(Mathf.Max(.0001f,1-t*t));
                int first = positions.Count;
                for (int i = 0; i < steps; i++)
                {
                    float angle = 2*Mathf.PI*i/steps;
                    Vector3 x = side*Mathf.Cos(angle), z = Vector3.forward*Mathf.Sin(angle);
                    Vertex(p + size*(x*width+z*depth),(x*depth+z*width).normalized,Ink(color,60));
                }
                if (j > 0) Band(first-steps,steps);
            }
        }

        public void Smile(float width, float height)
        {
            // Form a crescent on the curved face, with a thin line of teeth and a pink tongue.
            const int segments = 24;
            for (int i=0;i<=segments;i++)
            {
                float t = 2f*i/segments-1;
                float arc = 1-t*t;
                float top = 1.43f-.028f*arc;
                float bottom = 1.43f-height*Mathf.Sqrt(arc);
                float tooth = Mathf.Lerp(top,bottom,.23f), tongue = Mathf.Lerp(top,bottom,.65f+.32f*t*t);
                void Stripe(int tint, float y1, float y2)
                {
                    Vector3 Corner(float y) => new Vector3(width*t,y,.543f + .51f*(y-1.43f)-.014f*t*t);
                    int id = positions.Count;
                    Vertex(Corner(y1),Vector3.forward,Ink(tint,0));
                    Vertex(Corner(y2),Vector3.forward,Ink(tint,0));
                    if (i==0) return;
                    Tri(id-6,id-5,id);
                    Tri(id,id-5,id+1);
                }
                Stripe(0xfff8ec,top,tooth);
                Stripe(0x702438,tooth,tongue);
                Stripe(0xfc7076,tongue,bottom);
            }
        }

        public void Flag(int color, Vector3 corner)
        {
            const int segments = 16;
            for (int i = 0; i <= segments; i++)
            {
                float t = i/(float)segments, wave = t*6.28f;
                Vector3 p = corner + new Vector3(.61f*t,.047f*Mathf.Sin(wave),.081f*Mathf.Sin(wave));
                Vector3 n = new Vector3(-.83f*Mathf.Cos(wave),0,1).normalized;
                int k = positions.Count;
                Vertex(p,n,Ink(color));
                Vertex(p+Vector3.up*.42f,n,Ink(color));
                if (i == 0) continue;
                Tri(k-2,k,k+1);
                Tri(k-2,k+1,k-1);
                Tri(k-2,k+1,k);
                Tri(k-2,k-1,k+1);
            }
        }

        public void Star(int color, float x, float y, float z, float r, int rays = 5)
        {
            int first = positions.Count;
            Vertex(new Vector3(x,y,z+.19f*r),Vector3.forward,Ink(color));
            for (int i = 0; i < 2*rays; i++)
            {
                float a = Mathf.PI * i/rays;
                float d = i%2 == 0 ? r : r*(rays == 4 ? .33f : .49f);
                Vector3 v = new Vector3(-Mathf.Sin(a),Mathf.Cos(a),0);
                Vertex(new Vector3(x,y,z) + d*v,(Vector3.forward + v*.26f).normalized,Ink(color));
                Tri(first,first+1+i,first+1+(i+1)%(rays*2));
            }
        }

        public void Background(int bottom, int top, float z)
        {
            int first = positions.Count;
            Vertex(new Vector3(-4,-.6f,z), Vector3.forward,Ink(bottom,0));
            Vertex(new Vector3(4,-.6f,z), Vector3.forward,Ink(bottom,0));
            Vertex(new Vector3(4,3,z), Vector3.forward,Ink(top,0));
            Vertex(new Vector3(-4,3,z), Vector3.forward,Ink(top,0));
            Tri(first,first+1,first+2);
            Tri(first,first+2,first+3);
        }

        public Transform Emit(string name, Transform parent, Vector3 pivot = default)
        {
            if (vinyl == null) vinyl = new Material(Resources.Load<Shader>("SabanVinyl")) { name = "Toy enamel" };
            var root = new GameObject(name).transform;
            root.SetParent(parent,false);
            root.localPosition = pivot;
            for (int i = 0; i < positions.Count; i++) positions[i] -= pivot;
            var mesh = new Mesh { name = name, indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(paint);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateBounds();
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = vinyl;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            root.gameObject.AddComponent<ToyMeshOwner>();
            return root;
        }
    }
}
