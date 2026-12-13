using System;
using System.Collections.Generic;
using System.Linq;
using Saban.Combat;
using Saban.Core;
using Saban.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Saban.Networking
{
    public sealed partial class NetworkCombatSource : CombatHudSource, ICombatPresentation
    {
        [SerializeField] private NetworkBootstrap bootstrap;
        [SerializeField] private CombatNetworkState state;
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private SquadView squadPrefab;
        private readonly List<CombatSquad> selected = new List<CombatSquad>();
        private readonly Dictionary<int, int> merit = new Dictionary<int, int>();
        private GameObject boardRoot;
        private Camera view;
        private InputActionMap input;
        private CombatReplica board;
        private string matchId;
        private OrderResult? lastReply;
        private double replyUntil;
        private bool active;
        private MatchPhase inputPhase;
        private LanSessionSnapshot Session => bootstrap.Snapshot;

        public override string FinalResult => state.FinalResult;
        public override IReadOnlyList<int> RoundFeedback => state.Latest.Feedback ?? Array.Empty<int>();
        public override MapStatus MapStatus => board?.MapStatus ?? default;
        public override bool Visible => Session.MatchStarted && CombatNetworkState.ShowsBoard(Session.Phase);
        public override int LocalSlot => Session.LocalSlot;
        public override MatchPhase Phase => Session.Phase;
        public override int Round => Session.Round;
        public override double Remaining => Math.Max(0, Session.PhaseEndServerTime - bootstrap.ServerTime);
        public override IReadOnlyList<ObjectiveState> Objectives => board?.Objectives ?? Array.Empty<ObjectiveState>();
        public override IReadOnlyDictionary<int, int> MeritMilli => merit;
        public override IReadOnlyList<CombatSquad> Selected => selected;
        public override OrderResult? LastReply => Time.unscaledTimeAsDouble < replyUntil ? lastReply : null;
        public override bool CanReturn => Session.CanReturnToLobby;
        public override void Leave() => bootstrap.Leave();
        public override void ReturnToLobby() => bootstrap.ReturnToLobby();

        public ICombatBoard Board => board;
        public PlayerSlotId Controlled => LocalSlot > 0 ? new PlayerSlotId(LocalSlot) : default;
        public bool RevealAll => false;
        private static bool EditingText => EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject != null &&
            (EventSystem.current.currentSelectedGameObject.GetComponent("TMP_InputField") != null ||
             EventSystem.current.currentSelectedGameObject.GetComponent<UnityEngine.UI.InputField>() != null);
        public bool KeyboardEnabled => !PlayerInputGate.Blocked && bootstrap.MatchInputReady && active && TacticalInputPolicy.Allows(Phase, Remaining, EditingText);
        public InputActionAsset Controls => controls;

        public bool Sees(CombatSquad squad) => board?.Squad(squad.Id) == squad;

        private void OnEnable()
        {
            state.FrameReceived += Receive;
            state.ReplyReceived += OnReply;
        }

        private void OnDisable()
        {
            if (state != null)
            {
                state.FrameReceived -= Receive;
                state.ReplyReceived -= OnReply;
            }
            SetActive(false);
        }

        private void Update()
        {
            if (!Session.MatchStarted)
            {
                SetActive(false);
                board = null;
                matchId = null;
                merit.Clear();
                selected.Clear();
                groups.Clear();
                reserves.Clear();
                selectedReserve = 0;
                return;
            }

            SetActive(Visible && board != null && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null);
            if (inputPhase != Phase)
            {
                inputPhase = Phase;
                ClearAim();
                nextPreview = 0;
            }
            if (KeyboardEnabled)
                ReadTacticalInput();
            else
                ClearAim();
        }

        private void SetActive(bool show)
        {
            if (active == show)
                return;
            active = show;
            if (!show)
            {
                input?.Disable();
                ClearAim();
                if (boardRoot != null)
                    boardRoot.SetActive(false);
                return;
            }

            if (boardRoot == null)
                CreateView();
            input.Enable();
            boardRoot.SetActive(true);
        }

        private void CreateView()
        {
            input = controls.FindActionMap(LocalCombatSession.MapName, true);
            boardRoot = new GameObject("LAN Combat");
            boardRoot.transform.SetParent(transform, false);
            var terrain = new GameObject("Field geometry");
            terrain.transform.SetParent(boardRoot.transform, false);
            terrain.AddComponent<CombatFieldView>().ConfigureRemote(this, squadPrefab);

            var cameraObject = new GameObject("LAN Combat Camera");
            cameraObject.transform.SetParent(boardRoot.transform, false);
            view = cameraObject.AddComponent<Camera>();
            var lightObject = new GameObject("Combat light");
            lightObject.transform.SetParent(boardRoot.transform, false);
            lightObject.transform.localRotation = Quaternion.Euler(46, -32, 0);
            var sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.42f;
            sun.color = new Color(1, .93f, .78f);
            sun.shadows = LightShadows.Soft;
            view.depth = 40;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.16f, .21f, .18f);
            view.farClipPlane = 160;
            rig = cameraObject.AddComponent<CombatCamera>();
            rig.ConfigureRemote(this);
            BaseState home = board.Bases.FirstOrDefault(b => b.Slot.Value == LocalSlot);
            rig.Look(home?.Position ?? board.Map.Size * .5f, 38);
        }

        private void Receive(CombatNetFrame frame)
        {
            LanSessionSnapshot snapshot = Session;
            if (!snapshot.MatchStarted || snapshot.LocalSlot <= 0 || frame.Round != snapshot.Round ||
                frame.Phase != (byte)snapshot.Phase)
                return;
            if (board == null || matchId != snapshot.MatchCode)
            {
                var spawns = snapshot.Peers.Where(p => p.SpawnPoint >= 0)
                    .ToDictionary(p => new PlayerSlotId(p.Slot), p => p.SpawnPoint);
                if (spawns.Count < MatchRules.Mvp.MinPlayers)
                    return;
                board = new CombatReplica(DienBienLayout.Create(CombatRules.Mvp.SquadRadius), spawns);
                matchId = snapshot.MatchCode;
            }

            board.BeginFrame(frame.BattleTime);
            board.SetMapStatus(new MapStatus(frame.Corridor, (StrikeStage)frame.Strike, frame.ImpactIn,
                frame.BridgeOpen, frame.RepairSlot, frame.RepairFraction));
            foreach (CombatNetSquad squad in frame.Squads)
                board.SetSquad(new UnitId(squad.Id), new PlayerSlotId(squad.Owner), (UnitKind)squad.Kind,
                    squad.Position, squad.Heading, squad.Health, squad.Suppression, (SquadStatus)squad.Status,
                    squad.Moving, (SquadOrder)squad.Order);
            for (int index = 0; index < frame.Objectives.Length; index++)
            {
                CombatNetObjective objective = frame.Objectives[index];
                board.SetObjective(index, objective.Owner, objective.Capturing, objective.Progress / 20f, objective.Contested);
            }
            for (int index = 0; index < board.Bases.Count; index++)
                board.SetBase(index, (frame.ProtectedBases & (1 << (board.Bases[index].Slot.Value - 1))) != 0);
            board.EndFrame();

            merit.Clear();
            foreach (BaseState home in board.Bases)
                merit.Add(home.Slot.Value, frame.Merit[home.Slot.Value]);
            UnitId[] remembered = selected.Select(s => s.Id).ToArray();
            SetSelection(remembered.Select(board.Squad), false);
            RefreshReserves();
        }

        private void OnReply(OrderResult result)
        {
            lastReply = result;
            replyUntil = Time.unscaledTimeAsDouble + 2.5;
        }

        private CombatSquad Pick(Vector2 point, bool friendly) => board.Squads
            .Where(s => s.IsActive && (s.Owner.Value == LocalSlot) == friendly && (s.Position - point).sqrMagnitude <= 2.56f)
            .OrderBy(s => (s.Position - point).sqrMagnitude).ThenBy(s => s.Id.Value).FirstOrDefault();
    }
}
