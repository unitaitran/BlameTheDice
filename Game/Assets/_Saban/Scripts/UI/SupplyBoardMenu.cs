using System.Linq;
using Saban.Core;
using Saban.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private RectTransform homePage,connectPage,roomPage;
        private TMP_Text connectTitle,roomTitle,roomAddress,mapOption,roundOption,modeOption,avatarName,roomHint,homeNotice;
        // Shared camera; each seat owns only its latest costume, tinted as it will be in play.
        private sealed class LobbySeatCard
        {
            public TMP_Text Name, Role, Costume, State;
            public GameObject Content, Empty, Controls;
            public UiKit.Action Add;
            public Image Rim, Check, StateBar;
            public RawImage Portrait;
            public System.Action<bool> Arrange;
            public Texture2D Pixels;
            public int Skin = -1, RenderedSkin = -1;
        }
        private readonly LobbySeatCard[] lobbyCards = new LobbySeatCard[SupplyRoomRules.MiniCapacity];
        private readonly RenderTexture[] boardPostcards = new RenderTexture[SupplyRoomRules.MapCount];
        private RawImage lobbyBackdrop, boardPostcard;
        private RectTransform archiveCaption;
        private TMP_Text archiveSubtitle;
        private TMP_Text seatSummary, seatLabel, previewLabel, mapFieldTitle;
        private Texture2D lobbyGlow;
        private bool drawingLobby;
        private const int PortraitSize = 384;
        private readonly UiKit.Action[] hostSettings=new UiKit.Action[6];
        private UiKit.Action readyButton;
        private bool practiceLobby,connectVisible,creating;
        private readonly SupplyRoomRules practiceRules=new();
        private int practiceLook;
        private Camera coverCamera;
        private RenderTexture coverTexture,heroFrame;
        private RawImage heroImage;
        private Texture2D portraitPixels;
        private const int CoverLayer=29;
        private const string NamePref="Saban.Supply.profile";
        private static readonly string[] BoardNames={"Điện Biên Phủ","Nậm Rốm","Bạch Đằng","Thành cổ Quảng Trị","Địa đạo Củ Chi"};
        private string SavedName=>PlayerPrefs.GetString(NamePref,"Dân công");
        private void BuildRoomPages(){
            menu=UiKit.Box("Front end",stage,0,0,Width,Height);
            homePage=UiKit.Box("Home",menu,0,0,Width,Height);
            var hero=UiKit.Box("Banner illustration",homePage,0,0,Width,Height).gameObject.AddComponent<RawImage>();
            heroImage=hero;
            hero.texture=Resources.Load<Texture2D>("SabanLobbyHero");
            hero.color=hero.texture!=null?Color.white:new Color32(30,45,42,255);
            hero.raycastTarget=false;
            var fade=UiKit.Box("Title shade",homePage,0,0,825,Height).gameObject.AddComponent<RawImage>();
            var gradient=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<128;i++)gradient.SetPixel(i,0,new Color(.025f,.065f,.063f,
                Mathf.Lerp(.982f,0f,Mathf.SmoothStep(0,1,Mathf.Clamp01((i/127f-.49f)/.51f)))));
            gradient.Apply(false,true);fade.texture=gradient;fade.raycastTarget=false;
            UiKit.Fill(UiKit.Box("Title accent",homePage,83,157,54,5),null,Gold);
            Text(homePage,"GIEO XONG TÍNH",17,Gold,82,176,440,38,true);
            Text(homePage,"BLAME",67,Paper,76,210,460,86,true);
            Text(homePage,"THE DICE!",68,Paper,76,286,460,92,true);
            Button(homePage,"Chơi thử với máy",83,400,370,60,()=>{practiceLobby=true;Refresh();},true,24);
            Button(homePage,"Tạo phòng",83,473,370,52,()=>OpenConnection(true),false,21);
            Button(homePage,"Vào phòng",83,536,370,52,()=>OpenConnection(false),false,21);
            Button(homePage,"Cài đặt",83,607,230,48,OpenSettings,false,19);
            Button(homePage,"Thoát",328,607,125,48,Application.Quit,false,17);
            homeNotice=Text(homePage,"",16,Paper,85,673,385,78,true);
            // Use an actual model on the cover as well as the static illustration.
            var coverTag=Panel(homePage,"Badge",1186,74,328,54,new Color32(15,32,30,210));
            Text(coverTag,"BẢN ĐỒ 01   /   ĐIỆN BIÊN 1954",16,Paper,8,0,312,54,true,TextAlignmentOptions.Center);

            connectPage=UiKit.Box("Create or join",menu,0,0,Width,Height);
            UiKit.Fill(connectPage,null,new Color32(12,21,20,196)).raycastTarget=true;
            var entry=Panel(connectPage,"Connection card",548,173,504,541,new Color32(25,39,37,255));
            connectTitle=Text(entry,"",31,Paper,29,29,444,63,true);
            Text(entry,"Tên người chơi",17,Muted,29,111,344,32,true);
            name=UiKit.MakeField(entry,font,SavedName,"Tên người chơi",29,148,446,54,18);
            var addrLabel=Text(entry,"IP chủ phòng",16,Muted,29,222,293,29,true);
            Text(entry,"Cổng",16,Muted,348,222,127,29,true);
            address=UiKit.MakeField(entry,font,"","192.168.x.x",29,258,304,54,60);
            port=UiKit.MakeField(entry,font,"7788","7788",348,258,127,54,5);
            port.contentType=TMP_InputField.ContentType.IntegerNumber;
            connectAddressLabel=addrLabel.gameObject;
            status=Text(entry,"",17,Paper,29,333,446,69);
            connectSubmit=Button(entry,"",29,423,446,53,OpenCurrentConnection,true,20);
            Button(entry,"Quay lại",29,484,446,34,()=>{if(session.Online)session.Leave();connectVisible=false;Refresh();},false,15);
            connectPage.gameObject.SetActive(false);

            BuildLobbyCards();
        }

        private UiKit.Action connectSubmit,seatsMinus,seatsPlus;
        private GameObject connectAddressLabel;

        private void BuildLobbyCards()
        {
            roomPage=UiKit.Box("Room lobby",menu,0,0,Width,Height);
            UiKit.Fill(roomPage,null,new Color32(11,23,27,255));
            lobbyBackdrop=LobbyPicture(roomPage,"Valley backdrop",0,0,Width,Height);
            lobbyBackdrop.color=new Color32(117,152,139,85);
            UiKit.Fill(UiKit.Box("Title accent",roomPage,56,37,37,4),null,Gold);
            Text(roomPage,"BLAME THE DICE!",16,Gold,105,22,320,32,true);
            roomTitle=Text(roomPage,"",37,Paper,53,51,635,55,true);
            roomAddress=Text(roomPage,"",17,Muted,594,56,711,51,true,TextAlignmentOptions.MidlineRight);
            changeEndpoint=Button(roomPage,"Đổi IP",1058,59,100,40,()=>ShowRoomAddress(true),false,15);
            copyEndpoint=Button(roomPage,"Sao chép",1170,59,135,40,CopyRoomEndpoint,false,15);
            copyEndpoint.Root.SetActive(false);changeEndpoint.Root.SetActive(false);
            var count=Panel(roomPage,"Room count",1342,57,202,47,new Color32(28,49,47,238));
            UiKit.Icon(count,UiKit.People,Gold,17,8,30);
            seatSummary=Text(count,"",18,Paper,54,0,135,47,true,TextAlignmentOptions.Center);

            // A single reusable soft spot puts the actual in-game figures in their seat colour.
            lobbyGlow=new Texture2D(96,96,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<96;y++)
            for(int x=0;x<96;x++){
                float radius=new Vector2(x-47.5f,y-47.5f).magnitude/47.5f;
                lobbyGlow.SetPixel(x,y,new Color(1,1,1,1-Mathf.SmoothStep(0,1,radius)));
            }
            lobbyGlow.Apply(false,true);
            for(int i=0;i<lobbyCards.Length;i++)lobbyCards[i]=BuildSeatCard(i);
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null){
                coverTexture=new RenderTexture(PortraitSize,PortraitSize,24,RenderTextureFormat.ARGB32){name="Porter portrait"};
                var c=new GameObject("Portrait camera");c.transform.SetParent(transform);
                coverCamera=c.AddComponent<Camera>();coverCamera.targetTexture=coverTexture;
                coverCamera.cullingMask=1<<CoverLayer;
                coverCamera.orthographic=true;coverCamera.orthographicSize=1.39f;
                coverCamera.depth=-100;coverCamera.allowHDR=false;
                coverCamera.clearFlags=CameraClearFlags.SolidColor;
                coverCamera.backgroundColor=Color.clear;
                coverCamera.nearClipPlane=.1f;coverCamera.farClipPlane=10;
                coverCamera.transform.SetPositionAndRotation(new Vector3(-129.90f,1.60f,5.2f),Quaternion.LookRotation(new Vector3(-.10f,-.26f,-5.2f)));
                if(Camera.main!=null)Camera.main.cullingMask&=~(1<<CoverLayer);
                coverCamera.enabled=false;
            }

            var config=Panel(roomPage,"Match settings",1074,126,470,654,new Color32(23,42,42,251));
            Text(config,"THIẾT LẬP TRẬN",18,Gold,24,8,425,49,true);
            var crop=UiKit.Box("Scenic crop",config,22,62,426,212);
            UiKit.Fill(crop,UiKit.RoundedSmall,Color.white);
            crop.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            boardPostcard=LobbyPicture(crop,"Board detail",0,0,426,212);
            var badge=Panel(crop,"Map index",12,12,147,32,new Color32(13,28,29,220));
            previewLabel=Text(badge,"",14,Paper,3,0,141,32,true,TextAlignmentOptions.Center);
            archiveCaption=Panel(crop,"Curated exhibition",9,171,408,33,new Color32(17,34,37,231));
            archiveSubtitle=Text(archiveCaption,"",15,Paper,4,0,400,33,true,TextAlignmentOptions.Center);
            mapFieldTitle=Text(config,"Bản đồ",16,Muted,23,284,400,28,true);
            mapPicker=Button(config,"",22,314,426,50,OpenMapPicker,false,20);
            mapOption=mapPicker.Label;
            BuildMapPicker();
            modeOption=RoomRule(config,"Chế độ",374,4,delta=>ChangeRules(2,delta));
            roundOption=RoomRule(config,"Số vòng",464,2,delta=>ChangeRules(1,delta));
            seatLabel=Text(config,"",16,Muted,23,554,384,28,true);
            var field=Panel(config,"Room size",22,584,426,50,new Color32(34,57,54,255));
            counter=Text(field,"",20,Paper,56,0,314,50,true,TextAlignmentOptions.Center);
            seatsMinus=Button(field,"−",3,3,47,44,()=>SetSeats(-1),false,20);
            seatsPlus=Button(field,"+",376,3,47,44,()=>SetSeats(1),false,20);
            leave=Button(roomPage,"Quay lại",56,803,181,58,LeaveLobby,false,18);
            readyButton=Button(roomPage,"Sẵn sàng",1074,803,470,58,ToggleLobbyReady,true,22);
            start=Button(roomPage,"Bắt đầu",1074,803,470,58,StartLobby,true,22);
            roomHint=Text(roomPage,"",17,Paper,250,803,796,58,true,TextAlignmentOptions.MidlineRight);
            roomPage.gameObject.SetActive(false);
        }

        private RectTransform mapDrawer;
        private UiKit.Action mapPicker,mapVariant,mapApply;
        private TMP_Text mapDrawerHint;
        private readonly UiKit.Action[] mapRegions=new UiKit.Action[4];
        private static readonly int[] RegionMap={0,SupplyRoomRules.BachDangMap,SupplyRoomRules.QuangTriMap,SupplyRoomRules.CuChiMap};
        private int previewMap;

        private void BuildMapPicker(){
            var shade=Button(roomPage,"",0,0,Width,Height,()=>mapDrawer.gameObject.SetActive(false),false,15);
            mapDrawer=shade.Rect;
            shade.Button.image.color=new Color32(9,15,18,220);
            var card=Panel(mapDrawer,"Chọn bản đồ",445,211,710,478,new Color32(19,37,37,255));
            Text(card,"Chọn bản đồ",27,Paper,29,18,490,50,true);
            Button(card,"Đóng",584,23,95,38,()=>mapDrawer.gameObject.SetActive(false),false,15);
            var labels=new[]{"Điện Biên Phủ","Bạch Đằng","Thành cổ Quảng Trị","Địa đạo Củ Chi"};
            for(int i=0;i<labels.Length;i++){
                int entry=i;
                mapRegions[i]=Button(card,labels[i],30+(i%2)*329,93+(i/2)*83,320,64,()=>{
                    previewMap=entry==0&&LobbyRules.Map==1?1:RegionMap[entry];SyncMapPicker();
                },false,20);
            }
            mapVariant=Button(card,"",30,276,649,59,()=>{
                previewMap=previewMap==1?0:1;SyncMapPicker();
            },false,18);
            mapDrawerHint=Text(card,"",17,Muted,30,349,649,38,true);
            mapApply=Button(card,"Dùng bản đồ này",349,399,330,49,ApplyMapChoice,true,19);
            mapDrawer.gameObject.SetActive(false);
        }
        private void OpenMapPicker(){
            if(LobbyRules.MiniOnly||session.View.Phase!=SupplyPhase.Lobby)return;
            previewMap=LobbyRules.Map;
            mapDrawer.SetAsLastSibling();
            mapDrawer.gameObject.SetActive(true);
            SyncMapPicker();
        }
        private void SyncMapPicker(){
            for(int i=0;i<mapRegions.Length;i++){
                bool selected=previewMap==RegionMap[i]||i==0&&previewMap==1;
                var colors=mapRegions[i].Button.colors;
                colors.normalColor=selected?Gold:new Color32(225,236,226,255);
                mapRegions[i].Button.colors=colors;
            }
            mapVariant.Root.SetActive(previewMap<=1);
            mapVariant.Label.text=previewMap==1?"Nậm Rốm   •   Bấm để đổi sang Điện Biên Phủ":"Điện Biên Phủ   •   Bấm để đổi sang Nậm Rốm";
            bool canSet=practiceLobby||session.IsHost;
            mapDrawerHint.text=canSet?$"Đang xem: {BoardNames[previewMap]}":"Bạn đang xem trước. Chủ phòng chọn bản đồ cho cả nhóm.";
            mapApply.Root.SetActive(canSet);
        }
        private void ApplyMapChoice(){
            if(LobbyRules.MiniOnly||session.View.Phase!=SupplyPhase.Lobby||!practiceLobby&&!session.IsHost)return;
            mapDrawer.gameObject.SetActive(false);
            if(practiceLobby){practiceRules.Map=previewMap;Refresh();}
            else session.SetLobbyMap(previewMap);
        }

        private static RawImage LobbyPicture(Transform parent,string title,float x,float y,float width,float height)
        {
            var image=UiKit.Box(title,parent,x,y,width,height).gameObject.AddComponent<RawImage>();
            image.raycastTarget=false;
            return image;
        }

        private LobbySeatCard BuildSeatCard(int i)
        {
            var card=new LobbySeatCard();
            var rim=UiKit.Box("Seat "+(i+1),roomPage,56+(i%3)*338,126+(i/3)*335,322,319);
            card.Rim=UiKit.Fill(rim,UiKit.RoundedSmall,Gold,1.3f);
            var content=Panel(rim,"Player",3,3,316,313,Color.Lerp(new Color32(16,32,36,255),Teams[i],.091f));
            card.Content=content.gameObject;
            var glow=LobbyPicture(content,"Spotlight",0,14,316,249);
            glow.texture=lobbyGlow;
            glow.color=new Color(Teams[i].r,Teams[i].g,Teams[i].b,.39f);
            var shadow=LobbyPicture(content,"Foot shadow",91,207,134,28);
            shadow.texture=lobbyGlow;shadow.color=new Color(0,0,0,.77f);
            var id=UiKit.Box("Player color",content,13,10,30,30);
            UiKit.Fill(id,UiKit.Circle,Teams[i]);
            Text(id,(i+1).ToString(),15,Ink,0,0,30,30,true,TextAlignmentOptions.Center);
            card.Name=Text(content,"",19,Paper,53,5,188,39,true);
            card.Name.textWrappingMode=TextWrappingModes.NoWrap;
            card.Name.overflowMode=TextOverflowModes.Ellipsis;
            card.Name.enableAutoSizing=true;card.Name.fontSizeMin=13;card.Name.fontSizeMax=19;
            card.Role=Text(content,"",14,Teams[i],242,5,61,39,true,TextAlignmentOptions.MidlineRight);
            card.Portrait=LobbyPicture(content,"Porter",60,39,196,196);
            card.Costume=Text(content,"",16,Paper,16,230,284,33,true,TextAlignmentOptions.Center);
            var controls=UiKit.Box("My character",content,0,109,316,52);
            card.Controls=controls.gameObject;
            var prev=LobbyArrow(controls,14,0,-1,()=>ChooseLook(-1));
            var next=LobbyArrow(controls,255,0,1,()=>ChooseLook(1));
            var bar=UiKit.Box("Ready status",content,8,266,300,39);
            card.StateBar=UiKit.Fill(bar,UiKit.RoundedSmall,Color.white,1.9f);
            card.Check=UiKit.Icon(bar,UiKit.Check,Paper,81,8,23);
            card.State=Text(bar,"",16,Paper,108,0,188,39,true);

            var empty=Panel(rim,"Vacant",1,1,320,317,new Color32(18,35,37,251));
            card.Empty=empty.gameObject;
            Text(empty,"0"+(i+1),16,new Color32(111,137,130,255),17,8,60,36,true);
            var vacancy=UiKit.Icon(empty,UiKit.People,new Color32(91,118,109,255),128,103,64);
            var vacantLabel=Text(empty,"Chỗ trống",17,Muted,10,169,300,39,true,TextAlignmentOptions.Center);
            card.Add=Button(empty,"+  Thêm máy",76,226,168,42,()=>SetSeats(1),false,16);
            // Keep the desktop height and type sizes; only reflow horizontal space.
            bool? lastLayout=null;
            card.Arrange=compact=>{
                if(lastLayout==compact)return;
                lastLayout=compact;
                int cols=compact?4:3;
                float w=compact?237:322;
                PlaceCardPart(rim,56+(i%cols)*(w+16),126+(i/cols)*335,w,319);
                PlaceCardPart(content,3,3,w-6,313);
                PlaceCardPart(glow.rectTransform,0,14,w-6,249);
                PlaceCardPart(shadow.rectTransform,(w-140)/2,207,134,28);
                PlaceCardPart(card.Name.rectTransform,compact?48:53,5,compact?128:188,39);
                PlaceCardPart(card.Role.rectTransform,compact?175:242,5,compact?46:61,39);
                PlaceCardPart(card.Portrait.rectTransform,(w-202)/2,39,196,196);
                PlaceCardPart(card.Costume.rectTransform,16,230,w-38,33);
                PlaceCardPart(controls,0,109,w-6,52);
                float pad=compact?5:14;
                PlaceCardPart(prev.Rect,pad,0,47,44);PlaceCardPart(next.Rect,w-53-pad,0,47,44);
                PlaceCardPart(bar,8,266,w-22,39);
                PlaceCardPart(card.Check.rectTransform,(w-160)/2,8,23,23);
                PlaceCardPart(card.State.rectTransform,(w-106)/2,0,(w+54)/2,39);
                PlaceCardPart(empty,1,1,w-2,317);
                PlaceCardPart(vacancy.rectTransform,(w-66)/2,103,64,64);
                PlaceCardPart(vacantLabel.rectTransform,10,169,w-22,39);
                PlaceCardPart(card.Add.Rect,(w-170)/2,226,168,42);
            };
            return card;
        }
        private static void PlaceCardPart(RectTransform rect,float x,float y,float w,float h)
        {
            rect.anchoredPosition=new Vector2(x,-y);
            rect.sizeDelta=new Vector2(w,h);
        }

        private UiKit.Action LobbyArrow(Transform parent,float x,float y,int direction,UnityEngine.Events.UnityAction click)
        {
            var arrow=Button(parent,"",x,y,47,44,click,false,16);
            arrow.Root.name=direction<0?"Previous":"Next";
            var colors=arrow.Button.colors;
            colors.normalColor=new Color32(62,87,80,255);
            colors.highlightedColor=colors.selectedColor=new Color32(96,117,100,255);
            colors.pressedColor=new Color32(35,63,61,255);
            colors.disabledColor=new Color32(38,59,57,255);
            arrow.Button.colors=colors;
            var glyph=UiKit.Icon(arrow.Label.transform.parent,UiKit.Chevron,Paper,12,10,23);
            if(direction<0)glyph.rectTransform.localScale=new Vector3(-1,1,1);
            if(direction<0)glyph.rectTransform.anchoredPosition=new Vector2(35,-10);
            return arrow;
        }

        private TMP_Text RoomRule(Transform parent,string title,int y,int index,UnityEngine.Events.UnityAction<int> click)
        {
            var caption=Text(parent,title,16,Muted,23,y,400,28,true);
            if(index==0)mapFieldTitle=caption;
            var field=Panel(parent,title,22,y+30,426,50,new Color32(34,57,54,255));
            hostSettings[index]=LobbyArrow(field,3,3,-1,()=>click(-1));
            hostSettings[index+1]=LobbyArrow(field,376,3,1,()=>click(1));
            return Text(field,"",20,Paper,56,0,314,50,true,TextAlignmentOptions.Center);
        }
        private SupplyRoomRules LobbyRules=>practiceLobby?practiceRules:session.Rules;
        private void ChangeRules(int option,int delta){
            if(!practiceLobby&&!session.IsHost)return;
            var rule=LobbyRules;
            if(option==0){
                int next=(rule.Map+delta+SupplyRoomRules.MapCount)%SupplyRoomRules.MapCount;
                if(practiceLobby)rule.Map=next;else session.SetLobbyMap(next);
            }else if(option==1){
                int next=Mathf.Clamp(rule.Rounds+delta,SupplyRoomRules.MinRounds,SupplyRoomRules.MaxRounds);
                if(next==rule.Rounds)return;
                if(practiceLobby)rule.Rounds=next;else session.SetLobbyRounds(next);
            }else{
                if(practiceLobby){
                    rule.MiniOnly=!rule.MiniOnly;
                    seats=Mathf.Min(seats,rule.Capacity);
                }else if(!rule.MiniOnly||session.Seated<=SupplyRoomRules.BoardCapacity)
                    session.SetLobbyMode(!rule.MiniOnly);
            }
            if(practiceLobby)Refresh();
        }
        private void SetSeats(int step){if(!practiceLobby)return;seats=Mathf.Clamp(seats+step,2,practiceRules.Capacity);Refresh();}
        private void ChooseLook(int delta){
            int old=CurrentLook();
            int next=(old+delta+SupplyRoomRules.CharacterCount)%SupplyRoomRules.CharacterCount;
            if(practiceLobby){practiceLook=next;Refresh();}else session.PickCharacter(next);
        }
        private int CurrentLook()=>practiceLobby?practiceLook:
            (session.RoomSeats.FirstOrDefault(p=>p.Client==session.RoomLocalId)?.Character??0);
        private void ToggleLobbyReady(){
            var self=session.RoomSeats.FirstOrDefault(p=>p.Client==session.RoomLocalId);
            if(self!=null)session.ReadyLobby(!self.Ready);
        }
        private void StartLobby(){
            if(practiceLobby){session.Practice(SavedName,seats,false,practiceRules,practiceLook);return;}
            session.BeginLan();
        }
        private void LeaveLobby(){
            practiceLobby=false;connectVisible=false;
            if(session.Online)session.Leave();
            else Refresh();
        }
        private void OpenConnection(bool host){
            practiceLobby=false;connectVisible=true;creating=host;connectTitle.text=host?"TẠO PHÒNG":"VÀO PHÒNG";
            connectSubmit.Label.text=host?"Tạo phòng":"Vào phòng";
            name.text=SavedName;
            Refresh();
        }
        private void OpenCurrentConnection(){
            string username=string.IsNullOrWhiteSpace(name.text)?"Dân công":name.text.Trim();
            PlayerPrefs.SetString(NamePref,username);PlayerPrefs.Save();
            string gamePort=string.IsNullOrWhiteSpace(port.text)?"7788":port.text.Trim();
            session.StartLan(creating,address.text.Trim(),gamePort,username);
        }
        // Wait until the lobby and its board are staged, then refresh only dirty pictures.
        // One disabled camera is shared by all seats; no extra rendering on idle frames.
        private System.Collections.IEnumerator DrawLobbyPictures()
        {
            drawingLobby=true;
            try{
                yield return null;
                if(!roomPage.gameObject.activeInHierarchy||coverCamera==null)yield break;
                for(int i=0;i<lobbyCards.Length;i++){
                    var card=lobbyCards[i];
                    if(card.Skin<0||card.RenderedSkin==card.Skin)continue;
                    DrawPortrait(card,i);
                    if(card.Costume==avatarName)portraitPixels=card.Pixels;
                }
                if(!LobbyRules.MiniOnly&&Camera.main!=null){
                    int id=LobbyRules.Map;
                    if(boardPostcards[id]==null)CaptureBoardDetail(id);
                    boardPostcard.texture=boardPostcards[id];
                }
            }finally{drawingLobby=false;}
        }

        private void DrawPortrait(LobbySeatCard card,int seat)
        {
            var model=SupplyFigures.CreateSkin(coverCamera.transform.parent,card.Skin,Teams[seat]);
            model.SetPositionAndRotation(new Vector3(-130,0,0),Quaternion.Euler(0,seat%2==0?-11:11,0));
            foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=CoverLayer;
            var previous=RenderTexture.active;
            try{
                RenderPipeline.SubmitRenderRequest(coverCamera,new RenderPipeline.StandardRequest{destination=coverTexture});
                RenderTexture.active=coverTexture;
                if(card.Pixels==null)card.Pixels=new Texture2D(PortraitSize,PortraitSize,TextureFormat.RGBA32,false);
                card.Pixels.ReadPixels(new Rect(0,0,PortraitSize,PortraitSize),0,0,false);
                card.Pixels.Apply(false);
                card.Portrait.texture=card.Pixels;
                card.Portrait.enabled=true;
                card.RenderedSkin=card.Skin;
            }finally{
                RenderTexture.active=previous;
                model.gameObject.SetActive(false);
                Destroy(model.gameObject);
            }
        }

        private void CaptureBoardDetail(int id)
        {
            // The two valley presets share scenery; all other postcards stage their own board.
            var cam=Camera.main;
            var position=cam.transform.position;var rotation=cam.transform.rotation;
            var previous=cam.targetTexture;float fov=cam.fieldOfView;bool canvasVisible=canvas.enabled;
            var postcard=new RenderTexture(852,424,24,RenderTextureFormat.ARGB32){name="Lobby · "+BoardNames[id]};
            bool river=id==SupplyRoomRules.BachDangMap,archive=SupplyRoomRules.IsArchiveMap(id),cuChi=id==SupplyRoomRules.CuChiMap;
            var focus=cuChi?new Vector3(45,2,11):archive?new Vector3(0,3.1f,-31):river?new Vector3(-3,.95f,-6):id==0?landmarks[0]:landmarks[1];
            var offset=cuChi?new Vector3(-5.3f,11,-18):archive?new Vector3(-4.5f,6.5f,-16.5f):river?new Vector3(-13,21,-27):id==0?new Vector3(-6.2f,9.9f,-14):new Vector3(10,12,-18);
            try{
                if(river||archive)boardWorld.PreviewBoard(id);
                cam.transform.SetPositionAndRotation(focus+offset,Quaternion.LookRotation(-offset));
                cam.fieldOfView=cuChi?43:archive?42:river?41:39;
                cam.targetTexture=postcard;
                canvas.enabled=false;
                RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest{destination=postcard});
                boardPostcards[id]=postcard;
            }finally{
                cam.targetTexture=previous;
                canvas.enabled=canvasVisible;
                cam.fieldOfView=fov;
                cam.transform.SetPositionAndRotation(position,rotation);
                if(river||archive)boardWorld.PreviewBoard(0);
                if(boardPostcards[id]==null){postcard.Release();Destroy(postcard);}
            }
        }
        // RoomAddress is a presentation string ("IP: a / b · port"), not an
        // endpoint. Fail closed if its format changes. Never read the clipboard.
        private static string[] PlainEndpoints(string label)
        {
            if(string.IsNullOrEmpty(label)||!label.StartsWith("IP:",System.StringComparison.Ordinal))
                return System.Array.Empty<string>();
            var parts=label.Substring(3).Split('·');
            if(parts.Length!=2||!ushort.TryParse(parts[1].Trim(),System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,out ushort portNumber)||portNumber==0)
                return System.Array.Empty<string>();
            var result=new System.Collections.Generic.List<string>(2);
            foreach(var raw in parts[0].Split('/')){
                string host=raw.Trim();
                if(!System.Net.IPAddress.TryParse(host,out var ip)||
                    ip.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork||
                    ip.ToString()!=host||System.Net.IPAddress.IsLoopback(ip))continue;
                var bytes=ip.GetAddressBytes();
                if(bytes[0]==0||bytes[0]>=224||(bytes[0]==169&&bytes[1]==254))continue;
                var endpoint=host+":"+portNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if(!result.Contains(endpoint))result.Add(endpoint);
            }
            return result.ToArray();
        }

        private UiKit.Action copyEndpoint,changeEndpoint;
        private string selectedEndpoint;
        private int copyFeedbackId;
        private bool PlainHostLobby=>!practiceLobby&&session.IsHost&&!session.SecureRoom&&
            session.View.Phase==SupplyPhase.Lobby&&roomPage.gameObject.activeInHierarchy;

        private void ShowRoomAddress(bool cycle=false)
        {
            string raw=practiceLobby?"":session.IsHost?session.RoomAddress:"Đã kết nối";
            RenderRoomAddress(raw,PlainHostLobby,cycle);
        }

        private void RenderRoomAddress(string raw,bool allowCopy,bool cycle=false)
        {
            var endpoints=allowCopy?PlainEndpoints(raw):System.Array.Empty<string>();
            int count=endpoints.Length;
            int index=System.Array.IndexOf(endpoints,selectedEndpoint);
            if(index<0)index=0;
            else if(cycle)index=(index+1)%count;
            string next=count==0?null:endpoints[index];
            if(selectedEndpoint!=next){
                ++copyFeedbackId;
                copyEndpoint.Label.text="Sao chép";
                selectedEndpoint=next;
            }
            copyEndpoint.Root.SetActive(count>0);
            changeEndpoint.Root.SetActive(count>1);
            roomAddress.rectTransform.sizeDelta=new Vector2(count>1?450:count==1?563:711,51);
            roomAddress.text=count==0?raw:count==1?$"IP: {next}":$"IP {index+1}/{count}: {next}";
        }

        private void CopyRoomEndpoint()
        {
            if(!PlainHostLobby||SettingsOpen||selectedEndpoint==null)return;
            string requested=selectedEndpoint;
            ShowRoomAddress(); // Adapter list may have changed since the last lobby refresh.
            WriteRoomEndpoint(requested,value=>GUIUtility.systemCopyBuffer=value);
        }

        private void WriteRoomEndpoint(string requested,System.Action<string> write)
        {
            if(requested==null||requested!=selectedEndpoint)return;
            try{
                write(requested);
                copyEndpoint.Label.text="Đã sao chép";
            }catch(UnityException){
                copyEndpoint.Label.text="Chép thất bại";
            }
            StartCoroutine(ClearCopyFeedback(++copyFeedbackId));
        }

        private System.Collections.IEnumerator ClearCopyFeedback(int id)
        {
            yield return new WaitForSecondsRealtime(2f);
            if(id==copyFeedbackId)copyEndpoint.Label.text="Sao chép";
        }

        // Offline proof only. The lobby is a practice room; supply TEST-NET data to
        // the header renderer and use a memory-only sink. Never start a transport.
        private bool VerifyRoomAddressHeader(bool showFeedback)
        {
            if(session.Online||!practiceLobby||!roomPage.gameObject.activeInHierarchy||
                copyEndpoint.Root.activeInHierarchy||changeEndpoint.Root.activeInHierarchy)return false;
            RenderRoomAddress("Đã kết nối",false);
            if(roomAddress.text!="Đã kết nối"||copyEndpoint.Root.activeInHierarchy||changeEndpoint.Root.activeInHierarchy)return false;
            RenderRoomAddress("IP: 127.0.0.1 · 7788",true);
            if(copyEndpoint.Root.activeInHierarchy)return false;
            const string label="IP: 192.0.2.11 / 192.0.2.22 · 7788";
            RenderRoomAddress(label,true);
            if(!changeEndpoint.Root.activeInHierarchy||!copyEndpoint.Root.activeInHierarchy||
                selectedEndpoint!="192.0.2.11:7788")return false;
            RenderRoomAddress(label,true,true);
            if(selectedEndpoint!="192.0.2.22:7788")return false;
            string sink=null;
            var original=copyEndpoint.Button.onClick;
            try{
                copyEndpoint.Button.onClick=new UnityEngine.UI.Button.ButtonClickedEvent();
                copyEndpoint.Button.onClick.AddListener(()=>WriteRoomEndpoint(selectedEndpoint,value=>sink=value));
                copyEndpoint.Button.onClick.Invoke();
            }finally{copyEndpoint.Button.onClick=original;}
            if(sink!="192.0.2.22:7788"||copyEndpoint.Label.text!="Đã sao chép")return false;
            if(!showFeedback)RenderRoomAddress(label,true,true);
            roomTitle.text="Phòng chờ LAN · Mô phỏng";
            Canvas.ForceUpdateCanvases();
            return !roomAddress.isTextTruncated&&!copyEndpoint.Label.isTextTruncated&&
                !changeEndpoint.Label.isTextTruncated&&roomAddress.text.EndsWith(selectedEndpoint,System.StringComparison.Ordinal);
        }

        private void UpdateRoomPages(bool live){
            if((live||!practiceLobby&&!session.Online)&&mapDrawer!=null)mapDrawer.gameObject.SetActive(false);
            bool room=!live&&(practiceLobby||session.ConnectedToRoom);
            if(room&&session.ConnectedToRoom)connectVisible=false;
            homePage.gameObject.SetActive(!live&&!room);
            connectPage.gameObject.SetActive(!live&&!room&&connectVisible);
            roomPage.gameObject.SetActive(room);
            if(!room&&selectedEndpoint!=null){selectedEndpoint=null;++copyFeedbackId;}
            if(live)return;
            var friendly=session.FriendlyStatus(session.Status);
            homeNotice.text=connectVisible?"":friendly;
            if(!room){
                status.text=friendly;
                connectSubmit.Button.interactable=!session.Online;
                address.gameObject.SetActive(!creating);
                connectAddressLabel.SetActive(!creating);
                return;
            }
            bool local=practiceLobby;
            bool host=local||session.IsHost;
            var people=session.RoomSeats;
            var opts=LobbyRules;
            int count=local?seats:people.Length;
            roomTitle.text=local?"Chơi với máy":"Phòng chờ LAN";
            seatSummary.text=$"{count} / {opts.Capacity} người";
            ShowRoomAddress();
            lobbyBackdrop.texture=heroImage.texture;
            lobbyBackdrop.enabled=lobbyBackdrop.texture!=null;
            boardPostcard.texture=opts.MiniOnly?heroImage.texture:boardPostcards[opts.Map];
            if(boardPostcard.texture==null)boardPostcard.texture=heroImage.texture;
            archiveCaption.gameObject.SetActive(!opts.MiniOnly&&SupplyRoomRules.IsArchiveMap(opts.Map));
            archiveSubtitle.text=opts.Map==SupplyRoomRules.CuChiMap?"Không gian trưng bày hư cấu":"Ký ức bên Thạch Hãn  ·  Triển lãm hư cấu";
            previewLabel.text=opts.MiniOnly?"MINIGAME":opts.Map==SupplyRoomRules.CuChiMap?"ĐÈN LUÂN PHIÊN":opts.Map==SupplyRoomRules.QuangTriMap?"MƯA THEO VÒNG":opts.Map==SupplyRoomRules.BachDangMap?"THỦY TRIỀU":$"BẢN ĐỒ   0{opts.Map+1}";
            mapFieldTitle.text=opts.MiniOnly?"Vòng đầu":host?"Bản đồ • Bấm để chọn":"Bản đồ • Bấm để xem";
            mapPicker.Button.interactable=!opts.MiniOnly;
            if(opts.MiniOnly)mapDrawer.gameObject.SetActive(false);
            mapOption.text=opts.MiniOnly?SupplyFolkWidgets.Title(SupplyFolkRules.ForRound(1)):BoardNames[opts.Map];
            mapOption.color=opts.MiniOnly?Muted:Paper;
            roundOption.text=opts.Rounds.ToString();
            modeOption.text=opts.MiniOnly?"Chỉ minigame":"BoardGame + Mini game";
            for(int i=2;i<hostSettings.Length;i++)hostSettings[i].Root.SetActive(host);
            bool boardLocked=!local&&opts.MiniOnly&&count>SupplyRoomRules.BoardCapacity;
            hostSettings[4].Button.interactable=hostSettings[5].Button.interactable=!boardLocked;
            hostSettings[2].Button.interactable=opts.Rounds>SupplyRoomRules.MinRounds;
            hostSettings[3].Button.interactable=opts.Rounds<SupplyRoomRules.MaxRounds;
            seatLabel.text=local?"Đối thủ máy":"Sẵn sàng";
            counter.text=local?$"{seats-1} máy":$"{people.Count(p=>p.Ready)} / {count}";
            seatsMinus.Root.SetActive(local);seatsPlus.Root.SetActive(local);
            seatsMinus.Button.interactable=seats>2;seatsPlus.Button.interactable=seats<opts.Capacity;
            leave.Label.text=local?"Quay lại":"Rời phòng";

            bool needPictures=!opts.MiniOnly&&boardPostcards[opts.Map]==null;
            bool ownReady=false,hasSeat=false;
            avatarName=null;
            portraitPixels=null;
            for(int i=0;i<lobbyCards.Length;i++){
                var card=lobbyCards[i];
                bool visible=i<opts.Capacity;
                card.Rim.gameObject.SetActive(visible);
                if(visible)card.Arrange(opts.MiniOnly);
                bool seated=visible&&i<count;
                card.Content.SetActive(seated);
                card.Empty.SetActive(!seated);
                card.Add.Root.SetActive(local&&i==count);
                if(!seated){
                    card.Controls.SetActive(false);
                    card.Skin=-1;
                    card.Rim.color=new Color32(55,78,73,214);
                    continue;
                }
                bool self=local?i==0:people[i].Client==session.RoomLocalId;
                bool ready=local||people[i].Ready;
                card.Skin=local?(practiceLook+i)%SupplyRoomRules.CharacterCount:
                    Mathf.Clamp(people[i].Character,0,SupplyRoomRules.CharacterCount-1);
                card.Rim.color=self?Gold:Color.Lerp(new Color32(20,40,41,255),Teams[i],.4f);
                card.Name.text=local?(i==0?SavedName:$"Máy {i}"):people[i].Name;
                card.Role.text=self?"BẠN":local?"MÁY":i==0?"CHỦ":"";
                card.Role.color=self?Gold:Teams[i];
                card.Costume.text=SupplyFigures.PorterNames[card.Skin];
                card.Controls.SetActive(self&&(host||!ready));
                card.State.text=ready?"Sẵn sàng":"Đang chọn";
                card.State.color=ready?(Color)new Color32(159,235,178,255):Gold;
                card.StateBar.color=ready?new Color32(30,68,53,248):new Color32(73,58,37,248);
                card.Check.sprite=ready?UiKit.Check:UiKit.Ring;
                card.Check.color=card.State.color;
                bool current=card.Pixels!=null&&card.RenderedSkin==card.Skin;
                card.Portrait.enabled=current;
                needPictures|=!current;
                if(self){
                    hasSeat=true;
                    avatarName=card.Costume;
                    ownReady=ready;
                    if(current)portraitPixels=card.Pixels;
                }
            }
            if(needPictures&&!drawingLobby&&coverCamera!=null)StartCoroutine(DrawLobbyPictures());
            start.Root.SetActive(host);start.Button.interactable=local||session.MayStart;
            readyButton.Root.SetActive(!host);
            readyButton.Button.interactable=hasSeat;
            readyButton.Label.text=ownReady?"Bỏ sẵn sàng":"Sẵn sàng";
            roomHint.text=local?"":session.IsHost&&boardLocked?"Sa bàn tối đa 6 người.":session.IsHost?(count<2?"Chờ thêm người":session.MayStart?"Tất cả đã sẵn sàng":"Chờ mọi người sẵn sàng"):
                !hasSeat?"Đang nhận chỗ…":ownReady?"Chờ chủ phòng bắt đầu":"";
        }
        private System.Collections.IEnumerator CaptureHomeBanner(){
            if(heroImage.texture!=null||boardWorld==null||Camera.main==null)yield break;
            yield return null;
            var cam=Camera.main;
            var oldPos=cam.transform.position;var oldRot=cam.transform.rotation;float fov=cam.fieldOfView;
            var previous=cam.targetTexture;
            heroFrame=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32){name="Cinematic front-end banner"};
            try{
                boardWorld.StageCoverArt();
                cam.targetTexture=heroFrame;
                RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest{destination=heroFrame});
                heroImage.texture=heroFrame;heroImage.color=Color.white;
            }finally{
                cam.targetTexture=previous;
                boardWorld.EndCoverArt();
                cam.fieldOfView=fov;cam.transform.SetPositionAndRotation(oldPos,oldRot);
            }
        }
        private void DestroyRoomPreview(){
            if(heroFrame!=null){heroFrame.Release();Destroy(heroFrame);}
            foreach(var card in lobbyCards)if(card?.Pixels!=null)Destroy(card.Pixels);
            foreach(var frame in boardPostcards)if(frame!=null){frame.Release();Destroy(frame);}
            if(lobbyGlow!=null)Destroy(lobbyGlow);
            if(coverTexture!=null){coverTexture.Release();Destroy(coverTexture);}
        }
    }
}
