using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Saban.Core;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Saban.Networking
{
    public sealed partial class SupplySession
    {
        private const double ReconnectGrace = 45, ResumeHandshake = 4, LeaveAckTimeout = 1.2;
        private const string ResumeRequest = "saban.resume.request.1", ResumeTicketMessage = "saban.resume.ticket.1",
            ResumeLeave = "saban.resume.leave.1", ResumeLeaveAck = "saban.resume.leave-ack.1";
        private const NetworkDelivery SecureDelivery=NetworkDelivery.ReliableFragmentedSequenced;
        private readonly Dictionary<ulong,double> pendingResume=new();
        private readonly List<ulong> expiredHandshakes=new();
        private SeatReservations reservations;
        private RoomTrustInvite pinnedInvite;
        private string trustedFingerprint;
        private ResumeTicket clientTicket;
        private ulong connectionEpoch,clientSequence;
        private bool secureMode,tryingResume,leavePending;
        private double localResumeUntil=-1,handshakeUntil=-1,leaveUntil=-1;
        private double ResumeClock=>Time.unscaledTimeAsDouble;
        public bool SecureRoom=>online&&secureMode;
        public bool CanRejoin=>!online&&!manager.ShutdownInProgress&&!manager.IsListening&&
            localResumeUntil>ResumeClock&&!string.IsNullOrEmpty(clientTicket.Secret)&&!string.IsNullOrEmpty(trustedFingerprint);
        public int RejoinSeconds=>localResumeUntil>ResumeClock?(int)Math.Ceiling(localResumeUntil-ResumeClock):0;

        // Invitation and fingerprint must be acquired/verified separately. No implicit fallback to plain LAN.
        public bool JoinSecuredLan(string invitation,string independentlyVerifiedFingerprint,string name)
        {
            if(manager.IsListening||manager.ShutdownInProgress)return false;
            if(!RoomTrustInvite.TryDecode(invitation,out var invite)){
                return ReconnectStatus("Lời mời phòng bảo mật không hợp lệ.");
            }
            var transport=manager.NetworkConfig.NetworkTransport as UnityTransport;
            if(!RoomDtlsTransport.TryConfigureClient(transport,invite,independentlyVerifiedFingerprint,out _)){
                return ReconnectStatus("Không xác minh được phòng bảo mật.");
            }
            ResetReconnect(false);
            pinnedInvite=invite;trustedFingerprint=independentlyVerifiedFingerprint;
            return StartSecureTransport(false,false,name);
        }

        // Host supplies provisioned certificate/key. The key is never retained by this session or printed.
        public bool HostSecuredLan(string invitation,string serverCertificatePem,string serverPrivateKeyPem,string name,
            string listenAddress="0.0.0.0")
        {
            if(manager.IsListening||manager.ShutdownInProgress)return false;
            if(!RoomTrustInvite.TryDecode(invitation,out var invite))return ReconnectStatus("Lời mời phòng bảo mật không hợp lệ.");
            var transport=manager.NetworkConfig.NetworkTransport as UnityTransport;
            if(!RoomDtlsTransport.TryConfigureServer(transport,invite,serverCertificatePem,serverPrivateKeyPem,listenAddress,out _))
                return ReconnectStatus("Không mở được phòng bảo mật với chứng chỉ này.");
            ResetReconnect(false);
            pinnedInvite=invite;
            return StartSecureTransport(true,false,name);
        }

        public bool TryRejoin()
        {
            if(!CanRejoin)return false;
            var transport=manager.NetworkConfig.NetworkTransport as UnityTransport;
            if(!RoomDtlsTransport.TryConfigureClient(transport,pinnedInvite,trustedFingerprint,out _))
                return ReconnectStatus("Không xác minh được phòng cũ. Không gửi vé vào lại.");
            return StartSecureTransport(false,true,null);
        }

        private bool ReconnectStatus(string status){Status=status;Changed?.Invoke();return false;}

        private bool StartSecureTransport(bool host,bool resume,string name)
        {
            names.Clear();playerIds.Clear();ResetRoom();game=null;View=new SupplyView();LocalPlayer=-1;Hotseat=false;
            lastGuestConnected=false;lastPublished=-1;
            secureMode=online=true;tryingResume=resume;connectionEpoch=clientSequence=0;
            handshakeUntil=resume?ResumeClock+ResumeHandshake+10:-1;
            roomPort=pinnedInvite.Port.ToString(CultureInfo.InvariantCulture);
            // NGO approval carries only a public invite nonce, a connection mode and (for new seats) a display name.
            byte[] label=resume?Array.Empty<byte>():Encoding.UTF8.GetBytes(CleanName(name));
            byte[] approval=new byte[17+label.Length];
            Buffer.BlockCopy(pinnedInvite.RoomId.ToByteArray(),0,approval,0,16);
            approval[16]=(byte)(resume?1:0);
            Buffer.BlockCopy(label,0,approval,17,label.Length);
            if(host)names[NetworkManager.ServerClientId]=CleanName(name);
            if(!connection.Start(host,approval)){
                ResetLocal("Không mở được kết nối bảo mật.",resume);return false;
            }
            Register();
            Status=host?"Phòng bảo mật. Chờ người chơi.":resume?"Đang vào lại chỗ cũ…":"Đang xác minh phòng bảo mật…";
            Changed?.Invoke();
            return true;
        }

        private bool ApproveSecure(ulong id, byte[] approval)
        {
            if(approval==null||approval.Length<17||approval.Length>89)return false;
            var expected=pinnedInvite.RoomId.ToByteArray();
            for(int i=0;i<16;i++)if(approval[i]!=expected[i])return false;
            if(approval[16]==0){
                if(game!=null||names.Count>=Rules.Capacity||approval.Length==17)return false;
                names.Add(id,CleanName(Encoding.UTF8.GetString(approval,17,approval.Length-17)));
                return true;
            }
            if(approval[16]!=1||approval.Length!=17||reservations==null||game==null||View.Phase==SupplyPhase.Finished||
                pendingResume.Count>=Math.Min(Rules.Capacity,3))return false;
            bool roomHasReserved=false;
            for(int seat=0;seat<View.Players.Length;seat++)roomHasReserved|=reservations.GetState(seat,ResumeClock)==LeaseState.Reserved;
            if(!roomHasReserved)return false;
            pendingResume.Add(id,ResumeClock+ResumeHandshake);
            return true;
        }

        private void RegisterResume()
        {
            if(!secureMode)return;
            manager.CustomMessagingManager.RegisterNamedMessageHandler(ResumeRequest,OnResumeRequest);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(ResumeTicketMessage,OnResumeTicket);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(ResumeLeave,OnResumeLeave);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(ResumeLeaveAck,OnResumeLeaveAck);
        }

        private bool IssueReconnectTickets()
        {
            if(!secureMode)return true;
            var issued=new List<(ResumeTicket ticket,SeatBinding binding)>();
            var ledger=new SeatReservations(playerIds.Count,ReconnectGrace);
            for(int seat=0;seat<playerIds.Count;seat++){
                var id=playerIds[seat];
                if(!manager.ConnectedClientsIds.Contains(id)||!names.ContainsKey(id)){ledger.Close();return false;}
                if(id==NetworkManager.ServerClientId)continue;
                if(!ledger.TryIssue(seat,id,out var ticket,out var binding)){ledger.Close();return false;}
                issued.Add((ticket,binding));
            }
            reservations?.Close();reservations=ledger;
            foreach(var grant in issued)SendResumeTicket(grant.ticket,grant.binding);
            return true;
        }

        private static void WriteTicket(FastBufferWriter writer,ResumeTicket ticket)
        {
            foreach(byte b in ticket.Room.ToByteArray())writer.WriteValueSafe(b);
            writer.WriteValueSafe(ticket.Seat);
            foreach(char ascii in ticket.Secret)writer.WriteValueSafe((byte)ascii);
        }

        private static bool ReadTicket(FastBufferReader reader,out ResumeTicket ticket)
        {
            ticket=default;
            if(reader.Length-reader.Position!=64)return false;
            byte[] room=new byte[16];
            for(int i=0;i<room.Length;i++)reader.ReadValueSafe(out room[i]);
            reader.ReadValueSafe(out int seat);
            if(seat<0||seat>=8)return false;
            char[] secret=new char[44];
            for(int i=0;i<44;i++){
                reader.ReadValueSafe(out byte ch);
                if(ch<32||ch>126)return false;
                secret[i]=(char)ch;
            }
            ticket=new ResumeTicket(new Guid(room),seat,new string(secret));
            Array.Clear(secret,0,secret.Length);
            return true;
        }

        private void SendResumeTicket(ResumeTicket ticket,SeatBinding binding)
        {
            if(!secureMode||!manager.IsServer||!manager.ConnectedClientsIds.Contains(binding.TransportId))return;
            using var writer=new FastBufferWriter(144,Allocator.Temp);
            writer.WriteValueSafe(binding.Epoch);
            WriteTicket(writer,ticket);
            manager.CustomMessagingManager.SendNamedMessage(ResumeTicketMessage,binding.TransportId,writer,SecureDelivery);
        }

        private bool BeginClientResume()
        {
            if(!tryingResume)return false;
            if(!secureMode||!manager.IsConnectedClient||clientTicket.Secret==null)return true;
            using var writer=new FastBufferWriter(136,Allocator.Temp);
            WriteTicket(writer,clientTicket);
            manager.CustomMessagingManager.SendNamedMessage(ResumeRequest,NetworkManager.ServerClientId,writer,SecureDelivery);
            handshakeUntil=ResumeClock+ResumeHandshake;
            return true;
        }

        private void OnResumeRequest(ulong id,FastBufferReader reader)
        {
            if(!secureMode||!manager.IsServer||game==null||reservations==null||
                !pendingResume.TryGetValue(id,out double until))return;
            pendingResume.Remove(id);
            if(ResumeClock>=until||View.Phase==SupplyPhase.Finished||!ReadTicket(reader,out var ticket)||
                ticket.Seat>=playerIds.Count||playerIds[ticket.Seat]!=ulong.MaxValue||
                !reservations.TryResume(ticket,id,ResumeClock,out var binding)){
                manager.DisconnectClient(id,"Không vào lại được chỗ cũ.");return;
            }
            int seat=binding.Seat;
            // A request arriving after the hold's absolute boundary must not steal the already-due safe exit.
            // Keep the socket quarantined until the fallback and rebind are complete.
            if(seat==View.Active&&!View.Players[seat].Human&&ResumeClock>=nextStep&&!ShowingRoll)
                TryProgressAbsentFork(ResumeClock);
            playerIds[seat]=id;
            names[id]=View.Players[seat].Name;
            View.Players[seat].Human=true;
            for(int i=0;i<RoomSeats.Length;i++)if(i==seat)RoomSeats[i].Client=id;
            SendResumeTicket(ticket,binding);
            Publish(true);
        }

        private void OnResumeTicket(ulong id,FastBufferReader reader)
        {
            if(!secureMode||manager.IsServer||!manager.IsConnectedClient||id!=NetworkManager.ServerClientId||
                reader.Length-reader.Position!=72)return;
            reader.ReadValueSafe(out ulong epoch);
            if(epoch==0||epoch<=connectionEpoch||!ReadTicket(reader,out var ticket))return;
            if(tryingResume&&(ticket.Room!=clientTicket.Room||ticket.Seat!=clientTicket.Seat||ticket.Secret!=clientTicket.Secret))return;
            clientTicket=ticket;connectionEpoch=epoch;clientSequence=0;
            tryingResume=false;localResumeUntil=handshakeUntil=-1;lastGuestConnected=true;
            ResetParallelClient();
        }

        private void PreserveGuestLease()
        {
            if(!secureMode||manager.IsServer||leavePending||string.IsNullOrEmpty(clientTicket.Secret)||
                View.Phase==SupplyPhase.Finished)return;
            if(localResumeUntil<0)localResumeUntil=ResumeClock+ReconnectGrace;
        }

        private void ResetReconnect(bool preserveGuest)
        {
            reservations?.Close();reservations=null;
            pendingResume.Clear();expiredHandshakes.Clear();
            secureMode=tryingResume=leavePending=false;
            absentForkSeat=absentForkRound=absentForkRoll=absentForkRevision=-1;
            absentForkUntil=-1;absentForkFallback=false;
            handshakeUntil=leaveUntil=-1;connectionEpoch=clientSequence=0;
            if(!preserveGuest){
                localResumeUntil=-1;clientTicket=default;pinnedInvite=default;trustedFingerprint=null;
            }
        }

        private int ConnectedSeat(ulong id)
        {
            if(!secureMode||id==NetworkManager.ServerClientId)return playerIds.IndexOf(id);
            return reservations!=null&&reservations.TryGetBinding(id,out var binding)&&
                binding.Seat<playerIds.Count&&playerIds[binding.Seat]==id?binding.Seat:-1;
        }

        private int IsolateSeat(ulong id,bool explicitLeave)
        {
            int seat=ConnectedSeat(id);
            if(secureMode&&reservations!=null&&reservations.TryGetBinding(id,out var binding)){
                if(explicitLeave)reservations.Revoke(binding,ResumeClock);else reservations.Disconnect(binding,ResumeClock);
                if(seat>=0){
                    playerIds[seat]=ulong.MaxValue;
                    RememberAbsentFork(seat,explicitLeave);
                }
            }
            if(seat>=0&&game!=null)View.Players[seat].Human=false;
            names.Remove(id);avatar.Remove(id);ready.Remove(id);
            return seat;
        }

        private const double ActiveForkRecoverySeconds=10;
        private int absentForkSeat=-1,absentForkRound=-1,absentForkRoll=-1,absentForkRevision=-1;
        private double absentForkUntil=-1;
        private bool absentForkFallback;

        private bool SameAbsentForkTurn(int seat)=>absentForkSeat==seat&&
            absentForkRound==View.Round&&absentForkRoll==View.RollSerial;

        private void RememberAbsentFork(int seat,bool explicitLeave)
        {
            if(game==null||View.Phase!=SupplyPhase.Fork||View.Active!=seat||View.Left<=0||
                View.Next(View.Players[seat].Node).Length<2)return;
            if(SameAbsentForkTurn(seat)){
                // Repeated losses at this same fork never renew the original window.
                if(explicitLeave)absentForkUntil=ResumeClock;
                return;
            }
            absentForkSeat=seat;absentForkRound=View.Round;absentForkRoll=View.RollSerial;
            absentForkRevision=View.Revision;absentForkFallback=false;
            absentForkUntil=explicitLeave?ResumeClock:Math.Min(deadline,ResumeClock+ActiveForkRecoverySeconds);
        }

        private bool TryProgressAbsentFork(double now)
        {
            int seat=View.Active;
            if(!secureMode||!manager.IsServer||!SameAbsentForkTurn(seat)||View.Players[seat].Human)return false;
            if(View.Phase==SupplyPhase.Fork){
                if(View.Revision==absentForkRevision&&now<absentForkUntil&&!absentForkFallback)return true;
                absentForkFallback=true;
            }
            if(!absentForkFallback)return false;
            bool moved;
            switch(View.Phase){
                case SupplyPhase.Fork:
                case SupplyPhase.Walking:
                    moved=game.StepMainPathWithoutItems();break;
                case SupplyPhase.Action:
                    moved=game.Command(seat,SupplyMove.End);break;
                default:return false;
            }
            if(moved){Schedule();Publish();}
            return moved;
        }

        private void WriteIntentLease(FastBufferWriter writer)
        {
            if(!secureMode)return;
            writer.WriteValueSafe(connectionEpoch);writer.WriteValueSafe(++clientSequence);
        }

        private bool ValidateIntentLease(ulong id,FastBufferReader reader,ulong window,ulong current,out int seat)
        {
            seat=-1;
            if(!secureMode){seat=ConnectedSeat(id);return window==current&&seat>=0;}
            if(reservations==null)return false;
            reader.ReadValueSafe(out ulong epoch);reader.ReadValueSafe(out ulong sequence);
            return reservations.TryAcceptIntent(id,epoch,sequence,window,current,out seat)&&ConnectedSeat(id)==seat;
        }

        private bool StartLeaveHandshake()
        {
            if(!secureMode||manager.IsHost||!manager.IsConnectedClient||!registered||connectionEpoch==0||leavePending)return false;
            leavePending=true;leaveUntil=ResumeClock+LeaveAckTimeout;
            clientTicket=default;localResumeUntil=-1;
            using var writer=new FastBufferWriter(8,Allocator.Temp);
            writer.WriteValueSafe(connectionEpoch);
            manager.CustomMessagingManager.SendNamedMessage(ResumeLeave,NetworkManager.ServerClientId,writer,SecureDelivery);
            return true;
        }

        private void OnResumeLeave(ulong id,FastBufferReader reader)
        {
            if(!secureMode||!manager.IsServer||reader.Length-reader.Position!=8||reservations==null||
                !reservations.TryGetBinding(id,out var binding))return;
            reader.ReadValueSafe(out ulong epoch);
            if(epoch!=binding.Epoch)return;
            IsolateSeat(id,true);
            using var ack=new FastBufferWriter(8,Allocator.Temp);
            ack.WriteValueSafe(epoch);
            manager.CustomMessagingManager.SendNamedMessage(ResumeLeaveAck,id,ack,SecureDelivery);
            Publish(true);
        }

        private void OnResumeLeaveAck(ulong id,FastBufferReader reader)
        {
            if(!secureMode||manager.IsServer||!leavePending||id!=NetworkManager.ServerClientId||
                reader.Length-reader.Position!=8)return;
            reader.ReadValueSafe(out ulong epoch);
            if(epoch==connectionEpoch)CompleteLeave();
        }

        private void TickReconnect()
        {
            double now=ResumeClock;
            if(!online&&localResumeUntil>=0&&now>=localResumeUntil){
                ResetReconnect(false);
                ReconnectStatus("Đã hết thời gian giữ chỗ.");
                return;
            }
            if(!secureMode)return;
            if(leavePending&&now>=leaveUntil){CompleteLeave();return;}
            if(tryingResume&&now>=handshakeUntil){
                LeaveTransport("Không vào lại được chỗ cũ.",true);return;
            }
            if(!manager.IsServer)return;
            if(reservations!=null&&game!=null){
                // A finished room rejects resumes and keeps authenticated final snapshot bindings.
                for(int seat=0;seat<View.Players.Length;seat++)reservations.GetState(seat,now);
            }
            expiredHandshakes.Clear();
            foreach(var attempt in pendingResume)if(now>=attempt.Value)expiredHandshakes.Add(attempt.Key);
            foreach(var id in expiredHandshakes){
                pendingResume.Remove(id);
                if(manager.ConnectedClientsIds.Contains(id))manager.DisconnectClient(id,"Hết thời gian xác minh chỗ ngồi.");
            }
        }

        private void CompleteLeave()=>LeaveTransport("",false);
        private void LeaveTransport(string status,bool preserve)
        {
            resetting=true;
            if(manager.IsListening)manager.Shutdown();
            resetting=false;
            ResetLocal(status,preserve);
        }
    }
}
