using Saban.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private RectTransform folkPanel,folkTrack,folkTarget;
        private TMP_Text folkTitle,folkPrompt,folkTime;
        private Image folkProgress;
        private UiKit.Action folkGo;
        private readonly UiKit.Action[] folkChoices=new UiKit.Action[3];

        private void BuildFolkHud(){
            folkPanel=Panel(play,"Folk minigame HUD",474,714,652,160,new Color32(20,31,25,246));
            folkTitle=Text(folkPanel,"",23,Gold,16,8,519,35,true);
            folkTime=Text(folkPanel,"",16,Paper,543,9,92,31,true,TextAlignmentOptions.MidlineRight);
            folkPrompt=Text(folkPanel,"",15,Muted,16,45,622,34,true);
            folkTrack=Panel(folkPanel,"Folk meter",18,87,612,12,new Color32(65,82,65,255));
            folkProgress=UiKit.Fill(UiKit.Box("Meter fill",folkTrack,0,0,612,12),null,new Color32(123,167,116,255));
            folkTarget=UiKit.Box("Target range",folkTrack,0,-2,39,16);
            UiKit.Fill(folkTarget,null,new Color32(234,192,101,220));
            folkGo=Button(folkPanel,"Sẵn sàng",217,110,218,35,PlayMiniButton,true,15);
            for(int i=0;i<3;i++){
                int id=i+1;
                folkChoices[i]=Button(folkPanel,"",16+i*207,110,198,35,()=>ChooseFolk(id),false,15);
            }
            folkPanel.gameObject.SetActive(false);
        }

        private void ChooseFolk(int arg){
            var v=session.View;
            if(!miniMine||!v.RuntimeFolk||SettingsOpen||session.MiniElapsed<0)return;
            TakeMove(SupplyMove.MiniPress,arg);
        }

        private void PaintFolkHud(){
            if(!folkPanel.gameObject.activeInHierarchy)return;
            var v=session.View;var kind=v.FolkKind;
            var frame=SupplyFolkWidgets.State(kind,v.MiniTarget,session.MiniElapsed,v.MiniStep);
            bool ready=v.MiniStart>=0;
            bool mine=miniMine&&!SettingsOpen;
            folkTitle.text=frame.Title;
            folkTime.text=ready?$"{Mathf.Max(0,Mathf.CeilToInt((float)(v.CurrentMiniDuration-session.MiniElapsed)))} giây":"";
            folkPrompt.text=!miniMine?"Chờ "+v.Players[v.Active].Name:
                !ready?"Bấm Sẵn sàng hoặc Space":frame.Prompt;
            folkTrack.gameObject.SetActive(miniMine&&ready&&frame.ShowMeter);
            folkProgress.rectTransform.sizeDelta=new Vector2(Mathf.Clamp01(frame.Meter)*612,12);
            folkTarget.anchoredPosition=new Vector2(Mathf.Clamp(frame.Target*612-19,0,573),2);
            folkTarget.gameObject.SetActive(frame.Target<.99f);
            folkGo.Root.SetActive(miniMine&&(!ready||frame.Choices==0));
            folkGo.Label.text=!ready?"Sẵn sàng":kind==SupplyFolkKind.JumpRope?"Nhảy · Space":"Ngắm / Ném · Space";
            folkGo.Button.interactable=mine&&(!ready||frame.Active);
            for(int i=0;i<folkChoices.Length;i++){
                var a=folkChoices[i];
                a.Root.SetActive(miniMine&&ready&&i<frame.Choices);
                a.Button.interactable=mine&&frame.Active;
                a.Label.text=i==0?frame.ChoiceA:i==1?frame.ChoiceB:frame.ChoiceC;
            }
            var k=Keyboard.current;
            if(mine&&ready&&frame.Active&&frame.Choices>0&&k!=null){
                if(k.digit1Key.wasPressedThisFrame||kind==SupplyFolkKind.TugOfWar&&k.leftArrowKey.wasPressedThisFrame)ChooseFolk(1);
                else if(k.digit2Key.wasPressedThisFrame||kind==SupplyFolkKind.TugOfWar&&k.rightArrowKey.wasPressedThisFrame)ChooseFolk(2);
                else if(frame.Choices>2&&k.digit3Key.wasPressedThisFrame)ChooseFolk(3);
            }
        }
    }
}