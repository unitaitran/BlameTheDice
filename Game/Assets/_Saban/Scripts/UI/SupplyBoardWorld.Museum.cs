using Saban.Core;
using Saban.Combat;
using Saban.Visuals;
using UnityEngine;

namespace Saban.UI
{
    internal sealed partial class SupplyBoardWorld
    {
        private static readonly Vector2[] MuseumCells=BuildSquares(SupplyRoomRules.CuChiMap);
        private readonly System.Collections.Generic.Dictionary<(int,int),Vector2[]> museumPaths=new();
        private ValleyArt museumTerrain;
        private bool Museum=>visualMap==SupplyRoomRules.CuChiMap;

        private void EnsureMuseum()
        {
            if(Museum&&museumTerrain==null){
                var links=new int[Squares.Length][];
                var grades=new float[Squares.Length];
                var themes=new int[Squares.Length];
                for(int i=0;i<links.Length;i++){
                    links[i]=SupplyRoomRules.AllNext(visualMap,i);
                    grades[i]=SupplyGeometry.CuChiWalkHeight(i);
                    themes[i]=SupplyRoomRules.DeskTheme(visualMap,i);
                }
                museumTerrain=ValleyArt.PaintMuseum(transform,Resources.Load<Shader>("SabanMuseum"),
                    Squares,grades,links,themes,BoardRoute);
            }
            if(museumTerrain!=null) museumTerrain.gameObject.SetActive(Museum);
        }

        private void MuseumSpace(MeshBuilder mesh,int node,Vector3 p)
        {
            int desk=SupplyRoomRules.DeskTheme(visualMap,node);
            int kind=desk==0?SupplyRoomRules.ArchiveAt(visualMap,node):desk;
            Color32 rim=kind switch {
                1=>new Color32(153,226,151,255),2=>new Color32(255,199,112,255),_=>new Color32(220,176,250,255)};
            Color32 inside=kind switch {
                1=>new Color32(40,100,72,255),2=>new Color32(136,70,34,255),_=>new Color32(87,58,117,255)};
            var ink=new Color32(44,45,45,255);
            var cream=new Color32(255,246,210,255);
            float size=TileScale(node),height=TileLift(node);
            if(desk!=0){
                // A square museum lectern, recessed writing surface and brass front lip.
                mesh.Box(ink,p+Vector3.up*.044f,new Vector3(1.93f,.089f,1.79f));
                mesh.Box(rim,p+Vector3.up*.11f,new Vector3(1.89f,.062f,1.73f));
                mesh.Box(inside,p+Vector3.up*.145f,new Vector3(1.63f,.026f,1.50f));
                mesh.Box(cream,p+new Vector3(0,.168f,-.682f),new Vector3(.80f,.02f,.056f));
            }else{
                mesh.Cylinder(ink,p+Vector3.up*.004f,size*1.34f,.016f,18);
                mesh.Cylinder(rim,p+Vector3.up*.02f,size*1.26f,.009f,18);
                mesh.Cylinder(inside,p+Vector3.up*.029f,size*1.065f,.011f,18);
            }
            float scale=desk==0?size*1.31f:1.04f;
            var at=p+Vector3.up*(height+.014f);
            void Bar(float x,float z,float w,float h,float turn=0)=>
                mesh.Box(cream,at+new Vector3(x,0,z)*scale,new Vector3(w*scale,.018f,h*scale),Quaternion.Euler(0,turn,0),0);
            if(kind==1){
                Bar(0,-.31f,.077f,.31f);
                for(int k=-2;k<=2;k++){
                    float a=k*.606f;
                    var center=at+new Vector3(Mathf.Sin(a)*.31f,0,Mathf.Cos(a)*.31f-.176f)*scale;
                    var q=Quaternion.Euler(0,k*34.7f,0);
                    var leaf=q*Vector3.forward*.321f*scale;
                    var side=q*Vector3.right*.091f*scale;
                    mesh.Quad(cream,center-leaf,center-side,center+leaf,center+side);
                }
            }else if(kind==2){
                Bar(0,.05f,1.02f,.122f);Bar(0,-.162f,.84f,.105f);Bar(0,-.342f,.66f,.107f);
                Bar(-.396f,-.14f,.095f,.47f,-23);Bar(.396f,-.14f,.095f,.47f,23);
                Bar(0,.372f,.37f,.09f);Bar(-.23f,.245f,.095f,.36f,27);Bar(.23f,.245f,.095f,.36f,-27);
            }else{
                Bar(0,-.404f,.66f,.106f);Bar(0,-.286f,.42f,.14f);
                Bar(-.241f,-.002f,.073f,.46f,-9);Bar(.241f,-.002f,.073f,.46f,9);
                Bar(0,.235f,.58f,.102f);Bar(0,.346f,.281f,.125f);
                Bar(0,-.022f,.143f,.217f,17);
            }
        }

        // Fit a frustum to the full bend including the two destination tags. Solve
        // the left/right plane constraints separately to avoid over-zooming a
        // diagonal junction (the near and far points are at different depths).
        private Vector3 FrameMuseumFork(int origin,int[] exits)
        {
            var rot=Quaternion.LookRotation(-CloseOffset);
            var inverse=Quaternion.Inverse(rot);
            var pivot=World(Squares[origin],0);
            float aperture=Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
            float h=aperture*Mathf.Min(view.aspect,16f/9)*.828f;
            float v=aperture*Mathf.Min(1,view.aspect*9/16)*.714f;
            float left=0,right=0,top=0,bottom=0,near=0,far=0;
            void Sample(Vector3 p){
                Vector3 q=inverse*(p-pivot);
                left=Mathf.Min(left,q.x+q.z*h);right=Mathf.Max(right,q.x-q.z*h);
                bottom=Mathf.Min(bottom,q.y+q.z*v);top=Mathf.Max(top,q.y-q.z*v);
                near=Mathf.Min(near,q.z);far=Mathf.Max(far,q.z);
            }
            Sample(pivot+Vector3.up*2);
            foreach(int exit in exits){
                var path=BoardRoute(origin,exit);
                for(int k=0;k<path.Length;k+=4)Sample(World(path[k],0));
                Sample(World(Squares[exit],0));
                Sample(World(Squares[exit],2.75f));
            }
            float mid=(near+far)*.5f;
            galleryForkRadius=Mathf.Max(CloseOffset.magnitude,mid+Mathf.Max(
                (right-left+2.84f)/(2*h),(top-bottom+2.30f)/(2*v)));
            return pivot+rot*new Vector3((left+right)*.5f,(bottom+top)*.5f,mid);
        }

        private int museumBranch=-1;
        private bool MuseumCrossing=>Museum&&museumBranch>=0;
        private void MuseumTrack(int seat,ref Vector3 aim)
        {
            // Retain the fork's shot while the active pawn runs the chosen curve.
            // The normal close camera eases back in after reaching the destination.
            int from=origins[seat],to=nodes[seat];
            museumBranch=from>=0&&moved[seat]<1f&&followRoad[seat]&&to!=(from+1)%Squares.Length?from:-1;
            if(MuseumCrossing)aim=FrameMuseumFork(from,SupplyRoomRules.AllNext(visualMap,from));
        }
    }
}
