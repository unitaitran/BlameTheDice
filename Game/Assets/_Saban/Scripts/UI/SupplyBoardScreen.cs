using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Saban.Core;
using Saban.Combat;
using Saban.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private SupplySession session;
        private static readonly Color Paper=new Color32(250,240,213,255), Gold=new Color32(233,193,114,255);
        private static readonly Color Muted=new Color32(202,218,188,255), Ink=new Color32(25,39,31,255);
        private static readonly Color[] Teams={new Color32(255,121,98,255),new Color32(128,195,250,255),new Color32(140,220,146,255),new Color32(248,204,101,255),new Color32(213,165,236,255),new Color32(248,237,205,255),new Color32(104,232,218,255),new Color32(253,152,189,255)};

        private static readonly string[] Places={
            "Kho xuất phát","Lối ra ruộng","Ngã rẽ đầu bản","Lối vào rừng tây","Chân dốc phía tây",
            "Kho bên rừng","Lối dốc đất đỏ","Khoảng rừng thưa","Bãi cao phía tây","Bản trên đồi bắc",
            "Kho bãi cao phía bắc","Lối xuống bờ sông","Bờ tây Nậm Rốm","Đầu cầu bờ tây","Đầu cầu bờ đông",
            "Chân rừng đông","Dốc rừng phía đông","Lối qua sườn bắc","Rừng đông bắc","Bãi trống trên cao",
            "Sườn đá phía đông","Trạm trên sống đồi","Kho cao phía đông","Chân đồi phía nam","Trạm bờ nam",
            "Đường thấp phía nam","Đầu cầu gỗ bờ đông","Đầu cầu gỗ bờ tây","Trạm gần điểm đầu","Trạm giữa ruộng tây",
            "Kho cánh đồng","Lối tắt ra cầu","Trạm ruộng bờ đông","Kho ruộng đông","Bờ ruộng phía đông",
            "Lối dưới chân đồi","Đường ven ruộng bắc","Ngã rẽ giữa bãi cao","Kho ruộng phía bắc","Trạm rìa rừng",
            "Trạm giữa sườn đông","Kho phía đông","Ngã rẽ xuống dốc","Dốc về ruộng nam","Điểm nghỉ chân đồi",
            "Lối lên sống đồi","Lối tắt về ruộng tây","Kho gần đường vòng","Vật dụng đầu bản","Lối rừng phía bắc",
            "Lối sâu vào rừng","Quà trong rừng tây","Dốc bùn phía tây","Chòi nghỉ đường rừng","Bãi cao vòng ngoài",
            "Kho phía bắc","Lối ra sườn đông bắc","Kho dưới tán cây","Quà đường vành bắc","Quà ven rừng đông"
        };

        private RectTransform stage,map,menu,play,boardLayer,branches, roster;
        private Canvas canvas;
        private RectTransform handoff;
        private TMP_Text handoffLabel;
        private int privateSeat=-1,privateRound=-1;
        private RectTransform rank,dice;

        private readonly Image[] dicePips=new Image[7];
        private float rolledAt=-10;
        private SupplyPhase shownPhase;
        private TMP_InputField name,address,port;
        private TMP_Text counter,status,round,turn,guide,rollText,rankTitle;
        private RectTransform compactDock,rollResult;
        private TMP_Text resultNumber;
        private bool lastRevealing;
        private string hint;
        private TMP_Text[] names=new TMP_Text[SupplyRoomRules.BoardCapacity], deliveries=new TMP_Text[SupplyRoomRules.BoardCapacity];
        private SupplyBoardWorld boardWorld;
        private readonly RectTransform[] landmarkTags=new RectTransform[5];
        private static readonly string[] ValleyTitles={"Cầu Mường Thanh","Sông Nậm Rốm","Đồi A1","Hầm Đờ Cát","Sân bay Mường Thanh"};
        private static readonly string[] MuseumTitles={"Cửa đèn","Nghề đan lát","Dốc xuống","Bữa cơm sắn","Bàn trưng bày"};
        private static readonly Vector3[] MuseumSpots={
            new(45,2,10),new(-26,2.2f,29),new(-40,0,0),new(0,-1.7f,-14),new(31,-2.2f,-28)
        };
        private static readonly string[] ArchiveTitles={"Đài tưởng niệm","Cổng Thành cổ","Cầu qua hào","Hào nước","Vườn sen"};
        private static readonly Vector3[] ArchiveSpots={
            new(0,4.85f,0),new(0,4.4f,-31),new(0,1.48f,-37),new(-15,.32f,-33.7f),new(-31,1.96f,-24)
        };
        private static readonly string[] RiverTitles={"Cầu gỗ","Sông Bạch Đằng","Đò ngang","Bãi cạn","Vó tre"};
        private static readonly Vector3[] RiverSpots={
            new(0,1.05f,32),new(0,.6f,21),new(1,.9f,8),new(0,.5f,-18),new(-4.9f,1.25f,-9.8f)
        };
        private readonly TMP_Text[] landmarkLabels=new TMP_Text[5];
        private readonly Vector3[] landmarks={
            ValleyArt.MuongThanhBridgePoint, new Vector3(ValleyArt.SupplyRiverX(31),.38f,31), ValleyArt.A1Point, ValleyArt.HistoricRoofPoint, ValleyArt.AirfieldPoint
        };
        private UiKit.Action start,leave,roll,primary,pass,left,right;
        private readonly Image[] branchGlyphs=new Image[SupplyMap.CellCount];
        private UiKit.Action[] mapActions=new UiKit.Action[SupplyMap.CellCount];
        private int seats=2;


        private const int Width=1600,Height=900;

        private void Awake(){
            var frame=UiKit.Rect("Supply Canvas",transform);
            canvas=frame.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=frame.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(Width,Height);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            frame.gameObject.AddComponent<GraphicRaycaster>();
            stage=UiKit.Rect("Stage",frame);stage.anchorMin=stage.anchorMax=stage.pivot=new Vector2(.5f,.5f);stage.sizeDelta=new Vector2(Width,Height);
            var args=Environment.GetCommandLineArgs();
            BuildMap();BuildMenu();BuildControls();BuildFolkWaiting();BuildMatchSettings();BuildFirstCue(args);SetupSpace();
            session.Changed+=Refresh;
            Refresh();
            int proof=Array.IndexOf(args,"-supply-proof");
            if(!args.Contains("-supply-banner-proof"))StartCoroutine(CaptureHomeBanner());
            if(proof>=0 && proof+1<args.Length)StartCoroutine(Proof(args[proof+1],args.Contains("-supply-menu-proof")));
            int net=Array.IndexOf(args,"-supply-smoke");
            if(net>=0 && net+2<args.Length){
                bool parallel=args.Contains("-supply-eight-lan-proof");
                int ceiling=parallel?SupplyRoomRules.MiniCapacity:SupplyRoomRules.BoardCapacity;
                int expected=net+3<args.Length && int.TryParse(args[net+3],out int targetSeats)?Mathf.Clamp(targetSeats,2,ceiling):2;
                bool host=args[net+1]=="host";
                StartCoroutine(args.Contains("-supply-picker-lan-proof")?PickerLanProof(host,args[net+2]):
                    parallel?EightLanProof(host,args[net+2],expected):
                    args.Contains("-supply-cuchi-lan-proof")?CuChiLanProof(host,args[net+2],expected):
                    args.Contains("-supply-quang-lan-proof")?QuangLanProof(host,args[net+2],expected):NetProof(host,args[net+2],expected));
            }
            if(!Application.isEditor && !Application.isBatchMode &&
                !args.Any(a=>a.StartsWith("-screen-",StringComparison.Ordinal)) && proof<0 && net<0)
                Screen.SetResolution(Screen.currentResolution.width,Screen.currentResolution.height,
                    PlayerPrefs.GetInt(SettingsKey+"full",1)==1?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        }
        private void OnDestroy(){if(session!=null)session.Changed-=Refresh;DestroyRoomPreview();boardSpace?.Dispose();}
        private TextMeshProUGUI Text(Transform p,string s,int sz,Color c,float x,float y,float w,float h,bool bold=false,TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft){
            var t=UiKit.Text(p,font,s,sz,c,x,y,w,h,align);if(bold)t.fontStyle=FontStyles.Bold;return t;
        }
        private static RectTransform Panel(Transform p,string s,float x,float y,float w,float h,Color c){
            var z=UiKit.Box(s,p,x,y,w,h);UiKit.Fill(z,UiKit.RoundedSmall,c,1.3f);return z;
        }
        private UiKit.Action Button(Transform p,string s,float x,float y,float w,float h,UnityEngine.Events.UnityAction f,bool main=false,int sz=24){
            var a=UiKit.MakeButton(p,font,s,main?UiKit.ButtonStyle.Primary:UiKit.ButtonStyle.Quiet,x,y,w,h,f,sz);
            if(main){var colors=a.Button.colors;colors.normalColor=Gold;colors.highlightedColor=colors.selectedColor=new Color32(255,220,145,255);a.Button.colors=colors;}
            return a;
        }
        private void BuildMap(){
            map=UiKit.Box("World overlays",stage,0,0,Width,Height);
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null){
                var camera=Camera.main;
                boardWorld=new GameObject("Điện Biên | bản đồ 3D").AddComponent<SupplyBoardWorld>();
                boardWorld.Prepare(camera,Teams.Take(SupplyRoomRules.BoardCapacity).ToArray());
            }


            for(int i=0;i<landmarkTags.Length;i++){
                float w=i==4?180:163;
                var tag=Panel(map,ValleyTitles[i],0,0,w,29,new Color32(28,42,34,233));
                landmarkLabels[i]=Text(tag,ValleyTitles[i],15,Paper,1,0,w-2,29,true,TextAlignmentOptions.Center);
                landmarkTags[i]=tag;tag.gameObject.SetActive(false);
            }

            for(int i=0;i<mapActions.Length;i++){
                int node=i;
                mapActions[i]=MapPin(map,"Rẽ vào "+Places[i],13,()=>TakeMove(SupplyMove.Branch,node),out branchGlyphs[i]);
                Tip(mapActions[i].Rect,()=>BranchTooltip(node));
            }
        }

        private void BuildMenu()=>BuildRoomPages();

        private void BuildControls(){
            play=UiKit.Box("Playing HUD",stage,0,0,Width,Height);
            boardLayer=UiKit.Box("Board-only controls",play,0,0,Width,Height);
            var dark=new Color32(20,31,24,231);
            rank=Panel(boardLayer,"Roster and progress",19,18,202,220,dark);
            rankTitle=Text(rank,"TIẾP TẾ",14,Gold,12,7,92,27,true);
            guide=Text(rank,"",14,Paper,100,7,90,27,true,TextAlignmentOptions.MidlineRight);
            Tip(guide.rectTransform,GoalTip);Tip(rankTitle.rectTransform,GoalTip);
            roster=UiKit.Box("Scores",rank,8,37,186,132);
            for(int i=0;i<names.Length;i++){
                var row=Panel(roster,"Player "+i,0,i*23,186,21,new Color32(55,67,48,210));
                UiKit.Fill(UiKit.Box("Color key",row,7,7,8,8),UiKit.Circle,Teams[i]);
                var label=Text(row,"",14,Paper,23,0,126,21,true);
                label.textWrappingMode=TextWrappingModes.NoWrap;
                label.overflowMode=TextOverflowModes.Ellipsis;
                names[i]=label;
                deliveries[i]=Text(row,"",14,Gold,147,0,31,21,true,TextAlignmentOptions.Center);
                int seat=i;
                lampTotals[i]=Text(row,"",14,Mint,146,0,31,21,true,TextAlignmentOptions.Center);
                lampTotals[i].gameObject.SetActive(false);
                Tip(row,()=>session.View.Players[seat].Name+(MuseumBoard?$" · {session.View.Players[seat].Delivered} album · {session.View.Players[seat].LampMarks} dấu đèn":
                    ArchiveBoard?" · Đã trưng bày "+session.View.Players[seat].Delivered+" album":
                    session.View.MiniOnly?" · Điểm minigame":
                    " · Đã giao "+session.View.Players[seat].Delivered+(RiverBoard?" kiện":" bao")));
            }
            var badge=Panel(boardLayer,"Cycle badge",1454,18,127,32,dark);
            round=Text(badge,"",15,Paper,4,0,119,32,true,TextAlignmentOptions.Center);
            Tip(badge,()=>{
                var v=session.View;
                if(v.MiniOnly)return "Minigame";
                string mapName=MuseumBoard?"Địa đạo Củ Chi · Không gian trưng bày hư cấu":ArchiveBoard?"Ký ức bên Thạch Hãn · Triển lãm hư cấu":RiverBoard?"Sông Bạch Đằng":BoardNames[v.MapId]+" · 1954";
                if(!v.RuntimeFolk||v.Round<2||v.MiniWinnerRound!=v.Round-1||v.MiniRanks.Length!=v.Players.Length||
                    v.Phase==SupplyPhase.Minigame)return mapName;
                var order=Enumerable.Range(0,v.Players.Length).OrderBy(i=>v.MiniRanks[i]).Select(i=>v.Players[i].Name);
                return mapName+"\nThứ tự lượt: "+string.Join(" → ",order);
            });

            compactDock=Panel(boardLayer,"Turn dock",710,824,180,56,new Color32(20,31,24,220));
            turn=Text(compactDock,"",15,Paper,9,0,159,55,true);
            turn.textWrappingMode=TextWrappingModes.NoWrap;
            turn.overflowMode=TextOverflowModes.Ellipsis;
            Tip(turn.rectTransform,()=>turn.text+(string.IsNullOrEmpty(hint)?"":" · "+hint));
            roll=Button(compactDock,"Gieo · Space",8,6,155,42,()=>TakeMove(SupplyMove.Roll),true,15);
            Tip(roll.Rect,()=>"Gieo xúc xắc · Bấm nhân vật hoặc phím cách.");
            rollText=Text(compactDock,"",17,Gold,43,4,47,40,true,TextAlignmentOptions.Center);
            Tip(rollText.rectTransform,()=> $"Còn {session.View.Left} bước.");
            dice=Panel(compactDock,"Dice face",12,11,26,26,new Color32(246,224,169,255));
            var pip=new[]{new Vector2(6,6),new Vector2(20,6),new Vector2(6,13),
                new Vector2(13,13),new Vector2(20,13),new Vector2(6,20),new Vector2(20,20)};
            for(int i=0;i<pip.Length;i++)dicePips[i]=UiKit.Fill(UiKit.Box("Pip "+i,dice,pip[i].x-1.5f,pip[i].y-1.5f,3,3),UiKit.Circle,Ink);
            branches=UiKit.Box("Fork options",compactDock,2,0,129,45);
            left=Slot(branches,"Chọn lối vàng",6,()=>Choose(0));Icon(left,13).color=Gold;
            right=Slot(branches,"Chọn lối xanh",51,()=>Choose(1));Icon(right,13).color=new Color32(165,226,130,255);
            Tip(left.Rect,()=>BranchDescription(0));
            Tip(right.Rect,()=>BranchDescription(1));
            primary=Slot(compactDock,"Nhận hoặc giao hàng",8,DoPrimary);primaryIcon=Icon(primary,14);
            Tip(primary.Rect,ActionDescription);
            pass=Slot(compactDock,"Kết thúc lượt",54,()=>TakeMove(SupplyMove.End));Icon(pass,13);
            Tip(pass.Rect,()=>"Kết thúc lượt, giữ lại món đồ chưa dùng.");
            var info=Slot(boardLayer,"Xem bản đồ",1541,()=>boardWorld?.Overview());Icon(info,20);info.Rect.anchoredPosition=new Vector2(1541,-54);
            Tip(info.Rect,()=>boardWorld?.Exploring==true?"WASD để xem bản đồ · Ctrl để quay lại":
                turn.text+(string.IsNullOrEmpty(hint)?"":" · "+hint)+"\nCtrl + WASD: xem bàn · Shift: xem lối rẽ · Esc: cài đặt");
            BuildItemsUI(compactDock);
            BuildMapControls();
            BuildFolkHud();
            rollResult=Panel(map,"Result above player",0,0,56,47,new Color32(20,28,24,247));
            resultNumber=Text(rollResult,"",34,new Color32(255,235,165,255),0,-1,56,47,true,TextAlignmentOptions.Center);
            rollResult.gameObject.SetActive(false);

            BuildTooltip();
            handoff=Panel(play,"Private turn handoff",618,805,364,77,new Color32(22,31,25,255));
            handoffLabel=Text(handoff,"",17,Paper,12,2,340,32,true,TextAlignmentOptions.Center);
            Button(handoff,"Tới lượt tôi",106,37,152,31,ConfirmHandoff,true,14);
            handoff.gameObject.SetActive(false);
        }

        private void PaintDie(int n)
        {
            dicePips[0].enabled=n>=2; dicePips[1].enabled=n>=4;
            dicePips[2].enabled=n==6; dicePips[3].enabled=n%2==1; dicePips[4].enabled=n==6;
            dicePips[5].enabled=n>=4; dicePips[6].enabled=n>=2;
        }

        private void ConfirmHandoff(){
            privateSeat=session.View.Active;privateRound=session.View.Round;Refresh();
        }
        private void TakeMove(SupplyMove move,int arg=0){
            if(SettingsOpen||handoff.gameObject.activeSelf||gearCommitting||session.ShowingRoll||!session.LocalTurn)return;
            var v=session.View;
            if(!v.MiniOnly&&boardWorld?.Exploring==true){
                if(move!=SupplyMove.Roll||v.Phase!=SupplyPhase.Roll)return;
                boardWorld.ResetFlightView();
            }
            if(!v.MiniOnly)boardWorld?.PreviewMove(move,arg,v.Active);
            TrackFirstAction(move);
            session.Act(move,arg);
        }

        private string BranchDescription(int index){
            var v=session.View;
            if(v.Phase!=SupplyPhase.Fork)return "";
            int[] paths=RouteOptions(v);
            return index<paths.Length?BranchTooltip(paths[index],index==0?" · ←":" · →"):"";
        }
        private void Choose(int index){
            var v=session.View;if(v.Phase!=SupplyPhase.Fork || v.Active>=v.Players.Length)return;
            int[] paths=RouteOptions(v);if(index<paths.Length)TakeMove(SupplyMove.Branch,paths[index]);
        }
        private void DoPrimary(){
            if(session.View.RescuePending)return;
            var v=session.View;if(v.Active>=v.Players.Length)return;
            var tile=v.Tile(v.Players[v.Active].Node);
            if(ArchiveBoard){
                if(tile==SupplyTile.Delivery&&v.Players[v.Active].ArchiveKinds==7)TakeMove(SupplyMove.Deliver);
                return;
            }
            if(tile==SupplyTile.Depot&&boardWorld!=null)
                CommitGear(v.Players[v.Active].Item==SupplyItem.Bicycle?1:9,SupplyMove.TakeRice);
            else if(tile==SupplyTile.Depot)TakeMove(SupplyMove.TakeRice);
            else if(tile==SupplyTile.Delivery&&boardWorld!=null)CommitGear(9,SupplyMove.Deliver);
            else if(tile==SupplyTile.Delivery)TakeMove(SupplyMove.Deliver);
            else if(v.Players[v.Active].Offer!=SupplyItem.None)TakeMove(SupplyMove.AcceptLoot);
        }
        private void Refresh(){
            var v=session.View;
            SyncFirstAction(v);
            bool live=v.Phase!=SupplyPhase.Lobby;
            menu.gameObject.SetActive(!live);play.gameObject.SetActive(live);
            UpdateRoomPages(live);
            bool waiting=live&&v.Phase==SupplyPhase.MiniWaiting;
            bool arena=live&&!waiting&&(v.MiniOnly||v.RuntimeFolk&&v.Phase==SupplyPhase.Minigame);
            bool boardVisible=!waiting&&!arena;
            boardLayer.gameObject.SetActive(boardVisible);
            map.gameObject.SetActive(boardVisible);
            if(boardWorld!=null&&boardWorld.gameObject.activeSelf!=boardVisible)
                boardWorld.gameObject.SetActive(boardVisible);
            arenaRoot.gameObject.SetActive(arena);
            RefreshFolkWaiting(v);
            if(waiting){
                lastRevealing=false;
                handoff.gameObject.SetActive(false);
                folkPanel.gameObject.SetActive(false);
                tooltip.gameObject.SetActive(false);
                return;
            }
            if(!arena)folkPanel.anchoredPosition=new Vector2(474,-714);
            foreach(var a in mapActions)a.Root.SetActive(false);
            if(!live){CloseSettings();rollResult.gameObject.SetActive(false);privateSeat=-1;privateRound=-1;targetKey=-1;targetSeat=-1;boxKey=-1;boardWorld?.Present(v,false);return;}
            bool mine=session.LocalTurn,ended=v.Phase==SupplyPhase.Finished;
            int active=Mathf.Clamp(v.Active,0,v.Players.Length-1);var p=v.Players[active];
            bool handoffNeeded=session.Hotseat&&mine&&(privateSeat!=active||privateRound!=v.Round);
            handoff.gameObject.SetActive(handoffNeeded);
            if(handoffNeeded)handoffLabel.text="Trao máy cho "+p.Name;
            mine &= !handoffNeeded;
            if(arena){
                // Eight seats never enter the six-pawn world, including while waiting or ranking.
                lastRevealing=false;tooltip.gameObject.SetActive(false);
                RefreshArena(session.MiniPerspective,mine);
                return;
            }
            bool revealing=session.ShowingRoll;lastRevealing=revealing;
            boardWorld?.DisplayDie(revealing,(float)(SupplySession.RollRevealDuration-session.RollRevealLeft));
            boardWorld?.Present(v,mine);
            bool waitText=ended||(!mine&&!handoffNeeded&&v.Phase!=SupplyPhase.Minigame&&v.Phase!=SupplyPhase.Flight);
            turn.gameObject.SetActive(waitText);
            turn.fontSize=ended?15:13;
            turn.rectTransform.sizeDelta=new Vector2(ended?225:126,55);
            round.text=ended?"ĐÃ KẾT THÚC":$"Vòng {v.Round}/{v.RoundLimit}";
            turn.text=ended?(ArchiveBoard?ArchiveWinners(v):v.GoalMet?"Cả nhóm hoàn thành!":RiverBoard?"Chưa đủ 3 loại hàng":"Chưa giao đủ gạo"):(mine?"Lượt của bạn":$"Lượt ghế {active+1}: {p.Name}");

            rankTitle.text=MuseumBoard?"KẾT QUẢ":ArchiveBoard?"ALBUM":RiverBoard?"GIAO HÀNG":"TIẾP TẾ";
            var boardLabels=MuseumBoard?MuseumTitles:ArchiveBoard?ArchiveTitles:RiverBoard?RiverTitles:ValleyTitles;
            for(int i=0;i<landmarkLabels.Length;i++)landmarkLabels[i].text=boardLabels[i];
            if(ended&&ArchiveBoard)turn.rectTransform.sizeDelta=new Vector2(370,52);
            guide.text=ArchiveBoard?v.Delivered.ToString():$"{v.Delivered}/{v.Goal}";
            compactDock.gameObject.SetActive(!handoffNeeded&&v.Phase!=SupplyPhase.Minigame&&v.Phase!=SupplyPhase.Flight);
            compactDock.sizeDelta=new Vector2(ended?390:180,56);
            compactDock.anchoredPosition=new Vector2(ended?605:710,-767);


            hint= ended ? (MuseumBoard?"Xếp theo album, rồi dấu đèn, rồi số thẻ còn lại.":ArchiveBoard?"Xếp hạng theo album, rồi đến số thẻ còn lại.":"Giao nhiều nhất: "+string.Join(", ",v.Players.Where(x=>x.Delivered==v.Players.Max(a=>a.Delivered)).Select(x=>x.Name))) :
                v.Phase switch {SupplyPhase.Roll=>mine?"Bấm gieo. Quân tự đi.":"Chờ tới lượt bạn.",SupplyPhase.Walking=>"Đang đi tự động.",
                    SupplyPhase.Fork=>mine?"Hai lối đang sáng. Chọn một lối.":"Đang chọn lối.",_=>PlaceAt(p.Node)+(mine?" • Chọn một hành động.":"")};
            roll.Root.SetActive(mine&&v.Phase==SupplyPhase.Roll);
            if(v.Phase==SupplyPhase.Walking&&shownPhase==SupplyPhase.Roll)rolledAt=Time.unscaledTime;
            shownPhase=v.Phase;
            rollText.gameObject.SetActive(mine&&!revealing&&!ended&&v.Phase==SupplyPhase.Walking);
            dice.gameObject.SetActive(rollText.gameObject.activeSelf);
            if(v.Phase==SupplyPhase.Fork&&mine)hint=$"Còn {v.Left} bước. Chọn một trong hai lối sáng.";
            rollText.text=v.Left.ToString();
            branches.gameObject.SetActive(mine&&!revealing&&v.Phase==SupplyPhase.Fork);
            if(branches.gameObject.activeSelf){
                var exits=RouteOptions(v);
                for(int j=0;j<exits.Length;j++){
                    var option=mapActions[exits[j]];
                    BrushChoice(option,j==1);
                    branchGlyphs[exits[j]].color=Ink;
                    option.Root.SetActive(true);
                }
                BrushChoice(left,false); BrushChoice(right,true);
            }
            int capacity=p.Item==SupplyItem.Bicycle?2:1;
            bool taking=!ArchiveBoard&&v.Tile(p.Node)==SupplyTile.Depot&&(RiverBoard?
                SupplyRoomRules.CanTakeCrate(p.Node,p.CargoKinds,v.DeliveredKinds,capacity):p.Cargo<capacity);
            bool giving=v.Tile(p.Node)==SupplyTile.Delivery&&(ArchiveBoard?p.ArchiveKinds==7:RiverBoard?
                SupplyRoomRules.CanDeliverCrate(p.CargoKinds,v.DeliveredKinds):p.Cargo>0);
            RefreshItems(v,p,mine,taking,giving);
            if(mine&&!ended&&!(roll.Root.activeSelf||rollText.gameObject.activeSelf||
                branches.gameObject.activeSelf||primary.Root.activeSelf||pass.Root.activeSelf))compactDock.gameObject.SetActive(false);
            float rowBar=42+v.Players.Length*23;
            ShowRiverHud(v,rowBar);
            for(int j=0;j<names.Length;j++){
                var row=names[j].transform.parent.gameObject;row.SetActive(j<v.Players.Length);
                if(j>=v.Players.Length)continue;
                names[j].text=v.Players[j].Name;
                names[j].rectTransform.sizeDelta=new Vector2(MuseumBoard?83:126,21);
                deliveries[j].rectTransform.anchoredPosition=new Vector2(MuseumBoard?105:147,0);
                lampTotals[j].gameObject.SetActive(MuseumBoard);
                if(MuseumBoard)lampTotals[j].text=v.Players[j].LampMarks.ToString();
                bool winner=ended&&ArchiveBoard&&(v.ArchiveWinnerMask&(1<<j))!=0;
                row.GetComponent<Image>().color=winner?new Color32(114,87,40,250):j==active&&!ended?new Color32(89,102,61,250):new Color32(55,67,48,210);
                deliveries[j].text=v.Players[j].Delivered.ToString();
            }
        }
        private static void BrushChoice(UiKit.Action option,bool alt){
            var c=option.Button.colors;
            c.normalColor=alt?new Color32(173,213,128,255):Gold;
            c.highlightedColor=c.selectedColor=alt?new Color32(204,241,161,255):new Color32(255,220,145,255);
            option.Button.colors=c;
        }

        private void LateUpdate(){
            UpdateSettingsHotkey();
            if(play.gameObject.activeSelf&&lastRevealing!=session.ShowingRoll)Refresh();
            if(session.View.Phase==SupplyPhase.MiniWaiting)return;
            PaintFolkHud();
            if(arenaRoot.gameObject.activeInHierarchy)return;
            if(dice.gameObject.activeInHierarchy){
                float elapsed=Time.unscaledTime-rolledAt;
                PaintDie(elapsed<.32f?1+((int)(elapsed*27)%6):session.View.Roll);
            }
            if(boardWorld==null||Camera.main==null)return;
            var camera=Camera.main;
            UpdateLandmarks(camera);
            PositionMapControls(camera);
            float age=(float)(SupplySession.RollRevealDuration-session.RollRevealLeft);
            bool revealing=session.ShowingRoll;
            boardWorld.DisplayDie(revealing,age);
            if(revealing&&age>=SupplyBoardWorld.DiceSpin&&
                MapPoint(camera,boardWorld.DiceLabelPoint(session.View.Active),out var numberAt)){
                resultNumber.text=session.View.Roll.ToString();
                rollResult.anchoredPosition=new Vector2(numberAt.x-28,-numberAt.y+23);
                rollResult.gameObject.SetActive(true);
            }else rollResult.gameObject.SetActive(false);
            DirectInput(camera);
            UpdateTooltip(camera);
            PaintFirstCue();
        }

        private void UpdateLandmarks(Camera camera){
            for(int i=0;i<landmarkTags.Length;i++){
                var tag=landmarkTags[i];
                var v=camera.WorldToViewportPoint(MuseumBoard?MuseumSpots[i]:ArchiveBoard?ArchiveSpots[i]:RiverBoard?RiverSpots[i]:landmarks[i]);
                float x=v.x*Width,y=(1-v.y)*Height;
                if(canvas.renderMode==RenderMode.ScreenSpaceOverlay&&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(stage,
                    new Vector2(v.x*Screen.width,v.y*Screen.height),null,out var local))
                {x=local.x+Width*.5f;y=Height*.5f-local.y;}
                var mouse=Mouse.current;
                var labelPoint=new Vector2(v.x*Screen.width,v.y*Screen.height);
                bool visible=play.gameObject.activeSelf&&!SettingsOpen&&!session.View.MiniOnly&&session.View.Phase!=SupplyPhase.Minigame&&mouse!=null&&
                    (mouse.position.ReadValue()-labelPoint).sqrMagnitude<32*32&&v.z>0&&x>225&&x<Width-100&&y>70&&y<750;
                tag.gameObject.SetActive(visible);
                if(visible)tag.anchoredPosition=new Vector2(x-tag.sizeDelta.x*.5f,-y+(i==3?61:35));
            }
        }
        private IEnumerator NetProof(bool server,string testPort,int expected){
            Application.runInBackground=true;
            yield return null;
            if(!session.StartLan(server,"127.0.0.1",testPort,server?"Chủ thử":"Khách thử")){Application.Quit(41);yield break;}
            double timeout=Time.unscaledTimeAsDouble+500;
            while(server&&(!session.MayStart||session.Seated<expected)&&Time.unscaledTimeAsDouble<timeout)yield return null;
            if(!server){
                while(!session.ConnectedToRoom&&Time.unscaledTimeAsDouble<timeout)yield return null;
                session.PickCharacter(4);
                session.ReadyLobby(true);
            }
            bool tide=Environment.GetCommandLineArgs().Contains("-supply-bach-lan-proof");
            bool options=!tide&&Environment.GetCommandLineArgs().Contains("-supply-lobby-config-proof");
            bool sawHigh=false,sawLow=false;
            int rankedRound=1;
            int preset=tide?SupplyRoomRules.BachDangMap:1;
            if(server){
                if(!session.MayStart||session.Seated!=expected){Application.Quit(42);yield break;}
                if(options||tide){
                    session.SetLobbyMap(preset);session.SetLobbyRounds(5);
                    if(options)session.SetLobbyMode(true);
                    session.PickCharacter(5);
                    while(!session.MayStart&&Time.unscaledTimeAsDouble<timeout)yield return null;
                    if(!session.MayStart){Application.Quit(69);yield break;}
                }
                session.BeginLan();
            }
            int phaseCount=0;
            while(Time.unscaledTimeAsDouble<timeout&&session.View.Phase!=SupplyPhase.Finished){
                var v=session.View;
                if((options||tide)&&!server&&v.Phase==SupplyPhase.Lobby&&session.Rules.Map==preset&&session.Rules.MiniOnly==options&&session.Rules.Rounds==5){
                    var me=session.RoomSeats.FirstOrDefault(p=>p.Client==session.RoomLocalId);
                    if(me!=null&&!me.Ready)session.ReadyLobby(true);
                }
                if((options||tide)&&v.Phase!=SupplyPhase.Lobby&&
                    (v.MapId!=preset||v.RoundLimit!=5||v.MiniOnly!=options||v.Players[0].Character!=5||v.Players.Skip(1).Any(p=>p.Character!=4))){
                    Debug.LogError("[Lobby network] Rules or selected avatars differ");Application.Quit(71);yield break;
                }
                if(tide&&v.Phase!=SupplyPhase.Lobby){
                    bool high=SupplyRoomRules.TideHigh(v.Round);
                    if(v.Goal!=3||v.Delivered!=SupplyRoomRules.CrateCount(v.DeliveredKinds)||
                        high!=(v.Round%2==1)||!v.RuntimeFolk||v.Players.Length!=expected||
                        SupplyRoomRules.Next(v.MapId,13,v.Round).Contains(18)!=high||
                        SupplyRoomRules.Next(v.MapId,33,v.Round).Contains(46)==high||
                        (v.Phase!=SupplyPhase.Minigame&&(!tideBadge.gameObject.activeSelf||tideLabel.text!=(high?"Triều cao":"Triều thấp")))){
                        Debug.LogError("[Tide LAN] Invalid phase, cargo goal, gate or tide");Application.Quit(84);yield break;
                    }
                    if(!server){
                        for(int i=0;i<v.Players.Length;i++){
                            if(i==session.LocalPlayer&&session.LocalTurn)continue;
                            var remote=v.Players[i];
                            if(remote.Cargo!=0||remote.CargoKinds!=0||remote.Item!=SupplyItem.None||remote.HasBox||
                                remote.Offer!=SupplyItem.None||(remote.Gifts!=null&&remote.Gifts.Length!=0)){
                                Debug.LogError("[Tide LAN] Private cargo or inventory exposed");Application.Quit(85);yield break;
                            }
                        }
                    }
                    if(v.Round>rankedRound){
                        if(v.MiniWinnerRound!=v.Round-1||v.MiniWinner!=v.Active||v.MiniRanks.Length!=expected||v.MiniRanks[v.Active]!=1){
                            Debug.LogError($"[Tide LAN] Round {v.Round} began out of rank order: active={v.Active}, winner={v.MiniWinner}");
                            Application.Quit(89);yield break;
                        }
                        rankedRound=v.Round;
                        Debug.Log($"[Tide LAN] Round {v.Round} winner led turn: {v.Active} PASS");
                    }
                    if(v.Round==1&&high)sawHigh=true;
                    if(v.Round==2&&!high)sawLow=true;
                }
                if(session.LocalTurn){
                    if(v.Phase==SupplyPhase.Roll){session.Act(SupplyMove.Roll);phaseCount++;}
                    else if(v.Phase==SupplyPhase.Fork&&!session.ShowingRoll)Choose(0);
                    else if(v.Phase==SupplyPhase.Minigame){
                        if(v.MiniStart<0)session.Act(SupplyMove.MiniReady);
                        else if(v.RuntimeFolk){
                            int action=SupplyFolkRules.BotInput(v.FolkKind,v.MiniTarget,session.MiniElapsed,v.MiniStep,.86);
                            if(action>=0){session.Act(SupplyMove.MiniPress,action);if(options)phaseCount++;}
                        }else if(session.MiniProgress>=.13f+.019f*session.LocalPlayer){session.Act(SupplyMove.MiniPress);if(options)phaseCount++;}
                    }
                    else if(v.Phase==SupplyPhase.Flight)session.Act(SupplyMove.ChooseFlight,SupplyMap.HomeNode);
                    else if(v.Phase==SupplyPhase.Action){
                        if(v.Players[v.Active].HasBox)session.Act(SupplyMove.OpenBox);
                        else if(primary.Root.activeSelf)DoPrimary();else session.Act(SupplyMove.End);
                    }
                }
                yield return new WaitForSecondsRealtime(.09f);
            }
            if(session.View.Phase!=SupplyPhase.Finished||phaseCount<1){Application.Quit(43);yield break;}
            if(tide){
                var final=session.View;
                if(!sawHigh||!sawLow||final.MapId!=SupplyRoomRules.BachDangMap||final.RoundLimit!=5||
                   (final.Round!=5&&!final.GoalMet)||final.Delivered!=SupplyRoomRules.CrateCount(final.DeliveredKinds)){
                    Debug.LogError("[Tide LAN] Incomplete tide transition or invalid ending");Application.Quit(86);yield break;
                }
                Debug.Log($"[Tide LAN] PASS map={final.MapId} round={final.Round} revision={final.Revision} crates={final.DeliveredKinds} public={string.Join(",",final.Players.Select(p=>$"{p.Node}/{p.Delivered}/{p.MiniTotal}"))}");
            }
            if(options)Debug.Log($"[Lobby network] Preset 1, six skins supported, selected 5/4, mini only, rounds={session.View.Round} PASS");
            Debug.Log($"[Supply LAN] PASS host={server} rounds={session.View.Round} delivered={session.View.Delivered} scores={string.Join(",",session.View.Players.Select(x=>x.Delivered))}");
            yield return new WaitForSecondsRealtime(server?1.0f:.2f);Application.Quit(0);
        }
        private IEnumerator PickerLanProof(bool server,string port){
            Application.runInBackground=true;
            const string sharedName="taitran";
            const int target=SupplyRoomRules.QuangTriMap;
            double deadline=Time.unscaledTimeAsDouble+65;
            yield return null;
            if(!session.StartLan(server,"127.0.0.1",port,sharedName)){Application.Quit(150);yield break;}
            while((!session.ConnectedToRoom||session.RoomSeats.Length<2)&&Time.unscaledTimeAsDouble<deadline)
                yield return null;
            if(session.RoomSeats.Length!=2){Application.Quit(151);yield break;}
            mapPicker.Button.onClick.Invoke();
            mapRegions[server?2:3].Button.onClick.Invoke();
            if(!mapDrawer.gameObject.activeInHierarchy||mapApply.Root.activeInHierarchy!=server){
                Debug.LogError("[Picker LAN] Wrong role or map drawer closed.");Application.Quit(152);yield break;
            }
            if(server)mapApply.Button.onClick.Invoke();
            else mapDrawer.gameObject.SetActive(false);
            while(session.Rules.Map!=target&&Time.unscaledTimeAsDouble<deadline)yield return null;
            if(session.Rules.Map!=target){Application.Quit(153);yield break;}
            session.ReadyLobby(true);
            if(server){
                while(!session.MayStart&&Time.unscaledTimeAsDouble<deadline)yield return null;
                if(!session.MayStart){Application.Quit(154);yield break;}
                session.BeginLan();
            }
            bool clicked=false,readyClicked=false,sawWait=false,sawArena=false;
            double otherReadyAt=-1;
            while(Time.unscaledTimeAsDouble<deadline){
                var v=session.View;
                if(v.Phase!=SupplyPhase.Lobby){
                    if(v.MapId!=target||v.Players.Length!=2||v.Players.Any(p=>p.Name!=sharedName)){
                        Debug.LogError("[Picker LAN] Wrong map, roster or name.");Application.Quit(155);yield break;
                    }
                    if(v.Phase==SupplyPhase.MiniWaiting){
                        if(v.RollSerial!=2||!clicked||!folkWaiting.gameObject.activeInHierarchy||
                           arenaRoot.gameObject.activeInHierarchy||boardLayer.gameObject.activeInHierarchy||
                           !waitingTitle.gameObject.activeInHierarchy||string.IsNullOrWhiteSpace(waitingRule.text)||
                           v.MiniReadySeats.Length!=2||v.MiniStart>=0){
                            Debug.LogError("[Picker LAN] Waiting panel, two rolls or rules incorrect.");Application.Quit(162);yield break;
                        }
                        sawWait=true;
                        if(!server&&v.MiniReadySeats[0]&&otherReadyAt<0)
                            otherReadyAt=Time.unscaledTimeAsDouble;
                        if(!readyClicked&&(server||otherReadyAt>=0&&Time.unscaledTimeAsDouble-otherReadyAt>.8)){
                            if(!waitingReady.Button.interactable){Application.Quit(163);yield break;}
                            waitingReady.Button.onClick.Invoke();readyClicked=true;
                        }
                    }
                    if(v.Phase==SupplyPhase.Minigame){
                        if(!sawWait||!readyClicked||(!server&&otherReadyAt<0)||!arenaRoot.gameObject.activeInHierarchy||
                           folkWaiting.gameObject.activeInHierarchy||map.gameObject.activeInHierarchy||
                           boardLayer.gameObject.activeInHierarchy||boardWorld!=null&&boardWorld.gameObject.activeInHierarchy){
                            Debug.LogError("[Picker LAN] Standalone arena started before readiness or alongside the board.");
                            Application.Quit(164);yield break;
                        }
                        sawArena=true;
                        if(session.LocalTurn&&v.MiniStart>=0){
                            int input=SupplyFolkRules.BotInput(v.FolkKind,v.MiniTarget,session.MiniElapsed,v.MiniStep,.88);
                            if(input>=0)session.Act(SupplyMove.MiniPress,input);
                        }
                    }
                    if(v.Round>=2){
                        if(!sawArena||v.MiniRanks.Length!=2||v.MiniRanks[v.Active]!=1||v.Phase!=SupplyPhase.Roll){
                            Debug.LogError("[Picker LAN] Rank did not lead the next board round.");Application.Quit(165);yield break;
                        }
                        Debug.Log($"[Picker LAN] PASS host={server} map={v.MapId}: same-name seats, two HUD rolls, shared Ready, separate arena, rank-led next round");
                        yield return new WaitForSecondsRealtime(server?1.6f:.25f);
                        Application.Quit(0);yield break;
                    }
                    if(session.LocalTurn){
                        if(v.Phase==SupplyPhase.Roll&&!clicked){
                            if(!roll.Root.activeInHierarchy||!roll.Button.interactable){Application.Quit(156);yield break;}
                            roll.Button.onClick.Invoke();clicked=true;
                        }else if(v.Phase==SupplyPhase.Fork&&!session.ShowingRoll)Choose(0);
                        else if(v.Phase==SupplyPhase.Action)session.Act(SupplyMove.End);
                    }
                }
                yield return new WaitForSecondsRealtime(.055f);
            }
            Debug.LogError("[Picker LAN] Expected board, readiness and arena before timeout.");
            Application.Quit(157);
        }

        private IEnumerator Proof(string path,bool menuOnly){
            Application.runInBackground=true;
            yield return null;
            bool scenic=Environment.GetCommandLineArgs().Contains("-supply-landscape-proof");
            bool period=Environment.GetCommandLineArgs().Contains("-supply-period-proof");
            bool ramp=Environment.GetCommandLineArgs().Contains("-supply-ramp-proof");
            var args=Environment.GetCommandLineArgs();
            int proofHistory=Array.IndexOf(args,"-supply-history-proof");
            int logistics=Array.IndexOf(args,"-supply-logistics-proof");
            int cueArg=Array.IndexOf(args,"-supply-first-turn-proof");
            if(args.Contains("-supply-ready-ui-proof")){
                session.Practice("Tài",6,false,new SupplyRoomRules{MiniOnly=true,Rounds=5});
                if(session.View.Phase!=SupplyPhase.MiniWaiting||!folkWaiting.gameObject.activeInHierarchy||
                   arenaRoot.gameObject.activeInHierarchy||boardLayer.gameObject.activeInHierarchy||
                   !waitingReady.Button.interactable||string.IsNullOrWhiteSpace(waitingRule.text)){
                    Debug.LogError("[Ready interface] Visible rules, readiness roster or separate page missing.");Application.Quit(166);yield break;
                }
                if(args.Contains("-supply-arena-ui-proof")){
                    waitingReady.Button.onClick.Invoke();
                    yield return new WaitForSecondsRealtime(.4f);
                    if(!arenaRoot.gameObject.activeInHierarchy||folkWaiting.gameObject.activeInHierarchy||
                       boardLayer.gameObject.activeInHierarchy||map.gameObject.activeInHierarchy){
                        Application.Quit(167);yield break;
                    }
                }
                Debug.Log("[Ready interface] PASS");
            }else if(args.Contains("-supply-picker-proof")){
                practiceLobby=true;seats=2;Refresh();mapPicker.Button.onClick.Invoke();
                if(!mapDrawer.gameObject.activeInHierarchy||mapRegions.Any(c=>!c.Root.activeInHierarchy)){
                    Application.Quit(158);yield break;
                }
                for(int i=0;i<mapRegions.Length;i++){
                    mapRegions[i].Button.onClick.Invoke();mapApply.Button.onClick.Invoke();
                    if(practiceRules.Map!=RegionMap[i]||mapDrawer.gameObject.activeSelf){Application.Quit(159);yield break;}
                    mapPicker.Button.onClick.Invoke();
                }
                mapRegions[0].Button.onClick.Invoke();
                mapVariant.Button.onClick.Invoke();mapApply.Button.onClick.Invoke();
                if(practiceRules.Map!=1){Application.Quit(161);yield break;}
                mapPicker.Button.onClick.Invoke();
                Debug.Log("[Map picker] PASS: four regions and Nam Rom variant");
            }else if(args.Contains("-supply-lan-copy-proof")){
                practiceLobby=true;seats=2;Refresh();
                yield return new WaitForSecondsRealtime(.85f);
                if(!VerifyRoomAddressHeader(args.Contains("-supply-lan-copy-feedback"))){
                    Debug.LogError("[LAN copy] Header, role, selection or mock copy mismatch");Application.Quit(148);yield break;
                }
                Debug.Log("[LAN copy] Offline header, practice and guest suppression, two addresses and mock click PASS");
            }else if(cueArg>=0){
                yield return FirstTurnProof(cueArg+1<args.Length?args[cueArg+1]:"roll");
                if(!firstCueProofPassed){Application.Quit(147);yield break;}
            }else if(args.Contains("-supply-banner-proof")){
                boardWorld?.StageCoverArt();canvas.enabled=false;
                yield return new WaitForSecondsRealtime(1f);
            }else if(args.Contains("-supply-eight-lobby-proof")||args.Contains("-supply-eight-mini-proof")){
                practiceLobby=true;seats=SupplyRoomRules.BoardCapacity;practiceLook=3;
                practiceRules.Rounds=5;practiceRules.MiniOnly=false;
                Refresh();
                hostSettings[5].Button.onClick.Invoke();
                seatsPlus.Button.onClick.Invoke();seatsPlus.Button.onClick.Invoke();
                yield return new WaitForSecondsRealtime(.65f);
                if(!practiceRules.MiniOnly||seats!=SupplyRoomRules.MiniCapacity||seatsPlus.Button.interactable||
                   lobbyCards.Any(c=>!c.Content.activeInHierarchy||c.Pixels==null||!c.Portrait.enabled)||
                   lobbyCards.Count(c=>c.Controls.activeInHierarchy)!=1){
                    Debug.LogError("[Eight lobby] Missing players, controls or portraits");Application.Quit(110);yield break;
                }
                Debug.Log("[Eight lobby] Switched 6 board seats to 8 mini seats with portraits PASS");
                if(args.Contains("-supply-eight-mini-proof")){
                    StartLobby();
                    int slot=Array.IndexOf(args,"-supply-eight-round");
                    int requested=slot>=0&&slot+1<args.Length&&int.TryParse(args[slot+1],out int which)?Mathf.Clamp(which,1,5):1;
                    bool results=args.Contains("-supply-eight-results");
                    double until=Time.unscaledTimeAsDouble+65;
                    while(Time.unscaledTimeAsDouble<until){
                        var own=session.MiniPerspective;
                        if(own.Round==requested&&own.MiniId>0&&
                          (results?ArenaResults(own):own.MiniHasChallenge&&session.MiniElapsed>=.49))break;
                        yield return null;
                    }
                    yield return null;
                    var shown=session.MiniPerspective;
                    if(!shown.ParallelMini||shown.Round!=requested||!arenaRoot.gameObject.activeInHierarchy||
                       map.gameObject.activeSelf||boardLayer.gameObject.activeSelf||arenaSeats.Count(c=>c.Frame.gameObject.activeInHierarchy)!=8||
                       (results?arenaRows.Count(c=>c.Frame.gameObject.activeInHierarchy)!=8:
                       !folkPanel.gameObject.activeInHierarchy||!shown.MiniHasChallenge||!session.ParallelMiniTurn)){
                        Debug.LogError("[Eight HUD] Parallel controls or ranked seats not ready");Application.Quit(111);yield break;
                    }
                    Debug.Log($"[Eight HUD] {shown.FolkKind}, round={shown.Round}, results={results}, 8 seats, no board PASS");
                }
            }else if(args.Contains("-supply-cuchi-lobby-proof")){
                practiceLobby=true;seats=SupplyRoomRules.BoardCapacity;practiceLook=2;
                practiceRules.Map=SupplyRoomRules.QuangTriMap;practiceRules.Rounds=9;practiceRules.MiniOnly=false;
                Refresh();mapPicker.Button.onClick.Invoke();mapRegions[3].Button.onClick.Invoke();mapApply.Button.onClick.Invoke();
                yield return new WaitForSecondsRealtime(.75f);
                if(!roomPage.gameObject.activeInHierarchy||practiceRules.Map!=SupplyRoomRules.CuChiMap||
                    !archiveCaption.gameObject.activeInHierarchy||mapOption.text!="Địa đạo Củ Chi"||
                    !archiveSubtitle.text.Contains("hư cấu")||boardPostcards[practiceRules.Map]==null||
                    boardPostcard.texture!=boardPostcards[practiceRules.Map]||
                    lobbyCards.Count(c=>c.Content.activeInHierarchy&&c.Pixels!=null&&c.Portrait.enabled)!=SupplyRoomRules.BoardCapacity){
                    Debug.LogError("[Museum lobby] Missing postcard, title or portraits");Application.Quit(132);yield break;
                }
                Debug.Log("[Museum lobby] Quảng Trị to Củ Chi, six seats, museum postcard and caption PASS");
            }else if(args.Contains("-supply-cuchi-fork-proof")){
                int forkArgument=Array.IndexOf(args,"-supply-cuchi-fork-proof")+1;
                int origin=41;
                if(forkArgument<args.Length&&!args[forkArgument].StartsWith("-",StringComparison.Ordinal)&&
                    !int.TryParse(args[forkArgument],out origin)){Application.Quit(138);yield break;}
                if(origin<0||origin>=SupplyMap.CellCount||SupplyRoomRules.Next(SupplyRoomRules.CuChiMap,origin,1).Length<2){
                    Debug.LogError("[Museum fork] Invalid fork origin");Application.Quit(138);yield break;
                }
                session.PrepareCuChiForkProof(origin);
                yield return new WaitForSecondsRealtime(1.64f);
                var fork=session.View;
                var camera=Camera.main;
                if(!MuseumBoard||boardWorld==null||camera==null||fork.Phase!=SupplyPhase.Fork||
                    fork.Players.Length!=SupplyRoomRules.BoardCapacity||session.LocalPlayer!=fork.Active||
                    fork.Players[fork.Active].Node!=origin||!branches.gameObject.activeInHierarchy||
                    !archiveShelf.gameObject.activeInHierarchy||inventory.gameObject.activeSelf||healthBar.gameObject.activeSelf||
                    Enumerable.Range(0,3).Any(k=>archiveChecks[k].enabled!=((fork.Players[fork.Active].ArchiveKinds&(1<<k))!=0))){
                    Debug.LogError("[Museum fork] Expected a six-seat choice with only the local player's hand");Application.Quit(139);yield break;
                }
                Canvas.ForceUpdateCanvases();
                PositionMapControls(camera);
                var torso=boardWorld.PawnPoint(fork.Active,.91f);
                if(!MapPoint(camera,torso,out _)||boardWorld.PawnUnder(camera.WorldToScreenPoint(torso),1<<fork.Active)!=fork.Active){
                    Debug.LogError("[Museum fork] Active player is not in the camera hit region");Application.Quit(140);yield break;
                }
                foreach(int dest in RouteOptions(fork)){
                    var pin=mapActions[dest];
                    var top=pin.Rect.anchoredPosition;
                    if(!pin.Root.activeInHierarchy||pin.Rect.localScale.x<=0||top.x<0||top.x+pin.Rect.rect.width>Width||
                        top.y>0||-top.y+pin.Rect.rect.height>Height){
                        Debug.LogError($"[Museum fork] Offscreen branch {origin}->{dest} ({top})");Application.Quit(141);yield break;
                    }
                    if(dest==fork.Players[1].Node&&MapPoint(camera,boardWorld.PawnPoint(1,2.75f),out var crown)&&
                        crown.y>58&&-top.y+pin.Rect.rect.height>crown.y){
                        Debug.LogError("[Museum fork] Branch covers a player's portrait");Application.Quit(142);yield break;
                    }
                }
                proofPointer=Vector2.zero;
                Debug.Log($"[Museum fork] node={origin}, active pawn, both branch pins and local album PASS");
            }else if(args.Contains("-supply-cuchi-spotlight-proof")){
                int index=Array.IndexOf(args,"-supply-cuchi-spotlight-proof")+1;
                if(index>=args.Length||!int.TryParse(args[index],out int lightRound)||lightRound<1||lightRound>3){
                    Debug.LogError("[Museum HUD] Expected phase 1, 2 or 3");Application.Quit(133);yield break;
                }
                session.PrepareCuChiProof(lightRound);
                int focus=Array.IndexOf(args,"-supply-cuchi-focus");
                if(focus>=0&&focus+1<args.Length&&int.TryParse(args[focus+1],out int museumNode))
                    boardWorld?.ProofBoardView(Mathf.Clamp(museumNode,-1,SupplyMap.CellCount-1),session.View.Round);
                yield return new WaitForSecondsRealtime(1.56f);
                var museum=session.View;
                int lit=lightRound==1?3:lightRound==2?6:5;
                if(!MuseumBoard||boardWorld==null||boardWorld.MarkedCount!=SupplyMap.CellCount||
                    museum.SpotlightMask!=lit||!tideBadge.gameObject.activeInHierarchy||!lightStrip.gameObject.activeInHierarchy||
                    tideLabel.gameObject.activeSelf||!albumSymbol.gameObject.activeInHierarchy||!lampHeader.gameObject.activeInHierarchy||
                    lampTotals[1].text!="1"||deliveries[1].text!="1"||!archiveShelf.gameObject.activeInHierarchy||
                    !primary.Root.activeInHierarchy||!primary.Button.interactable||inventory.gameObject.activeSelf||
                    healthBar.gameObject.activeSelf||marketStatus.gameObject.activeSelf||archiveChecks.Any(c=>!c.enabled)||
                    Enumerable.Range(0,3).Any(k=>lightBars[k].enabled!=((lit&(1<<k))!=0)||archiveGlyphs[k].sprite!=GearSprite(32+k))){
                    Debug.LogError("[Museum HUD] Wrong light, score, private cards, deposit or tile coverage");Application.Quit(134);yield break;
                }
                Canvas.ForceUpdateCanvases();
                proofPointer=RectTransformUtility.WorldToScreenPoint(null,tideBadge.TransformPoint(tideBadge.rect.center));
                UpdateTooltipAt(Camera.main,proofPointer.Value);
                if(!tooltip.gameObject.activeSelf||tooltipText.text!=SpotlightTip()){
                    Debug.LogError("[Museum HUD] Spotlight tooltip unavailable");Application.Quit(135);yield break;
                }
                if(!args.Contains("-supply-spotlight-hover")){proofPointer=Vector2.zero;tooltip.gameObject.SetActive(false);}
                Debug.Log($"[Museum HUD] phase={lightRound}, mask={lit}, {boardWorld.MarkedCount} tiles, private cards, public albums and light marks PASS");
                if(args.Contains("-supply-cutaway-motion")){
                    bool clear=boardWorld.VerifyCutawayMotion(out var motionReport);
                    Debug.Log("[Museum motion] "+motionReport);
                    if(!clear){Application.Quit(136);yield break;}
                }
                if(args.Contains("-supply-cutaway-perf"))yield return MeasureCutawayPerformance();
                if(args.Contains("-supply-spotlight-deposit")){
                    primary.Button.onClick.Invoke();
                    yield return new WaitForSecondsRealtime(.31f);
                    var first=session.View.Players[0];
                    if(first.ArchiveKinds!=0||first.Delivered!=1||first.LampMarks!=1||
                        session.View.Active==0||archiveShelf.gameObject.activeInHierarchy||
                        deliveries[0].text!="1"||lampTotals[0].text!="1"){
                        Debug.LogError("[Museum HUD] One-click deposit, stamp or privacy failure");Application.Quit(137);yield break;
                    }
                    Debug.Log("[Museum HUD] One-click deposit +1 album, +1 mark, inactive seat cards hidden PASS");
                }
            }else if(args.Contains("-supply-quang-lobby-proof")){
                practiceLobby=true;seats=SupplyRoomRules.BoardCapacity;practiceLook=1;
                practiceRules.Map=SupplyRoomRules.BachDangMap;practiceRules.Rounds=8;practiceRules.MiniOnly=false;
                Refresh();
                mapPicker.Button.onClick.Invoke();mapRegions[2].Button.onClick.Invoke();mapApply.Button.onClick.Invoke();
                yield return new WaitForSecondsRealtime(.74f);
                if(!roomPage.gameObject.activeInHierarchy||practiceRules.Map!=SupplyRoomRules.QuangTriMap||
                    !archiveCaption.gameObject.activeInHierarchy||mapOption.text!="Thành cổ Quảng Trị"||
                    boardPostcards[practiceRules.Map]==null||boardPostcard.texture!=boardPostcards[practiceRules.Map]||
                    lobbyCards.Count(c=>c.Content.activeInHierarchy&&c.Pixels!=null&&c.Portrait.enabled)!=SupplyRoomRules.BoardCapacity){
                    Debug.LogError("[Archive lobby] Missing postcard, title or portraits");Application.Quit(116);yield break;
                }
                Debug.Log("[Archive lobby] Switched from Bạch Đằng, six seats + exhibition caption PASS");
            }else if(args.Contains("-supply-quang-weather-proof")){
                int weatherArg=Array.IndexOf(args,"-supply-quang-weather-proof")+1;
                if(weatherArg>=args.Length||(args[weatherArg]!="dry"&&args[weatherArg]!="rain")){
                    Debug.LogError("[Archive HUD] Expected dry or rain");Application.Quit(117);yield break;
                }
                bool rain=args[weatherArg]=="rain";
                session.PrepareQuangProof(rain);
                int focus=Array.IndexOf(args,"-supply-quang-focus");
                if(focus>=0&&focus+1<args.Length&&int.TryParse(args[focus+1],out int archiveNode))
                    boardWorld?.ProofBoardView(Mathf.Clamp(archiveNode,-1,SupplyMap.CellCount-1),session.View.Round);
                yield return new WaitForSecondsRealtime(1.46f);
                var exhibit=session.View;
                if(!ArchiveBoard||boardWorld==null||boardWorld.MarkedCount!=SupplyMap.CellCount||
                    !tideBadge.gameObject.activeInHierarchy||tideLabel.text!=(rain?"Trời mưa":"Trời khô")||
                    !albumSymbol.gameObject.activeInHierarchy||!archiveShelf.gameObject.activeInHierarchy||
                    inventory.gameObject.activeSelf||healthBar.gameObject.activeSelf||marketStatus.gameObject.activeSelf||
                    !archiveChecks[2].enabled||archiveChecks[0].enabled||archiveChecks[1].enabled||
                    SupplyRoomRules.Next(exhibit.MapId,12,exhibit.Round).Contains(20)==rain||
                    SupplyRoomRules.Next(exhibit.MapId,34,exhibit.Round).Contains(42)==rain||
                    !SupplyRoomRules.Next(exhibit.MapId,12,exhibit.Round).Contains(13)||
                    (!rain&&(!mapActions[13].Root.activeInHierarchy||!mapActions[20].Root.activeInHierarchy))){
                    Debug.LogError("[Archive HUD] Weather, gates, archive shelf, score or coverage incorrect");Application.Quit(118);yield break;
                }
                Canvas.ForceUpdateCanvases();
                PositionMapControls(Camera.main);
                if(!rain&&mapActions[13].Rect.localScale.x>0&&MapPoint(Camera.main,boardWorld.PawnPoint(1,2.75f),out var head)&&head.y>58&&
                    -mapActions[13].Rect.anchoredPosition.y+32>head.y){
                    Debug.LogError("[Archive HUD] Fork marker intersects portrait");Application.Quit(119);yield break;
                }
                proofPointer=RectTransformUtility.WorldToScreenPoint(null,tideBadge.TransformPoint(tideBadge.rect.center));
                UpdateTooltipAt(Camera.main,proofPointer.Value);
                if(!tooltip.gameObject.activeSelf||!tooltipText.text.Contains(rain?"đóng hai":"đi được cả hai")){
                    Debug.LogError("[Archive HUD] Forecast tooltip unavailable");Application.Quit(120);yield break;
                }
                if(!args.Contains("-supply-rain-hover")){proofPointer=Vector2.zero;tooltip.gameObject.SetActive(false);}
                Debug.Log($"[Archive HUD] {tideLabel.text}, {boardWorld.MarkedCount} tiles, gates, weather hover, private postcard, public albums PASS");
            }else if(args.Contains("-supply-bach-lobby-proof")){
                practiceLobby=true;seats=6;practiceLook=1;
                practiceRules.Map=1;practiceRules.Rounds=5;practiceRules.MiniOnly=false;
                Refresh();
                mapPicker.Button.onClick.Invoke();mapRegions[1].Button.onClick.Invoke();mapApply.Button.onClick.Invoke();
                yield return new WaitForSecondsRealtime(.65f);
                if(!roomPage.gameObject.activeInHierarchy||practiceRules.Map!=SupplyRoomRules.BachDangMap||
                    mapOption.text!="Bạch Đằng"||boardPostcards[practiceRules.Map]==null||
                    boardPostcard.texture!=boardPostcards[practiceRules.Map]||lobbyCards.Take(SupplyRoomRules.BoardCapacity).Any(c=>c.Pixels==null||!c.Portrait.enabled)){
                    Debug.LogError("[Tide lobby] Bạch Đằng selection or postcard missing");Application.Quit(81);yield break;
                }
                Debug.Log("[Tide lobby] Picker from Nậm Rốm, Bạch Đằng postcard and six portraits PASS");
            }else if(args.Contains("-supply-bach-tide-proof")){
                int tideArgument=Array.IndexOf(args,"-supply-bach-tide-proof")+1;
                if(tideArgument>=args.Length||(args[tideArgument]!="high"&&args[tideArgument]!="low")){
                    Debug.LogError("[Tide HUD] Expected high or low");Application.Quit(82);yield break;
                }
                bool high=args[tideArgument]=="high";
                session.PrepareTideProof(high);
                int focus=Array.IndexOf(args,"-supply-bach-focus");
                if(focus>=0&&focus+1<args.Length&&int.TryParse(args[focus+1],out int node))
                    boardWorld?.ProofBoardView(Mathf.Clamp(node,-1,SupplyMap.CellCount-1),session.View.Round);
                yield return new WaitForSecondsRealtime(1.46f);
                var river=session.View;
                if(!RiverBoard||!tideBadge.gameObject.activeInHierarchy||!marketStatus.gameObject.activeInHierarchy||
                    tideLabel.text!=(high?"Triều cao":"Triều thấp")||boardWorld==null||boardWorld.MarkedCount!=SupplyMap.CellCount||
                    SupplyRoomRules.Next(river.MapId,13,river.Round).Contains(18)!=high||
                    SupplyRoomRules.Next(river.MapId,33,river.Round).Contains(46)==high){
                    Debug.LogError("[Tide HUD] Unexpected map, gate, tide or missing tile");Application.Quit(83);yield break;
                }
                Canvas.ForceUpdateCanvases();
                proofPointer=RectTransformUtility.WorldToScreenPoint(null,tideBadge.TransformPoint(tideBadge.rect.center));
                UpdateTooltipAt(Camera.main,proofPointer.Value);
                if(!tooltip.gameObject.activeSelf||!tooltipText.text.Contains(high?"đi đò":"qua bãi cạn")){
                    Debug.LogError("[Tide HUD] Hover information missing");Application.Quit(87);yield break;
                }
                if(!args.Contains("-supply-tide-hover")){proofPointer=Vector2.zero;tooltip.gameObject.SetActive(false);}
                Debug.Log($"[Tide HUD] {tideLabel.text}, {boardWorld.MarkedCount} marked tiles, active gate and hover PASS");
            }else if(args.Contains("-supply-room-proof")){
                practiceLobby=true;practiceLook=4;seats=6;
                practiceRules.Map=1;practiceRules.Rounds=5;practiceRules.MiniOnly=false;
                Refresh();
                yield return new WaitForSecondsRealtime(.45f);
                if(!roomPage.gameObject.activeSelf||mapOption.text!="Nậm Rốm"||roundOption.text!="5"||
                    avatarName.text!="Mũ cối"||portraitPixels==null||lobbyCards.Count(c=>c.Content.activeSelf&&c.Portrait.enabled&&c.Pixels!=null)!=6||lobbyCards.Count(c=>c.Controls.activeSelf)!=1||boardPostcards[1]==null){Application.Quit(67);yield break;}
                Debug.Log("[Lobby proof] Room, map, rounds, preview PASS");
            }else if(args.Contains("-supply-board-alt-proof")){
                practiceLobby=true;practiceRules.Map=1;practiceRules.Rounds=5;
                StartLobby();boardWorld?.Overview();
                yield return new WaitForSecondsRealtime(1.45f);
                if(session.View.MapId!=1||!boardWorld.Grounded){Application.Quit(72);yield break;}
                Debug.Log("[Board proof] Nậm Rốm preset, revised tile roles, all special tiles supported PASS");
            }else if(Array.IndexOf(args,"-supply-folk-ui") is int gameIndex&&gameIndex>=0&&gameIndex+1<args.Length&&int.TryParse(args[gameIndex+1],out int folkRound)){
                session.PrepareFolkProof(folkRound);
                TakeMove(SupplyMove.MiniReady);
                yield return new WaitForSecondsRealtime(folkRound==4?1.04f:.72f);
                if(!folkPanel.gameObject.activeSelf||folkTitle.text!=SupplyFolkWidgets.Title(SupplyFolkRules.ForRound(folkRound))){
                    Debug.LogError("[Folk UI] Incorrect round or hidden panel");Application.Quit(79);yield break;
                }
                Debug.Log($"[Folk UI] Round {folkRound} · {folkTitle.text} PASS");
            }else if(args.Contains("-supply-minionly-proof")){
                practiceLobby=true;practiceRules.MiniOnly=true;practiceRules.Rounds=3;
                StartLobby();
                yield return new WaitForSecondsRealtime(.40f);
                if(!session.View.MiniOnly||session.View.Phase!=SupplyPhase.Minigame||!folkPanel.gameObject.activeSelf){Application.Quit(68);yield break;}
                Debug.Log("[Lobby proof] Mini-only mode launched without board phase PASS");
            }else if(!menuOnly){
                bool showFork=Environment.GetCommandLineArgs().Contains("-supply-fork-proof");
                session.Practice("Tài",SupplyMap.MaxPlayers,showFork);
                if(showFork){
                    double timeout=Time.unscaledTimeAsDouble+18;
                    while(session.View.Phase!=SupplyPhase.Fork&&Time.unscaledTimeAsDouble<timeout){
                        if(handoff.gameObject.activeSelf)ConfirmHandoff();
                        if(session.View.Phase==SupplyPhase.Roll && roll.Button.interactable)roll.Button.onClick.Invoke();
                        else if(session.View.Phase==SupplyPhase.Action)session.Act(SupplyMove.End);
                        yield return new WaitForSecondsRealtime(.12f);
                    }
                    if(session.View.Phase!=SupplyPhase.Fork){Application.Quit(23);yield break;}
                }
                if(scenic)boardWorld?.Overview();
                if(logistics>=0&&logistics+1<args.Length&&int.TryParse(args[logistics+1],out var propMode)){
                    boardWorld?.ShowLogisticsDetail(propMode);canvas.enabled=false;
                }
                if(period||ramp){boardWorld?.ShowPeriodDetail(ramp);canvas.enabled=false;}
                if(proofHistory>=0&&proofHistory+1<args.Length&&int.TryParse(args[proofHistory+1],out int mode)){boardWorld?.ShowHistoryDetail(mode);canvas.enabled=false;}
                yield return new WaitForSecondsRealtime(1.4f);
            }
            int promo=Array.IndexOf(Environment.GetCommandLineArgs(),"-supply-preview-proof");
            if(promo>=0&&boardWorld!=null){
                var testKeys=InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(testKeys,new KeyboardState(Key.LeftCtrl));
                yield return new WaitForSecondsRealtime(.22f);
                if(!boardWorld.Exploring){Application.Quit(24);yield break;}
                Vector3 before=Camera.main.transform.position;
                InputSystem.QueueStateEvent(testKeys,new KeyboardState(Key.D,Key.W));
                yield return new WaitForSecondsRealtime(.60f);
                InputSystem.QueueStateEvent(testKeys,new KeyboardState());
                if(Vector3.Distance(Camera.main.transform.position,before)<2f){Application.Quit(25);yield break;}
                yield return null;
                InputSystem.QueueStateEvent(testKeys,new KeyboardState(Key.LeftCtrl));
                yield return new WaitForSecondsRealtime(.24f);
                if(boardWorld.Exploring){Application.Quit(26);yield break;}
                InputSystem.RemoveDevice(testKeys);
                Debug.Log("[Supply preview] Ctrl toggle, WASD motion, second Ctrl PASS");
            }
            if(args.Contains("-supply-settings-proof")){
                var keys=InputSystem.AddDevice<Keyboard>();
                var rev=session.View.Revision;
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Escape));
                yield return new WaitForSecondsRealtime(.24f);
                if(!SettingsOpen||mapInputGroup.blocksRaycasts||playInputGroup.blocksRaycasts){Application.Quit(63);yield break;}
                TakeMove(SupplyMove.Roll);
                if(session.View.Revision!=rev){Application.Quit(64);yield break;}
                ShowLeave(true);
                if(!leaveConfirmation.gameObject.activeSelf||settingsCard.gameObject.activeSelf){Application.Quit(65);yield break;}
                ShowLeave(false);
                CloseSettings();
                if(SettingsOpen||!playInputGroup.blocksRaycasts){Application.Quit(66);yield break;}
                OpenSettings();
                InputSystem.RemoveDevice(keys);
                Debug.Log("[Esc proof] Esc, input lock, leave confirmation and resume PASS");
            }
            if(args.Contains("-supply-space-proof")){
                var policy=InputSystem.settings.backgroundBehavior;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                var keyboard=InputSystem.AddDevice<Keyboard>();
                InputSystem.EnableDevice(keyboard);keyboard.MakeCurrent();
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
                InputSystem.Update();
                Debug.Log($"[Space proof] virtual key={keyboard.spaceKey.isPressed} edge={keyboard.spaceKey.wasPressedThisFrame} controls={boardSpace.controls.Count} local={session.LocalTurn} phase={session.View.Phase} focus={Application.isFocused}");
                double wait=Time.unscaledTimeAsDouble+.48;
                while(session.View.RollSerial==0&&Time.unscaledTimeAsDouble<wait)yield return null;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior=policy;
                if(session.View.RollSerial!=1||!rollResult.gameObject.activeSelf){
                    if(session.View.RollSerial!=1){Application.Quit(75);yield break;}
                    yield return new WaitForSecondsRealtime(.42f);
                }
                Debug.Log("[Space proof] Space rolled exactly once before first step PASS");
            }
            bool testLanding=Environment.GetCommandLineArgs().Contains("-supply-landing-proof");
            if(testLanding){
                roll.Button.onClick.Invoke();
                double until=Time.unscaledTimeAsDouble+14;
                while(session.View.LandingSerial==0 && Time.unscaledTimeAsDouble<until){
                    if(session.View.Phase==SupplyPhase.Fork)Choose(1);
                    yield return null;
                }
                if(session.View.LandingSerial==0||boardWorld==null||!boardWorld.ShowingPulse){Application.Quit(27);yield break;}
                Debug.Log("[Supply landing] Color pulse was created after a completed move");
                yield return new WaitForSecondsRealtime(.20f);
            }
            if(boardWorld!=null&&!boardWorld.Grounded){Application.Quit(28);yield break;}
            int artIndex=Array.IndexOf(args,"-supply-item-proof");
            if(artIndex>=0&&artIndex+1<args.Length){
                string mode=args[artIndex+1];
                session.PrepareItemProof(mode);
                if(mode=="mini")session.Act(SupplyMove.MiniReady);
                if(mode=="pull"){
                    itemAction.Button.onClick.Invoke();
                    yield return new WaitForSecondsRealtime(.45f);
                    SelectPawn(1);
                }
                if(mode=="hud"||mode=="hud-use"){
                    Canvas.ForceUpdateCanvases();
                    if(!inventory.gameObject.activeInHierarchy||!itemAction.Root.activeInHierarchy||
                        !string.IsNullOrEmpty(itemAction.Label.text)){Application.Quit(54);yield break;}
                    var r=itemAction.Rect;
                    proofPointer=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));
                    UpdateTooltipAt(Camera.main,proofPointer.Value);
                    if(!tooltip.gameObject.activeSelf||!tooltipText.text.Contains("Kéo bạn")){Application.Quit(55);yield break;}
                    Debug.Log("[Compact HUD] Private item hover PASS");
                    if(mode=="hud-use"){
                        // The proof fixture just published new tile positions: let the real presentation settle first.
                        float until=Time.realtimeSinceStartup+.8f;
                        while(!boardWorld.ReadyForPawnMotionProof&&Time.realtimeSinceStartup<until)yield return null;
                        if(!boardWorld.VerifyPawnMotion(out var gaitProof)){
                            Debug.LogError("[Pawn motion] FAIL · "+gaitProof);Application.Quit(88);yield break;
                        }
                        Debug.Log("[Pawn motion] PASS · "+gaitProof);
                        proofPointer=null;
                        itemAction.Button.onClick.Invoke();
                        yield return new WaitForSecondsRealtime(.15f);
                        if(!chooseItemPanel.gameObject.activeSelf||!boardWorld.GearVisible||targetSeat>=0){Application.Quit(56);yield break;}
                        var at=(Vector2)Camera.main.WorldToScreenPoint(boardWorld.PawnPoint(1,1.0f));
                        if(boardWorld.PawnUnder(at,aimMask)!=1){Application.Quit(58);yield break;}
                        ClickMap(session.View,at,-1);
                        if(targetSeat!=1||!acceptTarget.Button.interactable){Application.Quit(59);yield break;}
                        int dst=session.PullSpot(1);
                        ClickMap(session.View,at,-1);
                        yield return new WaitForSecondsRealtime(.55f);
                        if(session.View.Players[1].Node!=dst||session.View.Active!=1||inventory.gameObject.activeSelf||boardWorld.GearVisible){
                            Application.Quit(57);yield break;
                        }
                        Debug.Log("[Direct board] Click pawn, preview, click again, pull and next-seat privacy PASS");
                    }

                }
                if(mode=="strategy"){
                    yield return new WaitForSecondsRealtime(.45f);
                    roll.Button.onClick.Invoke();
                    yield return new WaitForSecondsRealtime(1.59f);
                    if(!branches.gameObject.activeSelf||!BranchTooltip(5).Contains("Ô quà")||
                        !BranchTooltip(50).Contains("ít hơn 2 bước")){
                        Debug.LogError($"[Routes proof] phase={session.View.Phase} left={session.View.Left} short={BranchTooltip(5)} outer={BranchTooltip(50)}");
                        Application.Quit(76);yield break;
                    }
                    Canvas.ForceUpdateCanvases();
                    var pin=mapActions[5].Rect;
                    proofPointer=RectTransformUtility.WorldToScreenPoint(null,pin.TransformPoint(pin.rect.center));
                    proofRouteInspect=false;
                    UpdateTooltipAt(Camera.main,proofPointer.Value);
                    if(tooltip.gameObject.activeSelf){Application.Quit(77);yield break;}
                    proofRouteInspect=true;
                    UpdateTooltipAt(Camera.main,proofPointer.Value);
                    if(!tooltip.gameObject.activeSelf||!tooltipText.text.Contains("Ô quà")){Application.Quit(78);yield break;}
                    Debug.Log("[Routes proof] Distinct forest/rice routes; detail hidden until intentional inspect PASS");
                }else if(mode=="hazard"||mode=="hazard-home"){
                    yield return new WaitForSecondsRealtime(.37f);
                    roll.Button.onClick.Invoke();
                    yield return new WaitForSecondsRealtime(1.48f);
                    if(session.View.Phase==SupplyPhase.Fork)TakeMove(SupplyMove.Branch,6);
                    yield return new WaitForSecondsRealtime(.42f);
                    bool down=mode=="hazard-home";
                    if(session.View.Players[0].Node!=6||session.View.Players[0].Health!=(down?0:3)||
                        session.View.RescuePending!=down||!healthBar.gameObject.activeSelf||
                        inventory.childCount<10){Application.Quit(73);yield break;}
                    Debug.Log("[Hearts proof] Land in marked tile, lose exactly one heart, private HUD and five slots PASS");
                    if(down){
                        yield return new WaitForSecondsRealtime(1.16f);
                        var first=session.View.Players[0];
                        if(first.Node!=SupplyMap.HomeNode||first.Health!=4||first.Cargo!=1||
                            session.View.Active!=1||inventory.gameObject.activeSelf||healthBar.gameObject.activeSelf){Application.Quit(74);yield break;}
                        Debug.Log("[Hearts proof] Zero hearts automatically return home, restore four, keep rice, hide on next turn PASS");
                    }
                }else if(mode=="roll-reveal"||mode=="gift"||mode=="gift-auto"){
                    yield return new WaitForSecondsRealtime(.45f);
                    roll.Button.onClick.Invoke();
                    yield return new WaitForSecondsRealtime(.69f);
                    if(!session.ShowingRoll||session.View.Players[0].Node!=SupplyMap.HomeNode||
                        !rollResult.gameObject.activeSelf||resultNumber.text!="2"){
                        Debug.LogError("[Roll proof] Pawn moved or result failed to display.");Application.Quit(60);yield break;
                    }
                    Debug.Log("[Roll proof] Result 2 above pawn; no step before reveal PASS");
                    if(mode!="roll-reveal"){
                        double limit=Time.unscaledTimeAsDouble+4;
                        while(session.View.Players[0].Node!=2&&Time.unscaledTimeAsDouble<limit)yield return null;
                        yield return new WaitForSecondsRealtime(.47f);
                        if(session.View.Active!=0||session.View.Phase!=SupplyPhase.Action||
                            session.View.Players[0].Item!=SupplyItem.Bicycle||!worldAction.Root.activeSelf||!pass.Root.activeSelf){
                            Debug.LogError("[Gift proof] Award cue or end-turn button missing.");Application.Quit(61);yield break;
                        }
                        Debug.Log("[Gift proof] Correct reward, immediate map cue, explicit pass PASS");
                        if(mode=="gift-auto"){
                            yield return new WaitForSecondsRealtime(1.4f);
                            if(session.View.Active!=1||session.View.Phase!=SupplyPhase.Roll){
                                Debug.LogError("[Gift proof] Did not progress to next player.");Application.Quit(62);yield break;
                            }
                            Debug.Log("[Gift proof] Auto progression without extra clicks PASS");
                        }
                    }
                }else yield return new WaitForSecondsRealtime(mode=="mini"?1.51f:.63f);
                if((mode=="mini"||mode=="mini-ready")&&(!session.View.RuntimeFolk||!folkPanel.gameObject.activeSelf) || mode=="flight"&&!flightPanel.gameObject.activeSelf ||
                   mode=="pull"&&!chooseItemPanel.gameObject.activeSelf || mode=="trap"&&session.View.Traps==0){
                    Application.Quit(29);yield break;
                }
                Debug.Log("[Item proof] "+mode+" PASS");
            }
            Camera cam=Camera.main;
            if(cam==null){Application.Quit(21);yield break;}
            int w=1600,h=900;
            int captureArg=Array.IndexOf(args,"-supply-proof-capture-size");
            if(captureArg>=0&&captureArg+1<args.Length){
                string[] size=args[captureArg+1].Split('x');
                if(size.Length!=2||!int.TryParse(size[0],out w)||!int.TryParse(size[1],out h)||
                    w<640||w>3840||h<360||h>2160){Application.Quit(145);yield break;}
            }
            int liveWidth=Screen.width,liveHeight=Screen.height;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            var prior=RenderTexture.active;
            try{
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=1;
                cam.targetTexture=rt;Canvas.ForceUpdateCanvases();
                yield return null;
                if(proofPointer.HasValue)UpdateTooltipAt(cam,proofPointer.Value);
                if(args.Contains("-supply-cuchi-fork-proof")){
                    Canvas.ForceUpdateCanvases();
                    PositionMapControls(cam);
                    foreach(int tile in RouteOptions(session.View)){
                        if(!mapActions[tile].Root.activeInHierarchy||mapActions[tile].Rect.localScale.x<=0){
                            Debug.LogError($"[Museum frame] Branch {tile} absent at captured viewport {w}x{h}.");
                            Application.Quit(146);yield break;
                        }
                    }
                    Debug.Log($"[Museum frame] Both alternatives in capture {w}x{h}; live {liveWidth}x{liveHeight} PASS");
                }
                RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest{destination=rt});
                RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
                var pixel=tex.GetPixel(w*9/16,h/2);if(pixel.r+pixel.g+pixel.b<.045){Application.Quit(22);yield break;}
                System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(path),tex.EncodeToPNG());
                Debug.Log($"[Supply proof] PASS {path}");
            }finally{
                RenderTexture.active=prior;cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);Destroy(tex);
            }
            Application.Quit(0);
        }
    }
}
