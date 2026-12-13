using System;
using NUnit.Framework;
using Saban.Networking;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Saban.Tests.Networking
{
    public sealed class RoomTrustInviteTests
    {
        // Public-only fixture; generated in memory. No signing key was saved.
        private const string PublicCaDer="MIIDAzCCAeugAwIBAgIIAmd538pToPUwDQYJKoZIhvcNAQELBQAwLjEsMCoGA1UEAxMjQmxhbWUgVGhlIERpY2UgTlVuaXQgUHVibGljIFRlc3QgQ0EwIBcNMjAwMTAxMDAwMDAwWhgPMjA1MDAxMDEwMDAwMDBaMC4xLDAqBgNVBAMTI0JsYW1lIFRoZSBEaWNlIE5Vbml0IFB1YmxpYyBUZXN0IENBMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtwnhRzI8/toy0vHn/dcd687zgtQwCI67Isupu6K4Ois6tA1hPcf63tnXiYBwzLKEwFPZpvKfC5f21L1O4OzuQpFRk9EvTVGTQqmH7AQFH2DMP8F6v5BNDl43feD9On9LCNir/dqBZQuV+SyH+AN2UqP8PIhP8a+NB0On7rvwuddkfb9pg6khJSvGlsv4Qh1Izbd5lOcjRlrKnUZPdgW8ASMxobl5qK4MHe/oVxRKsUe+EewOf8kNl96rpQSw34dHgYPirmsq56WpEe1xCMUSK+gYsDTBgqKvnrxv1izIjLpQSspBMLrSzQCBn+A194RXypE9mi+1LPySTesTCogvVQIDAQABoyMwITAPBgNVHRMBAf8EBTADAQH/MA4GA1UdDwEB/wQEAwICBDANBgkqhkiG9w0BAQsFAAOCAQEAWlw5dJslv2Dh8Vq4H3ZfhygLS/s5ldwLCAwLQTwk3rdRhMr1Wd1HWU644Qn2Kich9lwewPIjvsBR5r0Ob5MDWsTQDxZldFOEjYla4eDpQ5cefHbK5ldCDcBgJNlLS1HqalIoolk53ySSHwlZHhKVw9ukyFyXYHw1AOO1N90z/mEMGRO5doGH731ktr1l/cDfyvbZ3zf8iauOtbtEAflYNkjFo9oGXXqXWPSayCuiBI4hyI9r4AeKrcFjOZbRO5q5LjEo41HuGI+zpo8cKLUkmjCL+2lmT6t2pppeHVCZfH0Ok+hjuv/aAC/RKP2wSBNsaQbnrXqsmdu+/oT+USvMEA==";
        private static readonly Guid Room=new Guid("d2d63ba2-a21b-46b1-845c-4561d51c1afe");
        private static string CaPem=>RoomPem.Wrap("CERTIFICATE",Convert.FromBase64String(PublicCaDer));
        private static RoomTrustInvite Invite(string ip="192.168.5.21",ushort port=7788,string name="room.example.invalid"){
            Assert.That(RoomTrustInvite.TryCreate(Room,ip,port,name,CaPem,out var invite),Is.True);
            return invite;
        }

        [Test] public void CanonicalInviteRoundTripsPublicRoomEndpointNameAndAuthority(){
            var original=Invite(name:"ROOM.Example.INVALID");
            Assert.That(RoomTrustInvite.TryDecode(original.Encode(),out var decoded),Is.True);
            Assert.That(decoded.RoomId,Is.EqualTo(Room));
            Assert.That(decoded.Address,Is.EqualTo("192.168.5.21"));
            Assert.That(decoded.Port,Is.EqualTo(7788));
            Assert.That(decoded.ServerName,Is.EqualTo("room.example.invalid"));
            Assert.That(decoded.AuthorityPem,Is.EqualTo(CaPem));
            Assert.That(decoded.Fingerprint,Has.Length.EqualTo(64));
            Assert.That(decoded.Fingerprint,Is.EqualTo(original.Fingerprint));
            Assert.That(decoded.MatchesFingerprint(decoded.Fingerprint.ToLowerInvariant()),Is.True);
        }

        [Test] public void FingerprintGatesRoomEndpointAndTlsIdentityNotJustTheCa(){
            var original=Invite();
            Assert.That(Invite(ip:"192.168.5.22").MatchesFingerprint(original.Fingerprint),Is.False);
            Assert.That(Invite(port:7789).MatchesFingerprint(original.Fingerprint),Is.False);
            Assert.That(Invite(name:"other.example.invalid").MatchesFingerprint(original.Fingerprint),Is.False);
            Assert.That(RoomTrustInvite.TryCreate(Guid.NewGuid(),original.Address,original.Port,original.ServerName,CaPem,out var differentRoom),Is.True);
            Assert.That(differentRoom.MatchesFingerprint(original.Fingerprint),Is.False);
            Assert.That(original.MatchesFingerprint(""),Is.False);
            Assert.That(original.MatchesFingerprint(original.Fingerprint.Substring(0,16)),Is.False);
        }

        [Test] public void RejectsMalformedWireInputsAndCertificates(){
            var encoded=Invite().Encode();
            Assert.That(RoomTrustInvite.TryDecode(null,out _),Is.False);
            Assert.That(RoomTrustInvite.TryDecode("BTD-DTLS2:"+encoded.Substring(10),out _),Is.False);
            Assert.That(RoomTrustInvite.TryDecode(encoded.Substring(0,encoded.Length-4),out _),Is.False);
            Assert.That(RoomTrustInvite.TryDecode(encoded+"AAAA",out _),Is.False);
            Assert.That(RoomTrustInvite.TryDecode("BTD-DTLS1:"+new string('A',12000),out _),Is.False);
            Assert.That(RoomTrustInvite.TryCreate(Room,"192.168.5.21",7777,"room.invalid","-----BEGIN CERTIFICATE-----\nMC8=\n-----END CERTIFICATE-----",out _),Is.False);
            Assert.That(RoomTrustInvite.TryCreate(Room,"192.168.5.21",7777,"room.invalid",CaPem+"-----BEGIN PRIVATE KEY-----\nMC8=\n-----END PRIVATE KEY-----",out _),Is.False);
        }

        [TestCase("192.168.5.21")]
        [TestCase("-.invalid")]
        [TestCase("*.invalid")]
        [TestCase("room.invalid.")]
        [TestCase("room.invalid/invite")]
        [TestCase("room .invalid")]
        public void RequiresExplicitNonWildcardDnsName(string name){
            Assert.That(RoomTrustInvite.TryCreate(Room,"192.168.5.21",7777,name,CaPem,out _),Is.False);
        }

        [Test] public void HostListenAddressAcceptsLocalIpv4Only(){
            Assert.That(RoomDtlsTransport.TryListenAddress(null,out var any),Is.True);
            Assert.That(any,Is.EqualTo("0.0.0.0"));
            Assert.That(RoomDtlsTransport.TryListenAddress("192.168.5.21",out _),Is.True);
            Assert.That(RoomDtlsTransport.TryListenAddress("224.0.0.1",out _),Is.False);
            Assert.That(RoomDtlsTransport.TryListenAddress("example.invalid",out _),Is.False);
        }

        [Test] public void VerifiedClientConfiguresDirectDtlsWithoutStartingNetwork(){
            var obj=new GameObject("test transport");
            try{
                var transport=obj.AddComponent<UnityTransport>();var invite=Invite();
                Assert.That(RoomDtlsTransport.TryConfigureClient(transport,invite,new string('0',64),out _),Is.False);
                Assert.That(transport.UseEncryption,Is.False);
                Assert.That(RoomDtlsTransport.TryConfigureClient(transport,invite,invite.Fingerprint,out var error),Is.True,error);
                Assert.That(transport.UseEncryption,Is.True);
                Assert.That(transport.UseWebSockets,Is.False);
                Assert.That(transport.Protocol,Is.EqualTo(UnityTransport.ProtocolType.UnityTransport));
                Assert.That(transport.ConnectionData.Address,Is.EqualTo(invite.Address));
                Assert.That(transport.ConnectionData.Port,Is.EqualTo(invite.Port));
            }finally{UnityEngine.Object.DestroyImmediate(obj);}
        }

        [Test] public void UnprovisionedServerDoesNotSilentlyEnableSecureMode(){
            var obj=new GameObject("test transport");
            try{
                var transport=obj.AddComponent<UnityTransport>();
                Assert.That(RoomDtlsTransport.TryConfigureServer(transport,Invite(),CaPem,null,null,out var error),Is.False);
                Assert.That(error,Is.Not.Empty);
                Assert.That(transport.UseEncryption,Is.False);
            }finally{UnityEngine.Object.DestroyImmediate(obj);}
        }
    }
}
