using System.Collections.Generic;
using Saban.Ctf;
using Saban.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Saban.Networking
{
    /// <summary>
    /// Arena-scene presenter for networked CTF. Reads the keyboard and sends intents through
    /// <see cref="CtfNetworkState"/>; draws server snapshots, interpolated about 100 ms behind server time.
    /// The host goes through exactly the same path as a client.
    /// </summary>
    public sealed class NetworkCtfSource : CtfSessionSource
    {
        private const double InterpolationDelay = .1, MoveInterval = .05;

        [SerializeField] private InputActionAsset controls;

        private NetworkBootstrap bootstrap;
        private CtfNetworkState state;
        private InputAction move, pickup, tagAction;
        private CtfSnapshot snapshot = CtfSnapshot.Empty;
        private readonly Dictionary<int, Vector2> previousPositions = new Dictionary<int, Vector2>();
        private Vector2 lastSent;
        private double nextMove;
        private int signature;

        public override CtfSnapshot Snapshot => snapshot;
        public override double Now => bootstrap != null ? bootstrap.ServerTime : 0;
        public override bool IsLocalPractice => false;
        public override void Restart() { }

        public void Configure(InputActionAsset controls) => this.controls = controls;

        public override int GeneralOf(int slot)
        {
            if (bootstrap != null)
                foreach (LobbyPeerView peer in bootstrap.Snapshot.Peers)
                    if (peer.Slot == slot)
                        return peer.Character;
            return slot - 1;
        }

        private void OnEnable()
        {
            bootstrap = FindAnyObjectByType<NetworkBootstrap>();
            state = FindAnyObjectByType<CtfNetworkState>();
            if (bootstrap == null || state == null)
            {
                Debug.LogError("[Saban CTF Net] arena loaded without a LAN session.", this);
                enabled = false;
                return;
            }
            if (controls != null)
            {
                InputActionMap map = controls.FindActionMap(LocalCtfSession.MapName, true);
                move = map.FindAction("Move", true);
                pickup = map.FindAction("Pickup", true);
                tagAction = map.FindAction("Tag", true);
                map.Enable();
            }
            Rebuild(true);
        }

        private void OnDisable()
        {
            if (controls != null)
                controls.FindActionMap(LocalCtfSession.MapName)?.Disable();
        }

        private void Update()
        {
            LanSessionSnapshot session = bootstrap.Snapshot;
            if (session.InputEnabled && !bootstrap.ExternalCtfInput && move != null)
            {
                Vector2 direction = Saban.Core.PlayerInputGate.Blocked ? Vector2.zero : Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
                double now = Time.realtimeSinceStartupAsDouble;
                // Send on change, and keep refreshing while held because the server expires input after 0.35 s.
                if ((direction - lastSent).sqrMagnitude > 1e-4f || (direction != Vector2.zero && now >= nextMove))
                {
                    state.SendMove(direction);
                    lastSent = direction;
                    nextMove = now + MoveInterval;
                }
                if (!Saban.Core.PlayerInputGate.Blocked && pickup.WasPressedThisFrame())
                    state.SendAction(CtfAction.Pickup, session.LocalSlot);
                if (!Saban.Core.PlayerInputGate.Blocked && tagAction.WasPressedThisFrame())
                    state.SendAction(CtfAction.Tag, session.LocalSlot);
            }
            Rebuild(false);
        }

        private void Rebuild(bool force)
        {
            CtfNetSnapshot latest = state.Latest, previous = state.Previous;
            // A late unreliable packet from an earlier run must never be drawn in this one.
            if (latest.Players == null || latest.Round != bootstrap.Snapshot.Round)
            {
                snapshot = CtfSnapshot.Empty;
                Notify(force, 0);
                return;
            }

            LanSessionSnapshot session = bootstrap.Snapshot;
            CtfNetResult final = state.Result;
            bool finished = latest.Finished || (final.Round == latest.Round && final.Present != 0);
            double renderTime = bootstrap.ServerTime - InterpolationDelay;
            double span = latest.ServerTime - previous.ServerTime;
            float t = span > 1e-6 ? Mathf.Clamp01((float)((renderTime - previous.ServerTime) / span)) : 1;

            previousPositions.Clear();
            if (previous.Players != null)
                foreach (CtfNetPlayer player in previous.Players)
                    previousPositions[player.Slot] = player.Position;

            var players = new CtfPlayerView[latest.Players.Length];
            for (int i = 0; i < players.Length; i++)
            {
                CtfNetPlayer p = latest.Players[i];
                Vector2 position = previousPositions.TryGetValue(p.Slot, out Vector2 before)
                    ? Vector2.Lerp(before, p.Position, t) : p.Position;
                int score = finished && final.Round == latest.Round && final.Has(p.Slot) ? final.Score(p.Slot) : p.Score;
                players[i] = new CtfPlayerView(p.Slot, NameOf(session, p.Slot), position, p.Facing, p.Carried, score,
                    p.Rank, p.Connected, p.Stunned);
            }
            var flags = new CtfFlagView[latest.Flags.Length];
            for (int i = 0; i < flags.Length; i++)
            {
                CtfNetFlag f = latest.Flags[i];
                flags[i] = new CtfFlagView(f.Id, f.State, f.Position, f.Carrier);
            }
            snapshot = new CtfSnapshot(latest.EndsAt, finished, session.LocalSlot, players, flags);

            int next = (finished ? 1 : 0) * 31 + session.LocalSlot;
            foreach (CtfPlayerView p in players)
                next = unchecked(next * 397 ^ (p.Score * 7 + p.CarriedFlag) * 31 ^ p.Rank * 4 +
                    (p.Connected ? 2 : 0) + (p.Stunned ? 1 : 0));
            Notify(force, next);
        }

        private void Notify(bool force, int next)
        {
            if (!force && next == signature)
                return;
            signature = next;
            NotifyChanged();
        }

        private static string NameOf(LanSessionSnapshot session, int slot)
        {
            foreach (LobbyPeerView peer in session.Peers)
                if (peer.Slot == slot)
                    return peer.DisplayName;
            return $"Phe {slot}";
        }
    }
}
