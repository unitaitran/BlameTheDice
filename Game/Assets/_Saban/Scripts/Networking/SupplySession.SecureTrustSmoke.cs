#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using Saban.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Saban.Networking
{
    public sealed partial class SupplySession
    {
        private const string TrustSmokeFlag="-supply-secure-trust-proof";
        private const string TrustSmokeMarker="[Secure trust proof]";
        private const string TrustSmokeName="blame-dice-fixture.invalid";
        private static readonly Guid TrustSmokeRoom=new Guid("3ac85916-426c-4b84-b422-7d031ce94819");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartSecureTrustSmoke()
        {
            var argv=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(argv,TrustSmokeFlag);
            if(at<0)return;
            if(at+4>=argv.Length||Application.platform!=RuntimePlatform.WindowsPlayer||
                (argv[at+1]!="host"&&argv[at+1]!="guest")||!TrustSmokeKnownCase(argv[at+2])||
                !ushort.TryParse(argv[at+3],NumberStyles.None,CultureInfo.InvariantCulture,out ushort port)||port<1024){
                TrustSmokeFail("arguments");return;
            }
            var session=UnityEngine.Object.FindFirstObjectByType<SupplySession>();
            if(session==null){TrustSmokeFail("session");return;}
            session.StartCoroutine(session.RunSecureTrustSmoke(argv[at+1]=="host",argv[at+2],port,argv[at+4]));
        }

        private static bool TrustSmokeKnownCase(string kind)=>kind is "valid" or "wrong-ca" or "wrong-name" or "secure-to-plain" or "plain-to-secure";

        private static void TrustSmokeFail(string stage)
        {
            Debug.LogError(TrustSmokeMarker+" FAIL "+stage);
            Application.Quit(124);
        }

        private bool TrustSmokeStart(bool host,string kind,ushort port,string fixture)
        {
            if((host&&kind=="secure-to-plain")||(!host&&kind=="plain-to-secure"))
                return StartLan(host,"127.0.0.1",port.ToString(CultureInfo.InvariantCulture),host?"Trust Host":"Trust Guest");

            try{
                string authority=File.ReadAllText(Path.Combine(fixture,!host&&kind=="wrong-ca"?"other-ca.pem":"lab-ca.pem"));
                string dns=!host&&kind=="wrong-name"?"wrong-blame-dice-fixture.invalid":TrustSmokeName;
                if(!RoomTrustInvite.TryCreate(TrustSmokeRoom,"127.0.0.1",port,dns,authority,out var invite))
                    return false;
                // Fingerprint is from a trusted local lab fixture in all test cases, including
                // wrong-CA/name. That lets those cases reach native TLS rather than fail invite parsing.
                return host?HostSecuredLan(invite.Encode(),File.ReadAllText(Path.Combine(fixture,"lab-server.pem")),
                    File.ReadAllText(Path.Combine(fixture,"lab-server-key.pem")),"Trust Host","127.0.0.1"):
                    JoinSecuredLan(invite.Encode(),invite.Fingerprint,"Trust Guest");
            }catch(Exception){
                return false; // Never log PEM or tickets.
            }
        }

        private IEnumerator RunSecureTrustSmoke(bool host,string kind,ushort port,string fixture)
        {
            yield return null;
            var transport=manager.NetworkConfig.NetworkTransport as UnityTransport;
            if(transport==null){TrustSmokeFail("transport unavailable");yield break;}
            if(!host){transport.ConnectTimeoutMS=350;transport.MaxConnectAttempts=12;}
            bool connected=false,disconnected=false;
            void ConnectedObserved(ulong id){
                if(!host||id!=NetworkManager.ServerClientId)connected=true;
            }
            void DisconnectedObserved(ulong id){
                if(!host||id!=NetworkManager.ServerClientId)disconnected=true;
            }
            manager.OnClientConnectedCallback+=ConnectedObserved;
            manager.OnClientDisconnectCallback+=DisconnectedObserved;
            if(!TrustSmokeStart(host,kind,port,fixture)){
                TrustSmokeFail("fixture/configuration or connection did not start");yield break;
            }
            bool expectedDtls=!(host&&kind=="secure-to-plain"||!host&&kind=="plain-to-secure");
            if(transport.UseEncryption!=expectedDtls||transport.UseWebSockets||SecureRoom!=expectedDtls){
                TrustSmokeFail("expected direct transport mode");yield break;
            }
            string role=host?"HOST":"GUEST";
            Debug.Log($"{TrustSmokeMarker} {role} START {kind} mode={(expectedDtls?"DTLS":"plain")}");
            if(host)Debug.Log($"{TrustSmokeMarker} HOST LISTENING {kind} loopback");

            if(kind=="valid"){
                double until=Time.realtimeSinceStartupAsDouble+20;
                if(host){
                    while(!MayStart&&Time.realtimeSinceStartupAsDouble<until)yield return null;
                    if(!MayStart||!connected){TrustSmokeFail("valid authenticated lobby");yield break;}
                    BeginLan();
                    if(game==null||View.Players.Length!=2||reservations==null||playerIds.Count!=2||
                        !reservations.TryGetBinding(playerIds[1],out var binding)||binding.Seat!=1){
                        TrustSmokeFail("valid host lease");yield break;
                    }
                }else{
                    while((!manager.IsConnectedClient||RoomSeats.Length!=2)&&Time.realtimeSinceStartupAsDouble<until)yield return null;
                    if(!manager.IsConnectedClient||!connected||RoomSeats.Length!=2){TrustSmokeFail("valid client lobby");yield break;}
                    ReadyLobby(true);
                    while((connectionEpoch==0||LocalPlayer!=1||View.Phase!=SupplyPhase.Roll)&&Time.realtimeSinceStartupAsDouble<until)yield return null;
                    if(connectionEpoch==0||LocalPlayer!=1||View.Phase!=SupplyPhase.Roll||string.IsNullOrEmpty(clientTicket.Secret)){
                        TrustSmokeFail("valid client lease");yield break;
                    }
                }
                Debug.Log($"{TrustSmokeMarker} {role} PASS valid authenticated lobby and seat lease");
                yield return new WaitForSecondsRealtime(host?3f:0.6f);
            }else{
                // Host stays open beyond the guest's bounded connection attempt. Counterparts
                // monitor callbacks and state for the whole interval, not just final state.
                double until=Time.realtimeSinceStartupAsDouble+(host?14:9);
                while(Time.realtimeSinceStartupAsDouble<until){
                    if(connected||
                        (host?(names.Count!=1||reservations!=null||game!=null):
                            (manager.IsConnectedClient||connectionEpoch!=0||!string.IsNullOrEmpty(clientTicket.Secret)||
                                LocalPlayer>=0||View.Players.Length!=0||CanRejoin||RoomSeats.Length!=0))){
                        TrustSmokeFail("unexpected authenticated connection, personalized snapshot or lease");yield break;
                    }
                    if(!host&&disconnected)break;
                    if(transport.UseEncryption!=expectedDtls){TrustSmokeFail("transport downgraded");yield break;}
                    yield return null;
                }
                if(host&&!manager.IsListening||!host&&!disconnected){
                    TrustSmokeFail("no definitive rejection or host stopped listening");yield break;
                }
                Debug.Log($"{TrustSmokeMarker} {role} PASS {kind} rejected no connection, no snapshot, no lease, no downgrade");
            }
            manager.OnClientConnectedCallback-=ConnectedObserved;
            manager.OnClientDisconnectCallback-=DisconnectedObserved;
            Application.Quit(0);
        }
    }
}
#endif
