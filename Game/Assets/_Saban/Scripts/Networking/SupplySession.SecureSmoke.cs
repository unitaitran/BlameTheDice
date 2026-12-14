#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using Saban.Core;
using UnityEngine;

namespace Saban.Networking
{
    public sealed partial class SupplySession
    {
        private const string SecureProofFlag = "-supply-secure-reconnect-proof";
        private const string SecureProofDns = "blame-dice-fixture.invalid";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartSecureReconnectProof()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, SecureProofFlag);
            if (at < 0) return;
            if (at + 3 >= args.Length ||
                (args[at + 1] != "host" && args[at + 1] != "guest") ||
                !ushort.TryParse(args[at + 2], NumberStyles.None, CultureInfo.InvariantCulture, out ushort port) ||
                port < 1024 || Application.platform != RuntimePlatform.WindowsPlayer)
            {
                SecureProofFail("arguments");
                return;
            }
            var session = UnityEngine.Object.FindFirstObjectByType<SupplySession>();
            if (session == null)
            {
                SecureProofFail("missing session");
                return;
            }
            string path = args[at + 3];
            session.StartCoroutine(session.SecureReconnectProof(args[at + 1] == "host", port, path));
        }

        private static void SecureProofFail(string stage)
        {
            Debug.LogError("[Secure reconnect proof] FAIL " + stage);
            Application.Quit(122);
        }

        private bool StartSecureProofRoom(bool host, ushort port, string path)
        {
            try
            {
                var room = new Guid("3954312b-c915-4ad1-bff0-b3baf53b5564");
                string ca = File.ReadAllText(Path.Combine(path, "lab-ca.pem"));
                if (!RoomTrustInvite.TryCreate(room, "127.0.0.1", port, SecureProofDns, ca, out var invite))
                    return false;
                if (!host) return JoinSecuredLan(invite.Encode(), invite.Fingerprint, "Loopback Guest");
                return HostSecuredLan(invite.Encode(),
                    File.ReadAllText(Path.Combine(path, "lab-server.pem")),
                    File.ReadAllText(Path.Combine(path, "lab-server-key.pem")),
                    "Loopback Host", "127.0.0.1");
            }
            catch (Exception)
            {
                // Do not log any PEM, file content, credential, or invitation.
                return false;
            }
        }

        private static IEnumerator ProofUntil(Func<bool> ready, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < until) yield return null;
        }

        private bool SecureProofGuestLobbyReady() =>
            SecureRoom && manager.IsConnectedClient && RoomSeats.Length == 2;

        private bool SecureProofHostGuestBound(int seat) =>
            seat < playerIds.Count && reservations != null &&
            reservations.TryGetBinding(playerIds[seat], out var binding) && binding.Seat == seat;

        private bool SecureProofGuestSeat(int seat) =>
            SecureRoom && manager.IsConnectedClient && !tryingResume && connectionEpoch != 0 &&
            clientTicket.Seat == seat && LocalPlayer == seat &&
            View.Players.Length == 2 && View.Active == 0 && View.Phase == SupplyPhase.Roll &&
            View.Players[seat].Name == "Loopback Guest";

        private bool SecureProofNoPrivateFields() =>
            View.PrivateTargetMask == 0 && (View.PrivatePull == null || View.PrivatePull.Length == 0) &&
            Array.TrueForAll(View.Players, p => p.Cargo == 0 && p.Health == 0 && !p.HasBox &&
                p.Item == SupplyItem.None && p.Offer == SupplyItem.None && (p.Gifts == null || p.Gifts.Length == 0));

        private IEnumerator SecureReconnectProof(bool host, ushort port, string path)
        {
            yield return null;
            if (!StartSecureProofRoom(host, port, path))
            {
                SecureProofFail("DTLS fixture or secure start");
                yield break;
            }
            if (host)
            {
                Debug.Log("[Secure reconnect proof] HOST LISTENING loopback");
                yield return ProofUntil(() => MayStart, 24f);
                if (!MayStart) { SecureProofFail("secure lobby / guest ready"); yield break; }
                BeginLan();
                const int seat = 1;
                if (game == null || !SecureProofHostGuestBound(seat))
                { SecureProofFail("initial authoritative seat"); yield break; }
                var match = game;
                var original = View.Players[seat];
                int score = original.Delivered, total = View.Delivered, node = original.Node, character = original.Character;
                // Give the initial personalized ticket and snapshot time to arrive before disconnecting.
                yield return new WaitForSecondsRealtime(1.25f);
                for (int cycle = 1; cycle <= 3; cycle++)
                {
                    ulong oldTransport = playerIds[seat];
                    if (!reservations.TryGetBinding(oldTransport, out var before))
                    { SecureProofFail("missing live seat before loss"); yield break; }
                    manager.DisconnectClient(oldTransport);
                    Func<bool> rebound = () => SecureProofHostGuestBound(seat) &&
                        reservations.TryGetBinding(playerIds[seat], out var after) && after.Epoch == before.Epoch + 1;
                    yield return ProofUntil(rebound, 12f);
                    if (!rebound() || game != match || View.Players.Length != 2 ||
                        !ReferenceEquals(View.Players[seat], original) || !original.Human ||
                        original.Character != character || original.Node != node || original.Delivered != score ||
                        View.Phase != SupplyPhase.Roll || View.Active != 0 || View.Round != 1 ||
                        View.Delivered != total || View.RollSerial != 0 || View.LandingSerial != 0)
                    { SecureProofFail("host seat / state invariant"); yield break; }
                    Debug.Log($"[Secure reconnect proof] HOST PASS cycle={cycle} seat={seat} no-score-or-roll-change");
                    yield return new WaitForSecondsRealtime(1.25f);
                }
                Debug.Log("[Secure reconnect proof] HOST COMPLETE three valid rejoins");
                yield return new WaitForSecondsRealtime(2.5f);
            }
            else
            {
                yield return ProofUntil(SecureProofGuestLobbyReady, 22f);
                if (!SecureProofGuestLobbyReady()) { SecureProofFail("guest DTLS lobby"); yield break; }
                ReadyLobby(true);
                const int seat = 1;
                yield return ProofUntil(() => SecureProofGuestSeat(seat), 12f);
                if (!SecureProofGuestSeat(seat) || !SecureProofNoPrivateFields())
                { SecureProofFail("initial personalized snapshot"); yield break; }
                ulong epoch = connectionEpoch;
                int node = View.Players[seat].Node, character = View.Players[seat].Character;
                for (int cycle = 1; cycle <= 3; cycle++)
                {
                    yield return ProofUntil(() => CanRejoin, 14f);
                    if (!CanRejoin || !TryRejoin())
                    { SecureProofFail("guest reservation / resume start"); yield break; }
                    ulong nextEpoch = epoch + 1;
                    yield return ProofUntil(() => SecureProofGuestSeat(seat) && connectionEpoch == nextEpoch, 10f);
                    if (!SecureProofGuestSeat(seat) || connectionEpoch != nextEpoch || !SecureProofNoPrivateFields() ||
                        View.Players[seat].Node != node || View.Players[seat].Character != character ||
                        View.Round != 1 || View.RollSerial != 0 || View.LandingSerial != 0 || View.Delivered != 0)
                    { SecureProofFail("guest seat / privacy / state invariant"); yield break; }
                    epoch = nextEpoch;
                    Debug.Log($"[Secure reconnect proof] GUEST PASS cycle={cycle} seat={seat} private-fields-hidden");
                }
                Debug.Log("[Secure reconnect proof] GUEST COMPLETE three valid rejoins");
                yield return new WaitForSecondsRealtime(2.25f);
            }
            Application.Quit(0);
        }
    }
}
#endif
