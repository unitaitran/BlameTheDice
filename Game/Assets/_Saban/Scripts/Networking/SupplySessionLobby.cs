using System;
using System.Collections.Generic;
using System.Linq;
using Saban.Core;
using Unity.Collections;
using Unity.Netcode;

namespace Saban.Networking
{
    [Serializable] public sealed class SupplyRoomSeat
    {
        public ulong Client;
        public string Name;
        public int Character;
        public bool Ready;
    }

    public sealed partial class SupplySession
    {
        private const string LobbyIntent="saban.supply.lobby.intent.2";
        private readonly Dictionary<ulong,int> avatar=new();
        private readonly HashSet<ulong> ready=new();
        public SupplyRoomRules Rules{get;private set;}=new();
        public SupplyRoomSeat[] RoomSeats{get;private set;}=Array.Empty<SupplyRoomSeat>();
        public bool ConnectedToRoom=>IsHost||(online&&lastGuestConnected);
        public ulong RoomLocalId=>manager.LocalClientId;
        public string RoomAddress=>IsHost?$"IP: {LanLabels()} · {roomPort}":"";
        private string roomPort="7788";
        private void ResetRoom(){
            ResetParallelClient();
            avatar.Clear();ready.Clear();
            Rules=new SupplyRoomRules();
            RoomSeats=Array.Empty<SupplyRoomSeat>();
        }
        private void UpdateRoom(){
            if(!IsHost)return;
            RoomSeats=manager.ConnectedClientsIds.Where(names.ContainsKey).OrderBy(x=>x)
                .Select((id,i)=>new SupplyRoomSeat{Client=id,Name=names[id],
                    Character=avatar.TryGetValue(id,out int skin)?skin:i%SupplyRoomRules.CharacterCount,
                    Ready=id==NetworkManager.ServerClientId||ready.Contains(id)}).ToArray();
        }
        public void PickCharacter(int skin)=>SendLobby(0,skin);
        public void ReadyLobby(bool next)=>SendLobby(1,next?1:0);
        public void SetLobbyMap(int map)=>SendLobby(2,map);
        public void SetLobbyRounds(int count)=>SendLobby(3,count);
        public void SetLobbyMode(bool mini)=>SendLobby(4,mini?1:0);
        private void SendLobby(int kind,int value){
            if(!ConnectedToRoom||View.Phase!=SupplyPhase.Lobby)return;
            if(IsHost){ApplyLobby(manager.LocalClientId,kind,value);return;}
            if(manager.CustomMessagingManager==null)return;
            using var w=new FastBufferWriter(8,Allocator.Temp);
            w.WriteValueSafe(kind);w.WriteValueSafe(value);
            manager.CustomMessagingManager.SendNamedMessage(LobbyIntent,NetworkManager.ServerClientId,w,NetworkDelivery.Reliable);
        }
        private void OnLobbyIntent(ulong client,FastBufferReader r){
            if(!IsHost||r.Length-r.Position!=8)return;
            r.ReadValueSafe(out int kind);r.ReadValueSafe(out int value);
            ApplyLobby(client,kind,value);
        }
        private void ApplyLobby(ulong client,int kind,int value){
            if(!IsHost||game!=null||View.Phase!=SupplyPhase.Lobby||!names.ContainsKey(client)||
               !manager.ConnectedClientsIds.Contains(client))return;
            switch(kind){
                case 0:
                    if(value<0||value>=SupplyRoomRules.CharacterCount)return;
                    avatar[client]=value;ready.Remove(client);break;
                case 1:
                    if(value==1)ready.Add(client);else if(value==0)ready.Remove(client);else return;break;
                case 2:
                    if(client!=NetworkManager.ServerClientId||value<0||value>=SupplyRoomRules.MapCount)return;
                    Rules.Map=value;ready.Clear();break;
                case 3:
                    if(client!=NetworkManager.ServerClientId||value<SupplyRoomRules.MinRounds||value>SupplyRoomRules.MaxRounds)return;
                    Rules.Rounds=value;ready.Clear();break;
                case 4:
                    if(client!=NetworkManager.ServerClientId||(value!=0&&value!=1))return;
                    if(value==0&&names.Count>SupplyRoomRules.BoardCapacity){
                        Status="Sa bàn tối đa 6 người. Giảm số người hoặc tiếp tục Chỉ minigame.";
                        Changed?.Invoke();return;
                    }
                    Rules.MiniOnly=value==1;ready.Clear();break;
                default:return;
            }
            Publish(true);
        }
        public string FriendlyStatus(string reason){
            if(string.IsNullOrWhiteSpace(reason))return "";
            if(reason.StartsWith("Sa bàn tối đa",StringComparison.Ordinal))return reason;
            if(reason.StartsWith("Trận đang",StringComparison.Ordinal)||reason.StartsWith("Phòng đủ",StringComparison.Ordinal))return reason;
            if(reason.StartsWith("Đang kết nối",StringComparison.Ordinal)||reason.StartsWith("Kiểm tra",StringComparison.Ordinal))return reason;
            if(reason.StartsWith("Không mở",StringComparison.Ordinal))return "Không mở được phòng. Kiểm tra cổng hoặc thử cổng khác.";
            if(reason.StartsWith("Không kết nối",StringComparison.Ordinal))return "Không vào được phòng. Kiểm tra IP và cổng.";
            if(reason.StartsWith("[Disconnect",StringComparison.Ordinal)||reason.StartsWith("Chủ phòng đã rời",StringComparison.Ordinal))return "Kết nối đã đóng hoặc chủ phòng đã rời.";
            return "Không thể vào phòng.";
        }
    }
}