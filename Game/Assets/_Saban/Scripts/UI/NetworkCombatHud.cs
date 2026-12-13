using System;
using System.Globalization;
using System.Collections.Generic;
using Saban.Combat;
using Saban.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Saban.UI
{
    /// <summary>LAN combat overlay. All displayed squads, objectives and awards come from this player's view.</summary>
    public sealed class NetworkCombatHud : MonoBehaviour
    {
        [SerializeField] private CombatHudSource source;
        [SerializeField] private TMP_FontAsset font;

        private RectTransform root, board, commands, selection, objectives, compactHint, roomActions;
        private RectTransform strikeCard, bridgeCard, repairFill;
        private RectTransform deployment, stances;
        private TextMeshProUGUI reserveTitle, placementHint, placementReply, aim;
        private UiKit.Action[] reserveButtons;
        private int[] reserveIds;
        private Image strikeBack;
        private TextMeshProUGUI strikeHeading, corridor, strikeHint, impactClock, bridgeCondition;
        private TextMeshProUGUI finalDetails;
        private string displayedFinal;
        private TextMeshProUGUI roundDetails;
        private RectTransform tieInfo;
        private MatchPhase soundedPhase;
        private StrikeStage soundedStrike;
        private TextMeshProUGUI phase, round, clock, boardTitle, orderReply, selectionTitle, selectionDetail;
        private Image squadIcon, squadBack;
        private UiKit.Action back;
        private readonly List<CommandHint> commandHints = new List<CommandHint>();
        private readonly ObjectiveChip[] chips = new ObjectiveChip[3];
        private MeritRow[] merits;
        private float nextRead;

        public void Configure(CombatHudSource source, TMP_FontAsset font)
        {
            this.source = source;
            if (this.font != font && root != null)
                foreach (var text in root.GetComponentsInChildren<TextMeshProUGUI>(true)) text.font = font;
            this.font = font;
            nextRead = 0;
        }

        private void OnDisable()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (source == null || !source.Visible)
            {
                if (root != null && root.gameObject.activeSelf) root.gameObject.SetActive(false);
                nextRead = 0;
                return;
            }
            if (root == null) Build();
            if (!root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
                nextRead = 0;
            }
            if (Time.unscaledTime < nextRead) return;
            nextRead = Time.unscaledTime + 0.1f;
            Draw();
        }

        private void Build()
        {
            root = UiKit.Rect("Network combat HUD", transform);
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.gameObject.AddComponent<GraphicRaycaster>();

            var time = Panel("Battle clock", 0, 1, 18, -18, 297, 104, UiKit.DesktopSurface);
            UiKit.Fill(UiKit.Box("Clock rule", time, 8, 14, 2, 76), null, UiKit.DesktopGold);
            phase = Label(time, "", 25, UiKit.Cream, 14, 6, 268, 36);
            clock = Label(time, "", 42, UiKit.Amber, 14, 41, 150, 55);
            round = Label(time, "", 21, UiKit.Mint, 162, 51, 125, 40);
            BuildMapCards();

            objectives = Panel("Mục tiêu", 0.5f, 1, 0, -18, 805, 96, UiKit.Paper);
            for (int i = 0; i < chips.Length; i++)
                chips[i] = new ObjectiveChip(objectives, font, i);

            board = Panel("Công trạng", 1, 1, -18, -18, 277, 340, UiKit.Paper);
            UiKit.Icon(board, UiKit.Shield, UiKit.Olive, 14, 10, 38);
            boardTitle = Label(board, "Công trạng", 26, UiKit.Ink, 60, 8, 205, 44);
            merits = new MeritRow[MatchRules.Mvp.MaxPlayers];
            for (int i = 0; i < merits.Length; i++) merits[i] = new MeritRow(board, font, i + 1);

            selection = Panel("Tổ đang chọn", 0, 0, 18, 146, 527, 178, UiKit.Paper);
            var iconPlate = UiKit.Box("Binh chủng", selection, 13, 14, 64, 64);
            squadBack = UiKit.Fill(iconPlate, UiKit.RoundedSmall, UiKit.PaperDeep);
            squadIcon = UiKit.Icon(iconPlate, UiKit.Helmet, UiKit.Ink, 9, 9, 46);
            selectionTitle = Label(selection, "", 24, UiKit.Ink, 92, 9, 366, 35);
            selectionDetail = UiKit.Text(selection, font, "", 20, UiKit.InkSoft, 92, 43, 420, 36);
            orderReply = UiKit.Text(selection, font, "", 20, UiKit.Olive, 16, 78, 500, 34);
            aim = UiKit.Text(selection, font, "", 20, UiKit.Ink, 16, 111, 500, 45);
            stances = UiKit.Box("Tư thế", selection, 13, 160, 501, 45);
            UiKit.MakeButton(stances, font, "H · Giữ", UiKit.ButtonStyle.Quiet, 0, 0, 129, 42,
                () => source.HoldSelection(), 20);
            UiKit.MakeButton(stances, font, "M · Phục kích", UiKit.ButtonStyle.Quiet, 140, 0, 190, 42,
                () => source.AmbushSelection(), 20);
            UiKit.MakeButton(stances, font, "R · Rút", UiKit.ButtonStyle.Quiet, 341, 0, 154, 42,
                () => source.RetreatSelection(), 20);
            BuildDeployment();
            var finalPanel = Panel("Kết quả trận", .5f, .5f, 0, -220, 800, 240, UiKit.DesktopPaper);
            UiKit.Fill(UiKit.Box("Result accent", finalPanel, 24, 19, 44, 2), null, UiKit.DesktopGold);
            Label(finalPanel, "Xếp hạng chung cuộc", 25, UiKit.Ink, 24, 26, 750, 38);
            finalDetails = UiKit.Text(finalPanel, font, "", 24, UiKit.Ink, 24, 55, 752, 179);
            finalDetails.name = "Final placements";
            finalDetails.lineSpacing = -5;
            finalDetails.textWrappingMode = TextWrappingModes.Normal;
            var report = Panel("Giải thích điểm", 0, .5f, 24, 0, 470, 456, UiKit.Paper);
            roundDetails = UiKit.Text(report, font, "", 22, UiKit.Ink, 24, 20, 422, 416);
            tieInfo = Panel("Phân xử hòa", 0, 1, 24, -202, 430, 286, UiKit.Paper);
            UiKit.Text(tieInfo, font, "Khi bằng điểm\n\n1. Chiếm mục tiêu nhiều hơn.\n2. Biên chế tổn thất thấp hơn.\n3. Vẫn bằng nhau: đồng hạng.\n\nVề phòng chờ để chơi trận mới.", 23, UiKit.Ink, 24, 20, 382, 248);

            commands = Panel("Phím điều khiển", 0, 0, 18, 18, 1160, 65, UiKit.Ink);
            Key("WASD", "Di camera");
            Key("Cuộn", "Thu/phóng");
            Key("Trái", "Chọn / kéo khung");
            Key("Phải", "Đi/đánh");
            Key("Q", "Chọn hết");
            Key("F", "Nhìn tổ");
            Key("Ctrl + 1–6", "Lưu nhóm");
            Key("1–6", "Chọn nhóm");
            Key("Shift + phải", "Xếp lệnh");
            Key("G + phải", "Hộ tống quân mình");
            moreCommands = UiKit.MakeButton(commands, font, "Phím nâng cao", UiKit.ButtonStyle.Quiet,
                949, 8, 197, 38, ToggleAdvancedCommands, 20);

            compactHint = Panel("Điều khiển cơ bản", .5f, 0, 0, 18, 568, 38, new Color(.08f, .12f, .11f, .86f));
            compactHint.pivot = new Vector2(.5f, 0);
            compactHint.GetComponent<Image>().raycastTarget = false;
            UiKit.Text(compactHint, font, "Trái: chọn tổ    ·    Phải: di chuyển / tương tác",
                20, UiKit.Cream, 16, 1, 536, 36, TextAlignmentOptions.Center);
            var actions = roomActions = UiKit.Rect("Room actions", root);
            actions.anchorMin = actions.anchorMax = actions.pivot = new Vector2(1, 0);
            actions.sizeDelta = new Vector2(378, 60);
            actions.anchoredPosition = new Vector2(-18, 22);
            back = UiKit.MakeButton(actions, font, "Về phòng chờ", UiKit.ButtonStyle.Secondary,
                0, 0, 219, 57, () => source.ReturnToLobby(), 23);
            UiKit.MakeButton(actions, font, "Rời phòng", UiKit.ButtonStyle.Quiet,
                230, 0, 148, 57, () => source.Leave(), 22);
            LayoutCommandHints();
        }

        private void BuildDeployment()
        {
            deployment = Panel("Quân chờ đặt", 0, 0, 18, 18, 566, 315, UiKit.Paper);
            UiKit.Icon(deployment, UiKit.Helmet, UiKit.Olive, 14, 8, 39);
            reserveTitle = Label(deployment, "", 24, UiKit.Ink, 62, 7, 489, 44);
            placementHint = UiKit.Text(deployment, font, "", 20, UiKit.Ink, 17, 51, 530, 41);
            placementReply = UiKit.Text(deployment, font, "", 20, UiKit.InkSoft, 17, 0, 533, 54);
            reserveButtons = new UiKit.Action[MatchRules.Mvp.MaxSquads];
            reserveIds = new int[reserveButtons.Length];
            for (int i = 0; i < reserveButtons.Length; i++)
            {
                int index = i;
                reserveButtons[i] = UiKit.MakeButton(deployment, font, "Tổ dự bị " + (i + 1), UiKit.ButtonStyle.Quiet,
                    15 + i % 2 * 270, 98 + i / 2 * 57, 258, 46, () => source.SelectReserve(reserveIds[index]), 21);
            }
        }

        private void DrawDeployment()
        {
            var pending = source.Reserves;
            int count = Mathf.Min(pending?.Count ?? 0, reserveButtons.Length);
            reserveTitle.text = count == 0 ? "Đã bố trí hết quân" : $"Quân chờ đặt · {count}";
            bool selected = false;
            for (int i = 0; i < reserveButtons.Length; i++)
            {
                var button = reserveButtons[i];
                button.Root.SetActive(i < count);
                if (i >= count) continue;
                CombatReserve reserve = pending[i];
                reserveIds[i] = reserve.Id;
                bool chosen = reserve.Id == source.SelectedReserve;
                selected |= chosen;
                button.Label.text = $"{DraftPanel.KindName(reserve.Kind)} #{reserve.Id}";
                var colors = button.Button.colors;
                Color normal = chosen ? UiKit.Amber : UiKit.PaperDeep;
                if (colors.normalColor == normal) continue;
                colors.normalColor = normal;
                colors.highlightedColor = colors.selectedColor = Color.Lerp(normal, Color.white, .14f);
                colors.pressedColor = Color.Lerp(normal, Color.black, .2f);
                button.Button.colors = colors;
            }
            string hint = source.AimHint;
            placementHint.text = !string.IsNullOrEmpty(hint) ? hint : count == 0 ? "Quân đã ở trên sa bàn."
                : selected ? "Nhấp chuột phải vào chỗ trống trong căn cứ." : "Chọn một tổ để đặt ở căn cứ của bạn.";
            var reply = source.LastReply;
            string reason = ReplyText(reply);
            placementReply.text = count > 0 && reason.Length > 0
                ? reason + "\nHết giờ, quân tự đặt nếu còn chỗ trống."
                : count > 0 ? "Hết giờ, quân tự đặt nếu còn chỗ trống." : reason;
            placementReply.color = reply.HasValue && reply != OrderResult.Accepted ? UiKit.Clay : UiKit.InkSoft;
            float footerY = 98 + ((count + 1) / 2) * 57;
            placementReply.rectTransform.anchoredPosition = new Vector2(17, -footerY);
            deployment.sizeDelta = new Vector2(566, count == 0 && reason.Length == 0 ? 100 : footerY + 65);
        }

        private void BuildMapCards()
        {
            strikeCard = Panel("Báo oanh kích", 0, 1, 18, -133, 320, 126, UiKit.Ink);
            strikeBack = strikeCard.GetComponent<Image>();
            strikeHeading = Label(strikeCard, "", 20, UiKit.Mint, 15, 7, 220, 32);
            impactClock = UiKit.Pill(strikeCard, font, "", UiKit.Amber, UiKit.Ink, 239, 9, 66, 33, out _, 21);
            corridor = Label(strikeCard, "", 30, UiKit.Cream, 15, 40, 291, 44);
            strikeHint = UiKit.Text(strikeCard, font, "", 20, UiKit.Cream, 15, 84, 293, 33);

            bridgeCard = Panel("Cầu công binh", 0, 1, 18, -269, 320, 88, UiKit.Paper);
            UiKit.Icon(bridgeCard, UiKit.Shovel, UiKit.Olive, 10, 12, 40);
            Label(bridgeCard, "Cầu công binh", 21, UiKit.Ink, 58, 3, 247, 35);
            bridgeCondition = UiKit.Text(bridgeCard, font, "", 20, UiKit.InkSoft, 58, 35, 247, 35);
            var track = UiKit.Box("Tiến độ sửa cầu", bridgeCard, 16, 72, 288, 6);
            UiKit.Fill(track, UiKit.RoundedSmall, UiKit.PaperLine);
            repairFill = UiKit.Box("Đã sửa", track, 0, 0, 0, 6);
            UiKit.Fill(repairFill, UiKit.RoundedSmall, UiKit.Olive);
        }

        private void DrawMap(MapStatus map, bool results)
        {
            bool forecast = map.Stage == StrikeStage.Forecast;
            bool warning = map.Stage == StrikeStage.Warning;
            bool announce = !results && (warning || (forecast && PlayerGuide.ShowMapDetails));
            strikeCard.gameObject.SetActive(announce);
            if (announce)
            {
                strikeBack.color = warning ? UiKit.Clay : UiKit.Ink;
                strikeHeading.text = warning ? "Oanh kích sắp tới" : "Dự báo oanh kích";
                strikeHeading.color = warning ? UiKit.Cream : UiKit.Mint;
                corridor.text = $"Hành lang {map.Corridor}";
                strikeHint.text = warning ? "Đưa quân vào hầm trú!" : "Xem vùng đã đánh dấu.";
                impactClock.transform.parent.gameObject.SetActive(warning);
                if (warning) impactClock.text = $"{Mathf.CeilToInt(Mathf.Max(0, map.ImpactIn))} s";
            }
            bool showBridge = !results && PlayerGuide.ShowMapDetails && map.Stage != StrikeStage.None;
            bridgeCard.gameObject.SetActive(showBridge);
            if (!showBridge) return;
            bridgeCard.anchoredPosition = new Vector2(18, announce ? -269 : -133);
            bool repairing = !map.BridgeOpen && FactionStyle.IsValid(map.RepairSlot);
            float fraction = map.BridgeOpen ? 1 : repairing ? Mathf.Clamp01(map.RepairFraction) : 0;
            bridgeCondition.text = map.BridgeOpen ? "Đã thông cầu" : repairing
                ? $"{FactionStyle.Name(map.RepairSlot)} sửa · {Mathf.FloorToInt(fraction * 100)}%"
                : "Cần công binh sửa";
            repairFill.sizeDelta = new Vector2(288 * fraction, 6);
        }

        private RectTransform Panel(string name, float ax, float ay, float x, float y, float w, float h, Color color)
        {
            var rect = UiKit.Rect(name, root);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(ax, ay);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            UiKit.Fill(rect, UiKit.Rounded, color).raycastTarget = true;
            return rect;
        }

        private TextMeshProUGUI Label(Transform parent, string caption, int size, Color color, float x, float y,
            float w, float h)
        {
            var label = UiKit.Text(parent, font, caption, size, color, x, y, w, h);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        private struct CommandHint
        {
            public TextMeshProUGUI Key;
            public TextMeshProUGUI Caption;
            public RectTransform Pill;
        }

        private float measuredCommandFontSize = -1, measuredExtraFontSize = -1;
        private UiKit.Action moreCommands;
        private bool showAdvancedCommands;

        private void Key(string key, string action)
        {
            var label = UiKit.Pill(commands, font, key, UiKit.Cream, UiKit.Ink, 0, 0, 100, 38, out var pill, 20);
            var caption = UiKit.Text(commands, font, action, 20, UiKit.Cream, 0, 0, 200, 38);
            label.textWrappingMode = caption.textWrappingMode = TextWrappingModes.NoWrap;
            commandHints.Add(new CommandHint { Key = label, Caption = caption, Pill = pill.rectTransform });
        }

        private void ToggleAdvancedCommands()
        {
            showAdvancedCommands = !showAdvancedCommands;
            moreCommands.Label.text = showAdvancedCommands ? "Ẩn phím phụ" : "Phím nâng cao";
            measuredCommandFontSize = -1;
            LayoutCommandHints();
        }

        internal void LayoutCommandHints()
        {
            if (commandHints.Count == 0) return;
            float fontSize = commandHints[0].Caption.fontSize;
            float extraFontSize = commandHints[commandHints.Count - 1].Caption.fontSize;
            if (Mathf.Approximately(fontSize, measuredCommandFontSize) &&
                Mathf.Approximately(extraFontSize, measuredExtraFontSize)) return;
            measuredCommandFontSize = fontSize;
            measuredExtraFontSize = extraFontSize;
            const float pad = 14, height = 34, rowStride = 41;
            float right = commands.rect.width - pad;
            float x = pad, y = 10, basicHeight = 54;
            for (int i = 0; i < commandHints.Count; i++)
            {
                var hint = commandHints[i];
                bool advanced = i >= 4;
                if (i == 4) { basicHeight = y + height + 10; x = pad; y += rowStride; }
                float keyWidth = Mathf.Max(36, Mathf.Ceil(hint.Key.GetPreferredValues(hint.Key.text).x) + 20);
                float captionWidth = Mathf.Ceil(hint.Caption.GetPreferredValues(hint.Caption.text).x) + 4;
                float pairWidth = keyWidth + 8 + captionWidth;
                float available = !advanced && y == 10 ? right - 215 : right;
                if (x > pad && x + pairWidth > available) { x = pad; y += rowStride; }
                hint.Pill.anchoredPosition = new Vector2(x, -y);
                hint.Pill.sizeDelta = new Vector2(keyWidth, height);
                hint.Key.rectTransform.sizeDelta = new Vector2(keyWidth - 12, height);
                hint.Caption.rectTransform.anchoredPosition = new Vector2(x + keyWidth + 8, -y);
                hint.Caption.rectTransform.sizeDelta = new Vector2(captionWidth, height);
                hint.Pill.gameObject.SetActive(!advanced || showAdvancedCommands);
                hint.Caption.gameObject.SetActive(!advanced || showAdvancedCommands);
                x += pairWidth + 16;
            }
            float commandHeight = showAdvancedCommands ? y + height + 10 : basicHeight;
            commands.sizeDelta = new Vector2(commands.sizeDelta.x, commandHeight);
            selection.anchoredPosition = new Vector2(18, commands.anchoredPosition.y + commandHeight + 16);
        }

        private void Draw()
        {
            var current = source.Phase;
            tieInfo.gameObject.SetActive(current == MatchPhase.FinalResults);
            if (current != soundedPhase || source.MapStatus.Stage != soundedStrike)
            {
                FindAnyObjectByType<PlayerGuide>()?.PlayCue();
                soundedPhase = current; soundedStrike = source.MapStatus.Stage;
            }
            bool roundResults = current == MatchPhase.RoundResults;
            roundDetails.transform.parent.gameObject.SetActive(roundResults);
            if (roundResults)
            {
                var f = source.RoundFeedback;
                string Points(int i) => f.Count > i ? (f[i] / 1000m).ToString("0.###", CultureInfo.CurrentCulture) : "—";
                roundDetails.text = "Điểm vòng này của bạn\n\n" +
                    $"Giữ mục tiêu: +{Points(0)}\nĐột kích: +{Points(1)}\nHạ / bắt: +{Points(2)} / tối đa 6\n\n" +
                    $"Mất do đối thủ: {(f.Count > 3 ? f[3].ToString() : "—")} tổ\nMất do môi trường: {(f.Count > 4 ? f[4].ToString() : "—")} tổ\n\n" +
                    "Bom không trao điểm hạ cho đối thủ.\nĐiểm đang chốt trong 2 giây đầu.";
            }
            finalDetails.transform.parent.gameObject.SetActive(current == MatchPhase.FinalResults);
            if (current == MatchPhase.FinalResults && displayedFinal != source.FinalResult)
            {
                displayedFinal = source.FinalResult;
                var rows = new System.Collections.Generic.List<(int rank, int slot, string detail)>();
                foreach (string entry in (displayedFinal ?? "").Split(';'))
                {
                    string[] fields = entry.Split(',');
                    if (fields.Length != 5 || !int.TryParse(fields[0], out int slot) ||
                        !FactionStyle.IsValid(slot) || !int.TryParse(fields[1], out int rank))
                        continue;
                    rows.Add((rank, slot, $"Hạng {rank} · {FactionStyle.Name(slot)} · Chiếm {fields[3]} · Tổn thất {fields[4]}"));
                }
                rows.Sort((a, b) => a.rank != b.rank ? a.rank.CompareTo(b.rank) : a.slot.CompareTo(b.slot));
                finalDetails.text = string.Join("\n", rows.ConvertAll(row => row.detail));
            }
            bool results = current == MatchPhase.RoundResults || current == MatchPhase.FinalResults;
            phase.text = current switch
            {
                MatchPhase.Briefing => "Phổ biến",
                MatchPhase.Planning => "Bày trận",
                MatchPhase.Battle => "Chiến đấu",
                MatchPhase.RoundResults => "Kết quả vòng",
                MatchPhase.FinalResults => "Tổng kết",
                _ => ""
            };
            round.text = $"Vòng {source.Round}/{MatchRules.Mvp.Rounds}";
            int remaining = (int)Math.Ceiling(Math.Max(0, source.Remaining));
            clock.text = current == MatchPhase.FinalResults ? "—" : $"{remaining / 60:00}:{remaining % 60:00}";
            clock.color = remaining <= 10 && !results ? UiKit.Coral : UiKit.Amber;
            back.Root.SetActive(source.CanReturn);
            bool showOrders = current == MatchPhase.Battle;
            bool detailed = PlayerGuide.ShowMapDetails;
            commands.gameObject.SetActive(showOrders && detailed);
            compactHint.gameObject.SetActive(showOrders && !detailed);
            roomActions.gameObject.SetActive(results || detailed);
            board.gameObject.SetActive(results || detailed);
            selection.gameObject.SetActive(showOrders && (detailed || source.Selected?.Count > 0));
            deployment.gameObject.SetActive(current == MatchPhase.Planning);
            if (current == MatchPhase.Planning) DrawDeployment();
            DrawMap(source.MapStatus, results);

            var targets = source.Objectives;
            objectives.gameObject.SetActive((results || detailed) && targets != null && targets.Count > 0);
            for (int i = 0; i < chips.Length; i++)
            {
                ObjectiveState target = targets != null && i < targets.Count ? targets[i] : null;
                chips[i].Draw(target);
            }
            board.anchorMin = board.anchorMax = board.pivot = results ? Vector2.one * 0.5f : Vector2.one;
            board.anchoredPosition = current == MatchPhase.FinalResults ? new Vector2(0, 110) : results ? Vector2.zero : new Vector2(-18, -18);
            board.localScale = Vector3.one * (results ? 1.35f : 1);
            boardTitle.text = "Công trạng";
            int count = 0;
            var scores = source.MeritMilli;
            for (int i = 0; i < merits.Length; i++)
            {
                int slot = i + 1;
                if (scores != null && scores.TryGetValue(slot, out int amount))
                    merits[i].Show(count++, amount, slot == source.LocalSlot);
                else merits[i].Hide();
            }
            board.sizeDelta = new Vector2(277, 62 + count * 43);
            if (current == MatchPhase.FinalResults)
            {
                // Stack from the rendered (scaled) merit height, not two unrelated fixed centres.
                // Keep a 24-unit card gap; the centred ranking remains clear of room actions.
                var finalPanel = (RectTransform)finalDetails.transform.parent;
                float boardBottom = board.anchoredPosition.y - board.sizeDelta.y * board.localScale.y * .5f;
                finalPanel.anchoredPosition = new Vector2(0, boardBottom - 24 - finalPanel.sizeDelta.y * .5f);
            }
            if (showOrders)
            {
                if (detailed) LayoutCommandHints();
                DrawSelection();
            }
        }

        private void DrawSelection()
        {
            var selected = source.Selected;
            var first = selected != null && selected.Count > 0 ? selected[0] : null;
            squadIcon.sprite = first == null ? UiKit.Helmet : DraftPanel.KindIcon(first.Kind);
            squadBack.color = first == null ? UiKit.PaperDeep : DraftPanel.KindTint(first.Kind);
            selectionTitle.text = first == null ? "Chưa chọn tổ" : selected.Count == 1
                ? $"{DraftPanel.KindName(first.Kind)} #{first.Id.Value}" : $"Đang chọn {selected.Count} tổ";
            if (first == null) selectionDetail.text = "Nhấp chuột trái vào quân của bạn.";
            else if (selected.Count == 1)
                selectionDetail.text = $"Máu {first.Health}/{first.Stats.Health}  ·  {OrderName(first)}";
            else selectionDetail.text = FactionStyle.Name(source.LocalSlot) + " · Phải đi/đánh, G + phải hộ tống";

            OrderResult? reply = source.LastReply;
            orderReply.color = reply.HasValue && reply != OrderResult.Accepted ? UiKit.Clay : UiKit.Olive;
            orderReply.text = ReplyText(reply);
            string hint = source.AimHint;
            bool hasHint = !string.IsNullOrEmpty(hint);
            aim.text = hint ?? "";
            aim.gameObject.SetActive(hasHint);
            stances.gameObject.SetActive(first != null && PlayerGuide.ShowMapDetails);
            float buttonY = hasHint ? 160 : 116;
            stances.anchoredPosition = new Vector2(13, -buttonY);
            selection.sizeDelta = new Vector2(527, buttonY + (stances.gameObject.activeSelf ? 58 : 10));
        }

        private static string ReplyText(OrderResult? reply) => reply switch
            {
                OrderResult.Accepted => "Đã nhận lệnh",
                OrderResult.NotOwner => "Chỉ điều khiển được quân của bạn",
                OrderResult.UnknownSquad => "Không tìm thấy tổ quân",
                OrderResult.NotActive => "Tổ này đang ngừng chiến đấu",
                OrderResult.TooSoon => "Chờ hồi lệnh trước khi đổi lệnh",
                OrderResult.Unreachable => "Không có đường đến điểm này",
                OrderResult.InvalidTarget => "Mục tiêu không hợp lệ",
                OrderResult.Closed => "Chưa thể ra lệnh trong pha này",
                OrderResult.QueueFull => "Hàng lệnh của tổ đã đầy",
                OrderResult.InvalidPlacement => "Hãy đặt vào chỗ trống trong căn cứ của bạn",
                OrderResult.HiddenTarget => "Mục tiêu nằm ngoài tầm nhìn",
                null => "",
                _ => "Lệnh bị từ chối"
            };

        private static string OrderName(CombatSquad squad) => squad.Status switch
        {
            SquadStatus.Surrendered => "Đầu hàng",
            SquadStatus.Captured => "Bị bắt",
            SquadStatus.Defeated => "Bị hạ",
            _ => squad.Order switch
            {
                SquadOrder.Move => "Di chuyển",
                SquadOrder.Attack => "Tấn công",
                SquadOrder.Retreat => "Rút lui",
                SquadOrder.Ambush => "Phục kích",
                SquadOrder.Escort => "Hộ tống",
                _ => "Giữ vị trí"
            }
        };

        private sealed class ObjectiveChip
        {
            private readonly RectTransform root;
            private readonly Image badge;
            private readonly TextMeshProUGUI letter, owner, status;

            public ObjectiveChip(Transform parent, TMP_FontAsset font, int index)
            {
                root = UiKit.Box("Điểm kiểm soát", parent, 10 + index * 262, 9, 255, 78);
                UiKit.Fill(root, UiKit.RoundedSmall, UiKit.PaperDeep);
                var mark = UiKit.Box("Ký hiệu", root, 8, 13, 50, 50);
                badge = UiKit.Fill(mark, UiKit.Circle, UiKit.Ink);
                letter = UiKit.Text(mark, font, "", 26, UiKit.Cream, 0, 0, 50, 50, TextAlignmentOptions.Center);
                letter.fontStyle = FontStyles.Bold;
                owner = UiKit.Text(root, font, "", 22, UiKit.Ink, 67, 5, 180, 33);
                owner.fontStyle = FontStyles.Bold;
                status = UiKit.Text(root, font, "", 20, UiKit.InkSoft, 67, 39, 183, 32);
            }

            public void Draw(ObjectiveState state)
            {
                root.gameObject.SetActive(state != null);
                if (state == null) return;
                letter.text = CombatFieldView.Letter(state.Index - 1);
                owner.text = state.Owner.HasValue ? FactionStyle.Name(state.Owner.Value.Value) : "Trung lập";
                badge.color = state.Owner.HasValue ? FactionStyle.Tint(state.Owner.Value.Value) : UiKit.Ink;
                status.color = state.Contested ? UiKit.Clay : UiKit.InkSoft;
                if (state.Contested) status.text = "Tranh chấp";
                else if (state.Capturing.HasValue && state.Progress > 0)
                    status.text = $"{FactionStyle.Name(state.Capturing.Value.Value)} · {state.Progress:0.0} s";
                else status.text = state.Owner.HasValue ? "Đang giữ" : "Chưa chiếm";
            }
        }

        private sealed class MeritRow
        {
            private readonly RectTransform row;
            private readonly Image background;
            private readonly TextMeshProUGUI amount;
            private int shown = int.MinValue;

            public MeritRow(Transform parent, TMP_FontAsset font, int slot)
            {
                row = UiKit.Box("Phe " + slot, parent, 10, 0, 257, 39);
                background = UiKit.Fill(row, UiKit.RoundedSmall, UiKit.PaperDeep);
                UiKit.Icon(row, UiKit.Circle, FactionStyle.Tint(slot), 6, 3, 33);
                UiKit.Icon(row, FactionStyle.Symbol(slot), UiKit.Cream, 13, 10, 19);
                UiKit.Text(row, font, FactionStyle.Name(slot), 21, UiKit.Ink, 47, 0, 110, 39);
                amount = UiKit.Text(row, font, "", 23, UiKit.Ink, 149, 0, 99, 39, TextAlignmentOptions.MidlineRight);
                amount.fontStyle = FontStyles.Bold;
            }

            public void Show(int index, int milli, bool local)
            {
                row.gameObject.SetActive(true);
                row.anchoredPosition = new Vector2(10, -(53 + index * 43));
                background.color = local ? UiKit.Amber : UiKit.PaperDeep;
                if (shown == milli) return;
                shown = milli;
                amount.text = (milli / 1000m).ToString("0.###", CultureInfo.CurrentCulture);
            }

            public void Hide() => row.gameObject.SetActive(false);
        }
    }
}
