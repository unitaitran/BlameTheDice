using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Saban.Core;
using Saban.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Saban.Ctf
{
    /// <summary>
    /// DevCTF: runs the authoritative <see cref="CtfRound"/> in this process on the local clock, with no networking.
    /// The keyboard drives one character at a time; Tab hands it to the next one so a single tester can try tags,
    /// drops and regrabs. This is a debug harness, not a product bot.
    /// </summary>
    public sealed class LocalCtfSession : CtfSessionSource
    {
        public const string PlayersArgument = "-saban-ctf-players";
        public const string MapName = "Ctf";

        [SerializeField] private InputActionAsset controls;
        [SerializeField, Range(2, 6)] private int players = 4;
        [SerializeField] private bool logEvents = true;

        private InputAction move, pickup, tagAction, switchPlayer, restart;
        private CtfRound round;
        private CtfSnapshot snapshot = CtfSnapshot.Empty;
        private int controlled, signature, rounds;
        private double clockOrigin;

        public CtfRound Round => round;
        public int Controlled => controlled;
        public int PlayerCount => players;
        public int RoundsStarted => rounds;
        public InputActionAsset Controls => controls;
        /// <summary>Scripted checks turn the keyboard off so stray key presses cannot change their outcome.</summary>
        public bool KeyboardEnabled { get; set; } = true;
        public override CtfSnapshot Snapshot => snapshot;
        public override double Now => Time.realtimeSinceStartupAsDouble - clockOrigin;
        public override bool IsLocalPractice => true;

        public void Configure(InputActionAsset controls, int players)
        {
            this.controls = controls;
            this.players = Mathf.Clamp(players, MatchRules.Mvp.MinPlayers, MatchRules.Mvp.MaxPlayers);
        }

        private void Awake()
        {
            clockOrigin = Time.realtimeSinceStartupAsDouble;
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, PlayersArgument);
            if (index >= 0 && index + 1 < args.Length &&
                int.TryParse(args[index + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
                players = Mathf.Clamp(count, MatchRules.Mvp.MinPlayers, MatchRules.Mvp.MaxPlayers);
        }

        private void OnEnable()
        {
            if (controls == null)
            {
                Debug.LogError("[Saban CTF] LocalCtfSession has no input actions.", this);
                enabled = false;
                return;
            }

            InputActionMap map = controls.FindActionMap(MapName, true);
            move = map.FindAction("Move", true);
            pickup = map.FindAction("Pickup", true);
            tagAction = map.FindAction("Tag", true);
            switchPlayer = map.FindAction("SwitchPlayer", true);
            restart = map.FindAction("Restart", true);
            map.Enable();
            if (round == null)
                Restart();
        }

        private void OnDisable()
        {
            if (controls != null)
                controls.FindActionMap(MapName)?.Disable();
        }

        /// <summary>Discards the old round with its flags, scores and listeners and starts a clean one.</summary>
        public override void Restart()
        {
            Detach(round);
            var roster = new MatchRoster(Enumerable.Range(1, players).Select(slot => new PlayerSlotId(slot)), MatchRules.Mvp);
            var names = new Dictionary<int, string>();
            foreach (PlayerSlotId slot in roster.Slots)
                names[slot.Value] = Generals.Get(GeneralOf(slot.Value)).Name;

            round = new CtfRound(new RoundId(1), roster, names, Now);
            round.PickedUp += OnPickedUp;
            round.Delivered += OnDelivered;
            round.Tagged += OnTagged;
            controlled = roster.Slots[0].Value;
            rounds++;
            Log($"round {rounds} started with {players} players, ends at {round.EndsAt:0.00}");
            Publish(true);
        }

        /// <summary>Gives the keyboard to the next character; the released one stops moving.</summary>
        public void SelectNext()
        {
            if (round == null)
                return;
            round.Move(controlled, Vector2.zero, Now);
            controlled = controlled % players + 1;
            Publish(true);
        }

        /// <summary>Harness input for a character not driven by the keyboard. Goes through the same validation.</summary>
        public bool Inject(int slot, Vector2 direction) => Apply(round != null && round.Move(slot, direction, Now));

        public bool Inject(int slot, CtfAction action) => Apply(round != null && round.Act(slot, action, Now));

        private bool Apply(bool accepted)
        {
            if (accepted)
                Publish(false);
            return accepted;
        }

        private void Update()
        {
            if (round == null)
                return;

            double now = Now;
            if (!KeyboardEnabled)
            {
                Advance(now);
                return;
            }
            if (switchPlayer.WasPressedThisFrame())
                SelectNext();

            if (!round.Finished)
            {
                round.Move(controlled, move.ReadValue<Vector2>(), now);
                if (pickup.WasPressedThisFrame() && !round.Act(controlled, CtfAction.Pickup, now))
                    Log($"slot {controlled} pickup refused");
                if (tagAction.WasPressedThisFrame() && !round.Act(controlled, CtfAction.Tag, now))
                    Log($"slot {controlled} tag missed or refused");
            }
            else if (restart.WasPressedThisFrame())
            {
                Restart();
                return;
            }

            Advance(now);
        }

        private void Advance(double now)
        {
            bool wasFinished = round.Finished;
            round.Advance(now);
            if (!wasFinished && round.Finished)
                Log("final " + string.Join(", ", round.Result.OrderBy(pair => pair.Key.Value)
                    .Select(pair => $"slot {pair.Key.Value}={pair.Value}")));
            Publish(false);
        }

        private void Publish(bool force)
        {
            snapshot = round.Snapshot(controlled);
            // The HUD redraws on discrete changes only; views poll positions every frame.
            int next = Hash(snapshot.Finished ? 1 : 0, snapshot.LocalSlot);
            foreach (CtfPlayerView player in snapshot.Players)
                next = Hash(next, player.Score * 7 + player.CarriedFlag, player.Rank * 4 +
                    (player.Connected ? 2 : 0) + (player.Stunned ? 1 : 0));
            if (!force && next == signature)
                return;
            signature = next;
            NotifyChanged();
        }

        private static int Hash(int a, int b, int c = 0) => unchecked((a * 397 ^ b) * 397 ^ c);

        private void Detach(CtfRound old)
        {
            if (old == null)
                return;
            old.PickedUp -= OnPickedUp;
            old.Delivered -= OnDelivered;
            old.Tagged -= OnTagged;
        }

        private void OnPickedUp(int flag, int slot) => Log($"slot {slot} won pickup of flag {flag}");
        private void OnDelivered(int flag, int slot) => Log($"slot {slot} delivered flag {flag}");
        private void OnTagged(int tagger, int carrier, int flag) => Log($"slot {tagger} tagged slot {carrier}; flag {flag} dropped");

        private void Log(string message)
        {
            if (logEvents)
                Debug.Log($"[Saban CTF] t={Now:0.00} {message}");
        }
    }
}
