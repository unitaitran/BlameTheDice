using System.Collections.Generic;
using Saban.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private void SetupSpace(){
            boardSpace=new InputAction("Board Space",InputActionType.Button,"<Keyboard>/space");
            boardSpace.performed+=SpacePressed;
            boardSpace.Enable();
        }
        private void SpacePressed(InputAction.CallbackContext _)=>TryBoardSpace();
        private void TryBoardSpace(){
            if(!play.gameObject.activeSelf||SettingsOpen||handoff.gameObject.activeSelf)return;
            if(TryFolkWaitingReady())return;
            if(session.View.Phase==SupplyPhase.Minigame)PlayMiniButton();
            else if(session.View.Phase==SupplyPhase.Roll)TakeMove(SupplyMove.Roll);
        }
        private string BranchTooltip(int node,string tail=""){
            var v=session.View;
            if(v.Phase!=SupplyPhase.Fork)return "";
            var trace=SupplyGeometry.BranchTrace(v.MapId,v.Round,v.Players[v.Active].Node,node,v.Left,out bool nextChoice);
            if(trace.Length==0)return "";
            int last=trace[trace.Length-1];
            string option=nextChoice?$"Tới ngã rẽ sau {trace.Length} bước":$"Dừng: {TileDescription(last)}";
            string heading=RiverBoard||ArchiveBoard?PlaceAt(node):$"{SupplyGeometry.District(v.MapId,node)} · {Places[node]}";
            return heading+"\n"+option+tail;
        }

        private InputAction boardSpace;
        private RectTransform targetPins;
        private UiKit.Action worldAction,cancelAim,flightIcon,boxOpen,boxCancel;
        private Image worldActionImage,primaryIcon;
        private readonly Image[] pawnPinImages=new Image[SupplyMap.MaxPlayers];
        private GraphicRaycaster worldInputRaycaster;
        private PointerEventData worldPointer;
        private readonly List<RaycastResult> worldPointerHits=new();
        private readonly Vector2[] placed=new Vector2[SupplyMap.MaxPlayers];
        private int aimMask,hoverPawn=-1,hoverCell=-1,hoverBranch=-1;

        private void BuildMapControls(){
            worldInputRaycaster=canvas.GetComponent<GraphicRaycaster>();
            targetPins=UiKit.Box("Direct map controls",map,0,0,Width,Height);
            worldAction=MapPin(targetPins,"Tương tác tại ô",14,OnWorldAction,out worldActionImage,36);
            Tip(worldAction.Rect,()=>session.View.Phase==SupplyPhase.Roll?"Gieo xúc xắc":IsRewardTurn()?
                (OwnPawn().Offer!=SupplyItem.None?"Bấm để nhận đồ mới":"Ô quà · Đồ đã vào túi") :ActionDescription());
            for(int i=0;i<itemTargets.Length;i++){
                int seat=i;
                var pin=MapPin(targetPins,"Chọn nhân vật "+(i+1),16,()=>SelectPawn(seat),out pawnPinImages[i],27);
                itemTargets[i]=pin;
                Tip(pin.Rect,()=>TargetDescription(seat));
            }
        }
        private UiKit.Action MapPin(Transform parent,string label,int icon,UnityEngine.Events.UnityAction click,out Image picture,int w=32){
            var pin=Button(parent,"",0,0,w,w,click,false,12);
            pin.Root.name=label;
            var colors=pin.Button.colors;
            colors.normalColor=new Color32(25,45,34,245);colors.highlightedColor=new Color32(83,107,64,255);
            colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color32(60,76,50,255);
            pin.Button.colors=colors;
            picture=UiKit.Icon(pin.Rect,GearSprite(icon),Paper,4,4,w-8);
            pin.Root.SetActive(false);
            return pin;
        }
        private bool IsRewardTurn()=>session.LocalTurn&&session.View.Phase==SupplyPhase.Action&&
            !session.View.ForcedStop&&session.View.Tile(OwnPawn().Node)==SupplyTile.Tools;
        private void OnWorldAction(){
            if(!MayShowGear())return;
            if(session.View.Phase==SupplyPhase.Roll){TakeMove(SupplyMove.Roll);return;}
            if(IsRewardTurn()){
                if(OwnPawn().Offer!=SupplyItem.None)ReceiveGear(true);
                else if(OwnPawn().Item!=SupplyItem.None)FlashGear((int)OwnPawn().Item);
                return;
            }
            DoPrimary();
        }
        private string ActionDescription(){
            if(!session.LocalTurn)return "";
            var p=OwnPawn();
            if(MuseumBoard)return DeskBenefit(p.Node);
            if(ArchiveBoard)return "Nộp trọn bộ tại bàn trưng bày · +1 album";
            if(RiverBoard)return session.View.Tile(p.Node)==SupplyTile.Delivery?
                "Gửi về chợ: "+CrateList(p.CargoKinds&~session.View.DeliveredKinds):
                "Nhận kiện: "+CrateList(SupplyRoomRules.CrateAt(p.Node));
            return session.View.Tile(p.Node)==SupplyTile.Delivery?$"Giao {p.Cargo} bao gạo":p.Item==SupplyItem.Bicycle?"Nhận 2 bao gạo bằng xe đạp thồ":"Nhận 1 bao gạo";
        }
        private string TargetDescription(int seat){
            var v=session.View;
            if(aimMask==0||(aimMask&(1<<seat))==0||seat>=v.Players.Length)return "";
            int landing=session.PullSpot(seat);
            return Item(OwnPawn().Item)+" · "+v.Players[seat].Name+
                (landing>=0?" → "+PlaceAt(landing):"")+
                (targetSeat==seat?"\nBấm lại để dùng.":"\nBấm để chọn.");
        }
        private void SelectPawn(int seat){
            if(gearCommitting||!MayShowGear()||targetKey!=TurnKey()||!session.CanUseOn(seat))return;
            if(targetSeat==seat){ConfirmTarget();return;}
            targetSeat=seat;
            FlashGear((int)OwnPawn().Item);
            Refresh();
        }
        private void CancelAim(){
            if(targetKey<0&&boxKey<0)return;
            targetKey=-1;targetSeat=-1;boxKey=-1;hoverPawn=-1;
            Refresh();
        }
        private bool MapPoint(Camera camera,Vector3 position,out Vector2 point){
            Vector3 v=camera.WorldToScreenPoint(position);
            Camera eventCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:camera;
            if(v.z<=0||!RectTransformUtility.ScreenPointToLocalPointInRectangle(stage,v,eventCamera,out var local)){
                point=Vector2.zero;return false;
            }
            point=new Vector2(local.x+Width*.5f,Height*.5f-local.y);
            return point.x>38&&point.x<Width-34&&point.y>18&&point.y<Height-106;
        }
        private void PositionMapControls(Camera camera){
            bool controls=MayShowGear();
            if(aimMask!=0&&controls){
                int count=0;
                for(int i=0;i<itemTargets.Length;i++){
                    var pin=itemTargets[i];
                    bool valid=(aimMask&(1<<i))!=0;
                    if(valid&&MapPoint(camera,boardWorld.PawnPoint(i,1.85f),out var at)){
                        for(int j=0;j<count;j++)if((placed[j]-at).sqrMagnitude<29*29)at.x=placed[j].x+29;
                        at.x=Mathf.Min(at.x,Width-35);
                        placed[count++]=at;
                        pin.Rect.anchoredPosition=new Vector2(at.x-13.5f,-at.y+15);
                        pin.Root.SetActive(true);
                        pawnPinImages[i].sprite=GearSprite(targetSeat==i?11:16);
                        pawnPinImages[i].color=targetSeat==i?new Color32(151,255,203,255):Teams[i];
                    }else pin.Root.SetActive(false);
                }
            }else foreach(var pin in itemTargets)pin.Root.SetActive(false);
            bool rollHere=session.View.Phase==SupplyPhase.Roll;
            bool rewardHere=IsRewardTurn();
            bool pointingAction=controls&&!session.ShowingRoll&&aimMask==0&&boxKey<0&&(rollHere||rewardHere||
                (primary.Root.activeSelf&&session.View.Phase==SupplyPhase.Action));
            if(pointingAction&&MapPoint(camera,boardWorld.PawnPoint(session.View.Active,1.75f),out var actionAt)){
                // Align the clickable action above the hat, or beside it near the top edge.
                if(MapPoint(camera,boardWorld.PawnPoint(session.View.Active,2.75f),out var crown)&&crown.y>58)
                    actionAt=new Vector2(crown.x,crown.y-26);
                else actionAt.x+=actionAt.x>Width*.5f?-72:72;
                worldAction.Root.SetActive(true);
                worldAction.Rect.anchoredPosition=new Vector2(actionAt.x-18,-actionAt.y+18);
                worldActionImage.sprite=rollHere?GearSprite(10):rewardHere?GearSprite(21):primaryIcon.sprite;
            }else worldAction.Root.SetActive(false);
            for(int i=0;i<mapActions.Length;i++){
                var a=mapActions[i];
                if(!a.Root.activeSelf)continue;
                Vector2 at=default;
                bool on=controls&&MapPoint(camera,boardWorld.Marker(i)+Vector3.up*.45f,out at);
                if(on){
                    // Keep a destination clickable even when another pawn occupies it.
                    var v=session.View;
                    bool slide=false;
                    for(int seat=0;seat<v.Players.Length;seat++){
                        if(seat==v.Active||v.Players[seat].Node!=i)continue;
                        if(MapPoint(camera,boardWorld.PawnPoint(seat,2.75f),out var head)&&head.y>58)
                            at.y=Mathf.Min(at.y,head.y-22);
                        else slide=true;
                    }
                    if(slide)at.x+=at.x>Width*.5f?-72:72;
                }
                a.Rect.localScale=on?Vector3.one:Vector3.zero;
                if(on)a.Rect.anchoredPosition=new Vector2(at.x-16,-at.y+17);
            }
        }
        private bool OverUi(Vector2 pointer){
            if(EventSystem.current==null)return false;
            if(worldPointer==null)worldPointer=new PointerEventData(EventSystem.current);
            worldPointer.position=pointer;
            worldPointerHits.Clear();
            worldInputRaycaster.Raycast(worldPointer,worldPointerHits);
            if(worldPointerHits.Count>0)return true;
            Camera eventCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:Camera.main;
            return RectTransformUtility.RectangleContainsScreenPoint(rank,pointer,eventCamera)||
                (compactDock.gameObject.activeSelf&&RectTransformUtility.RectangleContainsScreenPoint(compactDock,pointer,eventCamera))||
                (inventory.gameObject.activeSelf&&inventoryGroup.alpha>0&&RectTransformUtility.RectangleContainsScreenPoint(inventory,pointer,eventCamera))||
                (chooseItemPanel.gameObject.activeSelf&&RectTransformUtility.RectangleContainsScreenPoint(chooseItemPanel,pointer,eventCamera))||
                (boxConfirm.gameObject.activeSelf&&RectTransformUtility.RectangleContainsScreenPoint(boxConfirm,pointer,eventCamera))||
                (flightPanel.gameObject.activeSelf&&RectTransformUtility.RectangleContainsScreenPoint(flightPanel,pointer,eventCamera));
        }
        private void DirectInput(Camera camera){
            if(!play.gameObject.activeSelf||!MayShowGear()||session.ShowingRoll||session.View.Phase==SupplyPhase.Minigame){
                hoverPawn=hoverCell=hoverBranch=-1;
                boardWorld.ShowMapHover(-1,-1);boardWorld.ShowForkPreview(-1);
                return;
            }
            var v=session.View;
            var mouse=Mouse.current;
            var key=Keyboard.current;
            if(mouse?.rightButton.wasPressedThisFrame==true){CancelAim();return;}
            if(key?.spaceKey.wasPressedThisFrame==true)TryBoardSpace();
            if(v.Phase==SupplyPhase.Fork&&key!=null){
                if(key.leftArrowKey.wasPressedThisFrame)Choose(0);
                if(key.rightArrowKey.wasPressedThisFrame)Choose(1);
            }

            if(aimMask!=0&&targetSeat>=0&&key?.enterKey.wasPressedThisFrame==true)ConfirmTarget();
            if(mouse==null)return;
            Vector2 pointer=proofPointer??mouse.position.ReadValue();
            bool open=!OverUi(pointer);
            int tile=open?boardWorld.TileUnder(pointer):-1;
            ShapePointer(v,pointer,tile,open);
            if(open&&mouse.leftButton.wasPressedThisFrame&&!gearCommitting)ClickMap(v,pointer,tile);
        }
        private bool? proofRouteInspect;
        private bool RouteInspectHeld=>proofRouteInspect??(Keyboard.current?.shiftKey.isPressed==true);

        private bool IsForkTipControl(RectTransform rect){
            if(session.View.Phase!=SupplyPhase.Fork)return false;
            if(rect==left.Rect||rect==right.Rect)return true;
            foreach(int next in RouteOptions(session.View))
                if(rect==mapActions[next].Rect)return true;
            return false;
        }
        private int ForkBranchUnderPointer(SupplyView v,Vector2 pointer,int tile,Camera eventCamera){
            var exits=RouteOptions(v);
            for(int j=0;j<exits.Length;j++){
                var pin=mapActions[exits[j]];
                var shortcut=j==0?left:right;
                if((pin.Root.activeInHierarchy&&pin.Rect.localScale.x>0&&RectTransformUtility.RectangleContainsScreenPoint(pin.Rect,pointer,eventCamera))||
                    (j<2&&shortcut.Root.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(shortcut.Rect,pointer,eventCamera)))
                    return exits[j];
            }
            return tile>=0&&System.Array.IndexOf(exits,tile)>=0?tile:-1;
        }
        private void ShapePointer(SupplyView v,Vector2 pointer,int tile,bool open){
            hoverPawn=aimMask!=0&&open?boardWorld.PawnUnder(pointer,aimMask):-1;
            hoverCell=v.Phase==SupplyPhase.Flight?tile:-1;
            Camera canvasCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:Camera.main;
            hoverBranch=v.Phase==SupplyPhase.Fork?ForkBranchUnderPointer(v,pointer,tile,canvasCamera):-1;
            boardWorld.ShowForkPreview(RouteInspectHeld?hoverBranch:-1);
            int candidate=targetSeat>=0?targetSeat:hoverPawn;
            if(aimMask!=0)boardWorld.ShowItemTargets(aimMask,candidate,candidate>=0?session.PullSpot(candidate):-1);
            int pointed=hoverCell>=0?hoverCell:hoverBranch>=0?hoverBranch:open&&aimMask==0&&v.Phase!=SupplyPhase.Minigame?tile:-1;
            boardWorld.ShowMapHover(pointed,hoverPawn);
        }
        private void ClickMap(SupplyView v,Vector2 pointer,int tile){
            if(!MayShowGear()||gearCommitting)return;
            var p=v.Players[v.Active];
            if(aimMask!=0){
                int who=boardWorld.PawnUnder(pointer,aimMask);
                if(who>=0)SelectPawn(who);
                return;
            }
            if(boxKey>=0)return;
            if(v.Phase==SupplyPhase.Flight&&tile>=0){TakeMove(SupplyMove.ChooseFlight,tile);return;}
            if(v.Phase==SupplyPhase.Fork&&tile>=0&&System.Array.IndexOf(RouteOptions(v),tile)>=0){TakeMove(SupplyMove.Branch,tile);return;}
            if(v.Phase==SupplyPhase.Roll&&boardWorld.PawnUnder(pointer,1<<v.Active)>=0){TakeMove(SupplyMove.Roll);return;}
            if(IsRewardTurn()&&(tile==p.Node||boardWorld.PawnUnder(pointer,1<<v.Active)>=0)){OnWorldAction();return;}
            if(v.Phase==SupplyPhase.Action&&primary.Root.activeSelf&&
                (tile==p.Node||boardWorld.PawnUnder(pointer,1<<v.Active)>=0)){DoPrimary();return;}
            if(tile>=0)boardWorld.InspectTile(tile);
        }
    }
}