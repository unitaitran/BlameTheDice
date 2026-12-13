using Saban.Combat;
using Saban.Core;
using Saban.Visuals;
using UnityEngine;

namespace Saban.UI
{
    internal sealed partial class SupplyBoardWorld
    {
        // Visual interpolation only. SupplySession remains authoritative for stepping, rolls and item use.
        private const float WalkBeat=.385f;
        private readonly Transform[] leftLegs=new Transform[6], rightLegs=new Transform[6], pawnHands=new Transform[6];
        private readonly float[] formationScale=new float[6], displayScale=new float[6], gait=new float[6];
        private readonly PawnRoute[] motionRoutes=new PawnRoute[6];

        private sealed class PawnRoute
        {
            private readonly Vector2[] points;
            private readonly float[] distances;
            private readonly float length;
            internal PawnRoute(Vector2[] path)
            {
                points=path;distances=new float[path.Length];
                for(int i=1;i<path.Length;i++)distances[i]=distances[i-1]+Vector2.Distance(path[i-1],path[i]);
                length=distances[path.Length-1];
            }
            internal Vector2 Sample(float t)
            {
                float distance=t*length;
                int i=1;
                while(i<points.Length-1&&distances[i]<distance)i++;
                return Vector2.Lerp(points[i-1],points[i],Mathf.InverseLerp(distances[i-1],distances[i],distance));
            }
        }

        private void CachePawnRig(int i)
        {
            leftLegs[i]=figures[i].Find("Board leg L");
            rightLegs[i]=figures[i].Find("Board leg R");
            pawnHands[i]=figures[i].Find("Board hands");
        }

        private Vector3 PawnGround(int tile,float x,float z)
        {
            var center=Squares[tile];
            var offset=center+new Vector2(x,z);
            // The special tile is a flat platform. Outside that footprint, follow the actual ground/deck.
            if(TileLift(tile)>.05f&&new Vector2(x,z).sqrMagnitude<Mathf.Pow(1.12f*TileScale(tile),2))
                return World(center,TileLift(tile))+new Vector3(x,0,z);
            return World(offset,Mathf.Min(TileLift(tile),.055f));
        }

        private float MotionEase(float p)
        {
            // Short ease phases leave most of the stride running at a consistent speed.
            const float edge=.18f;
            if(p<edge)return p*p/(2*edge*(1-edge));
            if(p>1-edge){float q=1-p;return 1-q*q/(2*edge*(1-edge));}
            return (p-edge*.5f)/(1-edge);
        }

        private void UpdatePawnMotion(float dt)
        {
            for(int i=0;i<pawns.Length;i++)if(nodes[i]>=0)PosePawn(i,dt);
        }

        private void PosePawn(int i,float dt)
        {
            var root=pawns[i];
            float p=moved[i]=Mathf.Min(1,moved[i]+dt/WalkBeat), t=MotionEase(p);
            float relocate=1f;
            Vector3 at=Vector3.Lerp(from[i],to[i],t);
            Vector3 facing=to[i]-from[i];
            if(motionRoutes[i]!=null&&t<1){
                var road=motionRoutes[i];
                Vector2 d=road.Sample(t), start=road.Sample(0), end=road.Sample(1);
                Vector2 tangent=road.Sample(Mathf.Min(1,t+.065f))-road.Sample(Mathf.Max(0,t-.025f));
                facing=new Vector3(tangent.x,0,tangent.y);
                Vector3 lane=Vector3.Lerp(from[i]-World(start,0),to[i]-World(end,0),t);
                if(Gallery||Museum)lane*=1-.40f*Mathf.Sin(t*Mathf.PI);
                else if(visualMap!=SupplyRoomRules.BachDangMap && Mathf.Abs(d.y-18)<1.1f&&Mathf.Abs(d.x-28)<3.2f)lane.z*=.54f;
                // Blend off the start lip and back onto the destination lip only near either end.
                Vector2 shifted=d+new Vector2(lane.x,lane.z);
                float liftA=from[i].y-World(new Vector2(from[i].x,from[i].z),0).y;
                float liftB=to[i].y-World(new Vector2(to[i].x,to[i].z),0).y;
                float lift=Mathf.Lerp(Mathf.Max(0,liftA),.018f,Mathf.SmoothStep(0,1,t/.15f))+
                    (Mathf.Max(0,liftB)-.018f)*Mathf.SmoothStep(0,1,(t-.83f)/.17f);
                at=World(shifted,lift);
            }else if(teleported[i]&&p<1){
                at=p<.50f?from[i]:to[i];
                relocate=Mathf.SmoothStep(.04f,1f,Mathf.Abs(p-.50f)*2f);
            }
            if(flyingSeat==i){at=root.position;relocate=1;}
            var delta=at-root.position;delta.y=0;
            root.position=at;
            facing.y=0;
            var look=p<1&&!teleported[i]&&facing.sqrMagnitude>.0025f?Quaternion.LookRotation(facing):Quaternion.Euler(0,200+i*9,0);
            root.rotation=Quaternion.Slerp(root.rotation,look,1-Mathf.Exp(-(p<1?18f:4.7f)*dt));

            float speed=delta.magnitude/Mathf.Max(.001f,dt);
            float wanted=teleported[i]||flyingSeat==i?0:Mathf.Clamp01(speed/4f);
            gait[i]=Mathf.Lerp(gait[i],wanted,1-Mathf.Exp(-19f*dt));
            float step=t*Mathf.PI*(followRoad[i]?4f:2f);
            float swing=Mathf.Sin(step)*gait[i], roll=Mathf.Cos(step)*gait[i];
            // Legs counter-swing, lifting only the forward foot. Small torso compression sells the footfall.
            if(leftLegs[i]!=null&&rightLegs[i]!=null){
                leftLegs[i].localRotation=Quaternion.Euler(swing*22f,0,0);
                rightLegs[i].localRotation=Quaternion.Euler(-swing*22f,0,0);
                leftLegs[i].localPosition=new Vector3(-.184f,.51f+Mathf.Max(0,swing)*.11f,0);
                rightLegs[i].localPosition=new Vector3(.184f,.51f+Mathf.Max(0,-swing)*.11f,0);
            }
            var rig=figures[i];
            float breath=Mathf.Sin(Time.unscaledTime*2.8f+i);
            rig.localPosition=Vector3.up*(gait[i]*.04f*Mathf.Abs(Mathf.Sin(step))+.009f*(1-gait[i])*breath);
            rig.localRotation=Quaternion.Euler(4*gait[i],0,2.6f*roll);
            displayScale[i]=Mathf.Lerp(displayScale[i],formationScale[i],1-Mathf.Exp(-14f*dt));
            rig.localScale=Vector3.one*(displayScale[i]*relocate);
            if(pawnHands[i]!=null)pawnHands[i].localRotation=Quaternion.Euler(-swing*7,0,-roll*3);

        }

        internal bool ReadyForPawnMotionProof
        {
            get
            {
                int seat=state.Active;
                return state.Players.Length>0&&nodes[seat]>=0&&flyingSeat<0&&
                    leftLegs[seat]!=null&&rightLegs[seat]!=null&&moved[seat]>=1;
            }
        }

        internal bool VerifyPawnMotion(out string proof)
        {
            int seat=state.Active;
            proof=$"Pawn not ready: players={state.Players.Length} seat={seat} node={nodes[seat]} flight={flyingSeat} "+
                $"left={leftLegs[seat]!=null} right={rightLegs[seat]!=null} progress={moved[seat]:F3}";
            if(!ReadyForPawnMotionProof)return false;
            int start=nodes[seat];
            var links=SupplyRoomRules.AllNext(visualMap,start);
            if(links.Length==0){proof="No route at current pawn";return false;}
            int end=links[0];
            var path=new PawnRoute(BoardRoute(start,end));
            var root=pawns[seat];var rig=figures[seat];var left=leftLegs[seat];var right=rightLegs[seat];var hands=pawnHands[seat];
            var rootAt=root.position;var rootRot=root.rotation;
            var rigAt=rig.localPosition;var rigRot=rig.localRotation;var rigScale=rig.localScale;
            var leftAt=left.localPosition;var leftRot=left.localRotation;
            var rightAt=right.localPosition;var rightRot=right.localRotation;
            var handRot=hands!=null?hands.localRotation:Quaternion.identity;
            var saveFrom=from[seat];var saveTo=to[seat];var saveRoute=motionRoutes[seat];
            int saveOrigin=origins[seat];var saveGait=gait[seat];var saveDisplay=displayScale[seat];var saveProgress=moved[seat];
            bool saveFollow=followRoad[seat],saveTeleport=teleported[seat];
            try{
                origins[seat]=start;nodes[seat]=end;from[seat]=PawnGround(start,0,0);to[seat]=PawnGround(end,0,0);
                root.position=from[seat];motionRoutes[seat]=path;
                moved[seat]=gait[seat]=0;followRoad[seat]=true;teleported[seat]=false;
                var heading=(Squares[end]-Squares[start]).normalized;
                float forward=-.001f;
                bool leftSwing=false,rightSwing=false;
                for(int n=1;n<=24;n++){
                    PosePawn(seat,WalkBeat/24f);
                    var where=root.position;
                    var flat=new Vector2(where.x,where.z);
                    float progress=Vector2.Dot(flat-Squares[start],heading);
                    if(progress<forward-.08f||where.y<World(flat,-.012f).y||where.y>World(flat,.44f).y){
                        proof="Lost forward progress or road contact";return false;
                    }
                    forward=progress;
                    leftSwing|=left.localPosition.y-right.localPosition.y>.036f;
                    rightSwing|=right.localPosition.y-left.localPosition.y>.036f;
                }
                for(int n=0;n<36;n++)PosePawn(seat,1f/60);
                bool rest=(root.position-to[seat]).sqrMagnitude<.0001f&&
                    Quaternion.Angle(left.localRotation,Quaternion.identity)<.2f&&
                    Quaternion.Angle(right.localRotation,Quaternion.identity)<.2f;
                proof=$"Arc road {start}->{end}, left={leftSwing}, right={rightSwing}, rest={rest}";
                return leftSwing&&rightSwing&&rest;
            }finally{
                root.SetPositionAndRotation(rootAt,rootRot);
                rig.localPosition=rigAt;rig.localRotation=rigRot;rig.localScale=rigScale;
                left.localPosition=leftAt;left.localRotation=leftRot;
                right.localPosition=rightAt;right.localRotation=rightRot;
                if(hands!=null)hands.localRotation=handRot;
                from[seat]=saveFrom;to[seat]=saveTo;motionRoutes[seat]=saveRoute;nodes[seat]=start;origins[seat]=saveOrigin;
                gait[seat]=saveGait;displayScale[seat]=saveDisplay;moved[seat]=saveProgress;
                followRoad[seat]=saveFollow;teleported[seat]=saveTeleport;
            }
        }

        private readonly GameObject[] gearProps=new GameObject[10];
        private static readonly float[] GearTilt={0,18,-7,2,18,0,-22,10,6,11};
        private static readonly Color32[] UseInk={
            new(0,0,0,0),new(213,173,104,255),new(183,213,219,255),new(177,231,173,255),
            new(218,165,94,255),new(167,213,251,255),new(223,181,121,255),new(244,202,119,255),
            new(201,165,228,255),new(238,207,145,255)};
        private LineRenderer heldRipple;
        private int gearSeat=-1,gearId=-1;
        private float gearStart,gearEquipped;
        private bool gearUsing;
        internal bool GearVisible=>gearId>=1&&gearProps[gearId]!=null&&gearProps[gearId].activeSelf;
        internal void FlashGear(int seat,int id,bool usingGear=false)
        {
            // Local selectable turn only; neither the prop ID nor the pose goes into the shared state.
            if(!canPreview||seat!=state.Active||id<1||id>=gearProps.Length||gearProps[id]==null)return;
            float now=Time.unscaledTime;
            if(gearId!=id||gearSeat!=seat){
                ClearGear();
                gearSeat=seat;gearId=id;gearEquipped=now;
                var prop=gearProps[id];
                prop.transform.SetParent(figures[seat],false);
                prop.transform.localScale=Vector3.zero;
                prop.SetActive(true);
            }
            gearStart=now;
            gearUsing=usingGear;
        }
        private void ClearGear()
        {
            if(gearId>=1&&gearProps[gearId]!=null){
                var prop=gearProps[gearId];
                prop.SetActive(false);
                prop.transform.SetParent(transform,false);
            }
            if(heldRipple!=null)heldRipple.enabled=false;
            gearId=gearSeat=-1;
        }
        private void DrawGear()
        {
            if(gearId<1)return;
            float now=Time.unscaledTime,age=now-gearStart;
            if(!canPreview||Exploring||gearSeat!=state.Active||age>.96f){ClearGear();return;}
            float equip=Mathf.SmoothStep(0,1,(now-gearEquipped)/.17f);
            float outEase=Mathf.SmoothStep(0,1,(age-.63f)/.33f);
            float reach=gearUsing?Mathf.Sin(Mathf.PI*Mathf.Clamp01((age-.12f)/.57f)):0;
            float carry=equip*(1-outEase);
            var hand=pawnHands[gearSeat];
            var prop=gearProps[gearId].transform;
            if(prop.parent!=figures[gearSeat])prop.SetParent(figures[gearSeat],false);
            // Beside the shoulder, not over the face or inside the held rice pack.
            prop.localPosition=new Vector3(.32f+.12f*carry,.77f+.25f*carry+.05f*reach,.34f+.19f*carry+.10f*reach);
            prop.localRotation=Quaternion.Euler(-10f-12f*reach,18f+19f*reach,GearTilt[gearId]-12f*(1-equip));
            prop.localScale=Vector3.one*((.66f+.17f*reach)*carry);
            if(hand!=null)hand.localRotation=Quaternion.Euler(-12f*carry-9f*reach,0,-7f*carry);
            float q=Mathf.Clamp01((age-.30f)/.47f);
            heldRipple.enabled=gearUsing&&age>=.30f&&q<1;
            if(heldRipple.enabled){
                Color tint=UseInk[gearId];
                tint.a=.66f*(1-q);
                heldRipple.startColor=heldRipple.endColor=tint;
                var at=prop.position;
                CombatLook.Circle(heldRipple,new Vector2(at.x,at.z),.18f+.54f*q,at.y+.012f,1,20);
            }
        }
        private void BuildGear(){
            heldRipple=CombatLook.NewLine("Private gear use",transform,Color.white,.055f,true);
            heldRipple.enabled=false;
            Color32 brass=new(240,187,100,255), chalk=new(242,230,190,255),
                canvas=new(190,146,93,255), wood=new(154,99,58,255), dark=new(68,55,53,255), lilac=new(168,137,211,255);
            for(int i=1;i<gearProps.Length;i++){
                var mesh=new MeshBuilder();
                void Bar(Color32 c,Vector3 a,Vector3 b,float width=.043f){
                    var d=b-a;
                    mesh.Box(c,(a+b)*.5f,new Vector3(width,width,d.magnitude),Quaternion.LookRotation(d));
                }
                void Wheel(Color32 c,Vector3 center,float radius,int count=12){
                    for(int k=0;k<count;k++){
                        float a=k*2*Mathf.PI/count,b=(k+1)*2*Mathf.PI/count;
                        Bar(c,center+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius,center+new Vector3(Mathf.Cos(b),Mathf.Sin(b),0)*radius);
                    }
                }
                void Sack(Color32 c){
                    mesh.Sphere(c,new Vector3(0,-.11f,0),new Vector3(.22f,.23f,.14f),Quaternion.identity,0,1);
                    mesh.Box(chalk,new Vector3(0,.10f,0),new Vector3(.14f,.045f,.12f));
                    mesh.Box(c,new Vector3(0,.15f,0),new Vector3(.13f,.08f,.10f));
                }
                switch(i){
                    case 1:{
                        var a=new Vector3(-.31f,-.16f,0);var b=new Vector3(.31f,-.16f,0);
                        var c=new Vector3(-.12f,.14f,0);var d=new Vector3(.05f,-.16f,0);var e=new Vector3(.23f,.16f,0);
                        Wheel(dark,a,.16f);Wheel(dark,b,.16f);
                        Bar(brass,a,c);Bar(brass,a,d);Bar(brass,c,d);Bar(brass,c,e);Bar(brass,d,e);
                        Bar(brass,b,new Vector3(.20f,.27f,0));Bar(chalk,new Vector3(.20f,.27f,0),new Vector3(.33f,.29f,0));
                        Bar(dark,new Vector3(-.20f,.21f,0),new Vector3(-.06f,.21f,0));break;
                    }
                    case 2:
                        mesh.Box(chalk,Vector3.zero,new Vector3(.48f,.40f,.045f));
                        for(int line=0;line<3;line++)mesh.Box(brass,new Vector3(-.05f,.11f-line*.10f,.027f),new Vector3(.27f,.022f,.01f));
                        break;
                    case 3:
                        mesh.Box(new Color32(103,139,97,255),Vector3.zero,new Vector3(.50f,.35f,.075f));
                        mesh.Box(chalk,new Vector3(0,0,.047f),new Vector3(.21f,.055f,.018f));
                        mesh.Box(chalk,new Vector3(0,0,.047f),new Vector3(.055f,.21f,.018f));
                        break;
                    case 4:Sack(wood);break;
                    case 9:Sack(canvas);break;
                    case 5:
                        Bar(brass,new Vector3(-.28f,.08f,0),new Vector3(.29f,.08f,0));
                        Bar(brass,new Vector3(.28f,.08f,0),new Vector3(.16f,.20f,0));
                        Bar(brass,new Vector3(.28f,.08f,0),new Vector3(.16f,-.02f,0));
                        Bar(chalk,new Vector3(.28f,-.15f,0),new Vector3(-.29f,-.15f,0));
                        Bar(chalk,new Vector3(-.29f,-.15f,0),new Vector3(-.17f,-.03f,0));
                        Bar(chalk,new Vector3(-.29f,-.15f,0),new Vector3(-.17f,-.27f,0));break;
                    case 6:
                        for(int j=-1;j<=1;j++)mesh.Box(j==0?wood:canvas,new Vector3(0,j*.115f,0),new Vector3(.60f,.095f,.072f));
                        break;
                    case 7:
                        Wheel(brass,new Vector3(-.06f,.04f,0),.23f);Wheel(canvas,new Vector3(-.06f,.04f,0),.17f);
                        Bar(brass,new Vector3(.132f,-.08f,0),new Vector3(.31f,-.23f,0));break;
                    case 8:
                        mesh.Box(dark,Vector3.zero,new Vector3(.47f,.36f,.30f));
                        mesh.Box(lilac,new Vector3(0,.05f,.156f),new Vector3(.38f,.049f,.015f));
                        mesh.Box(brass,new Vector3(0,.012f,.166f),new Vector3(.13f,.12f,.022f));break;
                }
                gearProps[i]=mesh.Emit("Private held item "+i,transform,false);
                gearProps[i].SetActive(false);
            }
        }
    }
}
