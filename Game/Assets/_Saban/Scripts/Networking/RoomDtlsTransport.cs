using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Unity.Netcode.Transports.UTP;

namespace Saban.Networking
{
    // Configure before StartHost/StartClient. True means configured, not authenticated.
    // Only a successful connection on this direct UDP/DTLS transport is eligible for resume.
    internal static class RoomDtlsTransport
    {
        public static bool TryConfigureClient(UnityTransport transport,RoomTrustInvite invite,string expectedFingerprint,out string error){
            if(transport==null||invite==null||!invite.MatchesFingerprint(expectedFingerprint)){
                error="Secure LAN requires a room invite and an independently verified fingerprint.";return false;
            }
            transport.SetConnectionData(true,invite.Address,invite.Port);
            transport.UseWebSockets=false;
            transport.SetClientSecrets(invite.ServerName,invite.AuthorityPem);
            transport.UseEncryption=true;
            error=null;return true;
        }

        public static bool TryConfigureServer(UnityTransport transport,RoomTrustInvite invite,string serverCertificatePem,string serverPrivateKeyPem,
            string listenAddress,out string error){
            if(transport==null||invite==null||!TryListenAddress(listenAddress,out var listen)){
                error="Secure LAN requires a room invite and a valid IPv4 listen address.";return false;
            }
            if(!RoomPem.TryRead(serverCertificatePem,"CERTIFICATE",out byte[] certificate)||
                !RoomPem.IsCertificateShape(certificate)||!IsPrivateKeyPem(serverPrivateKeyPem)){
                error="Secure LAN requires a provisioned server certificate and an unencrypted PEM private key.";return false;
            }
            // UnityTLS checks the certificate/key and validates chain/host name at handshake.
            // No key/cert file reads, no certificate generation, no plain-mode fallback.
            transport.SetConnectionData(true,invite.Address,invite.Port,listen);
            transport.UseWebSockets=false;
            transport.SetServerSecrets(RoomPem.Wrap("CERTIFICATE",certificate),serverPrivateKeyPem.Trim());
            transport.UseEncryption=true;
            error=null;return true;
        }

        internal static bool TryListenAddress(string raw,out string address){
            address=null;
            if(string.IsNullOrWhiteSpace(raw)){address="0.0.0.0";return true;}
            raw=raw.Trim();
            if(!IPAddress.TryParse(raw,out var ip)||ip.AddressFamily!=AddressFamily.InterNetwork||
                !string.Equals(raw,ip.ToString(),StringComparison.Ordinal)||ip.GetAddressBytes()[0]>=224)return false;
            address=ip.ToString();return true;
        }

        private static bool IsPrivateKeyPem(string pem){
            if(!RoomPem.TryRead(pem,"PRIVATE KEY",out var bytes)&&!RoomPem.TryRead(pem,"RSA PRIVATE KEY",out bytes)&&
                !RoomPem.TryRead(pem,"EC PRIVATE KEY",out bytes))return false;
            bool valid=bytes.Length>=48;
            CryptographicOperations.ZeroMemory(bytes);
            return valid;
        }
    }
}
