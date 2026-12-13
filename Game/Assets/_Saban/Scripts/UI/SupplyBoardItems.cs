using Saban.Core;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private RectTransform chooseItemPanel,flightPanel,miniPanel,boxConfirm;
        private TMP_Text itemTargetHint, flightHint, miniLead, miniFeedback;
        private RectTransform miniMarker,miniZone;
        private Image miniIcon;
        private UiKit.Action itemAction,boxAction,acceptTarget,miniButton,giftAction;
        private readonly UiKit.Action[] itemTargets=new UiKit.Action[SupplyMap.MaxPlayers];
        private int targetSeat=-1, targetKey=-1;
        private int boxKey=-1;
        private bool miniMine;
        private const int MeterWidth=382;

        private RectTransform inventory,healthBar;
        private readonly Image[] healthSegments=new Image[SupplyMap.MaxHealth];
        private UiKit.Action cargoSlot,offerSlot;
        private Image equippedIcon,giftIcon,offerIcon;
        private TMP_Text cargoCount,giftCount;
        private bool itemCanUse,gearCommitting;
        private CanvasGroup inventoryGroup;
        private void BuildItemsUI(RectTransform dock){
            inventory=Panel(play,"Private inventory",687,827,226,47,new Color32(20,31,24,231));
            inventoryGroup=inventory.gameObject.AddComponent<CanvasGroup>();
            for(int i=0;i<5;i++){
                var empty=Panel(inventory,"Empty slot "+(i+1),5+i*44,4,40,39,new Color32(62,71,61,162));
                var inset=UiKit.Box("Slot inset",empty,2,2,36,35);
                UiKit.Fill(inset,UiKit.RoundedSmall,new Color32(32,46,34,239));
            }
            healthBar=Panel(play,"Private health bar",1454,97,127,22,new Color32(20,31,24,240));
            const float horizontalInset=6,gap=2;
            float segmentWidth=(127-horizontalInset*2-gap*(healthSegments.Length-1))/healthSegments.Length;
            for(int i=0;i<healthSegments.Length;i++){
                var segment=UiKit.Box("Health segment "+(i+1),healthBar,horizontalInset+i*(segmentWidth+gap),6,segmentWidth,10);
                healthSegments[i]=UiKit.Fill(segment,null,new Color32(237,126,107,255));
            }
            Tip(healthBar,()=>$"Máu: {OwnPawn().Health}/{SupplyMap.MaxHealth}. Dừng đúng ô bom: mất 1 máu. Hết máu: về ô xuất phát.");
            healthBar.gameObject.SetActive(false);
            cargoSlot=Slot(inventory,"Gạo",5,()=>FlashGear(9));
            var cargo=Icon(cargoSlot,9);
            cargo.color=Paper;
            cargoCount=Text(cargoSlot.Rect,"",11,Paper,23,23,15,14,true,TextAlignmentOptions.Center);
            Tip(cargoSlot.Rect,()=> $"Đang chở {OwnPawn().Cargo} bao gạo. Mang tới trạm để giao.");
            itemAction=Slot(inventory,"Vật dụng",49,StartItemAction);
            equippedIcon=Icon(itemAction,0);
            Tip(itemAction.Rect,()=>Describe(OwnPawn().Item)+(itemCanUse?"\nBấm để dùng.":""));
            boxAction=Slot(inventory,"Hộp đen",93,SelectBox);
            Icon(boxAction,8);
            Tip(boxAction.Rect,()=>"Hộp đen · 2/3 bay tới ô bất kỳ. 1/3 về ô đầu và mất gạo đang chở."+ 
                (session.View.Phase==SupplyPhase.Action?"\nBấm để mở.":""));
            giftAction=Slot(inventory,"Quà chờ",137,()=>ReceiveGear(false));
            giftIcon=Icon(giftAction,7);
            giftCount=Text(giftAction.Rect,"",11,Paper,23,23,15,14,true,TextAlignmentOptions.Center);
            Tip(giftAction.Rect,()=> $"Quà chờ ({OwnPawn().Gifts.Length}) · "+Describe(OwnPawn().Gifts[0])+"\nBấm sau khi dừng để đổi món đang giữ.");
            offerSlot=Slot(inventory,"Đồ nhặt được",181,()=>ReceiveGear(true));
            offerIcon=Icon(offerSlot,7);
            Tip(offerSlot.Rect,()=>"Đồ vừa nhặt · "+Describe(OwnPawn().Offer)+"\nBấm để thay món đang giữ.");

            chooseItemPanel=Panel(play,"Private target commands",755,695,90,43,new Color32(20,31,24,234));
            acceptTarget=Slot(chooseItemPanel,"Dùng",4,ConfirmTarget);
            Icon(acceptTarget,11);Tip(acceptTarget.Rect,()=>targetSeat>=0?TargetDescription(targetSeat):"Bấm vào nhân vật được đánh dấu trên bàn.");
            cancelAim=Slot(chooseItemPanel,"Hủy",46,CancelAim);
            Icon(cancelAim,12);Tip(cancelAim.Rect,()=>"Hủy chọn · Esc hoặc chuột phải.");
            chooseItemPanel.gameObject.SetActive(false);

            boxConfirm=Panel(play,"Black box confirmation",755,695,90,43,new Color32(20,31,24,244));
            boxOpen=Slot(boxConfirm,"Mở hộp đen",4,()=>{boxKey=-1;CommitGear(8,SupplyMove.OpenBox);Refresh();});
            Icon(boxOpen,11);Tip(boxOpen.Rect,()=>"Mở hộp · 2/3 được bay, 1/3 về ô đầu và mất gạo đang chở.");
            boxCancel=Slot(boxConfirm,"Hủy",46,CancelAim);
            Icon(boxCancel,12);Tip(boxCancel.Rect,()=>"Hủy mở hộp đen.");
            boxConfirm.gameObject.SetActive(false);

            flightPanel=Panel(play,"Flight map command",775,819,50,48,new Color32(24,34,26,237));
            flightIcon=Slot(flightPanel,"Chọn ô đáp trên bản đồ",5,()=>boardWorld?.ResetFlightView());
            Icon(flightIcon,17);Tip(flightIcon.Rect,()=>"Chọn ô đáp trực tiếp trên bản đồ. Bấm biểu tượng để đưa camera về toàn bàn.");
            flightPanel.gameObject.SetActive(false);

            miniPanel=Panel(play,"Minigame Canh nhip",563,786,474,94,new Color32(25,36,28,253));
            var miniTitle=Text(miniPanel,"CANH NHỊP",14,Gold,13,6,123,25,true);
            Tip(miniTitle.rectTransform,()=>miniLead.text+"\n"+miniFeedback.text);
            miniLead=Text(miniPanel,"",14,Paper,126,5,328,29,true);
            miniLead.textWrappingMode=TextWrappingModes.NoWrap;
            miniLead.overflowMode=TextOverflowModes.Ellipsis;
            var track=Panel(miniPanel,"Timing track",13,43,MeterWidth,24,new Color32(56,69,57,255));
            miniZone=UiKit.Box("Gold area",track,0,0,61,28);
            UiKit.Fill(miniZone,null,new Color32(235,191,91,255));
            miniMarker=UiKit.Box("Time marker",track,0,-4,5,36);
            UiKit.Fill(miniMarker,null,new Color32(255,245,218,255));
            miniButton=Slot(miniPanel,"Canh nhịp",418,PlayMiniButton);
            miniButton.Rect.anchoredPosition=new Vector2(418,-35);
            miniIcon=Icon(miniButton,18);
            Tip(miniButton.Rect,()=>session.View.MiniStart<0?"Bấm để bắt đầu canh nhịp.":"Bấm hoặc nhấn phím cách khi kim vào vùng vàng.");
            miniFeedback=Text(miniPanel,"",16,Muted,0,0,1,1);miniFeedback.gameObject.SetActive(false);
            miniPanel.gameObject.SetActive(false);
            BuildFolkHud();
        }

        private int TurnKey()=>session.View.Round*SupplyMap.MaxPlayers+session.View.Active;
        private SupplyPawn OwnPawn()=>session.View.Players[session.View.Active];
        private bool MayShowGear()=>!SettingsOpen&&session.LocalTurn&&!handoff.gameObject.activeSelf&&boardWorld?.Exploring!=true;
        private void FlashGear(int icon){if(MayShowGear())boardWorld?.FlashGear(session.View.Active,icon);}
        private void CommitGear(int icon,SupplyMove move,int arg=0){
            if(gearCommitting||!MayShowGear())return;
            FlashGear(icon);
            StartCoroutine(CommitAfterCue(move,arg,TurnKey(),session.View.Revision));
        }
        private System.Collections.IEnumerator CommitAfterCue(SupplyMove move,int arg,int key,int rev){
            gearCommitting=true;
            yield return new WaitForSecondsRealtime(.36f);
            gearCommitting=false;
            if(MayShowGear()&&TurnKey()==key&&session.View.Revision==rev)TakeMove(move,arg);
        }
        private void SelectBox(){
            if(!MayShowGear())return;
            FlashGear(8);
            if(session.View.Phase!=SupplyPhase.Action)return;
            targetKey=-1;targetSeat=-1;boxKey=TurnKey();Refresh();
        }
        private void ReceiveGear(bool offer){
            if(!MayShowGear()||session.View.Phase!=SupplyPhase.Action)return;
            var p=OwnPawn();
            if(offer?p.Offer==SupplyItem.None:p.Gifts.Length==0)return;
            CommitGear((int)(offer?p.Offer:p.Gifts[0]),offer?SupplyMove.AcceptLoot:SupplyMove.ClaimGift);
        }
        private void StartItemAction(){
            if(!MayShowGear())return;
            var v=session.View;
            var item=OwnPawn().Item;
            if(item==SupplyItem.None)return;
            FlashGear((int)item);
            if(v.Phase!=SupplyPhase.Action||!itemCanUse)return;
            if(item==SupplyItem.Sand){CommitGear((int)item,SupplyMove.PlaceSand);return;}
            targetKey=TurnKey();targetSeat=-1;boxKey=-1;
            Refresh();
        }

        private void ConfirmTarget(){
            var v=session.View;
            if(targetKey!=TurnKey()||targetSeat<0||!session.CanUseOn(targetSeat))return;
            int seat=targetSeat;
            targetKey=-1;targetSeat=-1;
            CommitGear((int)v.Players[v.Active].Item,SupplyGeometry.ItemMove(v.Players[v.Active].Item),seat);
            Refresh();
        }

        private void PlayMiniButton(){
            if(!miniMine||SettingsOpen)return;
            var v=session.View;
            if(v.MiniStart<0)TakeMove(SupplyMove.MiniReady);
            else if(v.RuntimeFolk){
                int input=SupplyFolkWidgets.DefaultArg(v.FolkKind,v.MiniStep);
                if(input>=0)ChooseFolk(input);
            }else if(session.MiniProgress>=0)TakeMove(SupplyMove.MiniPress);
        }

        private static string Item(SupplyItem item)=>item switch{
            SupplyItem.Bicycle=>"Xe đạp thồ",SupplyItem.Priority=>"Phiếu đường",
            SupplyItem.Sand=>"Rải cát",SupplyItem.Swap=>"Đổi chỗ",
            SupplyItem.Plank=>"Ván vượt lầy",SupplyItem.Pull=>"Kéo bạn",
            SupplyItem.RestChit=>"Phiếu nghỉ",_=>"Không có đồ"
        };

        private void RefreshItems(SupplyView v, SupplyPawn p,bool mine,bool taking,bool giving){
            bool action=mine&&v.Phase==SupplyPhase.Action&&!v.RescuePending;
            int key=TurnKey();
            if(!action||targetKey!=key){targetKey=-1;targetSeat=-1;}
            if(!action||boxKey!=key)boxKey=-1;
            int valid=0;
            if(action){
                for(int j=0;j<v.Players.Length;j++)if(session.CanUseOn(j))valid|=1<<j;
            }
            bool aiming=action&&targetKey==key&&valid!=0;
            if(aiming&&targetSeat>=0&&(valid&(1<<targetSeat))==0)targetSeat=-1;
            aimMask=aiming?valid:0;
            int mark=aiming&&targetSeat>=0?session.PullSpot(targetSeat):-1;
            boardWorld?.ShowItemTargets(aimMask,aiming?targetSeat:-1,mark);
            chooseItemPanel.gameObject.SetActive(aiming);
            acceptTarget.Button.interactable=aiming&&targetSeat>=0;

            bool hasOffer=action&&p.Offer!=SupplyItem.None;
            bool hasSand=action&&p.Item==SupplyItem.Sand&&(v.Traps&(1L<<p.Node))==0;
            bool hasItem=action&&(hasSand||valid!=0);
            itemCanUse=hasItem;
            bool hasGift=mine&&p.Gifts.Length>0;
            bool opening=action&&p.HasBox&&boxKey==key;
            primary.Root.SetActive(action&&(taking||giving));
            primaryIcon.sprite=GearSprite(giving?15:14);
            boxConfirm.gameObject.SetActive(opening);
            bool showGear=mine&&v.Phase!=SupplyPhase.Minigame&&v.Phase!=SupplyPhase.Flight;
            inventory.gameObject.SetActive(showGear);
            healthBar.gameObject.SetActive(showGear);
            if(showGear){
                Color filled=p.Health<=1?new Color32(248,102,82,255):new Color32(237,126,107,255);
                for(int i=0;i<healthSegments.Length;i++)
                    healthSegments[i].color=i<p.Health?filled:new Color32(70,78,68,255);
            }
            if(showGear){
                int x=5;
                PlaceSlot(cargoSlot,true,ref x);
                cargoCount.text=p.Cargo.ToString();
                PlaceSlot(itemAction,p.Item!=SupplyItem.None,ref x);
                if(p.Item!=SupplyItem.None)equippedIcon.sprite=GearSprite((int)p.Item);
                PlaceSlot(boxAction,p.HasBox,ref x);
                PlaceSlot(giftAction,hasGift,ref x);
                if(hasGift){giftIcon.sprite=GearSprite((int)p.Gifts[0]);giftCount.text=p.Gifts.Length.ToString();}
                PlaceSlot(offerSlot,hasOffer,ref x);
                if(hasOffer)offerIcon.sprite=GearSprite((int)p.Offer);
                float w=x;
                inventory.sizeDelta=new Vector2(w,47);
                inventory.anchoredPosition=new Vector2((Width-w)*.5f,-827);
            }
            bool choice=action&&(taking||giving||hasOffer||hasItem||p.HasBox||hasGift||IsRewardTurn());
            pass.Root.SetActive(choice);
            if(action&&!choice)hint=Places[p.Node]+" · Tự kết thúc lượt.";

            flightPanel.gameObject.SetActive(mine&&v.Phase==SupplyPhase.Flight);
            miniPanel.gameObject.SetActive(v.Phase==SupplyPhase.Minigame&&!v.RuntimeFolk&&!handoff.gameObject.activeSelf);
            folkPanel.gameObject.SetActive(v.Phase==SupplyPhase.Minigame&&v.RuntimeFolk&&!handoff.gameObject.activeSelf);
            miniMine=mine&&v.Phase==SupplyPhase.Minigame;
            if(v.Phase==SupplyPhase.Minigame){
                miniLead.text=!miniMine?"Chờ "+p.Name:v.MiniStart<0?"Bấm đồng hồ để bắt đầu":"Bấm khi kim vào vùng vàng";
                miniFeedback.text=(v.MiniOnly?"Cộng điểm qua các vòng.\n":$"Top {(v.Round>=7?4:3)} có quà ngẫu nhiên • Hạng 1 có thể nhận 2 món.\n")+string.Join("   •   ",System.Linq.Enumerable.Select(v.Players,(seat,i)=>
                    v.MiniScores[i]<0?seat.Name+" —":seat.Name+" "+(v.MiniScores[i]/1000f).ToString("0.0")));
                miniButton.Root.SetActive(miniMine);
                miniZone.anchoredPosition=new Vector2(Mathf.Clamp(v.MiniTarget*MeterWidth-30,0,MeterWidth-61),0);
            }
            if(v.Phase==SupplyPhase.Flight&&!mine)hint=p.Name+" đang chọn ô đáp.";
        }

        private readonly List<(RectTransform rect,Func<string> text)> hoverTips=new();
        private readonly Sprite[] gearSprites=new Sprite[23];
        private RectTransform tooltip;
        private Vector2? proofPointer;
        private TMP_Text tooltipText;
        private static readonly Color[] GearInk={
            Color.white,new Color32(216,192,128,255),new Color32(132,213,223,255),new Color32(213,219,162,255),
            new Color32(248,173,106,255),new Color32(176,221,140,255),new Color32(220,175,129,255),
            new Color32(244,202,119,255),new Color32(202,171,238,255),new Color32(247,224,175,255)
        };
        private UiKit.Action Slot(RectTransform p,string name,int x,UnityEngine.Events.UnityAction pressed){
            var a=Button(p,"",x,4,40,39,pressed,false,12);
            a.Root.name=name;
            var colors=a.Button.colors;
            colors.normalColor=new Color32(44,55,41,255);
            colors.highlightedColor=colors.selectedColor=new Color32(79,91,60,255);
            colors.pressedColor=new Color32(116,103,57,255);
            a.Button.colors=colors;
            return a;
        }
        private Image Icon(UiKit.Action a,int icon)=>UiKit.Icon(a.Rect,GearSprite(icon),Color.white,7,6,26);
        private static void PlaceSlot(UiKit.Action a,bool on,ref int x){
            a.Root.SetActive(on);
            a.Rect.anchoredPosition=new Vector2(x,-4);x+=44;
        }
        private Sprite GearSprite(int id){
            if(gearSprites[id]!=null)return gearSprites[id];
            const int n=56;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Supply icon "+id,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var colors=new Color32[n*n];
            var strokes=new List<(Vector2 a,Vector2 b,float w)>();
            var rings=new List<(Vector2 c,float r,float w)>();
            void Line(float ax,float ay,float bx,float by,float w=.067f)=>strokes.Add((new Vector2(ax,ay),new Vector2(bx,by),w));
            void Ring(float x,float y,float r,float w=.065f)=>rings.Add((new Vector2(x,y),r,w));
            void Quad(float x,float y,float w,float h){Line(x,y,x+w,y);Line(x+w,y,x+w,y+h);Line(x+w,y+h,x,y+h);Line(x,y+h,x,y);}
            switch(id){
                case 1:
                    Ring(-.57f,-.29f,.29f);Ring(.57f,-.29f,.29f);
                    Line(-.59f,-.29f,-.29f,.30f);Line(-.29f,.30f,.48f,.30f);
                    Line(-.59f,-.29f,.19f,-.29f);Line(.19f,-.29f,-.29f,.30f);Line(.19f,-.29f,.48f,.30f);
                    Line(.58f,-.29f,.42f,.57f);Line(.42f,.57f,.66f,.64f);Line(-.42f,.42f,-.18f,.42f);break;
                case 2:
                case 3:
                    Quad(-.68f,-.48f,1.36f,.96f);Line(-.47f,.21f,-.10f,.21f);Line(-.47f,-.05f,.19f,-.05f);
                    Line(.29f,.13f,.49f,-.02f);Line(.49f,-.02f,.29f,-.19f);break;
                case 4:
                    Line(-.67f,-.49f,.69f,-.49f);Line(-.64f,-.48f,-.44f,-.18f);Line(-.44f,-.18f,-.12f,.04f);
                    Line(-.12f,.04f,.19f,.02f);Line(.19f,.02f,.63f,-.46f);
                    Ring(-.26f,.35f,.025f);Ring(.12f,.55f,.031f);Ring(.47f,.31f,.027f);break;
                case 5:
                    Line(-.65f,.30f,.65f,.30f);Line(.65f,.30f,.34f,.59f);Line(.65f,.30f,.34f,.05f);
                    Line(.65f,-.30f,-.65f,-.30f);Line(-.65f,-.30f,-.34f,-.59f);Line(-.65f,-.30f,-.34f,-.05f);break;
                case 6:
                    Quad(-.64f,-.58f,1.29f,.31f);Quad(-.64f,-.14f,1.29f,.31f);Quad(-.64f,.30f,1.29f,.31f);
                    Line(-.39f,-.52f,-.39f,-.32f,.035f);Line(.38f,-.07f,.38f,.09f,.035f);break;
                case 7:
                    Ring(-.18f,.15f,.40f);Ring(-.18f,.15f,.21f,.050f);
                    Line(.19f,-.03f,.61f,-.43f);Line(.61f,-.43f,.52f,-.64f);break;
                case 8:
                    Line(-.68f,.26f,0,.62f);Line(0,.62f,.68f,.26f);Line(.68f,.26f,0,-.09f);Line(0,-.09f,-.68f,.26f);
                    Line(-.68f,.26f,-.68f,-.40f);Line(-.68f,-.40f,0,-.73f);Line(0,-.73f,.68f,-.40f);
                    Line(.68f,-.40f,.68f,.26f);Line(0,-.09f,0,-.73f);Line(-.34f,.45f,.34f,.10f);break;
                case 9:
                    Line(-.24f,.42f,.25f,.42f);Line(.25f,.42f,.11f,.62f);Line(.11f,.62f,-.14f,.62f);Line(-.14f,.62f,-.24f,.42f);
                    Line(-.20f,.40f,-.54f,.03f);Line(-.54f,.03f,-.62f,-.45f);Line(-.62f,-.45f,-.37f,-.65f);
                    Line(-.37f,-.65f,.37f,-.65f);Line(.37f,-.65f,.62f,-.45f);Line(.62f,-.45f,.54f,.03f);Line(.54f,.03f,.20f,.40f);Line(0,-.35f,0,.10f,.045f);break;
                case 10:
                    Quad(-.74f,-.74f,1.48f,1.48f);
                    Ring(-.35f,.35f,.044f);Ring(0,0,.044f);Ring(.35f,-.35f,.044f);break;
                case 11:
                    Line(-.66f,.01f,-.24f,-.43f,.10f);Line(-.24f,-.43f,.65f,.53f,.10f);break;
                case 12:
                    Line(-.48f,-.48f,.48f,.48f,.09f);Line(-.48f,.48f,.48f,-.48f,.09f);break;
                case 13:
                    Line(-.42f,.44f,.03f,0,.083f);Line(.03f,0,-.42f,-.44f,.083f);
                    Line(.10f,.44f,.55f,0,.083f);Line(.55f,0,.10f,-.44f,.083f);break;
                case 14:
                case 15:{
                    float sign=id==14?1:-1;
                    Line(-.57f,-.53f*sign,.57f,-.53f*sign);
                    Line(0,.62f*sign,0,-.20f*sign,.075f);
                    Line(-.36f,.14f*sign,0,-.20f*sign,.075f);Line(.36f,.14f*sign,0,-.20f*sign,.075f);break;
                }
                case 16:
                    Ring(0,0,.43f,.09f);Ring(0,0,.07f,.058f);break;
                case 17:
                    Line(0,-.64f,0,.68f,.116f);
                    Line(-.68f,-.07f,0,.18f,.105f);Line(0,.18f,.68f,-.07f,.105f);
                    Line(-.29f,-.54f,0,-.36f,.09f);Line(0,-.36f,.29f,-.54f,.09f);break;
                case 18:
                    Ring(0,0,.65f,.08f);Line(0,.37f,0,0,.078f);Line(0,0,.31f,-.12f,.078f);break;
                case 19:
                    Quad(-.73f,-.63f,.90f,1.26f);Line(-.28f,0,.72f,0,.081f);
                    Line(.72f,0,.42f,.30f,.081f);Line(.72f,0,.42f,-.30f,.081f);break;
                case 22:
                    Line(0,-.66f,-.62f,-.05f,.093f);Line(-.62f,-.05f,-.67f,.24f,.093f);
                    Line(-.67f,.24f,-.46f,.51f,.093f);Line(-.46f,.51f,-.23f,.54f,.093f);
                    Line(-.23f,.54f,0,.28f,.093f);Line(0,.28f,.23f,.54f,.093f);
                    Line(.23f,.54f,.46f,.51f,.093f);Line(.46f,.51f,.67f,.24f,.093f);
                    Line(.67f,.24f,.62f,-.05f,.093f);Line(.62f,-.05f,0,-.66f,.093f);
                    Line(-.45f,.12f,.45f,.12f,.16f);Line(-.32f,-.09f,.32f,-.09f,.18f);
                    Line(-.2f,-.29f,.2f,-.29f,.15f);Line(0,-.44f,0,-.25f,.135f);
                    break;
                case 21:
                    Quad(-.66f,-.59f,1.32f,.83f);
                    Quad(-.74f,.16f,1.48f,.23f);Line(0,-.59f,0,.39f,.09f);
                    Ring(-.23f,.56f,.17f,.055f);Ring(.23f,.56f,.17f,.055f);break;
                case 20:
                    Line(-.68f,.28f,-.68f,.68f);Line(-.68f,.68f,-.28f,.68f);
                    Line(.68f,.28f,.68f,.68f);Line(.68f,.68f,.28f,.68f);
                    Line(-.68f,-.28f,-.68f,-.68f);Line(-.68f,-.68f,-.28f,-.68f);
                    Line(.68f,-.28f,.68f,-.68f);Line(.68f,-.68f,.28f,-.68f);Ring(0,0,.24f,.065f);break;
            }
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                var pt=new Vector2((x+.5f)*2/n-1,(y+.5f)*2/n-1);
                float d=100;
                foreach(var s in strokes){var v=s.b-s.a;float t=Mathf.Clamp01(Vector2.Dot(pt-s.a,v)/v.sqrMagnitude);d=Mathf.Min(d,Vector2.Distance(pt,s.a+v*t)-s.w);}
                foreach(var r in rings)d=Mathf.Min(d,Mathf.Abs(Vector2.Distance(pt,r.c)-r.r)-r.w);
                Color32 c=id<GearInk.Length?GearInk[id]:(Color32)Paper;c.a=(byte)(255*Mathf.Clamp01(.5f-d*n*.45f));colors[x+y*n]=c;
            }
            tex.SetPixels32(colors);tex.Apply(false,true);
            return gearSprites[id]=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        }
        private void Tip(RectTransform rect,Func<string> text)=>hoverTips.Add((rect,text));
        private void BuildTooltip(){
            tooltip=Panel(play,"Hover details",0,0,330,56,new Color32(15,25,19,252));
            tooltipText=Text(tooltip,"",15,Paper,11,5,308,46);
            tooltipText.richText=false;
            tooltip.gameObject.SetActive(false);
        }
        private static string Describe(SupplyItem item)=>Item(item)+(item switch {
            SupplyItem.Bicycle=>" · Nhận 2 bao gạo cùng lúc ở kho; tự áp dụng khi nhận.",
            SupplyItem.Priority=>" · Người được chọn trong tầm 3 ô đi ít hơn 2 bước ở lượt sau.",
            SupplyItem.Sand=>" · Người đi qua ô này dừng nếu vẫn còn bước.",
            SupplyItem.Swap=>" · Đổi vị trí với người trong tầm 3 ô, giữ gạo đang chở.",
            SupplyItem.Plank=>" · Tự dùng để vượt bẫy cát hoặc đường lầy một lần.",
            SupplyItem.Pull=>" · Kéo người trong tầm 3 ô về phía bạn. Xem ô đáp trước khi dùng.",
            _=>""
        });
        private string TileDescription(int i)=>(session.View.MapId==0?Places[i]:$"Ô {i+1:D2}")+" · "+(i==SupplyMap.HomeNode?"Ô xuất phát. Cũng là kho nhận gạo.":session.View.Tile(i) switch{
            SupplyTile.Depot=>"Nhận gạo tại đây.",
            SupplyTile.Delivery=>"Giao gạo để tính điểm.",
            SupplyTile.Mud=>"Lượt sau đi ít hơn 2 bước.",
            SupplyTile.Rest=>"Xóa hiệu ứng đi chậm.",
            SupplyTile.Tools=>"Ô quà: dừng đúng ô để nhận một vật dụng.",
            SupplyTile.Hazard=>"Ô bom · Dừng đúng ô: mất 1 máu. Hết máu sẽ về ô xuất phát.",
            _=>"Ô đường đi."
        });
        private void UpdateTooltip(Camera camera){
            bool show=boardWorld?.Exploring!=true;
            inventoryGroup.alpha=show?1:0;
            inventoryGroup.blocksRaycasts=inventoryGroup.interactable=show;
            if(proofPointer.HasValue){UpdateTooltipAt(camera,proofPointer.Value);return;}
            if(Mouse.current==null){tooltip.gameObject.SetActive(false);return;}
            UpdateTooltipAt(camera,Mouse.current.position.ReadValue());
        }
        private void UpdateTooltipAt(Camera camera,Vector2 pointer){
            if(SettingsOpen||!play.gameObject.activeSelf||handoff.gameObject.activeSelf){
                tooltip.gameObject.SetActive(false);return;
            }
            tooltip.SetAsLastSibling();
            string detail=null;
            Camera eventCam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:camera;
            for(int j=hoverTips.Count-1;j>=0;j--){
                var entry=hoverTips[j];
                if(!entry.rect.gameObject.activeInHierarchy|| 
                    (!MayShowGear()&&entry.rect.IsChildOf(inventory)))continue;
                if(RectTransformUtility.RectangleContainsScreenPoint(entry.rect,pointer,eventCam)){
                    if(IsForkTipControl(entry.rect))continue;
                    detail=entry.text();break;
                }
            }
            if(detail==null&&hoverPawn>=0)detail=TargetDescription(hoverPawn);
            if(detail==null&&boardWorld!=null&&camera!=null&&!miniPanel.gameObject.activeSelf&&!folkPanel.gameObject.activeSelf){
                var v=session.View;
                int i=OverUi(pointer)?-1:boardWorld.TileUnder(pointer);
                int branch=MayShowGear()&&v.Phase==SupplyPhase.Fork?ForkBranchUnderPointer(v,pointer,i,eventCam):-1;
                if(branch>=0){
                    if(RouteInspectHeld)detail=BranchTooltip(branch);
                }else if(i>=0){
                    bool isForkExit=v.Phase==SupplyPhase.Fork&&System.Array.IndexOf(SupplyMap.Next[v.Players[v.Active].Node],i)>=0;
                    if(!isForkExit)detail=TileDescription(i)+((v.Traps&(1L<<i))!=0?" · Có bẫy cát.":"")+
                        (hoverCell==i?"\nBấm để đáp xuống.":"");
                }
            }
            if(string.IsNullOrEmpty(detail)||!RectTransformUtility.ScreenPointToLocalPointInRectangle(stage,pointer,eventCam,out var local)){
                tooltip.gameObject.SetActive(false);return;
            }
            float h=Mathf.Ceil(tooltipText.GetPreferredValues(detail,308,0).y)+14;
            tooltip.sizeDelta=new Vector2(330,h);
            tooltipText.rectTransform.sizeDelta=new Vector2(308,h-10);
            tooltipText.text=detail;
            float tx=Mathf.Clamp(local.x+Width*.5f+13,9,Width-339);
            float ty=Height*.5f-local.y+16;
            if(ty+h>Height-7)ty=Mathf.Max(7,Height*.5f-local.y-h-12);
            tooltip.anchoredPosition=new Vector2(tx,-ty);
            tooltip.gameObject.SetActive(true);
        }
        private void UpdateMinigame(){
            PaintFolkHud();
            if(!miniPanel.gameObject.activeInHierarchy)return;
            var now=session.MiniProgress;
            bool started=session.View.MiniStart>=0;
            miniMarker.anchoredPosition=new Vector2(Mathf.Clamp01(now)*(MeterWidth-5),4);
            miniIcon.sprite=GearSprite(started?11:18);
            if(miniMine&&started)miniLead.text=now<0?"Chuẩn bị…":"Bấm ✓ hoặc Space trong vùng vàng";
            miniButton.Button.interactable=miniMine&&(!started||now>=0);

        }
    }
}


