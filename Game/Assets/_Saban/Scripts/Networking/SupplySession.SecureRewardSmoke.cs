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
        // Post-commit recovery proof: the guest must see the result before the induced disconnect.
        // This deliberately does not simulate packet loss or claim to cover the lost-ack interval.
        private const string SecureRewardProofFlag = "-supply-secure-reward-proof";
        private const int RewardSeat = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartSecureRewardProof()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, SecureRewardProofFlag);
            if (at < 0) return;
            if (Array.IndexOf(args, SecureProofFlag) >= 0 || at + 3 >= args.Length ||
                (args[at + 1] != "host" && args[at + 1] != "guest") ||
                !ushort.TryParse(args[at + 2], NumberStyles.None, CultureInfo.InvariantCulture, out ushort port) ||
                port < 1024 || Application.platform != RuntimePlatform.WindowsPlayer)
            {
                RewardProofFail("arguments");
                return;
            }
            var session = UnityEngine.Object.FindFirstObjectByType<SupplySession>();
            if (session == null) { RewardProofFail("missing session"); return; }
            session.StartCoroutine(session.SecureRewardProof(args[at + 1] == "host", port, args[at + 3]));
        }

        private static void RewardProofFail(string stage)
        {
            Debug.LogError("[Secure reward proof] FAIL " + stage);
            Application.Quit(123);
        }

        private bool SecureRewardGuestAt(SupplyPhase phase, int active) =>
            SecureRoom && manager.IsConnectedClient && !tryingResume && connectionEpoch != 0 &&
            clientTicket.Seat == RewardSeat && LocalPlayer == RewardSeat &&
            View.Players.Length == 2 && View.Players[RewardSeat].Name == "Loopback Guest" &&
            View.Round == 1 && View.Phase == phase && View.Active == active;

        private IEnumerator SecureRewardProof(bool host, ushort port, string path)
        {
            yield return null;
            if (!StartSecureProofRoom(host, port, path))
            { RewardProofFail("DTLS fixture or secure start"); yield break; }

            if (host)
            {
                Debug.Log("[Secure reward proof] HOST LISTENING loopback");
                yield return ProofUntil(() => MayStart, 24f);
                if (!MayStart) { RewardProofFail("secure lobby / guest ready"); yield break; }
                BeginLan();
                if (game == null || !SecureProofHostGuestBound(RewardSeat))
                { RewardProofFail("initial authoritative seat"); yield break; }
                var match = game;
                var pawn = View.Players[RewardSeat];
                int node = pawn.Node, character = pawn.Character, score = pawn.Delivered, total = View.Delivered;
                // Seed the reward choice only. The guest's ordinary Act travels through
                // authenticated OnIntent and the real ClaimGift command, not fixture mutation.
                View.Active = RewardSeat;
                View.Phase = SupplyPhase.Action;
                View.Revision++;
                pawn.Item = SupplyItem.None;
                pawn.Gifts = new[] { SupplyItem.Bicycle, SupplyItem.Plank };
                int armedRevision = View.Revision;
                Schedule();
                Publish(true);
                bool CommittedExactlyOnce() => game == match && View.Players.Length == 2 &&
                    ReferenceEquals(View.Players[RewardSeat], pawn) && pawn.Node == node &&
                    pawn.Character == character && pawn.Item == SupplyItem.Bicycle &&
                    pawn.Gifts.Length == 1 && pawn.Gifts[0] == SupplyItem.Plank &&
                    pawn.Delivered == score && View.Delivered == total && View.RollSerial == 0 &&
                    View.LandingSerial == 0 && View.Revision == armedRevision + 1 &&
                    View.Round == 1 && View.Active == 0 && View.Phase == SupplyPhase.Minigame;
                yield return ProofUntil(CommittedExactlyOnce, 12f);
                if (!CommittedExactlyOnce()) { RewardProofFail("real claim did not commit once"); yield break; }
                Debug.Log("[Secure reward proof] HOST COMMITTED one gift; second gift remains; no score change");
                // Guest independently asserts its pre-loss snapshot showed the post-claim phase.
                yield return new WaitForSecondsRealtime(2f);
                ulong oldTransport = playerIds[RewardSeat];
                if (!reservations.TryGetBinding(oldTransport, out var before))
                { RewardProofFail("missing binding before post-commit loss"); yield break; }
                manager.DisconnectClient(oldTransport);
                bool Rebound() => SecureProofHostGuestBound(RewardSeat) &&
                    reservations.TryGetBinding(playerIds[RewardSeat], out var after) && after.Epoch == before.Epoch + 1;
                yield return ProofUntil(Rebound, 12f);
                if (!Rebound() || !pawn.Human || !CommittedExactlyOnce())
                { RewardProofFail("authoritative post-rejoin reward changed"); yield break; }
                yield return new WaitForSecondsRealtime(2f);
                if (!CommittedExactlyOnce())
                { RewardProofFail("late duplicate gift or score change"); yield break; }
                Debug.Log("[Secure reward proof] HOST COMPLETE post-commit; claim=1 pending=1 score-delta=0");
                yield return new WaitForSecondsRealtime(2f);
            }
            else
            {
                yield return ProofUntil(SecureProofGuestLobbyReady, 22f);
                if (!SecureProofGuestLobbyReady()) { RewardProofFail("guest DTLS lobby"); yield break; }
                ReadyLobby(true);
                bool IsChoice() => SecureRewardGuestAt(SupplyPhase.Action, RewardSeat) &&
                    View.Players[RewardSeat].Gifts.Length == 2 &&
                    View.Players[RewardSeat].Gifts[0] == SupplyItem.Bicycle && View.Players[RewardSeat].Item == SupplyItem.None;
                yield return ProofUntil(IsChoice, 12f);
                if (!IsChoice()) { RewardProofFail("guest did not receive private reward choice"); yield break; }
                int initialRevision = View.Revision;
                int node = View.Players[RewardSeat].Node, character = View.Players[RewardSeat].Character;
                ulong epoch = connectionEpoch;
                Act(SupplyMove.ClaimGift);
                bool AtCommittedSnapshot() => SecureRewardGuestAt(SupplyPhase.Minigame, 0) &&
                    View.Players[RewardSeat].Node == node && View.Players[RewardSeat].Character == character &&
                    View.Revision == initialRevision + 1 && SecureProofNoPrivateFields();
                yield return ProofUntil(AtCommittedSnapshot, 6f);
                if (!AtCommittedSnapshot())
                { RewardProofFail("guest did not see committed outcome before loss"); yield break; }
                Debug.Log("[Secure reward proof] GUEST OBSERVED COMMIT before loss");
                yield return ProofUntil(() => CanRejoin, 9f);
                if (!CanRejoin || !TryRejoin())
                { RewardProofFail("guest reservation / resume start"); yield break; }
                bool Restored() => connectionEpoch == epoch + 1 && AtCommittedSnapshot();
                yield return ProofUntil(Restored, 10f);
                if (!Restored())
                { RewardProofFail("stale phase, seat, revision or privacy after resume"); yield break; }
                // Ordinary user-side intent is now out of turn; it cannot claim the remaining gift.
                Act(SupplyMove.ClaimGift);
                yield return new WaitForSecondsRealtime(1f);
                if (!Restored())
                { RewardProofFail("old action resurfaced on the recovered client"); yield break; }
                Debug.Log("[Secure reward proof] GUEST COMPLETE post-commit current phase restored; private fields hidden");
                yield return new WaitForSecondsRealtime(1f);
            }

            Application.Quit(0);
        }
    }
}
#endif
