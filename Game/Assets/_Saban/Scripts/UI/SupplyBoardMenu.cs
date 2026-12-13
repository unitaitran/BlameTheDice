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
        private readonly TMP_Text[] roomNames=new TMP_Text[6],roomLooks=new TMP_Text[6],roomReady=new TMP_Text[6];
        private readonly UiKit.Action[] hostSettings=new UiKit.Action[6];
        private UiKit.Action readyButton;
        private bool practiceLobby,connectVisible,creating;
        private readonly SupplyRoomRules practiceRules=new();
        private int practiceLook;
        private Camera coverCamera;
        private RenderTexture coverTexture,heroFrame;
        private RawImage heroImage,portraitImage;
        private Texture2D portraitPixels;
        private Transform coverModel;
        private int previewSkin=-1;
        private const int CoverLayer=29;
        private const string NamePref="Saban.Supply.profile";
        private static readonly string[] BoardNames={"Mường Thanh","Nậm Rốm"};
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

            roomPage=UiKit.Box("Room lobby",menu,0,0,Width,Height);
            UiKit.Fill(roomPage,null,new Color32(17,26,27,255));
            Text(roomPage,"BLAME THE DICE!  /  SẢNH",16,Gold,94,48,700,38,true);
            roomTitle=Text(roomPage,"",44,Paper,92,87,838,65,true);
            roomAddress=Text(roomPage,"",16,Muted,930,87,574,55,true,TextAlignmentOptions.MidlineRight);
            var party=Panel(roomPage,"Room roster",92,176,448,504,new Color32(28,43,40,255));
            Text(party,"NGƯỜI CHƠI",18,Gold,23,17,374,46,true);
            for(int i=0;i<6;i++){
                var row=Panel(party,"Seat "+(i+1),20,70+i*63,408,53,new Color32(41,58,49,255));
                UiKit.Fill(UiKit.Box("Player color",row,13,20,11,11),UiKit.Circle,Teams[i]);
                roomNames[i]=Text(row,"",16,Paper,37,4,182,26,true);
                roomNames[i].textWrappingMode=TextWrappingModes.NoWrap;roomNames[i].overflowMode=TextOverflowModes.Ellipsis;
                roomLooks[i]=Text(row,"",13,Muted,37,27,182,22);
                roomReady[i]=Text(row,"",14,Gold,222,4,174,44,true,TextAlignmentOptions.MidlineRight);
            }
            var look=Panel(roomPage,"Porter preview",560,176,398,504,new Color32(30,45,42,255));
            Text(look,"NHÂN VẬT",18,Gold,20,17,353,46,true);
            var portrait=UiKit.Box("Preview image",look,20,68,358,331).gameObject.AddComponent<RawImage>();
            portrait.raycastTarget=false;portraitImage=portrait;
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null){
                coverTexture=new RenderTexture(480,444,24,RenderTextureFormat.ARGB32){name="Porter portrait"};
                portrait.texture=coverTexture;
                var c=new GameObject("Portrait camera");c.transform.SetParent(transform);
                coverCamera=c.AddComponent<Camera>();coverCamera.targetTexture=coverTexture;
                coverCamera.cullingMask=1<<CoverLayer;
                coverCamera.orthographic=true;coverCamera.orthographicSize=1.47f;
                coverCamera.depth=-100;coverCamera.allowHDR=false;
                coverCamera.clearFlags=CameraClearFlags.SolidColor;
                coverCamera.backgroundColor=new Color32(36,56,48,255);
                coverCamera.nearClipPlane=.1f;coverCamera.farClipPlane=10;
                coverCamera.fieldOfView=29;
                coverCamera.transform.SetPositionAndRotation(new Vector3(-129.90f,1.31f,5.2f),Quaternion.LookRotation(new Vector3(-.10f,-.22f,-5.2f)));
                if(Camera.main!=null)Camera.main.cullingMask&=~(1<<CoverLayer);
                coverCamera.enabled=false;
            }
            Button(look,"‹",20,419,54,48,()=>ChooseLook(-1),false,22);
            avatarName=Text(look,"",20,Paper,81,418,236,50,true,TextAlignmentOptions.Center);
            Button(look,"›",324,419,54,48,()=>ChooseLook(1),false,22);

            var config=Panel(roomPage,"Match settings",978,176,526,504,new Color32(28,43,40,255));
            Text(config,"THIẾT LẬP TRẬN",18,Gold,22,17,480,46,true);
            mapOption=RoomRule(config,"Bản đồ",69,0,delta=>ChangeRules(0,delta));
            roundOption=RoomRule(config,"Số vòng",188,2,delta=>ChangeRules(1,delta));
            modeOption=RoomRule(config,"Chế độ",307,4,delta=>ChangeRules(2,delta));
            counter=Text(config,"",15,Paper,23,425,370,34,true);
            seatsMinus=Button(config,"−",390,425,45,35,()=>SetSeats(-1),false,17);
            seatsPlus=Button(config,"+",459,425,45,35,()=>SetSeats(1),false,17);
            leave=Button(roomPage,"Quay lại",93,726,176,54,LeaveLobby,false,18);
            readyButton=Button(roomPage,"Sẵn sàng",1304,726,200,54,ToggleLobbyReady,true,19);
            start=Button(roomPage,"Bắt đầu",1304,726,200,54,StartLobby,true,19);
            roomHint=Text(roomPage,"",15,Muted,300,732,967,44,true,TextAlignmentOptions.MidlineRight);
            roomPage.gameObject.SetActive(false);
        }
        private UiKit.Action connectSubmit,seatsMinus,seatsPlus;
        private GameObject connectAddressLabel;

        private TMP_Text RoomRule(Transform parent,string title,int y,int index,UnityEngine.Events.UnityAction<int> click){
            Text(parent,title,16,Muted,22,y,483,31,true);
            hostSettings[index]=Button(parent,"‹",22,y+36,53,49,()=>click(-1),false,22);
            hostSettings[index+1]=Button(parent,"›",451,y+36,53,49,()=>click(1),false,22);
            var field=Panel(parent,title,86,y+36,354,49,new Color32(37,57,50,255));
            return Text(field,"",20,Paper,4,0,346,49,true,TextAlignmentOptions.Center);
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
                if(practiceLobby)rule.Rounds=next;else session.SetLobbyRounds(next);
            }else{
                if(practiceLobby)rule.MiniOnly=!rule.MiniOnly;else session.SetLobbyMode(!rule.MiniOnly);
            }
            if(practiceLobby)Refresh();
        }
        private void SetSeats(int step){seats=Mathf.Clamp(seats+step,2,6);Refresh();}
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
        private void CharacterPreview(int skin){
            if(coverCamera==null)return;
            if(previewSkin==skin)return;
            previewSkin=skin;
            if(coverModel!=null){coverModel.gameObject.SetActive(false);Destroy(coverModel.gameObject);}
            coverModel=SupplyFigures.CreateSkin(coverCamera.transform.parent,skin,Teams[skin]);
            coverModel.position=new Vector3(-130,0,0);
            coverModel.rotation=Quaternion.Euler(0,-7,0);
            foreach(var t in coverModel.GetComponentsInChildren<Transform>(true))t.gameObject.layer=CoverLayer;
            StartCoroutine(DrawPortrait(skin));
        }
        private System.Collections.IEnumerator DrawPortrait(int skin){
            yield return null;
            if(skin!=previewSkin||!roomPage.gameObject.activeInHierarchy||coverCamera==null)yield break;
            RenderPipeline.SubmitRenderRequest(coverCamera,new RenderPipeline.StandardRequest{destination=coverTexture});
            if(portraitPixels==null)portraitPixels=new Texture2D(480,444,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try{
                RenderTexture.active=coverTexture;
                portraitPixels.ReadPixels(new Rect(0,0,480,444),0,0);portraitPixels.Apply();
                portraitImage.texture=portraitPixels;
                Debug.Log("[Lobby portrait] Captured skin "+skin);
            }finally{RenderTexture.active=previous;}
        }
        private void UpdateRoomPages(bool live){
            bool room=!live&&(practiceLobby||session.ConnectedToRoom);
            if(room&&session.ConnectedToRoom)connectVisible=false;
            homePage.gameObject.SetActive(!live&&!room);
            connectPage.gameObject.SetActive(!live&&!room&&connectVisible);
            roomPage.gameObject.SetActive(room);
            if(!room)previewSkin=-1;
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
            roomTitle.text=local?"Chơi thử":$"Phòng LAN  ·  {people.Length}/6";
            roomAddress.text=local?"":session.IsHost?session.RoomAddress:"Đã kết nối";
            mapOption.text=opts.MiniOnly?"Không dùng bàn":BoardNames[opts.Map];
            roundOption.text=opts.Rounds.ToString();
            modeOption.text=opts.MiniOnly?"Chỉ minigame":"Sa bàn + minigame";
            for(int i=0;i<hostSettings.Length;i++)hostSettings[i].Root.SetActive(host&&(!opts.MiniOnly||i>=2));
            counter.gameObject.SetActive(local);
            counter.text=$"{seats-1} máy";
            seatsMinus.Root.SetActive(local);seatsPlus.Root.SetActive(local);
            int skin=CurrentLook();
            avatarName.text=SupplyFigures.PorterNames[skin];
            CharacterPreview(skin);
            for(int i=0;i<6;i++){
                bool seated=local?i<seats:i<people.Length;
                roomNames[i].text=seated?(local?(i==0?SavedName:$"Máy {i}"):people[i].Name):"Trống";
                roomLooks[i].text=seated?SupplyFigures.PorterNames[local?(skin+i)%SupplyRoomRules.CharacterCount:people[i].Character]:"";
                roomReady[i].text=!seated?"":local?(i==0?"Bạn":"Máy"):(i==0?"Chủ phòng":people[i].Ready?"✓ Sẵn sàng":"Đang chọn");
            }
            start.Root.SetActive(host);start.Button.interactable=local||session.MayStart;
            readyButton.Root.SetActive(!host);
            bool ownReady=!local&&(people.FirstOrDefault(x=>x.Client==session.RoomLocalId)?.Ready??false);
            readyButton.Label.text=ownReady?"Bỏ sẵn sàng":"Sẵn sàng";
            roomHint.text=local?"":session.IsHost?(people.Length<2?"Chờ thêm người":session.MayStart?"Tất cả đã sẵn sàng":"Chờ mọi người sẵn sàng"):
                (ownReady?"Chờ chủ phòng bắt đầu":"");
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
            if(portraitPixels!=null)Destroy(portraitPixels);
            if(coverTexture!=null){coverTexture.Release();Destroy(coverTexture);}
        }
    }
}