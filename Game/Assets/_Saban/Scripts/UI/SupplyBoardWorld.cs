using Saban.Core;
using Saban.Combat;
using Saban.Visuals;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;

namespace Saban.UI
{
    internal sealed partial class SupplyBoardWorld : MonoBehaviour
    {
        private static readonly Vector2[] ValleyCells=BuildSquares(0);
        private Vector2[] Squares=ValleyCells;
        private static readonly Vector2[] GalleryCells=BuildSquares(SupplyRoomRules.QuangTriMap);
        private bool Gallery=>visualMap==SupplyRoomRules.QuangTriMap;
        private ValleyArt galleryTerrain;
        private readonly System.Collections.Generic.Dictionary<(int,int),Vector2[]> gardenPaths=new();
        private static Vector2[] BuildSquares(int map){
            var pts=new Vector2[SupplyMap.CellCount];
            var cells=SupplyGeometry.BoardCells(map);
            for(int i=0;i<pts.Length;i++){var p=cells[i];pts[i]=new Vector2(p.X,p.Z);}
            return pts;
        }
        private static readonly Vector2[] EstuaryCells=BuildSquares(SupplyRoomRules.BachDangMap);
        private readonly System.Collections.Generic.Dictionary<(int,int),Vector2[]> tideRoutes=new();
        private readonly GameObject[] boardSpaces=new GameObject[SupplyRoomRules.MapCount];
        private readonly GameObject[] boardRoads=new GameObject[4];
        private ValleyArt valleyTerrain,estuaryTerrain;
        private bool valleySupported;
        private bool Estuary=>visualMap==SupplyRoomRules.BachDangMap;
        private int proofFocus=-2;
        internal int MarkedCount{get;private set;}
        private Vector2[] BoardRoute(int a,int b)
        {
            if(Museum){
                if(!museumPaths.TryGetValue((a,b),out var route))
                    museumPaths.Add((a,b),route=ValleyArt.MuseumCourse(MuseumCells,a,b));
                return route;
            }
            if(Gallery){
                if(!gardenPaths.TryGetValue((a,b),out var walk))
                    gardenPaths.Add((a,b),walk=ValleyArt.GalleryCourse(GalleryCells,a,b));
                return walk;
            }
            if(!Estuary)return Route(a,b);
            if(tideRoutes.TryGetValue((a,b),out var path))return path;
            path=ValleyArt.EstuaryCourse(EstuaryCells,a,b);
            tideRoutes.Add((a,b),path);
            return path;
        }
        private Vector3 BoardCenter=>Museum?new Vector3(0,0,-5):Gallery?new Vector3(0,1.8f,-7):Estuary?new Vector3(0,.75f,-3):new Vector3(28,1,23);
        internal void ProofBoardView(int node,int round)
        {
            // A frozen camera only. The match state still controls both crossings.
            proofFocus=Mathf.Clamp(node,-1,SupplyMap.CellCount-1);
            Debug.Log($"[Board view] map={visualMap} node={proofFocus} round={round} high={SupplyRoomRules.TideHigh(round)}");
        }
        internal void PreviewBoard(int map)
        {
            if(state!=null&&state.Phase!=SupplyPhase.Lobby)return;
            SelectBoard(map,1);
        }
        private void SelectBoard(int map,int round)
        {
            if(map!=visualMap){
                ClearForkPreview();
                foreach(var line in paths)if(line!=null)line.enabled=false;
                foreach(var halo in halos)halo.enabled=false;
                if(roadArt!=null)roadArt.SetActive(false);
                if(spaceArt!=null)spaceArt.SetActive(false);
                visualMap=map;
                Squares=Museum?MuseumCells:Gallery?GalleryCells:Estuary?EstuaryCells:ValleyCells;
                EnsureMuseum();
                if(Gallery&&galleryTerrain==null){
                    var links=new int[Squares.Length][];
                    var grades=new float[Squares.Length];
                    for(int i=0;i<links.Length;i++){
                        links[i]=SupplyRoomRules.AllNext(map,i);
                        grades[i]=SupplyGeometry.QuangTriWalkHeight(i);
                    }
                    galleryTerrain=ValleyArt.PaintGallery(transform,Resources.Load<Shader>("SabanGallery"),Squares,grades,links,BoardRoute);
                }
                if(galleryTerrain!=null)galleryTerrain.gameObject.SetActive(Gallery);
                if(Estuary&&estuaryTerrain==null){
                    var links=new int[Squares.Length][];
                    for(int i=0;i<links.Length;i++)links[i]=SupplyRoomRules.AllNext(map,i);
                    estuaryTerrain=ValleyArt.PaintEstuary(transform,Resources.Load<Shader>("SabanEstuary"),
                        Squares,links,BoardRoute);
                }
                valleyTerrain.gameObject.SetActive(!Estuary&&!Gallery&&!Museum);
                if(estuaryTerrain!=null)estuaryTerrain.gameObject.SetActive(Estuary);
                terrain=Museum?museumTerrain:Gallery?galleryTerrain:Estuary?estuaryTerrain:valleyTerrain;
                Grounded=Museum||Gallery||Estuary||valleySupported;
                colorGrade.saturation.Override(Museum?-1:Gallery?2:Estuary?-3f:-12f);
                BuildRoads();
                RebuildSpaces(map);
                focus=BoardCenter;
                panSeat=-1;Exploring=false;overviewUntil=-1;
            }
            if(Museum) museumTerrain.SetMuseumLamps(state!=null&&state.MapId==map&&state.SpotlightMask>0?
                state.SpotlightMask:SupplyRoomRules.SpotlightForRound(round),PlayerInputGate.ReduceMotion);
            if(Gallery)galleryTerrain.SetGalleryRain(SupplyRoomRules.RainRound(round),PlayerInputGate.ReduceMotion);
            if(Estuary)estuaryTerrain.SetEstuaryTide(SupplyRoomRules.TideHigh(round));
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
        private float TileScale(int i)=>Museum?(Tile(i)==SupplyTile.Trail?.55f:Tile(i)==SupplyTile.Delivery?.83f:
            Mathf.Abs(Squares[i].y)<10?.65f:.72f):Gallery?(Tile(i)==SupplyTile.Trail?.55f:Tile(i)==SupplyTile.Depot?.79f:.90f):i==SupplyMap.HomeNode?1.15f:Tile(i) switch {
            SupplyTile.Depot=>1.08f,SupplyTile.Delivery=>1.04f,SupplyTile.Tools=>1.03f,
            SupplyTile.Hazard=>.82f,SupplyTile.Mud=>.67f,SupplyTile.Rest=>.56f,_=>.55f
        };
        private float TileLift(int i)=>Museum?(Tile(i)==SupplyTile.Trail?.020f:Tile(i)==SupplyTile.Delivery?.16f:.04f):Gallery?(Tile(i)==SupplyTile.Trail?.020f:.060f):i==SupplyMap.HomeNode?.30f:Tile(i) switch {
            SupplyTile.Trail=>.020f,SupplyTile.Rest=>.14f,SupplyTile.Mud=>.18f,SupplyTile.Hazard=>.265f,_=>.30f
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
            var p=ValleyCells[a];var q=ValleyCells[b];var d=q-p;
            // Shape the eastern civilian footpaths as gentle bends with a readable
            // decision point. These same traces drive terrain grading and pawn motion.
            var controls=(a,b) switch{
                (20,21)=>new[]{new Vector2(80f,17f),new Vector2(78f,14f)},
                (22,23)=>new[]{new Vector2(72f,-6f),new Vector2(69f,-13f)},
                (44,45)=>new[]{new Vector2(58f,4f),new Vector2(62f,10f)},
                (42,45)=>new[]{new Vector2(64f,21f),new Vector2(68f,18f)},
                (42,43)=>new[]{new Vector2(58f,20f),new Vector2(55f,15f)},
                _=>null
            };
            if(controls!=null){
                var c=controls[0];var e=controls[1];
                float length=Vector2.Distance(p,c)+Vector2.Distance(c,e)+Vector2.Distance(e,q);
                int samples=Mathf.Max(8,Mathf.CeilToInt(length*1.8f));
                path=new Vector2[samples+1];
                for(int i=0;i<=samples;i++){
                    float t=i/(float)samples,u=1-t;
                    path[i]=p*(u*u*u)+c*(3*u*u*t)+e*(3*u*t*t)+q*(t*t*t);
                }
                RouteCache.Add((a,b),path);return path;
            }
            float bend=(a,b) switch{
                (13,14) or (26,27)=>0,
                (4,50)=>-.74f,(51,52)=>.66f,(52,53)=>-1.0f,(54,55)=>.62f,
                (15,56)=>.71f,(56,57)=>-.85f,(57,58)=>1.11f,(58,18)=>-.77f,
                (21,22)=>-.61f,(22,59)=>1.06f,(59,19)=>.94f,(31,12)=>.70f,
                _=>Mathf.Sin(a*1.183f+b*.423f)*Mathf.Min(1.08f,d.magnitude*.062f)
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
            return (Mathf.Abs(p.y-18)<1.38f||Mathf.Abs(p.y+11)<1.38f) ? across*.17f:0;
        }
        private Vector3 World(Vector2 p,float y)=>new(p.x,y+(Museum?terrain.MuseumRoadY(p):Gallery?terrain.GalleryRoadY(p):Estuary?terrain.TideRoadY(p):Deck(p)+(terrain!=null?terrain.SupplyGroundY(p):0)),p.y);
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
            float low=terrain.SupplyGroundY(Squares[33]);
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
            RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=56;RenderSettings.fogEndDistance=174;
            view.backgroundColor=RenderSettings.fogColor;
            view.orthographic=false;view.fieldOfView=44;view.nearClipPlane=.2f;view.farClipPlane=270;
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
            valleyTerrain=terrain;valleySupported=Grounded;
            BuildRoads();
            RebuildSpaces(0);
            for(int i=0;i<pawns.Length;i++)
            {
                var pawn=new GameObject("Porter "+(i+1)).transform;
                pawn.SetParent(transform);pawns[i]=pawn;
                figures[i]=SupplyFigures.Create(pawn,i,colors[i]);CachePawnRig(i);figures[i].localScale=Vector3.one*.89f;
                nodes[i]=-1;pawn.gameObject.SetActive(false);
            }
            activeRing=CombatLook.NewLine("Active porter",transform,new Color(1,.94f,.55f),.064f,true);
            activeRing.enabled=false;
            landingRing=CombatLook.NewLine("Landing ripple",transform,Color.white,.09f,true);
            landingCore=CombatLook.NewLine("Landing core",transform,Color.white,.05f,true);
            landingBeam=CombatLook.NewLine("Landing beam",transform,Color.white,.11f);
            landingBeam.positionCount=2; landingRing.enabled=landingCore.enabled=landingBeam.enabled=false;
            BuildNewEffects();BuildGear();BuildInteractionEffects();
            focus=new Vector3(28,0,23);
            CameraAt(focus,true,1);
        }

        private void BuildRoads()
        {
            int style=Museum?3:Gallery?2:Estuary?1:0;
            var tiles=boardRoads[style]!=null?null:new MeshBuilder();
            for(int i=0;i<Squares.Length;i++)
            {
                var p=World(Squares[i],0);
                halos[i]??=CombatLook.NewLine("Choice tile",transform,new Color(1f,.93f,.54f),.087f,true);
                CombatLook.Circle(halos[i],Squares[i],1.37f*TileScale(i)+.14f,p.y+TileLift(i)+.06f);
                halos[i].enabled=false;
                var destinations=SupplyRoomRules.AllNext(visualMap,i);
                foreach(int j in destinations)
                {
                    var route=BoardRoute(i,j);
                    bool alternate=destinations.Length>1&&j==destinations[1];
                    Color light=alternate?new Color(.72f,1f,.69f,.95f):new Color(1f,.86f,.43f,.94f);
                    paths[i,j]??=CombatLook.NewLine("Choice route",transform,light,.11f);
                    var line=paths[i,j];line.startColor=line.endColor=light;
                    line.positionCount=route.Length;
                    for(int k=0;k<route.Length;k++)line.SetPosition(k,World(route[k],.34f));
                    line.enabled=false;
                    if(tiles==null||Estuary&&((i==13&&j==18)||(i==33&&j==46)))continue;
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
            if(tiles!=null)boardRoads[style]=tiles.Emit("Route chevrons",transform);
            roadArt=boardRoads[style];
            roadArt.SetActive(!coverAngle);
        }

        // An engraved, worn brass ring is a step. It follows local ground height
        // at every vertex, never a raised reward plate or a mark between squares.
        private const float InlayLift=.065f;
        private void Inlay(MeshBuilder mesh,int node)
        {
            var soil=new Color32(96,68,45,255);
            var gold=new Color32(240,206,140,255);
            var sand=new Color32(184,145,94,255);
            Vector3 V(int i,float radius){
                float a=Mathf.PI*(2*i+1)/16;
                return World(Squares[node]+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,InlayLift);
            }
            var center=World(Squares[node],InlayLift);
            for(int k=0;k<16;k++)
            {
                void Band(float inner,float outer,Color32 c)=>
                    mesh.Quad(c,V(k,inner),V(k+1,inner),V(k+1,outer),V(k,outer));
                Band(.735f,.83f,soil);
                Band(.565f,.735f,gold);
                Band(.48f,.565f,soil);
                Band(.13f,.48f,sand);
                mesh.Triangle(soil,center,V(k+1,.125f),V(k,.125f));
            }
        }

        private float MarkerFootprintDelta(Vector2 point,float radius,float centerY){
            float worst=0f;
            for(int ring=1;ring<=2;ring++)
                for(int ray=0;ray<32;ray++){
                    float a=ray*Mathf.PI/16f;
                    var sample=point+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(radius*ring*.5f);
                    worst=Mathf.Max(worst,Mathf.Abs(World(sample,0).y-centerY));
                }
            return worst;
        }

        private void RebuildSpaces(int map){
            visualMap=map;
            var tiles=boardSpaces[map]!=null?null:new MeshBuilder();
            int inlays=0,specials=0;float maxDelta=0f;
            for(int i=0;i<Squares.Length;i++){
                var p=World(Squares[i],0);
                bool home=!Museum&&!Gallery&&i==SupplyMap.HomeNode;
                float scale=TileScale(i),lift=TileLift(i),vertical=lift/.30f;
                float radius=Tile(i)==SupplyTile.Trail&&!home?.83f:1.37f*scale;
                maxDelta=Mathf.Max(maxDelta,MarkerFootprintDelta(Squares[i],radius,p.y));
                if(!home&&Tile(i)==SupplyTile.Trail){
                    if(tiles!=null){
                        bool start=false;
                        if(Gallery||Museum)for(int s=0;s<SupplyRoomRules.BoardCapacity;s++)start|=SupplyRoomRules.StartNode(map,s)==i;
                        if(start){
                            var mark=World(Squares[i],InlayLift);
                            tiles.Cylinder(new Color32(31,83,81,255),mark,.75f,.011f,16);
                            for(int side=-1;side<=1;side+=2){
                                var foot=mark+new Vector3(side*.19f,.015f,-side*.088f);
                                var canvas=new Color32(255,238,168,255);
                                tiles.Cylinder(canvas,foot,.129f,.011f,9);
                                tiles.Cylinder(canvas,foot+new Vector3(0,0,.194f),.115f,.011f,9);
                                tiles.Cylinder(canvas,foot+new Vector3(0,0,-.207f),.098f,.011f,9);
                            }
                        }else Inlay(tiles,i);
                    }
                    inlays++;continue;
                }
                specials++;
                if(tiles==null)continue;
                if(Museum){MuseumSpace(tiles,i,p);continue;}
                var color=Tile(i) switch {
                    SupplyTile.Depot=>new Color32(161,103,57,255),SupplyTile.Delivery=>new Color32(195,136,57,255),
                    SupplyTile.Tools=>new Color32(31,103,104,255),SupplyTile.Mud=>new Color32(112,73,54,255),
                    SupplyTile.Hazard=>new Color32(111,49,43,255),SupplyTile.Rest=>new Color32(91,123,71,255),_=>new Color32(151,134,91,255)};
                int cargo=Estuary?SupplyRoomRules.CrateAt(i):0;
                if(cargo!=0)color=cargo switch{
                    1=>new Color32(49,112,64,255),2=>new Color32(107,73,142,255),_=>new Color32(177,84,43,255)};
                int archive=Gallery?SupplyRoomRules.ArchiveAt(i):0;
                if(Gallery)color=archive switch{
                    1=>new Color32(154,84,31,255),2=>new Color32(38,100,117,255),
                    4=>new Color32(102,67,132,255),_=>new Color32(133,57,45,255)};
                if(home)color=new Color32(54,106,84,255);
                void Oct(Color32 c,float y,float lo,float hi,float height) =>
                    tiles.Cylinder(c,p+Vector3.up*(y*vertical),lo*scale,hi*scale,height*vertical,8,Quaternion.identity,Mathf.PI/8,0);
                bool gift=Tile(i)==SupplyTile.Tools;
                Oct(new Color32(71,49,35,255),.015f,1.18f,1.37f,.12f);
                var rim=cargo switch{
                    1=>new Color32(160,226,143,255),2=>new Color32(214,175,244,255),4=>new Color32(255,176,119,255),
                    _=>gift?new Color32(246,218,127,255):home?new Color32(249,207,123,255):new Color32(226,192,128,255)};
                if(Gallery&&!home)rim=archive switch{
                    1=>new Color32(255,191,77,255),2=>new Color32(115,226,230,255),
                    4=>new Color32(214,168,246,255),_=>new Color32(255,239,187,255)};
                Oct(rim,.135f,1.37f,1.27f,.13f);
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
                    if(Gallery)GalleryGlyph(tiles,top,archive);
                    else Glyph(tiles,top,Tile(i),Mathf.Min(1.08f,scale));
                }
            }
            if(tiles!=null)boardSpaces[map]=tiles.Emit("Selected board layout",transform);
            spaceArt=boardSpaces[map];
            spaceArt.SetActive(!coverAngle);
            MarkedCount=inlays+specials;
            Grounded&=maxDelta<=.045f&&MarkedCount==SupplyMap.CellCount;
            Debug.Log($"[Board coverage] map={map} visible special={specials} inlays={inlays} marked={MarkedCount}/{SupplyMap.CellCount} footprint={maxDelta:F4} pass={Grounded}");
            if(sandRings[0]!=null){
                for(int i=0;i<Squares.Length;i++){
                    var p=World(Squares[i],TileLift(i)+.06f);
                    CombatLook.Circle(sandRings[i],Squares[i],1.37f*TileScale(i)+.14f,p.y,1,16);
                    CombatLook.Circle(halos[i],Squares[i],1.37f*TileScale(i)+.14f,p.y);
                }
            }
        }

        private static void GalleryGlyph(MeshBuilder mesh,Vector3 at,int kind)
        {
            void Mark(float x,float z,float w,float h,float yaw=0){
                mesh.Box(new Color32(255,242,202,255),at+new Vector3(x,0,z),new Vector3(w,.020f,h),Quaternion.Euler(0,yaw,0),0);
            }
            if(kind==1){
                Mark(0,-.27f,.80f,.095f);Mark(0,.27f,.80f,.095f);
                Mark(-.36f,0,.09f,.55f);Mark(.36f,0,.09f,.55f);
                Mark(-.12f,-.06f,.35f,.09f,-44);Mark(.05f,-.06f,.33f,.09f,44);Mark(.20f,.11f,.11f,.11f);
            }else if(kind==2){
                Mark(0,0,.17f,.78f,39);Mark(-.28f,-.34f,.09f,.11f,39);Mark(.31f,.38f,.18f,.10f,39);
                Mark(.17f,-.36f,.53f,.078f);
            }else if(kind==4){
                Mark(-.14f,.11f,.49f,.095f,32);Mark(.14f,.11f,.49f,.095f,-32);
                Mark(0,-.28f,.85f,.085f);Mark(-.39f,0,.08f,.6f);Mark(.39f,0,.08f,.6f);Mark(0,.27f,.82f,.07f);
            }else{
                Mark(-.23f,.025f,.36f,.55f,-8);Mark(.23f,.025f,.36f,.55f,8);
                Mark(0,-.34f,.15f,.105f);Mark(-.25f,-.32f,.35f,.065f);Mark(.25f,-.32f,.35f,.065f);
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
            pan.x=Mathf.Clamp(pan.x+motion.x,Museum?-58:Gallery?-56:Estuary?-55f:-30f,Museum?58:Gallery?57:Estuary?55f:94f);
            pan.y=Mathf.Clamp(pan.y+motion.z,Museum?-43:Gallery?-47:Estuary?-47f:-21f,Museum?43:Gallery?47:Estuary?47f:76f);
            aim=World(pan,0);
        }

        internal void Present(SupplyView next,bool selectable)
        {
            state=next;canPreview=selectable;
            SelectBoard(next.Phase==SupplyPhase.Lobby||next.MiniOnly?0:next.MapId,next.Round);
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

            for(int i=0;i<pawns.Length;i++)
            {
                bool visible=live&&i<next.Players.Length;
                pawns[i].gameObject.SetActive(visible);
                if(!visible){nodes[i]=-1;motionRoutes[i]=null;continue;}
                int skin=next.Players[i].Character;
                if(skin!=skins[i]){
                    if(figures[i]!=null)Destroy(figures[i].gameObject);
                    figures[i]=skin<0?SupplyFigures.Create(pawns[i],i,playerPalette[i]):SupplyFigures.CreateSkin(pawns[i],skin,playerPalette[i]);
                    skins[i]=skin;
                    CachePawnRig(i);
                }
                int n=next.Players[i].Node;
                int count=0,slot=0;
                for(int k=0;k<next.Players.Length;k++)if(next.Players[k].Node==n){if(k<i)slot++;count++;}
                int front=count<=3?count:(count+1)/2;
                int row=slot<front?0:1, col=row==0?slot:slot-front;
                int cols=row==0?front:count-front;
                float x=(col-(cols-1)*.5f)*(count>=4?1.01f:1.22f);
                float z=count<=3?(slot==1&&count==3?.45f:-.13f):(row==0?-.68f:.65f);
                var nextPos=PawnGround(n,x,z);
                formationScale[i]=count>=4?.68f:count==3?.77f:.89f;
                if(nodes[i]==n&&(to[i]-nextPos).sqrMagnitude<.0001f)continue;
                origins[i]=nodes[i];
                from[i]=pawns[i].position;
                to[i]=nextPos;
                followRoad[i]=origins[i]>=0&&System.Array.IndexOf(SupplyRoomRules.AllNext(visualMap,origins[i]),n)>=0;
                teleported[i]=origins[i]>=0&&origins[i]!=n&&!followRoad[i];
                motionRoutes[i]=followRoad[i]?new PawnRoute(BoardRoute(origins[i],n)):null;
                if(origins[i]<0){pawns[i].position=to[i];displayScale[i]=formationScale[i];}
                nodes[i]=n;moved[i]=origins[i]<0?1:0;
            }

            ClearForkPreview();
            foreach(var line in paths)if(line!=null)line.enabled=false;
            foreach(var halo in halos)halo.enabled=false;
            activeRing.enabled=live&&next.Phase!=SupplyPhase.Finished;
            if(live&&selectable&&!resultLocked&&next.Phase==SupplyPhase.Fork)
            {
                int n=next.Players[next.Active].Node;
                foreach(int j in SupplyRoomRules.Next(visualMap,n,next.Round)){paths[n,j].enabled=true;halos[j].enabled=true;}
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
            var route=SupplyGeometry.BranchTrace(visualMap,state.Round,root,first,state.Left,out _);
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

        private static readonly Vector3 CloseOffset=new(-4.6f,14.3f,-20.4f);
        private float galleryForkRadius;
        private Vector3 FrameBoardFork(int origin,int[] exits)
        {
            if(Museum)return FrameMuseumFork(origin,exits);
            // Project the arcs into camera space, not just the chord endpoints.
            // Account for the centered 1600x900 input stage on taller and wider screens.
            Quaternion rotation=Quaternion.LookRotation(-CloseOffset);
            Quaternion inverse=Quaternion.Inverse(rotation);
            var pivot=World(Squares[origin],0);
            var box=new Bounds(Vector3.zero,Vector3.zero);
            foreach(int exit in exits){
                var path=BoardRoute(origin,exit);
                for(int k=0;k<path.Length;k+=4)box.Encapsulate(inverse*(World(path[k],0)-pivot));
                var end=World(Squares[exit],0);
                box.Encapsulate(inverse*(end-pivot));
                box.Encapsulate(inverse*(end+Vector3.up*2.75f-pivot));
            }
            var ext=box.extents;
            float aperture=Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
            float horiz=aperture*Mathf.Min(view.aspect,16f/9)*.82f;
            float vert=aperture*Mathf.Min(1,view.aspect*9/16)*.71f;
            galleryForkRadius=Mathf.Max(CloseOffset.magnitude,
                ext.z+Mathf.Max((ext.x+1.2f)/horiz,(ext.y+1.27f)/vert));
            return pivot+rotation*box.center;
        }

        private void CameraAt(Vector3 center,bool overview,float alpha)
        {
            Vector3 offset=overview?(Museum?new Vector3(-5,89,-76):Gallery?new Vector3(-5,93,-80):Estuary?new Vector3(-7,102,-95):new Vector3(-7,82,-91)):CloseOffset;
            if(!overview&&(state?.Phase==SupplyPhase.Fork||MuseumCrossing))
                offset=proofFocus< -1?offset.normalized*galleryForkRadius:offset*(Gallery?1.44f:1.23f);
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
            UpdatePawnMotion(dt);
            museumBranch=-1;
            if(Museum)museumTerrain.AnimateMuseumLamps();
            DrawGear();DrawInteractionEffects();
            bool air=DrawNewEffects();
            bool wide=!live||Time.unscaledTime<overviewUntil||state.Phase==SupplyPhase.Finished||state.Phase==SupplyPhase.Flight;
            Vector3 aim=BoardCenter;
            WideView=wide;
            if(live)
            {
                var pawn=pawns[state.Active];
                activeRing.enabled=state.Phase!=SupplyPhase.Finished&&Tile(nodes[state.Active])!=SupplyTile.Trail;
                if(activeRing.enabled)CombatLook.Circle(activeRing,new Vector2(pawn.position.x,pawn.position.z),.55f,pawn.position.y+.05f);
                if(!wide)
                {
                    aim=pawn.position+new Vector3(-.50f,.12f,.95f);
                    if(Museum)MuseumTrack(state.Active,ref aim);
                    if(state.Phase==SupplyPhase.Fork)
                    {
                        var exits=SupplyRoomRules.Next(visualMap,nodes[state.Active],state.Round);
                        if(proofFocus< -1)aim=FrameBoardFork(nodes[state.Active],exits);
                        else foreach(int j in exits){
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
            if(proofFocus>=-1){
                WideView=wide=proofFocus<0;
                aim=wide?BoardCenter:World(Squares[proofFocus],.35f);
                focus=aim;CameraAt(focus,wide,1);return;
            }
            if(Museum){
                focus=aim;
                CameraAt(focus,wide,1-Mathf.Exp(-dt*(wide?6.6f:9.6f)));
                return;
            }
            focus=Vector3.Lerp(focus,aim,1-Mathf.Exp(-dt*5f));
            CameraAt(focus,wide,1-Mathf.Exp(-dt*5f));
        }
    }
}
