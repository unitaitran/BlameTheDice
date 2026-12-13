using NUnit.Framework;
using Saban.Core;
using Saban.Networking;

namespace Saban.Tests
{
    public sealed class LanSessionTests
    {
        [TestCase("127.0.0.1", "7777", true)]
        [TestCase("192.168.42.50", "65535", true)]
        [TestCase("192.168.42.50", "65536", false)]
        [TestCase("127.0.0.1", "0", false)]
        [TestCase("0.0.0.0", "7777", false)]
        [TestCase("224.0.0.1", "7777", false)]
        [TestCase("127.1", "7777", false)]
        [TestCase("::1", "7777", false)]
        [TestCase("localhost", "7777", false)]
        public void AcceptsOnlyDirectUnicastIpv4AndValidPort(string address, string port, bool expected)
        {
            Assert.That(LanEndpoint.TryParse(address, port, out _, out _), Is.EqualTo(expected));
        }

        [Test]
        public void ValidationRejectsTargetSlotBeforeAnyChangeAndEnforcesServerTime()
        {
            var action = new SampleAction();
            Assert.That(action.Apply(2, 1, 1, 1, MatchPhase.Planning, true, 10, 15),
                Is.EqualTo(SampleResult.WrongOwner));
            Assert.That(action.Apply(2, 2, 1, 1, MatchPhase.Planning, false, 10, 15),
                Is.EqualTo(SampleResult.WrongPhase));
            Assert.That(action.Apply(2, 2, 1, 1, MatchPhase.Lobby, true, 10, 15),
                Is.EqualTo(SampleResult.WrongPhase));
            Assert.That(action.Apply(2, 2, 1, 1, MatchPhase.Planning, true, 15, 15),
                Is.EqualTo(SampleResult.WrongPhase));
            Assert.That(action.Value, Is.Zero);
            Assert.That(action.Apply(2, 2, 1, 1, MatchPhase.Planning, true, 14.999, 15),
                Is.EqualTo(SampleResult.Applied));
            Assert.That(action.Value, Is.EqualTo(1));
        }

        [Test]
        public void ReplayDetectionChecksBothSequenceAndRequestId()
        {
            var action = new SampleAction();
            Assert.That(action.Apply(2, 2, 10, 7, MatchPhase.Planning, true, 10, 15),
                Is.EqualTo(SampleResult.Applied));
            Assert.That(action.Apply(2, 2, 10, 8, MatchPhase.Planning, true, 10, 15),
                Is.EqualTo(SampleResult.Replay));
            Assert.That(action.Apply(2, 2, 11, 7, MatchPhase.Planning, true, 10, 15),
                Is.EqualTo(SampleResult.Replay));
            Assert.That(action.Apply(2, 2, 11, 8, MatchPhase.Planning, true, 10, 15),
                Is.EqualTo(SampleResult.Applied));
            Assert.That(action.Value, Is.EqualTo(2));
        }
    }
}
