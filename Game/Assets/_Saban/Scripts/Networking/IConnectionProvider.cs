namespace Saban.Networking
{
    /// <summary>
    /// Connection backend only; approval, roster, RPCs and scenes stay in the game session.
    /// Address/port are opaque to the service: a future Steam provider can interpret a peer/lobby ID
    /// instead of an IP endpoint. Configuration must not start networking or change the join payload.
    /// </summary>
    public interface IConnectionProvider
    {
        bool IsListening { get; }
        bool ShutdownInProgress { get; }
        bool TryConfigure(bool host, string address, string port);
        bool Start(bool host, byte[] connectionData);
        void Shutdown();
    }
}
