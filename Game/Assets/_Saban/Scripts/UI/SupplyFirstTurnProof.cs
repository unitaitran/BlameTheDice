using System.Collections;
using System.Linq;
using Saban.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private bool firstCueProofPassed;

        private bool CueMatches(string expected,string step="board",bool valid=true)
        {
            Canvas.ForceUpdateCanvases();
            bool shown=firstCue.gameObject.activeInHierarchy;
            bool ok=expected==null?!shown:shown&&cueCaption.text==expected&&!cueCaption.isTextTruncated&&
                !firstCue.GetComponentsInChildren<Graphic>().Any(g=>g.raycastTarget);
            if(!ok||!valid)Debug.LogError($"[First turn] {step}: {session.View.Phase} valid={valid}, expected '{expected??"hidden"}', got '{(shown?cueCaption.text:"hidden")}', "+
                $"learned={passedHere}, pending={pendingLesson.kind}, wide={boardWorld?.WideView}, handoff={handoff.gameObject.activeSelf}, settings={SettingsOpen}, tooltip={tooltip.gameObject.activeSelf}");
            return ok&&valid;
        }

        // Standalone offline -supply-proof captures only. Use practice snapshots for
        // setup; all tested interactions go through the actual HUD and session.
        private IEnumerator FirstTurnProof(string mode)
        {
            firstCueProofPassed=false;
            if(session.Online||!isolateLessons||
                !new[]{"roll","fork","deliver","album","quiet","preview-space","preview-click"}.Contains(mode)){
                Debug.LogError("[First turn] Expected roll, fork, deliver, album or quiet in offline proof.");yield break;
            }
            proofPointer=Vector2.zero;
            bool album=mode=="album";
            session.Practice("Tài",2,false,new SupplyRoomRules{Map=album?SupplyRoomRules.CuChiMap:0,Rounds=5});
            var v=session.View;
            var p=v.Players[0];
            if(mode=="fork")p.Node=Enumerable.Range(0,SupplyMap.CellCount).First(n=>v.Next(n).Length==2);
            Refresh();
            yield return new WaitForSecondsRealtime(.75f);
            if(!CueMatches("Space · Gieo",mode+"-fresh"))yield break;
            if(mode=="preview-space"||mode=="preview-click"){
                var policy=InputSystem.settings.backgroundBehavior;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                var keyboard=InputSystem.AddDevice<Keyboard>();
                try{
                    InputSystem.EnableDevice(keyboard);keyboard.MakeCurrent();
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftCtrl));
                    yield return null;yield return null;
                    if(!boardWorld.Exploring||!roll.Button.interactable||v.RollSerial!=0){
                        Debug.LogError("[First turn] Ctrl preview did not leave the valid roll control available.");yield break;
                    }
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                    if(mode=="preview-space"){
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
                        yield return null;yield return null;
                    }else roll.Button.onClick.Invoke();
                    if(v.RollSerial!=1||!session.ShowingRoll||boardWorld.Exploring){
                        Debug.LogError($"[First turn] {mode} did not close preview and submit exactly one roll.");yield break;
                    }
                }finally{
                    InputSystem.RemoveDevice(keyboard);
                    InputSystem.settings.backgroundBehavior=policy;
                }
            }else if(mode=="fork"){
                int at=p.Node;
                var policy=InputSystem.settings.backgroundBehavior;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                var keyboard=InputSystem.AddDevice<Keyboard>();
                try{
                    InputSystem.EnableDevice(keyboard);keyboard.MakeCurrent();
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
                    InputSystem.Update();
                }finally{
                    InputSystem.RemoveDevice(keyboard);
                    InputSystem.settings.backgroundBehavior=policy;
                }
                if(v.RollSerial!=1||!session.ShowingRoll||!CueMatches(null))yield break;
                bool sawNumber=false;
                while(session.ShowingRoll){
                    if(p.Node!=at||branches.gameObject.activeInHierarchy||!CueMatches(null))yield break;
                    sawNumber|=rollResult.gameObject.activeInHierarchy&&resultNumber.text==v.Roll.ToString();
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(.45f);
                if(!sawNumber||v.RollSerial!=1||p.Node!=at||v.Phase!=SupplyPhase.Fork||
                    !branches.gameObject.activeInHierarchy||!CueMatches("Chọn lối sáng")){
                    Debug.LogError("[First turn] Dice reveal or manual fork was skipped.");yield break;
                }
            }else if(mode=="deliver"||album){
                v.Phase=SupplyPhase.Action;
                p.Cargo=0;p.ArchiveKinds=album?3:0;
                p.Node=Enumerable.Range(0,SupplyMap.CellCount).First(n=>v.Tile(n)==SupplyTile.Depot);
                Refresh();PaintFirstCue();
                if(!CueMatches(null))yield break;
                p.Node=Enumerable.Range(0,SupplyMap.CellCount).First(n=>v.Tile(n)==SupplyTile.Delivery);
                Refresh();PaintFirstCue();
                if(primary.Root.activeInHierarchy||!CueMatches(null))yield break;
                if(album)p.ArchiveKinds=7;else p.Cargo=1;
                Refresh();
                yield return new WaitForSecondsRealtime(.85f);
                if(!primary.Root.activeInHierarchy||!CueMatches(album?"Nộp bộ thẻ":"Giao gạo"))yield break;
            }else if(mode=="quiet"){
                // Test temporary camera suppression BEFORE consuming the lesson. Leaving
                // practice or zooming back in must never reset a completed lesson.
                int revision=v.Revision;
                boardWorld.Overview();
                yield return null;yield return null;
                if(!CueMatches(null,"overview-enter",boardWorld.WideView&&!boardWorld.Exploring))yield break;
                boardWorld.Overview();
                yield return null;yield return null;
                if(!CueMatches("Space · Gieo","overview-return",!boardWorld.WideView&&v.Revision==revision))yield break;
                roll.Button.onClick.Invoke();
                if(!CueMatches(null,"roll-click",v.RollSerial==1))yield break;
                session.Leave();
                session.Practice("Tài",2,false);
                yield return null;yield return null;
                if(!CueMatches(null,"restart-learned",session.View.Phase==SupplyPhase.Roll&&(passedHere&Lesson.Roll)!=0))yield break;
                revision=session.View.Revision;
                OpenSettings();
                if(!CueMatches(null,"open-settings",replayCues.Root.activeInHierarchy))yield break;
                replayCues.Button.onClick.Invoke();
                yield return null;yield return null;
                if(!CueMatches("Space · Gieo","explicit-replay",!SettingsOpen&&session.View.Revision==revision))yield break;
                OpenSettings();
                TryBoardSpace();
                if(!CueMatches(null,"settings-input-lock",session.View.Revision==revision))yield break;
                CloseSettings();
                session.Leave();
                session.Practice("Tài",6,true);
                yield return null;yield return null;
                if(!CueMatches(null,"handoff-pending",handoff.gameObject.activeInHierarchy))yield break;
                ConfirmHandoff();
                yield return null;yield return null;
                if(!CueMatches("Space · Gieo","handoff-confirmed",!handoff.gameObject.activeInHierarchy))yield break;
                session.Leave();
                session.Practice("Tài",8,false,new SupplyRoomRules{MiniOnly=true,Rounds=5});
                yield return new WaitForSecondsRealtime(.45f);
                if(!CueMatches(null,"eight-mini",session.View.MiniOnly&&session.View.Players.Length==8))yield break;
            }
            firstCueProofPassed=true;
            Debug.Log($"[First turn] {mode} PASS");
        }
    }
}
