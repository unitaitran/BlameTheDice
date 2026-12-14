#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Globalization;
using Saban.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Saban.Networking
{
    public sealed partial class SupplySession
    {
        private const string LeaseBoundaryFlag="-supply-secure-lease-boundary-proof";
        private const string LeaseBoundaryTag="[Secure lease boundary proof]";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartSecureLeaseBoundaryProof()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,LeaseBoundaryFlag);
            if(at<0)return;
            if(at+4>=args.Length||Application.platform!=RuntimePlatform.WindowsPlayer||
                (args[at+1]!="host"&&args[at+1]!="guest")||
                (args[at+2]!="expiry"&&args[at+2]!="host-close")||
                !ushort.TryParse(args[at+3],NumberStyles.None,CultureInfo.InvariantCulture,out ushort port)||port<1024){
                LeaseBoundaryFail("arguments");return;
            }
            var session=UnityEngine.Object.FindFirstObjectByType<SupplySession>();
            if(session==null){LeaseBoundaryFail("session not found");return;}
            session.StartCoroutine(session.RunSecureLeaseBoundary(args[at+1]=="host",args[at+2],port,args[at+4]));
        }

        private static void LeaseBoundaryFail(string stage)
        {
            Debug.LogError(LeaseBoundaryTag+" FAIL "+stage);
            Application.Quit(125);
        }

        private IEnumerator RunSecureLeaseBoundary(bool host,string kind,ushort port,string path)
        {
            yield return null;
            var transport=manager.NetworkConfig.NetworkTransport as UnityTransport;
            if(transport==null){LeaseBoundaryFail("transport unavailable");yield break;}
            if(!host){transport.ConnectTimeoutMS=350;transport.MaxConnectAttempts=12;}
            if(!StartSecureProofRoom(host,port,path)){
                LeaseBoundaryFail("secure fixture/start");yield break;
            }
            if(!SecureRoom||!transport.UseEncryption||transport.UseWebSockets){
                LeaseBoundaryFail("expected direct DTLS");yield break;
            }
            Debug.Log($"{LeaseBoundaryTag} {(host?"HOST":"GUEST")} START {kind}");
            if(host){
                Debug.Log($"{LeaseBoundaryTag} HOST LISTENING {kind} loopback");
                yield return LeaseBoundaryHost(kind);
            }else yield return LeaseBoundaryGuest(kind);
        }

        private IEnumerator LeaseBoundaryHost(string kind)
        {
            yield return ProofUntil(()=>MayStart,24);
            if(!MayStart){LeaseBoundaryFail("secure lobby");yield break;}
            BeginLan();
            const int seat=1;
            if(game==null||reservations==null||playerIds.Count!=2||
                !reservations.TryGetBinding(playerIds[seat],out var original)||original.Seat!=seat){
                LeaseBoundaryFail("original host binding");yield break;
            }
            var match=game;var ledger=reservations;
            yield return new WaitForSecondsRealtime(2f); // initial ticket and personalized snapshot
            if(kind=="host-close"){
                Leave();
                yield return ProofUntil(()=>!manager.IsListening&&!Online,6);
                if(manager.IsListening||Online||game!=null||reservations!=null||
                    ledger.GetState(seat,ResumeClock)!=LeaseState.Expired||ledger.TryGetBinding(original.TransportId,out _)){
                    LeaseBoundaryFail("host closure did not invalidate match and original binding");yield break;
                }
                Debug.Log(LeaseBoundaryTag+" HOST PASS host-close ledger revoked and listener stopped");
                yield return new WaitForSecondsRealtime(14f); // stay alive while guest proves refusal
                Application.Quit(0);yield break;
            }

            // Put the soon-absent seat at a normal active roll. Do not alter the clock,
            // reservation policy, actions, or the real 45-second grace.
            View.Active=seat;View.Phase=SupplyPhase.Roll;
            int beforeRoll=View.RollSerial;
            Schedule();Publish(true);
            manager.DisconnectClient(original.TransportId);
            yield return ProofUntil(()=>playerIds[seat]==ulong.MaxValue&&ledger.GetState(seat,ResumeClock)==LeaseState.Reserved,4);
            if(playerIds[seat]!=ulong.MaxValue||ledger.GetState(seat,ResumeClock)!=LeaseState.Reserved){
                LeaseBoundaryFail("lease was not reserved normally");yield break;
            }
            bool gameplayProgress=false;
            double expireUntil=ResumeClock+ReconnectGrace+5;
            while(ledger.GetState(seat,ResumeClock)==LeaseState.Reserved&&ResumeClock<expireUntil){
                gameplayProgress|=View.RollSerial>beforeRoll||View.Active!=seat||View.Phase!=SupplyPhase.Roll;
                if(!manager.IsListening||game!=match||ledger.TryGetBinding(original.TransportId,out _)){
                    LeaseBoundaryFail("host or lease changed while waiting");yield break;
                }
                yield return null;
            }
            if(ledger.GetState(seat,ResumeClock)!=LeaseState.Expired||!gameplayProgress||game!=match||!manager.IsListening){
                LeaseBoundaryFail("expiry or match progress");yield break;
            }
            Debug.Log(LeaseBoundaryTag+" HOST observed real expiry with gameplay progress");

            // No reserved seats means the normal server approval rejects the attempt
            // before a connected callback could fire. Observe the original callback's
            // decision, without changing its request, response, or membership state.
            var originalApproval=manager.ConnectionApprovalCallback;
            if(originalApproval==null||pinnedInvite==null){LeaseBoundaryFail("missing approval observer setup");yield break;}
            byte[] publicRoom=pinnedInvite.RoomId.ToByteArray();
            ulong attempted=ulong.MaxValue;
            bool observedDenial=false,unexpectedApproval=false;
            void ObserveApproval(NetworkManager.ConnectionApprovalRequest request,NetworkManager.ConnectionApprovalResponse response){
                originalApproval(request,response);
                var payload=request.Payload;
                if(payload==null||payload.Length!=17||payload[16]!=1||
                    request.ClientNetworkId==NetworkManager.ServerClientId)return;
                for(int i=0;i<16;i++)if(payload[i]!=publicRoom[i])return;
                attempted=request.ClientNetworkId;
                // Exactly what the original callback decided; never log approval payload.
                if(response.Approved||response.Pending)unexpectedApproval=true;
                else observedDenial=true;
            }
            manager.ConnectionApprovalCallback=ObserveApproval;
            double until=ResumeClock+13;
            try{
                while(!observedDenial&&!unexpectedApproval&&ResumeClock<until&&playerIds[seat]==ulong.MaxValue)
                    yield return null;
            }finally{
                manager.ConnectionApprovalCallback=originalApproval;
            }
            if(attempted==ulong.MaxValue||!observedDenial||unexpectedApproval||playerIds[seat]!=ulong.MaxValue||
                game!=match||!manager.IsListening||ledger.GetState(seat,ResumeClock)!=LeaseState.Expired||
                ledger.TryGetBinding(attempted,out _)||pendingResume.ContainsKey(attempted)){
                LeaseBoundaryFail("late resume was not denied by the live host approval");yield break;
            }
            Debug.Log(LeaseBoundaryTag+" HOST PASS expiry authoritative approval denied late resume, original match unstranded");
            yield return new WaitForSecondsRealtime(2f);
            Application.Quit(0);
        }

        private IEnumerator LeaseBoundaryGuest(string kind)
        {
            const int seat=1;
            yield return ProofUntil(SecureProofGuestLobbyReady,22);
            if(!SecureProofGuestLobbyReady()){LeaseBoundaryFail("guest secure lobby");yield break;}
            ReadyLobby(true);
            yield return ProofUntil(()=>SecureProofGuestSeat(seat),12);
            if(!SecureProofGuestSeat(seat)||string.IsNullOrEmpty(clientTicket.Secret)||pinnedInvite==null||
                string.IsNullOrEmpty(trustedFingerprint)){
                LeaseBoundaryFail("guest initial personalized lease");yield break;
            }

            // The expiry case needs a past-deadline request even though the real UI
            // correctly blocks it. Retain only the genuine original client credential
            // in this development-only coroutine, never in a snapshot or command line.
            var proofTicket=clientTicket;var proofInvite=pinnedInvite;string proofFingerprint=trustedFingerprint;
            yield return ProofUntil(()=>CanRejoin,12);
            if(!CanRejoin){LeaseBoundaryFail("lost host or peer did not leave retry state");yield break;}
            if(kind=="expiry"){
                if(localResumeUntil<=ResumeClock){LeaseBoundaryFail("missing real local lease");yield break;}
                double cutoff=localResumeUntil;
                while(ResumeClock<cutoff+2)yield return null;
                if(CanRejoin||TryRejoin()||Online||manager.IsListening||!string.IsNullOrEmpty(clientTicket.Secret)){
                    LeaseBoundaryFail("expired public rejoin path remained available");yield break;
                }
                Debug.Log(LeaseBoundaryTag+" GUEST observed expired UI and erased local ticket");
                var transport=(UnityTransport)manager.NetworkConfig.NetworkTransport;
                if(!RoomDtlsTransport.TryConfigureClient(transport,proofInvite,proofFingerprint,out _)){
                    LeaseBoundaryFail("past-deadline fixture reconfiguration");yield break;
                }
                pinnedInvite=proofInvite;trustedFingerprint=proofFingerprint;clientTicket=proofTicket;
                localResumeUntil=ResumeClock; // not a renewed lease; only the proof attempts the wire request.
                if(!StartSecureTransport(false,true,null)){
                    LeaseBoundaryFail("past-deadline secure request not started");yield break;
                }
            }else if(!TryRejoin()){
                LeaseBoundaryFail("host-close retry did not start");yield break;
            }

            double stop=ResumeClock+18;
            while((Online||manager.IsListening||manager.ShutdownInProgress)&&ResumeClock<stop){
                if(connectionEpoch!=0||LocalPlayer>=0||View.Players.Length!=0){
                    LeaseBoundaryFail("stale session received rebound lease or snapshot");yield break;
                }
                yield return null;
            }
            if(Online||manager.IsListening||manager.ShutdownInProgress||connectionEpoch!=0||LocalPlayer>=0||View.Players.Length!=0){
                LeaseBoundaryFail("failed retry did not return safely");yield break;
            }
            Debug.Log($"{LeaseBoundaryTag} GUEST PASS {kind} no resumed seat or personalized snapshot");
            Application.Quit(0);
        }
    }
}
#endif
