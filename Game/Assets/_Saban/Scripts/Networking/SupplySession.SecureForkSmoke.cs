#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Globalization;
using Saban.Core;
using UnityEngine;

namespace Saban.Networking
{
    public sealed partial class SupplySession
    {
        private const string SecureForkProofFlag = "-supply-secure-fork-proof";
        private const int ForkProofSeat = 1, ForkProofNode = 4, ForkProofHumanExit = 50, ForkProofBotExit = 5;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartSecureForkProof()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, SecureForkProofFlag);
            if (at < 0) return;
            if (Array.IndexOf(args, SecureProofFlag) >= 0 || at + 4 >= args.Length ||
                (args[at + 1] != "host" && args[at + 1] != "guest") ||
                !ushort.TryParse(args[at + 2], NumberStyles.None, CultureInfo.InvariantCulture, out ushort port) ||
                port < 1024 || (args[at + 4] != "early" && args[at + 4] != "late") ||
                Application.platform != RuntimePlatform.WindowsPlayer)
            { ForkProofFail("arguments"); return; }

            bool late = args[at + 4] == "late";
            float delay = 12f;
            if (late && at + 5 < args.Length && !args[at + 5].StartsWith("-", StringComparison.Ordinal) &&
                (!float.TryParse(args[at + 5], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out delay) ||
                 delay < 3f || delay > 36f))
            { ForkProofFail("late delay must be 3-36s and leave time inside the 45s lease"); return; }

            var session = UnityEngine.Object.FindFirstObjectByType<SupplySession>();
            if (session == null) { ForkProofFail("missing session"); return; }
            session.StartCoroutine(session.SecureForkProof(args[at + 1] == "host", port, args[at + 3], late, delay));
        }

        private static void ForkProofFail(string stage)
        {
            Debug.LogError("[Secure fork proof] FAIL " + stage);
            Application.Quit(124);
        }

        private bool HasSeededForkChoice()
        {
            if (View.Players.Length != 2 || View.Active != ForkProofSeat || View.Phase != SupplyPhase.Fork ||
                View.Players[ForkProofSeat].Node != ForkProofNode || View.Round != 1 ||
                View.Roll != 1 || View.Left != 1 || View.RollSerial != 0 || View.LandingSerial != 0) return false;
            int[] exits = View.Next(ForkProofNode);
            return exits.Length == 2 && Array.IndexOf(exits, ForkProofHumanExit) >= 0 &&
                Array.IndexOf(exits, ForkProofBotExit) >= 0;
        }

        private bool ForkProofLanding(int target) =>
            View.Players.Length == 2 && View.Round == 1 && View.Phase != SupplyPhase.Fork &&
            View.Players[ForkProofSeat].Node == target && View.LastFrom == ForkProofNode &&
            View.LastTo == target && View.LandingNode == target && View.Left == 0 &&
            View.LandingSerial == 1 && View.RollSerial == 0 && View.Delivered == 0 &&
            View.Players[ForkProofSeat].Delivered == 0;

        private bool ForkProofGuestBound() =>
            SecureRoom && manager.IsConnectedClient && !tryingResume && connectionEpoch != 0 &&
            clientTicket.Seat == ForkProofSeat && LocalPlayer == ForkProofSeat &&
            View.Players.Length == 2 && View.Players[ForkProofSeat].Name == "Loopback Guest";

        private IEnumerator SecureForkProof(bool host, ushort port, string path, bool late, float delay)
        {
            yield return null;
            if (!StartSecureProofRoom(host, port, path))
            { ForkProofFail("DTLS fixture or secure start"); yield break; }
            string mode = late ? "late" : "early";
            int target = late ? ForkProofBotExit : ForkProofHumanExit;
            if (host)
            {
                Debug.Log("[Secure fork proof] HOST LISTENING loopback " + mode);
                yield return ProofUntil(() => MayStart, 24f);
                if (!MayStart) { ForkProofFail("secure lobby / guest ready"); yield break; }
                BeginLan();
                if (game == null || !SecureProofHostGuestBound(ForkProofSeat))
                { ForkProofFail("initial authoritative seat"); yield break; }
                var match = game;
                var pawn = View.Players[ForkProofSeat];
                int character = pawn.Character;
                // Seed only the pending choice and a private sentinel item; use the normal scheduler.
                // Safe absent-seat fallback follows the default public exit (depot 5).
                pawn.Node = ForkProofNode;
                pawn.Cargo = 0;
                pawn.Item = SupplyItem.Sand;
                View.Active = ForkProofSeat;
                View.Phase = SupplyPhase.Fork;
                View.Roll = View.Left = 1;
                View.Revision++;
                int armedRevision = View.Revision;
                Schedule();
                Publish(true);
                yield return new WaitForSecondsRealtime(1.75f);
                if (!HasSeededForkChoice() || View.Revision != armedRevision)
                { ForkProofFail("fixture changed before loss"); yield break; }

                ulong originalTransport = playerIds[ForkProofSeat];
                if (!reservations.TryGetBinding(originalTransport, out var before))
                { ForkProofFail("original binding absent"); yield break; }
                bool Rebound() => SecureProofHostGuestBound(ForkProofSeat) &&
                    reservations.TryGetBinding(playerIds[ForkProofSeat], out var after) && after.Epoch == before.Epoch + 1;
                manager.DisconnectClient(originalTransport);

                if (late)
                {
                    // Confirm that real fallback lands BEFORE the guest rejoins, not after rebind.
                    yield return ProofUntil(() => ForkProofLanding(target) || Rebound(), delay + 4f);
                    if (!ForkProofLanding(target) || Rebound())
                    { ForkProofFail("bot did not finish the fork while the guest was absent"); yield break; }
                    Debug.Log("[Secure fork proof] HOST FALLBACK while absent destination=5");
                }

                yield return ProofUntil(Rebound, late ? 12f : 10f);
                if (!Rebound() || game != match || !ReferenceEquals(View.Players[ForkProofSeat], pawn) ||
                    !pawn.Human || pawn.Character != character)
                { ForkProofFail("seat or player changed on rejoin"); yield break; }
                if (!late)
                {
                    // The guest waits to demonstrate that the restored choice was available before input.
                    if (!HasSeededForkChoice() || View.Revision != armedRevision)
                    { ForkProofFail("human choice changed before early rebind"); yield break; }
                    Debug.Log("[Secure fork proof] HOST PRESERVED fork=4 pips=1 exits=5/50");
                    yield return ProofUntil(() => ForkProofLanding(target), 8f);
                }

                if (!ForkProofLanding(target))
                { ForkProofFail("missing expected single landing"); yield break; }
                yield return new WaitForSecondsRealtime(2.2f);
                bool landedOnce = ForkProofLanding(target);
                bool stillBound = Rebound() && pawn.Human;
                bool cargoUnchanged = pawn.Cargo == 0;
                bool itemUnchanged = pawn.Item == SupplyItem.Sand;
                bool trapsUnchanged = View.Traps == 0;
                if (!landedOnce || !stillBound || !cargoUnchanged || !itemUnchanged || !trapsUnchanged)
                {
                    ForkProofFail($"mode={mode} tile={View.Tile(target)} landedOnce={landedOnce} " +
                        $"stillBound={stillBound} cargoUnchanged={cargoUnchanged} " +
                        $"itemUnchanged={itemUnchanged} trapsUnchanged={trapsUnchanged}");
                    yield break;
                }
                Debug.Log($"[Secure fork proof] HOST COMPLETE {mode} seat=1 destination={target} landings=1");
                yield return new WaitForSecondsRealtime(1.5f);
            }
            else
            {
                yield return ProofUntil(SecureProofGuestLobbyReady, 22f);
                if (!SecureProofGuestLobbyReady())
                { ForkProofFail("guest did not reach DTLS lobby"); yield break; }
                ReadyLobby(true);
                yield return ProofUntil(() => ForkProofGuestBound() && HasSeededForkChoice(), 12f);
                if (!ForkProofGuestBound() || !HasSeededForkChoice())
                { ForkProofFail("guest did not see the pre-loss fork"); yield break; }
                int phaseRevision = View.Revision;
                int character = View.Players[ForkProofSeat].Character;
                ulong epoch = connectionEpoch;
                Debug.Log("[Secure fork proof] GUEST OBSERVED pre-loss fork=4 pips=1 exits=5/50");
                yield return ProofUntil(() => CanRejoin, 9f);
                if (!CanRejoin) { ForkProofFail("guest reservation absent"); yield break; }
                yield return new WaitForSecondsRealtime(late ? delay : .45f);
                if (!TryRejoin()) { ForkProofFail("guest failed to start rejoin"); yield break; }
                bool SameGuest() => ForkProofGuestBound() && connectionEpoch == epoch + 1 &&
                    View.Players[ForkProofSeat].Character == character;
                bool PhaseMatches() => late ? ForkProofLanding(target) : HasSeededForkChoice() && View.Revision == phaseRevision;
                yield return ProofUntil(() => SameGuest() && PhaseMatches(), 9f);
                if (!SameGuest() || !PhaseMatches())
                { ForkProofFail("stale/mutated fork or different seat"); yield break; }
                if (!late)
                {
                    Debug.Log("[Secure fork proof] GUEST RESTORED active fork before ordinary input");
                    yield return new WaitForSecondsRealtime(.8f);
                }
                // Early: legitimate user choice. Late: ordinary client API for the old branch,
                // which must do nothing once the host already resolved that window.
                Act(SupplyMove.Branch, ForkProofHumanExit);
                yield return ProofUntil(() => SameGuest() && ForkProofLanding(target), 6f);
                yield return new WaitForSecondsRealtime(.8f);
                if (!SameGuest() || !ForkProofLanding(target))
                { ForkProofFail("host did not apply exactly one valid branch"); yield break; }
                Debug.Log($"[Secure fork proof] GUEST COMPLETE {mode} seat=1 destination={target} landings=1");
                // Stay connected through the host verification window. A second, post-landing
                // disconnect would test the normal Action fallback, not fork recovery.
                yield return new WaitForSecondsRealtime(3.5f);
            }

            Application.Quit(0);
        }
    }
}
#endif
