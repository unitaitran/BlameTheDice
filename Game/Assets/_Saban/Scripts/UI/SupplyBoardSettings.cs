using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private RectTransform settingsOverlay,settingsCard,leaveConfirmation;
        private TMP_Text soundValue,lightValue,fpsValue,windowValue,settingsNotice,leaveNotice;
        private CanvasGroup mapInputGroup,playInputGroup;
        private int soundStep,lightStep,fpsStep;
        private static readonly int[] FrameLimits={60,120,-1};
        private const string SettingsKey="Saban.Supply.";

        private bool SettingsOpen=>settingsOverlay!=null&&settingsOverlay.gameObject.activeSelf;

        private void BuildMatchSettings(){
            mapInputGroup=map.gameObject.AddComponent<CanvasGroup>();
            playInputGroup=play.gameObject.AddComponent<CanvasGroup>();
            settingsOverlay=UiKit.Box("Match settings modal",stage,0,0,Width,Height);
            UiKit.Fill(settingsOverlay,null,new Color32(10,14,15,180)).raycastTarget=true;
            settingsCard=Panel(settingsOverlay,"Settings card",584,205,432,483,new Color32(26,37,37,255));
            Text(settingsCard,"CÀI ĐẶT",24,Paper,24,12,306,43,true);
            var close=Slot(settingsCard,"Tiếp tục",378,CloseSettings);Icon(close,12);
            Tip(close.Rect,()=>"Đóng cài đặt · Esc");
            settingsNotice=Text(settingsCard,"",14,Muted,24,59,385,27);
            soundValue=SettingsRow("Âm lượng",108,change=>{soundStep=Mathf.Clamp(soundStep+change,0,10);ApplyMatchSettings(true);});
            lightValue=SettingsRow("Độ sáng",159,change=>{lightStep=Mathf.Clamp(lightStep+change,1,9);ApplyMatchSettings(true);});
            fpsValue=SettingsRow("Giới hạn FPS",210,change=>{fpsStep=(fpsStep+change+FrameLimits.Length)%FrameLimits.Length;ApplyMatchSettings(true);});
            Text(settingsCard,"Chế độ màn hình",16,Paper,24,265,218,36,true);
            windowValue=Button(settingsCard,"",255,265,151,36,ToggleWindow,false,15).Label;
            Text(settingsCard,"Ctrl xem bản đồ · WASD di chuyển",14,Muted,24,321,384,26);
            Text(settingsCard,"Space: gieo xúc xắc",14,Muted,24,346,384,26);
            Button(settingsCard,"Tiếp tục",24,400,177,48,CloseSettings,true,17);
            Button(settingsCard,"Rời phòng",228,400,178,48,()=>ShowLeave(true),false,17);
            leaveConfirmation=Panel(settingsOverlay,"Leave confirmation",583,329,434,224,new Color32(30,37,36,255));
            Text(leaveConfirmation,"RỜI PHÒNG?",21,Paper,22,13,390,42,true);
            leaveNotice=Text(leaveConfirmation,"",16,Muted,22,62,390,67);
            Button(leaveConfirmation,"Ở lại",22,155,185,47,()=>ShowLeave(false),false,16);
            Button(leaveConfirmation,"Rời phòng",223,155,185,47,LeaveFromSettings,true,16);
            leaveConfirmation.gameObject.SetActive(false);
            settingsOverlay.gameObject.SetActive(false);
            soundStep=Mathf.Clamp(PlayerPrefs.GetInt(SettingsKey+"volume",10),0,10);
            lightStep=Mathf.Clamp(PlayerPrefs.GetInt(SettingsKey+"light",5),1,9);
            fpsStep=Mathf.Clamp(PlayerPrefs.GetInt(SettingsKey+"fps",0),0,FrameLimits.Length-1);
            ApplyMatchSettings(false);
        }
        private TMP_Text SettingsRow(string label,int y,System.Action<int> change){
            Text(settingsCard,label,16,Paper,24,y,205,36,true);
            Button(settingsCard,"−",232,y,40,36,()=>change(-1),false,17);
            Button(settingsCard,"+",367,y,39,36,()=>change(1),false,17);
            return Text(settingsCard,"",16,Paper,273,y,93,36,true,TextAlignmentOptions.Center);
        }
        private void ApplyMatchSettings(bool persist){
            AudioListener.volume=soundStep*.1f;
            boardWorld?.SetExposure((lightStep-5)*.12f);
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=FrameLimits[fpsStep];
            soundValue.text=$"{soundStep*10}%";
            lightValue.text=$"{lightStep*10}%";
            fpsValue.text=fpsStep==2?"Mở":FrameLimits[fpsStep].ToString();
            windowValue.text=Screen.fullScreen?"Toàn màn hình":"Cửa sổ";
            if(!persist)return;
            PlayerPrefs.SetInt(SettingsKey+"volume",soundStep);
            PlayerPrefs.SetInt(SettingsKey+"light",lightStep);
            PlayerPrefs.SetInt(SettingsKey+"fps",fpsStep);
            PlayerPrefs.Save();
        }
        private void ToggleWindow(){
            bool full=!Screen.fullScreen;
            Screen.fullScreenMode=full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
            PlayerPrefs.SetInt(SettingsKey+"full",full?1:0);
            PlayerPrefs.Save();
            windowValue.text=full?"Toàn màn hình":"Cửa sổ";
        }
        private void UpdateSettingsHotkey(){
            if(Keyboard.current?.escapeKey.wasPressedThisFrame!=true)return;
            if(mapDrawer!=null&&mapDrawer.gameObject.activeInHierarchy){mapDrawer.gameObject.SetActive(false);return;}
            if(!play.gameObject.activeSelf&&!SettingsOpen)return;
            if(SettingsOpen){
                if(leaveConfirmation.gameObject.activeSelf)ShowLeave(false);
                else CloseSettings();
            }else OpenSettings();
        }
        private void OpenSettings(){
            if((!play.gameObject.activeSelf&&!menu.gameObject.activeSelf)||SettingsOpen)return;
            if(tooltip!=null)tooltip.gameObject.SetActive(false);
            CancelAim();
            mapInputGroup.interactable=mapInputGroup.blocksRaycasts=false;
            playInputGroup.interactable=playInputGroup.blocksRaycasts=false;
            settingsOverlay.gameObject.SetActive(true);
            firstCue.gameObject.SetActive(false);
            replayCues.Root.SetActive(play.gameObject.activeSelf&&!session.View.MiniOnly&&!handoff.gameObject.activeSelf&&
                session.View.Phase!=Saban.Core.SupplyPhase.Minigame&&session.View.Phase!=Saban.Core.SupplyPhase.Finished);
            settingsNotice.text=play.gameObject.activeSelf?"Trận vẫn tiếp tục khi mở cài đặt.":"";
            windowValue.text=Screen.fullScreen?"Toàn màn hình":"Cửa sổ";
            ShowLeave(false);
        }
        private void ShowLeave(bool show){
            if(show){
                var phase=session.View.Phase;
                bool plainGuest=session.Online&&!session.IsHost&&!session.SecureRoom&&
                    phase!=Saban.Core.SupplyPhase.Lobby&&phase!=Saban.Core.SupplyPhase.Finished;
                leaveNotice.text=plainGuest?"Rời phòng bây giờ, bạn sẽ không thể vào lại trận này.":
                    "Bạn sẽ quay về menu. Nếu là chủ phòng, trận LAN sẽ kết thúc.";
            }
            settingsCard.gameObject.SetActive(!show);
            leaveConfirmation.gameObject.SetActive(show);
        }
        private void CloseSettings(){
            if(!SettingsOpen)return;
            settingsOverlay.gameObject.SetActive(false);
            mapInputGroup.interactable=mapInputGroup.blocksRaycasts=true;
            playInputGroup.interactable=playInputGroup.blocksRaycasts=true;
        }
        private void LeaveFromSettings(){CloseSettings();session.Leave();}
        private void AskLeave(){
            OpenSettings();
            if(SettingsOpen)ShowLeave(true);
        }
    }
}