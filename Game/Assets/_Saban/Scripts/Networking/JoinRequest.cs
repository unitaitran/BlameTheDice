using System;
using System.Text;
using Saban.Core;

namespace Saban.Networking
{
    /// <summary>Connection payload: protocol and content versions, a per-launch identity and the requested name.</summary>
    public readonly struct JoinRequest
    {
        public const ushort ProtocolVersion = 2;
        public const ushort ContentVersion = 7;
        private const int HeaderBytes = 2 + 2 + 16 + 1;
        private const int MaxNameBytes = LobbyRoster.MaxDisplayNameLength * 4;

        public ushort Protocol { get; }
        public ushort Content { get; }
        public Guid Identity { get; }
        public string Name { get; }
        public Guid ResumeMatch { get; }
        public byte ResumeSlot { get; }
        public byte[] ResumeToken { get; }
        public bool IsResume => ResumeToken != null;
        private const int ResumeBytes = 33;

        public JoinRequest(ushort protocol, ushort content, Guid identity, string name,
            Guid resumeMatch = default, byte resumeSlot = 0, byte[] resumeToken = null)
        {
            Protocol = protocol;
            Content = content;
            Identity = identity;
            Name = name ?? string.Empty;
            ResumeMatch = resumeMatch;
            ResumeSlot = resumeSlot;
            ResumeToken = resumeToken;
        }

        public bool VersionMatches => Protocol == ProtocolVersion && Content == ContentVersion;

        public byte[] Encode()
        {
            byte[] name = Encoding.UTF8.GetBytes(LobbyRoster.SanitizeName(Name));
            if (IsResume && (ResumeToken.Length != LobbyRoster.ReconnectTokenBytes || ResumeMatch == Guid.Empty ||
                ResumeSlot < 1 || ResumeSlot > MatchRules.Mvp.MaxPlayers))
                throw new ArgumentException("Invalid reconnect credential.");
            var payload = new byte[HeaderBytes + name.Length + (IsResume ? ResumeBytes : 0)];
            payload[0] = (byte)Protocol;
            payload[1] = (byte)(Protocol >> 8);
            payload[2] = (byte)Content;
            payload[3] = (byte)(Content >> 8);
            Identity.ToByteArray().CopyTo(payload, 4);
            payload[20] = (byte)name.Length;
            name.CopyTo(payload, HeaderBytes);
            if (IsResume)
            {
                int tail = HeaderBytes + name.Length;
                payload[tail] = ResumeSlot;
                ResumeMatch.ToByteArray().CopyTo(payload, tail + 1);
                ResumeToken.CopyTo(payload, tail + 17);
            }
            return payload;
        }

        public static bool TryDecode(byte[] payload, out JoinRequest request)
        {
            request = default;
            if (payload == null || payload.Length < HeaderBytes || payload[20] > MaxNameBytes)
                return false;
            int tail = HeaderBytes + payload[20];
            bool resume = payload.Length == tail + ResumeBytes;
            if (!resume && payload.Length != tail) return false;

            var identityBytes = new byte[16];
            Array.Copy(payload, 4, identityBytes, 0, 16);
            string name;
            try
            {
                name = new UTF8Encoding(false, true).GetString(payload, HeaderBytes, payload[20]);
            }
            catch (ArgumentException)
            {
                return false;
            }

            Guid match = default;
            byte slot = 0;
            byte[] token = null;
            if (resume)
            {
                slot = payload[tail];
                var matchBytes = new byte[16];
                Array.Copy(payload, tail + 1, matchBytes, 0, 16);
                match = new Guid(matchBytes);
                if (slot < 1 || slot > MatchRules.Mvp.MaxPlayers || match == Guid.Empty) return false;
                token = new byte[LobbyRoster.ReconnectTokenBytes];
                Array.Copy(payload, tail + 17, token, 0, token.Length);
            }
            request = new JoinRequest((ushort)(payload[0] | payload[1] << 8), (ushort)(payload[2] | payload[3] << 8),
                new Guid(identityBytes), name, match, slot, token);
            return true;
        }
    }

    /// <summary>Stable reason codes carried in NGO's disconnect reason so clients can show why they were refused.</summary>
    public static class JoinRefusal
    {
        private const string Prefix = "saban:";

        public static string Encode(LobbyRejection rejection) => Prefix + rejection;

        public static string EncodeVersionMismatch() => Prefix + "Version";

        public static bool TryDecode(string reason, out LobbyRejection rejection, out bool versionMismatch)
        {
            rejection = LobbyRejection.None;
            versionMismatch = false;
            if (reason == null || !reason.StartsWith(Prefix, StringComparison.Ordinal))
                return false;

            string code = reason.Substring(Prefix.Length).Trim();
            if (code == "Version")
            {
                versionMismatch = true;
                return true;
            }

            return Enum.TryParse(code, false, out rejection) && rejection != LobbyRejection.None;
        }
    }
}
