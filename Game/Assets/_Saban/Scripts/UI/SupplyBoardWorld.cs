using Saban.Core;
using Saban.Combat;
using Saban.Visuals;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;

namespace Saban.UI
{
    internal sealed class SupplyBoardWorld : MonoBehaviour
    {
        private static readonly Vector2[] Squares=BuildSquares();
        private static Vector2[] BuildSquares(){
            var pts=new Vector2[SupplyMap.CellCount];
            for(int i=0;i<pts.Length;i++){var p=SupplyGeometry.Cells[i];pts[i]=new Vector2(p.X,p.Z);}
            return pts;
        }
        private readonly Transform[] pawns=new Transform[6], figures=new Transform[6];
        private readonly Vector3[] from=new Vector3[6], to=new Vector3[6];
        private readonly int[] nodes=new int[6], origins=new int[6];
        private readonly float[] moved=new float[6];
        private readonly bool[] followRoad=new bool[6], teleported=new bool[6];
        private readonly LineRenderer[,] paths=new LineRenderer[SupplyMap.CellCount,SupplyMap.CellCount];
        private readonly LineRenderer[] halos=new LineRenderer[SupplyMap.CellCount];
        private LineRenderer activeRing;
        private readonly LineRenderer[] sandRings=new LineRenderer[SupplyMap.CellCount];
        private readonly LineRenderer[] targetRings=new LineRenderer[SupplyMap.MaxPlayers];
        private LineRenderer pullRing,boxBurst;
        private int burstSeen,burstNode=-1;
        private float burstStart;
        private GameObject plane;
        private int seenFlight,flyingSeat=-1;
        private Vector3 airFrom,airTo;
        private float airTime;
        private Vector3 flightFocus;
        private int itemMask,itemSeat=-1,itemDestination=-1;
        private GameObject[] worldDice;
        private LineRenderer interactionRing,mapHoverRing,pullThread;
        private int hoverNode=-1,hoverSeat=-1,cueNode=-1,cueKind=-1,dieSeat=-1,dieFace=0,cueSeat=-1,cueTarget=-1;
        private float cueAt,dieAge;
        private bool dieDisplay,resultLocked;
        private ColorAdjustments colorGrade;
        internal void SetExposure(float bias)=>colorGrade?.postExposure.Override(-.17f+bias);
        private Vector3 cueFrom;
        internal const float DiceSpin=.33f;
        internal void DisplayDie(bool show,float age){dieDisplay=show;dieAge=age;resultLocked=show;}
        internal Vector3 DiceLabelPoint(int seat)=>PawnPoint(seat,4.43f);
        internal Vector3 PawnPoint(int seat,float height)=>pawns[seat].position+Vector3.up*height;
        internal int PawnUnder(Vector2 point,int mask){
            if(view==null)return -1;
            float best=1f;
            int hit=-1;
            for(int i=0;i<pawns.Length;i++){
                if((mask&(1<<i))==0||!pawns[i].gameObject.activeSelf)continue;
                var foot=view.WorldToScreenPoint(PawnPoint(i,.10f));
                var head=view.WorldToScreenPoint(PawnPoint(i,1.65f*figures[i].localScale.x/.89f));
                if(head.z<=0f||foot.z<=0f)continue;
                float h=Mathf.Max(12f,Mathf.Abs(head.y-foot.y)*.58f);
                float wid=Mathf.Max(11f,h*.74f);
                float d=Mathf.Pow((point.x-(head.x+foot.x)*.5f)/wid,2)+
                    Mathf.Pow((point.y-(head.y+foot.y)*.5f)/h,2);
                if(d<best){best=d;hit=i;}
            }
            return hit;
        }
        internal void InspectTile(int tile){cueNode=tile;cueKind=-1;cueTarget=-1;cueAt=Time.unscaledTime;}
        internal void ResetFlightView(){Exploring=false;overviewUntil=-1;}
        internal void ShowMapHover(int tile,int seat){hoverNode=tile;hoverSeat=seat;}
        internal void PreviewMove(SupplyMove move,int arg,int seat){
            if(nodes[seat]<0)return;
            cueNode=nodes[seat];cueSeat=seat;cueTarget=-1;cueKind=(int)move;cueAt=Time.unscaledTime;
            if(move==SupplyMove.Branch||move==SupplyMove.ChooseFlight)cueNode=arg;
            if(move==SupplyMove.Pull||move==SupplyMove.Slow||move==SupplyMove.Swap){
                if(arg<0||arg>=pawns.Length)return;
                cueTarget=arg;cueFrom=pawns[arg].position;
                if(move==SupplyMove.Slow)cueNode=nodes[arg];
            }
        }
        private void BuildInteractionEffects(){
            interactionRing=CombatLook.NewLine("Action ripple",transform,new Color(1f,.82f,.41f),.085f,true);
            mapHoverRing=CombatLook.NewLine("Map cursor",transform,new Color(.69f,1f,.83f),.097f,true);
            pullThread=CombatLook.NewLine("Item connection",transform,new Color(1f,.79f,.43f),.055f);
            pullThread.positionCount=10;
            interactionRing.enabled=mapHoverRing.enabled=pullThread.enabled=false;
            worldDice=new GameObject[6];
            for(int i=0;i<6;i++){
                var m=new MeshBuilder();
                m.Box(new Color32(249,225,173,255),Vector3.zero,new Vector3(.58f,.58f,.58f));
                void Pip(float x,float z){
                    var ink=new Color32(26,42,34,255);
                    m.Cylinder(ink,new Vector3(x,.294f,z),.060f,.009f,10);
                    m.Sphere(ink,new Vector3(x,z,-.297f),new Vector3(.062f,.062f,.010f),Quaternion.identity,0,3);
                    m.Sphere(ink,new Vector3(.297f,z,x),new Vector3(.010f,.062f,.062f),Quaternion.identity,0,4);
                }
                int n=i+1;
                if(n>=2){Pip(-.16f,-.16f);Pip(.16f,.16f);}
                if(n>=4){Pip(-.16f,.16f);Pip(.16f,-.16f);}
                if(n==6){Pip(-.16f,0);Pip(.16f,0);}
                if(n%2==1)Pip(0,0);
                worldDice[i]=m.Emit("Rolled die "+n,transform,false);
                worldDice[i].SetActive(false);
            }
        }
        private void DrawInteractionEffects(){
            bool play=state.Phase!=SupplyPhase.Lobby,aiming=canPreview&&!Exploring;
            bool tile=aiming&&hoverNode>=0;
            bool pawn=aiming&&!tile&&hoverSeat>=0;
            mapHoverRing.enabled=play&&(tile||pawn);
            if(tile)CombatLook.Circle(mapHoverRing,Squares[hoverNode],1.37f*TileScale(hoverNode)+.18f,World(Squares[hoverNode],TileLift(hoverNode)+.08f).y);
            if(pawn){
                var p=PawnPoint(hoverSeat,.085f);
                CombatLook.Circle(mapHoverRing,new Vector2(p.x,p.z),.67f,p.y);
            }
            float age=Time.unscaledTime-cueAt;
            float t=Mathf.Clamp01(age/.65f);
            interactionRing.enabled=play&&cueNode>=0&&t<1;
            if(interactionRing.enabled){
                var tint=cueKind==(int)SupplyMove.PlaceSand?new Color(.97f,.63f,.26f):
                    cueKind==(int)SupplyMove.TakeRice||cueKind==(int)SupplyMove.Deliver?new Color(.78f,1f,.56f):
                    cueKind==(int)SupplyMove.ChooseFlight?new Color(.55f,.88f,1f):new Color(1f,.85f,.47f);
                tint.a=1-t;
                interactionRing.startColor=interactionRing.endColor=tint;
                CombatLook.Circle(interactionRing,Squares[cueNode],.50f+t*1.15f,World(Squares[cueNode],TileLift(cueNode)+.075f).y);
            }
            pullThread.enabled=play&&cueTarget>=0&&t<.80f&&cueSeat>=0;
            if(pullThread.enabled){
                var a=PawnPoint(cueSeat,1.04f);
                var b=Vector3.Lerp(cueFrom+Vector3.up*.89f,PawnPoint(cueTarget,.89f),Mathf.Clamp01(t*3));
                for(int j=0;j<pullThread.positionCount;j++){
                    float k=j/(float)(pullThread.positionCount-1);
                    pullThread.SetPosition(j,Vector3.Lerp(a,b,k)+Vector3.up*Mathf.Sin(k*Mathf.PI)*(.20f*(1-t)));
                }
            }
            bool showDie=play&&dieDisplay&&dieSeat>=0&&pawns[dieSeat].gameObject.activeSelf;
            float q=Mathf.Clamp01(dieAge/DiceSpin);
            int face=q<1f?Mathf.FloorToInt(q*20)%6:dieFace-1;
            for(int i=0;i<worldDice.Length;i++)worldDice[i].SetActive(showDie&&face==i);
            if(showDie&&face>=0){
                var d=worldDice[face].transform;
                d.position=PawnPoint(dieSeat,3.15f+.31f*Mathf.Sin(q*Mathf.PI));
                d.rotation=Quaternion.Euler(360*q,25+360*q,360*q);
                d.localScale=Vector3.one*1.36f;
            }
        }
        private readonly GameObject[] gearProps=new GameObject[10];
        private int gearSeat=-1,gearId=-1;
        private float gearStart;
        internal bool GearVisible=>gearId>=0&&gearProps[gearId]!=null&&gearProps[gearId].activeSelf;
        internal void FlashGear(int seat,int id){
            if(!canPreview||seat!=state.Active||id<1||id>=gearProps.Length)return;
            ClearGear();
            gearSeat=seat;gearId=id;gearStart=Time.unscaledTime;
            var prop=gearProps[id];
            prop.transform.SetParent(pawns[seat],false);
            prop.SetActive(true);
        }
        private void ClearGear(){
            if(gearId>=1)gearProps[gearId].SetActive(false);
            gearId=gearSeat=-1;
        }
        private void DrawGear(){
            if(gearId<1)return;
            float age=Time.unscaledTime-gearStart;
            if(!canPreview||gearSeat!=state.Active||age>1.0f){ClearGear();return;}
            float pulse=Mathf.Sin(Mathf.PI*Mathf.Clamp01(age));
            var prop=gearProps[gearId].transform;
            prop.localPosition=new Vector3(.29f,.92f+.17f*pulse,.47f);
            prop.localRotation=Quaternion.Euler(11,19+24*pulse,-11);
            prop.localScale=Vector3.one*(.82f+.2f*pulse);
        }
        private void BuildGear(){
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
                    case 3:
                        mesh.Box(chalk,Vector3.zero,new Vector3(.48f,.40f,.045f));
                        for(int line=0;line<3;line++)mesh.Box(brass,new Vector3(-.05f,.11f-line*.10f,.027f),new Vector3(.27f,.022f,.01f));
                        break;
                    case 4:
                    case 9:Sack(i==4?wood:canvas);break;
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
        private int visualMap;
        private GameObject spaceArt,roadArt;
        private bool coverAngle;
        private GameObject coverGroup;
        private void PoseCoverCamera(){
            var heroAim=new Vector3(34.85f,1.1f,9.90f);
            var heroOffset=new Vector3(-4.3f,3.3f,-7.7f);
            view.fieldOfView=50;
            view.transform.SetPositionAndRotation(heroAim+heroOffset,Quaternion.LookRotation(-heroOffset));
        }
        internal void EndCoverArt(){
            if(!coverAngle)return;
            coverAngle=false;
            if(spaceArt!=null)spaceArt.SetActive(true);
            if(roadArt!=null)roadArt.SetActive(true);
            if(coverGroup!=null){coverGroup.SetActive(false);Destroy(coverGroup);}
        }
        private readonly int[] skins={-1,-1,-1,-1,-1,-1};
        private Color[] playerPalette;
        private SupplyTile Tile(int i)=>SupplyRoomRules.Tile(visualMap,i);
        private float TileScale(int i)=>i==SupplyMap.HomeNode?1.15f:Tile(i) switch {
            SupplyTile.Depot=>1.08f,SupplyTile.Delivery=>1.04f,SupplyTile.Tools=>1.03f,
            SupplyTile.Hazard=>.82f,SupplyTile.Mud=>.67f,SupplyTile.Rest=>.56f,_=>.38f
        };
        private float TileLift(int i)=>i==SupplyMap.HomeNode?.30f:Tile(i) switch {
            SupplyTile.Trail=>.018f,SupplyTile.Rest=>.14f,SupplyTile.Mud=>.18f,SupplyTile.Hazard=>.265f,_=>.30f
        };
        internal int TileUnder(Vector2 screen){
            if(view==null)return -1;
            int found=-1;float best=1;
            for(int i=0;i<Squares.Length;i++){
                var point=World(Squares[i],TileLift(i));
                var center=view.WorldToScreenPoint(point);
                if(center.z<view.nearClipPlane||center.x<-30||center.y<-30||center.x>Screen.width+30||center.y>Screen.height+30)continue;
                var edge=view.WorldToScreenPoint(point+Vector3.right*(1.37f*TileScale(i)));
                float x=Mathf.Max(7,Mathf.Abs(edge.x-center.x));
                float y=Mathf.Max(6,x*.69f);
                float dx=(screen.x-center.x)/x,dy=(screen.y-center.y)/y;
                float d=dx*dx+dy*dy;
                if(d<best){best=d;found=i;}
            }
            return found;
        }
        private void BuildNewEffects(){
            for(int i=0;i<sandRings.Length;i++){
                var ring=CombatLook.NewLine("Sand trap rim",transform,new Color(1f,.52f,.22f),.088f,true);
                CombatLook.Circle(ring,Squares[i],(1.37f*TileScale(i)+.14f),World(Squares[i],TileLift(i)+.06f).y,1,16);
                ring.enabled=false;sandRings[i]=ring;
            }
            for(int i=0;i<targetRings.Length;i++){
                targetRings[i]=CombatLook.NewLine("Private item target",transform,new Color(.64f,1f,.62f),.10f,true);
                targetRings[i].enabled=false;
            }
            pullRing=CombatLook.NewLine("Private pull destination",transform,new Color(.5f,1f,.98f),.12f,true);
            pullRing.enabled=false;
            boxBurst=CombatLook.NewLine("Game box burst",transform,Color.white,.18f,true);boxBurst.enabled=false;

            var mesh=new MeshBuilder();
            var metal=new Color32(102,119,112,255);var pale=new Color32(154,165,151,255);
            mesh.Sphere(metal,new Vector3(0,0,.06f),new Vector3(.26f,.23f,1.05f),Quaternion.identity,0,0);
            mesh.Sphere(new Color32(57,85,89,255),new Vector3(0,.12f,.65f),new Vector3(.22f,.17f,.37f),Quaternion.identity,0,1);
            mesh.Box(pale,new Vector3(0,-.048f,.13f),new Vector3(3.12f,.12f,.43f));
            mesh.Box(pale,new Vector3(0,.09f,-.72f),new Vector3(1.35f,.09f,.25f));
            mesh.Box(metal,new Vector3(0,.24f,-.74f),new Vector3(.085f,.39f,.23f),Quaternion.Euler(-15,0,0));
            for(int s=-1;s<=1;s+=2)mesh.Sphere(metal,new Vector3(s*.73f,-.025f,.26f),new Vector3(.135f,.13f,.36f),Quaternion.identity,0,s+9);
            plane=mesh.Emit("Transport vignette",transform,false);
            plane.SetActive(false);
        }

        internal void ShowItemTargets(int mask,int selected,int destination){
            itemMask=mask;itemSeat=selected;itemDestination=destination;
        }

        private bool DrawNewEffects(){
            for(int i=0;i<targetRings.Length;i++){
                var line=targetRings[i];
                line.enabled=(itemMask&(1<<i))!=0&&pawns[i].gameObject.activeSelf;
                if(line.enabled){
                    var p=pawns[i].position;
                    var c=i==itemSeat?new Color(.53f,1f,.97f):new Color(.65f,.91f,.55f);
                    line.startColor=line.endColor=c;
                    CombatLook.Circle(line,new Vector2(p.x,p.z),.82f,p.y+.054f);
                }
            }
            pullRing.enabled=itemDestination>=0;
            if(pullRing.enabled)CombatLook.Circle(pullRing,Squares[itemDestination],1.37f*TileScale(itemDestination)+.14f,World(Squares[itemDestination],TileLift(itemDestination)+.06f).y);

            float age=Time.unscaledTime-burstStart;
            boxBurst.enabled=burstNode>=0&&age<.64f;
            if(boxBurst.enabled){
                float burst=Mathf.Clamp01(age/.64f);
                boxBurst.startColor=boxBurst.endColor=new Color(1f,.68f,.21f,1-burst);
                CombatLook.Circle(boxBurst,Squares[burstNode],.64f+burst*2.2f,World(Squares[burstNode],.56f+burst*.18f).y);
            }
            if(flyingSeat<0)return false;
            float t=(Time.unscaledTime-airTime)/1.32f;
            if(t>=1){
                plane.SetActive(false);flyingSeat=-1;return false;
            }
            float q=Mathf.SmoothStep(0,1,t);
            flightFocus=Vector3.Lerp(airFrom,airTo,q)+Vector3.up*(.12f+Mathf.Sin(q*Mathf.PI)*4.15f);
            plane.SetActive(true);
            plane.transform.position=flightFocus;
            var d=airTo-airFrom;d.y=0;
            if(d.sqrMagnitude>.001f)plane.transform.rotation=Quaternion.LookRotation(d);
            pawns[flyingSeat].position=flightFocus-Vector3.up*.32f;
            return true;
        }


        private Camera view;
        private ValleyArt terrain;
        private SupplyView state;
        private Vector3 focus;
        private float overviewUntil;
        private bool archiveAngle, rampAngle;
        private int historyAngle=-1,logisticsAngle=-1;
        internal void StageCoverArt(){
            coverAngle=true;
            if(spaceArt!=null)spaceArt.SetActive(false);
            if(roadArt!=null)roadArt.SetActive(false);
            coverGroup=new GameObject("Cover characters");
            var set=coverGroup.transform;set.SetParent(transform);
            var spots=new[]{new Vector2(37.15f,8.3f),new Vector2(35.45f,8.11f),new Vector2(40.1f,7.8f)};
            float[] sizes={1.43f,.97f,1.02f};
            for(int i=0;i<spots.Length;i++){
                var model=SupplyFigures.CreateSkin(set,i,(Color32)playerPalette[i]);
                model.SetPositionAndRotation(World(spots[i],.032f),Quaternion.Euler(0,204+i*6,0));
                model.localScale=Vector3.one*sizes[i];
            }
            foreach(var player in pawns)player.gameObject.SetActive(false);
            PoseCoverCamera();
        }
        internal void ShowLogisticsDetail(int index)=>logisticsAngle=index;
        internal void ShowHistoryDetail(int index)=>historyAngle=index;
        internal void ShowPeriodDetail(bool ramp=false){archiveAngle=true;rampAngle=ramp;}

        private static readonly System.Collections.Generic.Dictionary<(int,int),Vector2[]> RouteCache = new();
        internal static Vector2[] Route(int a,int b)
        {
            if(RouteCache.TryGetValue((a,b),out var path))return path;
            var p=Squares[a];var q=Squares[b];var d=q-p;
            var controls=(a,b) switch{
                (20,21)=>new[]{p,new Vector2(66.3f,18.4f),new Vector2(65.65f,14.6f),new Vector2(64.4f,11.9f),q},
                (22,23)=>new[]{p,new Vector2(56.55f,6.65f),new Vector2(55.32f,4.12f),new Vector2(54.64f,1.74f),q},
                (44,45)=>new[]{p,new Vector2(50.15f,14.55f),new Vector2(52.25f,11.85f),new Vector2(54.90f,11.60f),q},
                _=>null
            };
            if(controls!=null){
                var points=new System.Collections.Generic.List<Vector2>{p};
                for(int n=1;n<controls.Length;n++){
                    float span=Vector2.Distance(controls[n-1],controls[n]);
                    int count=Mathf.Max(2,Mathf.CeilToInt(span*1.6f));
                    for(int k=1;k<=count;k++)
                        points.Add(Vector2.Lerp(controls[n-1],controls[n],k/(float)count));
                }
                path=points.ToArray();
                RouteCache.Add((a,b),path);return path;
            }
            float bend=(a,b) switch {
                (0,1) => 0.65f,
                (4,5) => -0.62f,
                (5,6) => 0.65f,
                (6,7) => 0.6f,
                (7,8) => -0.5f,
                (8,9) => -0.42f,
                (9,10) => 0.48f,
                (10,11) => -0.49f,
                (11,12) => -0.4f,
                (15,16) => 0.64f,
                (16,17) => -0.47f,
                (18,19) => 0.56f,
                (19,20) => -0.44f,
                (20,21) => 0.64f,
                (21,22) => 0.68f,
                (22,23) => -0.67f,
                (23,24) => -0.55f,
                (24,25) => 0.66f,
                (25,26) => -0.49f,
                (27,28) => 0.69f,
                (28,0) => -0.63f,
                (29,30) => 0.61f,
                (33,34) => -0.42f,
                (34,35) => 0.53f,
                (36,37) => -0.61f,
                (37,38) => 0.59f,
                (38,39) => -0.51f,
                (40,41) => 0.53f,
                (43,44) => 0.45f,
                (44,45) => -0.31f,
                (46,47) => 0.57f,
                (47,48) => -0.43f,
                (48,29) => 0.34f,
                (4,50)=>-.64f,(50,51)=>.50f,(51,52)=>-.68f,(52,53)=>.56f,
                (53,54)=>.24f,(54,55)=>.39f,(55,8)=>-.38f,(15,56)=>.64f,
                (56,57)=>-.52f,(57,58)=>.72f,(58,19)=>-.50f,(23,59)=>.60f,(59,25)=>-1.0f,
                _ => 0
            };
            int steps=Mathf.Max(4,Mathf.CeilToInt(d.magnitude*1.2f));
            path=new Vector2[steps+1];
            var side=new Vector2(d.y,-d.x).normalized;
            for(int k=0;k<=steps;k++)
            {
                float t=k/(float)steps;
                path[k]=Vector2.Lerp(p,q,t)+side*(bend*Mathf.Sin(Mathf.PI*t));
            }
            path[0]=p;path[steps]=q;
            RouteCache.Add((a,b),path);
            return path;
        }

        private static Vector2 OnRoute(Vector2[] path,float t)
        {
            float f=Mathf.Clamp01(t)*(path.Length-1);
            int k=Mathf.Min((int)f,path.Length-2);
            return Vector2.Lerp(path[k],path[k+1],f-k);
        }

        private static float Deck(Vector2 p)
        {
            float across=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.40f,2.43f,Mathf.Abs(p.x-28)));
            return (Mathf.Abs(p.y-18)<1.38f||Mathf.Abs(p.y-4)<1.38f) ? across*.17f:0;
        }
        private Vector3 World(Vector2 p,float y)=>new(p.x,y+Deck(p)+(terrain!=null?terrain.SupplyGroundY(p):0),p.y);
        internal Vector3 Marker(int i)=>World(Squares[i],.61f);
        internal bool Grounded {get;private set;}

        internal void Prepare(Camera cam,Color[] colors)
        {
            view=cam;playerPalette=colors;
            var shader=Resources.Load<Shader>("SabanValley");
            terrain=ValleyArt.PaintSupply(transform,shader,Squares,SupplyMap.Next,Route);
            float worst=0;int worstId=-1;
            for(int i=0;i<Squares.Length;i++){
                float d=terrain.SupplyFootprintDelta(Squares[i],1.37f*TileScale(i));
                if(d>worst){worst=d;worstId=i;}
            }
            float upper=terrain.SupplyGroundY(Squares[21]);
            float low=terrain.SupplyGroundY(Squares[20]);
            float shared=Mathf.Max(Mathf.Abs(upper-terrain.SupplyGroundY(Squares[22])),
                Mathf.Abs(upper-terrain.SupplyGroundY(Squares[45])));
            Grounded=worst<=.045f&&shared<=.035f&&upper-low>3f;
            Debug.Log($"[Summit support] count={Squares.Length} maxFootprintDelta={worst:F4} node={worstId} summit={upper:F3} foot={low:F3} deckDelta={shared:F4} pass={Grounded}");
            var key=new GameObject("Late afternoon key").AddComponent<Light>();
            key.transform.SetParent(transform);
            key.type=LightType.Directional;
            key.color=new Color32(215,225,230,255);key.intensity=1.04f;
            key.shadows=LightShadows.Soft;key.shadowBias=.06f;key.shadowNormalBias=.18f;
            key.transform.rotation=Quaternion.LookRotation(new Vector3(-.51f,-1,.823f));
            RenderSettings.sun=key;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color32(133,151,157,255);
            RenderSettings.fog=true;RenderSettings.fogColor=new Color32(107,124,126,255);
            RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=39;RenderSettings.fogEndDistance=110;
            view.backgroundColor=RenderSettings.fogColor;
            view.orthographic=false;view.fieldOfView=44;view.nearClipPlane=.2f;view.farClipPlane=156;
            view.allowHDR=true;view.allowMSAA=true;
            var render=view.GetUniversalAdditionalCameraData();
            render.renderPostProcessing=true;
            render.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            render.antialiasingQuality=AntialiasingQuality.High;
            var atmosphere=new GameObject("Cool valley grade");
            atmosphere.transform.SetParent(transform);
            var volume=atmosphere.AddComponent<Volume>();
            volume.isGlobal=true;volume.priority=11;
            colorGrade=volume.profile.Add<ColorAdjustments>();
            SetExposure(0f);colorGrade.contrast.Override(8f);colorGrade.saturation.Override(-12f);
            var tiles=new MeshBuilder();
            for(int i=0;i<Squares.Length;i++)
            {
                var p=World(Squares[i],0);
                halos[i]=CombatLook.NewLine("Choice tile",transform,new Color(1f,.93f,.54f),.087f,true);
                CombatLook.Circle(halos[i],Squares[i],1.37f*TileScale(i)+.14f,p.y+TileLift(i)+.06f);
                halos[i].enabled=false;
                foreach(int j in SupplyMap.Next[i])
                {
                    var route=Route(i,j);
                    bool alternate=SupplyMap.Next[i].Length>1&&j==SupplyMap.Next[i][1];
                    Color light=alternate?new Color(.72f,1f,.69f,.95f):new Color(1f,.86f,.43f,.94f);
                    paths[i,j]=CombatLook.NewLine("Choice route",transform,light,.11f);
                    var line=paths[i,j];line.positionCount=route.Length;
                    for(int k=0;k<route.Length;k++)line.SetPosition(k,World(route[k],.34f));
                    line.enabled=false;
                    float distance=0;
                    for(int k=1;k<route.Length;k++)distance+=Vector2.Distance(route[k-1],route[k]);
                    for(float s=1.72f;s<distance-1.54f;s+=1.30f)
                    {
                        var point=World(OnRoute(route,s/distance),.037f);
                        tiles.Cylinder(new Color32(176,151,107,255),point,.048f,.027f,6);
                    }
                    if(distance>3f)
                    {
                        var x=World(OnRoute(route,.59f),.070f);
                        var delta=OnRoute(route,.66f)-OnRoute(route,.52f);
                        float angle=Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg;
                        var rot=Quaternion.Euler(0,angle,0);
                        var arrowInk=alternate?new Color32(203,235,163,255):new Color32(245,220,159,255);
                        for(int sign=-1;sign<=1;sign+=2)
                            tiles.Box(arrowInk,x+rot*new Vector3(.081f*sign,0,0),new Vector3(.082f,.016f,.30f),rot*Quaternion.Euler(0,sign*-34,0));
                    }
                }
            }

            roadArt=tiles.Emit("Route chevrons",transform);
            RebuildSpaces(0);
            for(int i=0;i<pawns.Length;i++)
            {
                var pawn=new GameObject("Porter "+(i+1)).transform;
                pawn.SetParent(transform);pawns[i]=pawn;
                figures[i]=SupplyFigures.Create(pawn,i,colors[i]);figures[i].localScale=Vector3.one*.89f;
                nodes[i]=-1;pawn.gameObject.SetActive(false);
            }
            activeRing=CombatLook.NewLine("Active porter",transform,new Color(1,.94f,.55f),.064f,true);
            activeRing.enabled=false;
            landingRing=CombatLook.NewLine("Landing ripple",transform,Color.white,.09f,true);
            landingCore=CombatLook.NewLine("Landing core",transform,Color.white,.05f,true);
            landingBeam=CombatLook.NewLine("Landing beam",transform,Color.white,.11f);
            landingBeam.positionCount=2; landingRing.enabled=landingCore.enabled=landingBeam.enabled=false;
            BuildNewEffects();BuildGear();BuildInteractionEffects();
            focus=new Vector3(27,0,17);
            CameraAt(focus,true,1);
        }

        private void RebuildSpaces(int map){
            if(spaceArt!=null)Destroy(spaceArt);
            visualMap=map;
            var tiles=new MeshBuilder();
            for(int i=0;i<Squares.Length;i++){
                var p=World(Squares[i],0);
                var color=Tile(i) switch {
                    SupplyTile.Depot=>new Color32(161,103,57,255),SupplyTile.Delivery=>new Color32(195,136,57,255),
                    SupplyTile.Tools=>new Color32(31,103,104,255),SupplyTile.Mud=>new Color32(112,73,54,255),
                    SupplyTile.Hazard=>new Color32(111,49,43,255),SupplyTile.Rest=>new Color32(91,123,71,255),_=>new Color32(151,134,91,255)};
                bool home=i==SupplyMap.HomeNode;
                float scale=TileScale(i),lift=TileLift(i),vertical=lift/.30f;
                if(home)color=new Color32(54,106,84,255);
                void Oct(Color32 c,float y,float lo,float hi,float height) =>
                    tiles.Cylinder(c,p+Vector3.up*(y*vertical),lo*scale,hi*scale,height*vertical,8,Quaternion.identity,Mathf.PI/8,0);
                if(Tile(i)!=SupplyTile.Trail){
                    bool gift=Tile(i)==SupplyTile.Tools;
                    Oct(new Color32(71,49,35,255),.015f,1.18f,1.37f,.12f);
                    Oct(gift?new Color32(246,218,127,255):home?new Color32(249,207,123,255):new Color32(226,192,128,255),.135f,1.37f,1.27f,.13f);
                    Oct(color,.260f,1.14f,1.11f,.035f);
                    var top=p+Vector3.up*(lift+.012f);
                    if(home){
                        var flag=new Color32(255,231,169,255);
                        tiles.Box(flag,top+new Vector3(-.23f,0,0),new Vector3(.13f,.022f,1.12f));
                        tiles.Box(flag,top+new Vector3(.08f,0,.21f),new Vector3(.65f,.022f,.40f));
                        tiles.Box(flag,top+new Vector3(-.17f,0,-.53f),new Vector3(.52f,.022f,.12f));
                    }else{
                        if(gift){
                            var edge=new Color32(249,214,132,255);
                            for(int d=0;d<4;d++){
                                float a=d*Mathf.PI*.5f+Mathf.PI*.25f;
                                var mark=top+new Vector3(Mathf.Cos(a)*.903f,0,Mathf.Sin(a)*.903f);
                                tiles.Box(edge,mark,new Vector3(.12f,.025f,.12f),Quaternion.Euler(0,45,0));
                            }
                        }
                        Glyph(tiles,top,Tile(i),Mathf.Min(1.08f,scale));
                    }
                }
            }
            spaceArt=tiles.Emit("Selected board layout",transform);
            int specials=0;float maxDelta=0f;
            for(int i=0;i<Squares.Length;i++){
                if(Tile(i)==SupplyTile.Trail)continue;
                specials++;
                maxDelta=Mathf.Max(maxDelta,terrain.SupplyFootprintDelta(Squares[i],1.37f*TileScale(i)));
            }
            Grounded&=maxDelta<=.045f;
            Debug.Log($"[Board coverage] map={map} visible special={specials} bare trail={Squares.Length-specials} footprint={maxDelta:F4} pass={Grounded}");
            if(sandRings[0]!=null){
                for(int i=0;i<Squares.Length;i++){
                    var p=World(Squares[i],TileLift(i)+.06f);
                    CombatLook.Circle(sandRings[i],Squares[i],1.37f*TileScale(i)+.14f,p.y,1,16);
                    CombatLook.Circle(halos[i],Squares[i],1.37f*TileScale(i)+.14f,p.y);
                }
            }
        }
        private static void Glyph(MeshBuilder mesh,Vector3 p, SupplyTile tile,float scale)
        {
            var ink=new Color32(255,234,181,255);
            void Bar(float x,float z,float w,float h,float angle=0) =>
                mesh.Box(ink,p+new Vector3(x,0,z)*scale,new Vector3(w*scale,.026f,h*scale),Quaternion.Euler(0,angle,0),0);
            switch(tile){
                case SupplyTile.Depot:
                    Bar(0,-.22f,.67f,.12f);Bar(0,-.01f,.91f,.16f);Bar(0,.22f,.73f,.16f);Bar(0,.40f,.30f,.14f);break;
                case SupplyTile.Delivery:
                    Bar(0,-.35f,.66f,.13f);Bar(0,-.15f,.15f,.34f);Bar(0,.14f,.44f,.39f);
                    Bar(-.32f,.23f,.11f,.28f);Bar(.32f,.23f,.11f,.28f);Bar(0,.34f,.80f,.10f);break;
                case SupplyTile.Tools:
                    Bar(0,-.47f,1.02f,.08f);Bar(-.47f,-.20f,.08f,.54f);Bar(.47f,-.20f,.08f,.54f);
                    Bar(0,.13f,1.17f,.15f);Bar(0,-.17f,.13f,.67f);
                    Bar(-.17f,.31f,.49f,.12f,40);Bar(.17f,.31f,.49f,.12f,-40);break;
                case SupplyTile.Mud:
                    Bar(-.20f,.25f,.57f,.10f,-13);Bar(.18f,.01f,.64f,.10f,13);Bar(-.10f,-.27f,.56f,.10f,-13);break;
                case SupplyTile.Hazard:
                    // Graphic board-game warning, not a device model.
                    Bar(-.30f,-.05f,.10f,.81f,-27);Bar(.30f,-.05f,.10f,.81f,27);
                    Bar(0,-.39f,.91f,.10f);Bar(0,.03f,.10f,.30f);Bar(0,-.23f,.10f,.09f);break;
                case SupplyTile.Rest:
                    Bar(0,.21f,.65f,.085f);Bar(0,-.02f,.73f,.18f);Bar(.25f,-.19f,.10f,.26f);Bar(-.25f,-.19f,.10f,.26f);break;
                default:
                    Bar(-.156f,.045f,.12f,.47f,43);Bar(.156f,.045f,.12f,.47f,-43);break;
            }
        }

        internal bool WideView {get;private set;}
        internal void Overview(){Exploring=false;overviewUntil=Time.unscaledTime<overviewUntil?-1:Time.unscaledTime+8f;}

        internal bool Exploring {get;private set;}
        internal int PulseTile => pulseTile;
        internal bool ShowingPulse => pulseTile>=0&&Time.unscaledTime-pulseTime<.94f;
        private bool canPreview;
        private int panSeat=-1,lastLanding,pulseTile=-1;
        private float pulseTime;
        private Vector2 pan;
        private LineRenderer landingRing,landingCore,landingBeam;

        private void AnimateLanding(){
            bool on=ShowingPulse&&Tile(pulseTile)!=SupplyTile.Trail;
            landingRing.enabled=landingCore.enabled=landingBeam.enabled=on;
            if(!on)return;
            float t=Mathf.Clamp01((Time.unscaledTime-pulseTime)/.94f);
            var pos=Squares[pulseTile];
            float y=World(pos,TileLift(pulseTile)+.03f).y;
            Color c=Tile(pulseTile) switch{
                SupplyTile.Depot=>new Color(1f,.77f,.32f),SupplyTile.Delivery=>new Color(1f,.94f,.57f),
                SupplyTile.Mud=>new Color(.95f,.48f,.28f),SupplyTile.Rest=>new Color(.59f,1f,.55f),
                SupplyTile.Hazard=>new Color(1f,.39f,.23f),SupplyTile.Tools=>new Color(.38f,.9f,1f),_=>new Color(1f,.97f,.71f)};
            c.a=(1-t)*.96f;
            landingRing.startColor=landingRing.endColor=c;landingCore.startColor=landingCore.endColor=c;
            landingBeam.startColor=c;c.a=0;landingBeam.endColor=c;
            CombatLook.Circle(landingRing,pos,1.18f+t*.78f,y+.055f);
            CombatLook.Circle(landingCore,pos,.92f+t*.22f,y+.10f);
            landingBeam.SetPosition(0,new Vector3(pos.x,y+.09f,pos.y));
            landingBeam.SetPosition(1,new Vector3(pos.x,y+1.00f+(1-t)*.38f,pos.y));
        }

        private void ApplyPreview(ref Vector3 aim,float dt){
            // Toggle, not hold. Spectators always keep the turn camera.
            var keys=Keyboard.current;
            bool available=canPreview&&(state.Phase==SupplyPhase.Roll||state.Phase==SupplyPhase.Fork||
                state.Phase==SupplyPhase.Action);
            if(!available){Exploring=false;panSeat=-1;return;}
            if(panSeat!=state.Active){Exploring=false;panSeat=state.Active;}
            if(keys==null)return;
            if(keys.leftCtrlKey.wasPressedThisFrame||keys.rightCtrlKey.wasPressedThisFrame){
                Exploring=!Exploring;
                if(Exploring){pan=new Vector2(aim.x,aim.z);overviewUntil=-1;}
            }
            if(!Exploring)return;
            Vector2 input=new((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),
                (keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
            var forward=view.transform.forward;forward.y=0;forward.Normalize();
            var right=view.transform.right;right.y=0;right.Normalize();
            Vector3 motion=Vector3.ClampMagnitude(forward*input.y+right*input.x,1f)*dt*17.5f;
            pan.x=Mathf.Clamp(pan.x+motion.x,4f,66f);
            pan.y=Mathf.Clamp(pan.y+motion.z,2f,45f);
            aim=World(pan,0);
        }

        internal void Present(SupplyView next,bool selectable)
        {
            state=next;canPreview=selectable;
            if(next.Roll>0&&(next.Phase==SupplyPhase.Walking||next.Phase==SupplyPhase.Fork)){
                dieSeat=next.Active;dieFace=next.Roll;
            }
            if(next.Phase==SupplyPhase.Lobby){cueNode=dieSeat=hoverNode=hoverSeat=-1;}

            if(!selectable||gearSeat!=next.Active)ClearGear();
            if(next.Phase==SupplyPhase.Lobby){seenFlight=0;flyingSeat=-1;plane.SetActive(false);ShowItemTargets(0,-1,-1);burstSeen=0;burstNode=-1;}
            if(next.BurstSerial>burstSeen){burstSeen=next.BurstSerial;burstNode=next.BurstNode;burstStart=Time.unscaledTime;}
            if(next.FlightSerial>seenFlight&&next.FlightSeat>=0&&next.FlightFrom>=0&&next.FlightTo>=0){
                seenFlight=next.FlightSerial;flyingSeat=next.FlightSeat;airTime=Time.unscaledTime;
                airFrom=World(Squares[next.FlightFrom],.5f);airTo=World(Squares[next.FlightTo],.5f);
            }
            for(int s=0;s<sandRings.Length;s++)sandRings[s].enabled=(next.Traps&(1L<<s))!=0;
            if(next.Phase==SupplyPhase.Lobby){lastLanding=0;pulseTile=-1;Exploring=false;}
            else if(next.LandingSerial>lastLanding&&next.LandingNode>=0){
                lastLanding=next.LandingSerial;pulseTile=next.LandingNode;pulseTime=Time.unscaledTime;
            }
            bool live=next.Phase!=SupplyPhase.Lobby&&!next.MiniOnly;
            if(live&&next.MapId!=visualMap)RebuildSpaces(next.MapId);
            for(int i=0;i<pawns.Length;i++)
            {
                bool visible=live&&i<next.Players.Length;
                pawns[i].gameObject.SetActive(visible);
                if(!visible){nodes[i]=-1;continue;}
                int skin=next.Players[i].Character;
                if(skin!=skins[i]){
                    if(figures[i]!=null)Destroy(figures[i].gameObject);
                    figures[i]=skin<0?SupplyFigures.Create(pawns[i],i,playerPalette[i]):SupplyFigures.CreateSkin(pawns[i],skin,playerPalette[i]);
                    skins[i]=skin;
                }
                int n=next.Players[i].Node;
                int count=0,slot=0;
                for(int k=0;k<next.Players.Length;k++)if(next.Players[k].Node==n){if(k<i)slot++;count++;}
                int front=count<=3?count:(count+1)/2;
                int row=slot<front?0:1, col=row==0?slot:slot-front;
                int cols=row==0?front:count-front;
                float x=(col-(cols-1)*.5f)*(count>=4?1.01f:1.22f);
                float z=count<=3?(slot==1&&count==3?.45f:-.13f):(row==0?-.68f:.65f);
                var nextPos=World(Squares[n],TileLift(n))+new Vector3(x,0,z);
                figures[i].localScale=Vector3.one*(count>=4?.68f:count==3?.77f:.89f);
                if(nodes[i]==n&&(to[i]-nextPos).sqrMagnitude<.0001f)continue;
                origins[i]=nodes[i];
                from[i]=pawns[i].position;
                to[i]=nextPos;
                followRoad[i]=origins[i]>=0&&System.Array.IndexOf(SupplyMap.Next[origins[i]],n)>=0;
                teleported[i]=origins[i]>=0&&origins[i]!=n&&!followRoad[i];
                if(origins[i]<0)pawns[i].position=to[i];
                nodes[i]=n;moved[i]=origins[i]<0?1:0;
            }

            ClearForkPreview();
            foreach(var line in paths)if(line!=null)line.enabled=false;
            foreach(var halo in halos)halo.enabled=false;
            activeRing.enabled=live&&next.Phase!=SupplyPhase.Finished;
            if(live&&selectable&&!resultLocked&&next.Phase==SupplyPhase.Fork)
            {
                int n=next.Players[next.Active].Node;
                foreach(int j in SupplyMap.Next[n]){paths[n,j].enabled=true;halos[j].enabled=true;}
            }
        }

        private int previewBranch=-1;
        private readonly System.Collections.Generic.List<(LineRenderer line,Color start,Color end)> previewLinks=new();
        private void ClearForkPreview(){
            previewBranch=-1;
            foreach(var link in previewLinks){
                link.line.startColor=link.start;
                link.line.endColor=link.end;
                link.line.enabled=false;
            }
            previewLinks.Clear();
        }
        internal void ShowForkPreview(int first){
            if(first==previewBranch)return;
            ClearForkPreview();
            if(first<0||state==null||state.Phase!=SupplyPhase.Fork||!canPreview||Exploring)return;
            int root=state.Players[state.Active].Node;
            var route=SupplyGeometry.BranchTrace(root,first,state.Left,out _);
            if(route.Length==0)return;
            previewBranch=first;
            var tint=paths[root,first].startColor;
            for(int i=1;i<route.Length;i++){
                var link=paths[route[i-1],route[i]];
                if(link==null)break;
                previewLinks.Add((link,link.startColor,link.endColor));
                tint.a=.67f-i*.06f;
                link.startColor=link.endColor=tint;link.enabled=true;
            }
        }

        private void CameraAt(Vector3 center,bool overview,float alpha)
        {
            Vector3 offset=overview?new Vector3(-4,52,-54):new Vector3(-4.25f,12.8f,-17.8f);
            view.transform.position=Vector3.Lerp(view.transform.position,center+offset,alpha);
            view.transform.rotation=Quaternion.Slerp(view.transform.rotation,Quaternion.LookRotation(-offset),alpha);
        }

        private void LateUpdate()
        {
            if(state==null||view==null)return;
            float dt=Time.unscaledDeltaTime;
            if(coverAngle){
                PoseCoverCamera();
                return;
            }
            if(logisticsAngle>=0){
                Vector3 scenicAim=logisticsAngle switch{0=>ValleyArt.CargoYardFocus,1=>ValleyArt.StaticHullFocus,_=>ValleyArt.FlightApronFocus};
                Vector3 offset=logisticsAngle switch{0=>new Vector3(-7.8f,7.6f,-10.85f),1=>new Vector3(8.8f,7.8f,-11.2f),_=>new Vector3(-8.4f,9.25f,-12.0f)};
                view.transform.SetPositionAndRotation(scenicAim+offset,Quaternion.LookRotation(-offset));
                return;
            }
            if(historyAngle>=0){
                Vector3 target=historyAngle switch {
                    0=>ValleyArt.HistoricRoofPoint+new Vector3(.6f,.32f,-.10f),
                    1=>ValleyArt.AirfieldPoint+new Vector3(.15f,.32f,.85f),
                    _=>ValleyArt.SupplyShelterPoint+new Vector3(.45f,-.04f,-.05f)
                };
                Vector3 offset=historyAngle==1?new Vector3(7.4f,12.3f,-11.7f):historyAngle==0?new Vector3(-4.9f,7.4f,-8.7f):new Vector3(-3.8f,6.0f,-7.25f);
                view.transform.SetPositionAndRotation(target+offset,Quaternion.LookRotation(-offset));
                return;
            }
            if(archiveAngle){
                Vector3 target=rampAngle?new Vector3(63.35f,2.9f,16.2f):new Vector3(59.4f,3.8f,11.9f);
                Vector3 offset=rampAngle?new Vector3(10.4f,12.85f,-14.8f):new Vector3(-8.1f,10.2f,-13.9f);
                view.transform.SetPositionAndRotation(target+offset,Quaternion.LookRotation(-offset));
                return;
            }
            bool live=state.Phase!=SupplyPhase.Lobby&&!state.MiniOnly&&state.Players.Length>0;
            for(int i=0;i<pawns.Length;i++)
            {
                if(nodes[i]<0)continue;
                var root=pawns[i];
                var prev=root.position;
                moved[i]=Mathf.Min(1,moved[i]+dt*2.65f);
                float t=Mathf.SmoothStep(0,1,moved[i]);
                Vector3 p;
                if(followRoad[i]&&t<1)
                {
                    var route=Route(origins[i],nodes[i]);
                    Vector2 d=OnRoute(route,t);
                    var shift=Vector3.Lerp(from[i]-World(route[0],.30f),to[i]-World(route[route.Length-1],.30f),t);
                    if(Mathf.Abs(d.y-18)<1.1f&&Mathf.Abs(d.x-28)<3.2f)shift.z*=.54f;
                    p=World(d,.30f)+shift;
                }
                else if(teleported[i]&&t<1)
                    p=t<.5f?from[i]:to[i]; // The return card is not a road crossing.
                else p=Vector3.Lerp(from[i],to[i],t);
                root.position=p;
                var dxy=p-prev;dxy.y=0;
                if(dxy.sqrMagnitude>.00012f&&followRoad[i])
                    root.rotation=Quaternion.Slerp(root.rotation,Quaternion.LookRotation(dxy),Mathf.Clamp01(dt*16));
                else if(moved[i]>=1)
                    root.rotation=Quaternion.Slerp(root.rotation,Quaternion.Euler(0,200+i*9,0),Mathf.Clamp01(dt*4));
                figures[i].localPosition=Vector3.up*(t<1?.15f*Mathf.Abs(Mathf.Sin(t*Mathf.PI*3)):.023f*Mathf.Sin(Time.unscaledTime*3+i));
            }
            DrawGear();DrawInteractionEffects();
            bool air=DrawNewEffects();
            bool wide=!live||Time.unscaledTime<overviewUntil||state.Phase==SupplyPhase.Finished||state.Phase==SupplyPhase.Flight;
            Vector3 aim=new(35,1.0f,13.5f);
            WideView=wide;
            if(live)
            {
                var pawn=pawns[state.Active];
                activeRing.enabled=state.Phase!=SupplyPhase.Finished&&Tile(nodes[state.Active])!=SupplyTile.Trail;
                if(activeRing.enabled)CombatLook.Circle(activeRing,new Vector2(pawn.position.x,pawn.position.z),.55f,pawn.position.y+.05f);
                if(!wide)
                {
                    aim=pawn.position+new Vector3(-.50f,.12f,.95f);
                    if(state.Phase==SupplyPhase.Fork)
                    {
                        var exits=SupplyMap.Next[nodes[state.Active]];
                        foreach(int j in exits){
                            var delta=Squares[j]-Squares[nodes[state.Active]];
                            aim+=new Vector3(delta.x,0,delta.y)*.24f;
                        }
                    }
                }
            }
            if(live&&!wide)ApplyPreview(ref aim,dt);
            else if(live&&canPreview&&Keyboard.current is Keyboard kb&&(kb.leftCtrlKey.wasPressedThisFrame||kb.rightCtrlKey.wasPressedThisFrame))
            {overviewUntil=-1;wide=false;WideView=false;aim=pawns[state.Active].position;ApplyPreview(ref aim,dt);}
            if(air&&state.Phase==SupplyPhase.Roll&&!Exploring){aim=flightFocus;wide=false;WideView=false;}
            AnimateLanding();
            focus=Vector3.Lerp(focus,aim,1-Mathf.Exp(-dt*5f));
            CameraAt(focus,wide,1-Mathf.Exp(-dt*5f));
        }
    }
}





















