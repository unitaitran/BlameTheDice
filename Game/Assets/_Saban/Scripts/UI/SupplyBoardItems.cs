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
        private RectTransform chooseItemPanel,flightPanel,boxConfirm;
        private UiKit.Action itemAction,boxAction,acceptTarget,giftAction;
        private readonly UiKit.Action[] itemTargets=new UiKit.Action[SupplyMap.MaxPlayers];
        private int targetSeat=-1, targetKey=-1;
        private int boxKey=-1;
        private bool miniMine;

        private RectTransform tideBadge,marketStatus;
        private TMP_Text tideLabel;
        private Image tideIcon,cargoIcon;
        private readonly Image[] deliveredMark=new Image[3];
        private static readonly Color[] CrateColors={
            new Color32(160,226,143,255),new Color32(214,175,244,255),new Color32(255,176,119,255)
        };
        private static readonly string[] CrateNames={"Trà","Vải","Gốm"};
        private static string CrateSources(int kind)
        {
            var areas=new List<string>();
            for(int i=0;i<SupplyMap.CellCount;i++){
                if(SupplyRoomRules.CrateAt(i)!=(1<<kind))continue;
                string place=SupplyGeometry.District(SupplyRoomRules.BachDangMap,i);
                if(!areas.Contains(place))areas.Add(place);
            }
            return string.Join(", ",areas);
        }
        private bool ArchiveBoard=>SupplyRoomRules.IsArchiveMap(session.View.MapId)&&!session.View.MiniOnly;
        private bool MuseumBoard=>session.View.MapId==SupplyRoomRules.CuChiMap&&!session.View.MiniOnly;
        private static readonly string[] MuseumCards={"Lá mì","Giỏ đan","Đèn dầu"};
        private static readonly string[] MuseumThemes={"Vườn mì","Nghề thủ công","Đời sống"};
        private static readonly Color[] MuseumColors={
            new Color32(153,226,151,255),new Color32(255,199,112,255),new Color32(220,176,250,255)
        };
        private readonly TMP_Text[] lampTotals=new TMP_Text[SupplyRoomRules.BoardCapacity];
        private readonly Image[] lightSymbols=new Image[3],lightBars=new Image[3];
        private Image lampHeader;
        private RectTransform lightStrip;
        private static int ThemeIndex(int bit)=>bit==1?0:bit==2?1:2;
        private string DeskBenefit(int node){
            var v=session.View;
            int theme=SupplyRoomRules.DeskTheme(v.MapId,node);
            return (theme&v.SpotlightMask)!=0?"Nộp trọn bộ: +1 album và +1 dấu đèn.":"Nộp trọn bộ: +1 album.";
        }
        private string SpotlightTip(){
            int mask=session.View.SpotlightMask;
            string desks="";
            for(int i=0;i<3;i++)if((mask&(1<<i))!=0)desks+=(desks.Length==0?"":" và ")+MuseumThemes[i];
            return "Đang sáng: "+desks+".\nBàn nào cũng nhận đủ bộ. Bàn sáng tặng thêm một dấu đèn.";
        }
        private void BuildSpotlight(){
            lampHeader=UiKit.Icon(rank,GearSprite(35),Mint,160,11,19);
            lampHeader.gameObject.SetActive(false);
            Tip(lampHeader.rectTransform,()=>"Dấu đèn · Khi bằng số album, người có nhiều dấu đèn hơn xếp trên.");
            Tip(albumSymbol.rectTransform,()=>MuseumBoard?"Album · Mỗi bộ ba thẻ nộp được tính một album.":GoalTip());
            lightStrip=UiKit.Box("Current spotlight",tideBadge,39,0,109,32);
            for(int i=0;i<3;i++){
                lightSymbols[i]=UiKit.Icon(lightStrip,GearSprite(32+i),Paper,5+i*36,2,24);
                lightBars[i]=UiKit.Fill(UiKit.Box("Spotlight mark",lightStrip,7+i*36,27,20,2),null,MuseumColors[i]);
            }
            lightStrip.gameObject.SetActive(false);
        }
        private void SyncSpotlight(SupplyView v){
            bool museum=MuseumBoard;
            lampHeader.gameObject.SetActive(museum);
            guide.gameObject.SetActive(!museum);
            lightStrip.gameObject.SetActive(museum);
            tideLabel.gameObject.SetActive(!museum);
            if(!museum)return;
            tideIcon.sprite=GearSprite(35);
            tideIcon.color=Mint;
            for(int i=0;i<3;i++){
                bool on=(v.SpotlightMask&(1<<i))!=0;
                lightSymbols[i].color=on?MuseumColors[i]:(Color)new Color32(100,120,124,255);
                lightBars[i].enabled=on;
            }
        }
        private static readonly string[] ArchiveNames={"Ảnh","Ký họa","Bưu thiếp"};
        private static readonly Color[] ArchiveColors={
            new Color32(255,205,117,255),new Color32(130,226,232,255),new Color32(224,175,247,255)
        };
        private RectTransform archiveShelf;
        private Image albumSymbol;
        private readonly Image[] archiveSlots=new Image[3],archiveGlyphs=new Image[3],archiveChecks=new Image[3];
        private static string ArchiveLabel(int mask)=>mask==1?ArchiveNames[0]:mask==2?ArchiveNames[1]:mask==4?ArchiveNames[2]:"";
        private static string ArchiveWinners(SupplyView v)
        {
            var names=new List<string>();
            for(int seat=0;seat<v.Players.Length;seat++)if((v.ArchiveWinnerMask&(1<<seat))!=0)names.Add(v.Players[seat].Name);
            return names.Count>1?"Đồng hạng: "+string.Join(", ",names):"Thắng: "+string.Join("",names);
        }
        private void BuildArchiveShelf()
        {
            albumSymbol=UiKit.Icon(rank,GearSprite(31),Gold,119,11,19);
            albumSymbol.gameObject.SetActive(false);
            archiveShelf=Panel(boardLayer,"Private album",727,827,146,47,new Color32(18,35,38,244));
            for(int i=0;i<3;i++){
                int slot=i;
                var card=Panel(archiveShelf,ArchiveNames[i],5+i*46,4,44,39,Paper);
                archiveSlots[i]=card.GetComponent<Image>();
                archiveSlots[i].raycastTarget=true;
                archiveGlyphs[i]=UiKit.Icon(card,GearSprite(28+i),Paper,7,4,30);
                archiveChecks[i]=UiKit.Icon(card,UiKit.Check,Mint,30,25,13);
                Tip(card,()=>(MuseumBoard?MuseumCards[slot]+" · "+MuseumThemes[slot]:ArchiveNames[slot])+((OwnPawn().ArchiveKinds&(1<<slot))!=0?
                    " · Đã sưu tầm.":" · Còn thiếu. Dừng tại quầy có biểu tượng này."));
            }
            archiveShelf.gameObject.SetActive(false);
        }
        private bool MayShowArchive()=>ArchiveBoard&&MayShowGear()&&session.View.Phase!=SupplyPhase.Minigame&&session.View.Phase!=SupplyPhase.Flight;
        private void RefreshArchive(SupplyView v,SupplyPawn p,bool mine){
            bool visible=mine&&ArchiveBoard&&v.Phase!=SupplyPhase.Minigame&&v.Phase!=SupplyPhase.Flight;
            archiveShelf.gameObject.SetActive(visible&&MayShowArchive());
            var palette=MuseumBoard?MuseumColors:ArchiveColors;
            for(int i=0;i<3;i++){
                bool have=visible&&(p.ArchiveKinds&(1<<i))!=0;
                archiveGlyphs[i].sprite=GearSprite((MuseumBoard?32:28)+i);
                archiveSlots[i].color=have?Color.Lerp(Ink,palette[i],.17f):(Color)new Color32(39,52,55,255);
                archiveGlyphs[i].color=have?palette[i]:(Color)new Color32(129,148,148,255);
                archiveChecks[i].enabled=have;
            }
        }
        private string WeatherTip(){
            if(MuseumBoard)return SpotlightTip();
            if(!ArchiveBoard)return TideTip();
            int current=session.View.Round;
            string conditions=SupplyRoomRules.RainRound(current)?
                "Mưa: đóng hai lối tắt thấp. Đường vòng vẫn mở.":"Trời khô: đi được cả hai lối tắt thấp.";
            return conditions+"\nVòng sau: "+(current>=session.View.RoundLimit?"kết thúc trận.":SupplyRoomRules.RainRound(current+1)?"mưa.":"trời khô.");
        }
        private string ArchiveDescription(int i){
            string place=PlaceAt(i);
            int archive=SupplyRoomRules.ArchiveAt(session.View.MapId,i);
            if(MuseumBoard){
                if(archive!=0)return place+" · "+MuseumCards[ThemeIndex(archive)]+". Dừng đúng ô để nhận thẻ còn thiếu.";
                int desk=SupplyRoomRules.DeskTheme(session.View.MapId,i);
                if(desk!=0)return "Bàn "+MuseumThemes[ThemeIndex(desk)]+" · "+DeskBenefit(i);
                return place+" · Đường đi.";
            }
            string path=(i==12||i==34)?(SupplyRoomRules.RainRound(session.View.Round)?"\nMưa: lối tắt đóng.":"\nLối tắt mở."):"";
            if(archive!=0)return place+" · "+ArchiveLabel(archive)+(path==""?". Dừng đúng ô để nhận thẻ còn thiếu.":path);
            if(session.View.Tile(i)==SupplyTile.Delivery)return place+" · Nộp đủ ba thẻ để trưng bày một album."+path;
            return place+(path==""?" · Đường đi.":path);
        }
        private bool RiverBoard=>session.View.MapId==SupplyRoomRules.BachDangMap&&!session.View.MiniOnly;
        private static int[] RouteOptions(SupplyView v)=>SupplyRoomRules.Next(v.MapId,v.Players[v.Active].Node,v.Round);
        private static string CrateList(int mask)
        {
            string result="";
            for(int k=0;k<CrateNames.Length;k++)
                if((mask&(1<<k))!=0)result+=(result.Length==0?"":", ")+CrateNames[k];
            return result;
        }
        private string CargoTip()
        {
            var p=OwnPawn();
            if(!RiverBoard)return $"Đang chở {p.Cargo} bao gạo. Mang tới trạm để giao.";
            return p.CargoKinds==0?"Chưa chở hàng. Dừng ở kho để lấy kiện.":
                "Đang chở: "+CrateList(p.CargoKinds)+". Tìm điểm gửi về chợ.";
        }
        private string PlaceAt(int node)
        {
            if(ArchiveBoard)return SupplyGeometry.District(session.View.MapId,node);
            if(!RiverBoard)return Places[node];
            return node switch{
                0=>"Bến xuất phát",15=>"Đầu cầu",13 or 18=>"Bến đò",33 or 46=>"Bãi cạn",
                _=>SupplyGeometry.District(session.View.MapId,node)
            };
        }
        private string TideTip()=>SupplyRoomRules.TideHigh(session.View.Round)?
            "Triều cao: đi đò, bãi cạn đóng.\nVòng sau nước rút, đi qua bãi cạn.":
            "Triều thấp: qua bãi cạn, đò nghỉ.\nVòng sau nước lên, có thể đi đò.";
        private string GoalTip()
        {
            var v=session.View;
            if(v.MiniOnly)return "Cộng điểm sau mỗi minigame.";
            if(MuseumBoard)return "Gom lá mì, giỏ đan và đèn dầu. Nộp trọn bộ ở bất kỳ bàn nào.\nSo số album, rồi dấu đèn, rồi số thẻ còn lại.";
            if(ArchiveBoard)return "Dừng ở quầy để lấy ảnh, ký họa và bưu thiếp. Nộp đủ bộ tại bàn trưng bày.\nNhiều album nhất thắng. Nếu hòa, so số thẻ còn lại.";
            if(!RiverBoard)return $"Đã giao {v.Delivered}/{v.Goal} bao gạo.";
            return "Cùng đưa 3 loại hàng đến chợ. Mỗi loại chỉ tính một lần.\n"+
                (v.DeliveredKinds==7?"Đã giao đủ!":"Còn thiếu: "+CrateList(7&~v.DeliveredKinds)+".");
        }
        private void BuildRiverHud()
        {
            tideBadge=Panel(boardLayer,"Current tide",1294,18,151,32,new Color32(10,34,43,241));
            tideBadge.GetComponent<Image>().raycastTarget=true;
            tideIcon=UiKit.Icon(tideBadge,GearSprite(23),Paper,9,3,26);
            tideLabel=Text(tideBadge,"",15,Paper,36,0,108,32,true,TextAlignmentOptions.Center);
            Tip(tideBadge,WeatherTip);
            tideBadge.gameObject.SetActive(false);
            marketStatus=UiKit.Box("Public market goals",rank,8,0,186,29);
            for(int i=0;i<3;i++){
                int kind=i;
                var chip=Panel(marketStatus,CrateNames[i],i*63,0,60,27,new Color32(24,46,46,248));
                deliveredMark[i]=UiKit.Icon(chip,UiKit.Ring,CrateColors[i],4,6,15);
                Text(chip,CrateNames[i],13,CrateColors[i],20,0,38,27,true,TextAlignmentOptions.Center);
                Tip(chip,()=>CrateNames[kind]+((session.View.DeliveredKinds&(1<<kind))!=0?
                    " · Đã giao.":" · Lấy tại "+CrateSources(kind)+". Tới điểm gửi về chợ."));
            }
            marketStatus.gameObject.SetActive(false);
        }
        private void ShowRiverHud(SupplyView v,float rowBar)
        {
            bool show=RiverBoard&&v.Phase!=SupplyPhase.Minigame;
            bool archive=ArchiveBoard&&v.Phase!=SupplyPhase.Minigame;
            albumSymbol.gameObject.SetActive(ArchiveBoard);
            tideBadge.gameObject.SetActive((show||archive)&&v.Phase!=SupplyPhase.Finished);
            SyncSpotlight(v);
            if(archive&&!MuseumBoard){
                bool rain=SupplyRoomRules.RainRound(v.Round);
                tideLabel.text=rain?"Trời mưa":"Trời khô";
                tideIcon.sprite=GearSprite(rain?27:26);
                tideIcon.color=tideLabel.color=rain?new Color32(147,224,248,255):new Color32(255,209,130,255);
            }
            marketStatus.gameObject.SetActive(show);
            rank.sizeDelta=new Vector2(202,rowBar+(show?33:2));
            if(!show)return;
            bool high=SupplyRoomRules.TideHigh(v.Round);
            tideLabel.text=high?"Triều cao":"Triều thấp";
            tideIcon.sprite=GearSprite(high?23:24);
            tideIcon.color=tideLabel.color=high?new Color32(132,230,241,255):new Color32(247,203,132,255);
            marketStatus.anchoredPosition=new Vector2(8,-rowBar);
            for(int i=0;i<3;i++){
                bool done=(v.DeliveredKinds&(1<<i))!=0;
                deliveredMark[i].sprite=done?UiKit.Check:UiKit.Ring;
                deliveredMark[i].color=done?CrateColors[i]:(Color)new Color32(161,183,178,255);
            }
        }

        private RectTransform inventory,healthBar;
        private readonly Image[] healthSegments=new Image[SupplyMap.MaxHealth];
        private UiKit.Action cargoSlot,offerSlot;
        private Image equippedIcon,giftIcon,offerIcon;
        private TMP_Text cargoCount,giftCount;
        private bool itemCanUse,gearCommitting;
        private CanvasGroup inventoryGroup;
        private void BuildItemsUI(RectTransform dock){
            BuildRiverHud();
            BuildArchiveShelf();
            BuildSpotlight();
            inventory=Panel(boardLayer,"Private inventory",687,827,226,47,new Color32(20,31,24,231));
            inventoryGroup=inventory.gameObject.AddComponent<CanvasGroup>();
            for(int i=0;i<5;i++){
                var empty=Panel(inventory,"Empty slot "+(i+1),5+i*44,4,40,39,new Color32(62,71,61,162));
                var inset=UiKit.Box("Slot inset",empty,2,2,36,35);
                UiKit.Fill(inset,UiKit.RoundedSmall,new Color32(32,46,34,239));
            }
            healthBar=Panel(boardLayer,"Private health bar",1454,97,127,22,new Color32(20,31,24,240));
            const float horizontalInset=6,gap=2;
            float segmentWidth=(127-horizontalInset*2-gap*(healthSegments.Length-1))/healthSegments.Length;
            for(int i=0;i<healthSegments.Length;i++){
                var segment=UiKit.Box("Health segment "+(i+1),healthBar,horizontalInset+i*(segmentWidth+gap),6,segmentWidth,10);
                healthSegments[i]=UiKit.Fill(segment,null,new Color32(237,126,107,255));
            }
            Tip(healthBar,()=>$"Máu: {OwnPawn().Health}/{SupplyMap.MaxHealth}."+(RiverBoard?"":" Dừng đúng ô bom: mất 1 máu. Hết máu: về ô xuất phát."));
            healthBar.gameObject.SetActive(false);
            cargoSlot=Slot(inventory,"Hàng đang chở",5,()=>FlashGear(9));
            cargoIcon=Icon(cargoSlot,9);
            cargoIcon.color=Paper;
            cargoCount=Text(cargoSlot.Rect,"",11,Paper,23,23,15,14,true,TextAlignmentOptions.Center);
            Tip(cargoSlot.Rect,CargoTip);
            itemAction=Slot(inventory,"Vật dụng",49,StartItemAction);
            equippedIcon=Icon(itemAction,0);
            Tip(itemAction.Rect,()=>Describe(OwnPawn().Item)+(itemCanUse?"\nBấm để dùng.":""));
            boxAction=Slot(inventory,"Hộp đen",93,SelectBox);
            Icon(boxAction,8);
            Tip(boxAction.Rect,()=>"Hộp đen · 2/3 bay tới ô bất kỳ. 1/3 về ô đầu và mất hàng đang chở."+
                (session.View.Phase==SupplyPhase.Action?"\nBấm để mở.":""));
            giftAction=Slot(inventory,"Quà chờ",137,()=>ReceiveGear(false));
            giftIcon=Icon(giftAction,7);
            giftCount=Text(giftAction.Rect,"",11,Paper,23,23,15,14,true,TextAlignmentOptions.Center);
            Tip(giftAction.Rect,()=> $"Quà chờ ({OwnPawn().Gifts.Length}) · "+Describe(OwnPawn().Gifts[0])+"\nBấm sau khi dừng để đổi món đang giữ.");
            offerSlot=Slot(inventory,"Đồ nhặt được",181,()=>ReceiveGear(true));
            offerIcon=Icon(offerSlot,7);
            Tip(offerSlot.Rect,()=>"Đồ vừa nhặt · "+Describe(OwnPawn().Offer)+"\nBấm để thay món đang giữ.");

            chooseItemPanel=Panel(boardLayer,"Private target commands",755,695,90,43,new Color32(20,31,24,234));
            acceptTarget=Slot(chooseItemPanel,"Dùng",4,ConfirmTarget);
            Icon(acceptTarget,11);Tip(acceptTarget.Rect,()=>targetSeat>=0?TargetDescription(targetSeat):"Bấm vào nhân vật được đánh dấu trên bàn.");
            cancelAim=Slot(chooseItemPanel,"Hủy",46,CancelAim);
            Icon(cancelAim,12);Tip(cancelAim.Rect,()=>"Hủy chọn · Esc hoặc chuột phải.");
            chooseItemPanel.gameObject.SetActive(false);

            boxConfirm=Panel(boardLayer,"Black box confirmation",755,695,90,43,new Color32(20,31,24,244));
            boxOpen=Slot(boxConfirm,"Mở hộp đen",4,()=>{boxKey=-1;CommitGear(8,SupplyMove.OpenBox);Refresh();});
            Icon(boxOpen,11);Tip(boxOpen.Rect,()=>"Mở hộp · 2/3 được bay, 1/3 về ô đầu và mất hàng đang chở.");
            boxCancel=Slot(boxConfirm,"Hủy",46,CancelAim);
            Icon(boxCancel,12);Tip(boxCancel.Rect,()=>"Hủy mở hộp đen.");
            boxConfirm.gameObject.SetActive(false);

            flightPanel=Panel(boardLayer,"Flight map command",775,819,50,48,new Color32(24,34,26,237));
            flightIcon=Slot(flightPanel,"Chọn ô đáp trên bản đồ",5,()=>boardWorld?.ResetFlightView());
            Icon(flightIcon,17);Tip(flightIcon.Rect,()=>"Chọn ô đáp trực tiếp trên bản đồ. Bấm biểu tượng để đưa camera về toàn bàn.");
            flightPanel.gameObject.SetActive(false);


        }

        private int TurnKey()=>session.View.Round*SupplyMap.MaxPlayers+session.View.Active;
        private SupplyPawn OwnPawn()=>session.View.Players[session.View.Active];
        private bool MayShowGear()=>!SettingsOpen&&!session.View.MiniOnly&&session.LocalTurn&&!handoff.gameObject.activeSelf&&boardWorld?.Exploring!=true;
        private void FlashGear(int icon,bool usingGear=false){if(MayShowGear())boardWorld?.FlashGear(session.View.Active,icon,usingGear);}
        private void CommitGear(int icon,SupplyMove move,int arg=0){
            if(gearCommitting||!MayShowGear())return;
            FlashGear(icon,true);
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
            if(SettingsOpen)return;
            var v=session.MiniPerspective;
            if(v.ParallelMini){
                if(v.FolkKind==SupplyFolkKind.JumpRope||v.FolkKind==SupplyFolkKind.ThrowCon)ChooseFolk(0);
                return;
            }
            if(!miniMine)return;
            if(v.MiniStart<0)TakeMove(SupplyMove.MiniReady);
            else if(v.RuntimeFolk){
                int input=SupplyFolkWidgets.DefaultArg(v.FolkKind,v.MiniStep);
                if(input>=0)ChooseFolk(input);
            }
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
            primaryIcon.sprite=GearSprite(ArchiveBoard?31:giving?15:14);
            boxConfirm.gameObject.SetActive(opening);
            RefreshArchive(v,p,mine);
            bool showGear=mine&&!ArchiveBoard&&v.Phase!=SupplyPhase.Minigame&&v.Phase!=SupplyPhase.Flight;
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
                cargoIcon.sprite=GearSprite(RiverBoard?25:9);
                cargoIcon.color=RiverBoard?(p.CargoKinds switch{1=>CrateColors[0],2=>CrateColors[1],4=>CrateColors[2],_=>Paper}):Paper;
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
            bool choice=action&&!ArchiveBoard&&(taking||giving||hasOffer||hasItem||p.HasBox||hasGift||IsRewardTurn());
            pass.Root.SetActive(choice);
            if(action&&!choice)hint=ArchiveBoard&&giving?"Nộp trọn bộ tại bàn trưng bày.":PlaceAt(p.Node)+" · Tự kết thúc lượt.";

            flightPanel.gameObject.SetActive(mine&&v.Phase==SupplyPhase.Flight);
            folkPanel.gameObject.SetActive(v.Phase==SupplyPhase.Minigame&&v.RuntimeFolk&&!handoff.gameObject.activeSelf);
            miniMine=mine&&v.Phase==SupplyPhase.Minigame;
            if(v.Phase==SupplyPhase.Flight&&!mine)hint=p.Name+" đang chọn ô đáp.";
        }

        private readonly List<(RectTransform rect,Func<string> text)> hoverTips=new();
        private readonly Sprite[] gearSprites=new Sprite[36];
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
                case 23:
                case 24:{
                    // Two wave crests and a direction arrow; readable without colour.
                    for(int row=0;row<2;row++){
                        float y=-.26f-row*.38f;
                        Line(-.8f,y,-.53f,y+.12f);Line(-.53f,y+.12f,0,y-.04f);
                        Line(0,y-.04f,.53f,y+.12f);Line(.53f,y+.12f,.8f,y);
                    }
                    float tip=id==23?.84f:.09f, sign=id==23?1:-1;
                    Line(0,.09f,0,.84f,.08f);
                    Line(-.31f,tip-.29f*sign,0,tip,.08f);Line(0,tip,.31f,tip-.29f*sign,.08f);
                    break;
                }
                case 26: // Sun
                    Ring(0,0,.37f,.077f);
                    for(int j=0;j<8;j++){
                        float xDir=Mathf.Cos(j*Mathf.PI*.25f),yDir=Mathf.Sin(j*Mathf.PI*.25f);
                        Line(xDir*.60f,yDir*.60f,xDir*.83f,yDir*.83f,.072f);
                    }
                    break;
                case 27: // Rain cloud
                    Line(-.62f,.02f,.61f,.02f);Line(.61f,.02f,.76f,.24f);
                    Line(.76f,.24f,.68f,.45f);Line(.68f,.45f,.38f,.49f);
                    Line(.38f,.49f,.21f,.72f);Line(.21f,.72f,-.11f,.75f);
                    Line(-.11f,.75f,-.31f,.48f);Line(-.31f,.48f,-.60f,.45f);
                    Line(-.60f,.45f,-.77f,.25f);Line(-.77f,.25f,-.62f,.02f);
                    for(int j=-1;j<=1;j++)Line(j*.45f+.10f,-.24f,j*.45f-.1f,-.66f,.077f);
                    break;
                case 28: // Photograph
                    Quad(-.74f,-.58f,1.48f,1.16f);
                    Ring(.37f,.28f,.09f,.06f);
                    Line(-.68f,-.31f,-.28f,.15f);Line(-.28f,.15f,.03f,-.14f);
                    Line(.03f,-.14f,.28f,.01f);Line(.28f,.01f,.69f,-.34f);break;
                case 29: // Sketch
                    Line(-.68f,-.62f,-.55f,-.15f);Line(-.55f,-.15f,.39f,.78f);
                    Line(.39f,.78f,.71f,.46f);Line(.71f,.46f,-.21f,-.49f);
                    Line(-.21f,-.49f,-.68f,-.62f);Line(.17f,.55f,.49f,.23f);
                    Line(-.12f,-.68f,.69f,-.68f);break;
                case 30: // Stamped postcard
                    Quad(-.79f,-.54f,1.58f,1.08f);Line(.03f,-.34f,.03f,.34f);
                    Quad(.30f,.06f,.27f,.27f);Line(-.56f,.20f,-.22f,.20f);
                    Line(-.56f,-.09f,-.28f,-.09f);Line(.24f,-.28f,.59f,-.28f);break;
                case 32: // Cassava leaf, five narrow lobes
                    Line(0,-.73f,0,.72f,.07f);
                    for(int dir=-1;dir<=1;dir+=2){
                        Line(0,-.16f,.51f*dir,.56f,.078f);
                        Line(0,-.16f,.78f*dir,.07f,.078f);
                        Line(0,-.16f,.48f*dir,-.48f,.07f);
                        Line(0,.28f,.08f*dir,.13f,.072f);
                        Line(.22f*dir,.12f,.36f*dir,.22f,.09f);
                    }
                    break;
                case 33: // Woven basket
                    Line(-.75f,.14f,.75f,.14f,.085f);Line(-.52f,-.59f,.52f,-.59f);
                    Line(-.75f,.14f,-.52f,-.59f);Line(.75f,.14f,.52f,-.59f);
                    Line(-.54f,.14f,-.37f,.52f);Line(-.37f,.52f,0,.70f);
                    Line(0,.70f,.37f,.52f);Line(.37f,.52f,.54f,.14f);
                    Line(-.6f,-.22f,.6f,-.22f,.055f);Line(-.24f,.08f,-.17f,-.56f,.05f);
                    Line(.24f,.08f,.17f,-.56f,.05f);break;
                case 34: // Oil lamp
                    Line(-.50f,-.68f,.50f,-.68f,.09f);
                    Line(-.43f,-.64f,-.28f,-.34f);Line(.43f,-.64f,.28f,-.34f);
                    Line(-.51f,-.33f,.51f,-.33f);Line(-.32f,.66f,.32f,.66f);
                    for(int dir=-1;dir<=1;dir+=2){
                        Line(.24f*dir,.64f,.31f*dir,.27f);
                        Line(.31f*dir,.27f,.45f*dir,-.02f);Line(.45f*dir,-.02f,.31f*dir,-.33f);
                    }
                    Line(-.04f,-.11f,.04f,.15f,.105f);break;
                case 35: // Four-point light mark, distinct from the oil-lamp card
                    for(int q=0;q<4;q++){
                        float a=q*.5f*Mathf.PI,b=a+Mathf.PI*.25f;
                        float cx=Mathf.Cos(a)*.81f,cy=Mathf.Sin(a)*.81f;
                        Line(cx,cy,Mathf.Cos(b)*.29f,Mathf.Sin(b)*.29f,.086f);
                        Line(cx,cy,Mathf.Sin(b)*.29f,-Mathf.Cos(b)*.29f,.086f);
                    }
                    Ring(0,0,.055f,.08f);break;
                case 31: // Open album
                    for(int sign=-1;sign<=1;sign+=2){
                        Line(0,-.62f,.39f*sign,-.48f);Line(.39f*sign,-.48f,.77f*sign,-.48f);
                        Line(.77f*sign,-.48f,.77f*sign,.57f);Line(.77f*sign,.57f,.38f*sign,.57f);
                        Line(.38f*sign,.57f,0,.42f);Line(.23f*sign,.19f,.55f*sign,.28f,.048f);
                    }
                    Line(0,.42f,0,-.62f);break;
                case 25:
                    Quad(-.71f,-.62f,1.42f,1.24f);Line(-.65f,.56f,.65f,-.56f);
                    Line(-.65f,-.56f,.65f,.56f);break;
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
        private string Describe(SupplyItem item)=>Item(item)+(item switch {
            SupplyItem.Bicycle=>RiverBoard?" · Chở 2 loại hàng khác nhau; mỗi kho nhận 1 kiện.":" · Nhận 2 bao gạo cùng lúc ở kho; tự áp dụng khi nhận.",
            SupplyItem.Priority=>" · Người được chọn trong tầm 3 ô đi ít hơn 2 bước ở lượt sau.",
            SupplyItem.Sand=>" · Người đi qua ô này dừng nếu vẫn còn bước.",
            SupplyItem.Swap=>" · Đổi vị trí với người trong tầm 3 ô, giữ hàng đang chở.",
            SupplyItem.Plank=>" · Tự dùng để vượt bẫy cát hoặc đường lầy một lần.",
            SupplyItem.Pull=>" · Kéo người trong tầm 3 ô về phía bạn. Xem ô đáp trước khi dùng.",
            _=>""
        });
        private string TileDescription(int i)
        {
            var v=session.View;
            if(ArchiveBoard)return ArchiveDescription(i);
            if(RiverBoard){
                int kind=SupplyRoomRules.CrateAt(i);
                string gate="";
                if(i==13||i==33)gate=SupplyRoomRules.Next(v.MapId,i,v.Round).Length>1?" · Đang mở":" · Vòng sau mở";
                if(kind!=0)return PlaceAt(i)+gate+" · "+CrateList(kind)+
                    ((v.DeliveredKinds&kind)!=0?" đã giao.":" · Dừng tại đây để nhận kiện.");
                if(v.Tile(i)==SupplyTile.Delivery)return PlaceAt(i)+" · Điểm gửi về chợ.";
                if(i==SupplyMap.HomeNode)return "Bến xuất phát · Qua cầu sang đê cao hoặc theo bến lấy trà.";
                if(gate!="")return PlaceAt(i)+gate+".";
            }
            string name=RiverBoard?PlaceAt(i):v.MapId==0?Places[i]:$"Ô {i+1:D2}";
            return name+" · "+(i==SupplyMap.HomeNode?"Ô xuất phát. Cũng là kho nhận gạo.":v.Tile(i) switch{
                SupplyTile.Depot=>"Nhận gạo tại đây.",
                SupplyTile.Delivery=>"Giao gạo để tính điểm.",
                SupplyTile.Mud=>"Lượt sau đi ít hơn 2 bước.",
                SupplyTile.Rest=>"Xóa hiệu ứng đi chậm.",
                SupplyTile.Tools=>"Ô quà: dừng đúng ô để nhận một vật dụng.",
                SupplyTile.Hazard=>"Ô bom · Dừng đúng ô: mất 1 máu. Hết máu sẽ về ô xuất phát.",
                _=>"Ô đường đi."
            });
        }
        private void UpdateTooltip(Camera camera){
            bool show=boardWorld?.Exploring!=true;
            if(ArchiveBoard)archiveShelf.gameObject.SetActive(MayShowArchive());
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
            if(detail==null&&boardWorld!=null&&camera!=null&&!folkPanel.gameObject.activeSelf){
                var v=session.View;
                int i=OverUi(pointer)?-1:boardWorld.TileUnder(pointer);
                int branch=MayShowGear()&&v.Phase==SupplyPhase.Fork?ForkBranchUnderPointer(v,pointer,i,eventCam):-1;
                if(branch>=0){
                    if(RouteInspectHeld)detail=BranchTooltip(branch);
                }else if(i>=0){
                    bool isForkExit=v.Phase==SupplyPhase.Fork&&System.Array.IndexOf(RouteOptions(v),i)>=0;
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

    }
}


