using System.Collections.Generic;
using Saban.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Saban.Combat
{
    // A purely visual layer. There are no colliders or independent scripts on the
    // plants; a batch of vertex-painted triangles shares a single shadowed material.
    public sealed partial class ValleyArt : MonoBehaviour
    {
        private static readonly Vector3 Up = Vector3.up;
        private readonly List<Mesh> owned = new List<Mesh>();
        private readonly List<Vector3> points = new List<Vector3>(32000);
        private readonly List<Vector3> normals = new List<Vector3>(32000);
        private readonly List<Color32> ink = new List<Color32>(32000);
        private readonly List<int> indices = new List<int>(48000);
        private Matrix4x4 pose = Matrix4x4.identity;
        private Material timber, earth;
        private Texture2D wash;
        private static Texture2D brush;
        private CombatMap map;
        private Color32[] mask;

        private static float R(int seed) => MeshBuilder.Hash(seed);
        private static Vector3 P(float x, float y, float z) => new Vector3(x,y,z);
        private static Vector3 At(Vector2 p, float height = 0) => P(p.x,height,p.y);
        private static Vector3 Radial(float a) => P(Mathf.Cos(a),0,Mathf.Sin(a));
        private static Color32 Ink(int c, float light = 1)
        {
            return new Color32((byte)Mathf.Min(255, (c >> 16)*light),
                (byte)Mathf.Min(255, ((c >> 8) & 255)*light), (byte)Mathf.Min(255, (c & 255)*light),255);
        }

        private void Tri(Vector3 a, Vector3 b, Vector3 c, Color32 ca, Color32 cb, Color32 cc)
        {
            a = pose.MultiplyPoint3x4(a); b = pose.MultiplyPoint3x4(b); c = pose.MultiplyPoint3x4(c);
            Vector3 n = Vector3.Cross(b-a,c-a).normalized;
            int s = points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            ink.Add(ca); ink.Add(cb); ink.Add(cc);
            indices.Add(s); indices.Add(s+1); indices.Add(s+2);
        }

        private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 ca, Color32 cb, Color32 cc, Color32 cd)
        {
            a = pose.MultiplyPoint3x4(a); b = pose.MultiplyPoint3x4(b);
            c = pose.MultiplyPoint3x4(c); d = pose.MultiplyPoint3x4(d);
            Vector3 n = Vector3.Cross(b-a,c-a).normalized;
            int s = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            normals.Add(n); normals.Add(n); normals.Add(n); normals.Add(n);
            ink.Add(ca); ink.Add(cb); ink.Add(cc); ink.Add(cd);
            indices.Add(s); indices.Add(s+1); indices.Add(s+2);
            indices.Add(s); indices.Add(s+2); indices.Add(s+3);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color) =>
            Face(a,b,c,d,color,color,color,color);

        private void Beam(Vector3 center, Vector3 size, int color, float yaw = 0, float pitch = 0, float tilt = 0)
        {
            Quaternion r = Quaternion.Euler(pitch,yaw,tilt);
            Vector3 x = r*Vector3.right*(size.x*.5f), z = r*Vector3.forward*(size.z*.5f);
            Vector3 down = r*Up*(size.y*.5f);
            Vector3 lo = center-down, hi = center+down;
            Color32 top = Ink(color,1.07f), side = Ink(color,.96f), dark = Ink(color,.74f);
            Quad(hi-x-z,hi-x+z,hi+x+z,hi+x-z,top);
            Quad(lo-x-z,lo+x-z,lo+x+z,lo-x+z,dark);
            Face(lo-x-z,hi-x-z,hi+x-z,lo+x-z,dark,side,side,dark);
            Face(lo+x+z,hi+x+z,hi-x+z,lo-x+z,dark,side,side,dark);
            Face(lo-x+z,hi-x+z,hi-x-z,lo-x-z,dark,side,side,dark);
            Face(lo+x-z,hi+x-z,hi+x+z,lo+x+z,dark,side,side,dark);
        }

        private void Twig(Vector3 a, Vector3 b, float radius, float end, int c, int count = 4, bool cap = false)
        {
            Quaternion q = Quaternion.FromToRotation(Up,b-a);
            Vector3 last = q*Vector3.right;
            Color32 dark = Ink(c,.70f), tip = Ink(c,1.15f);
            for (int i = 1; i <= count; i++)
            {
                Vector3 next = q*Radial(6.283185f*i/count);
                Face(a+last*radius,b+last*end,b+next*end,a+next*radius,dark,tip,tip,dark);
                if (cap) Tri(b,b+next*end,b+last*end,tip,tip,tip);
                last = next;
            }
        }

        // The jagged rim and the shadowed foot help the crags read against the grass.
        private void Rock(Vector3 root, Vector3 extent, int seed, int c, int count = 6)
        {
            Color32 bottom = Ink(c,.52f), rim = Ink(c,.93f), high = Ink(c,1.16f);
            Vector3 peak = root+Up*extent.y;
            Vector3 Ring(int i)
            {
                float jitter = R(seed+109*i);
                Vector3 radial = Radial(i*6.283185f/count + seed%13 + (jitter-.5f)*.30f);
                return Vector3.Scale(extent,radial)*(.80f+.24f*jitter);
            }
            Vector3 Top(Vector3 d,int i) =>
                root+d*(.61f+.31f*R(seed+19*i))+Up*(extent.y*(.59f+.32f*R(seed+91*i+27)));
            Vector3 prev = Ring(count-1), a = Top(prev,count-1);
            for (int i = 0; i < count; i++)
            {
                Vector3 next = Ring(i), b = Top(next,i);
                Face(root+prev-Up*.04f,a,b,root+next-Up*.04f,bottom,rim,rim,bottom);
                Tri(peak,b,a,high,rim,rim);
                prev = next; a = b;
            }
        }

        private Transform Flush(string title, bool casts = true, Transform owner = null, bool project = true)
        {
            pose = Matrix4x4.identity;
            if (casts && project) ProjectShade(owner != null ? owner.localPosition : Vector3.zero);
            var mesh = new Mesh { name = title, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(ink);
            mesh.SetTriangles(indices,0);
            points.Clear(); normals.Clear(); ink.Clear(); indices.Clear();
            return Attach(mesh,timber,casts,owner);
        }

        private Transform Attach(Mesh mesh, Material material, bool casts, Transform owner)
        {
            owned.Add(mesh);
            mesh.UploadMeshData(true);
            var part = new GameObject(mesh.name);
            part.transform.SetParent(owner != null ? owner : transform,false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.receiveShadows = true;
            renderer.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return part.transform;
        }

        public static ValleyArt Paint(Transform root, CombatMap map, Shader shader)
        {
            var layer = new GameObject("Woodland - scenery only");
            layer.transform.SetParent(root,false);
            var art = layer.AddComponent<ValleyArt>();
            art.map = map;
            art.Initialise(shader);
            art.Approaches();
            art.Hilltops();
            art.Banks();
            art.Forest();
            art.Village();
            return art;
        }

        public void Finish()
        {
            Terrain();
            projected.Clear(); projected.TrimExcess();
            // Release construction scratch space even if this match stays open for hours.
            points.TrimExcess(); normals.TrimExcess(); indices.TrimExcess(); ink.TrimExcess();
        }

        private void OnDestroy()
        {
            foreach (var mesh in owned) if (mesh != null) Destroy(mesh);
            if (wash != null) Destroy(wash);
            if (timber != null) Destroy(timber);
            if (earth != null) Destroy(earth);
        }
    }
}
