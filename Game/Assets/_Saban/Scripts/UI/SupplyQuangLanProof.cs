using System;
using System.Collections;
using System.Linq;
using Saban.Core;
using UnityEngine;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private IEnumerator QuangLanProof(bool server, string port, int expected)
        {
            Application.runInBackground=true;
            yield return null;
            if(expected<2||expected>SupplyRoomRules.BoardCapacity||
               !session.StartLan(server,"127.0.0.1",port,server?"Chủ thử":"Khách thử")){
                Application.Quit(122);yield break;
            }
            double timeout=Time.unscaledTimeAsDouble+390;
            if(server){
                while((!session.IsHost||session.Seated==0)&&Time.unscaledTimeAsDouble<timeout)yield return null;
                session.SetLobbyMap(SupplyRoomRules.QuangTriMap);session.SetLobbyRounds(5);
                while((!session.MayStart||session.Seated!=expected)&&Time.unscaledTimeAsDouble<timeout)yield return null;
                if(!session.MayStart||session.Seated!=expected){Application.Quit(123);yield break;}
                session.BeginLan();
            }else{
                while((!session.ConnectedToRoom||session.Rules.Map!=SupplyRoomRules.QuangTriMap||
                    session.Rules.Rounds!=5)&&Time.unscaledTimeAsDouble<timeout)yield return null;
                if(!session.ConnectedToRoom||session.Rules.Map!=SupplyRoomRules.QuangTriMap){
                    Application.Quit(124);yield break;
                }
                session.ReadyLobby(true);
            }

            bool drySeen=false,rainSeen=false;
            int rolled=0,lastRound=1;
            while(Time.unscaledTimeAsDouble<timeout&&session.View.Phase!=SupplyPhase.Finished){
                var v=session.View;
                if(v.Phase==SupplyPhase.Lobby){yield return new WaitForSecondsRealtime(.05f);continue;}
                bool rain=SupplyRoomRules.RainRound(v.Round);
                if(v.MapId!=SupplyRoomRules.QuangTriMap||v.RoundLimit!=5||v.MiniOnly||
                    v.Players.Length!=expected||v.ArchiveWinnerMask!=0||
                    v.Next(12).Contains(20)==rain||v.Next(34).Contains(42)==rain||
                    !v.Next(12).Contains(13)||!v.Next(34).Contains(35)){
                    Debug.LogError("[Quang LAN] board or gate state differs");Application.Quit(125);yield break;
                }
                if(!server){
                    for(int i=0;i<v.Players.Length;i++){
                        if(i==session.LocalPlayer&&session.LocalTurn)continue;
                        if(v.Players[i].ArchiveKinds!=0){
                            Debug.LogError("[Quang LAN] archive content leaked");Application.Quit(126);yield break;
                        }
                    }
                }
                drySeen|=!rain;rainSeen|=rain;
                if(v.Round>lastRound){
                    if(v.MiniWinnerRound!=v.Round-1||v.MiniWinner!=v.Active||v.MiniRanks[v.Active]!=1){
                        Debug.LogError("[Quang LAN] initiative differs");Application.Quit(127);yield break;
                    }
                    lastRound=v.Round;
                    Debug.Log($"[Quang LAN] round={v.Round} raining={rain} initiative={v.Active} PASS");
                }
                if(session.LocalTurn){
                    if(v.Phase==SupplyPhase.Roll){session.Act(SupplyMove.Roll);rolled++;}
                    else if(v.Phase==SupplyPhase.Fork&&!session.ShowingRoll){
                        var exits=v.Next(v.Players[v.Active].Node);
                        session.Act(SupplyMove.Branch,exits[(v.Round+v.Left+v.Active)%exits.Length]);
                    }else if(v.Phase==SupplyPhase.Action){
                        if(v.Tile(v.Players[v.Active].Node)==SupplyTile.Delivery&&v.Players[v.Active].ArchiveKinds==7&&primary.Root.activeSelf)
                            DoPrimary();
                        else session.Act(SupplyMove.End);
                    }else if(v.Phase==SupplyPhase.Flight)session.Act(SupplyMove.ChooseFlight,0);
                    else if(v.Phase==SupplyPhase.Minigame){
                        if(v.MiniStart<0)session.Act(SupplyMove.MiniReady);
                        else{
                            int action=SupplyFolkRules.BotInput(v.FolkKind,v.MiniTarget,session.MiniElapsed,v.MiniStep,.87);
                            if(action>=0)session.Act(SupplyMove.MiniPress,action);
                        }
                    }
                }
                yield return new WaitForSecondsRealtime(.075f);
            }
            var end=session.View;
            if(end.Phase!=SupplyPhase.Finished||!drySeen||!rainSeen||rolled==0||end.Players.Length!=expected||
                end.ArchiveWinnerMask<=0){
                Debug.LogError("[Quang LAN] incomplete round, weather or result");Application.Quit(128);yield break;
            }
            Debug.Log($"[Quang LAN] PASS map={end.MapId} seats={expected} round={end.Round} revision={end.Revision} winners={end.ArchiveWinnerMask} placements={string.Join(",",end.Players.Select(p=>p.Delivered))}");
            yield return new WaitForSecondsRealtime(server?1f:.2f);Application.Quit(0);
        }
    }
}
