using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace Saban.Networking
{
    public static class LanEndpoint
    {
        public const string Loopback = "127.0.0.1";
        public const ushort DefaultPort = 7777;

        public static bool TryParse(string address, string port, out IPAddress ip, out ushort portNumber)
        {
            ip = null;
            portNumber = 0;
            return address != null && IPAddress.TryParse(address.Trim(), out ip) &&
                ip.AddressFamily == AddressFamily.InterNetwork && ip.ToString() == address.Trim() &&
                ip.GetAddressBytes()[0] is > 0 and < 224 &&
                ushort.TryParse(port?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out portNumber) &&
                portNumber != 0;
        }
    }
}
