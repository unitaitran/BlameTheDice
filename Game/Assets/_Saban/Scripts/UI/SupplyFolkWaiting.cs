using Saban.Core;
using TMPro;
using UnityEngine;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private RectTransform folkWaiting;
        private TMP_Text waitingTitle,waitingRule,waitingCount;
        private readonly TMP_Text[] waitingNames=new TMP_Text[SupplyRoomRules.MiniCapacity],waitingStates=new TMP_Text[SupplyRoomRules.MiniCapacity];
        private UiKit.Action waitingReady;

        private void BuildFolkWaiting(){
            folkWaiting=Panel(play,"Minigame ready room",0,0,1600,900,new Color32(10,24,28,255));
            Text(folkWaiting,"BLAME THE DICE!",18,Gold,70,48,430,36,true);
            Text(folkWaiting,"Chuẩn bị minigame",54,Paper,70,120,1450,75,true);
            var roster=Panel(folkWaiting,"Players",70,225,700,476,new Color32(20,42,44,255));
            waitingCount=Text(roster,"",22,Paper,27,20,646,47,true);
            for(int i=0;i<waitingNames.Length;i++){
                float x=26+(i%2)*328,y=91+(i/2)*86;
                var card=Panel(roster,"Ready seat "+(i+1),x,y,320,76,new Color32(27,53,55,255));
                waitingNames[i]=Text(card,"",19,Paper,16,6,286,30,true);FitArenaName(waitingNames[i]);
                waitingStates[i]=Text(card,"",15,Muted,16,37,286,31,true);
            }
            var rules=Panel(folkWaiting,"Actual rules",800,225,730,476,new Color32(20,42,44,255));
            Text(rules,"CÁCH CHƠI",18,Gold,32,25,666,45,true);
            waitingTitle=Text(rules,"",35,Paper,32,82,666,64,true);
            waitingRule=Text(rules,"",23,Paper,32,160,666,255,false,TextAlignmentOptions.TopLeft);
            waitingReady=Button(folkWaiting,"Sẵn sàng",650,754,300,60,()=>TryFolkWaitingReady(),true,22);
            folkWaiting.gameObject.SetActive(false);
        }

        private bool TryFolkWaitingReady(){
            var v=session.View;
            if(v.Phase!=SupplyPhase.MiniWaiting||SettingsOpen)return false;
            int seat=session.MiniWaitingSeat;
            if(seat>=0&&seat<v.MiniReadySeats.Length&&!v.MiniReadySeats[seat]&&!v.MiniAbsentSeats[seat])
                session.Act(SupplyMove.MiniReady);
            return true;
        }

        private void RefreshFolkWaiting(SupplyView v){
            if(folkWaiting==null)return;
            bool show=v.Phase==SupplyPhase.MiniWaiting;
            folkWaiting.gameObject.SetActive(show);
            if(!show)return;
            waitingTitle.text=SupplyFolkWidgets.Title(v.FolkKind);
            waitingRule.text=v.FolkKind switch{
                SupplyFolkKind.JumpRope=>"Có 4 nhịp. Nhấn Space hoặc bấm nút khi vạch đi qua vùng sáng. Mỗi nhịp tính một lần; càng đúng nhịp càng nhiều điểm.",
                SupplyFolkKind.TugOfWar=>"Bấm luân phiên Trái và Phải để kéo dây. Tối đa 8 nhịp; bấm dồn quá nhanh không được tính.",
                SupplyFolkKind.MandarinSquares=>"Chọn một trong ba ô. Hạt được rải lần lượt sang phải. Nếu ô kế tiếp trống, ăn hạt ở ô sau đó; nếu không, tính hạt ở ô vừa rải cuối. Thu được càng nhiều hạt càng tốt.",
                SupplyFolkKind.BlindmansBuff=>"Nhìn và nhớ chú dê ở cửa nào. Khi dê biến mất, chọn trái, giữa hoặc phải. Chọn đúng mới có điểm.",
                SupplyFolkKind.ThrowCon=>"Nhấn Space hai lần: một lần để ngắm vòng, một lần để lấy lực ném. Bấm gần vùng sáng nhất ở cả hai thanh.",
                _=>"Làm theo hướng dẫn trong màn chơi."
            };
            int count=0;
            for(int i=0;i<waitingNames.Length;i++){
                bool active=i<v.Players.Length;
                waitingNames[i].transform.parent.gameObject.SetActive(active);
                if(!active)continue;
                bool absent=i<v.MiniAbsentSeats.Length&&v.MiniAbsentSeats[i];
                bool ready=i<v.MiniReadySeats.Length&&v.MiniReadySeats[i];
                if(ready||absent)count++;
                waitingNames[i].text=v.Players[i].Name;
                waitingStates[i].text=absent?(session.Online?"Ghế vắng · máy thay":"Máy · tự sẵn sàng"):ready?"Đã sẵn sàng":"Đang chờ";
                waitingStates[i].color=ready||absent?Mint:Muted;
            }
            waitingCount.text=$"Người chơi  ·  {count}/{v.Players.Length} sẵn sàng";
            int seat=session.MiniWaitingSeat;
            bool available=seat>=0&&seat<v.MiniReadySeats.Length&&!v.MiniReadySeats[seat]&&!v.MiniAbsentSeats[seat];
            waitingReady.Button.interactable=available&&!SettingsOpen;
            waitingReady.Label.text=available?(session.Hotseat?v.Players[seat].Name+" · Sẵn sàng":"Sẵn sàng · Space"):"Đang chờ người chơi khác…";
        }
    }
}
