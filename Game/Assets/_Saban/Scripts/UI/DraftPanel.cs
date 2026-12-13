using System;
using System.Collections.Generic;
using System.Linq;
using Saban.Core;
using Saban.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Saban.UI
{
    /// <summary>
    /// Draft screen (step 07): snake turn track, own tickets and army, the shared stock with prices, a preview of the
    /// pick and the buy/pass buttons. Reads <see cref="DraftSource"/> and <see cref="LanSessionSource"/>; the server
    /// decides every purchase. Big type and pictures, few words (D022).
    /// </summary>
    public sealed class DraftPanel : MonoBehaviour
    {
        private const float StageWidth = 1600, StageHeight = 900;
        private static readonly Color Night = new Color32(22, 67, 64, 240);
        private static readonly UnitKind[] Kinds = { UnitKind.Infantry, UnitKind.Scout, UnitKind.Engineer, UnitKind.Mortar };

        [SerializeField] private DraftSource source;
        [SerializeField] private LanSessionSource session;
        [SerializeField] private TMP_FontAsset font;

        private GameObject root;
        private TextMeshProUGUI roundText, clockText, turnBanner, ticketCount, awardText, squadText, manpowerText;
        private TextMeshProUGUI previewText, reasonText;
        private Image squadBar, manpowerBar;
        private readonly TextMeshProUGUI[] rosterNames = new TextMeshProUGUI[MatchRules.Mvp.MaxPlayers];
        private RectTransform ticketRow, armyList;
        private UiKit.Action buy, pass;
        private readonly List<TurnChip> track = new List<TurnChip>();
        private readonly Dictionary<UnitKind, StockCard> cards = new Dictionary<UnitKind, StockCard>();
        private readonly List<GameObject> armyRows = new List<GameObject>();
        private UnitKind? selected;
        private int shownSecond = -1;
        private float replyUntil;

        public void Configure(DraftSource draft, LanSessionSource lan, TMP_FontAsset typeface)
        {
            source = draft;
            session = lan;
            font = typeface;
        }

        public static string KindName(UnitKind kind) => kind switch
        {
            UnitKind.Infantry => "Bộ binh",
            UnitKind.Scout => "Trinh sát",
            UnitKind.Engineer => "Công binh",
            _ => "Cối"
        };

        public static Sprite KindIcon(UnitKind kind) => kind switch
        {
            UnitKind.Infantry => UiKit.Helmet,
            UnitKind.Scout => UiKit.Binoculars,
            UnitKind.Engineer => UiKit.Shovel,
            _ => UiKit.Mortar
        };

        public static Color KindTint(UnitKind kind) => kind switch
        {
            UnitKind.Infantry => new Color32(126, 186, 98, 255),
            UnitKind.Scout => UiKit.Mint,
            UnitKind.Engineer => UiKit.Amber,
            _ => UiKit.Coral
        };

        private void Awake()
        {
            var canvasRect = UiKit.Rect("Draft Canvas", transform);
            var canvas = canvasRect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(StageWidth, StageHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            var screen = UiKit.Rect("Draft screen", canvasRect);
            UiKit.Stretch(screen);
            root = screen.gameObject;
            var shade = UiKit.Rect("Shade", screen);
            UiKit.Stretch(shade);
            UiKit.Fill(shade, null, new Color(0.05f, 0.16f, 0.14f, 0.55f)).raycastTarget = true;
            var stage = UiKit.Rect("Stage", screen);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(StageWidth, StageHeight);

            BuildTop(stage);
            BuildArmy(stage);
            BuildStock(stage);
            BuildPreview(stage);
            root.SetActive(false);
        }

        private void BuildTop(RectTransform stage)
        {
            var top = UiKit.Card("Draft top", stage, 32, 18, 1536, 274);
            top.GetComponent<Image>().color = UiKit.DesktopSurface;
            UiKit.Fill(UiKit.Box("Top accent", top, 22, 7, 52, 2), null, UiKit.DesktopGold);
            var badge = UiKit.Box("Ticket badge", top, 22, 14, 62, 62);
            UiKit.Fill(badge, UiKit.RoundedSmall, UiKit.DesktopGold, 1.4f);
            UiKit.Icon(badge, UiKit.Ticket, UiKit.Ink, 13, 13, 36);
            var title = UiKit.Text(top, font, "Tuyển quân", 40, UiKit.Cream, 100, 10, 330, 66);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 3;
            roundText = UiKit.Pill(top, font, "", UiKit.Olive, UiKit.Cream, 418, 24, 150, 42, out _, 22);
            turnBanner = UiKit.Text(top, font, "", 24, UiKit.Amber, 584, 10, 522, 66, TextAlignmentOptions.Center);
            turnBanner.fontStyle = FontStyles.Bold;
            var clock = UiKit.Box("Turn clock", top, 1340, 12, 176, 64);
            UiKit.Fill(clock, UiKit.RoundedSmall, UiKit.Olive, 1.4f);
            clockText = UiKit.Text(clock, font, "", 40, UiKit.Cream, 0, 0, 176, 64, TextAlignmentOptions.Center);
            clockText.fontStyle = FontStyles.Bold;

            for (int i = 0; i < 12; i++)
                track.Add(new TurnChip(top, font, 22 + i * 125, 83));

            for (int i = 0; i < rosterNames.Length; i++)
            {
                int slot = i + 1;
                var row = UiKit.Box("Tên " + FactionStyle.Name(slot), top, 22 + (i % 3) * 500, 205 + (i / 3) * 31, 486, 29);
                var faction = UiKit.Text(row, font, FactionStyle.Name(slot), 20, UiKit.Mint, 32, 0, 114, 29);
                faction.textWrappingMode = TextWrappingModes.NoWrap;
                UiKit.Icon(row, UiKit.Circle, FactionStyle.Tint(slot), 5, 6, 19);
                UiKit.Icon(row, FactionStyle.Symbol(slot), UiKit.Ink, 8, 9, 13);
                var text = rosterNames[i] = UiKit.Text(row, font, "", 20, UiKit.Cream, 150, 0, 336, 29);
                text.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private void BuildArmy(RectTransform stage)
        {
            var card = UiKit.Card("My army", stage, 32, 297, 440, 600);
            card.GetComponent<Image>().color = UiKit.DesktopPaper;
            var head = UiKit.Text(card, font, "PHIẾU CỦA BẠN", 22, UiKit.InkSoft, 24, 14, 300, 34);
            head.fontStyle = FontStyles.Bold;
            head.characterSpacing = 2;
            ticketCount = UiKit.Text(card, font, "0", 72, UiKit.Ink, 24, 44, 110, 84);
            ticketCount.fontStyle = FontStyles.Bold;
            ticketRow = UiKit.Box("Ticket row", card, 130, 62, 290, 50);
            awardText = UiKit.Text(card, font, "", 21, UiKit.InkSoft, 24, 126, 396, 32);

            UiKit.Fill(UiKit.Box("Divider", card, 24, 168, 392, 2), null, UiKit.PaperLine);
            squadText = Meter(card, "Tổ", 184, out squadBar);
            manpowerText = Meter(card, "Biên chế", 236, out manpowerBar);
            var listHead = UiKit.Text(card, font, "QUÂN CỦA BẠN", 22, UiKit.InkSoft, 24, 290, 300, 34);
            listHead.fontStyle = FontStyles.Bold;
            listHead.characterSpacing = 2;
            armyList = UiKit.Box("Army list", card, 16, 328, 408, 260);
        }

        private TextMeshProUGUI Meter(RectTransform card, string caption, float y, out Image bar)
        {
            var label = UiKit.Text(card, font, caption, 22, UiKit.Ink, 24, y, 120, 40);
            label.fontStyle = FontStyles.Bold;
            var track = UiKit.Box("Meter", card, 150, y + 12, 170, 18);
            UiKit.Fill(track, UiKit.RoundedSmall, UiKit.PaperDeep, 3);
            bar = UiKit.Fill(UiKit.Box("Fill", track, 0, 0, 170, 18), UiKit.RoundedSmall, UiKit.Olive, 3);
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Horizontal;
            return UiKit.Text(card, font, "", 24, UiKit.Ink, 330, y, 90, 40, TextAlignmentOptions.MidlineRight);
        }

        private void BuildStock(RectTransform stage)
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                UnitKind kind = Kinds[i];
                cards[kind] = new StockCard(stage, font, kind, 496 + i * 272, 297, () => Select(kind));
            }
        }

        private void BuildPreview(RectTransform stage)
        {
            var bar = UiKit.Card("Preview", stage, 496, 773, 1072, 124);
            bar.GetComponent<Image>().color = UiKit.DesktopSurface;
            previewText = UiKit.Text(bar, font, "", 26, UiKit.Cream, 26, 12, 560, 56);
            previewText.fontStyle = FontStyles.Bold;
            reasonText = UiKit.Text(bar, font, "", 22, UiKit.Mint, 26, 62, 560, 46);
            pass = UiKit.MakeButton(bar, font, "BỎ LƯỢT", UiKit.ButtonStyle.Quiet, 604, 26, 190, 72, () => source.Pass(), 26);
            buy = UiKit.MakeButton(bar, font, "TUYỂN", UiKit.ButtonStyle.Primary, 812, 26, 236, 72, BuySelected, 30);
        }

        // ---- intents ------------------------------------------------------------------------------

        private void Select(UnitKind kind)
        {
            selected = kind;
            Refresh();
        }

        private void BuySelected()
        {
            if (selected.HasValue)
                source.Buy(selected.Value);
        }

        private void OnEnable()
        {
            if (source != null)
            {
                source.Changed += Refresh;
                source.Answered += OnAnswered;
            }
            if (session != null)
                session.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (source != null)
            {
                source.Changed -= Refresh;
                source.Answered -= OnAnswered;
            }
            if (session != null)
                session.Changed -= Refresh;
        }

        private void OnAnswered(DraftReply reply)
        {
            replyUntil = Time.unscaledTime + 2.5f;
            reasonText.text = reply switch
            {
                DraftReply.Bought => "Đã tuyển!",
                DraftReply.Passed => "Đã bỏ lượt",
                DraftReply.Returned => "Đã trả về kho",
                DraftReply.WrongTurn => "Chưa tới lượt bạn",
                DraftReply.SoldOut => "Kho đã hết loại này",
                DraftReply.NotEnoughTickets => "Không đủ phiếu",
                DraftReply.ArmyFull => "Phe đã đủ tổ hoặc biên chế",
                DraftReply.ReturnRefused => "Không trả được tổ này",
                _ => "Pha tuyển quân đã đóng"
            };
            reasonText.color = reply == DraftReply.Bought || reply == DraftReply.Passed || reply == DraftReply.Returned
                ? UiKit.Mint : UiKit.Coral;
            if (reply == DraftReply.Bought)
                selected = null;
        }

        // ---- state --------------------------------------------------------------------------------

        private void Refresh()
        {
            if (root == null || source == null || session == null)
                return;
            DraftSnapshot draft = source.Snapshot;
            LanSessionSnapshot lan = session.Snapshot;
            bool show = draft.Active && lan.Phase == MatchPhase.Draft;
            root.SetActive(show);
            if (!show)
            {
                selected = null;
                return;
            }

            int me = draft.LocalSlot;
            roundText.text = $"Vòng {draft.Round}/{MatchRules.Mvp.Rounds}";
            turnBanner.text = draft.TurnsDone ? "Đã xong các lượt" : draft.LocalTurn ? "Lượt của bạn!" :
                $"Lượt của {FactionStyle.Name(draft.CurrentSlot)}";
            turnBanner.color = draft.LocalTurn && !draft.TurnsDone ? UiKit.DesktopGold : UiKit.DesktopMuted;
            for (int i = 0; i < track.Count; i++)
            {
                if (i >= draft.Turns.Count)
                {
                    track[i].Hide();
                    continue;
                }
                int slot = draft.Turns[i];
                track[i].Show(slot, FactionStyle.Name(slot), draft.Tickets[slot], i < draft.Turn, i == draft.Turn, slot == me);
            }

            for (int i = 0; i < rosterNames.Length; i++)
            {
                int slot = i + 1;
                var label = rosterNames[i];
                bool active = false;
                foreach (var peer in lan.Peers)
                {
                    if (peer.Slot != slot) continue;
                    active = true;
                    label.text = peer.DisplayName;
                    break;
                }
                label.transform.parent.gameObject.SetActive(active);
            }

            int tickets = me > 0 ? draft.Tickets[me] : 0;
            ticketCount.text = tickets.ToString();
            DrawTickets(tickets);
            awardText.text = me > 0 ? $"Cướp cờ: {draft.Flags[me]} cờ  →  +{draft.Awards[me]} phiếu" : "";

            DraftUnitView[] mine = draft.Units.Where(u => u.Owner == me && me > 0).OrderBy(u => u.Kind).ThenBy(u => u.Id).ToArray();
            (int squads, int manpower) = Capacity(draft, me);
            squadText.text = $"{squads}/{MatchRules.Mvp.MaxSquads}";
            manpowerText.text = $"{manpower}/{MatchRules.Mvp.MaxManpower}";
            squadBar.fillAmount = squads / (float)MatchRules.Mvp.MaxSquads;
            manpowerBar.fillAmount = manpower / (float)MatchRules.Mvp.MaxManpower;
            DrawArmy(draft, mine);

            foreach (UnitKind kind in Kinds)
            {
                int left = draft.Units.Count(u => u.Kind == kind && u.State == UnitState.Available);
                int total = draft.Units.Count(u => u.Kind == kind);
                cards[kind].Show(left, total, selected == kind, draft.LocalTurn && Blocker(draft, kind) == null);
            }

            string blocker = selected.HasValue ? Blocker(draft, selected.Value) : !draft.LocalTurn ? "Chưa tới lượt bạn" : null;
            if (selected.HasValue)
            {
                UnitDefinition unit = UnitCatalog.Mvp[selected.Value];
                previewText.text = $"{KindName(selected.Value)}: còn {tickets - unit.Cost} phiếu · {squads + 1}/{MatchRules.Mvp.MaxSquads} tổ · " +
                    $"{manpower + unit.Manpower}/{MatchRules.Mvp.MaxManpower} biên chế";
            }
            else
            {
                previewText.text = draft.LocalTurn ? "Chọn một loại quân" : "Xem kho và chờ lượt";
            }
            if (Time.unscaledTime >= replyUntil)
            {
                reasonText.text = blocker ?? (selected.HasValue ? "Bấm TUYỂN để gửi" : "");
                reasonText.color = blocker != null ? UiKit.Coral : UiKit.Mint;
            }
            buy.Button.interactable = draft.LocalTurn && selected.HasValue && blocker == null;
            pass.Button.interactable = draft.LocalTurn;
            shownSecond = -1;
            Update();
        }

        /// <summary>Why a pick would be refused, for the hint only; the server still decides.</summary>
        private static string Blocker(in DraftSnapshot draft, UnitKind kind)
        {
            if (!draft.LocalTurn)
                return "Chưa tới lượt bạn";
            UnitDefinition unit = UnitCatalog.Mvp[kind];
            if (!draft.Units.Any(u => u.Kind == kind && u.State == UnitState.Available))
                return "Kho đã hết loại này";
            if (draft.Tickets[draft.LocalSlot] < unit.Cost)
                return "Không đủ phiếu";
            (int squads, int manpower) = Capacity(draft, draft.LocalSlot);
            if (squads >= MatchRules.Mvp.MaxSquads || manpower + unit.Manpower > MatchRules.Mvp.MaxManpower)
                return "Phe đã đủ tổ hoặc biên chế";
            return null;
        }

        private static (int squads, int manpower) Capacity(in DraftSnapshot draft, int slot)
        {
            int round = draft.Round;
            DraftUnitView[] counted = draft.Units.Where(u => slot > 0 && (u.Owner == slot &&
                (u.State == UnitState.PendingDeployment || u.State == UnitState.Deployed || u.State == UnitState.Surrendered) ||
                u.Home == slot && u.State == UnitState.Repairing && u.RoundAvailable <= round)).ToArray();
            return (counted.Length, counted.Sum(u => UnitCatalog.Mvp[u.Kind].Manpower));
        }

        private void DrawTickets(int tickets)
        {
            for (int i = ticketRow.childCount - 1; i >= 0; i--)
                Destroy(ticketRow.GetChild(i).gameObject);
            for (int i = 0; i < Mathf.Min(tickets, MatchRules.Mvp.TicketCap); i++)
                UiKit.Icon(ticketRow, UiKit.Ticket, UiKit.Amber, i * 46, 2, 44);
        }

        private void DrawArmy(in DraftSnapshot draft, DraftUnitView[] mine)
        {
            foreach (GameObject row in armyRows)
                Destroy(row);
            armyRows.Clear();
            for (int i = 0; i < mine.Length && i < 8; i++)
            {
                DraftUnitView unit = mine[i];
                float y = (i % 4) * 64, x = i < 4 ? 0 : 206;
                var row = UiKit.Box($"Unit {unit.Id}", armyList, x, y, 200, 58);
                UiKit.Fill(row, UiKit.RoundedSmall, UiKit.PaperDeep, 1.6f);
                var disc = UiKit.Box("Disc", row, 6, 6, 46, 46);
                UiKit.Fill(disc, UiKit.Circle, KindTint(unit.Kind));
                UiKit.Icon(disc, KindIcon(unit.Kind), UiKit.Ink, 8, 8, 30);
                var name = UiKit.Text(row, font, KindName(unit.Kind), 20, UiKit.Ink, 58, 2, 140, 30);
                name.fontStyle = FontStyles.Bold;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.enableAutoSizing = true;
                name.fontSizeMin = 15;
                name.fontSizeMax = 20;
                string state = unit.State == UnitState.Repairing ? $"Sửa · vòng {unit.RoundAvailable}" : unit.Home > 0 ? "Quân nền" : unit.State switch
                {
                    UnitState.PendingDeployment => "Chờ đặt",
                    UnitState.Repairing => $"Sửa, về vòng {unit.RoundAvailable}",
                    _ => "Trên sa bàn"
                };
                UiKit.Text(row, font, state, 17, UiKit.InkSoft, 58, 28, 140, 26);
                bool returnable = draft.Active && unit.Home == 0 && unit.State == UnitState.PendingDeployment;
                if (returnable)
                {
                    int id = unit.Id;
                    var back = UiKit.MakeButton(row, font, "Trả", UiKit.ButtonStyle.Quiet, 146, 10, 48, 38, () => source.Return(id), 17);
                    name.rectTransform.sizeDelta = new Vector2(86, 30);
                    back.Rect.SetAsLastSibling();
                }
                armyRows.Add(row.gameObject);
            }
        }

        private void Update()
        {
            if (root == null || !root.activeSelf || source == null)
                return;
            DraftSnapshot draft = source.Snapshot;
            int seconds = draft.TurnsDone ? 0 : (int)Math.Ceiling(Math.Max(0, draft.TurnEndsAt - source.ServerTime));
            if (seconds == shownSecond)
                return;
            shownSecond = seconds;
            clockText.text = draft.TurnsDone ? "--" : $"0:{seconds:00}";
            clockText.color = seconds <= 2 && draft.LocalTurn ? UiKit.Coral : UiKit.Cream;
        }

        // ---- widgets ------------------------------------------------------------------------------

        private sealed class TurnChip
        {
            private readonly GameObject root;
            private readonly Image back, disc;
            private readonly Image symbol;
            private readonly TextMeshProUGUI name, tickets;
            private readonly CanvasGroup group;

            public TurnChip(RectTransform parent, TMP_FontAsset font, float x, float y)
            {
                var rect = UiKit.Box("Turn chip", parent, x, y, 116, 120);
                root = rect.gameObject;
                group = root.AddComponent<CanvasGroup>();
                back = UiKit.Fill(rect, UiKit.RoundedSmall, UiKit.Olive, 1.4f);
                var holder = UiKit.Box("Disc", rect, 30, 8, 56, 56);
                disc = UiKit.Fill(holder, UiKit.Circle, Color.white);
                symbol = UiKit.Icon(holder, null, UiKit.Cream, 12, 12, 32);
                name = UiKit.Text(rect, font, "", 20, UiKit.Cream, 4, 65, 108, 29, TextAlignmentOptions.Center);
                name.fontStyle = FontStyles.Bold;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                tickets = UiKit.Text(rect, font, "", 20, UiKit.Mint, 4, 92, 108, 26, TextAlignmentOptions.Center);
            }

            public void Show(int slot, string player, int ticketCount, bool done, bool current, bool local)
            {
                root.SetActive(true);
                back.color = current ? UiKit.Amber : local ? new Color32(36, 120, 110, 255) : UiKit.Olive;
                disc.color = FactionStyle.Tint(slot);
                symbol.sprite = FactionStyle.Symbol(slot);
                name.text = player;
                name.color = current ? UiKit.Ink : UiKit.Cream;
                tickets.text = $"{ticketCount} phiếu";
                tickets.color = current ? UiKit.Ink : UiKit.Mint;
                group.alpha = done ? 0.45f : 1;
            }

            public void Hide() => root.SetActive(false);
        }

        private sealed class StockCard
        {
            private readonly Image frame;
            private readonly TextMeshProUGUI left;
            private readonly Button button;
            private readonly CanvasGroup group;

            public StockCard(RectTransform parent, TMP_FontAsset font, UnitKind kind, float x, float y, Action onClick)
            {
                var card = UiKit.Card($"Stock {kind}", parent, x, y, 256, 456);
                group = card.gameObject.AddComponent<CanvasGroup>();
                button = card.gameObject.AddComponent<Button>();
                var face = card.GetComponent<Image>();
                face.raycastTarget = true;
                button.targetGraphic = face;
                button.onClick.AddListener(() => onClick());
                frame = UiKit.Fill(UiKit.Box("Selected", card, -6, -6, 268, 468), UiKit.Outline, UiKit.Amber);
                frame.enabled = false;

                var disc = UiKit.Box("Disc", card, 48, 24, 160, 160);
                UiKit.Fill(UiKit.Box("Drop", disc, 0, 8, 160, 160), UiKit.Circle, new Color(0, 0, 0, 0.12f));
                UiKit.Fill(UiKit.Box("Face", disc, 0, 0, 160, 160), UiKit.Circle, KindTint(kind));
                UiKit.Icon(disc, KindIcon(kind), UiKit.Ink, 30, 30, 100);
                var title = UiKit.Text(card, font, KindName(kind), 34, UiKit.Ink, 10, 196, 236, 48, TextAlignmentOptions.Center);
                title.fontStyle = FontStyles.Bold;

                UnitDefinition unit = UnitCatalog.Mvp[kind];
                var price = UiKit.Box("Price", card, 40, 256, 176, 58);
                UiKit.Fill(price, UiKit.RoundedSmall, UiKit.Amber, 1.4f);
                for (int i = 0; i < unit.Cost; i++)
                    UiKit.Icon(price, UiKit.Ticket, UiKit.Ink, 12 + i * 34, 13, 32);
                var cost = UiKit.Text(price, font, unit.Cost.ToString(), 32, UiKit.Ink, 116, 0, 52, 58, TextAlignmentOptions.MidlineRight);
                cost.fontStyle = FontStyles.Bold;
                UiKit.Text(card, font, $"Biên chế {unit.Manpower}", 22, UiKit.InkSoft, 10, 328, 236, 34, TextAlignmentOptions.Center);
                left = UiKit.Text(card, font, "", 26, UiKit.Ink, 10, 374, 236, 54, TextAlignmentOptions.Center);
                left.fontStyle = FontStyles.Bold;
            }

            public void Show(int remaining, int total, bool selected, bool usable)
            {
                left.text = remaining > 0 ? $"Kho còn {remaining}/{total}" : "Hết quân";
                left.color = remaining > 0 ? UiKit.Ink : UiKit.Clay;
                frame.enabled = selected;
                group.alpha = usable || selected ? 1 : 0.72f;
            }
        }
    }
}
