using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Security.Cryptography;
using Saban.Core;
using Saban.Ctf;
using Saban.Combat;
using Saban.Presentation;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Saban.Networking
{
    public sealed class NetworkBootstrap : LanSessionSource
    {
        public const string MatchScene = "DevNetworkMatch";
        /// <summary>Capture the Flag arena, loaded additively for each run and unloaded after its results.</summary>
        public const string ArenaScene = "CtfArena";
        private const double PendingTimeoutSeconds = 15;
        private const string ResumeRetryReason = "saban:ReconnectRetry";
        private const string ResumeExpiredReason = "saban:ReconnectExpired";
        private const string HostLeftReason = "saban:HostLeft";
        [SerializeField] private NetworkManager manager;
        // Keep the serialized field name/reference so existing scenes need no migration.
        [SerializeField] private NetworkTransport transport;
        private NetworkSessionService session;
        [SerializeField] private DevSessionState networkState;
        [SerializeField] private CtfNetworkState ctf;
        [SerializeField] private DraftNetworkState draft;
        [SerializeField] private CombatNetworkState combat;

        private static readonly RandomNumberGenerator Random = RandomNumberGenerator.Create();
        private readonly Dictionary<ulong, PlayerSlotId> clientSlots = new Dictionary<ulong, PlayerSlotId>();
        private readonly Dictionary<int, SampleAction> samples = new Dictionary<int, SampleAction>();
        private readonly Dictionary<ulong, uint> lobbySequences = new Dictionary<ulong, uint>();
        private readonly HashSet<ulong> sceneAcknowledged = new HashSet<ulong>();
        private readonly HashSet<ulong> loadExpected = new HashSet<ulong>();
        private readonly HashSet<ulong> tokenUndelivered = new HashSet<ulong>();
        private readonly HashSet<ulong> arenaAcknowledged = new HashSet<ulong>();
        private readonly HashSet<ulong> arenaExpected = new HashSet<ulong>();
        private bool localArenaReady;
        private bool arenaBusy;
        private CtfRules ctfRules = CtfRules.Mvp;
        private readonly MatchCoordinator coordinator = new MatchCoordinator();
        internal MatchCoordinator Coordinator => coordinator;
        internal int RejoinedForSmoke { get; private set; }
        internal bool InterruptPeerForSmoke(int stableSlot)
        {
            if (!manager.IsServer) return false;
            foreach (var pair in clientSlots.ToArray())
            {
                if (pair.Value.Value != stableSlot || pair.Key == NetworkManager.ServerClientId) continue;
                manager.DisconnectClient(pair.Key);
                return true;
            }
            return false;
        }
        private bool developerTiming;
        private double planningSeconds = 45, resultsSeconds = 15;

        private LobbyRoster lobby;
        private NetworkSceneManager sceneEvents;
        private LanSessionStatus status;
        private LanNotice notice;
        private bool localSceneReady;
        private bool lobbyOpen;
        private bool returningToLobby;
        private bool leaveAfterReturn;
        private uint nextSequence;
        private AsyncOperation unloading;
        private Guid identity = Guid.NewGuid();
        private string displayName = "Người chơi";
        private ulong tokenHigh, tokenLow;
        private bool hasToken;
        private readonly Dictionary<ulong, PlayerSlotId> rejoining = new Dictionary<ulong, PlayerSlotId>();
        private string resumeAddress, resumePort;
        private Guid resumeMatch;
        private int resumeSlot;
        private ulong resumeHigh, resumeLow;
        private double resumeUntil, nextResumeAt, resumeAttemptAt;
        private bool resumeJoining;
        private bool remoteReserved => resumeMatch != Guid.Empty && resumeSlot > 0;
        internal bool MatchInputReady => networkState != null && networkState.IsSpawned && localSceneReady &&
            (status == LanSessionStatus.Host || status == LanSessionStatus.Client) &&
            !resumeJoining && !networkState.Phase.Loading && networkState.FindPeer(manager.LocalClientId).Slot > 0;
        private LobbyPeerView[] peerViews = Array.Empty<LobbyPeerView>();
        private bool peerViewsStale = true;

        public override event Action Changed;

        /// <summary>Diagnostics drive CTF intents themselves; the arena presenter then leaves the keyboard alone.</summary>
        internal bool ExternalCtfInput { get; set; }

        internal CtfNetworkState Ctf => ctf;
        internal DraftNetworkState Draft => draft;
        internal CombatNetworkState Combat => combat;
        public override double ServerTime => manager != null && manager.IsListening ? manager.ServerTime.Time : 0;

        public override string DisplayName
        {
            get => displayName;
            set => displayName = LobbyRoster.SanitizeName(value);
        }

        /// <summary>Diagnostics only: lets a smoke run reuse one identity to prove duplicate rejection.</summary>
        internal Guid Identity
        {
            get => identity;
            set => identity = value == Guid.Empty ? Guid.NewGuid() : value;
        }

        public override LanSessionSnapshot Snapshot
        {
            get
            {
                bool spawned = networkState != null && networkState.IsSpawned;
                DevPhaseState phase = spawned ? networkState.Phase : default;
                DevMatchInfo matchInfo = spawned ? networkState.Match : default;
                DevPeer local = spawned ? networkState.FindPeer(manager.LocalClientId) : default;
                bool connectedLocally = status == LanSessionStatus.Host || status == LanSessionStatus.Client;
                int playerCount = connectedLocally ? networkState.PlayerCount : 0;
                bool inLobby = connectedLocally && spawned && phase.Phase == MatchPhase.Lobby && !phase.Loading &&
                    !matchInfo.Started;
                bool canStart = status == LanSessionStatus.Host && lobbyOpen && inLobby && lobby != null &&
                    clientSlots.TryGetValue(NetworkManager.ServerClientId, out PlayerSlotId hostSlot) &&
                    lobby.CanStart(hostSlot, hostSlot) == LobbyRejection.None;
                string matchId = matchInfo.Started ? matchInfo.MatchId.ToString() : string.Empty;
                return new LanSessionSnapshot(status, notice, phase.Phase, phase.Round, phase.EndTime, local.Slot,
                    playerCount, local.SampleValue, MatchInputReady && localArenaReady && ctf != null && ctf.Latest.Round == phase.Round && ctf.Latest.Players != null &&
                    phase.Phase == MatchPhase.CaptureTheFlag && !phase.Loading && ServerTime < phase.EndTime,
                    canStart, MatchRules.Mvp.MaxPlayers, connectedLocally ? PeerViews() : Array.Empty<LobbyPeerView>(),
                    local.Ready, inLobby && local.Slot > 0,
                    status == LanSessionStatus.Host && matchInfo.Started && !phase.Loading && !returningToLobby,
                    connectedLocally && matchInfo.Started, matchId.Length >= 8 ? matchId.Substring(0, 8) : matchId,
                    matchInfo.Started ? matchInfo.Seed : 0, connectedLocally && hasToken);
            }
        }

        /// <summary>Full MatchId, for diagnostics that compare peers; the snapshot carries a short code.</summary>
        internal string MatchIdText =>
            networkState != null && networkState.IsSpawned && networkState.Match.Started
                ? networkState.Match.MatchId.ToString() : string.Empty;

        public void Configure(NetworkManager networkManager, NetworkTransport networkTransport, DevSessionState state,
            CtfNetworkState ctfState = null, DraftNetworkState draftState = null,
            IConnectionProvider connectionProvider = null)
        {
            manager = networkManager;
            transport = networkTransport;
            session = new NetworkSessionService(connectionProvider ?? new DirectIpConnectionProvider(manager, transport));
            networkState = state;
            ctf = ctfState;
            draft = draftState;
        }

        private void Awake()
        {
            session ??= new NetworkSessionService(new DirectIpConnectionProvider(manager, transport));
            // Diagnostics only: shorter phases so automated runs can play several rounds. The server alone uses them.
            string[] args = Environment.GetCommandLineArgs();
            developerTiming = Array.IndexOf(args, "-saban-developer-timing") >= 0;
            coordinator.Transition += OnMatchTransition;
            if (TryOption(args, "-saban-ctf-seconds", out double ctfSeconds))
                ctfRules = new CtfRules(ctfSeconds);
            if (TryOption(args, "-saban-results-seconds", out double results))
                resultsSeconds = results;
            if (TryOption(args, "-saban-planning-seconds", out double planning))
                planningSeconds = planning;

            manager.NetworkConfig.ConnectionApproval = true;
            manager.NetworkConfig.ProtocolVersion = JoinRequest.ProtocolVersion;
            manager.ConnectionApprovalCallback = Approve;
            manager.OnConnectionEvent += OnConnectionEvent;
        }

        private void OnDestroy()
        {
            coordinator.Transition -= OnMatchTransition;
            if (manager != null)
            {
                manager.ConnectionApprovalCallback -= Approve;
                manager.OnConnectionEvent -= OnConnectionEvent;
            }

            UnsubscribeScene();
        }

        public override void Host(string port)
        {
            ClearResume();
            StartSession(LanEndpoint.Loopback, port, true);
        }
        public override void Join(string address, string port)
        {
            ClearResume();
            StartSession(address, port, false);
        }

        private void ClearResume()
        {
            resumeAddress = resumePort = null;
            resumeMatch = Guid.Empty;
            resumeSlot = 0;
            resumeHigh = resumeLow = 0;
            resumeUntil = nextResumeAt = resumeAttemptAt = 0;
            resumeJoining = false;
        }

        private void StartSession(string address, string port, bool host, bool resume = false)
        {
            if (status != LanSessionStatus.Idle || !session.CanStart)
                return;

            status = host ? LanSessionStatus.Host : LanSessionStatus.Connecting;
            notice = resume ? LanNotice.Reconnecting : LanNotice.None;
            resumeJoining = resume;
            lobbyOpen = host;
            lobby = host ? new LobbyRoster(MatchRules.Mvp, NewToken) : null;
            if (!host && !resume) { resumeAddress = address; resumePort = port; }
            byte[] token = null;
            if (resume)
            {
                resumeAttemptAt = Time.realtimeSinceStartupAsDouble;
                token = new byte[LobbyRoster.ReconnectTokenBytes];
                BitConverter.GetBytes(resumeHigh).CopyTo(token, 0);
                BitConverter.GetBytes(resumeLow).CopyTo(token, 8);
            }
            ConnectionStartResult result = session.Start(host, address, port,
                new JoinRequest(JoinRequest.ProtocolVersion, JoinRequest.ContentVersion, identity, displayName,
                    resumeMatch, resume ? (byte)resumeSlot : (byte)0, token).Encode());
            if (token != null) Array.Clear(token, 0, token.Length);
            if (result != ConnectionStartResult.Started)
            {
                lobbyOpen = false;
                lobby = null;
                status = LanSessionStatus.Idle;
                resumeJoining = false;
                SetNotice(resume ? LanNotice.Reconnecting : result == ConnectionStartResult.InvalidEndpoint
                    ? LanNotice.InvalidEndpoint : LanNotice.StartFailed);
                return;
            }

            sceneEvents = manager.SceneManager;
            sceneEvents.OnSceneEvent += OnSceneEvent;
            Debug.Log($"[Saban LAN] {(host ? "host" : "joining")} {address.Trim()}:{port.Trim()}");
            Refresh();
        }

        public override void Leave()
        {
            ClearResume();
            if (status == LanSessionStatus.Idle || status == LanSessionStatus.Leaving)
                return;
            if (returningToLobby)
            {
                leaveAfterReturn = true;
                return;
            }

            lobbyOpen = false;
            localSceneReady = false;
            bool hostLeaving = status == LanSessionStatus.Host;
            status = LanSessionStatus.Leaving;
            notice = LanNotice.None;
            if (hostLeaving)
                foreach (ulong client in manager.ConnectedClientsIds.ToArray())
                    if (client != NetworkManager.ServerClientId)
                        manager.DisconnectClient(client, HostLeftReason);
            session.Shutdown();
            Debug.Log("[Saban LAN] shutdown requested");
            Refresh();
        }

        public override void SetReady(bool ready)
        {
            if (!Snapshot.CanToggleReady)
                return;

            networkState.SendReady(ready, ++nextSequence);
        }

        public override void SelectCharacter(int character)
        {
            LanSessionSnapshot snapshot = Snapshot;
            if (!snapshot.CanToggleReady || snapshot.LocalReady)
                return;

            networkState.SendCharacter(character, ++nextSequence);
        }

        public override void StartScene()
        {
            if (status != LanSessionStatus.Host)
                return;

            SendStartRequest();
        }

        /// <summary>Sends the start intent through the server path, as any peer could; diagnostics use it from clients.</summary>
        internal void SendStartRequest()
        {
            if (networkState != null && networkState.IsSpawned)
                networkState.SendStart(++nextSequence);
        }

        public override void ReturnToLobby()
        {
            if (!Snapshot.CanReturnToLobby || !manager.IsServer)
                return;

            returningToLobby = true;
            ctf.Stop();
            combat?.EndMatch();
            draft.EndMatch();
            if (arenaBusy)
                return; // The arena unload in progress continues into the match scene unload.
            if (SceneManager.GetSceneByName(ArenaScene).isLoaded)
            {
                UnloadArena();
                return;
            }
            UnloadMatchScene();
        }

        private void UnloadMatchScene()
        {
            Scene loaded = SceneManager.GetSceneByName(MatchScene);
            if (!loaded.isLoaded)
            {
                FinishReturnToLobby();
                returningToLobby = false;
                return;
            }

            SceneEventProgressStatus result = sceneEvents.UnloadScene(loaded);
            if (result == SceneEventProgressStatus.Started)
                return;

            returningToLobby = false;
            Debug.LogWarning($"[Saban Lobby] match scene unload refused: {result}");
            SetNotice(LanNotice.SceneLoadFailed);
        }

        private void FinishReturnToLobby()
        {
            foreach (ulong client in rejoining.Keys.ToArray())
            {
                rejoining.Remove(client);
                manager.DisconnectClient(client, ResumeExpiredReason);
            }
            lobby.ReturnToLobby();
            foreach (ulong client in clientSlots.Where(pair => !lobby.TryGetSeat(pair.Value, out _))
                         .Select(pair => pair.Key).ToArray())
                clientSlots.Remove(client);

            sceneAcknowledged.Clear();
            loadExpected.Clear();
            arenaAcknowledged.Clear();
            arenaExpected.Clear();
            localSceneReady = false;
            localArenaReady = false;
            networkState.SetMatch(default);
            coordinator.Reset();
            networkState.SetPhase(default);
            lobbyOpen = true;
            PublishPeers();
            Debug.Log("[Saban Lobby] returned to lobby; ready reset");
        }

        public override void SendSample()
        {
            LanSessionSnapshot snapshot = Snapshot;
            if (!snapshot.InputEnabled)
                return;

            uint sequence = ++nextSequence;
            networkState.SendSample(snapshot.LocalSlot, sequence, sequence);
        }

        internal void SendDiagnosticSample(int targetSlot, ulong requestId, uint sequence)
        {
            if (networkState.IsSpawned)
                networkState.SendSample(targetSlot, requestId, sequence);
        }

        internal SampleResult HandleSample(ulong sender, int requestedSlot, ulong requestId, uint sequence)
        {
            if (!clientSlots.TryGetValue(sender, out PlayerSlotId slot) ||
                !samples.TryGetValue(slot.Value, out SampleAction action))
                return SampleResult.WrongOwner;

            DevPhaseState phase = networkState.Phase;
            SampleResult result = action.Apply(slot.Value, requestedSlot, requestId, sequence, phase.Phase,
                sceneAcknowledged.Contains(sender), ServerTime, phase.EndTime);
            if (result == SampleResult.Applied)
                PublishPeers();

            Debug.Log($"[Saban LAN] sample slot={slot.Value} result={result} value={action.Value}");
            return result;
        }

        internal void SampleOutcome(SampleResult result)
        {
            SetNotice(result == SampleResult.Applied ? LanNotice.RequestAccepted : LanNotice.RequestRejected);
            Debug.Log($"[Saban LAN] sample outcome={result}");
        }

        internal LobbyRejection HandleReady(ulong sender, bool ready, uint sequence)
        {
            if (!clientSlots.TryGetValue(sender, out PlayerSlotId slot))
                return LobbyRejection.UnknownSlot;
            if (!AcceptSequence(sender, sequence))
                return LobbyRejection.InvalidRequest;

            LobbyRejection result = lobby.SetReady(slot, ready);
            Debug.Log($"[Saban Lobby] ready slot={slot.Value} value={ready} result={result}");
            if (result == LobbyRejection.None)
                PublishPeers();

            return result;
        }

        internal LobbyRejection HandleCharacter(ulong sender, int character, uint sequence)
        {
            if (!clientSlots.TryGetValue(sender, out PlayerSlotId slot))
                return LobbyRejection.UnknownSlot;
            if (!AcceptSequence(sender, sequence))
                return LobbyRejection.InvalidRequest;

            LobbyRejection result = lobby.SetCharacter(slot, character);
            Debug.Log($"[Saban Lobby] character slot={slot.Value} value={character} result={result}");
            if (result == LobbyRejection.None)
                PublishPeers();

            return result;
        }

        internal LobbyRejection HandleStart(ulong sender, uint sequence)
        {
            if (!clientSlots.TryGetValue(sender, out PlayerSlotId requester) ||
                !clientSlots.TryGetValue(NetworkManager.ServerClientId, out PlayerSlotId hostSlot))
                return LobbyRejection.UnknownSlot;
            if (!AcceptSequence(sender, sequence))
                return LobbyRejection.InvalidRequest;
            if (!lobbyOpen || networkState.Phase.Loading)
                return LobbyRejection.NotInLobby;

            var guid = Guid.NewGuid();
            var seedBytes = new byte[4];
            Random.GetBytes(seedBytes);
            LobbyRejection result = lobby.Start(requester, hostSlot, guid, BitConverter.ToUInt32(seedBytes, 0));
            Debug.Log($"[Saban Lobby] start requested slot={requester.Value} result={result}");
            if (result != LobbyRejection.None)
                return result;

            LobbyMatchStart started = lobby.Started;
            lobbyOpen = false;
            coordinator.Start(started.Match, ServerTime, developerTiming);
            coordinator.ConfigureDurations(ctfRules.Duration, planningSeconds, resultsSeconds);
            networkState.SetMatch(new DevMatchInfo
            {
                Started = true,
                MatchId = new Unity.Collections.FixedString64Bytes(started.Match.Value.ToString("N")),
                Seed = started.Seed
            });
            PublishPeers();
            Debug.Log($"[Saban Lobby] match started id={started.Match.Value:N} seed={started.Seed} spawns=" +
                string.Join(",", started.Roster.Slots.Select(slot => $"{slot.Value}@{started.SpawnPoints[slot]}")));
            LoadMatchScene();
            return LobbyRejection.None;
        }

        internal void LobbyOutcome(LobbyAction action, LobbyRejection result)
        {
            Debug.Log($"[Saban Lobby] {action} rejected: {result}");
            SetNotice(action switch
            {
                LobbyAction.Start => LanNotice.StartRejected,
                LobbyAction.Character => LanNotice.CharacterRejected,
                _ => LanNotice.ReadyRejected
            });
        }

        internal void ReceiveToken(ulong high, ulong low)
        {
            tokenHigh = high;
            tokenLow = low;
            hasToken = true;
            Refresh();
        }

        private bool AcceptSequence(ulong sender, uint sequence)
        {
            if (sequence == 0 || (lobbySequences.TryGetValue(sender, out uint last) && sequence <= last))
                return false;

            lobbySequences[sender] = sequence;
            return true;
        }

        private void LoadMatchScene()
        {
            localSceneReady = false;
            loadExpected.Clear();
            loadExpected.UnionWith(clientSlots.Keys);
            sceneAcknowledged.Clear();
            networkState.SetPhase(new DevPhaseState { Loading = true });
            SceneEventProgressStatus result = sceneEvents.LoadScene(MatchScene, LoadSceneMode.Additive);
            if (result != SceneEventProgressStatus.Started)
            {
                Debug.LogWarning($"[Saban LAN] scene load refused: {result}");
                lobby.ReturnToLobby();
                networkState.SetMatch(default);
                coordinator.Reset();
                networkState.SetPhase(default);
                lobbyOpen = true;
                PublishPeers();
                SetNotice(LanNotice.SceneLoadFailed);
            }
        }

        private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;
            response.Pending = false;
            if (!JoinRequest.TryDecode(request.Payload, out JoinRequest join))
            {
                Refuse(response, JoinRefusal.Encode(LobbyRejection.InvalidRequest));
                return;
            }

            if (!join.VersionMatches)
            {
                Refuse(response, JoinRefusal.EncodeVersionMismatch());
                return;
            }

            if (join.IsResume)
            {
                try
                {
                    if (lobby?.Started == null || returningToLobby || lobby.Started.Match.Value != join.ResumeMatch)
                        Refuse(response, ResumeExpiredReason);
                    else if (networkState.Phase.Loading || arenaBusy)
                        Refuse(response, ResumeRetryReason);
                    else
                    {
                        var slot = new PlayerSlotId(join.ResumeSlot);
                        if (!lobby.ReserveReconnect(new MatchId(join.ResumeMatch), slot, join.ResumeToken,
                                Time.realtimeSinceStartupAsDouble))
                            Refuse(response, ResumeExpiredReason);
                        else
                        {
                            rejoining[request.ClientNetworkId] = slot;
                            response.Approved = true;
                        }
                    }
                }
                finally { Array.Clear(join.ResumeToken, 0, join.ResumeToken.Length); }
                return;
            }
            LobbySeat seat = null;
            LobbyRejection result;
            if (lobby == null)
                result = LobbyRejection.InvalidRequest;
            else if (!lobbyOpen)
                result = LobbyRejection.MatchInProgress;
            else
                result = lobby.TryReserve(join.Identity, join.Name, Time.realtimeSinceStartupAsDouble, out seat);

            if (result != LobbyRejection.None)
            {
                Refuse(response, JoinRefusal.Encode(result));
                return;
            }

            clientSlots[request.ClientNetworkId] = seat.Slot;
            samples[seat.Slot.Value] = new SampleAction();
            response.Approved = true;
            Debug.Log($"[Saban Lobby] approved slot={seat.Slot.Value} occupied={lobby.Occupied}");
        }

        private static void Refuse(NetworkManager.ConnectionApprovalResponse response, string reason)
        {
            response.Approved = false;
            response.Reason = reason;
            Debug.Log($"[Saban Lobby] refused {reason}");
        }

        private void OnConnectionEvent(NetworkManager source, ConnectionEventData data)
        {
            if (data.EventType == ConnectionEvent.ClientConnected && source.IsServer)
            {
                if (rejoining.Remove(data.ClientId, out PlayerSlotId reserved))
                    CompleteReconnect(data.ClientId, reserved);
                else if (clientSlots.TryGetValue(data.ClientId, out PlayerSlotId slot) && lobby.Activate(slot))
                {
                    tokenUndelivered.Add(data.ClientId);
                    PublishPeers();
                }
            }
            else if (data.EventType == ConnectionEvent.ClientDisconnected && source.IsServer)
            {
                if (rejoining.Remove(data.ClientId, out PlayerSlotId pending))
                    lobby?.Release(pending, Time.realtimeSinceStartupAsDouble);
                if (clientSlots.TryGetValue(data.ClientId, out PlayerSlotId slot))
                {
                    // CTF: stop the avatar and drop its flag at a legal point; its flags delivered so far stay.
                    ctf.Disconnect(slot.Value, ServerTime);
                    lobby?.Release(slot, Time.realtimeSinceStartupAsDouble);
                    clientSlots.Remove(data.ClientId);
                    if (lobby == null || !lobby.TryGetSeat(slot, out _))
                        samples.Remove(slot.Value);
                    Debug.Log($"[Saban Lobby] left slot={slot.Value} occupied={lobby?.Occupied}");
                }

                lobbySequences.Remove(data.ClientId);
                sceneAcknowledged.Remove(data.ClientId);
                arenaAcknowledged.Remove(data.ClientId);
                arenaExpected.Remove(data.ClientId);
                tokenUndelivered.Remove(data.ClientId);
                if (!source.ShutdownInProgress)
                    PublishPeers();
            }
            else if (data.EventType == ConnectionEvent.ClientConnected && status == LanSessionStatus.Connecting)
            {
                status = LanSessionStatus.Client;
                Debug.Log("[Saban LAN] client connected");
            }

            if (data.EventType == ConnectionEvent.ClientDisconnected && !source.IsServer &&
                status != LanSessionStatus.Leaving)
            {
                localSceneReady = false;
                status = LanSessionStatus.Leaving;
                notice = NoticeFromReason(source.DisconnectReason);
                double now = Time.realtimeSinceStartupAsDouble;
                if (remoteReserved && (notice == LanNotice.Disconnected || notice == LanNotice.Reconnecting))
                {
                    if (resumeUntil <= 0) resumeUntil = now + LobbyRoster.ReconnectWindowSeconds;
                    nextResumeAt = now + 1.25;
                    notice = LanNotice.Reconnecting;
                }
                else ClearResume();
                Debug.Log($"[Saban LAN] disconnected notice={notice}");
            }

            Refresh();
        }

        private void CompleteReconnect(ulong client, PlayerSlotId slot)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (returningToLobby || lobby?.Started == null || networkState.Phase.Loading || arenaBusy ||
                !lobby.ActivateReconnect(slot, now))
            {
                lobby?.Release(slot, now);
                manager.DisconnectClient(client, lobby?.Started == null || returningToLobby ? ResumeExpiredReason : ResumeRetryReason);
                return;
            }
            clientSlots[client] = slot;
            sceneAcknowledged.Add(client);
            if (networkState.Phase.Phase == MatchPhase.CaptureTheFlag && SceneManager.GetSceneByName(ArenaScene).isLoaded)
            {
                arenaAcknowledged.Add(client);
                ctf.Reconnect(slot.Value, ServerTime);
            }
            combat?.ResetConnectionOrderCursor(slot);
            tokenUndelivered.Add(client);
            PublishPeers();
            draft.SendCurrentTo(client);
            Debug.Log($"[Saban LAN] reconnected slot={slot.Value} phase={networkState.Phase.Phase}");
        }

        private static LanNotice NoticeFromReason(string reason)
        {
            if (reason == ResumeRetryReason) return LanNotice.Reconnecting;
            if (reason == ResumeExpiredReason) return LanNotice.ReconnectExpired;
            if (reason == HostLeftReason) return LanNotice.HostLeft;
            if (!JoinRefusal.TryDecode(reason, out LobbyRejection rejection, out bool version))
                return LanNotice.Disconnected;
            if (version)
                return LanNotice.VersionMismatch;

            return rejection switch
            {
                LobbyRejection.Full => LanNotice.RoomFull,
                LobbyRejection.MatchInProgress => LanNotice.MatchInProgress,
                LobbyRejection.DuplicateIdentity => LanNotice.DuplicateIdentity,
                _ => LanNotice.JoinRefused
            };
        }

        internal void PublishPeers()
        {
            if (networkState == null || !networkState.IsSpawned || !manager.IsServer || lobby == null)
                return;

            var clientsBySlot = clientSlots.ToDictionary(pair => pair.Value.Value, pair => pair.Key);
            LobbyMatchStart started = lobby.Started;
            var desired = new List<DevPeer>();
            foreach (LobbySeat seat in lobby.Seats)
            {
                if (seat.State == LobbySlotState.Pending)
                    continue;

                desired.Add(new DevPeer
                {
                    Client = clientsBySlot.TryGetValue(seat.Slot.Value, out ulong client) ? client : ulong.MaxValue,
                    Slot = seat.Slot.Value,
                    Name = new Unity.Collections.FixedString64Bytes(seat.DisplayName),
                    State = seat.State,
                    Ready = seat.Ready,
                    Character = seat.Character,
                    SpawnPoint = started != null && started.SpawnPoints.TryGetValue(seat.Slot, out int spawn) ? spawn : -1,
                    SampleValue = samples.TryGetValue(seat.Slot.Value, out SampleAction action) ? action.Value : 0
                });
            }

            networkState.SetPeers(desired);
            foreach (ulong client in tokenUndelivered.ToArray())
            {
                if (!clientSlots.TryGetValue(client, out PlayerSlotId slot))
                    continue;

                byte[] token = lobby.CopyReconnectToken(slot);
                networkState.DeliverToken(client, BitConverter.ToUInt64(token, 0), BitConverter.ToUInt64(token, 8));
                Array.Clear(token, 0, token.Length);
                tokenUndelivered.Remove(client);
            }

            Refresh();
        }

        private LobbyPeerView[] PeerViews()
        {
            if (!peerViewsStale)
                return peerViews;

            peerViewsStale = false;
            if (networkState == null || !networkState.IsSpawned)
                return peerViews = Array.Empty<LobbyPeerView>();

            ulong localClient = manager.LocalClientId;
            var views = new List<LobbyPeerView>();
            foreach (DevPeer peer in networkState.Peers)
            {
                LobbyPeerState state = peer.State switch
                {
                    LobbySlotState.Active => LobbyPeerState.Connected,
                    LobbySlotState.Reserved or LobbySlotState.Rejoining => LobbyPeerState.AwaitingReconnect,
                    LobbySlotState.Departed => LobbyPeerState.Departed,
                    _ => LobbyPeerState.Joining
                };
                views.Add(new LobbyPeerView(peer.Slot, peer.Name.ToString(), state, peer.Ready,
                    peer.Client == NetworkManager.ServerClientId,
                    peer.Client == localClient && peer.State == LobbySlotState.Active, peer.SpawnPoint, peer.Character));
            }

            return peerViews = views.ToArray();
        }

        private void OnSceneEvent(SceneEvent scene)
        {
            if (scene.SceneEventType == SceneEventType.SynchronizeComplete)
            {
                if (!manager.IsServer && scene.ClientId == manager.LocalClientId && resumeJoining)
                {
                    localSceneReady = SceneManager.GetSceneByName(MatchScene).isLoaded;
                    localArenaReady = SceneManager.GetSceneByName(ArenaScene).isLoaded;
                    Refresh();
                }
                return;
            }
            if (scene.SceneName == ArenaScene)
            {
                OnArenaEvent(scene);
                return;
            }
            if (scene.SceneName != MatchScene)
                return;

            if (scene.SceneEventType == SceneEventType.Unload || scene.SceneEventType == SceneEventType.UnloadEventCompleted)
            {
                localSceneReady = false;
                if (scene.SceneEventType == SceneEventType.UnloadEventCompleted && returningToLobby)
                {
                    Debug.Log($"[Saban Lobby] unload completed; acknowledged={scene.ClientsThatCompleted.Count} timedOut={scene.ClientsThatTimedOut.Count}");
                    FinishReturnToLobby();
                    returningToLobby = false;
                }
                Refresh();
                return;
            }

            if (scene.SceneEventType != SceneEventType.LoadEventCompleted)
                return;

            localSceneReady = scene.ClientsThatCompleted.Contains(manager.LocalClientId);
            if (localSceneReady)
                LogMatchPlaceholder();

            if (manager.IsServer)
            {
                sceneAcknowledged.UnionWith(scene.ClientsThatCompleted);
                if (scene.ClientsThatTimedOut.Any(clientSlots.ContainsKey) ||
                    !loadExpected.Where(clientSlots.ContainsKey).All(sceneAcknowledged.Contains) || !localSceneReady)
                {
                    Leave();
                    SetNotice(LanNotice.SceneLoadFailed);
                    return;
                }

                Debug.Log($"[Saban LAN] scene acknowledged={sceneAcknowledged.Count}; loading CTF arena");
                if (coordinator.Round != 0) return; // NGO completion may be replayed; never grant starting units twice.
                draft.BeginMatch(lobby.Started.Match, lobby.Started.Roster, lobby.Started.Seed);
                combat?.BeginMatch(lobby.Started, draft.Army);
                coordinator.MatchLoaded(ServerTime);
            }

            Refresh();
        }

        // ---- Capture the Flag runs ------------------------------------------------------------------

        private void BeginCtfRound(int round)
        {
            arenaExpected.Clear();
            arenaExpected.UnionWith(clientSlots.Keys.Where(sceneAcknowledged.Contains));
            arenaAcknowledged.Clear();
            arenaBusy = true;
            networkState.SetPhase(new DevPhaseState { Phase = MatchPhase.CaptureTheFlag, Round = round, Loading = true });
            SceneEventProgressStatus result = sceneEvents.LoadScene(ArenaScene, LoadSceneMode.Additive);
            if (result != SceneEventProgressStatus.Started)
            {
                arenaBusy = false;
                Debug.LogWarning($"[Saban CTF Net] arena load refused: {result}");
                SetNotice(LanNotice.SceneLoadFailed);
            }
        }

        private void OnArenaEvent(SceneEvent scene)
        {
            switch (scene.SceneEventType)
            {
                case SceneEventType.LoadEventCompleted:
                    localArenaReady = scene.ClientsThatCompleted.Contains(manager.LocalClientId);
                    if (manager.IsServer)
                        StartCtfRun(scene);
                    break;
                case SceneEventType.Unload:
                    localArenaReady = false;
                    break;
                case SceneEventType.UnloadEventCompleted:
                    localArenaReady = false;
                    if (manager.IsServer)
                        AfterArenaUnload();
                    break;
            }
            Refresh();
        }

        private void StartCtfRun(SceneEvent scene)
        {
            if (!arenaBusy || coordinator.Phase != MatchPhase.CaptureTheFlag || !coordinator.Loading) return;
            arenaBusy = false;
            arenaAcknowledged.UnionWith(scene.ClientsThatCompleted);
            if (returningToLobby)
            {
                UnloadArena();
                return;
            }
            if (scene.ClientsThatTimedOut.Any(clientSlots.ContainsKey) || !localArenaReady ||
                !arenaExpected.Where(clientSlots.ContainsKey).All(arenaAcknowledged.Contains))
            {
                Leave();
                SetNotice(LanNotice.SceneLoadFailed);
                return;
            }

            int round = networkState.Phase.Round;
            MatchRoster roster = lobby.Started.Roster;
            var names = roster.Slots.ToDictionary(slot => slot.Value,
                slot => lobby.TryGetSeat(slot, out LobbySeat seat) ? seat.DisplayName : $"Phe {slot.Value}");
            coordinator.ArenaLoaded(ServerTime);
            double startsAt = ServerTime;
            CtfRules roundRules = developerTiming ? new CtfRules(3) : ctfRules;
            ctf.Begin(round, roster, names, startsAt, roundRules);
            // Players who left in an earlier run are on the roster but cannot move.
            foreach (PlayerSlotId slot in roster.Slots)
                if (!clientSlots.ContainsValue(slot))
                    ctf.Disconnect(slot.Value, startsAt);
            networkState.SetPhase(new DevPhaseState
            {
                Phase = MatchPhase.CaptureTheFlag, Round = round, EndTime = startsAt + roundRules.Duration
            });
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[Saban CTF Net] arena acknowledged={0} round={1} start={2:F3} end={3:F3}",
                arenaAcknowledged.Count, round, startsAt, startsAt + roundRules.Duration));
        }

        private void UnloadArena()
        {
            Scene arena = SceneManager.GetSceneByName(ArenaScene);
            if (!arena.isLoaded || arenaBusy)
                return;
            arenaBusy = true;
            SceneEventProgressStatus result = sceneEvents.UnloadScene(arena);
            if (result != SceneEventProgressStatus.Started)
            {
                arenaBusy = false;
                Debug.LogWarning($"[Saban CTF Net] arena unload refused: {result}");
                SetNotice(LanNotice.SceneLoadFailed);
            }
        }

        private void AfterArenaUnload()
        {
            arenaBusy = false;
            arenaAcknowledged.Clear();
            ctf.Stop();
            if (returningToLobby)
            {
                UnloadMatchScene();
                return;
            }

            // The server-confirmed CTF result is handed to recruitment exactly once per round.
            int round = networkState.Phase.Round;
            double now = ServerTime;
            if (draft.BeginDraft(round, ctf.Result, now, slot => clientSlots.ContainsValue(slot)))
                coordinator.ArenaUnloaded(now, draft.Session.EndsAt);
        }

        /// <summary>Server: the slot of a client that may send draft requests now.</summary>
        internal bool TryGetCombatSlot(ulong client, int round, double now, MatchPhase requiredPhase, out PlayerSlotId slot)
        {
            slot = default;
            DevPhaseState phase = networkState.Phase;
            return !returningToLobby && !phase.Loading && phase.Phase == requiredPhase &&
                phase.Round == round && now < phase.EndTime && localSceneReady &&
                sceneAcknowledged.Contains(client) && clientSlots.TryGetValue(client, out slot);
        }

        internal bool TryGetDraftSlot(ulong client, out int slot)
        {
            slot = 0;
            if (!sceneAcknowledged.Contains(client) || !clientSlots.TryGetValue(client, out PlayerSlotId id) || networkState.Phase.Phase != MatchPhase.Draft)
                return false;
            slot = id.Value;
            return true;
        }

        /// <summary>Server: the slot of a client that may act in the running arena.</summary>
        internal bool TryGetCtfSlot(ulong client, out int slot)
        {
            slot = 0;
            if (!clientSlots.TryGetValue(client, out PlayerSlotId id) || !arenaAcknowledged.Contains(client) ||
                networkState.Phase.Phase != MatchPhase.CaptureTheFlag || networkState.Phase.Loading)
                return false;
            slot = id.Value;
            return true;
        }

        private static bool TryOption(string[] args, string name, out double value)
        {
            value = 0;
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length &&
                double.TryParse(args[index + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value > 0;
        }

        /// <summary>Placeholder for the match screen: shows that each peer received the locked roster and seed.</summary>
        private void LogMatchPlaceholder()
        {
            if (networkState == null || !networkState.IsSpawned)
                return;

            DevMatchInfo info = networkState.Match;
            string roster = string.Join(",", PeerViews().Select(peer => $"{peer.Slot}@{peer.SpawnPoint}"));
            Debug.Log($"[Saban Match] placeholder match={info.MatchId} seed={info.Seed} roster={roster}");
        }

        private void Update()
        {
            double reconnectNow = Time.realtimeSinceStartupAsDouble;
            if (resumeUntil > 0 && reconnectNow >= resumeUntil && (status == LanSessionStatus.Idle || resumeJoining))
            {
                ClearResume();
                if (status != LanSessionStatus.Idle)
                {
                    status = LanSessionStatus.Leaving;
                    session.Shutdown();
                }
                SetNotice(LanNotice.ReconnectExpired);
            }
            else if (resumeUntil > 0 && status == LanSessionStatus.Idle && reconnectNow >= nextResumeAt)
            {
                nextResumeAt = reconnectNow + 2;
                StartSession(resumeAddress, resumePort, false, true);
            }
            else if (resumeJoining && (status == LanSessionStatus.Connecting || status == LanSessionStatus.Client) &&
                     reconnectNow - resumeAttemptAt >= 8)
            {
                status = LanSessionStatus.Leaving;
                nextResumeAt = reconnectNow + 1.25;
                session.Shutdown();
                SetNotice(LanNotice.Reconnecting);
            }
            if (leaveAfterReturn && !returningToLobby)
            {
                leaveAfterReturn = false;
                Leave();
            }

            if (manager.IsServer && !manager.ShutdownInProgress && networkState.IsSpawned)
            {
                DevPhaseState phase = networkState.Phase;
                double now = ServerTime;
                if (ctf.Tick(now) && phase.Phase == MatchPhase.CaptureTheFlag && !returningToLobby)
                {
                    Debug.Log($"[Saban CTF Net] round={phase.Round} finished result={ctf.Result}");
                }
                if (!returningToLobby)
                {
                    // Settle the outgoing phase before advancing, even after a long host frame.
                    combat?.Tick(phase, now, clientSlots.Where(pair => sceneAcknowledged.Contains(pair.Key)));
                    if (phase.Phase == MatchPhase.Draft) coordinator.DraftEndsAt(draft.Tick(now));
                    coordinator.Advance(now);
                    PublishCoordinator();
                }
                if (!returningToLobby)
                    combat?.Tick(networkState.Phase, now, clientSlots.Where(pair => sceneAcknowledged.Contains(pair.Key)));

                foreach (PlayerSlotId stale in lobby.ExpirePending(Time.realtimeSinceStartupAsDouble, PendingTimeoutSeconds))
                {
                    foreach (ulong client in clientSlots.Where(pair => pair.Value.Equals(stale)).Select(pair => pair.Key).ToArray())
                    {
                        clientSlots.Remove(client);
                        if (client != NetworkManager.ServerClientId)
                            manager.DisconnectClient(client);
                    }

                    samples.Remove(stale.Value);
                    Debug.Log($"[Saban Lobby] pending slot={stale.Value} expired");
                }
                var expired = lobby.ExpireReconnect(reconnectNow, PendingTimeoutSeconds);
                if (expired.Count > 0)
                {
                    foreach (PlayerSlotId slot in expired)
                        foreach (ulong client in rejoining.Where(pair => pair.Value.Equals(slot)).Select(pair => pair.Key).ToArray())
                        {
                            rejoining.Remove(client);
                            manager.DisconnectClient(client, ResumeRetryReason);
                        }
                    PublishPeers();
                }
            }

            if (status != LanSessionStatus.Idle && !manager.IsListening && !manager.ShutdownInProgress)
                FinishShutdown();
        }

        private void PublishCoordinator()
        {
            if (coordinator.Round == 0 || returningToLobby) return;
            networkState.SetPhase(new DevPhaseState
            {
                Phase = coordinator.Phase, Round = coordinator.Round,
                EndTime = coordinator.EndsAt, Loading = coordinator.Loading
            });
        }

        private void OnMatchTransition(MatchFlowAction action)
        {
            int round = coordinator.Round;
            double now = ServerTime;
            switch (action)
            {
                case MatchFlowAction.Briefing: combat.PrepareBriefing(round); break;
                case MatchFlowAction.LoadArena: BeginCtfRound(round); break;
                case MatchFlowAction.UnloadArena: UnloadArena(); break;
                case MatchFlowAction.Planning:
                    draft.EndDraft(round); combat.PreparePlanning(now); break;
                case MatchFlowAction.Battle: combat.BeginBattle(now); break;
                case MatchFlowAction.Results: combat.BeginResults(now); break;
                case MatchFlowAction.Final: combat.PublishFinal(); break;
            }
            PublishCoordinator();
            Debug.Log($"[Saban Flow] match={MatchIdText} round={round} action={action} end={coordinator.EndsAt:F3}");
        }

        private void FinishShutdown()
        {
            UnsubscribeScene();
            ctf.Stop();
            combat?.EndMatch();
            draft.EndMatch();
            coordinator.Reset();
            if (unloading != null && !unloading.isDone)
                return;
            unloading = null;
            foreach (string name in new[] { ArenaScene, MatchScene })
            {
                Scene loaded = SceneManager.GetSceneByName(name);
                if (loaded.isLoaded)
                {
                    unloading = SceneManager.UnloadSceneAsync(loaded);
                    return;
                }
            }

            if (status == LanSessionStatus.Connecting && notice == LanNotice.None)
                notice = NoticeFromReason(manager.DisconnectReason);

            unloading = null;
            clientSlots.Clear();
            samples.Clear();
            lobbySequences.Clear();
            sceneAcknowledged.Clear();
            loadExpected.Clear();
            arenaAcknowledged.Clear();
            arenaExpected.Clear();
            tokenUndelivered.Clear();
            rejoining.Clear();
            resumeJoining = false;
            lobby = null;
            localArenaReady = false;
            arenaBusy = false;
            tokenHigh = tokenLow = 0;
            hasToken = false;
            nextSequence = 0;
            localSceneReady = false;
            lobbyOpen = false;
            returningToLobby = false;
            leaveAfterReturn = false;
            status = LanSessionStatus.Idle;
            Debug.Log("[Saban LAN] idle after shutdown");
            Refresh();
        }

        private void UnsubscribeScene()
        {
            if (sceneEvents == null)
                return;

            sceneEvents.OnSceneEvent -= OnSceneEvent;
            sceneEvents = null;
        }

        private void SetNotice(LanNotice newNotice)
        {
            notice = newNotice;
            Refresh();
        }

        private static byte[] NewToken()
        {
            var token = new byte[LobbyRoster.ReconnectTokenBytes];
            Random.GetBytes(token);
            return token;
        }

        internal void Refresh()
        {
            peerViewsStale = true;
            if (status == LanSessionStatus.Client && networkState != null && networkState.IsSpawned)
            {
                DevPeer peer = networkState.FindPeer(manager.LocalClientId);
                if (resumeJoining && localSceneReady && peer.Slot == resumeSlot && networkState.Match.Started)
                {
                    resumeJoining = false;
                    resumeUntil = 0;
                    notice = LanNotice.Reconnected;
                    RejoinedForSmoke++;
                }
                if (networkState.Match.Started && hasToken && peer.Slot > 0 &&
                    Guid.TryParseExact(networkState.Match.MatchId.ToString(), "N", out Guid match))
                {
                    resumeMatch = match;
                    resumeSlot = peer.Slot;
                    resumeHigh = tokenHigh;
                    resumeLow = tokenLow;
                }
                else if (!resumeJoining && !networkState.Match.Started)
                {
                    resumeMatch = Guid.Empty;
                    resumeSlot = 0;
                    resumeHigh = resumeLow = 0;
                    resumeUntil = 0;
                }
            }
            Changed?.Invoke();
        }
    }
}
