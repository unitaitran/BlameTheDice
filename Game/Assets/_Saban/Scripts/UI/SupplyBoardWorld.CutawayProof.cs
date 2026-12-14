using Saban.Core;
using UnityEngine;

namespace Saban.UI
{
    internal sealed partial class SupplyBoardWorld
    {
        // Invoked only from the offline Củ Chi proof, never in a regular match.
        internal bool VerifyCutawayMotion(out string report)
        {
            report="Expected live Củ Chi cutaway with six pawns.";
            if(visualMap!=SupplyRoomRules.CuChiMap||view==null||state==null||
                state.Players.Length!=pawns.Length||!Grounded||flyingSeat>=0)return false;
            for(int i=0;i<pawns.Length;i++){
                if(nodes[i]<0||!pawns[i].gameObject.activeInHierarchy||leftLegs[i]==null||rightLegs[i]==null){
                    report=$"Missing live pawn or boot rig: seat={i} node={nodes[i]}";return false;
                }
            }

            int[] down={27,28,29,30,31,32,33},up={57,58,59,0,1,2,3};
            if(!VerifyCutawayGrade(down,-1,out var descent)){report=descent;return false;}
            if(!VerifyCutawayGrade(up,1,out var ascent)){report=ascent;return false;}

            int seat=state.Active;
            if(!SampleCutawayWalk(seat,down,up,out var gait)){report=gait;return false;}

            var oldView=view.transform.position;
            var oldRotation=view.transform.rotation;
            float oldRadius=galleryForkRadius;
            int seenPawns=0,seenForks=0;
            try{
                CameraAt(BoardCenter,true,1);
                for(int i=0;i<pawns.Length;i++){
                    // Head or torso visible to the wide camera without being behind the cutaway floor/rim.
                    bool seesPawn=CutawayVisible(PawnPoint(i,1.6f))||CutawayVisible(PawnPoint(i,.9f));
                    if(!seesPawn){report=$"Overview hides pawn at seat {i}, tile {nodes[i]}.";return false;}
                    seenPawns++;
                }

                for(int i=0;i<Squares.Length;i++){
                    if(!CutawayVisible(World(Squares[i],TileLift(i)+.12f))){
                        report=$"Overview scenery covers walking marker {i}.";return false;
                    }
                }
                foreach(int fork in new[]{4,13,21,32,41,50}){
                    var exits=SupplyRoomRules.Next(visualMap,fork,state.Round);
                    if(exits.Length<2){report=$"Expected a split at tile {fork}.";return false;}
                    var aim=FrameMuseumFork(fork,exits);
                    var offset=CloseOffset.normalized*galleryForkRadius;
                    view.transform.SetPositionAndRotation(aim+offset,Quaternion.LookRotation(-offset));
                    if(!CutawayVisible(World(Squares[fork],1.32f))){
                        report=$"Fork camera hides source pawn at tile {fork}.";return false;
                    }
                    foreach(int exit in exits){
                        var marker=Marker(exit)+Vector3.up*.45f;
                        var pin=view.WorldToViewportPoint(marker);
                        if(pin.x<.045f||pin.x>.955f||pin.y<.133f||pin.y>.965f||!CutawayVisible(marker)){
                            report=$"Fork {fork} cannot show/click marker {exit}; viewport {pin}.";return false;
                        }
                        seenForks++;
                    }
                }
            }finally{
                view.transform.SetPositionAndRotation(oldView,oldRotation);
                galleryForkRadius=oldRadius;
            }

            report=$"{descent}; {ascent}; {gait}; six pawns {seenPawns}/6; {Squares.Length} step centers, fork marker projections {seenForks}/12"+
                " (camera, floor and scenery triangles checked, not HUD pixels).";
            return true;
        }

        private bool VerifyCutawayGrade(int[] course,int direction,out string report)
        {
            int fromNode=course[0],toNode=course[course.Length-1];
            float start=World(Squares[fromNode],0).y,end=World(Squares[toNode],0).y;
            report=$"grade {fromNode}->{toNode} ({start:F2}->{end:F2})";
            if(Mathf.Abs(start+direction*2.2f)>.06f||Mathf.Abs(end-direction*2.2f)>.06f){
                report+=" does not use both floor elevations.";return false;
            }
            float previousY=start;
            for(int edge=1;edge<course.Length;edge++){
                int a=course[edge-1],b=course[edge];
                if(System.Array.IndexOf(SupplyRoomRules.AllNext(visualMap,a),b)<0){
                    report=$"Ramp edge {a}->{b} is missing in the walk graph.";return false;
                }
                float centerY=World(Squares[b],0).y;
                if(Mathf.Abs(centerY-SupplyGeometry.CuChiWalkHeight(b))>.055f){
                    report=$"Deck height mismatches the rule at {b}: {centerY:F3}";return false;
                }
                var route=new PawnRoute(BoardRoute(a,b));
                Vector2 previous=route.Sample(0);
                for(int k=1;k<=32;k++){
                    Vector2 sample=route.Sample(k/32f);
                    float y=World(sample,0).y;
                    float rise=y-previousY;
                    if(rise*direction<-.020f||Mathf.Abs(rise)>.55f*Vector2.Distance(sample,previous)+.025f){
                        report=$"Broken grade {a}->{b}, sample={k}, Y={previousY:F3}->{y:F3}.";return false;
                    }
                    previous=sample;previousY=y;
                }
            }
            return true;
        }

        private bool SampleCutawayWalk(int seat,int[] down,int[] up,out string report)
        {
            var root=pawns[seat];var rig=figures[seat];var left=leftLegs[seat];var right=rightLegs[seat];var hands=pawnHands[seat];
            var savedRoot=root.position;var savedRootRotation=root.rotation;
            var savedRig=rig.localPosition;var savedRigRotation=rig.localRotation;var savedRigScale=rig.localScale;
            var savedLeft=left.localPosition;var savedLeftRotation=left.localRotation;
            var savedRight=right.localPosition;var savedRightRotation=right.localRotation;
            var savedHands=hands==null?Quaternion.identity:hands.localRotation;
            var savedFrom=from[seat];var savedTo=to[seat];var savedRoute=motionRoutes[seat];
            int savedNode=nodes[seat],savedOrigin=origins[seat];
            float savedProgress=moved[seat],savedGait=gait[seat],savedScale=displayScale[seat];
            bool savedFollow=followRoad[seat],savedTeleport=teleported[seat];
            int frames=0;
            try{
                foreach(int[] course in new[]{down,up}){
                    bool leftLifted=false,rightLifted=false;
                    for(int edge=1;edge<course.Length;edge++){
                        int a=course[edge-1],b=course[edge];
                        origins[seat]=a;nodes[seat]=b;
                        from[seat]=PawnGround(a,0,0);to[seat]=PawnGround(b,0,0);
                        motionRoutes[seat]=new PawnRoute(BoardRoute(a,b));
                        root.position=from[seat];moved[seat]=0;followRoad[seat]=true;teleported[seat]=false;
                        var heading=(Squares[b]-Squares[a]).normalized;
                        float progress=-.001f;
                        for(int f=0;f<24;f++){
                            PosePawn(seat,WalkBeat/24f);frames++;
                            Vector3 position=root.position;
                            Vector2 xz=new(position.x,position.z);
                            float ahead=Vector2.Dot(xz-Squares[a],heading);
                            float lift=position.y-World(xz,0).y;
                            if(ahead<progress-.042f||lift<-.014f||lift>Mathf.Max(TileLift(a),TileLift(b))+.042f){
                                report=$"Pawn lost contact or reversed on ramp {a}->{b}, frame={f+1}, lift={lift:F3}";return false;
                            }
                            progress=ahead;
                            leftLifted|=left.localPosition.y-right.localPosition.y>.035f;
                            rightLifted|=right.localPosition.y-left.localPosition.y>.035f;
                        }
                        if((root.position-to[seat]).sqrMagnitude>.0001f){
                            report=$"Pawn did not reach ramp tile {b}.";return false;
                        }
                    }
                    if(!leftLifted||!rightLifted){
                        report=$"Ramp {course[0]}->{course[course.Length-1]} did not animate both boot phases.";
                        return false;
                    }
                }
                report=$"{frames} grounded motion samples over 12 links, both boot phases in each direction";
                return true;
            }finally{
                root.SetPositionAndRotation(savedRoot,savedRootRotation);
                rig.localPosition=savedRig;rig.localRotation=savedRigRotation;rig.localScale=savedRigScale;
                left.localPosition=savedLeft;left.localRotation=savedLeftRotation;
                right.localPosition=savedRight;right.localRotation=savedRightRotation;
                if(hands!=null)hands.localRotation=savedHands;
                from[seat]=savedFrom;to[seat]=savedTo;motionRoutes[seat]=savedRoute;
                nodes[seat]=savedNode;origins[seat]=savedOrigin;moved[seat]=savedProgress;gait[seat]=savedGait;displayScale[seat]=savedScale;
                followRoad[seat]=savedFollow;teleported[seat]=savedTeleport;
            }
        }

        private bool CutawayVisible(Vector3 target)
        {
            var screen=view.WorldToViewportPoint(target);
            if(screen.z<=view.nearClipPlane||screen.x<0||screen.x>1||screen.y<0||screen.y>1)return false;
            // The cutaway is a continuous, open mesh. Test terrain obstruction rather than physics (no floor collider).
            var cameraPosition=view.transform.position;
            for(int i=1;i<100;i++){
                var point=Vector3.Lerp(cameraPosition,target,i*.01f);
                if(point.y<World(new Vector2(point.x,point.z),0).y-.09f)return false;
            }
            return museumTerrain.MuseumSceneryVisible(cameraPosition,target);
        }
    }
}
