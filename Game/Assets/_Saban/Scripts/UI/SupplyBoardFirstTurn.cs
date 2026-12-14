using System;
using Saban.Core;
using TMPro;
using UnityEngine;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        // A local memory of successful inputs, never serialized with a player's hand.
        [Flags] private enum Lesson { None=0, Roll=1, Fork=2, Rice=4, Crates=8, Album=16 }
        private const string LessonKey=SettingsKey+"learnedActions.v1";
        private readonly Lesson[] passedAtSeat=new Lesson[SupplyRoomRules.BoardCapacity];
        private Lesson passedHere;
        private bool isolateLessons;
        private (Lesson kind,int seat,int revision,int before,float time) pendingLesson;
        private RectTransform firstCue;
        private TMP_Text cueCaption;
        private UiKit.Action replayCues;

        private void BuildFirstCue(string[] args)
        {
            isolateLessons=Array.IndexOf(args,"-supply-proof")>=0||Array.IndexOf(args,"-supply-smoke")>=0;
            if(!isolateLessons)passedHere=(Lesson)PlayerPrefs.GetInt(LessonKey,0);
            // UiKit.Fill and Text are non-raycast graphics. The pointer cannot steal a click.
            firstCue=Panel(compactDock,"First action hint",0,-36,140,28,Gold);
            var tip=UiKit.Box("Anchor",firstCue,66,24,8,8);
            tip.localRotation=Quaternion.Euler(0,0,45);
            UiKit.Fill(tip,null,Gold);
            cueCaption=Text(firstCue,"",15,Ink,3,0,134,28,true,TextAlignmentOptions.Center);
            cueCaption.textWrappingMode=TextWrappingModes.NoWrap;
            firstCue.gameObject.SetActive(false);
            replayCues=Button(settingsCard,"Xem lại gợi ý",225,342,181,35,ReplayFirstCues,false,15);
            replayCues.Root.SetActive(false);
        }

        private void ReplayFirstCues()
        {
            if(!SettingsOpen||!play.gameObject.activeSelf||session.View.MiniOnly)return;
            if(session.Hotseat)passedAtSeat[session.View.Active]=Lesson.None;
            else SetPassedHere(Lesson.None);
            CloseSettings();
        }

        private void SetPassedHere(Lesson lessons)
        {
            passedHere=lessons;
            if(!isolateLessons)PlayerPrefs.SetInt(LessonKey,(int)lessons);
        }

        // Read actual action availability after RefreshItems. A depot uses the same
        // primary button as a delivery station, but is never a delivery lesson.
        private Lesson AvailableLesson()
        {
            var v=session.View;
            if(!compactDock.gameObject.activeInHierarchy||!MayShowGear()||boardWorld?.WideView==true||session.ShowingRoll||
                gearCommitting||aimMask!=0||boxKey>=0||!OwnPawn().Human)return Lesson.None;
            if(v.Phase==SupplyPhase.Roll&&roll.Button.IsInteractable()&&roll.Root.activeInHierarchy)return Lesson.Roll;
            if(v.Phase==SupplyPhase.Fork&&left.Root.activeInHierarchy&&right.Root.activeInHierarchy&&
                left.Button.IsInteractable()&&right.Button.IsInteractable())return Lesson.Fork;
            if(v.Phase!=SupplyPhase.Action||!primary.Root.activeInHierarchy||!primary.Button.IsInteractable()||
                v.Tile(OwnPawn().Node)!=SupplyTile.Delivery)return Lesson.None;
            return ArchiveBoard?Lesson.Album:RiverBoard?Lesson.Crates:Lesson.Rice;
        }

        private void PaintFirstCue()
        {
            var kind=tooltip.gameObject.activeSelf?Lesson.None:AvailableLesson();
            if(kind!=Lesson.None){
                var passed=session.Hotseat?passedAtSeat[session.View.Active]:passedHere;
                if((passed&kind)!=0||pendingLesson.kind!=Lesson.None&&Time.unscaledTime-pendingLesson.time<2f)
                    kind=Lesson.None;
            }
            if(kind==Lesson.None){firstCue.gameObject.SetActive(false);return;}
            float anchor=kind==Lesson.Fork
                ?branches.anchoredPosition.x+(left.Rect.anchoredPosition.x+right.Rect.anchoredPosition.x+right.Rect.rect.width)*.5f
                :kind==Lesson.Roll?roll.Rect.anchoredPosition.x+roll.Rect.rect.width*.5f
                :primary.Rect.anchoredPosition.x+primary.Rect.rect.width*.5f;
            firstCue.anchoredPosition=new Vector2(anchor-firstCue.rect.width*.5f,36);
            cueCaption.text=kind switch {
                Lesson.Roll=>"Space · Gieo",Lesson.Fork=>"Chọn lối sáng",
                Lesson.Album=>"Nộp bộ thẻ",Lesson.Crates=>"Giao hàng",_=>"Giao gạo"
            };
            firstCue.gameObject.SetActive(true);
        }

        private void TrackFirstAction(SupplyMove move)
        {
            firstCue.gameObject.SetActive(false);
            if(move!=SupplyMove.Roll&&move!=SupplyMove.Branch&&move!=SupplyMove.Deliver)return;
            var kind=AvailableLesson();
            if(kind==Lesson.None)return;
            var v=session.View;
            int before=move==SupplyMove.Roll?v.RollSerial:move==SupplyMove.Branch?OwnPawn().Node:OwnPawn().Delivered;
            pendingLesson=(kind,v.Active,v.Revision,before,Time.unscaledTime);
        }

        // LAN intents may be rejected. A click alone must not consume a lesson.
        private void SyncFirstAction(SupplyView v)
        {
            firstCue.gameObject.SetActive(false);
            if(v.Phase==SupplyPhase.Lobby||v.MiniOnly){
                pendingLesson=default;
                Array.Clear(passedAtSeat,0,passedAtSeat.Length);
                return;
            }
            var p=pendingLesson;
            if(p.kind==Lesson.None||p.revision==v.Revision)return;
            pendingLesson=default;
            if(p.revision>v.Revision||p.seat>=v.Players.Length)return;
            bool confirmed=p.kind switch{
                Lesson.Roll=>v.RollSerial>p.before,
                Lesson.Fork=>v.Players[p.seat].Node!=p.before,
                _=>v.Players[p.seat].Delivered>p.before
            };
            if(!confirmed)return;
            if(session.Hotseat)passedAtSeat[p.seat]|=p.kind;
            else if(session.LocalPlayer==p.seat)SetPassedHere(passedHere|p.kind);
        }
    }
}
