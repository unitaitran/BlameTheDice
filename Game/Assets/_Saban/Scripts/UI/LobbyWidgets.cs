using Saban.Presentation;
using Saban.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Saban.UI
{
    /// <summary>Portrait of a general inside a faction-coloured frame with the faction symbol in the corner.</summary>
    internal sealed class FramedPortrait
    {
        private readonly Image frame, badge, symbol, emptyMark;
        private readonly RawImage picture;

        public FramedPortrait(Transform parent, float x, float y, float size)
        {
            var root = UiKit.Box("Portrait", parent, x, y, size, size);
            frame = UiKit.Fill(root, UiKit.RoundedSmall, UiKit.Disabled, 1.2f);
            picture = UiKit.RoundedPicture(root, "Picture", 3, 3, size - 6);
            emptyMark = UiKit.Icon(root, UiKit.Ring, UiKit.InkSoft, size * 0.27f, size * 0.27f, size * 0.46f);
            float b = Mathf.Round(size * 0.36f);
            var badgeRect = UiKit.Box("Badge", root, size - b + 6, size - b + 6, b, b);
            badge = UiKit.Fill(badgeRect, UiKit.Circle, UiKit.Disabled);
            symbol = UiKit.Icon(badgeRect, UiKit.Circle, UiKit.Cream, b * 0.2f, b * 0.2f, b * 0.6f);
        }

        public void Show(Texture portrait, int slot)
        {
            emptyMark.enabled = false;
            picture.texture = portrait;
            picture.color = portrait != null ? Color.white : new Color(0, 0, 0, 0);
            frame.color = FactionStyle.Tint(slot);
            badge.color = FactionStyle.Tint(slot);
            symbol.sprite = FactionStyle.Symbol(slot);
            badge.enabled = symbol.enabled = FactionStyle.IsValid(slot);
        }

        public void ShowEmpty(int slot)
        {
            picture.texture = null;
            picture.color = Color.clear;
            emptyMark.enabled = true;
            emptyMark.sprite = FactionStyle.Symbol(slot);
            emptyMark.color = Color.Lerp(FactionStyle.Tint(slot), UiKit.Ink, 0.25f);
            frame.color = Color.Lerp(FactionStyle.Tint(slot), UiKit.Paper, 0.82f);
            badge.enabled = symbol.enabled = false;
        }
    }

    /// <summary>A compact seat in the desktop room roster. All actions still go through the host.</summary>
    internal sealed class SlotCard
    {
        public const float Width = 496, Height = 243;
        private static readonly Color Ivory = new Color32(249, 243, 225, 255);
        private static readonly Color Muted = new Color32(177, 199, 181, 255);
        private static readonly Color Gold = new Color32(232, 199, 127, 255);
        private readonly int slot;
        private readonly GameObject filled, empty, highlight;
        private readonly CanvasGroup group;
        private readonly Image back, dot, readyBack;
        private readonly FramedPortrait picture;
        private readonly TextMeshProUGUI generalName, player, status, readyText;
        public UiKit.Action Previous { get; }
        public UiKit.Action Next { get; }

        public SlotCard(Transform parent, TMP_FontAsset font, int slot, float x, float y,
            UnityEngine.Events.UnityAction previous, UnityEngine.Events.UnityAction next)
        {
            this.slot = slot;
            var root = UiKit.Box("Seat " + slot, parent, x, y, Width, Height);
            back = UiKit.Fill(root, UiKit.RoundedSmall, new Color32(31, 49, 40, 255), 1.35f);
            group = root.gameObject.AddComponent<CanvasGroup>();
            highlight = UiKit.Fill(UiKit.Box("You", root, 0, 0, Width, Height), UiKit.Outline, Gold, 1.5f).gameObject;
            Color tint = FactionStyle.Tint(slot);
            UiKit.Fill(UiKit.Box("Faction accent", root, 16, 22, 4, 32), UiKit.RoundedSmall, tint);
            var faction = UiKit.Text(root, font, FactionStyle.Name(slot), 22, Ivory, 31, 12, 236, 52);
            faction.fontStyle = FontStyles.Bold;
            UiKit.Text(root, font, slot.ToString("00"), 19, Muted, 414, 12, 56, 52, TextAlignmentOptions.MidlineRight);

            var full = UiKit.Box("Player", root, 0, 0, Width, Height);
            filled = full.gameObject;
            picture = new FramedPortrait(full, 21, 67, 119);
            player = UiKit.Text(full, font, "", 26, Ivory, 169, 64, 294, 54);
            player.fontStyle = FontStyles.Bold;
            player.enableAutoSizing = true;
            player.fontSizeMin = 20;
            player.fontSizeMax = 28;
            player.textWrappingMode = TextWrappingModes.Normal;
            generalName = UiKit.Text(full, font, "", 21, Muted, 169, 117, 290, 33);
            status = UiKit.Text(full, font, "", 19, Muted, 169, 148, 295, 34);
            var plate = UiKit.Box("Ready", full, 169, 189, 292, 38);
            readyBack = UiKit.Fill(plate, UiKit.RoundedSmall, new Color32(42, 62, 52, 255));
            dot = UiKit.Icon(plate, UiKit.Ring, Muted, 12, 9, 19);
            readyText = UiKit.Text(plate, font, "", 17, Muted, 43, 0, 234, 38);
            readyText.fontStyle = FontStyles.Bold;
            Previous = Arrow(full, font, "Previous general", 20, true, previous);
            Next = Arrow(full, font, "Next general", 85, false, next);

            var wait = UiKit.Box("Empty", root, 0, 0, Width, Height);
            empty = wait.gameObject;
            UiKit.Fill(UiKit.Box("Empty icon surround", wait, 25, 83, 92, 92), UiKit.Circle,
                new Color32(39, 59, 48, 255));
            UiKit.Icon(wait, FactionStyle.Symbol(slot), Color.Lerp(tint, Muted, .46f), 48, 106, 46);
            UiKit.Text(wait, font, "Ghế trống", 25, Ivory, 149, 90, 310, 44).fontStyle = FontStyles.Bold;
            UiKit.Text(wait, font, "Đang chờ người vào", 21, Muted, 149, 135, 310, 40);
        }

        private static UiKit.Action Arrow(Transform parent, TMP_FontAsset font, string name, float x, bool left,
            UnityEngine.Events.UnityAction onClick)
        {
            var action = UiKit.MakeButton(parent, font, "", UiKit.ButtonStyle.Quiet, x, 196, 52, 34, onClick);
            action.Root.name = name;
            var icon = UiKit.Icon(action.Label.transform.parent, UiKit.Chevron, UiKit.Ink, left ? 36 : 16, 7, 20);
            if (left) icon.rectTransform.localScale = new Vector3(-1, 1, 1);
            return action;
        }

        public void ShowEmpty()
        {
            group.alpha = 1;
            filled.SetActive(false);
            empty.SetActive(true);
            highlight.SetActive(false);
            back.color = new Color32(31, 49, 40, 255);
        }

        public void Show(in LobbyPeerView peer, Texture portrait, bool canPick)
        {
            filled.SetActive(true);
            empty.SetActive(false);
            highlight.SetActive(peer.IsLocal);
            back.color = peer.IsLocal ? new Color32(43, 66, 50, 255) : new Color32(35, 54, 45, 255);
            group.alpha = peer.State == LobbyPeerState.AwaitingReconnect ? .78f : 1;
            General general = Generals.Get(peer.Character);
            picture.Show(portrait, slot);
            generalName.text = general.Name + " · " + general.Role;
            Previous.Root.SetActive(peer.IsLocal);
            Next.Root.SetActive(peer.IsLocal);
            Previous.Button.interactable = Next.Button.interactable = canPick;
            player.text = peer.DisplayName;
            status.text = peer.State switch
            {
                LobbyPeerState.Joining => "Đang vào phòng…",
                LobbyPeerState.AwaitingReconnect => "Mất kết nối",
                _ => peer.IsHost && peer.IsLocal ? "Chủ phòng · Bạn" : peer.IsHost ? "Chủ phòng" : peer.IsLocal ? "Bạn" : "Đồng đội"
            };
            status.color = peer.State == LobbyPeerState.Connected ? Muted : new Color32(255, 183, 145, 255);
            bool ready = peer.Ready && peer.State == LobbyPeerState.Connected;
            readyBack.color = ready ? new Color32(63, 100, 66, 255) : new Color32(43, 63, 51, 255);
            dot.sprite = ready ? UiKit.Check : UiKit.Ring;
            dot.color = ready ? Ivory : Muted;
            readyText.text = ready ? "SẴN SÀNG" : "CHƯA SẴN SÀNG";
            readyText.color = ready ? Ivory : Muted;
        }
    }

    /// <summary>In-match player chip on the right edge: portrait, name and base number.</summary>
    internal sealed class PlayerChip
    {
        public const float Width = 300, Height = 74;
        private readonly GameObject root;
        private readonly FramedPortrait portrait;
        private readonly TextMeshProUGUI name, value;
        private readonly Image back;

        public PlayerChip(Transform parent, TMP_FontAsset font, float x, float y)
        {
            var rect = UiKit.Box("Player chip", parent, x, y, Width, Height);
            root = rect.gameObject;
            back = UiKit.Fill(rect, UiKit.RoundedSmall, UiKit.Ink, 1.4f);
            portrait = new FramedPortrait(rect, 6, 6, 62);
            name = UiKit.Text(rect, font, "", 22, UiKit.Cream, 80, 0, 150, Height);
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            value = UiKit.Text(rect, font, "", 30, UiKit.Cream, 226, 0, 64, Height, TextAlignmentOptions.Center);
            value.fontStyle = FontStyles.Bold;
        }

        public void Show(in LobbyPeerView peer, Texture picture)
        {
            root.SetActive(true);
            portrait.Show(picture, peer.Slot);
            name.text = peer.DisplayName;
            value.text = peer.SpawnPoint >= 0 ? (peer.SpawnPoint + 1).ToString() : "—";
            back.color = peer.IsLocal ? UiKit.Olive : UiKit.Ink;
        }

        public void Hide() => root.SetActive(false);
    }
}
