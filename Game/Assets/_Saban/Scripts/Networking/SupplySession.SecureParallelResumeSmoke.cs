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
        private const string SecureParallelResumeFlag = "-supply-secure-parallel-resume-proof";
        private const int ParallelResumeSeat = 1;
        private const int ParallelResumeBeat = 2;
        private const int ParallelResumeMask = 1 | (1 << ParallelResumeBeat);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartSecureParallelResumeProof()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, SecureParallelResumeFlag);
            if (at < 0) return;
            if (Array.IndexOf(args, SecureProofFlag) >= 0 || at + 3 >= args.Length ||
                (args[at + 1] != "host" && args[at + 1] != "guest") ||
                !ushort.TryParse(args[at + 2], NumberStyles.None, CultureInfo.InvariantCulture, out ushort port) ||
                port < 1024 || Application.platform != RuntimePlatform.WindowsPlayer)
            { ParallelResumeFail("arguments"); return; }
            var session = UnityEngine.Object.FindFirstObjectByType<SupplySession>();
            if (session == null) { ParallelResumeFail("missing session"); return; }
            session.StartCoroutine(session.SecureParallelResumeProof(args[at + 1] == "host", port, args[at + 3]));
        }

        private static void ParallelResumeFail(string stage)
        {
            Debug.LogError("[Secure parallel resume proof] FAIL " + stage);
            Application.Quit(125);
        }

        private bool ParallelResumeRoundReady() =>
            View.Players.Length == 2 && View.Phase == SupplyPhase.Minigame && View.MiniOnly &&
            View.ParallelMini && View.FolkKind == SupplyFolkKind.JumpRope && View.Round == 1 && View.MiniId > 0;

        private bool ParallelResumeWindow(int mini, double start, double deadline) =>
            ParallelResumeRoundReady() && View.MiniId == mini &&
            View.MiniStart == start && View.MiniDeadline == deadline;

        private bool ParallelResumeGuestBound() =>
            SecureRoom && manager.IsConnectedClient && !tryingResume && connectionEpoch != 0 &&
            clientTicket.Seat == ParallelResumeSeat && LocalPlayer == ParallelResumeSeat &&
            View.Players.Length == 2 && View.Players[ParallelResumeSeat].Name == "Loopback Guest";

        private static bool ParallelResumeChallenge(SupplyView v, int sequence, int mask) =>
            v.MiniHasChallenge && v.MiniInputSequence == sequence && v.MiniStep == mask &&
            v.MiniPoints == 0 && v.MiniGoatGate == -1;

        private static bool ParallelResumePublicOnly(SupplyView v) =>
            !v.MiniHasChallenge && v.MiniInputSequence == -1 && v.MiniStep == 0 &&
            v.MiniPoints == 0 && v.MiniTarget == .5f && v.MiniGoatGate == -1;

        private bool ParallelResumeRanksOnce() =>
            View.MiniRanks.Length == 2 && View.MiniScores.Length == 2 &&
            View.MiniRanks[ParallelResumeSeat] == 1 && View.MiniRanks[0] == 2 &&
            View.MiniSeatStatuses.Length == 2 &&
            View.MiniSeatStatuses[ParallelResumeSeat] == FolkSeatStatus.TimedOut &&
            View.MiniSeatStatuses[0] == FolkSeatStatus.TimedOut &&
            View.MiniScores[0] == 0 && View.Players[0].MiniTotal == 0 &&
            View.MiniScores[ParallelResumeSeat] > 25000 && View.MiniScores[ParallelResumeSeat] <= 50000 &&
            View.Players[ParallelResumeSeat].MiniTotal == View.MiniScores[ParallelResumeSeat];

        private IEnumerator SecureParallelResumeProof(bool host, ushort port, string path)
        {
            yield return null;
            if (!StartSecureProofRoom(host, port, path))
            { ParallelResumeFail("DTLS fixture or secure start"); yield break; }

            if (host)
            {
                SetLobbyMode(true);
                if (!Rules.MiniOnly) { ParallelResumeFail("mini-only lobby mode"); yield break; }
                Debug.Log("[Secure parallel resume proof] HOST LISTENING loopback mini-only");
                yield return ProofUntil(() => MayStart, 22f);
                if (!MayStart) { ParallelResumeFail("secure lobby / guest ready"); yield break; }
                BeginLan();
            }
            else
            {
                bool Ready() => SecureProofGuestLobbyReady() && Rules.MiniOnly;
                yield return ProofUntil(Ready, 22f);
                if (!Ready()) { ParallelResumeFail("guest did not reach DTLS mini-only lobby"); yield break; }
                ReadyLobby(true);
            }
            yield return ProofUntil(ParallelResumeRoundReady, 12f);
            if (!ParallelResumeRoundReady())
            { ParallelResumeFail("round 1 parallel jump rope did not start"); yield break; }
            int mini = View.MiniId;
            double start = View.MiniStart, deadline = View.MiniDeadline;

            if (host)
            {
                var originalGame = game;
                var pawn = View.Players[ParallelResumeSeat];
                bool Accepted(int seq, int mask) =>
                    game == originalGame && ParallelResumeWindow(mini, start, deadline) &&
                    ParallelResumeChallenge(game.ViewFor(ParallelResumeSeat), seq, mask) &&
                    ParallelResumeChallenge(game.ViewFor(0), -1, 0) && ParallelResumePublicOnly(game.ViewFor(-1)) &&
                    View.Players[ParallelResumeSeat].MiniTotal == 0 && View.Players[0].MiniTotal == 0;
                yield return ProofUntil(() => Accepted(0, 1), 5f);
                if (!Accepted(0, 1))
                { ParallelResumeFail("host did not accept first beat for the guest only"); yield break; }

                ulong oldTransport = playerIds[ParallelResumeSeat];
                if (!reservations.TryGetBinding(oldTransport, out var old))
                { ParallelResumeFail("original binding absent"); yield break; }
                // The first acceptance has happened on the host. Keep publishing the normal
                // personalized state; no packet/clock injection or lost-ack timing claim.
                yield return new WaitForSecondsRealtime(.18f);
                if (!Accepted(0, 1))
                { ParallelResumeFail("first beat changed before forced loss"); yield break; }
                manager.DisconnectClient(oldTransport);
                Debug.Log($"[Secure parallel resume proof] HOST DROPPED after accepted MiniId={mini} seat=1 seq=0");

                bool Rebound() => SecureProofHostGuestBound(ParallelResumeSeat) &&
                    reservations.TryGetBinding(playerIds[ParallelResumeSeat], out var fresh) && fresh.Epoch == old.Epoch + 1;
                yield return ProofUntil(() => Rebound() || MatchClock >= deadline, 5f);
                if (!Rebound() || !Accepted(0, 1) || !ReferenceEquals(View.Players[ParallelResumeSeat], pawn))
                { ParallelResumeFail("rebind did not retain authoritative window and sequence"); yield break; }
                Debug.Log("[Secure parallel resume proof] HOST RESTORED same MiniId/seat/deadline and seq=0");
                yield return ProofUntil(() => Accepted(1, ParallelResumeMask) || MatchClock >= deadline, 5f);
                if (!Accepted(1, ParallelResumeMask))
                { ParallelResumeFail("next beat was not accepted once for the same seat"); yield break; }
                Debug.Log("[Secure parallel resume proof] HOST ACCEPTED seq=1 mask=5; other seat unplayed and no shared challenge");
            }
            else
            {
                bool FirstBeatReady() => ParallelResumeGuestBound() && ParallelResumeWindow(mini, start, deadline) &&
                    ParallelMiniTurn && ParallelResumeChallenge(MiniPerspective, -1, 0) &&
                    MiniElapsed >= SupplyFolkRules.JumpBeatCenter(MiniPerspective.MiniTarget, 0);
                yield return ProofUntil(FirstBeatReady, 5f);
                if (!FirstBeatReady() || MiniElapsed >= SupplyFolkRules.JumpBeatLength || !SubmitParallelMini(0))
                { ParallelResumeFail("guest did not send the first ordinary beat"); yield break; }
                ulong epoch = connectionEpoch;
                float seed = MiniPerspective.MiniTarget;
                yield return ProofUntil(() => ParallelResumeChallenge(MiniPerspective, 0, 1), 1f);
                if (!ParallelResumeChallenge(MiniPerspective, 0, 1))
                { ParallelResumeFail("guest did not observe initial accepted beat before loss"); yield break; }

                yield return ProofUntil(() => CanRejoin, 3.5f);
                if (!CanRejoin || !TryRejoin())
                { ParallelResumeFail("guest could not start secure rejoin"); yield break; }
                bool SameSeat() => ParallelResumeGuestBound() && connectionEpoch == epoch + 1 &&
                    ParallelResumeWindow(mini, start, deadline) && MiniPerspective.MiniTarget == seed;
                bool Restored() => SameSeat() && ParallelResumeChallenge(MiniPerspective, 0, 1);
                yield return ProofUntil(Restored, 4f);
                if (!Restored() || !SecureProofNoPrivateFields())
                { ParallelResumeFail("guest restored wrong seat, private challenge, clock or sequence"); yield break; }
                Debug.Log("[Secure parallel resume proof] GUEST RESTORED paused input sequence=0 and unchanged clock");
                double nextCenter = SupplyFolkRules.JumpBeatCenter(seed, ParallelResumeBeat);
                yield return ProofUntil(() => MiniElapsed >= nextCenter, 3f);
                if (!Restored() || MiniElapsed >= (ParallelResumeBeat + 1) * SupplyFolkRules.JumpBeatLength ||
                    !SubmitParallelMini(0))
                { ParallelResumeFail("guest did not send one ordinary next beat"); yield break; }
                yield return ProofUntil(() => SameSeat() && ParallelResumeChallenge(MiniPerspective, 1, ParallelResumeMask), 1f);
                if (!SameSeat() || !ParallelResumeChallenge(MiniPerspective, 1, ParallelResumeMask))
                { ParallelResumeFail("guest did not receive accepted seq=1 mask=5"); yield break; }
                Debug.Log("[Secure parallel resume proof] GUEST OBSERVED accepted seq=1 exactly on next chosen beat");
            }

            yield return ProofUntil(ParallelResumeRanksOnce, 5f);
            if (!ParallelResumeRanksOnce() || !ParallelResumeWindow(mini, start, deadline) ||
                !(host ? ParallelResumePublicOnly(game.ViewFor(-1)) : ParallelResumePublicOnly(MiniPerspective) && SecureProofNoPrivateFields()))
            { ParallelResumeFail("ranking, score awarded once or final challenge privacy"); yield break; }
            int score = View.MiniScores[ParallelResumeSeat];
            yield return new WaitForSecondsRealtime(.7f);
            if (!ParallelResumeRanksOnce() || View.MiniScores[ParallelResumeSeat] != score)
            { ParallelResumeFail("score changed or was added twice after ranking"); yield break; }
            Debug.Log($"[Secure parallel resume proof] {(host ? "HOST" : "GUEST")} COMPLETE two seats score={score} total-awarded-once");
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit(0);
        }
    }
}
#endif
