using NUnit.Framework;
using Saban.Networking;

namespace Saban.Tests
{
    public sealed class NetworkSessionServiceTests
    {
        [Test]
        public void BootstrapDoesNotBypassConnectionProvider()
        {
            string bootstrap = System.IO.File.ReadAllText(System.IO.Path.Combine(
                UnityEngine.Application.dataPath, "_Saban/Scripts/Networking/NetworkBootstrap.cs"));
            Assert.That(bootstrap, Does.Not.Contain("manager.StartHost("));
            Assert.That(bootstrap, Does.Not.Contain("manager.StartClient("));
            Assert.That(bootstrap, Does.Not.Contain("manager.Shutdown("));
            Assert.That(bootstrap, Does.Not.Contain("UnityTransport"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RoutesOpaqueDestinationAndApprovalPayloadToSelectedProvider(bool host)
        {
            var provider = new RecordingProvider();
            var service = new NetworkSessionService(provider);
            byte[] payload = { 1, 2, 3 };
            Assert.That(service.Start(host, "steam-peer-or-lobby", "opaque-option", payload),
                Is.EqualTo(ConnectionStartResult.Started));
            Assert.That(provider.Host, Is.EqualTo(host));
            Assert.That(provider.Address, Is.EqualTo("steam-peer-or-lobby"));
            Assert.That(provider.Port, Is.EqualTo("opaque-option"));
            Assert.That(provider.Payload, Is.SameAs(payload));
            Assert.That(provider.Configures, Is.EqualTo(1));
            Assert.That(provider.Starts, Is.EqualTo(1));
            service.Shutdown();
            Assert.That(provider.Shutdowns, Is.EqualTo(1));
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void DoesNotReconfigureOrStartDuringAnActiveSessionOrShutdown(bool listening, bool shuttingDown)
        {
            var provider = new RecordingProvider { IsListening = listening, ShutdownInProgress = shuttingDown };
            var service = new NetworkSessionService(provider);
            Assert.That(service.CanStart, Is.False);
            Assert.That(service.Start(true, "127.0.0.1", "7777", new byte[0]), Is.EqualTo(ConnectionStartResult.Busy));
            Assert.That(provider.Configures, Is.Zero);
            Assert.That(provider.Starts, Is.Zero);
        }

        [Test]
        public void InvalidConfigurationNeverStartsAndFailedStartCanBeRetried()
        {
            var provider = new RecordingProvider { Valid = false };
            var service = new NetworkSessionService(provider);
            Assert.That(service.Start(false, "bad", "0", new byte[0]), Is.EqualTo(ConnectionStartResult.InvalidEndpoint));
            Assert.That(provider.Starts, Is.Zero);
            provider.Valid = true;
            provider.Started = false;
            Assert.That(service.Start(false, "127.0.0.1", "7777", new byte[0]), Is.EqualTo(ConnectionStartResult.StartFailed));
            provider.Started = true;
            Assert.That(service.Start(false, "127.0.0.1", "7777", new byte[0]), Is.EqualTo(ConnectionStartResult.Started));
        }

        [TestCase(true, "127.0.0.1", "7777", "0.0.0.0")]
        [TestCase(false, "100.101.102.103", "65535", "100.101.102.103")]
        public void DirectIpConfiguresRealTransportWithoutStartingNetwork(bool host, string address, string port, string listen)
        {
            var target = new UnityEngine.GameObject("Provider test");
            try
            {
                var manager = target.AddComponent<Unity.Netcode.NetworkManager>();
                var transport = DirectIpConnectionProvider.CreateTransport(target);
                var provider = new DirectIpConnectionProvider(manager, transport);
                Assert.That(provider.TryConfigure(host, address, port), Is.True);
                Assert.That(manager.NetworkConfig.NetworkTransport, Is.SameAs(transport));
                object data = transport.GetType().GetField("ConnectionData").GetValue(transport);
                Assert.That(data.GetType().GetField("Address").GetValue(data), Is.EqualTo(address));
                Assert.That(data.GetType().GetField("Port").GetValue(data), Is.EqualTo(ushort.Parse(port)));
                Assert.That(data.GetType().GetField("ServerListenAddress").GetValue(data), Is.EqualTo(listen));
                Assert.That(provider.IsListening, Is.False);
                Assert.That(provider.ShutdownInProgress, Is.False);
                Assert.That(provider.TryConfigure(host, "0.0.0.0", "0"), Is.False);
                Assert.That(transport.GetType().GetField("ConnectionData").GetValue(transport), Is.EqualTo(data));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private sealed class RecordingProvider : IConnectionProvider
        {
            public bool IsListening { get; set; }
            public bool ShutdownInProgress { get; set; }
            public bool Valid = true, Started = true, Host;
            public string Address, Port;
            public byte[] Payload;
            public int Configures, Starts, Shutdowns;
            public bool TryConfigure(bool host, string address, string port)
            {
                Configures++;
                Host = host;
                Address = address;
                Port = port;
                return Valid;
            }
            public bool Start(bool host, byte[] connectionData)
            {
                Starts++;
                Host = host;
                Payload = connectionData;
                return Started;
            }
            public void Shutdown() => Shutdowns++;
        }

        [Test]
        public void SessionExposesAnInjectableTransportIndependentProvider()
        {
            var assembly = typeof(NetworkBootstrap).Assembly;
            var provider = assembly.GetType("Saban.Networking.IConnectionProvider");
            Assert.That(provider, Is.Not.Null, "Connection backend must have a replaceable contract.");
            Assert.That(provider.IsInterface, Is.True);
            var service = assembly.GetType("Saban.Networking.NetworkSessionService");
            Assert.That(service, Is.Not.Null);
            Assert.That(service.GetConstructor(new[] { provider }), Is.Not.Null);
        }
    }
}
