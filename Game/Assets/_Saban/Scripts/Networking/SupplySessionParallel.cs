using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using Saban.Core;

namespace Saban.Networking
{
    public sealed partial class SupplySession
    {
        private const string ParallelIntent = "saban.folk.parallel.intent.1";
        private int sentMiniId = -1, sentSequence = -1;
        private int miniPerspectiveRevision = -1, miniPerspectiveSeat = -1;
        private SupplyView miniPerspective;
        private double nextParallelPublish;

        public SupplyView MiniPerspective
        {
            get
            {
                if (!View.ParallelMini || game == null || View.Phase != SupplyPhase.Minigame) return View;
                if (miniPerspective == null || miniPerspectiveRevision != View.Revision || miniPerspectiveSeat != LocalPlayer)
                {
                    miniPerspective = game.ViewFor(LocalPlayer);
                    miniPerspectiveRevision = View.Revision;
                    miniPerspectiveSeat = LocalPlayer;
                }
                return miniPerspective;
            }
        }

        public bool ParallelMiniTurn => View.ParallelMini && View.Phase == SupplyPhase.Minigame &&
            LocalPlayer >= 0 && LocalPlayer < View.Players.Length && MiniPerspective.MiniHasChallenge &&
            MiniElapsed >= 0 && MatchClock < View.MiniDeadline;

        private void ResetParallelClient()
        {
            sentMiniId = sentSequence = -1;
            miniPerspectiveRevision = miniPerspectiveSeat = -1;
            miniPerspective = null;
            nextParallelPublish = 0;
        }

        public bool SubmitParallelMini(int arg)
        {
            if (!ParallelMiniTurn || leavePending || arg < 0 || arg > 3) return false;
            var perspective = MiniPerspective;
            if (sentMiniId != perspective.MiniId)
            {
                sentMiniId = perspective.MiniId;
                sentSequence = perspective.MiniInputSequence;
            }
            int sequence = ++sentSequence;
            if (game != null)
            {
                if (!game.PressParallel(LocalPlayer, sentMiniId, sequence, arg, MatchClock)) return false;
                TraceParallel(LocalPlayer, sentMiniId);
                return true;
            }
            if (!online || !manager.IsConnectedClient || !registered) return false;
            if(secureMode&&connectionEpoch==0)return false;
            using var writer = new FastBufferWriter(secureMode?28:12, Allocator.Temp);
            writer.WriteValueSafe(sentMiniId);
            writer.WriteValueSafe(sequence);
            writer.WriteValueSafe(arg);
            WriteIntentLease(writer);
            manager.CustomMessagingManager.SendNamedMessage(ParallelIntent, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            return true;
        }

        private void OnParallelIntent(ulong sender, FastBufferReader reader)
        {
            if (!IsHost || game == null || !View.ParallelMini ||
                View.Phase != SupplyPhase.Minigame || reader.Length - reader.Position != (secureMode?28:12)) return;
            reader.ReadValueSafe(out int miniId);
            reader.ReadValueSafe(out int sequence);
            reader.ReadValueSafe(out int arg);
            if (miniId != View.MiniId || sequence < 0 || arg < 0 || arg > 3) return;
            if(!ValidateIntentLease(sender,reader,(ulong)miniId,(ulong)View.MiniId,out int seat)||
                seat<0||seat>=View.Players.Length||!View.Players[seat].Human)return;
            if (!game.PressParallel(seat, miniId, sequence, arg, MatchClock)) return;
            TraceParallel(seat, miniId);
        }

        private void UpdateParallelState()
        {
            game.TickParallel(MatchClock);
            double now=Time.unscaledTimeAsDouble;
            if (View.Revision == lastPublished || (View.Phase == SupplyPhase.Minigame && now < nextParallelPublish)) return;
            // Coalesce input from up to eight players instead of fan-out per keypress.
            nextParallelPublish = now + .04;
            Publish();
        }

        private void TraceParallel(int seat, int miniId)
        {
            if (Trace) Debug.Log($"[Parallel LAN] accepted seat={seat} mini={miniId}");
        }
    }
}
