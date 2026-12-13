using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Saban.NetworkingTests")]

namespace Saban.Networking
{
    internal enum LeaseState { Empty, Connected, Reserved, Expired }

    internal readonly struct ResumeTicket
    {
        public readonly Guid Room;
        public readonly int Seat;
        // In-process capability. Never embed in a snapshot or approval payload on plaintext.
        internal readonly string Secret;
        public override string ToString()=>"[private reconnect ticket]";
        public ResumeTicket(Guid room,int seat,string secret){Room=room;Seat=seat;Secret=secret;}
    }

    internal readonly struct SeatBinding
    {
        public readonly int Seat;
        public readonly ulong TransportId, Epoch;
        internal SeatBinding(int seat,ulong transportId,ulong epoch){Seat=seat;TransportId=transportId;Epoch=epoch;}
    }

    // Server-side proof of state transition. Transport approval/encryption, clock,
    // rate limiting, lifetime and application dispatch belong to the adapter.
    internal sealed class SeatReservations
    {
        private sealed class Entry
        {
            internal LeaseState State;
            internal byte[] SecretHash;
            internal ulong Epoch,LastSequence;
            internal double ExpiresAt;
        }
        private readonly object gate=new object();
        private readonly Entry[] entries;
        private readonly Dictionary<ulong,int> bound=new Dictionary<ulong,int>();
        private readonly double graceSeconds;
        private double lastClock=-1;
        private bool closed;
        public Guid Room {get;}=Guid.NewGuid();

        public SeatReservations(int seatCount,double graceSeconds=45){
            if(seatCount<2||seatCount>8)throw new ArgumentOutOfRangeException(nameof(seatCount));
            if((double.IsNaN(graceSeconds)||double.IsInfinity(graceSeconds))||graceSeconds<=0||graceSeconds>300)throw new ArgumentOutOfRangeException(nameof(graceSeconds));
            this.graceSeconds=graceSeconds;
            entries=new Entry[seatCount];for(int i=0;i<seatCount;i++)entries[i]=new Entry();
        }

        public bool TryIssue(int seat,ulong transport,out ResumeTicket ticket,out SeatBinding binding){
            lock(gate){
                ticket=default;binding=default;
                if(closed||!ValidSeat(seat)||entries[seat].State!=LeaseState.Empty||bound.ContainsKey(transport))return false;
                var e=entries[seat];
                var secret=new byte[32];
                using(var random=RandomNumberGenerator.Create())random.GetBytes(secret);
                e.SecretHash=HashSecret(secret);
                ticket=new ResumeTicket(Room,seat,Convert.ToBase64String(secret));
                CryptographicOperations.ZeroMemory(secret);
                binding=Attach(seat,transport,e);
                return true;
            }
        }

        public bool Disconnect(SeatBinding binding,double now){
            lock(gate){
                if(closed||!Clock(now)||!IsCurrent(binding))return false;
                var e=entries[binding.Seat];
                bound.Remove(binding.TransportId);e.ExpiresAt=now+graceSeconds;e.State=LeaseState.Reserved;
                return true;
            }
        }

        public bool TryResume(ResumeTicket ticket,ulong newTransport,double now,out SeatBinding binding){
            lock(gate){
                binding=default;
                if(closed||!Clock(now)||ticket.Room!=Room||!ValidSeat(ticket.Seat)||bound.ContainsKey(newTransport))return false;
                var e=entries[ticket.Seat];
                ExpireIfDue(e,now);
                if(e.State!=LeaseState.Reserved||string.IsNullOrEmpty(ticket.Secret)||ticket.Secret.Length!=44)return false;
                byte[] supplied;
                try{ supplied=Convert.FromBase64String(ticket.Secret); }
                catch(FormatException){ return false; }
                bool valid=false;
                if(supplied.Length==32){
                    var digest=HashSecret(supplied);
                    valid=CryptographicOperations.FixedTimeEquals(digest,e.SecretHash);
                    CryptographicOperations.ZeroMemory(digest);
                }
                CryptographicOperations.ZeroMemory(supplied);
                if(!valid)return false;
                binding=Attach(ticket.Seat,newTransport,e);
                return true;
            }
        }

        // Adapter resolves authenticated transport sender before making any private snapshot.
        public bool TryGetBinding(ulong transport,out SeatBinding binding){
            lock(gate){
                binding=default;
                if(closed||!bound.TryGetValue(transport,out int seat))return false;
                binding=new SeatBinding(seat,transport,entries[seat].Epoch);return true;
            }
        }

        // Domain dispatch still validates legal move, active seat/participant and deadlines.
        // currentWindow is produced by the host's current board action window OR mini ID.
        public bool TryAcceptIntent(ulong sender,ulong epoch,ulong sequence,ulong requestWindow,ulong currentWindow,out int seat){
            lock(gate){
                seat=-1;
                if(closed||sequence==0||requestWindow!=currentWindow||!bound.TryGetValue(sender,out int resolved))return false;
                var e=entries[resolved];
                if(e.Epoch!=epoch||sequence<=e.LastSequence)return false;
                e.LastSequence=sequence;seat=resolved;return true;
            }
        }

        public LeaseState GetState(int seat,double now){
            lock(gate){
                if(!ValidSeat(seat))throw new ArgumentOutOfRangeException(nameof(seat));
                if(!closed&&Clock(now))ExpireIfDue(entries[seat],now);
                return entries[seat].State;
            }
        }

        // Explicit leave can revoke a live ticket immediately; involuntary loss uses Disconnect.
        public bool Revoke(SeatBinding binding,double now){
            lock(gate){
                if(closed||!Clock(now)||!IsCurrent(binding))return false;
                bound.Remove(binding.TransportId);
                var e=entries[binding.Seat];e.State=LeaseState.Expired;ClearSecret(e);
                return true;
            }
        }

        public void Close(){
            lock(gate){
                if(closed)return;
                closed=true;bound.Clear();
                foreach(var e in entries){
                    ClearSecret(e);
                    if(e.State!=LeaseState.Empty)e.State=LeaseState.Expired;
                }
            }
        }

        private bool Clock(double now){
            if((double.IsNaN(now)||double.IsInfinity(now))||now<0||now<lastClock||now>double.MaxValue/2)return false;
            lastClock=now;return true;
        }
        private bool ValidSeat(int seat)=>seat>=0&&seat<entries.Length;
        private bool IsCurrent(SeatBinding b)=>ValidSeat(b.Seat)&&bound.TryGetValue(b.TransportId,out int found)&&found==b.Seat&&entries[b.Seat].Epoch==b.Epoch;
        private SeatBinding Attach(int seat,ulong transport,Entry e){
            e.Epoch++;e.LastSequence=0;e.State=LeaseState.Connected;
            bound.Add(transport,seat);return new SeatBinding(seat,transport,e.Epoch);
        }
        private static byte[] HashSecret(byte[] secret){
            using(var hash=SHA256.Create())return hash.ComputeHash(secret);
        }
        private static void ClearSecret(Entry e){
            if(e.SecretHash!=null){CryptographicOperations.ZeroMemory(e.SecretHash);e.SecretHash=null;}
        }
        private static void ExpireIfDue(Entry e,double now){
            if(e.State==LeaseState.Reserved&&now>=e.ExpiresAt){e.State=LeaseState.Expired;ClearSecret(e);}
        }
    }
}
