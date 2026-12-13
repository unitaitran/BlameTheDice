using System;
using NUnit.Framework;
using Saban.Core;
using Saban.Networking;

namespace Saban.Tests
{
    public sealed class JoinRequestTests
    {
        [Test]
        public void RoundTripsVietnameseNameAndIdentity()
        {
            var identity = Guid.NewGuid();
            byte[] payload = new JoinRequest(JoinRequest.ProtocolVersion, JoinRequest.ContentVersion, identity,
                "Trường Sơn").Encode();

            Assert.That(JoinRequest.TryDecode(payload, out JoinRequest decoded), Is.True);
            Assert.That(decoded.Identity, Is.EqualTo(identity));
            Assert.That(decoded.Name, Is.EqualTo("Trường Sơn"));
            Assert.That(decoded.VersionMatches, Is.True);
        }

        [Test]
        public void RejectsTruncatedPaddedOrInvalidUtf8Payloads()
        {
            byte[] valid = new JoinRequest(JoinRequest.ProtocolVersion, JoinRequest.ContentVersion, Guid.NewGuid(),
                "An").Encode();

            Assert.That(JoinRequest.TryDecode(null, out _), Is.False);
            Assert.That(JoinRequest.TryDecode(new byte[] { 1 }, out _), Is.False);
            Assert.That(JoinRequest.TryDecode(valid[..^1], out _), Is.False);
            byte[] padded = new byte[valid.Length + 1];
            valid.CopyTo(padded, 0);
            Assert.That(JoinRequest.TryDecode(padded, out _), Is.False);

            byte[] badUtf8 = (byte[])valid.Clone();
            badUtf8[^1] = 0xFF;
            Assert.That(JoinRequest.TryDecode(badUtf8, out _), Is.False);
        }

        [Test]
        public void VersionMismatchDecodesButDoesNotMatch()
        {
            byte[] payload = new JoinRequest(JoinRequest.ProtocolVersion, (ushort)(JoinRequest.ContentVersion + 1), Guid.NewGuid(),
                "An").Encode();
            Assert.That(JoinRequest.TryDecode(payload, out JoinRequest decoded), Is.True);
            Assert.That(decoded.VersionMatches, Is.False);
        }

        [TestCase(LobbyRejection.Full)]
        [TestCase(LobbyRejection.MatchInProgress)]
        [TestCase(LobbyRejection.DuplicateIdentity)]
        public void RefusalCodesSurviveTheDisconnectReason(LobbyRejection rejection)
        {
            Assert.That(JoinRefusal.TryDecode(JoinRefusal.Encode(rejection), out LobbyRejection decoded, out bool version),
                Is.True);
            Assert.That(decoded, Is.EqualTo(rejection));
            Assert.That(version, Is.False);
            Assert.That(JoinRefusal.TryDecode(JoinRefusal.EncodeVersionMismatch(), out _, out version), Is.True);
            Assert.That(version, Is.True);
            Assert.That(JoinRefusal.TryDecode("[Disconnect Event] timeout", out _, out _), Is.False);
        }
    }
}
