using System.Collections.Generic;
using System.Linq;
using Saban.Combat;
using Saban.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Saban.UI
{
    /// <summary>
    /// DevCombat HUD (step 08): round clock and phase, who is in command, objectives A/B/C, merit per faction,
    /// the selected squads, a Vietnamese event feed, the order answer toast, key help and the round results.
    /// Reads <see cref="LocalCombatSession"/> state and only sends intents back through its public methods.
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        private const int FeedLines = 9;

        [SerializeField] private LocalCombatSession session;
        [SerializeField] private TMP_FontAsset font;

        private RectTransform root, toast, results, plan;
        private TextMeshProUGUI roundLabel, phaseLabel, clock, commandName, visionLabel, toastLabel, planLabel;
        private TextMeshProUGUI resultsTitle, resultsHint;
        private Image phasePill, commandBadge, commandSymbol, toastBack;
        private ObjectiveRow[] objectives;
        private MeritRow[] merits;
        private MeritRow[] resultRows;
        private SquadCard card;
        private TextMeshProUGUI[] feed;
        private TextMeshProUGUI feedEmpty;
        private RectTransform[] markers;
        private TextMeshProUGUI[] markerLetters;
        private Image[] markerBacks;
        private readonly List<string> lines = new List<string>();
        private CombatField seenField;
        private int lastEvent = -1;

        public void Configure(LocalCombatSession session, TMP_FontAsset font)
        {
            this.session = session;
            this.font = font;
        }

        private void Start()
        {
            if (session == null || font == null)
            {
                Debug.LogError("[Saban Combat] CombatHud needs a session and a font.", this);
                enabled = false;
                return;
            }
            Build();
        }

        private void Build()
        {
            root = UiKit.Rect("Combat HUD", transform);
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.gameObject.AddComponent<GraphicRaycaster>();

            BuildMarkers();
            BuildTopBar();
            BuildObjectives();
            BuildMerit();
            BuildSquadCard();
            BuildFeed();
            BuildKeys();
            BuildToast();
            BuildPlanBanner();
            BuildResults();
        }

        // ── layout ────────────────────────────────────────────────────────────────────────────────────

        private void BuildTopBar()
        {
            var bar = Anchored("Thanh trên", 0.5f, 1, 0, -14, 820, 92);
            UiKit.Fill(bar, UiKit.Rounded, UiKit.Ink);
            roundLabel = Bold(bar, "Vòng 1/6", 24, UiKit.Mint, 22, 10, 150, 34);
            var pill = UiKit.Box("Phase", bar, 22, 48, 150, 32);
            phasePill = UiKit.Fill(pill, UiKit.RoundedSmall, UiKit.Amber, 1.6f);
            phaseLabel = Bold(pill, "Chuẩn bị", 19, UiKit.Ink, 0, 0, 150, 32);
            phaseLabel.alignment = TextAlignmentOptions.Center;
            UiKit.Icon(bar, UiKit.Ring, new Color(1, 1, 1, .18f), 190, 6, 80);
            clock = Bold(bar, "01:30", 50, UiKit.Cream, 270, 10, 170, 70);
            clock.alignment = TextAlignmentOptions.Center;
            var divider = UiKit.Box("Divider", bar, 455, 14, 2, 64);
            UiKit.Fill(divider, null, new Color(1, 1, 1, .15f));
            UiKit.Text(bar, font, "Đang chỉ huy", 17, UiKit.Mint, 476, 8, 160, 26);
            commandBadge = UiKit.Icon(bar, UiKit.Circle, UiKit.Mint, 476, 38, 42);
            commandSymbol = UiKit.Icon(bar, UiKit.Circle, UiKit.Cream, 485, 47, 24);
            commandName = Bold(bar, "Phe Đỏ", 26, UiKit.Cream, 526, 36, 150, 44);
            UiKit.Pill(bar, font, "Tab", UiKit.Cream, UiKit.Ink, 690, 14, 52, 28, out _, 17);
            UiKit.Text(bar, font, "đổi phe", 16, UiKit.Mint, 746, 14, 70, 28);
            visionLabel = UiKit.Text(bar, font, "", 15, UiKit.Mint, 690, 50, 126, 32);
            visionLabel.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void BuildObjectives()
        {
            var panel = Anchored("Mục tiêu", 0, 1, 18, -14, 330, 250);
            UiKit.Fill(panel, UiKit.Rounded, UiKit.Paper);
            UiKit.Icon(panel, UiKit.Flag, UiKit.Olive, 16, 12, 34);
            Bold(panel, "Mục tiêu", 24, UiKit.Ink, 56, 10, 160, 38);
            UiKit.Text(panel, font, "chiếm 5 giây · cuối vòng +2", 14, UiKit.InkSoft, 56, 42, 260, 20);
            objectives = new ObjectiveRow[3];
            for (int i = 0; i < objectives.Length; i++)
                objectives[i] = new ObjectiveRow(panel, font, i, 72 + i * 58);
        }

        private void BuildMerit()
        {
            var panel = Anchored("Công trạng", 1, 1, -18, -14, 330, 382);
            UiKit.Fill(panel, UiKit.Rounded, UiKit.Paper);
            UiKit.Icon(panel, UiKit.Shield, UiKit.Olive, 16, 12, 34);
            Bold(panel, "Công trạng", 24, UiKit.Ink, 56, 10, 180, 38);
            UiKit.Text(panel, font, "Phe", 14, UiKit.InkSoft, 56, 50, 120, 20);
            UiKit.Text(panel, font, "Tổ", 14, UiKit.InkSoft, 184, 50, 40, 20, TextAlignmentOptions.Center);
            UiKit.Text(panel, font, "Điểm", 14, UiKit.InkSoft, 238, 50, 76, 20, TextAlignmentOptions.MidlineRight);
            merits = new MeritRow[MatchRules.Mvp.MaxPlayers];
            for (int i = 0; i < merits.Length; i++)
                merits[i] = new MeritRow(panel, font, 74 + i * 50, false);
        }

        private void BuildSquadCard()
        {
            var panel = Anchored("Tổ đang chọn", 0, 0, 18, 96, 420, 250);
            UiKit.Fill(panel, UiKit.Rounded, UiKit.Paper);
            card = new SquadCard(panel, font);
        }

        private void BuildFeed()
        {
            var panel = Anchored("Diễn biến", 1, 0, -18, 96, 440, 330);
            UiKit.Fill(panel, UiKit.Rounded, UiKit.Ink);
            UiKit.Icon(panel, UiKit.Network, UiKit.Amber, 16, 12, 30);
            Bold(panel, "Diễn biến trận", 22, UiKit.Cream, 54, 8, 300, 36);
            feed = new TextMeshProUGUI[FeedLines];
            for (int i = 0; i < feed.Length; i++)
            {
                feed[i] = UiKit.Text(panel, font, "", 16, UiKit.Cream, 18, 50 + i * 30, 406, 28);
                feed[i].textWrappingMode = TextWrappingModes.NoWrap;
            }
            feedEmpty = UiKit.Text(panel, font, "Chưa có giao tranh. Chọn tổ bằng chuột trái, chuột phải để hành quân.",
                16, UiKit.Mint, 18, 52, 406, 60);
        }

        private void BuildKeys()
        {
            var panel = Anchored("Phím", 0.5f, 0, 0, 14, 1300, 66);
            UiKit.Fill(panel, UiKit.Rounded, UiKit.Ink);
            float x = 18;
            x = Key(panel, "Chuột trái", "chọn tổ", x);
            x = Key(panel, "Chuột phải", "đi / đánh", x);
            x = Key(panel, "Q", "chọn hết", x);
            x = Key(panel, "H", "giữ", x);
            x = Key(panel, "R", "rút", x);
            x = Key(panel, "Space", "vào trận", x);
            x = Key(panel, "N", "vòng sau", x);
            x = Key(panel, "V", "lộ bản đồ", x);
            x = Key(panel, "WASD · cuộn", "camera", x);
            panel.sizeDelta = new Vector2(x + 4, 66);
        }

        private float Key(Transform parent, string key, string action, float x)
        {
            float keyWidth = Mathf.Max(36, key.Length * 9.5f + 16);
            UiKit.Pill(parent, font, key, UiKit.Cream, UiKit.Ink, x, 17, keyWidth, 32, out _, 16);
            var label = UiKit.Text(parent, font, action, 16, UiKit.Mint, x + keyWidth + 6, 17, 200, 32);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float labelWidth = label.GetPreferredValues(action).x + 2;
            label.rectTransform.sizeDelta = new Vector2(labelWidth, 32);
            return x + keyWidth + 6 + labelWidth + 14;
        }

        private void BuildToast()
        {
            toast = Anchored("Lệnh", 0.5f, 1, 0, -120, 460, 50);
            toastBack = UiKit.Fill(toast, UiKit.RoundedSmall, UiKit.Olive, 1.4f);
            toastLabel = Bold(toast, "", 20, UiKit.Cream, 12, 0, 436, 50);
            toastLabel.alignment = TextAlignmentOptions.Center;
            toast.gameObject.SetActive(false);
        }

        private void BuildPlanBanner()
        {
            plan = Anchored("Chuẩn bị", 0.5f, 1, 0, -186, 640, 46);
            UiKit.Fill(plan, UiKit.RoundedSmall, new Color(1, .98f, .9f, .94f), 1.4f);
            planLabel = Bold(plan, "", 19, UiKit.Ink, 14, 0, 612, 46);
            planLabel.alignment = TextAlignmentOptions.Center;
        }

        private void BuildResults()
        {
            results = Anchored("Kết quả vòng", 0.5f, 0.5f, 0, 0, 520, 470);
            results.pivot = new Vector2(.5f, .5f);
            UiKit.Fill(results, UiKit.Rounded, UiKit.Cream);
            UiKit.Icon(results, UiKit.Flower, UiKit.Amber, 20, 14, 58);
            UiKit.Icon(results, UiKit.Flag, UiKit.Ink, 33, 26, 32);
            resultsTitle = Bold(results, "Kết thúc vòng 1", 30, UiKit.Ink, 92, 18, 400, 48);
            UiKit.Text(results, font, "Công trạng sau khi chốt mục tiêu và tù binh", 16, UiKit.InkSoft, 92, 62, 400, 24);
            resultRows = new MeritRow[MatchRules.Mvp.MaxPlayers];
            for (int i = 0; i < resultRows.Length; i++)
                resultRows[i] = new MeritRow(results, font, 104 + i * 50, true);
            resultsHint = Bold(results, "Nhấn N để sang vòng sau", 20, UiKit.Olive, 20, 410, 480, 40);
            resultsHint.alignment = TextAlignmentOptions.Center;
            results.gameObject.SetActive(false);
        }

        private void BuildMarkers()
        {
            var layer = UiKit.Rect("Nhãn mục tiêu", root);
            UiKit.Stretch(layer);
            markers = new RectTransform[3];
            markerLetters = new TextMeshProUGUI[3];
            markerBacks = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                markers[i] = UiKit.Rect("Mục tiêu " + CombatFieldView.Letter(i), layer);
                markers[i].anchorMin = markers[i].anchorMax = Vector2.zero;
                markers[i].sizeDelta = new Vector2(40, 40);
                markerBacks[i] = UiKit.Fill(markers[i], UiKit.Circle, UiKit.Cream);
                var ring = UiKit.Icon(markers[i], UiKit.Ring, UiKit.Ink, 0, 0, 40);
                ring.rectTransform.anchoredPosition = new Vector2(0, 0);
                markerLetters[i] = Bold(markers[i], CombatFieldView.Letter(i), 22, UiKit.Ink, 0, 0, 40, 40);
                markerLetters[i].alignment = TextAlignmentOptions.Center;
            }
        }

        // ── per frame ─────────────────────────────────────────────────────────────────────────────────

        private void LateUpdate()
        {
            if (root == null || session.Field == null)
                return;
            CombatField field = session.Field;
            if (field != seenField)
            {
                seenField = field;
                lines.Clear();
                lastEvent = -1;
            }

            DrawTopBar(field);
            DrawObjectives(field);
            DrawMerit(field, merits);
            card.Draw(session, field);
            DrawFeed(field);
            DrawToast();
            DrawMarkers(field);

            plan.gameObject.SetActive(session.Phase == CombatPhase.Planning);
            if (session.Phase == CombatPhase.Planning)
                planLabel.text = $"Chuẩn bị — tự vào trận sau {Mathf.CeilToInt(session.Remaining)} giây · Space để bắt đầu ngay";

            bool over = session.Phase == CombatPhase.Results;
            results.gameObject.SetActive(over);
            if (over)
            {
                bool last = session.Round >= MatchRules.Mvp.Rounds;
                resultsTitle.text = last ? "Kết thúc trận" : $"Kết thúc vòng {session.Round}";
                resultsHint.text = last ? "Nhấn N để chơi trận mới" : "Nhấn N để sang vòng sau";
                DrawMerit(field, resultRows);
            }
        }

        private void DrawTopBar(CombatField field)
        {
            roundLabel.text = $"Vòng {Mathf.Max(1, session.Round)}/{MatchRules.Mvp.Rounds}";
            (string phase, Color tint) = session.Phase switch
            {
                CombatPhase.Planning => ("Chuẩn bị", UiKit.Amber),
                CombatPhase.Battle => ("Giao tranh", UiKit.Coral),
                _ => ("Kết quả", UiKit.Mint)
            };
            phaseLabel.text = phase;
            phasePill.color = tint;
            int seconds = Mathf.CeilToInt(session.Remaining);
            clock.text = $"{seconds / 60:00}:{seconds % 60:00}";
            clock.color = session.Phase == CombatPhase.Battle && seconds <= 10 ? UiKit.Coral : UiKit.Cream;
            int slot = session.Controlled.Value;
            commandBadge.color = FactionStyle.Tint(slot);
            commandSymbol.sprite = FactionStyle.Symbol(slot);
            commandName.text = FactionStyle.Name(slot);
            visionLabel.text = session.RevealAll ? "Lộ cả bản đồ" : "Sương mù bật";
            visionLabel.color = session.RevealAll ? UiKit.Amber : UiKit.Mint;
        }

        private void DrawObjectives(CombatField field)
        {
            for (int i = 0; i < objectives.Length; i++)
                objectives[i].Draw(i < field.Objectives.Count ? field.Objectives[i] : null, field.Rules);
        }

        private void DrawMerit(CombatField field, MeritRow[] rows)
        {
            var order = field.Roster.Slots
                .OrderByDescending(s => field.Ledger.MeritMilli.TryGetValue(s, out int m) ? m : 0)
                .ThenBy(s => s.Value).ToList();
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].Root.SetActive(i < order.Count);
                if (i >= order.Count) continue;
                PlayerSlotId slot = order[i];
                int merit = field.Ledger.MeritMilli.TryGetValue(slot, out int m) ? m : 0;
                int squads = field.Squads.Count(q => q.Owner.Equals(slot) && q.IsActive);
                BaseState home = field.BaseOf(slot);
                rows[i].Draw(slot.Value, i + 1, merit, squads, home != null && home.Protected,
                    slot.Equals(session.Controlled));
            }
        }

        private void DrawFeed(CombatField field)
        {
            foreach (CombatEvent e in field.Events)
            {
                if (e.Sequence <= lastEvent) continue;
                lastEvent = e.Sequence;
                string line = Describe(field, e);
                if (line == null) continue;
                lines.Insert(0, $"{FormatTime(e.Time)}  {line}");
                if (lines.Count > FeedLines) lines.RemoveAt(lines.Count - 1);
            }
            feedEmpty.gameObject.SetActive(lines.Count == 0);
            for (int i = 0; i < feed.Length; i++)
            {
                feed[i].text = i < lines.Count ? lines[i] : "";
                feed[i].color = i == 0 ? UiKit.Amber : UiKit.Cream;
                feed[i].alpha = 1 - i * .07f;
            }
        }

        private static string FormatTime(double time)
        {
            int t = Mathf.FloorToInt((float)time);
            return $"{t / 60}:{t % 60:00}";
        }

        private static string SquadName(CombatField field, UnitId? id)
        {
            CombatSquad squad = id.HasValue ? field.Squad(id.Value) : null;
            return squad == null ? "tổ ?" : $"{DraftPanel.KindName(squad.Kind)} {FactionStyle.Name(squad.Owner.Value).Replace("Phe ", "")}";
        }

        /// <summary>One feed line per meaningful event; deployments and launches stay out of the feed.</summary>
        private static string Describe(CombatField field, CombatEvent e)
        {
            string who = e.Player.HasValue ? FactionStyle.Name(e.Player.Value.Value) : "";
            return e.Kind switch
            {
                CombatEventKind.ShellLanded => $"Đạn cối {who} rơi",
                CombatEventKind.Surrendered => $"{SquadName(field, e.Unit)} giơ cờ trắng",
                CombatEventKind.Recovered => $"{SquadName(field, e.Unit)} hồi lại tinh thần",
                CombatEventKind.Rescued => $"{SquadName(field, e.Unit)} được giải cứu",
                CombatEventKind.Captured => $"{who} bắt sống {SquadName(field, e.Unit)}",
                CombatEventKind.Defeated => e.Environment
                    ? $"{SquadName(field, e.Unit)} bị hạ ({e.Cause ?? "môi trường"})"
                    : e.Player.HasValue ? $"{who} hạ {SquadName(field, e.Unit)}" : $"{SquadName(field, e.Unit)} bị hạ",
                CombatEventKind.ObjectiveTaken => $"{who} chiếm mục tiêu {CombatFieldView.Letter(e.Index - 1)}",
                CombatEventKind.ObjectiveHeld => $"{who} giữ {CombatFieldView.Letter(e.Index - 1)} cuối vòng +{e.Amount}",
                CombatEventKind.Raided => $"{who} đột kích căn cứ {FactionStyle.Name(e.Index)} +{e.Amount}",
                CombatEventKind.ShellCancelled => "Đạn cối bị hủy khi hết giờ",
                _ => null
            };
        }

        private void DrawToast()
        {
            (OrderResult result, float at) = session.LastAnswer;
            float age = Time.realtimeSinceStartup - at;
            bool show = age < 1.6f;
            toast.gameObject.SetActive(show);
            if (!show) return;
            bool ok = result == OrderResult.Accepted;
            toastBack.color = ok ? UiKit.Olive : UiKit.Clay;
            toastLabel.text = result switch
            {
                OrderResult.Accepted => "Đã nhận lệnh",
                OrderResult.TooSoon => "Chưa hồi lệnh — chờ 2 giây giữa hai lệnh",
                OrderResult.Unreachable => "Không có đường tới điểm đó",
                OrderResult.NotActive => "Tổ này không nhận lệnh được",
                OrderResult.InvalidTarget => "Mục tiêu không hợp lệ hoặc ngoài tầm nhìn",
                OrderResult.NotOwner => "Không phải tổ của phe bạn",
                OrderResult.Closed => "Chỉ ra lệnh khi đang giao tranh",
                _ => "Không rõ tổ"
            };
            float fade = Mathf.Clamp01((1.6f - age) / .3f);
            toastBack.color = new Color(toastBack.color.r, toastBack.color.g, toastBack.color.b, fade);
            toastLabel.alpha = fade;
        }

        private void DrawMarkers(CombatField field)
        {
            Camera view = Camera.main;
            float scale = root.localScale.x <= 0 ? 1 : root.localScale.x;
            for (int i = 0; i < markers.Length; i++)
            {
                bool ok = view != null && i < field.Objectives.Count;
                Vector3 screen = ok
                    ? view.WorldToScreenPoint(new Vector3(field.Objectives[i].Position.x, 3.2f, field.Objectives[i].Position.y))
                    : Vector3.zero;
                ok &= screen.z > 0;
                markers[i].gameObject.SetActive(ok);
                if (!ok) continue;
                markers[i].anchoredPosition = new Vector2(screen.x, screen.y) / scale;
                ObjectiveState state = field.Objectives[i];
                markerBacks[i].color = state.Owner.HasValue ? FactionStyle.Tint(state.Owner.Value.Value) : UiKit.Cream;
            }
        }

        // ── helpers ───────────────────────────────────────────────────────────────────────────────────

        private RectTransform Anchored(string name, float ax, float ay, float x, float y, float width, float height)
        {
            var rect = UiKit.Rect(name, root);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(ax, ay);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private TextMeshProUGUI Bold(Transform parent, string caption, float size, Color color,
            float x, float y, float width, float height) => Strong(parent, font, caption, size, color, x, y, width, height);

        private static TextMeshProUGUI Strong(Transform parent, TMP_FontAsset font, string caption, float size, Color color,
            float x, float y, float width, float height)
        {
            var label = UiKit.Text(parent, font, caption, size, color, x, y, width, height);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        private static Image Bar(Transform parent, string name, Color back, Color fill, float x, float y, float width, float height)
        {
            var frame = UiKit.Box(name, parent, x, y, width, height);
            UiKit.Fill(frame, UiKit.RoundedSmall, back, 3);
            var inner = UiKit.Box("Fill", frame, 0, 0, width, height);
            inner.anchorMax = new Vector2(0, 1);
            var image = UiKit.Fill(inner, UiKit.RoundedSmall, fill, 3);
            return image;
        }

        private static void SetBar(Image bar, float value, float width)
        {
            var rect = bar.rectTransform;
            rect.sizeDelta = new Vector2(Mathf.Max(0, width * Mathf.Clamp01(value)), rect.sizeDelta.y);
            bar.enabled = value > 0.001f;
        }

        private sealed class ObjectiveRow
        {
            private const float BarWidth = 186;
            private readonly Image badge, bar;
            private readonly TextMeshProUGUI owner, status;

            public ObjectiveRow(RectTransform parent, TMP_FontAsset font, int index, float y)
            {
                var row = UiKit.Box("Mục tiêu " + CombatFieldView.Letter(index), parent, 14, y, 302, 52);
                UiKit.Fill(row, UiKit.RoundedSmall, UiKit.PaperDeep, 1.6f);
                badge = UiKit.Icon(row, UiKit.Circle, UiKit.Cream, 8, 7, 38);
                UiKit.Icon(row, UiKit.Ring, UiKit.Ink, 8, 7, 38);
                var letter = Strong(row, font, CombatFieldView.Letter(index), 20, UiKit.Ink, 8, 7, 38, 38);
                letter.alignment = TextAlignmentOptions.Center;
                owner = Strong(row, font, "Trống", 17, UiKit.Ink, 56, 3, 120, 24);
                status = UiKit.Text(row, font, "", 14, UiKit.InkSoft, 176, 3, 120, 24, TextAlignmentOptions.MidlineRight);
                status.textWrappingMode = TextWrappingModes.NoWrap;
                bar = Bar(row, "Tiến độ", new Color(0, 0, 0, .1f), UiKit.Olive, 56, 31, BarWidth + 54, 12);
            }

            public void Draw(ObjectiveState state, CombatRules rules)
            {
                if (state == null) return;
                bool held = state.Owner.HasValue;
                badge.color = held ? FactionStyle.Tint(state.Owner.Value.Value) : UiKit.Cream;
                owner.text = held ? FactionStyle.Name(state.Owner.Value.Value) : "Trống";
                if (state.Contested)
                {
                    status.text = "Tranh chấp";
                    status.color = UiKit.Clay;
                }
                else if (state.Capturing.HasValue && state.Progress > 0)
                {
                    status.text = $"{FactionStyle.Name(state.Capturing.Value.Value)} chiếm";
                    status.color = UiKit.Olive;
                }
                else
                {
                    status.text = held ? "Đang giữ" : "Chưa ai";
                    status.color = UiKit.InkSoft;
                }
                bar.color = state.Capturing.HasValue ? FactionStyle.Tint(state.Capturing.Value.Value) : UiKit.Olive;
                SetBar(bar, state.Progress / rules.ObjectiveSeconds, BarWidth + 54);
            }
        }

        private sealed class MeritRow
        {
            public readonly GameObject Root;
            private readonly Image back, badge, symbol, raided;
            private readonly TextMeshProUGUI rank, name, squads, merit;

            public MeritRow(RectTransform parent, TMP_FontAsset font, float y, bool wide)
            {
                float width = wide ? 480 : 302;
                var row = UiKit.Box("Hàng", parent, wide ? 20 : 14, y, width, 44);
                Root = row.gameObject;
                back = UiKit.Fill(row, UiKit.RoundedSmall, UiKit.PaperDeep, 1.6f);
                rank = Strong(row, font, "1", 17, UiKit.InkSoft, 6, 0, 22, 44);
                rank.alignment = TextAlignmentOptions.Center;
                badge = UiKit.Icon(row, UiKit.Circle, UiKit.Mint, 30, 6, 32);
                symbol = UiKit.Icon(row, UiKit.Circle, UiKit.Cream, 37, 13, 18);
                name = Strong(row, font, "", 18, UiKit.Ink, 70, 0, wide ? 220 : 98, 44);
                squads = UiKit.Text(row, font, "", 17, UiKit.InkSoft, wide ? 296 : 170, 0, 40, 44, TextAlignmentOptions.Center);
                raided = UiKit.Icon(row, UiKit.Shield, UiKit.Clay, wide ? 344 : 210, 11, 22);
                merit = Strong(row, font, "0", 22, UiKit.Ink, wide ? 370 : 226, 0, wide ? 96 : 68, 44);
                merit.alignment = TextAlignmentOptions.MidlineRight;
            }

            public void Draw(int slot, int place, int meritMilli, int alive, bool protectedBase, bool controlled)
            {
                rank.text = place.ToString();
                badge.color = FactionStyle.Tint(slot);
                symbol.sprite = FactionStyle.Symbol(slot);
                name.text = FactionStyle.Name(slot);
                squads.text = alive.ToString();
                raided.enabled = protectedBase;
                merit.text = (meritMilli / 1000f).ToString(meritMilli % 1000 == 0 ? "0" : "0.0");
                back.color = controlled ? new Color32(255, 236, 170, 255) : UiKit.PaperDeep;
            }
        }

        private sealed class SquadCard
        {
            private const float BarWidth = 220;
            private readonly GameObject single, empty;
            private readonly Image kindBack, kindIcon, health, suppression, faction;
            private readonly TextMeshProUGUI title, subtitle, healthText, suppressionText, status, order, stats, role, many;

            public SquadCard(RectTransform parent, TMP_FontAsset font)
            {
                empty = UiKit.Rect("Trống", parent).gameObject;
                UiKit.Stretch((RectTransform)empty.transform);
                UiKit.Icon(empty.transform, UiKit.Helmet, UiKit.PaperLine, 22, 22, 64);
                Strong(empty.transform, font, "Chưa chọn tổ", 24, UiKit.Ink, 100, 24, 300, 34);
                UiKit.Text(empty.transform, font, "Chuột trái vào tổ của phe đang chỉ huy, giữ Shift để chọn thêm, Q để chọn tất cả.",
                    16, UiKit.InkSoft, 100, 60, 300, 70);
                UiKit.Text(empty.transform, font,
                    "Bộ binh và công binh bắt được tù binh, chiếm mục tiêu. Trinh sát nhìn xa. Cối cần đồng đội nhìn thấy mục tiêu.",
                    15, UiKit.InkSoft, 22, 150, 380, 80);

                single = UiKit.Rect("Tổ", parent).gameObject;
                UiKit.Stretch((RectTransform)single.transform);
                Transform s = single.transform;
                var kind = UiKit.Box("Loại", s, 18, 18, 76, 76);
                kindBack = UiKit.Fill(kind, UiKit.Rounded, UiKit.Mint, 2);
                kindIcon = UiKit.Icon(kind, UiKit.Helmet, UiKit.Ink, 12, 12, 52);
                faction = UiKit.Icon(s, UiKit.Circle, UiKit.Mint, 74, 74, 26);
                title = Strong(s, font, "", 24, UiKit.Ink, 108, 16, 296, 34);
                subtitle = UiKit.Text(s, font, "", 16, UiKit.InkSoft, 108, 48, 296, 22);
                role = UiKit.Text(s, font, "", 15, UiKit.Olive, 108, 70, 296, 22);
                role.fontStyle = FontStyles.Bold;
                UiKit.Text(s, font, "Máu", 15, UiKit.InkSoft, 18, 110, 80, 22);
                health = Bar(s, "Máu", new Color(0, 0, 0, .1f), new Color32(98, 178, 74, 255), 100, 114, BarWidth, 14);
                healthText = UiKit.Text(s, font, "", 15, UiKit.Ink, 330, 106, 76, 28, TextAlignmentOptions.MidlineRight);
                UiKit.Text(s, font, "Áp chế", 15, UiKit.InkSoft, 18, 138, 80, 22);
                suppression = Bar(s, "Áp chế", new Color(0, 0, 0, .1f), UiKit.Coral, 100, 142, BarWidth, 14);
                suppressionText = UiKit.Text(s, font, "", 15, UiKit.Ink, 330, 134, 76, 28, TextAlignmentOptions.MidlineRight);
                status = Strong(s, font, "", 17, UiKit.Ink, 18, 170, 190, 28);
                order = UiKit.Text(s, font, "", 16, UiKit.InkSoft, 210, 170, 196, 28, TextAlignmentOptions.MidlineRight);
                order.textWrappingMode = TextWrappingModes.NoWrap;
                stats = UiKit.Text(s, font, "", 15, UiKit.InkSoft, 18, 198, 388, 24);
                many = UiKit.Text(s, font, "", 15, UiKit.Olive, 18, 224, 388, 22);
                many.fontStyle = FontStyles.Bold;
            }

            public void Draw(LocalCombatSession session, CombatField field)
            {
                IReadOnlyList<CombatSquad> chosen = session.Selected;
                empty.SetActive(chosen.Count == 0);
                single.SetActive(chosen.Count > 0);
                if (chosen.Count == 0) return;
                CombatSquad squad = chosen[0];
                SquadStats st = squad.Stats;
                kindIcon.sprite = DraftPanel.KindIcon(squad.Kind);
                kindBack.color = DraftPanel.KindTint(squad.Kind);
                faction.color = FactionStyle.Tint(squad.Owner.Value);
                title.text = $"{DraftPanel.KindName(squad.Kind)} #{squad.Id.Value}";
                subtitle.text = $"{FactionStyle.Name(squad.Owner.Value)} · {st.Soldiers} lính";
                role.text = squad.Kind switch
                {
                    UnitKind.Infantry => "Giữ tuyến, bắt tù binh, chiếm mục tiêu",
                    UnitKind.Scout => "Nhìn xa 24 m, soi đường cho cối",
                    UnitKind.Engineer => "Bắt tù binh, chiếm mục tiêu, đánh gần",
                    _ => "Bắn vòng cầu, vùng nổ 3 m, cần đồng đội nhìn"
                };
                SetBar(health, squad.HealthFraction, BarWidth);
                healthText.text = $"{squad.Health}/{st.Health}";
                float pressure = squad.Suppression / field.Rules.SurrenderAt;
                SetBar(suppression, pressure, BarWidth);
                suppressionText.text = $"{Mathf.RoundToInt(squad.Suppression)}%";
                (string text, Color color) = squad.Status switch
                {
                    SquadStatus.Surrendered => ("Đã đầu hàng", UiKit.Clay),
                    _ when squad.Suppression >= field.Rules.PinnedAt => ("Bị ghìm — chậm, bắn yếu", UiKit.Clay),
                    _ when squad.Firing.HasValue && field.Time - squad.LastShot < 2 => ("Đang giao tranh", UiKit.Coral),
                    _ => ("Sẵn sàng", UiKit.Olive)
                };
                status.text = text;
                status.color = color;
                order.text = squad.Order switch
                {
                    SquadOrder.Move => squad.Moving ? "Lệnh: hành quân" : "Lệnh: đã tới nơi",
                    SquadOrder.Attack => squad.Target.HasValue ? $"Lệnh: đánh #{squad.Target.Value.Value}" : "Lệnh: tấn công",
                    SquadOrder.Retreat => "Lệnh: rút về căn cứ",
                    _ => "Lệnh: giữ vị trí"
                };
                string reach = st.IsArea ? $"Tầm {st.MinRange:0}–{st.Range:0} m" : $"Tầm {st.Range:0} m";
                stats.text = $"{reach} · Nhìn {st.Sight:0} m · {st.Damage} sát thương/{st.FireInterval:0.#} s · Tốc độ {st.Speed:0.#}";
                many.text = chosen.Count > 1 ? $"+ {chosen.Count - 1} tổ khác đang được chọn" : "";
            }
        }
    }
}
