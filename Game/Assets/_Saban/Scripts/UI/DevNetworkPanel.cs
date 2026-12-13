using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Saban.Combat;
using Saban.Core;
using Saban.Presentation;
using Saban.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Saban.UI
{
    /// <summary>
    /// Home, lobby and in-match HUD over a 3D toy sand table. Reads <see cref="LanSessionSource"/> snapshots and only
    /// sends intents (host, join, pick a general, ready, start, return); the server decides every outcome.
    /// Layout rule (D022): few words, big type, one obvious main action per screen.
    /// </summary>
    public sealed partial class DevNetworkPanel : MonoBehaviour
    {
        private const float StageWidth = 1600, StageHeight = 900;
        private const string NamePreference = "saban.displayName";
        private static readonly Color Live = new Color32(120, 196, 96, 255);
        private static readonly Color Night = new Color32(22, 67, 64, 243);

        [SerializeField] private LanSessionSource session;
        [SerializeField] private CombatHudSource combatHudSource;
        [SerializeField] private TMP_FontAsset font;

        private SandTableDiorama diorama;
        private GeneralShowcase showcase;
        private RectTransform homeScreen, lobbyScreen, matchScreen, connectingOverlay;

        // Home
        private TMP_InputField nameField, address, port;
        private UiKit.Action host, join, quit, cancelConnect;
        private TextMeshProUGUI connectingText;
        // Lobby
        private UiKit.Action leaveLobby, ready, start;
        private TextMeshProUGUI roomAddress, roomCount, lobbyHint;
        // Arena (CTF and its results): the CTF HUD comes from the arena scene; this bar only offers leaving.
        private RectTransform arenaBar;
        private UiKit.Action arenaLeave, arenaReturn;
        private readonly List<SlotCard> seats = new List<SlotCard>();
        // A pick waiting for the server: rapid ◀ ▶ presses continue from it instead of the confirmed general.
        private int pendingGeneral = -1;
        private float pendingSince;
        // Match
        private UiKit.Action returnLobby, sample, leaveMatch;
        private TextMeshProUGUI phaseText, clockText, roundText, matchCode;
        private readonly List<PlayerChip> chips = new List<PlayerChip>();
        // Shared
        private GameObject toast;
        private Image toastBack;
        private TextMeshProUGUI toastText;
        private UiKit.Action[] focusOrder;

        private readonly LobbyPeerView?[] bySlot = new LobbyPeerView?[7];
        private readonly List<BaseOwner> owners = new List<BaseOwner>();
        private LanSessionStatus lastStatus = LanSessionStatus.Idle;
        private string target = "";
        private float connectStarted;
        private bool reachedRoom, portraitsShown;

        private int displayedSeconds = -2, displayedWait = -1;
        private LanNotice shownNotice = LanNotice.None;
        private float toastUntil;
        private bool standardMatchView, showingCombat;

        public void ConfigureCombat(CombatHudSource source)
        {
            combatHudSource = source;
            if (matchScreen != null) UpdateCombatVisibility();
        }

        public void Configure(LanSessionSource source)
        {
            if (session != null) session.Changed -= Refresh;
            session = source;
            if (isActiveAndEnabled && toastText != null) OnEnable();
        }

        public void ConfigureFont(TMP_FontAsset font)
        {
            this.font = font;
            if (toastText == null) return;
            foreach (var label in GetComponentsInChildren<TextMeshProUGUI>(true))
                label.font = font;
            nameField.fontAsset = address.fontAsset = port.fontAsset = font;
        }

        private void Awake()
        {
            diorama = SandTableDiorama.Create();
            showcase = GeneralShowcase.Create();

            var canvasRect = UiKit.Rect("Game Canvas", transform);
            var canvas = canvasRect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the arena HUD so the leave bar, toasts and the connecting card stay reachable.
            canvas.sortingOrder = 10;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(StageWidth, StageHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            homeScreen = MakeScreen("Home", canvasRect);
            lobbyScreen = MakeScreen("Lobby", canvasRect);
            matchScreen = MakeScreen("Match", canvasRect);
            BuildHome();
            BuildLobby();
            BuildMatch();
            BuildArenaBar(canvasRect);
            BuildToast(canvasRect);
            guide = gameObject.AddComponent<PlayerGuide>();
            guide.Configure(canvasRect, font, true);
            StartFullScreen();
            focusOrder = new[] { cancelConnect, findRoom, homeBack, ready, start, returnLobby, sample, leaveLobby, leaveMatch };
        }

        private static RectTransform MakeScreen(string name, RectTransform canvas)
        {
            var screen = UiKit.Rect(name + " screen", canvas);
            UiKit.Stretch(screen);
            var stage = UiKit.Rect("Stage", screen);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(StageWidth, StageHeight);
            return screen;
        }

        private static RectTransform StageOf(RectTransform screen) => (RectTransform)screen.Find("Stage");

        // ---- Home ---------------------------------------------------------------------------------

        private void BuildConnecting()
        {
            // Connecting overlay: one line, one number, one button.
            connectingOverlay = UiKit.Rect("Connecting", homeScreen);
            UiKit.Stretch(connectingOverlay);
            var dim = connectingOverlay.gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.55f);
            var card = UiKit.Card("Connecting card", connectingOverlay, 0, 0, 620, 300);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            var shadow = connectingOverlay.Find("Connecting card shadow") as RectTransform;
            shadow.anchorMin = shadow.anchorMax = shadow.pivot = new Vector2(0.5f, 0.5f);
            shadow.anchoredPosition = new Vector2(0, -8);
            var title = UiKit.Text(card, font, "Đang tìm phòng", 40, UiKit.Ink, 0, 36, 620, 56, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            connectingText = UiKit.Text(card, font, "", 26, UiKit.InkSoft, 20, 100, 580, 70, TextAlignmentOptions.Center);
            cancelConnect = UiKit.MakeButton(card, font, "HỦY", UiKit.ButtonStyle.Warning, 210, 196, 200, 70, () => session.Leave(), 28);
            connectingOverlay.gameObject.SetActive(false);
        }

        // ---- display mode -------------------------------------------------------------------------

        /// <summary>The game opens full screen at the desktop resolution unless the command line sets the window.</summary>
        private void StartFullScreen()
        {
            if (Application.isEditor || Application.isBatchMode ||
                Array.Exists(Environment.GetCommandLineArgs(), arg => arg.StartsWith("-screen-", StringComparison.Ordinal)))
            {
                return;
            }
            Resolution native = Screen.currentResolution;
            Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
        }

        private void BuildArenaBar(RectTransform canvas)
        {
            arenaBar = UiKit.Rect("Arena bar", canvas);
            arenaBar.anchorMin = arenaBar.anchorMax = arenaBar.pivot = new Vector2(1, 0);
            arenaBar.anchoredPosition = new Vector2(-24, 24);
            arenaBar.sizeDelta = new Vector2(430, 64);
            arenaLeave = UiKit.MakeButton(arenaBar, font, "Rời", UiKit.ButtonStyle.Warning, 0, 0, 110, 60, () => session.Leave(), 22);
            arenaReturn = UiKit.MakeButton(arenaBar, font, "VỀ PHÒNG CHỜ", UiKit.ButtonStyle.Secondary, 126, 0, 304, 60,
                () => session.ReturnToLobby(), 24);
            arenaBar.gameObject.SetActive(false);
        }

        private static void Enlarge(TMP_InputField field)
        {
            field.textComponent.fontSize = 28;
            if (field.placeholder is TextMeshProUGUI hint) hint.fontSize = 26;
        }

        // ---- Lobby --------------------------------------------------------------------------------

        private void Section(Transform parent, string caption, float x, float y, float width, int size)
        {
            var label = UiKit.Text(parent, font, caption, size, UiKit.Ink, x, y, width, 48);
            label.fontStyle = FontStyles.Bold;
        }

        private static void Emblem(Transform parent, float x, float y, float size)
        {
            var badge = UiKit.Box("Pennant emblem", parent, x, y, size, size);
            UiKit.Fill(badge, UiKit.Flower, UiKit.Amber);
            UiKit.Icon(badge, UiKit.Flag, UiKit.Ink, size * 0.19f, size * 0.16f, size * 0.64f);
        }

        private RectTransform inviteDetails;
        private UiKit.Action inviteToggle, inviteFirst, inviteSecond;
        private TextMeshProUGUI inviteFeedback;
        private string[] inviteAddresses = Array.Empty<string>();
        private bool invitesOpen;

        private void BuildLobby()
        {
            var stage = StageOf(lobbyScreen);
            var backdrop = UiKit.Rect("Forest green backdrop", lobbyScreen);
            UiKit.Stretch(backdrop);
            backdrop.SetAsFirstSibling();
            UiKit.Fill(backdrop, null, new Color32(19, 34, 28, 255));

            var header = UiKit.Box("Lobby header", stage, 40, 26, 1520, 94);
            HomeText(header, "SA BÀN  /  CHƠI CÙNG BẠN BÈ", 17, HomeGold, 0, 0, 500, 30, true);
            HomeText(header, "Phòng chờ", 48, HomeIvory, 0, 30, 540, 62, true);
            UiKit.Fill(UiKit.Box("Header rule", stage, 40, 126, 1520, 1), null, new Color32(86, 110, 90, 255));
            leaveLobby = HomeButton(stage, "Rời phòng", 1332, 43, 228, 54, () => session.Leave());

            UiKit.Icon(stage, UiKit.People, HomeGold, 41, 150, 34);
            roomCount = HomeText(stage, "0 / 6 người", 25, HomeIvory, 90, 143, 244, 50, true);
            roomAddress = HomeText(stage, "Mạng LAN", 21, HomeMuted, 336, 143, 480, 50);
            inviteToggle = HomeButton(stage, "Mời bạn bè", 1240, 142, 320, 52, ToggleInvites, false, UiKit.Network);

            inviteDetails = UiKit.Box("Room connection details", stage, 561, 202, 999, 108);
            UiKit.Fill(inviteDetails, UiKit.RoundedSmall, new Color32(28, 49, 39, 255), 1.35f);
            inviteFeedback = HomeText(inviteDetails, "Bấm để sao chép cả IP và cổng", 20, HomeMuted, 18, 50, 865, 43);
            inviteFirst = HomeButton(inviteDetails, "Địa chỉ 1", 18, 8, 420, 46, () => CopyLobbyAddress(0));
            inviteSecond = HomeButton(inviteDetails, "Địa chỉ 2", 451, 8, 420, 46, () => CopyLobbyAddress(1));
            inviteDetails.gameObject.SetActive(false);

            for (int slot = 0; slot < 6; slot++)
                seats.Add(new SlotCard(stage, font, slot + 1, 40 + slot % 3 * 512, 210 + slot / 3 * 265,
                    () => CycleGeneral(-1), () => CycleGeneral(1)));

            // Keep the seat grid fixed, and layer optional room details above the grid only while requested.
            inviteDetails.SetAsLastSibling();
            var actions = UiKit.Box("Room actions", stage, 40, 760, 1520, 106);
            UiKit.Fill(actions, UiKit.RoundedSmall, new Color32(33, 53, 43, 255), 1.35f);
            HomeText(actions, "TRƯỚC KHI VÀO TRẬN", 17, HomeGold, 24, 8, 450, 30, true);
            lobbyHint = HomeText(actions, "", 28, HomeIvory, 24, 35, 735, 57, true);
            ready = HomeButton(actions, "SẴN SÀNG", 902, 19, 268, 66,
                () => session.SetReady(!session.Snapshot.LocalReady));
            start = HomeButton(actions, "BẮT ĐẦU", 1190, 19, 302, 66, () => session.StartScene(), true, UiKit.Flag);
        }

        private void ToggleInvites()
        {
            invitesOpen = !invitesOpen;
            RenderInvites(session != null && session.Snapshot.Status == LanSessionStatus.Host);
        }

        private void RenderInvites(bool isHost)
        {
            inviteToggle.Root.SetActive(isHost);
            inviteDetails.gameObject.SetActive(isHost && invitesOpen);
            inviteToggle.Label.text = invitesOpen ? "Ẩn địa chỉ" : "Mời bạn bè";
            inviteFirst.Root.SetActive(inviteAddresses.Length > 0);
            inviteSecond.Root.SetActive(inviteAddresses.Length > 1);
            for (int i = 0; i < inviteAddresses.Length && i < 2; i++)
                (i == 0 ? inviteFirst : inviteSecond).Label.text = $"{inviteAddresses[i]}:{port.text.Trim()}";
            if (inviteAddresses.Length == 0) inviteFeedback.text = "Máy chưa có địa chỉ LAN dùng được.";
        }

        private void CopyLobbyAddress(int index)
        {
            if (session == null || session.Snapshot.Status != LanSessionStatus.Host || index >= inviteAddresses.Length) return;
            GUIUtility.systemCopyBuffer = $"{inviteAddresses[index]}:{port.text.Trim()}";
            inviteFeedback.text = "Đã sao chép IP và cổng.";
        }

        // ---- Match --------------------------------------------------------------------------------

        private void BuildMatch()
        {
            var stage = StageOf(matchScreen);
            var phase = UiKit.Box("Phase chip", stage, 28, 24, 360, 120);
            UiKit.Fill(phase, UiKit.RoundedSmall, Night, 1.4f);
            phaseText = UiKit.Text(phase, font, "", 30, UiKit.Amber, 22, 10, 320, 42);
            phaseText.fontStyle = FontStyles.Bold;
            phaseText.characterSpacing = 3;
            clockText = UiKit.Text(phase, font, "", 52, UiKit.Cream, 22, 50, 200, 64);
            clockText.fontStyle = FontStyles.Bold;
            roundText = UiKit.Text(phase, font, "", 26, new Color(1, 1, 1, 0.75f), 210, 62, 140, 48, TextAlignmentOptions.MidlineRight);

            leaveMatch = UiKit.MakeButton(stage, font, "Rời", UiKit.ButtonStyle.Warning, StageWidth - 28 - 120, 24, 120, 56,
                () => session.Leave(), 22);
            var baseHead = UiKit.Text(stage, font, "CĂN CỨ", 20, UiKit.Cream, StageWidth - 28 - 300, 100, 290, 30,
                TextAlignmentOptions.MidlineRight);
            baseHead.fontStyle = FontStyles.Bold;
            baseHead.outlineWidth = 0.2f;
            baseHead.outlineColor = new Color32(0, 0, 0, 200);
            for (int i = 0; i < 6; i++)
                chips.Add(new PlayerChip(stage, font, StageWidth - 28 - PlayerChip.Width, 136 + i * (PlayerChip.Height + 8)));

            var codeBack = UiKit.Box("Match code", stage, 28, StageHeight - 28 - 56, 360, 56);
            UiKit.Fill(codeBack, UiKit.RoundedSmall, Night, 1.4f);
            matchCode = UiKit.Text(codeBack, font, "", 22, UiKit.Cream, 18, 0, 330, 56);

            returnLobby = UiKit.MakeButton(stage, font, "VỀ PHÒNG CHỜ", UiKit.ButtonStyle.Secondary,
                StageWidth - 28 - 320, StageHeight - 28 - 80, 320, 80, () => session.ReturnToLobby(), 28);
            sample = UiKit.MakeButton(stage, font, "Lệnh thử", UiKit.ButtonStyle.Quiet,
                StageWidth - 28 - 320 - 16 - 200, StageHeight - 28 - 80, 200, 80, () => session.SendSample(), 24);
            // Step 03 test command; its Planning placeholder phase no longer occurs (D025).
            sample.Root.SetActive(false);
        }

        private void BuildToast(RectTransform canvas)
        {
            var holder = UiKit.Rect("Toast layer", canvas);
            holder.anchorMin = holder.anchorMax = holder.pivot = new Vector2(0.5f, 1);
            holder.sizeDelta = new Vector2(760, 84);
            holder.anchoredPosition = new Vector2(0, -112);
            toast = holder.gameObject;
            toastBack = UiKit.Fill(holder, UiKit.RoundedSmall, UiKit.Clay, 1.4f);
            toastText = UiKit.Text(holder, font, "", 28, UiKit.Cream, 20, 0, 720, 84, TextAlignmentOptions.Center);
            toastText.fontStyle = FontStyles.Bold;
            toast.SetActive(false);
        }

        // ---- intents ------------------------------------------------------------------------------

        private void OnHost()
        {
            ApplyName(nameField.text);
            SaveName(nameField.text);
            target = $"cổng {port.text.Trim()}";
            session.Host(port.text);
        }

        private void OnJoin()
        {
            ApplyName(nameField.text);
            SaveName(nameField.text);
            target = $"{address.text.Trim()} : {port.text.Trim()}";
            session.Join(address.text.Trim(), port.text);
        }

        private void ApplyName(string value)
        {
            if (session != null && !string.IsNullOrWhiteSpace(value)) session.DisplayName = value;
        }

        private static void SaveName(string value)
        {
            PlayerPrefs.SetString(NamePreference, value.Trim());
            PlayerPrefs.Save();
        }

        // ---- state --------------------------------------------------------------------------------

        private void OnEnable()
        {
            if (session != null)
            {
                session.Changed += Refresh;
                if (nameField != null) ApplyName(nameField.text);
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (session != null) session.Changed -= Refresh;
        }

        private void Refresh()
        {
            if (toastText == null) return;
            var state = session != null ? session.Snapshot : default;
            bool connected = state.Status == LanSessionStatus.Host || state.Status == LanSessionStatus.Client;
            bool isHost = state.Status == LanSessionStatus.Host;
            TrackConnection(state.Status);

            bool inMatch = connected && state.MatchStarted;
            bool inLobby = connected && !state.MatchStarted;
            homeScreen.gameObject.SetActive(!connected);
            if (connected && homePage != HomePage.Menu) OpenHome(HomePage.Menu, false);
            lobbyScreen.gameObject.SetActive(inLobby);
            // The CTF arena scene brings its own camera and HUD for the run and its results.
            bool inArena = state.Phase == MatchPhase.CaptureTheFlag;
            // The Draft screen (DraftPanel) owns the whole view while recruiting.
            standardMatchView = inMatch && !inArena && state.Phase != MatchPhase.Draft;
            UpdateCombatVisibility();
            arenaBar.gameObject.SetActive(inMatch && inArena && PlayerGuide.ShowMapDetails);
            arenaReturn.Root.SetActive(isHost);
            arenaReturn.Button.interactable = state.CanReturnToLobby;
            connectingOverlay.gameObject.SetActive(state.Status == LanSessionStatus.Connecting ||
                                                   state.Status == LanSessionStatus.Leaving);
            diorama.SetView(inMatch ? DioramaView.Match : inLobby ? DioramaView.Lobby : DioramaView.Home);
            showcase.Visible = false;

            bool idle = session != null && state.Status == LanSessionStatus.Idle;
            nameField.interactable = address.interactable = port.interactable = idle;
            host.Button.interactable = join.Button.interactable = idle;
            findRoom.Button.interactable = createRoom.Button.interactable = idle;
            homePane.GetComponent<CanvasGroup>().interactable = !connectingOverlay.gameObject.activeSelf;
            cancelConnect.Button.interactable = state.Status == LanSessionStatus.Connecting;
            leaveLobby.Button.interactable = leaveMatch.Button.interactable = connected;

            IndexPeers(state);
            if (inLobby) RefreshLobby(state, isHost);
            else invitesOpen = false;
            if (inMatch) RefreshMatch(state, isHost);
            else diorama.SetOwners(Array.Empty<BaseOwner>());
            RefreshConnecting(state);
            RefreshNotice(state);
            displayedSeconds = -2;
            Update();
        }

        private void IndexPeers(in LanSessionSnapshot state)
        {
            Array.Clear(bySlot, 0, bySlot.Length);
            if (state.Peers == null) return;
            foreach (var peer in state.Peers)
                if (peer.Slot >= 1 && peer.Slot <= 6) bySlot[peer.Slot] = peer;
        }

        private LobbyPeerView? Local()
        {
            for (int slot = 1; slot <= 6; slot++)
                if (bySlot[slot] is LobbyPeerView peer && peer.IsLocal) return peer;
            return null;
        }

        private void RefreshLobby(in LanSessionSnapshot state, bool isHost)
        {
            roomAddress.text = isHost ? "Bạn là chủ phòng · Mạng LAN" : "Đã kết nối với chủ phòng";
            RenderInvites(isHost);
            int present = 0, active = 0, readyCount = 0;
            bool canPick = state.CanToggleReady && !state.LocalReady;
            for (int slot = 1; slot <= 6; slot++)
            {
                if (bySlot[slot] is LobbyPeerView peer)
                {
                    present++;
                    if (peer.State == LobbyPeerState.Connected) { active++; if (peer.Ready) readyCount++; }
                    seats[slot - 1].Show(peer, showcase.PortraitsReady ? showcase.Portrait(peer.Character) : null, canPick);
                    if (peer.IsLocal && peer.Character == pendingGeneral) pendingGeneral = -1;
                }
                else seats[slot - 1].ShowEmpty();
            }
            roomCount.text = $"{present} / {(state.MaxPlayers > 0 ? state.MaxPlayers : MatchRules.Mvp.MaxPlayers)} người";

            ready.Button.interactable = state.CanToggleReady;
            ready.Label.text = state.LocalReady ? "Hủy sẵn sàng" : "SẴN SÀNG";
            var readyColors = ready.Button.colors;
            bool primary = !state.LocalReady;
            readyColors.normalColor = primary ? HomeGold : new Color32(30, 52, 42, 247);
            readyColors.selectedColor = readyColors.highlightedColor = Color.Lerp(readyColors.normalColor, Color.white, .24f);
            readyColors.pressedColor = Color.Lerp(readyColors.normalColor, Color.black, .2f);
            ready.Button.colors = readyColors;
            ready.Label.color = primary ? HomeInk : HomeIvory;
            start.Root.SetActive(isHost);
            start.Button.interactable = state.CanStartScene;
            int min = MatchRules.Mvp.MinPlayers;
            lobbyHint.text = active < min ? $"Cần ít nhất {min} người"
                : readyCount < active ? $"Sẵn sàng {readyCount}/{active}"
                : isHost ? "Tất cả sẵn sàng!" : "Chờ chủ phòng";
            lobbyHint.color = active >= min && readyCount == active ? UiKit.Amber : UiKit.Cream;

        }

        /// <summary>Asks the server for the next or previous general; the seat changes once it confirms.</summary>
        private void CycleGeneral(int step)
        {
            var state = session.Snapshot;
            if (!state.CanToggleReady || state.LocalReady || !(Local() is LobbyPeerView local)) return;
            int from = pendingGeneral >= 0 && Time.unscaledTime - pendingSince < 1.5f ? pendingGeneral : local.Character;
            pendingGeneral = ((from + step) % Generals.Count + Generals.Count) % Generals.Count;
            pendingSince = Time.unscaledTime;
            session.SelectCharacter(pendingGeneral);
        }

        private void RefreshMatch(in LanSessionSnapshot state, bool isHost)
        {
            owners.Clear();
            int chip = 0;
            for (int slot = 1; slot <= 6; slot++)
            {
                if (!(bySlot[slot] is LobbyPeerView peer)) continue;
                if (peer.SpawnPoint >= 0) owners.Add(new BaseOwner(peer.SpawnPoint, peer.Slot, peer.Character, peer.IsLocal));
                chips[chip++].Show(peer, showcase.PortraitsReady ? showcase.Portrait(peer.Character) : null);
            }
            for (; chip < chips.Count; chip++) chips[chip].Hide();
            diorama.SetOwners(owners);
            phaseText.text = PhaseName(state.Phase).ToUpperInvariant();
            matchCode.text = $"Trận {state.MatchCode}";
            returnLobby.Root.SetActive(isHost);
            returnLobby.Button.interactable = state.CanReturnToLobby;
        }

        private void TrackConnection(LanSessionStatus status)
        {
            if (status == lastStatus) return;
            if (status == LanSessionStatus.Connecting)
            {
                connectStarted = Time.unscaledTime;
                reachedRoom = false;
            }
            if (status == LanSessionStatus.Host || status == LanSessionStatus.Client) reachedRoom = true;
            if (status == LanSessionStatus.Host)
            {
                string found = FindLanAddresses();
                inviteAddresses = found.Split(new[] { "  ·  " }, StringSplitOptions.RemoveEmptyEntries);
                invitesOpen = false;
                inviteFeedback.text = "Bấm để sao chép cả IP và cổng";
            }
            lastStatus = status;
        }

        private void RefreshConnecting(in LanSessionSnapshot state)
        {
            if (state.Status == LanSessionStatus.Leaving)
            {
                connectingText.text = "Đang rời phòng...";
                return;
            }
            int waited = Mathf.FloorToInt(Time.unscaledTime - connectStarted);
            displayedWait = waited;
            connectingText.text = $"{target}\n{waited} giây";
        }

        private void RefreshNotice(in LanSessionSnapshot state)
        {
            string message = session == null ? "Thiếu dịch vụ LAN" : state.Notice switch
            {
                LanNotice.InvalidEndpoint => "Địa chỉ hoặc cổng sai",
                LanNotice.StartFailed => "Không mở được phòng",
                LanNotice.Reconnecting => "Mất kết nối. Đang thử quay lại trận…",
                LanNotice.Reconnected => "Đã quay lại đúng phe và vòng đang chơi.",
                LanNotice.ReconnectExpired => "Không thể quay lại trận. Bạn có thể tạo hoặc vào phòng mới.",
                LanNotice.HostLeft => "Chủ phòng đã rời. Trận đã kết thúc.",
                LanNotice.Disconnected => reachedRoom ? "Chủ phòng đã rời hoặc mất kết nối. Trận đã kết thúc." : "Không tìm thấy phòng. Kiểm tra IP và cổng của chủ phòng.",
                LanNotice.SceneLoadFailed => "Lỗi tải trận",
                LanNotice.RequestAccepted => "Đã nhận lệnh",
                LanNotice.RequestRejected => "Lệnh bị từ chối",
                LanNotice.RoomFull => "Phòng đã đủ 6 người",
                LanNotice.MatchInProgress => "Trận đang diễn ra",
                LanNotice.VersionMismatch => "Khác phiên bản game. Hãy dùng cùng bản với chủ phòng.",
                LanNotice.DuplicateIdentity => "Máy này đã trong phòng",
                LanNotice.JoinRefused => "Bị từ chối vào phòng",
                LanNotice.StartRejected => "Chưa thể bắt đầu",
                LanNotice.ReadyRejected => "Chưa đổi được",
                LanNotice.CharacterRejected => "Hủy sẵn sàng để đổi tướng",
                _ => ""
            };
            if (state.Notice != shownNotice)
            {
                shownNotice = state.Notice;
                toastUntil = Time.unscaledTime + (state.Notice == LanNotice.RequestAccepted ? 3f : 6f);
            }
            toastText.text = message;
            toastBack.color = state.Notice == LanNotice.RequestAccepted ? UiKit.Olive : UiKit.Clay;
            toast.SetActive(message.Length > 0 && (session == null || Time.unscaledTime < toastUntil));
        }

        private void Update()
        {
            if (session == null || toastText == null) return;
            TickHome();
            var state = session.Snapshot;
            if (toast.activeSelf && Time.unscaledTime >= toastUntil) toast.SetActive(false);
            if (!PlayerInputGate.Blocked && lobbyScreen.gameObject.activeSelf && Keyboard.current is Keyboard keys)
            {
                if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) CycleGeneral(-1);
                else if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) CycleGeneral(1);
            }
            if (state.Status == LanSessionStatus.Connecting &&
                Mathf.FloorToInt(Time.unscaledTime - connectStarted) != displayedWait)
                RefreshConnecting(state);
            if (!portraitsShown && showcase.PortraitsReady)
            {
                portraitsShown = true;

                Refresh();
                return;
            }

            int seconds = -1;
            if ((state.Status == LanSessionStatus.Host || state.Status == LanSessionStatus.Client) && state.PhaseEndServerTime > 0)
                seconds = (int)Math.Ceiling(Math.Max(0, state.PhaseEndServerTime - session.ServerTime));
            if (seconds == displayedSeconds) return;
            displayedSeconds = seconds;
            clockText.text = seconds < 0 ? "--:--" : $"{seconds / 60:00}:{seconds % 60:00}";
            clockText.color = seconds >= 0 && seconds <= 10 ? new Color32(255, 140, 110, 255) : UiKit.Cream;
            roundText.text = $"Vòng {state.Round}/{MatchRules.Mvp.Rounds}";
        }

        private void LateUpdate()
        {
            UpdateCombatVisibility();
            if (showingCombat || PlayerInputGate.Blocked) return;
            // Keyboard users always keep a focused control, even after the focused one disappears.
            var events = EventSystem.current;
            if (events == null || focusOrder == null) return;
            // In the arena the keyboard drives the avatar: no focused button, so Space or Enter never leaves.
            if (session != null && session.Snapshot.Phase == MatchPhase.CaptureTheFlag)
            {
                if (events.currentSelectedGameObject != null) events.SetSelectedGameObject(null);
                return;
            }
            var selected = events.currentSelectedGameObject;
            if (selected != null)
            {
                var control = selected.GetComponent<Selectable>();
                if (control != null && control.IsInteractable() && control.gameObject.activeInHierarchy) return;
            }
            foreach (var candidate in focusOrder)
                if (candidate.Root.activeInHierarchy && candidate.Button.interactable)
                {
                    candidate.Button.Select();
                    return;
                }
        }

        private void UpdateCombatVisibility()
        {
            bool visible = standardMatchView && combatHudSource != null && combatHudSource.Visible;
            bool legacyVisible = standardMatchView && !visible;
            if (matchScreen.gameObject.activeSelf != legacyVisible)
                matchScreen.gameObject.SetActive(legacyVisible);
            if (visible == showingCombat) return;
            showingCombat = visible;
            diorama.View.enabled = !visible;
            diorama.gameObject.SetActive(!visible);
        }

        private static string PhaseName(MatchPhase phase) => phase switch
        {
            MatchPhase.Lobby => "Phòng chờ",
            MatchPhase.Briefing => "Phổ biến",
            MatchPhase.CaptureTheFlag => "Cướp cờ",
            MatchPhase.Draft => "Tuyển quân",
            MatchPhase.Planning => "Bày trận",
            MatchPhase.Battle => "Chiến đấu",
            MatchPhase.RoundResults => "Kết quả vòng",
            MatchPhase.FinalResults => "Tổng kết",
            _ => "—"
        };

        /// <summary>IPv4 addresses of this PC on active non-loopback adapters, so the host can tell friends where to join.</summary>
        private static string FindLanAddresses()
        {
            var found = new List<string>();
            try
            {
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var unicast in adapter.GetIPProperties().UnicastAddresses)
                    {
                        if (unicast.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string text = unicast.Address.ToString();
                        if (text.StartsWith("169.254.", StringComparison.Ordinal) || found.Contains(text)) continue;
                        found.Add(text);
                        if (found.Count == 2) return string.Join("  ·  ", found);
                    }
                }
            }
            catch (Exception exception) when (exception is NetworkInformationException || exception is PlatformNotSupportedException)
            {
                return "";
            }
            return string.Join("  ·  ", found);
        }
    }
}
