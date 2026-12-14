using System.Linq;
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

        private sealed class ArenaSeat
        {
            internal RectTransform Frame;
            internal RawImage Portrait;
            internal Image Rim;
            internal TMP_Text Name,State,Points;
        }
        private sealed class ArenaResult
        {
            internal RectTransform Frame;
            internal TMP_Text Rank,Name,Points;
            internal Image Marker;
        }
        private readonly ArenaSeat[] arenaSeats=new ArenaSeat[SupplyRoomRules.MiniCapacity];
        private readonly ArenaResult[] arenaRows=new ArenaResult[SupplyRoomRules.MiniCapacity];
        private RectTransform arenaRoot,arenaArt,arenaStandings,arenaSplash;
        private TMP_Text arenaTitle,arenaClock,arenaMode,arenaNumber,arenaRound,arenaFooter;
        private RawImage arenaBackdrop;
        private UiKit.Action arenaLeave;
        private static readonly Color Mint=new Color32(147,238,187,255);

        private void BuildArena()
        {
            arenaRoot=UiKit.Box("Folk games",play,0,0,Width,Height);
            UiKit.Fill(UiKit.Box("Matte",arenaRoot,-2000,-1000,5600,2900),null,new Color32(10,23,28,255));
            arenaBackdrop=LobbyPicture(arenaRoot,"Festival backdrop",0,0,1600,900);
            arenaBackdrop.color=new Color32(92,126,125,80);
            var glow=LobbyPicture(arenaRoot,"Stage light",114,-75,1372,1050);
            glow.texture=lobbyGlow;glow.color=new Color32(58,116,98,154);
            Text(arenaRoot,"BLAME THE DICE!",19,Gold,51,45,365,38,true);
            arenaMode=Text(arenaRoot,"",18,Muted,435,43,730,42,true,TextAlignmentOptions.Center);
            arenaRound=Text(arenaRoot,"",18,Paper,1190,45,358,38,true,TextAlignmentOptions.MidlineRight);
            UiKit.Fill(UiKit.Box("Rule",arenaRoot,50,106,1500,2),null,new Color32(104,149,126,120));
            var focus=Panel(arenaRoot,"Challenge",420,143,760,604,new Color32(15,35,37,246));
            arenaTitle=Text(focus,"",34,Paper,30,18,534,62,true);
            arenaClock=Text(focus,"",25,Gold,555,18,175,62,true,TextAlignmentOptions.MidlineRight);
            arenaArt=UiKit.Box("Game vignette",focus,30,90,700,265);
            BuildArenaArt(arenaArt);
            arenaSplash=Panel(arenaArt,"Countdown",277,69,146,126,new Color32(13,32,36,238));
            arenaNumber=Text(arenaSplash,"",64,Gold,0,0,146,126,true,TextAlignmentOptions.Center);
            arenaStandings=UiKit.Box("Published rankings",focus,30,91,700,485);
            for(int i=0;i<arenaSeats.Length;i++){
                var c=arenaSeats[i]=new ArenaSeat();
                c.Frame=UiKit.Box("Seat "+(i+1),arenaRoot,0,0,332,138);
                c.Rim=UiKit.Fill(c.Frame,UiKit.RoundedSmall,Teams[i]);
                var inside=Panel(c.Frame,"Identity",3,3,326,132,Color.Lerp(new Color32(13,33,36,255),Teams[i],.08f));
                var spot=LobbyPicture(inside,"Spot",0,0,132,132);
                spot.texture=lobbyGlow;spot.color=new Color(Teams[i].r,Teams[i].g,Teams[i].b,.46f);
                c.Portrait=LobbyPicture(inside,"Avatar",3,5,122,122);
                var number=Panel(inside,"Seat number",6,6,24,24,Teams[i]);
                Text(number,(i+1).ToString(),13,Ink,0,0,24,24,true,TextAlignmentOptions.Center);
                c.Name=Text(inside,"",20,Paper,126,14,187,33,true);
                FitArenaName(c.Name);
                c.State=Text(inside,"",16,Mint,126,49,188,30,true);
                c.Points=Text(inside,"",15,Muted,126,85,186,30,true);
                var r=arenaRows[i]=new ArenaResult();
                r.Frame=Panel(arenaStandings,"Rank "+(i+1),0,i*61,700,54,new Color32(30,55,56,255));
                r.Rank=Text(r.Frame,"",18,Gold,8,0,68,54,true,TextAlignmentOptions.Center);
                r.Marker=UiKit.Icon(r.Frame,UiKit.Circle,Paper,86,19,16);
                r.Name=Text(r.Frame,"",19,Paper,118,0,345,54,true);FitArenaName(r.Name);
                r.Points=Text(r.Frame,"",20,Gold,472,0,200,54,true,TextAlignmentOptions.MidlineRight);
            }
            arenaFooter=Text(arenaRoot,"",17,Muted,420,782,760,59,true,TextAlignmentOptions.Center);
            arenaLeave=Button(arenaRoot,"Rời phòng",685,784,230,55,()=>{if(session.Online)AskLeave();else session.Leave();},true,18);
            Button(arenaRoot,"Cài đặt · Esc",50,792,172,44,OpenSettings,false,15);
            arenaRoot.gameObject.SetActive(false);
        }
        private static void FitArenaName(TMP_Text label){
            label.textWrappingMode=TextWrappingModes.NoWrap;
            label.overflowMode=TextOverflowModes.Ellipsis;
            label.enableAutoSizing=true;label.fontSizeMax=label.fontSize;label.fontSizeMin=14;
        }
        private static bool ArenaResults(SupplyView v)=>v.Phase==SupplyPhase.Finished||
            (v.ParallelMini&&v.MiniWinnerRound==v.Round&&v.MiniRanks.Length==v.Players.Length&&v.Players.Length>0);
        private void RefreshArena(SupplyView v,bool mine)
        {
            bool end=v.Phase==SupplyPhase.Finished;
            bool results=ArenaResults(v);
            int count=v.Players.Length,local=session.LocalPlayer;
            arenaBackdrop.texture=heroImage.texture;arenaBackdrop.enabled=arenaBackdrop.texture!=null;
            arenaMode.text=end?"CHỈ MINIGAME":v.ParallelMini?"CHƠI CÙNG LÚC":"TRÒ CHƠI DÂN GIAN";
            arenaRound.text=$"Vòng  {v.Round} / {v.RoundLimit}";
            arenaTitle.text=end?"Tổng kết":results?"Kết quả vòng "+v.Round:SupplyFolkWidgets.Title(v.FolkKind);
            arenaFooter.text=end?"":results?"Chuẩn bị vòng tiếp theo…":"";
            arenaLeave.Root.SetActive(end);
            arenaLeave.Label.text=session.Online?"Rời phòng":"Về phòng chờ";
            arenaArt.gameObject.SetActive(!results);
            arenaStandings.gameObject.SetActive(results);
            arenaClock.text=results?(end?"Tổng điểm":"Điểm vòng"):"";
            folkPanel.gameObject.SetActive(!results&&!handoff.gameObject.activeSelf);
            folkPanel.anchoredPosition=new Vector2(474,-543);
            miniMine=!results&&(v.ParallelMini?session.ParallelMiniTurn:mine);
            int leftCount=(count+1)/2;
            for(int i=0;i<arenaSeats.Length;i++){
                var c=arenaSeats[i];var r=arenaRows[i];
                c.Frame.gameObject.SetActive(i<count);
                r.Frame.gameObject.SetActive(results&&i<count);
                if(i>=count)continue;
                int sideCount=i<leftCount?leftCount:count-leftCount;
                c.Frame.anchoredPosition=new Vector2(i<leftCount?50:1218,-143-(4-sideCount)*77-(i<leftCount?i:i-leftCount)*155);
                var p=v.Players[i];
                bool self=i==local;
                c.Rim.color=self?Gold:Color.Lerp(Ink,Teams[i],.51f);
                var cached=lobbyCards[i];
                int skin=Mathf.Clamp(p.Character,0,SupplyRoomRules.CharacterCount-1);
                if(coverCamera!=null&&(cached.Pixels==null||cached.RenderedSkin!=skin)){
                    cached.Skin=skin;DrawPortrait(cached,i);
                }
                c.Portrait.texture=cached.Pixels;c.Portrait.enabled=cached.Pixels!=null;
                c.Name.text=p.Name;c.Name.color=self?Gold:Paper;
                c.Points.text=(self?"Bạn  ·  ":"")+$"{p.MiniTotal:N0} đ";
                if(results){
                    c.State.text=end?"Hoàn thành":"Đã xếp hạng";c.State.color=Mint;
                }else if(v.ParallelMini){
                    var status=i<v.MiniSeatStatuses.Length?v.MiniSeatStatuses[i]:FolkSeatStatus.Waiting;
                    c.State.text=status switch{FolkSeatStatus.Playing=>"Đang chơi",FolkSeatStatus.Submitted=>"Đã xong",FolkSeatStatus.TimedOut=>"Hết giờ",_=>"Chuẩn bị"};
                    c.State.color=status==FolkSeatStatus.Submitted?Mint:status==FolkSeatStatus.Playing?Gold:Muted;
                }else{
                    c.State.text=i==v.Active?"Đang chơi":i<v.Active?"Đã xong":"Chờ lượt";
                    c.State.color=i==v.Active?Gold:i<v.Active?Mint:Muted;
                }
            }
            if(!results)return;
            var order=Enumerable.Range(0,count).OrderBy(i=>end?-v.Players[i].MiniTotal:v.MiniRanks[i]).ThenBy(i=>i).ToArray();
            int rank=0;
            for(int j=0;j<count;j++){
                var row=arenaRows[j];int seat=order[j];
                if(!end||j==0||v.Players[order[j-1]].MiniTotal!=v.Players[seat].MiniTotal)rank=j+1;
                row.Rank.text="#"+rank;
                row.Marker.color=Teams[seat];
                row.Name.text=v.Players[seat].Name+(seat==local?"  ·  Bạn":"");
                row.Name.color=rank==1?Gold:Paper;
                int score=end?v.Players[seat].MiniTotal:v.MiniScores[seat];
                row.Points.text=$"{score:N0} đ";
            }
        }

        private void BuildFolkHud(){
            BuildArena();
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
            var v=session.MiniPerspective;
            if(!v.RuntimeFolk||SettingsOpen||session.MiniElapsed<0||v.Phase!=SupplyPhase.Minigame)return;
            if(v.ParallelMini){
                if(!session.ParallelMiniTurn||ArenaResults(v))return;
                var frame=SupplyFolkWidgets.State(v.FolkKind,v.MiniTarget,session.MiniElapsed,v.MiniStep,v.MiniGoatGate);
                if(frame.Active&&((frame.Choices==0&&arg==0)||(arg>0&&arg<=frame.Choices)))session.SubmitParallelMini(arg);
            }else if(miniMine)TakeMove(SupplyMove.MiniPress,arg);
        }

        private void PaintFolkHud(){
            if(!folkPanel.gameObject.activeInHierarchy)return;
            var v=session.MiniPerspective;var kind=v.FolkKind;
            double elapsed=session.MiniElapsed;
            bool simultaneous=v.ParallelMini;
            if(simultaneous)miniMine=session.ParallelMiniTurn;
            var frame=SupplyFolkWidgets.State(kind,v.MiniTarget,elapsed,v.MiniStep,simultaneous?v.MiniGoatGate:(int?)null);
            bool ready=v.MiniStart>=0;
            bool mine=miniMine&&!SettingsOpen;
            folkTitle.text=frame.Title;
            folkTime.text=ready?$"{Mathf.Max(0,Mathf.CeilToInt((float)(v.CurrentMiniDuration-session.MiniElapsed)))} giây":"";
            folkPrompt.text=!miniMine?"Chờ "+v.Players[v.Active].Name:
                !ready?"Bấm Sẵn sàng hoặc Space":frame.Prompt;
            folkTitle.gameObject.SetActive(!v.MiniOnly);folkTime.gameObject.SetActive(!v.MiniOnly);
            folkPrompt.fontSize=v.MiniOnly?18:15;
            folkPrompt.alignment=v.MiniOnly?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
            PlaceCardPart(folkPrompt.rectTransform,16,v.MiniOnly?1:45,622,v.MiniOnly?68:34);
            if(v.MiniOnly||v.RequireMiniReady){
                bool pending=simultaneous&&(!ready||elapsed<0||v.MiniId==0);
                bool playing=miniMine&&ready&&elapsed>=0&&elapsed<v.CurrentMiniDuration;
                arenaClock.text=pending?"Chuẩn bị":ready?folkTime.text:"";
                arenaSplash.gameObject.SetActive(pending);
                if(pending){
                    arenaNumber.text=!ready?"…":Mathf.Clamp(Mathf.CeilToInt((float)-elapsed),1,3).ToString();
                    folkPrompt.text=kind switch{
                        SupplyFolkKind.TugOfWar=>"Bấm trái, phải luân phiên",
                        SupplyFolkKind.MandarinSquares=>"Chọn một trong ba ô để thu nhiều hạt nhất",
                        SupplyFolkKind.BlindmansBuff=>"Nhớ vị trí chú dê khi mở cửa",
                        SupplyFolkKind.ThrowCon=>"Nhấn Space để ngắm, rồi nhấn lần nữa để ném",
                        _=>"Nhấn Space khi vạch chạm vùng sáng"
                    };
                }else if(simultaneous&&!miniMine)folkPrompt.text=elapsed>=v.CurrentMiniDuration?"Hết giờ · Đang tính điểm":"Đã xong · Chờ kết quả";
                PaintArenaArt(v,elapsed,playing);
            }
            folkTrack.gameObject.SetActive(miniMine&&ready&&frame.ShowMeter);
            folkProgress.rectTransform.sizeDelta=new Vector2(Mathf.Clamp01(frame.Meter)*612,12);
            folkTarget.anchoredPosition=new Vector2(Mathf.Clamp(frame.Target*612-19,0,573),2);
            folkTarget.gameObject.SetActive(frame.Target<.99f);
            folkGo.Root.SetActive(miniMine&&(!ready||frame.Choices==0));
            PlaceCardPart(folkGo.Rect,217,v.MiniOnly?108:110,218,v.MiniOnly?43:35);
            folkGo.Label.text=!ready?"Sẵn sàng":kind==SupplyFolkKind.JumpRope?"Nhảy · Space":"Ngắm / Ném · Space";
            folkGo.Button.interactable=mine&&(!ready||frame.Active);
            for(int i=0;i<folkChoices.Length;i++){
                var a=folkChoices[i];
                a.Root.SetActive(miniMine&&ready&&i<frame.Choices);
                PlaceCardPart(a.Rect,(frame.Choices==2?119:16)+i*207,v.MiniOnly?108:110,198,v.MiniOnly?43:35);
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