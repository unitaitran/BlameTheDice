using System;
using System.Collections.Generic;
using Saban.Core;
using Saban.Ctf;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Saban.UI
{
    /// <summary>Displays the authoritative round state for both DevCTF and LAN play.</summary>
    public sealed class CtfHud : MonoBehaviour
    {
        [SerializeField] private CtfSessionSource source;
        [SerializeField] private TMP_FontAsset font;

        private RectTransform canvasRoot, board, controls;
        private Image localSymbol, localBadge, boardBack;
        private GameObject clockPanel, localControls;
        private TextMeshProUGUI clock, boardTitle, localName, objective;
        private UiKit.Action restart;
        private ScoreRow[] rows;
        private readonly List<CtfPlayerView> ordered = new List<CtfPlayerView>(6);
        private double endsAt;
        private int shownSeconds = -1;
        private bool finished, dirty;

        public void Configure(CtfSessionSource source, TMP_FontAsset font)
        {
            if (this.source != null) this.source.Changed -= OnChanged;
            this.source = source;
            this.font = font;
            if (canvasRoot != null && font != null)
                foreach (var text in canvasRoot.GetComponentsInChildren<TextMeshProUGUI>(true))
                    text.font = font;
            if (isActiveAndEnabled) Bind();
        }

        private void OnEnable() => Bind();

        private void Bind()
        {
            if (source == null)
            {
                if (canvasRoot != null) canvasRoot.gameObject.SetActive(false);
                return;
            }
            if (canvasRoot == null) Build();
            source.Changed -= OnChanged;
            source.Changed += OnChanged;
            OnChanged();
        }

        private void OnDisable()
        {
            if (source != null) source.Changed -= OnChanged;
            if (canvasRoot != null) canvasRoot.gameObject.SetActive(false);
        }

        private void OnChanged() => dirty = true;

        private void LateUpdate()
        {
            if (source == null || canvasRoot == null) return;
            if (dirty)
            {
                dirty = false;
                Draw(source.Snapshot);
            }
            if (!canvasRoot.gameObject.activeSelf || finished) return;
            board.gameObject.SetActive(source.IsLocalPractice || PlayerGuide.ShowMapDetails);
            int seconds = (int)Math.Ceiling(Math.Max(0, endsAt - source.Now));
            if (seconds == shownSeconds) return;
            shownSeconds = seconds;
            clock.text = $"{seconds / 60:00}:{seconds % 60:00}";
            clock.color = seconds <= 10 ? UiKit.Coral : UiKit.Cream;
        }

        private void Build()
        {
            canvasRoot = UiKit.Rect("Cướp cờ HUD", transform);
            var canvas = canvasRoot.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasRoot.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasRoot.gameObject.AddComponent<GraphicRaycaster>();

            var timer = UiKit.Box("Round clock", canvasRoot, 22, 20, 284, 108);
            clockPanel = timer.gameObject;
            UiKit.Fill(timer, UiKit.RoundedSmall, UiKit.DesktopSurface, 1.3f);
            UiKit.Fill(UiKit.Box("Timer accent", timer, 10, 15, 3, 77), UiKit.RoundedSmall, UiKit.DesktopGold);
            UiKit.Fill(UiKit.Box("Flag plate", timer, 22, 22, 60, 60), UiKit.RoundedSmall, UiKit.DesktopGold);
            UiKit.Icon(timer, UiKit.Flag, UiKit.Ink, 30, 30, 44);
            Bold(timer, "Cướp cờ", 23, UiKit.Mint, 93, 6, 175, 38);
            clock = Bold(timer, "--:--", 46, UiKit.Cream, 90, 40, 178, 57);

            controls = UiKit.Box("Điều khiển", canvasRoot, 22, 0, 750, 104);
            controls.anchorMin = controls.anchorMax = controls.pivot = Vector2.zero;
            controls.anchoredPosition = new Vector2(22, 20);
            UiKit.Fill(controls, UiKit.RoundedSmall, UiKit.DesktopSurface, 1.3f);
            localBadge = UiKit.Icon(controls, UiKit.Circle, UiKit.Mint, 14, 12, 39);
            localSymbol = UiKit.Icon(controls, UiKit.Circle, UiKit.Cream, 22, 20, 23);
            localName = Bold(controls, "", 23, UiKit.Cream, 62, 8, 156, 46);
            objective = UiKit.Text(controls, font, "", 22, UiKit.Mint, 226, 8, 507, 46);
            Key(controls, "WASD", "Di chuyển", 18, 94, 120);
            Key(controls, "E", "Nhặt cờ", 240, 42, 98);
            Key(controls, "F", "Chạm", 388, 42, 92);
            localControls = Key(controls, "Tab", "Đổi người", 542, 60, 125).gameObject;

            board = UiKit.Box("Bảng điểm cướp cờ", canvasRoot, 0, 0, 500, 390);
            boardBack = UiKit.Fill(board, UiKit.Rounded, UiKit.Paper);
            boardTitle = Bold(board, "Cờ đã trả", 28, UiKit.Ink, 16, 8, 278, 44);
            UiKit.Icon(board, UiKit.Flag, UiKit.Olive, 445, 9, 40);
            UiKit.Text(board, font, "Hạng", 20, UiKit.InkSoft, 11, 51, 62, 30);
            UiKit.Text(board, font, "Người chơi", 20, UiKit.InkSoft, 75, 51, 176, 30);
            UiKit.Text(board, font, "Cờ", 20, UiKit.InkSoft, 429, 51, 54, 30, TextAlignmentOptions.Center);
            rows = new ScoreRow[MatchRules.Mvp.MaxPlayers];
            for (int i = 0; i < rows.Length; i++) rows[i] = new ScoreRow(board, font, i);
            restart = UiKit.MakeButton(board, font, "Chơi lại  (R)", UiKit.ButtonStyle.Primary,
                16, 0, 468, 52, Restart, 24);
            canvasRoot.gameObject.SetActive(false);
        }

        private TextMeshProUGUI Bold(Transform parent, string caption, float size, Color color,
            float x, float y, float width, float height)
        {
            var label = UiKit.Text(parent, font, caption, size, color, x, y, width, height);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        private RectTransform Key(Transform parent, string key, string action, float x, float width, float labelWidth)
        {
            var group = UiKit.Box("Key " + key, parent, x, 58, width + labelWidth + 8, 33);
            UiKit.Pill(group, font, key, UiKit.Cream, UiKit.Ink, 0, 0, width, 33, out _, 20);
            UiKit.Text(group, font, action, 20, UiKit.Cream, width + 8, 0, labelWidth, 33);
            return group;
        }

        private void Restart()
        {
            if (source != null && source.IsLocalPractice && finished)
                source.Restart();
        }

        private void Draw(CtfSnapshot state)
        {
            if (state is not { Players: { Count: > 0 } })
            {
                canvasRoot.gameObject.SetActive(false);
                return;
            }
            canvasRoot.gameObject.SetActive(true);
            finished = state.Finished;
            endsAt = state.EndsAt;
            clockPanel.SetActive(!finished);
            controls.gameObject.SetActive(!finished);
            bool practice = source.IsLocalPractice;
            localControls.SetActive(practice);
            controls.sizeDelta = new Vector2(practice ? 750 : 560, 104);
            objective.rectTransform.sizeDelta = new Vector2(practice ? 507 : 318, 46);
            localName.text = "";
            objective.text = "";
            localBadge.enabled = localSymbol.enabled = false;
            ordered.Clear();
            for (int i = 0; i < state.Players.Count; i++)
            {
                CtfPlayerView player = state.Players[i];
                ordered.Add(player);
                if (player.Slot != state.LocalSlot) continue;
                localName.text = FactionStyle.Name(player.Slot);
                localBadge.enabled = localSymbol.enabled = true;
                localBadge.color = FactionStyle.Tint(player.Slot);
                localSymbol.sprite = FactionStyle.Symbol(player.Slot);
                objective.text = !player.Connected ? "Mất kết nối" : player.CarriedFlag > 0 ? "Đưa cờ về vùng của bạn" : "Tìm cờ trên sân";
            }

            // Equal authoritative ranks stay equal. Slot orders the rows within that rank.
            ordered.Sort(CompareRank);
            int count = Mathf.Min(ordered.Count, rows.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].Root.SetActive(i < count);
                if (i < count) rows[i].Draw(ordered[i], state.LocalSlot);
            }
            bool showRestart = practice && finished;
            float afterRows = 85 + count * 45;
            boardTitle.text = finished ? "Kết quả cướp cờ" : "Cờ đã trả";
            boardBack.color = finished ? UiKit.DesktopPaper : UiKit.Paper;
            board.anchorMin = board.anchorMax = board.pivot = finished ? Vector2.one * 0.5f : Vector2.one;
            board.anchoredPosition = finished ? Vector2.zero : new Vector2(-22, -20);
            board.localScale = Vector3.one * (finished ? 1.28f : 1);
            board.sizeDelta = new Vector2(500, afterRows + (showRestart ? 79 : 14));
            board.gameObject.SetActive(finished || practice || PlayerGuide.ShowMapDetails);
            restart.Rect.anchoredPosition = new Vector2(16, -afterRows - 7);
            restart.Root.SetActive(showRestart);
        }

        private static int CompareRank(CtfPlayerView a, CtfPlayerView b)
        {
            int rank = a.Rank.CompareTo(b.Rank);
            return rank == 0 ? a.Slot.CompareTo(b.Slot) : rank;
        }

        private sealed class ScoreRow
        {
            public readonly GameObject Root;
            private readonly Image back, badge, symbol, flag;
            private readonly TextMeshProUGUI rank, name, score;

            public ScoreRow(Transform parent, TMP_FontAsset font, int index)
            {
                var row = UiKit.Box("Score row", parent, 9, 84 + index * 45, 482, 41);
                Root = row.gameObject;
                back = UiKit.Fill(row, UiKit.RoundedSmall, UiKit.PaperDeep, 1.4f);
                rank = UiKit.Text(row, font, "", 22, UiKit.Ink, 2, 0, 45, 41, TextAlignmentOptions.Center);
                badge = UiKit.Icon(row, UiKit.Circle, Color.white, 49, 4, 33);
                symbol = UiKit.Icon(row, UiKit.Circle, UiKit.Cream, 55, 10, 21);
                name = UiKit.Text(row, font, "", 21, UiKit.Ink, 89, 0, 299, 41);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                flag = UiKit.Icon(row, UiKit.Flag, UiKit.Clay, 396, 7, 28);
                score = UiKit.Text(row, font, "", 25, UiKit.Ink, 424, 0, 44, 41, TextAlignmentOptions.Center);
                score.fontStyle = FontStyles.Bold;
            }

            public void Draw(CtfPlayerView player, int localSlot)
            {
                rank.SetText("{0}", player.Rank);
                score.SetText("{0}", player.Score);
                name.text = player.Name;
                name.color = player.Connected ? UiKit.Ink : UiKit.InkSoft;
                name.fontStyle = player.Connected ? FontStyles.Bold : FontStyles.Italic;
                back.color = player.Slot == localSlot ? UiKit.Amber : UiKit.PaperDeep;
                badge.color = FactionStyle.Tint(player.Slot);
                symbol.sprite = FactionStyle.Symbol(player.Slot);
                flag.enabled = player.CarriedFlag > 0;
            }
        }
    }
}
