using System;
using System.Net;
using System.Net.Sockets;
using Saban.Core;
using Saban.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Saban.UI
{
    public sealed partial class DevNetworkPanel
    {
        private static readonly Color HomeGold = new Color32(232, 199, 127, 255);
        private static readonly Color HomeIvory = new Color32(249, 243, 225, 255);
        private static readonly Color HomeMuted = new Color32(184, 200, 181, 255);
        private static readonly Color HomeInk = new Color32(19, 30, 25, 255);
        private static Texture2D homeShade;
        private PlayerGuide guide;
        private RectTransform homeMenu, homeForm, homePane;
        private CanvasGroup homeFormAnimation, homeMenuAnimation;
        private RectTransform endpointRow, portLabel;
        private TextMeshProUGUI formTitle, formDescription, formError;
        private UiKit.Action findRoom, createRoom, homeSettings, homeHelp, homeBack;
        private Selectable[] menuNavigation, hostNavigation, joinNavigation;
        private enum HomePage { Menu, Join, Host }
        private HomePage homePage;

        private void BuildHome()
        {
            var stage = StageOf(homeScreen);
            var veil = UiKit.Rect("Forest gradient", homeScreen);
            UiKit.Stretch(veil);
            veil.SetAsFirstSibling();
            var gradient = veil.gameObject.AddComponent<RawImage>();
            gradient.raycastTarget = false;
            gradient.texture = HomeShade();

            // A clear left rail and a full-bleed, unobstructed view of the river valley.
            homePane = UiKit.Box("Home rail", stage, 92, 76, 472, 760);
            homePane.gameObject.AddComponent<CanvasGroup>();
            UiKit.Fill(UiKit.Box("Copper rule", homePane, 0, 20, 44, 2), null, HomeGold);
            HomeText(homePane, "Đ I Ệ N   B I Ê N   P H Ủ", 19, HomeGold, 58, 0, 404, 42, true);

            homeMenu = UiKit.Box("Home menu", homePane, 0, 54, 472, 690);
            homeMenuAnimation = homeMenu.gameObject.AddComponent<CanvasGroup>();
            HomeText(homeMenu, "SA BÀN", 90, HomeIvory, -4, 5, 472, 104, true);
            HomeText(homeMenu, "TUỔI THƠ", 67, HomeGold, -2, 95, 472, 94, true);
            HomeText(homeMenu, "Cướp cờ · Tuyển quân · Bày trận", 24, HomeMuted, 0, 194, 460, 62);
            findRoom = HomeButton(homeMenu, "Tìm phòng", 0, 282, 404, 68, () => OpenHome(HomePage.Join), true, UiKit.Network);
            createRoom = HomeButton(homeMenu, "Tạo phòng", 0, 364, 404, 62, () => OpenHome(HomePage.Host), false, UiKit.Flag);
            homeSettings = HomeButton(homeMenu, "Cài đặt", 0, 446, 404, 52, () => guide.Open(true));
            homeHelp = HomeButton(homeMenu, "Hướng dẫn", 0, 506, 404, 52, () => guide.Open(false));
            quit = HomeButton(homeMenu, "Thoát", 0, 566, 404, 52, Application.Quit);
            HomeText(homeMenu, "2–6 NGƯỜI    /    6 VÒNG    /    MẠNG LAN", 17, HomeMuted, 0, 648, 472, 42, true);
            menuNavigation = new Selectable[] { findRoom.Button, createRoom.Button, homeSettings.Button, homeHelp.Button, quit.Button };

            var hero = UiKit.Box("Valley caption", stage, 1008, 760, 512, 91);
            UiKit.Fill(UiKit.Box("Caption line", hero, 458, 7, 54, 2), null, HomeGold);
            HomeText(hero, "THUNG LŨNG MƯỜNG THANH", 18, HomeGold, 0, 17, 512, 29, true,
                TextAlignmentOptions.MidlineRight);
            HomeText(hero, "Rừng, ruộng và dòng Nậm Rốm", 27, HomeIvory, 0, 46, 512, 42, false,
                TextAlignmentOptions.MidlineRight);

            homeForm = UiKit.Box("Room setup", homePane, 0, 62, 500, 682);
            homeFormAnimation = homeForm.gameObject.AddComponent<CanvasGroup>();
            homeBack = HomeButton(homeForm, "Quay lại", 0, 0, 178, 48, () => OpenHome(HomePage.Menu), back: true);
            formTitle = HomeText(homeForm, "", 53, HomeIvory, 0, 74, 490, 80, true);
            formDescription = HomeText(homeForm, "", 23, HomeMuted, 0, 158, 450, 73);
            HomeText(homeForm, "Tên chỉ huy", 23, HomeIvory, 0, 248, 450, 34, true);
            nameField = UiKit.MakeField(homeForm, font, PlayerPrefs.GetString(NamePreference, ""), "Nhập tên của bạn",
                0, 288, 440, 56, LobbyRoster.MaxDisplayNameLength);
            Enlarge(nameField);
            nameField.onValueChanged.AddListener(ApplyName);
            nameField.onEndEdit.AddListener(SaveName);
            endpointRow = UiKit.Box("Host address row", homeForm, 0, 368, 300, 94);
            HomeText(endpointRow, "IP của chủ phòng", 22, HomeIvory, 0, 0, 300, 34, true);
            address = UiKit.MakeField(endpointRow, font, "", "Ví dụ: 192.168.1.10", 0, 40, 296, 56, 21);
            address.onValueChanged.AddListener(ApplyPastedEndpoint);
            portLabel = UiKit.Box("Room port row", homeForm, 312, 368, 128, 94);
            HomeText(portLabel, "Cổng", 22, HomeIvory, 0, 0, 128, 34, true);
            port = UiKit.MakeField(portLabel, font, "7777", "7777", 0, 40, 128, 56, 5);
            port.contentType = TMP_InputField.ContentType.IntegerNumber;
            Enlarge(address);
            Enlarge(port);
            formError = HomeText(homeForm, "", 20, new Color32(255, 182, 153, 255), 0, 474, 450, 55);
            host = HomeButton(homeForm, "Mở phòng", 0, 536, 440, 64, SubmitHost, true, UiKit.Flag);
            join = HomeButton(homeForm, "Vào phòng", 0, 536, 440, 64, SubmitJoin, true, UiKit.Network);
            hostNavigation = new Selectable[] { homeBack.Button, nameField, port, host.Button };
            joinNavigation = new Selectable[] { homeBack.Button, nameField, address, port, join.Button };
            LinkNavigation(menuNavigation);
            OpenHome(HomePage.Menu, false);
            BuildConnecting();
        }

        private static Texture2D HomeShade()
        {
            if (homeShade != null) return homeShade;
            const int width = 128, height = 64;
            homeShade = new Texture2D(width, height, TextureFormat.RGBA32, false);
            homeShade.name = "Home contrast gradient";
            homeShade.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (width - 1f), v = y / (height - 1f);
                float rail = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.235f, 0.69f, u));
                float floor = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.02f, 0.32f, v));
                float sky = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.65f, 1f, v));
                float alpha = Mathf.Clamp01(.14f + .82f * rail + (.69f * floor + .37f * sky) * (1f - rail));
                pixels[y * width + x] = new Color32(12, 25, 20, (byte)Mathf.RoundToInt(alpha * 255));
            }
            homeShade.SetPixels32(pixels);
            homeShade.Apply(false, true);
            return homeShade;
        }

        private TextMeshProUGUI HomeText(Transform parent, string value, float size, Color color,
            float x, float y, float w, float h, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var label = UiKit.Text(parent, font, value, size, color, x, y, w, h, align);
            if (bold) label.fontStyle = FontStyles.Bold;
            return label;
        }

        private UiKit.Action HomeButton(Transform parent, string label, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction onClick, bool primary = false, Sprite icon = null, bool back = false)
        {
            var rect = UiKit.Box(label, parent, x, y, w, h);
            var edge = UiKit.Fill(rect, UiKit.RoundedSmall, primary ? HomeGold : new Color32(103, 126, 106, 230), 1.65f);
            var face = UiKit.Fill(UiKit.Box("Face", rect, 1, 1, w - 2, h - 2), UiKit.RoundedSmall, Color.white, 1.65f);
            face.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            Color fill = primary ? HomeGold : new Color32(30, 52, 42, 247);
            var colors = button.colors;
            colors.normalColor = fill;
            colors.highlightedColor = colors.selectedColor = Color.Lerp(fill, Color.white, primary ? .31f : .25f);
            colors.pressedColor = Color.Lerp(fill, Color.black, .20f);
            colors.disabledColor = new Color32(83, 101, 87, 255);
            colors.fadeDuration = .10f;
            button.colors = colors;
            var ink = primary ? HomeInk : HomeIvory;
            float inset = icon == null ? 20 : 63;
            if (icon != null) UiKit.Icon(rect, icon, primary ? HomeInk : HomeGold, 20, (h - 29) / 2, 29);
            var title = HomeText(rect, label, icon != null ? 28 : 23, ink, inset, 0, w - inset - 52, h, true);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Icon(rect, UiKit.Chevron, primary ? HomeInk : HomeMuted, w - 39, (h - 20) / 2, 20).rectTransform.localScale =
                back ? new Vector3(-1, 1, 1) : Vector3.one;
            edge.raycastTarget = false;
            button.onClick.AddListener(onClick);
            return new UiKit.Action { Button = button, Root = rect.gameObject, Rect = rect, Label = title };
        }

        private void OpenHome(HomePage page, bool focus = true)
        {
            homePage = page;
            bool menu = page == HomePage.Menu, guest = page == HomePage.Join;
            homeMenu.gameObject.SetActive(menu);
            homeForm.gameObject.SetActive(!menu);
            endpointRow.gameObject.SetActive(guest);
            portLabel.anchoredPosition = new Vector2(guest ? 312 : 0, -368);
            host.Root.SetActive(page == HomePage.Host);
            join.Root.SetActive(guest);
            formError.text = "";
            if (!menu)
            {
                formTitle.text = guest ? "Tìm phòng" : "Tạo phòng";
                formDescription.text = guest ? "Dùng IP và cổng chủ phòng gửi."
                    : "Mở phòng cho tối đa 6 người. Thông tin mời bạn bè hiện trong phòng chờ.";
                LinkNavigation(guest ? joinNavigation : hostNavigation);
            }
            (menu ? homeMenuAnimation : homeFormAnimation).alpha = !focus || PlayerGuide.ReduceMotion ? 1 : .05f;
            if (focus && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(menu ? findRoom.Root :
                    guest && !string.IsNullOrWhiteSpace(nameField.text) ? address.gameObject : nameField.gameObject);
        }

        private static void LinkNavigation(Selectable[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = items[(i + items.Length - 1) % items.Length],
                    selectOnDown = items[(i + 1) % items.Length] };
                items[i].navigation = nav;
            }
        }

        private void TickHome()
        {
            if (!homeScreen.gameObject.activeSelf) return;
            var group = homePage == HomePage.Menu ? homeMenuAnimation : homeFormAnimation;
            group.alpha = PlayerGuide.ReduceMotion ? 1 : Mathf.MoveTowards(group.alpha, 1, Time.unscaledDeltaTime * 7);
            if (PlayerGuide.IsOpen || Keyboard.current is not Keyboard keyboard) return;
            if (connectingOverlay.gameObject.activeSelf)
            {
                if (keyboard.escapeKey.wasPressedThisFrame && cancelConnect.Button.interactable) session.Leave();
                return;
            }
            if (keyboard.escapeKey.wasPressedThisFrame && homePage != HomePage.Menu)
            {
                OpenHome(HomePage.Menu);
                return;
            }
            if (!keyboard.tabKey.wasPressedThisFrame || EventSystem.current == null) return;
            var items = homePage == HomePage.Join ? joinNavigation : homePage == HomePage.Host ? hostNavigation : menuNavigation;
            var chosen = EventSystem.current.currentSelectedGameObject;
            int i = Array.FindIndex(items, item => item.gameObject == chosen);
            bool reverse = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            items[(i < 0 ? (reverse ? items.Length - 1 : 0)
                : (i + (reverse ? -1 : 1) + items.Length) % items.Length)].Select();
        }

        private void ApplyPastedEndpoint(string value)
        {
            int split = value.LastIndexOf(':');
            if (split < 1 || !IPAddress.TryParse(value.Substring(0, split).Trim(), out var ip) ||
                ip.AddressFamily != AddressFamily.InterNetwork ||
                !ushort.TryParse(value.Substring(split + 1).Trim(), out ushort number) || number == 0)
                return;
            address.SetTextWithoutNotify(ip.ToString());
            port.SetTextWithoutNotify(number.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        private bool ValidatePort()
        {
            if (ushort.TryParse(port.text.Trim(), out ushort number) && number > 0) return true;
            formError.text = "Nhập cổng từ 1 đến 65535.";
            port.Select();
            return false;
        }

        private void SubmitHost()
        {
            if (session == null || session.Snapshot.Status != LanSessionStatus.Idle || !ValidatePort()) return;
            formError.text = "";
            OnHost();
        }

        private void SubmitJoin()
        {
            if (session == null || session.Snapshot.Status != LanSessionStatus.Idle) return;
            if (!IPAddress.TryParse(address.text.Trim(), out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            {
                formError.text = "Nhập địa chỉ IPv4 do chủ phòng gửi.";
                address.Select();
                return;
            }
            if (!ValidatePort()) return;
            formError.text = "";
            OnJoin();
        }
    }
}
