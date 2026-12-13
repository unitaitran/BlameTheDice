using System;

namespace Saban.Networking
{
    public enum ConnectionStartResult { Started, Busy, InvalidEndpoint, StartFailed }

    /// <summary>Single entry point for connection lifecycle, independent of the selected transport.</summary>
    public sealed class NetworkSessionService
    {
        private readonly IConnectionProvider provider;

        public NetworkSessionService(IConnectionProvider provider)
        {
            this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
        }

        public bool CanStart => !provider.IsListening && !provider.ShutdownInProgress;

        public ConnectionStartResult Start(bool host, string address, string port, byte[] connectionData)
        {
            if (!CanStart)
                return ConnectionStartResult.Busy;
            if (!provider.TryConfigure(host, address, port))
                return ConnectionStartResult.InvalidEndpoint;
            return provider.Start(host, connectionData) ? ConnectionStartResult.Started : ConnectionStartResult.StartFailed;
        }

        public void Shutdown() => provider.Shutdown();
    }
}
