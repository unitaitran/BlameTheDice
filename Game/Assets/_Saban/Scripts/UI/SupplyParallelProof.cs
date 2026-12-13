using System;
using System.Collections;
using System.Linq;
using Saban.Core;
using UnityEngine;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private IEnumerator EightLanProof(bool server, string port, int expected)
        {
            Application.runInBackground=true;
            yield return null;
            if(expected<2||expected>SupplyRoomRules.MiniCapacity||
               !session.StartLan(server,"127.0.0.1",port,server?"Chủ thử":"Khách thử")){
                Application.Quit(90);yield break;
            }
            double timeout=Time.unscaledTimeAsDouble+150;
            if(server){
                while((!session.IsHost||session.Seated<1)&&Time.unscaledTimeAsDouble<timeout)yield return null;
                if(!session.IsHost||session.Seated<1){Application.Quit(98);yield break;}
                session.SetLobbyMode(true);
                session.SetLobbyRounds(5);
                if(!session.Rules.MiniOnly||session.Rules.Rounds!=5){Application.Quit(99);yield break;}
                while((!session.MayStart||session.Seated!=expected)&&Time.unscaledTimeAsDouble<timeout)yield return null;
                if(!session.MayStart||session.Seated!=expected){Application.Quit(91);yield break;}
                if(expected>SupplyRoomRules.BoardCapacity){
                    session.SetLobbyMode(false);
                    if(!session.Rules.MiniOnly){Application.Quit(92);yield break;}
                }
                session.BeginLan();
            }
            else{
                while((!session.ConnectedToRoom||!session.Rules.MiniOnly||session.Rules.Rounds!=5)&&
                    Time.unscaledTimeAsDouble<timeout)yield return null;
                if(!session.ConnectedToRoom||!session.Rules.MiniOnly){Application.Quit(93);yield break;}
                session.ReadyLobby(true);
            }

            int miniId=0,seenGoat=0,seenRounds=0,results=0,ownRounds=0;
            while(Time.unscaledTimeAsDouble<timeout&&session.View.Phase!=SupplyPhase.Finished){
                var publicView=session.View;
                if(publicView.Phase==SupplyPhase.Lobby){yield return new WaitForSecondsRealtime(.05f);continue;}
                if(!publicView.ParallelMini||!publicView.MiniOnly||publicView.Players.Length!=expected||
                    publicView.MiniSeatStatuses.Length!=expected||publicView.Round<1||publicView.Round>5){
                    Debug.LogError("[Eight LAN] mismatch of public mode/seat count");Application.Quit(94);yield break;
                }
                int bit=1<<(publicView.Round-1);
                var own=session.MiniPerspective;
                double t=session.MiniElapsed;
                if(own.MiniId!=miniId){
                    miniId=own.MiniId;seenGoat=0;
                    seenRounds|=bit;
                }
                if(own.MiniGoatGate>0)seenGoat=own.MiniGoatGate;
                if(own.MiniGoatGate>0 && (own.FolkKind!=SupplyFolkKind.BlindmansBuff||t>SupplyFolkRules.RevealTime+.35)){
                    Debug.LogError("[Eight LAN] memory challenge visible outside its reveal window");
                    Application.Quit(95);yield break;
                }
                if(session.ParallelMiniTurn){
                    int arg=own.FolkKind==SupplyFolkKind.BlindmansBuff?
                        (t>SupplyFolkRules.RevealTime+.24&&seenGoat>0?seenGoat:-1):
                        SupplyFolkRules.BotInput(own.FolkKind,own.MiniTarget,t,own.MiniStep,.90);
                    if(arg>=0&&session.SubmitParallelMini(arg))ownRounds|=bit;
                }
                if(publicView.MiniRanks.Length!=0&&(results&bit)==0){
                    var ranks=publicView.MiniRanks;
                    var scores=publicView.MiniScores;
                    if(ranks.Length!=expected||scores.Length!=expected||
                       !ranks.OrderBy(x=>x).SequenceEqual(Enumerable.Range(1,expected))||
                       scores.Any(x=>x<=0||x>SupplyFolkRules.MaxScore)){
                        Debug.LogError($"[Eight LAN] bad result {publicView.Round}: {string.Join(",",scores)}");
                        Application.Quit(96);yield break;
                    }
                    results|=bit;
                    Debug.Log($"[Eight LAN] round={publicView.Round} kind={publicView.FolkKind} public ranks and valid scores PASS");
                }
                yield return new WaitForSecondsRealtime(.052f);
            }
            if(session.View.Phase!=SupplyPhase.Finished||seenRounds!=31||results!=31||ownRounds!=31){
                Debug.LogError($"[Eight LAN] incomplete round flags {seenRounds}/{results}/{ownRounds}");
                Application.Quit(97);yield break;
            }
            var end=session.View;
            Debug.Log($"[Eight LAN] PASS seats={end.Players.Length} rounds={end.Round} totals={string.Join(",",end.Players.Select(p=>p.MiniTotal))} ranks={string.Join(",",end.MiniRanks)}");
            yield return new WaitForSecondsRealtime(server?1f:.2f);
            Application.Quit(0);
        }
    }
}
