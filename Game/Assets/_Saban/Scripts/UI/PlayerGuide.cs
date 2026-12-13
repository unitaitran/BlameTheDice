using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Saban.UI
{
    /// <summary>Local presentation only. Never pauses the shared clock or changes a match snapshot.</summary>
    public sealed class PlayerGuide : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static bool ReduceMotion => PlayerPrefs.GetInt("saban.ui.reduceMotion", 1) != 0;
        public static bool ReduceFlashes => PlayerPrefs.GetInt("saban.ui.reduceFlashes", 1) != 0;
        public static float Size => Mathf.Clamp(PlayerPrefs.GetFloat("saban.ui.size", 1), 1, 1.1f);
        private static readonly Color GuideIvory = new Color32(249, 243, 225, 255);
        private static readonly Color GuideMuted = new Color32(189, 207, 191, 255);
        private static readonly Color GuideSurface = new Color32(24, 40, 33, 255);
        private TMP_FontAsset font;
        private RectTransform root, modal, content;
        private AudioSource audioSource;
        private AudioClip cue;
        private GameObject previousFocus;
        private readonly System.Collections.Generic.Dictionary<CanvasGroup, bool> backgroundGroups = new System.Collections.Generic.Dictionary<CanvasGroup, bool>();
        private readonly System.Collections.Generic.List<CanvasGroup> ownedGroups = new System.Collections.Generic.List<CanvasGroup>();
        private bool settings;

        private void IsolateBackground()
        {
            foreach (var canvas in FindObjectsByType<Canvas>())
            {
                if (canvas.transform.IsChildOf(modal)) continue;
                var group = canvas.GetComponent<CanvasGroup>();
                if (group == null) { group = canvas.gameObject.AddComponent<CanvasGroup>(); ownedGroups.Add(group); }
                if (!backgroundGroups.ContainsKey(group)) backgroundGroups.Add(group, group.interactable);
                group.interactable = false;
            }
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null && (events.currentSelectedGameObject == null || !events.currentSelectedGameObject.transform.IsChildOf(content)))
                events.SetSelectedGameObject(content.GetComponentInChildren<Button>().gameObject);
        }

        private void RestoreBackground()
        {
            foreach (var pair in backgroundGroups) if (pair.Key != null) pair.Key.interactable = pair.Value;
            backgroundGroups.Clear();
            foreach (var group in ownedGroups) if (group != null) Destroy(group);
            ownedGroups.Clear();
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null)
            {
                var target = previousFocus != null ? previousFocus.GetComponent<Selectable>() : null;
                events.SetSelectedGameObject(target != null && target.isActiveAndEnabled && target.IsInteractable() ? previousFocus : null);
            }
        }
        private bool priorOpen, homeHasMenu;
        private RectTransform helpButton, settingsButton;
        private Saban.Presentation.LanSessionSource session;
        private float nextTypography;
        internal static bool ShowMapDetails => PlayerPrefs.GetInt("saban.ui.mapDetails", 0) != 0;
        private readonly System.Collections.Generic.Dictionary<TMP_Text, float> baseSizes = new System.Collections.Generic.Dictionary<TMP_Text, float>();

        public void Configure(Transform canvas, TMP_FontAsset typeface, bool homeHasMenu = false)
        {
            font = typeface;
            this.homeHasMenu = homeHasMenu;
            session = FindAnyObjectByType<Saban.Presentation.LanSessionSource>();
            root = UiKit.Rect("Help and settings", canvas);
            UiKit.Stretch(root);
            UiKit.MakeButton(root, font, "Hướng dẫn", UiKit.ButtonStyle.Quiet, 612, 382, 208, 52, () => Open(false), 22);
            UiKit.MakeButton(root, font, "Cài đặt", UiKit.ButtonStyle.Quiet, 836, 382, 144, 42, () => Open(true), 21);
            helpButton = (RectTransform)root.GetChild(0);
            settingsButton = (RectTransform)root.GetChild(1);
            if (homeHasMenu)
            {
                helpButton.gameObject.SetActive(false);
                settingsButton.gameObject.SetActive(false);
            }
            // Anchored utility actions remain available in every phase without covering the bottom command bar.
            var bar = root;
            foreach (Transform child in bar)
            {
                var rect = (RectTransform)child;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
                rect.anchoredPosition = new Vector2(child.name == "Hướng dẫn" ? -112 : 112, 22);
                rect.sizeDelta = new Vector2(208, 48);
            }
            modal = UiKit.Rect("Modal backdrop", root);
            UiKit.Stretch(modal);
            modal.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            UiKit.Fill(modal, null, new Color(0, 0, 0, .72f)).raycastTarget = true;
            content = UiKit.Box("Guide card", modal, 0, 0, 960, 640);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f,.5f);
            content.anchoredPosition = Vector2.zero;
            UiKit.Fill(content, UiKit.Rounded, GuideSurface).raycastTarget = true;
            modal.gameObject.SetActive(false);
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0;
            const int rate = 24000;
            float[] samples = new float[rate / 8];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = Mathf.Sin(2 * Mathf.PI * 660 * i / rate) * .12f * Mathf.Sin(Mathf.PI * i / samples.Length);
            cue = AudioClip.Create("Sa ban generated cue CC0", samples.Length, 1, rate, false);
            cue.SetData(samples, 0);
            ApplyVolume();
        }

        public void PlayCue()
        {
            if (audioSource != null && cue != null) audioSource.PlayOneShot(cue);
        }

        public void Open(bool showSettings)
        {
            if (!IsOpen) previousFocus = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            settings = showSettings;
            IsOpen = true;
            Saban.Core.PlayerInputGate.Blocked = true;
            modal.gameObject.SetActive(true);
            modal.SetAsLastSibling();
            Draw(false);
            PlayCue();
            IsolateBackground();
        }

        public void Close()
        {
            modal.gameObject.SetActive(false);
            IsOpen = false;
            Saban.Core.PlayerInputGate.Blocked = false;
            RestoreBackground();
        }

        private void ClearContent()
        {
            foreach (Transform child in content) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        }

        private void Draw(bool tactical)
        {
            ClearContent();
            UiKit.Fill(UiKit.Box("Gold accent", content, 40, 20, 52, 2), null, new Color32(232, 199, 127, 255));
            UiKit.Text(content, font, settings ? "Cài đặt" : "Hướng dẫn", 38, GuideIvory, 40, 24, 700, 64).fontStyle = FontStyles.Bold;
            UiKit.MakeButton(content, font, "Đóng", UiKit.ButtonStyle.Quiet, 770, 28, 150, 52, Close, 22);
            if (settings) { DrawSettings(); return; }
            UiKit.MakeButton(content, font, "Cướp cờ", UiKit.ButtonStyle.Quiet, 40, 108, 210, 52, () => Draw(false), 23);
            UiKit.MakeButton(content, font, "Sa bàn", UiKit.ButtonStyle.Quiet, 266, 108, 210, 52, () => Draw(true), 23);
            UiKit.MakeButton(content, font, "Sáu phe", UiKit.ButtonStyle.Quiet, 492, 108, 210, 52, DrawRoster, 23);
            string[] titles = tactical ? new[] { "Chọn quân", "Di chuyển", "Chiếm mục tiêu", "Đọc cảnh báo bom" }
                : new[] { "Di chuyển", "Nhặt cờ", "Trả cờ", "Chạm đối thủ" };
            string[] lines = tactical ? new[] {
                "Nhấp trái vào tổ của bạn, hoặc kéo khung để chọn nhiều tổ.",
                "Nhấp phải để đi / đánh. WASD di camera, cuộn chuột thu phóng.",
                "Bộ binh / công binh đứng ở mục tiêu 5 giây. Có địch thì dừng chiếm.",
                "Xem hành lang được đánh dấu. Còn ít nhất 12 giây để rút vào hầm." }
                : new[] {
                "WASD hoặc phím mũi tên để đi trên sân chơi.",
                "Đến gần cờ rồi bấm E. Mỗi người chỉ mang một cờ.",
                "Đi vào vùng trả của phe mình. Mỗi cờ trả được là 1 điểm cướp cờ.",
                "Không mang cờ: quay về phía đối thủ gần bạn và bấm F để làm rơi cờ." };
            for (int i = 0; i < titles.Length; i++)
            {
                float y = 184 + i * 86;
                UiKit.Text(content, font, (i + 1) + ". " + titles[i], 24, GuideIvory, 40, y, 870, 34).fontStyle = FontStyles.Bold;
                UiKit.Text(content, font, lines[i], 22, GuideMuted, 40, y + 34, 870, 44);
            }
            UiKit.Text(content, font, "Có thể xem lại bất cứ lúc nào. Trận mạng vẫn tiếp tục khi mở hướng dẫn.", 21,
                GuideMuted, 40, 552, 870, 60);
        }

        private void DrawRoster()
        {
            Draw(false);
            foreach (Transform child in content)
                if (((RectTransform)child).anchoredPosition.y < -175) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            var draft = FindAnyObjectByType<Saban.Presentation.DraftSource>();
            if (session == null || draft == null) return;
            var snapshot = draft.Snapshot;
            UiKit.Text(content, font, "Phe / người chơi", 22, GuideMuted, 40, 184, 550, 44);
            UiKit.Text(content, font, "Phiếu", 22, GuideMuted, 600, 184, 90, 44);
            UiKit.Text(content, font, "Tổ / biên chế", 22, GuideMuted, 704, 184, 206, 44);
            int row = 0;
            foreach (var peer in session.Snapshot.Peers)
            {
                int squads = 0, manpower = 0;
                foreach (var unit in snapshot.Units)
                    if (unit.Owner == peer.Slot && (unit.State == Saban.Core.UnitState.Deployed || unit.State == Saban.Core.UnitState.PendingDeployment || unit.State == Saban.Core.UnitState.Surrendered))
                    { squads++; manpower += Saban.Core.UnitCatalog.Mvp[unit.Kind].Manpower; }
                string tickets = snapshot.Tickets.Count > peer.Slot ? snapshot.Tickets[peer.Slot].ToString() : "—";
                UiKit.Text(content, font, $"{FactionStyle.Name(peer.Slot)} · {peer.DisplayName}", 22, GuideIvory, 40, 234 + row * 48, 550, 44);
                UiKit.Text(content, font, tickets, 22, GuideIvory, 600, 234 + row * 48, 90, 44);
                UiKit.Text(content, font, $"{squads}/6 · {manpower}/8", 22, GuideIvory, 704, 234 + row++ * 48, 206, 44);
            }
            UiKit.Text(content, font, "Số liệu theo snapshot tuyển quân gần nhất. Điểm do chủ phòng chốt.", 21, GuideMuted, 40, 548, 870, 64);
        }

        private void DrawSettings()
        {
            SliderSetting("Âm lượng", 124, 0, 1, PlayerPrefs.GetFloat("saban.ui.volume", .5f), value => {
                PlayerPrefs.SetFloat("saban.ui.volume", value); ApplyVolume(); });
            SliderSetting("Cỡ UI · 100–110%", 234, 1, 1.1f, Size, value => PlayerPrefs.SetFloat("saban.ui.size", value));
            ToggleSetting("Giảm chuyển động", 326, "saban.ui.reduceMotion");
            ToggleSetting("Giảm chớp sáng", 382, "saban.ui.reduceFlashes");
            ToggleSetting("Hiện bảng và phím chi tiết trên sa bàn", 438, "saban.ui.mapDetails", 0);
            UiKit.MakeButton(content, font, "Hướng dẫn chơi", UiKit.ButtonStyle.Secondary, 40, 520, 221, 52,
                () => Open(false), 22);
            UiKit.MakeButton(content, font, "Nghe thử", UiKit.ButtonStyle.Quiet, 274, 520, 150, 52, PlayCue, 21);
            bool inRoom = session != null && session.Snapshot.MatchStarted;
            if (inRoom)
            {
                if (session.Snapshot.CanReturnToLobby)
                    UiKit.MakeButton(content, font, "Về phòng chờ", UiKit.ButtonStyle.Quiet, 438, 520, 200, 52,
                        () => { Close(); session.ReturnToLobby(); }, 21);
                UiKit.MakeButton(content, font, "Rời phòng", UiKit.ButtonStyle.Quiet, 650, 520, 170, 52,
                    () => { Close(); session.Leave(); }, 21);
            }
            else UiKit.MakeButton(content, font, "Đổi chế độ màn hình", UiKit.ButtonStyle.Quiet, 438, 520, 292, 52, ToggleDisplay, 21);
            UiKit.Text(content, font, "Cài đặt chỉ lưu trên máy này; mở menu không dừng trận mạng.",
                20, GuideMuted, 40, 582, 880, 38);
        }

        private void SliderSetting(string caption, float y, float min, float max, float value, UnityEngine.Events.UnityAction<float> changed)
        {
            UiKit.Text(content, font, caption, 24, GuideIvory, 40, y, 850, 40);
            var track = UiKit.Box(caption + " slider", content, 40, y + 48, 860, 30);
            var background = UiKit.Fill(track, UiKit.RoundedSmall, UiKit.PaperLine); background.raycastTarget = true;
            var area = UiKit.Rect("Handle slide area", track);
            UiKit.Stretch(area);
            area.offsetMin = new Vector2(14, 0);
            area.offsetMax = new Vector2(-14, 0);
            var handle = UiKit.Rect("Handle", area);
            handle.anchorMin = handle.anchorMax = handle.pivot = new Vector2(.5f, .5f);
            handle.anchoredPosition = Vector2.zero;
            handle.sizeDelta = new Vector2(28, 0);
            UiKit.Fill(handle, UiKit.RoundedSmall, UiKit.Olive).raycastTarget = true;
            var slider = track.gameObject.AddComponent<Slider>();
            slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = min; slider.maxValue = max; slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(changed);
        }

        private static void ToggleDisplay()
        {
            if (Screen.fullScreenMode == FullScreenMode.Windowed)
            {
                var desktop = Screen.currentResolution;
                Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
            }
            else Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
        }

        private void ToggleSetting(string caption, float y, string key, int defaultValue = 1)
        {
            var rect = UiKit.Box(caption, content, 40, y, 860, 54);
            // The entire labelled row is a pointer target, not only the check mark.
            UiKit.Fill(rect, null, Color.clear).raycastTarget = true;
            var box = UiKit.Box("Toggle", rect, 0, 8, 38, 38);
            var background = UiKit.Fill(box, UiKit.RoundedSmall, UiKit.PaperLine); background.raycastTarget = true;
            var mark = UiKit.Icon(box, UiKit.Check, UiKit.Olive, 4, 4, 30);
            var toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = background; toggle.graphic = mark;
            toggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt(key, defaultValue) != 0);
            toggle.onValueChanged.AddListener(value => PlayerPrefs.SetInt(key, value ? 1 : 0));
            UiKit.Text(rect, font, caption, 24, GuideIvory, 60, 0, 790, 54);
        }

        private void ApplyVolume() => audioSource.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("saban.ui.volume", .5f));

        private void LateUpdate()
        {
            if (modal == null) return;
            if (IsOpen) IsolateBackground();
            bool match = session != null && session.Snapshot.MatchStarted;
            bool lobby = session != null && !match && (session.Snapshot.Status == Saban.Presentation.LanSessionStatus.Host || session.Snapshot.Status == Saban.Presentation.LanSessionStatus.Client);
            bool draft = match && session.Snapshot.Phase == Saban.Core.MatchPhase.Draft;
            helpButton.gameObject.SetActive(!match && (lobby || !homeHasMenu));
            settingsButton.gameObject.SetActive(match || lobby || !homeHasMenu);
            PlaceUtility(helpButton, true, match, lobby, draft);
            PlaceUtility(settingsButton, false, match, lobby, draft);
            if (IsOpen && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
            Saban.Core.PlayerInputGate.UiSize = Size;
            Saban.Core.PlayerInputGate.ReduceMotion = ReduceMotion;
            Saban.Core.PlayerInputGate.ReduceFlashes = ReduceFlashes;
            ApplyTypography();
        }

        private void PlaceUtility(RectTransform button, bool help, bool match, bool lobby, bool draft)
        {
            button.anchorMin = button.anchorMax = new Vector2(.5f,.5f);
            button.pivot = new Vector2(0, 1);
            float x = help ? 612 : 836;
            float y = 382;
            button.sizeDelta = help ? new Vector2(208, 52) : new Vector2(144, 42);
            if (lobby) { x = help ? 934 : 1160; y = 43; button.sizeDelta = new Vector2(help ? 208 : 154, 54); }
            else if (match)
            {
                button.sizeDelta = new Vector2(144, 42);
                if (draft) { x = 1176; y = 23; }
                else if (session.Snapshot.Phase == Saban.Core.MatchPhase.FinalResults) { x = 1432; y = 132; }
                else { x = 728; y = ShowMapDetails ? 120 : 18; }
            }
            button.anchoredPosition = new Vector2(x - 800, 450 - y);
        }

        private void ApplyTypography()
        {
            if (Time.unscaledTime < nextTypography) return;
            nextTypography = Time.unscaledTime + .25f;
            // Bounded typography scale preserves existing safe-area layout and button hit areas.
            foreach (var text in FindObjectsByType<TMP_Text>())
            {
                if (!baseSizes.TryGetValue(text, out float size)) baseSizes[text] = size = text.fontSize;
                if (!text.enableAutoSizing && size <= 32) text.fontSize = size * Size;
            }
            // Remeasure in the same frame as the TMP change, including newly expanded hints.
            foreach (var hud in FindObjectsByType<NetworkCombatHud>()) hud.LayoutCommandHints();
            foreach (var dead in new System.Collections.Generic.List<TMP_Text>(baseSizes.Keys))
                if (dead == null) baseSizes.Remove(dead);
            if (priorOpen && !IsOpen) PlayerPrefs.Save();
            priorOpen = IsOpen;
        }

        private void OnDestroy()
        {
            RestoreBackground();
            IsOpen = false;
            Saban.Core.PlayerInputGate.Blocked = false;
            if (cue != null) Destroy(cue);
        }
    }
}
