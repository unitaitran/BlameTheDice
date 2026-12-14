using System.Collections;
using System.Linq;
using Saban.Core;
using UnityEngine;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private IEnumerator CuChiLanProof(bool server, string port, int expected)
        {
            Application.runInBackground=true;
            yield return null;
            if(expected<2||expected>SupplyRoomRules.BoardCapacity||
               !session.StartLan(server,"127.0.0.1",port,server?"Chủ thử":"Khách thử")){
                Application.Quit(132);yield break;
            }
            double timeout=Time.unscaledTimeAsDouble+390;
            if(server){
                while((!session.IsHost||session.Seated==0)&&Time.unscaledTimeAsDouble<timeout)yield return null;
                session.SetLobbyMap(SupplyRoomRules.CuChiMap);session.SetLobbyRounds(5);
                while((!session.MayStart||session.Seated!=expected)&&Time.unscaledTimeAsDouble<timeout)yield return null;
                if(!session.MayStart||session.Seated!=expected){Application.Quit(133);yield break;}
                session.BeginLan();
            }else{
                while((!session.ConnectedToRoom||session.Rules.Map!=SupplyRoomRules.CuChiMap||
                    session.Rules.Rounds!=5)&&Time.unscaledTimeAsDouble<timeout)yield return null;
                if(!session.ConnectedToRoom||session.Rules.Map!=SupplyRoomRules.CuChiMap){
                    Application.Quit(134);yield break;
                }
                session.ReadyLobby(true);
            }

            int lights=0,rolled=0,lastRound=1;
            while(Time.unscaledTimeAsDouble<timeout&&session.View.Phase!=SupplyPhase.Finished){
                var v=session.View;
                if(v.Phase==SupplyPhase.Lobby){yield return new WaitForSecondsRealtime(.05f);continue;}
                int mask=SupplyRoomRules.SpotlightForRound(v.Round);
                if(v.MapId!=SupplyRoomRules.CuChiMap||v.RoundLimit!=5||v.MiniOnly||v.Players.Length!=expected||
                    v.SpotlightMask!=mask||mask<3||mask>6||mask==4||
                    v.Players.Any(p=>p.LampMarks<0||p.LampMarks>p.Delivered)){
                    Debug.LogError("[Cutaway LAN] phase or public score differs");Application.Quit(135);yield break;
                }
                if(!server){
                    for(int i=0;i<v.Players.Length;i++){
                        if(i==session.LocalPlayer&&session.LocalTurn)continue;
                        if(v.Players[i].ArchiveKinds!=0){
                            Debug.LogError("[Cutaway LAN] private card exposed");Application.Quit(136);yield break;
                        }
                    }
                }
                lights|=1<<mask;
                if(v.Round>lastRound){
                    if(v.MiniWinnerRound!=v.Round-1||v.MiniWinner!=v.Active||v.MiniRanks[v.Active]!=1){
                        Debug.LogError("[Cutaway LAN] initiative differs");Application.Quit(137);yield break;
                    }
                    lastRound=v.Round;
                    Debug.Log($"[Cutaway LAN] round={v.Round} spotlight={mask} initiative={v.Active} PASS");
                }
                if(session.LocalTurn){
                    var pawn=v.Players[v.Active];
                    if(v.Phase==SupplyPhase.Roll){session.Act(SupplyMove.Roll);rolled++;}
                    else if(v.Phase==SupplyPhase.Fork&&!session.ShowingRoll){
                        var exits=v.Next(pawn.Node);
                        session.Act(SupplyMove.Branch,exits[(v.Round+v.Left+v.Active)%exits.Length]);
                    }else if(v.Phase==SupplyPhase.Action){
                        if(v.Tile(pawn.Node)==SupplyTile.Delivery&&pawn.ArchiveKinds==7)session.Act(SupplyMove.Deliver);
                        else session.Act(SupplyMove.End);
                    }else if(v.Phase==SupplyPhase.Minigame){
                        if(v.MiniStart<0)session.Act(SupplyMove.MiniReady);
                        else{
                            int action=SupplyFolkRules.BotInput(v.FolkKind,v.MiniTarget,session.MiniElapsed,v.MiniStep,.89);
                            if(action>=0)session.Act(SupplyMove.MiniPress,action);
                        }
                    }
                }
                yield return new WaitForSecondsRealtime(.075f);
            }
            var end=session.View;
            const int allMasks=(1<<3)|(1<<5)|(1<<6);
            if(end.Phase!=SupplyPhase.Finished||lights!=allMasks||rolled==0||end.Players.Length!=expected||
                end.ArchiveWinnerMask<=0){
                Debug.LogError("[Cutaway LAN] incomplete phase, spotlight or result");Application.Quit(138);yield break;
            }
            Debug.Log($"[Cutaway LAN] PASS map={end.MapId} seats={expected} round={end.Round} revision={end.Revision} winners={end.ArchiveWinnerMask} public={string.Join(",",end.Players.Select(p=>$"{p.Delivered}/{p.LampMarks}"))}");
            yield return new WaitForSecondsRealtime(server?1f:.2f);Application.Quit(0);
        }
    }
}
