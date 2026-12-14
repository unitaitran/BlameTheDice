using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Saban.Networking
{
    /// <summary>All Unity Transport selection, endpoint configuration and NGO lifecycle calls live here.</summary>
    public sealed class DirectIpConnectionProvider : IConnectionProvider
    {
        private readonly NetworkManager manager;
        private readonly UnityTransport transport;

        public DirectIpConnectionProvider(NetworkManager manager, NetworkTransport transport)
        {
            this.manager = manager != null ? manager : throw new ArgumentNullException(nameof(manager));
            this.transport = transport as UnityTransport;
            if (this.transport == null)
                throw new ArgumentException("Direct IP requires a Unity Transport component.", nameof(transport));
        }

        /// <summary>Editor composition uses the same backend selection without depending on its concrete type.</summary>
        public static NetworkTransport CreateTransport(GameObject target) => target.AddComponent<UnityTransport>();

        public bool IsListening => manager.IsListening;
        public bool ShutdownInProgress => manager.ShutdownInProgress;

        public bool TryConfigure(bool host, string address, string port)
        {
            if (!LanEndpoint.TryParse(address, port, out var ip, out ushort portNumber))
                return false;
            manager.NetworkConfig.NetworkTransport = transport;
            // Room snapshots may reach seven peers after simultaneous minigame input.
            transport.MaxPacketQueueSize = Math.Max(transport.MaxPacketQueueSize, 512);
            transport.SetConnectionData(ip.ToString(), portNumber, host ? "0.0.0.0" : null);
            return true;
        }

        public bool Start(bool host, byte[] connectionData)
        {
            manager.NetworkConfig.ConnectionData = connectionData;
            return host ? manager.StartHost() : manager.StartClient();
        }

        public void Shutdown() => manager.Shutdown();
    }
}
