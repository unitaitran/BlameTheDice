using System;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Saban.Networking
{
    // Public only; out-of-band confirmation of Fingerprint authenticates the whole invite.
    internal sealed class RoomTrustInvite
    {
        private const string Prefix="BTD-DTLS1:";
        private const int HeaderLength=25;
        private const int MaxCertificateDer=8192;
        private const int MaxInviteLength=11500;
        private readonly byte[] canonical;
        public Guid RoomId {get;}
        public string Address {get;}
        public ushort Port {get;}
        public string ServerName {get;}
        public string AuthorityPem {get;}
        public string Fingerprint {get;}

        private RoomTrustInvite(Guid roomId,IPAddress address,ushort port,string name,byte[] authority){
            RoomId=roomId;Address=address.ToString();Port=port;ServerName=name;
            AuthorityPem=RoomPem.Wrap("CERTIFICATE",authority);
            byte[] nameBytes=Encoding.ASCII.GetBytes(name);
            canonical=new byte[HeaderLength+nameBytes.Length+authority.Length];
            Array.Copy(roomId.ToByteArray(),canonical,16);
            Array.Copy(address.GetAddressBytes(),0,canonical,16,4);
            canonical[20]=(byte)(port>>8);canonical[21]=(byte)port;canonical[22]=(byte)nameBytes.Length;
            canonical[23]=(byte)(authority.Length>>8);canonical[24]=(byte)authority.Length;
            Array.Copy(nameBytes,0,canonical,HeaderLength,nameBytes.Length);
            Array.Copy(authority,0,canonical,HeaderLength+nameBytes.Length,authority.Length);
            using(var sha=SHA256.Create())Fingerprint=BitConverter.ToString(sha.ComputeHash(canonical)).Replace("-","");
        }

        public string Encode()=>Prefix+Convert.ToBase64String(canonical);
        public override string ToString()=>"LAN secure room invite (public trust only)";
        public bool MatchesFingerprint(string expected){
            if(string.IsNullOrWhiteSpace(expected)||expected.Length>100)return false;
            string normalized=expected.Trim().Replace(":","").Replace("-","").ToUpperInvariant();
            return normalized.Length==64&&string.Equals(normalized,Fingerprint,StringComparison.Ordinal);
        }

        public static bool TryCreate(Guid roomId,string address,ushort port,string serverName,string caCertificatePem,out RoomTrustInvite invite){
            invite=null;
            if(!RoomPem.TryRead(caCertificatePem,"CERTIFICATE",out byte[] authority))return false;
            return TryCreate(roomId,address,port,serverName,authority,out invite);
        }

        private static bool TryCreate(Guid roomId,string address,ushort port,string serverName,byte[] authority,out RoomTrustInvite invite){
            invite=null;
            if(roomId==Guid.Empty||!LanEndpoint.TryParse(address,port.ToString(CultureInfo.InvariantCulture),out var ip,out _)||
                !TryName(serverName,out var name)||authority==null||authority.Length<64||authority.Length>MaxCertificateDer||
                !RoomPem.IsCertificateShape(authority))return false;
            invite=new RoomTrustInvite(roomId,ip,port,name,authority);
            return true;
        }

        public static bool TryDecode(string encoded,out RoomTrustInvite invite){
            invite=null;
            if(string.IsNullOrEmpty(encoded)||encoded.Length>MaxInviteLength)return false;
            encoded=encoded.Trim();
            if(!encoded.StartsWith(Prefix,StringComparison.Ordinal))return false;
            byte[] raw;
            try{raw=Convert.FromBase64String(encoded.Substring(Prefix.Length));}
            catch(FormatException){return false;}
            if(raw.Length<=HeaderLength)return false;
            int nameLength=raw[22],certificateLength=(raw[23]<<8)|raw[24];
            if(nameLength==0||nameLength>253||certificateLength>MaxCertificateDer||
                raw.Length!=HeaderLength+nameLength+certificateLength)return false;
            byte[] room=new byte[16],address=new byte[4],authority=new byte[certificateLength];
            Array.Copy(raw,room,16);Array.Copy(raw,16,address,0,4);
            Array.Copy(raw,HeaderLength+nameLength,authority,0,certificateLength);
            string serverName=Encoding.ASCII.GetString(raw,HeaderLength,nameLength);
            if(!TryCreate(new Guid(room),new IPAddress(address).ToString(),(ushort)((raw[20]<<8)|raw[21]),serverName,authority,out var decoded))return false;
            if(!string.Equals(encoded,decoded.Encode(),StringComparison.Ordinal))return false;
            invite=decoded;return true;
        }

        private static bool TryName(string raw,out string name){
            name=null;
            if(string.IsNullOrWhiteSpace(raw))return false;
            var candidate=raw.ToLowerInvariant();
            if(candidate.Length>253||IPAddress.TryParse(candidate,out _))return false;
            foreach(string label in candidate.Split('.')){
                if(label.Length<1||label.Length>63||label[0]=='-'||label[label.Length-1]=='-')return false;
                foreach(char c in label)if(!(c>='a'&&c<='z'||c>='0'&&c<='9'||c=='-'))return false;
            }
            name=candidate;return true;
        }
    }

    internal static class RoomPem
    {
        private const int MaxPemChars=15000; // Below Unity Transport FixedPEMString max.
        internal static bool TryRead(string pem,string label,out byte[] bytes){
            bytes=null;
            if(string.IsNullOrWhiteSpace(pem)||pem.Length>MaxPemChars)return false;
            pem=pem.Trim();
            string begin="-----BEGIN "+label+"-----",end="-----END "+label+"-----";
            if(!pem.StartsWith(begin,StringComparison.Ordinal)||!pem.EndsWith(end,StringComparison.Ordinal)||
                pem.Length<=begin.Length+end.Length)return false;
            try{bytes=Convert.FromBase64String(pem.Substring(begin.Length,pem.Length-begin.Length-end.Length));}
            catch(FormatException){return false;}
            if(bytes.Length==0||bytes[0]!=0x30){CryptographicOperations.ZeroMemory(bytes);bytes=null;return false;}
            return true;
        }

        internal static string Wrap(string label,byte[] bytes)=>
            "-----BEGIN "+label+"-----\n"+Convert.ToBase64String(bytes,Base64FormattingOptions.InsertLineBreaks)+"\n-----END "+label+"-----\n";

        // Portable syntax check only. UnityTLS, not this parser, decides validity,
        // key usage, trusted chain and TLS server name at the DTLS handshake.
        internal static bool IsCertificateShape(byte[] der){
            if(der==null||der.Length<64||der.Length>8192)return false;
            int cursor=0;
            if(!ReadTag(der,ref cursor,der.Length,0x30,out int body,out int end)||cursor!=der.Length)return false;
            if(!ReadTag(der,ref body,end,0x30,out int tbs,out int tbsEnd)||
                !ReadTag(der,ref body,end,0x30,out int algorithm,out int algorithmEnd)||
                !ReadTag(der,ref body,end,0x03,out int signature,out int signatureEnd)||body!=end||
                signatureEnd-signature<2||der[signature]>7||!ReadTag(der,ref algorithm,algorithmEnd,0x06,out _,out _))return false;
            if(tbs<tbsEnd&&der[tbs]==0xA0&&!ReadTag(der,ref tbs,tbsEnd,0xA0,out _,out _))return false;
            return ReadTag(der,ref tbs,tbsEnd,0x02,out _,out _) && // serial
                ReadTag(der,ref tbs,tbsEnd,0x30,out _,out _) && // signature algorithm
                ReadTag(der,ref tbs,tbsEnd,0x30,out _,out _) && // issuer
                ReadTag(der,ref tbs,tbsEnd,0x30,out _,out _) && // validity
                ReadTag(der,ref tbs,tbsEnd,0x30,out _,out _) && // subject
                ReadTag(der,ref tbs,tbsEnd,0x30,out _,out _);   // public key information
        }

        private static bool ReadTag(byte[] der,ref int cursor,int limit,int tag,out int content,out int end){
            content=end=0;
            if(cursor+2>limit||der[cursor++]!=tag)return false;
            int length=der[cursor++];
            if((length&0x80)!=0){
                int count=length&0x7f;
                if(count==0||count>3||cursor+count>limit||der[cursor]==0)return false;
                length=0;
                for(int i=0;i<count;i++)length=(length<<8)|der[cursor++];
                if(length<128)return false;
            }
            if(length>limit-cursor)return false;
            content=cursor;end=cursor+length;cursor=end;return true;
        }
    }
}
