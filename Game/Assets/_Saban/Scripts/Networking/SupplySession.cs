using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Saban.Core;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Saban.Networking
{
    [RequireComponent(typeof(NetworkManager))]
    public sealed partial class SupplySession : MonoBehaviour
    {
        private const string Intent="saban.supply.intent.1", State="saban.supply.state.1";
        private readonly Dictionary<ulong,string> names=new Dictionary<ulong,string>();
        private readonly List<ulong> playerIds=new List<ulong>();
        private NetworkManager manager;
        private DirectIpConnectionProvider connection;
        private SupplyGame game;
        private bool registered, online, resetting, lastGuestConnected;
        private int lastPublished=-1;
        private static readonly bool Trace=Array.IndexOf(Environment.GetCommandLineArgs(),"-supply-smoke")>=0;
        public const double RollRevealDuration=1.36;
        private double nextStep, deadline;
        private int scheduledRollSerial;
        public SupplyView View {get;private set;}=new SupplyView();
        public int LocalPlayer {get;private set;}=-1;
        public string Status {get;private set;}="";
        public bool Online=>online;
        public bool IsHost=>online && manager.IsHost;
        public bool Hotseat {get;private set;}
        public bool MayStart=>IsHost && RoomSeats.Length>=2 && RoomSeats.Length<=Rules.Capacity && RoomSeats.All(x=>x.Ready) && View.Phase==SupplyPhase.Lobby;
        public int Seated=>IsHost&&!secureMode?manager.ConnectedClientsIds.Count:names.Count;
        public event Action Changed;

        private void Awake(){
            manager=GetComponent<NetworkManager>();
            var transport=GetComponent<NetworkTransport>() ?? DirectIpConnectionProvider.CreateTransport(gameObject);
            manager.NetworkConfig=new NetworkConfig {
                NetworkTransport=transport, EnableSceneManagement=false, ConnectionApproval=true, ProtocolVersion=133
            };
            connection=new DirectIpConnectionProvider(manager,transport);
            manager.ConnectionApprovalCallback=Approve;
            manager.OnClientConnectedCallback+=Connected;
            manager.OnClientDisconnectCallback+=Disconnected;
        }
        public bool StartLan(bool host,string address,string port,string name){
            if(manager.IsListening || manager.ShutdownInProgress) return false;
            if(!connection.TryConfigure(host,host?"127.0.0.1":address,port)){
                Status="Kiểm tra địa chỉ IPv4 và cổng.";Changed?.Invoke();return false;
            }
            if(manager.NetworkConfig.NetworkTransport is UnityTransport transport)transport.UseEncryption=false;
            ResetReconnect(false);
            names.Clear();playerIds.Clear();ResetRoom();game=null;View=new SupplyView();LocalPlayer=-1;Hotseat=false;
            lastGuestConnected=false;lastPublished=-1;
            name=CleanName(name);
            online=true;
            if(host) names[NetworkManager.ServerClientId]=name;
            roomPort=port;
            bool ok=connection.Start(host,Encoding.UTF8.GetBytes(name));
            if(!ok){online=false;names.Clear();Status="Không mở được kết nối.";Changed?.Invoke();return false;}
            Register();
            Status=host?$"IP: {LanLabels()} · Cổng {port}\nCần ít nhất hai người.":"Đang kết nối…";
            Changed?.Invoke();
            return true;
        }
        private static string LanLabels(){
            try{var v=System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName()).Where(ip=>ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(ip) && !ip.ToString().StartsWith("169.254.",StringComparison.Ordinal)).Select(x=>x.ToString()).Distinct().Take(2).ToArray();return v.Length==0?"127.0.0.1":string.Join(" / ",v);}catch(System.Net.Sockets.SocketException){return "127.0.0.1";}
        }
        private static string CleanName(string name){
            if(string.IsNullOrWhiteSpace(name))return "Dân công";
            name=new string(name.Trim().Where(c=>!char.IsControl(c) && c!='<' && c!='>').Take(18).ToArray());
            return string.IsNullOrWhiteSpace(name)?"Dân công":name;
        }
        private void Register(){
            if(manager.CustomMessagingManager==null)return;
            manager.CustomMessagingManager.RegisterNamedMessageHandler(Intent,OnIntent);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(State,OnState);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(LobbyIntent,OnLobbyIntent);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(ParallelIntent,OnParallelIntent);
            RegisterResume();
            registered=true;
        }
        private void Approve(NetworkManager.ConnectionApprovalRequest request,NetworkManager.ConnectionApprovalResponse response){
            response.CreatePlayerObject=false;response.Pending=false;
            ulong id=request.ClientNetworkId;
            if(id==NetworkManager.ServerClientId){response.Approved=true;return;}
            if(secureMode){
                response.Approved=ApproveSecure(id,request.Payload);
                if(!response.Approved)response.Reason="Phòng không nhận kết nối này.";
                return;
            }
            if(game!=null||names.Count>=Rules.Capacity||request.Payload==null||request.Payload.Length>72){
                response.Approved=false;response.Reason=game!=null?"Trận đang diễn ra.":"Phòng đủ người hoặc tên không hợp lệ.";return;
            }
            names[id]=CleanName(Encoding.UTF8.GetString(request.Payload));
            Debug.Log($"[Supply LAN] Approved id={id}");
            response.Approved=true;
        }
        private void Connected(ulong id){
            Debug.Log($"[Supply LAN] Connected id={id} server={manager.IsServer}");
            if(!manager.IsServer){
                if(id==manager.LocalClientId){if(BeginClientResume())return;lastGuestConnected=true;Status="Đã vào phòng. Chờ chủ phòng bắt đầu.";Changed?.Invoke();}
                return;
            }
            Publish(true);
        }
        private void Disconnected(ulong id){
            if(resetting||!online)return;
            if(!manager.IsServer || id==NetworkManager.ServerClientId){
                string reason=manager.DisconnectReason;
                if(leavePending){ResetLocal("");return;}
                PreserveGuestLease();
                bool saved=localResumeUntil>ResumeClock&&!string.IsNullOrEmpty(clientTicket.Secret);
                ResetLocal(saved?"Mất kết nối. Có thể vào lại chỗ cũ.":string.IsNullOrWhiteSpace(reason)?
                    (lastGuestConnected?"Chủ phòng đã rời.":"Không kết nối được với chủ phòng."):reason,saved);
                return;
            }
            if(pendingResume.Remove(id))return;
            IsolateSeat(id,false);
            Publish(true);
        }
        public void Leave(){
            if(leavePending||StartLeaveHandshake())return;
            CompleteLeave();
        }
        private void ResetLocal(string message,bool preserveResume=false){
            ResetReconnect(preserveResume);
            online=false;Hotseat=false;registered=false;names.Clear();playerIds.Clear();game=null;
            ResetRoom();View=new SupplyView();LocalPlayer=-1;Status=message;Changed?.Invoke();
        }
        public void Practice(string localName,int count,bool hotseat,SupplyRoomRules rules=null,int chosen=-1){
            if(online||manager.ShutdownInProgress)return;
            count=Mathf.Clamp(count,2,(rules??new SupplyRoomRules()).Capacity);
            Hotseat=hotseat; LocalPlayer=0;
            var ids=new string[count];var humans=new bool[count];
            for(int i=0;i<count;i++){ids[i]=i==0?CleanName(localName):hotseat?$"Người {i+1}":$"Máy {i}";humans[i]=hotseat||i==0;}
            int[] characters=chosen<0?null:Enumerable.Range(0,count).Select(i=>(chosen+i)%SupplyRoomRules.CharacterCount).ToArray();
            NewGame(ids,humans,rules,characters);
        }
        public void BeginLan(){
            if(!MayStart)return;
            playerIds.Clear();playerIds.AddRange(manager.ConnectedClientsIds.Where(id=>names.ContainsKey(id)).OrderBy(id=>id));
            if(playerIds.Count<2||playerIds.Count>Rules.Capacity)return;
            var list=playerIds.Select(id=>names[id]).ToArray();
            var humans=Enumerable.Repeat(true,list.Length).ToArray();
            if(!IssueReconnectTickets()){
                playerIds.Clear();ReconnectStatus("Không cấp được chỗ bảo mật. Thử lại.");return;
            }
            LocalPlayer=playerIds.IndexOf(manager.LocalClientId);
            NewGame(list,humans,Rules,RoomSeats.Select(x=>x.Character).ToArray());
            Debug.Log($"[Supply LAN] Start players={list.Length}");
        }
        public void PrepareItemProof(string mode){
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-supply-item-proof")<0||online)return;
            Hotseat=false;LocalPlayer=0;
            bool rollGift=mode=="roll-reveal"||mode=="gift"||mode=="gift-auto";
            bool hazard=mode=="hazard"||mode=="hazard-home",strategy=mode=="strategy";
            game=new SupplyGame(1954,()=>strategy?3:hazard?1:rollGift?2:4,(min,max)=>rollGift?0:1);
            if(rollGift||hazard||strategy)game.Start(new[]{"Tài","An"},new[]{true,true});
            else game.Start(new[]{"Tài","An","Bình","Châu","Dung","Giang"},new[]{true,true,true,true,true,true});
            View=game.View;scheduledRollSerial=0;
            View.Round=3;
            View.RuntimeFolk=mode=="mini"||mode=="mini-ready";
            if(mode=="mini"||mode=="mini-ready"||mode=="flight"){
                View.Active=View.Players.Length-1;View.Phase=SupplyPhase.Action;
                game.Command(View.Active,SupplyMove.End);
                if(mode=="flight"){
                    for(int i=0;i<View.Players.Length;i++){
                        game.MiniReady(i,i*4+1);
                        game.PressMini(i,View.MiniStart+SupplyGame.MiniDuration*(i==0?View.MiniTarget:.11));
                    }
                    View.Phase=SupplyPhase.Action;
                    game.Command(0,SupplyMove.OpenBox);
                }
            }else if(strategy){
                View.Players[0].Node=4;
            }else if(hazard){
                View.Players[0].Node=5;View.Players[0].Health=mode=="hazard-home"?1:4;
            }else if(rollGift){
                View.Phase=SupplyPhase.Roll;
            }else if(mode=="trap"){
                View.Phase=SupplyPhase.Action;View.Players[0].Node=2;View.Players[0].Item=SupplyItem.Sand;
                game.Command(0,SupplyMove.PlaceSand);
            }else{
                View.Phase=SupplyPhase.Action;View.Players[0].Node=31;View.Players[0].Item=SupplyItem.Pull;
                View.Players[1].Node=13;game.View.LastTo=31;
            }
            lastPublished=-1;Schedule();Publish(true);
        }

        public void PrepareFolkProof(int round){
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-supply-folk-ui")<0||online)return;
            Practice("Tài",2,false,new SupplyRoomRules{MiniOnly=true,Rounds=5},0);
            if(game==null)return;
            View.Round=Mathf.Clamp(round,1,5);Publish(true);
        }
        public void PrepareTideProof(bool high){
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-supply-bach-tide-proof")<0||online)return;
            LocalPlayer=0;Hotseat=false;
            game=new SupplyGame(1954,()=>3);
            game.Start(new[]{"Tài","An"},new[]{true,true},
                new SupplyRoomRules{Map=SupplyRoomRules.BachDangMap,Rounds=5},new[]{0,3},true);
            View=game.View;
            View.Round=high?1:2;
            View.Players[0].Node=high?13:33;
            View.Players[1].Node=high?14:34;
            View.Players[0].CargoKinds=4;View.Players[0].Cargo=1;
            if(!game.Command(0,SupplyMove.Roll)||View.Phase!=SupplyPhase.Fork)
                throw new InvalidOperationException("Tide proof must start at an open gate.");
            scheduledRollSerial=View.RollSerial;
            lastPublished=-1;Schedule();Publish(true);
        }

        public void PrepareQuangProof(bool rain){
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-supply-quang-weather-proof")<0||online)return;
            LocalPlayer=0;Hotseat=false;
            game=new SupplyGame(1954,()=>3);
            game.Start(new[]{"Tài","An"},new[]{true,true},
                new SupplyRoomRules{Map=SupplyRoomRules.QuangTriMap,Rounds=8},new[]{0,3},true);
            View=game.View;
            View.Round=rain?3:2;
            View.Players[0].Node=12;View.Players[1].Node=13;
            View.Players[0].ArchiveKinds=4;
            if(!rain&&(!game.Command(0,SupplyMove.Roll)||View.Phase!=SupplyPhase.Fork))
                throw new InvalidOperationException("The dry Quang Tri shortcut should be open.");
            scheduledRollSerial=View.RollSerial;
            lastPublished=-1;Schedule();Publish(true);
        }

        public void PrepareCuChiProof(int round){
            var args=Environment.GetCommandLineArgs();
            if((Array.IndexOf(args,"-supply-cuchi-spotlight-proof")<0&&Array.IndexOf(args,"-supply-cuchi-fork-proof")<0)||online)return;
            LocalPlayer=0;Hotseat=false;
            game=new SupplyGame(1967,()=>3);
            game.Start(new[]{"Tài","An","Bình","Châu","Dung","Giang"},new[]{true,true,true,true,true,true},
                new SupplyRoomRules{Map=SupplyRoomRules.CuChiMap,Rounds=9},new[]{0,3,2,4,5,1},true);
            View=game.View;
            View.Round=Mathf.Clamp(round,1,3);
            View.SpotlightMask=SupplyRoomRules.SpotlightForRound(View.Round);
            int lit=Enumerable.Range(0,SupplyMap.CellCount).First(i=>
                (SupplyRoomRules.DeskTheme(View.MapId,i)&View.SpotlightMask)!=0);
            View.Players[0].Node=lit;View.Players[0].ArchiveKinds=7;
            View.Players[1].Delivered=1;View.Players[1].LampMarks=1;View.Delivered=1;
            View.Phase=SupplyPhase.Action;
            if(!game.CanAct(0,SupplyMove.Deliver))throw new InvalidOperationException("A lit desk must accept a completed set.");
            scheduledRollSerial=View.RollSerial;
            lastPublished=-1;Schedule();Publish(true);
        }

        public void PrepareCuChiForkProof(int origin){
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-supply-cuchi-fork-proof")<0||online)return;
            PrepareCuChiProof(1);
            if(origin<0||origin>=SupplyMap.CellCount||View.Next(origin).Length<2)
                throw new InvalidOperationException("The fork proof requires a valid junction.");
            View.Players[0].Node=origin;View.Players[1].Node=View.Next(origin)[0];
            View.Phase=SupplyPhase.Roll;
            if(!game.Command(0,SupplyMove.Roll)||View.Phase!=SupplyPhase.Fork)
                throw new InvalidOperationException("A valid junction must offer more than one exit.");
            scheduledRollSerial=View.RollSerial;
            lastPublished=-1;Schedule();Publish(true);
        }

        private void NewGame(string[] list,bool[] humans,SupplyRoomRules rules=null,int[] characters=null){
            ResetParallelClient();
            var args=Environment.GetCommandLineArgs();
            bool legacyProof=Array.IndexOf(args,"-supply-lobby-config-proof")>=0||
                Array.IndexOf(args,"-supply-folk-ui")>=0||Array.IndexOf(args,"-supply-minionly-proof")>=0;
            bool parallel=rules?.MiniOnly==true&&!Hotseat&&!legacyProof;
            game=new SupplyGame(Guid.NewGuid().GetHashCode());
            bool readyProof=Array.IndexOf(args,"-supply-mini-wait-proof")>=0;
            bool wait=readyProof||(!legacyProof&&!Array.Exists(args,a=>a.StartsWith("-supply-",StringComparison.Ordinal)&&
                (a.EndsWith("-proof",StringComparison.Ordinal)||a=="-supply-proof"||a=="-supply-smoke")));
            game.Start(list,humans,rules,characters,true,parallel,wait);
            if(parallel)game.TickParallel(MatchClock);
            View=game.View;scheduledRollSerial=0;Status="";lastPublished=-1; Schedule();Publish(true);
        }
        public bool LocalTurn=>!View.ParallelMini&&View.Phase!=SupplyPhase.Lobby && View.Phase!=SupplyPhase.Finished &&
            (Hotseat || (LocalPlayer==View.Active));
        private double MatchClock => online&&manager.IsListening?manager.ServerTime.Time:Time.unscaledTimeAsDouble;
        public double RollRevealLeft=>View.RollUntil-MatchClock;
        public bool ShowingRoll=>View.Roll>0&&(View.Phase==SupplyPhase.Walking||View.Phase==SupplyPhase.Fork)&&RollRevealLeft>0;
        public double MiniElapsed=>View.MiniStart<0?-1:MatchClock-View.MiniStart;
        public float MiniProgress=>View.MiniStart<0?-1f:(float)(MiniElapsed/Math.Max(.01,View.CurrentMiniDuration));
        private bool Dispatch(int seat,SupplyMove move,int arg)=>!ShowingRoll&&(move switch{
            SupplyMove.MiniReady=>game.MiniReady(seat,MatchClock),
            SupplyMove.MiniPress=>game.PressMini(seat,MatchClock,arg),
            _=>game.Command(seat,move,arg)
        });
        public bool CanUseOn(int target){
            if(!LocalTurn||target<0||target>=View.Players.Length)return false;
            return game!=null ? (game.Targets(View.Active)&(1<<target))!=0 : (View.PrivateTargetMask & (1<<target))!=0;
        }
        public int PullSpot(int target){
            if(!LocalTurn||target<0||target>=View.Players.Length)return -1;
            var choices=game!=null?game.GetPullPreview(View.Active):View.PrivatePull;
            return choices!=null&&target<choices.Length?choices[target]:-1;
        }

        public int MiniWaitingSeat{
            get{
                if(!Hotseat)return LocalPlayer;
                for(int i=0;i<View.MiniReadySeats.Length;i++)
                    if(!View.MiniReadySeats[i]&&!View.MiniAbsentSeats[i])return i;
                return -1;
            }
        }

        public void Act(SupplyMove move,int arg=0){
            bool waiting=View.Phase==SupplyPhase.MiniWaiting&&move==SupplyMove.MiniReady;
            if((!waiting&&(View.ParallelMini||!LocalTurn))||ShowingRoll||leavePending)return;
            if(game!=null){
                if(Dispatch(waiting?MiniWaitingSeat:Hotseat?View.Active:LocalPlayer,move,arg)){Schedule();Publish();}
                return;
            }
            if(!online||!manager.IsConnectedClient||!registered)return;
            if(secureMode&&connectionEpoch==0)return;
            using var writer=new FastBufferWriter(secureMode?28:12,Allocator.Temp);
            writer.WriteValueSafe((int)move);writer.WriteValueSafe(arg);writer.WriteValueSafe(waiting?View.MiniId:View.Revision);
            WriteIntentLease(writer);
            manager.CustomMessagingManager.SendNamedMessage(Intent,NetworkManager.ServerClientId,writer,NetworkDelivery.ReliableSequenced);
        }
        private void OnIntent(ulong id,FastBufferReader reader){
            if(!manager.IsServer||game==null||reader.Length-reader.Position!=(secureMode?28:12))return;
            reader.ReadValueSafe(out int move);reader.ReadValueSafe(out int arg);reader.ReadValueSafe(out int version);
            bool waiting=View.Phase==SupplyPhase.MiniWaiting&&move==(int)SupplyMove.MiniReady;
            int current=waiting?View.MiniId:View.Revision;
            if((!waiting&&(View.ParallelMini||View.Phase==SupplyPhase.MiniWaiting))||move<0||move>(int)SupplyMove.ClaimGift||version!=current||
                !ValidateIntentLease(id,reader,(ulong)version,(ulong)current,out int player)||
                player<0||player>=View.Players.Length||!View.Players[player].Human)return;
            if(Dispatch(player,(SupplyMove)move,arg)){
                if(Trace && (SupplyMove)move==SupplyMove.MiniPress)Debug.Log($"[Supply LAN] Minigame input seat={player}");
                if(Trace && (SupplyMove)move==SupplyMove.Roll)Debug.Log($"[Supply LAN] received roll seat={player} round={View.Round}");
                Schedule();Publish();
            }
        }
        private void Publish(bool force=false){
            if(!force && View.Revision==lastPublished)return;
            lastPublished=View.Revision;
            if(View.Phase==SupplyPhase.Lobby)UpdateRoom();
            if(online&&manager.IsServer&&registered){
                foreach(ulong id in manager.ConnectedClientsIds){
                    if(id==manager.LocalClientId)continue;
                    int seat=ConnectedSeat(id);
                    if(secureMode&&(!names.ContainsKey(id)||(game!=null&&seat<0)))continue;
                    var packet=new Payload{Seat=seat,Counting=names.Count,View=game!=null?game.ViewFor(seat):View,Rules=Rules,Seats=RoomSeats};
                    using var writer=new FastBufferWriter(8192,Allocator.Temp);
                    writer.WriteValueSafe(JsonUtility.ToJson(packet));
                    manager.CustomMessagingManager.SendNamedMessage(State,id,writer,NetworkDelivery.ReliableFragmentedSequenced);
                }
            }
            Changed?.Invoke();
        }
        [Serializable] private sealed class Payload{public int Seat,Counting;public SupplyView View;public SupplyRoomRules Rules;public SupplyRoomSeat[] Seats;}
        private void OnState(ulong id,FastBufferReader reader){
            if(manager.IsServer||tryingResume||leavePending||id!=NetworkManager.ServerClientId||reader.Length-reader.Position<4||reader.Length-reader.Position>8192)return;
            reader.ReadValueSafe(out string raw);
            Payload packet;
            try{packet=JsonUtility.FromJson<Payload>(raw);}catch(ArgumentException){return;}
            if(packet?.View==null||packet.View.Players==null)return;
            if(secureMode&&packet.View.Phase!=SupplyPhase.Lobby&&
                (connectionEpoch==0||packet.Seat!=clientTicket.Seat))return;
            var receivedRules=(packet.Rules??new SupplyRoomRules()).Copy();
            int capacity=receivedRules.Capacity;
            if(packet.View.Players.Length>capacity||(packet.Seats?.Length??0)>capacity||
               packet.Counting<0||packet.Counting>capacity)return;
            var incoming=packet.View;
            if(incoming.ArchiveWinnerMask<0||incoming.ArchiveWinnerMask>63||incoming.SpotlightMask<0||incoming.SpotlightMask>7)return;
            if(incoming.MapId<0||incoming.MapId>=SupplyRoomRules.MapCount||(incoming.DeliveredKinds&~7)!=0||
               (incoming.ParallelMini&&(!incoming.MiniOnly||!receivedRules.MiniOnly)))return;
            if(incoming.Phase!=SupplyPhase.Lobby &&
                (packet.Rules==null||packet.Rules.Map!=incoming.MapId||packet.Rules.MiniOnly!=incoming.MiniOnly||incoming.Players.Length<2||
                incoming.Active<0||incoming.Active>=incoming.Players.Length||
                incoming.Players.Any(p=>p==null||p.Node<0||p.Node>=SupplyMap.CellCount||p.LampMarks<0||p.LampMarks>SupplyRoomRules.MaxRounds||((p.CargoKinds|p.ArchiveKinds)&~7)!=0)))return;
            if(Trace){
                var pv=packet.View;
                bool allowed=packet.Seat==pv.Active&&!pv.ParallelMini&&pv.Phase!=SupplyPhase.MiniWaiting&&pv.Phase!=SupplyPhase.Lobby&&pv.Phase!=SupplyPhase.Finished;
                for(int i=0;i<pv.Players.Length;i++){
                    var p=pv.Players[i];
                    if((!allowed||i!=packet.Seat)&&(p.Item!=SupplyItem.None||p.Cargo!=0||p.CargoKinds!=0||p.ArchiveKinds!=0||p.Health!=0||p.Slow!=0||p.Immunity!=0||p.HasBox||p.Offer!=SupplyItem.None||(p.Gifts!=null&&p.Gifts.Length>0))){
                        Debug.LogError("[Supply LAN] PRIVATE FIELD LEAK");Application.Quit(46);return;
                    }
                }
                if(!allowed&&(pv.PrivateTargetMask!=0||(pv.PrivatePull!=null&&pv.PrivatePull.Length>0))){Application.Quit(47);return;}
            }
            Rules=receivedRules;RoomSeats=packet.Seats??Array.Empty<SupplyRoomSeat>();
            View=packet.View;LocalPlayer=packet.Seat;
            Status=View.Phase==SupplyPhase.Lobby?$"{packet.Counting}/{capacity} người. Chờ chủ phòng bắt đầu.":"";
            Changed?.Invoke();
        }
        private void Schedule(){
            double now=Time.unscaledTimeAsDouble;
            if(View.RollSerial!=scheduledRollSerial){
                scheduledRollSerial=View.RollSerial;
                View.RollUntil=MatchClock+RollRevealDuration;
                nextStep=now+RollRevealDuration;
            }else{
                bool reward=View.Phase==SupplyPhase.Action&&View.Tile(View.Players[View.Active].Node)==SupplyTile.Tools;
                nextStep=now+(View.RescuePending ? 1.17 : reward ? 1.6 : View.Phase==SupplyPhase.Action ? .75 : View.Phase==SupplyPhase.Walking ? .42 : .21);
            }
            deadline=now+28;
        }
        private void Update(){
            TickReconnect();
            if(game==null||!(!online||manager.IsServer))return;
            if(View.Phase==SupplyPhase.Lobby||View.Phase==SupplyPhase.Finished)return;
            if(View.Phase==SupplyPhase.MiniWaiting){
                if(game.TickMiniWaiting()){Schedule();Publish();}
                return;
            }
            if(View.ParallelMini){
                UpdateParallelState();
                return;
            }
            var now=Time.unscaledTimeAsDouble;
            if(now<nextStep||ShowingRoll)return;
            if(TryProgressAbsentFork(now))return;
            if(View.Phase==SupplyPhase.Minigame){
                if(!View.Players[View.Active].Human){game.Bot();Schedule();Publish();return;}
                if(View.RequireMiniReady&&View.MiniStart<0){game.MiniReady(View.Active,MatchClock);Schedule();Publish();return;}
                if(View.MiniStart>=0 && MiniProgress>1.10f || online&&View.MiniStart<0&&now>=deadline){
                    game.SkipMini();Schedule();Publish();
                }
                return;
            }
            if(View.Phase==SupplyPhase.Walking){game.StepAutomatic();Schedule();Publish();return;}
            if(View.Phase==SupplyPhase.Action && !game.HasLandingChoice()){game.Command(View.Active,SupplyMove.End);Schedule();Publish();return;}
            if(!View.Players[View.Active].Human || (online && now>=deadline && View.Phase==SupplyPhase.Action)){game.Bot();Schedule();Publish();}
        }
    }
}
