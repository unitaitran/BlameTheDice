using System.Collections;
using System.Linq;
using NUnit.Framework;
using Saban.Core;
using Saban.Ctf;
using Saban.Presentation;
using Saban.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Saban.Tests
{
    public sealed class GuideRegressionTests
    {
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Object.FindAnyObjectByType<PlayerGuide>()?.Close();
            var manager = Object.FindAnyObjectByType<Unity.Netcode.NetworkManager>();
            if (manager != null) { manager.Shutdown(); Object.Destroy(manager.gameObject); }
            yield return null;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
        }
        [UnityTest] public IEnumerator RosterHeadersUseExplicitDataColumnGeometry()
        {
            yield return SceneManager.LoadSceneAsync("DevNetwork"); yield return null;
            var guide = Object.FindAnyObjectByType<PlayerGuide>(); guide.Open(false);
            typeof(PlayerGuide).GetMethod("DrawRoster", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(guide, null);
            yield return null;
            var labels = guide.GetComponentsInChildren<TMPro.TextMeshProUGUI>();
            var tickets = labels.SingleOrDefault(t => t.text == "Phiếu");
            Assert.That(tickets, Is.Not.Null, "Separate header cell, never proportional-font space padding");
            Assert.That(tickets.rectTransform.anchoredPosition.x, Is.EqualTo(600));
            Assert.That(labels.Single(t => t.text == "Tổ / biên chế").rectTransform.anchoredPosition.x, Is.EqualTo(704));
        }
        [UnityTest] public IEnumerator SupportedTypographyDoesNotEllipsizeFunctionalLabels()
        {
            float old = PlayerPrefs.GetFloat("saban.ui.size", 1);
            yield return SceneManager.LoadSceneAsync("DevNetwork"); yield return null;
            PlayerPrefs.SetFloat("saban.ui.size", 1.1f);
            yield return new WaitForSecondsRealtime(.4f);
            try
            {
                var text = Object.FindObjectsByType<TMPro.TextMeshProUGUI>().Single(t => t.text == "Tìm phòng");
                text.ForceMeshUpdate();
                Assert.That(text.GetPreferredValues(text.text).x, Is.LessThanOrEqualTo(text.rectTransform.rect.width), "Full functional label must fit at 110%");
                var guide = Object.FindAnyObjectByType<PlayerGuide>();
                guide.Open(true);
                yield return new WaitForSecondsRealtime(.4f);
                Fits(Object.FindObjectsByType<TMP_Text>().Single(t => t.text == "Đổi chế độ màn hình"), 21 * 1.1f);
                guide.Close();
            }
            finally { PlayerPrefs.SetFloat("saban.ui.size", old); }
        }
        [UnityTest] public IEnumerator DesktopHomeShowsOnlyActionsAndStageSpecificForms()
        {
            yield return SceneManager.LoadSceneAsync("DevNetwork"); yield return null;
            var panel = Object.FindAnyObjectByType<DevNetworkPanel>();
            Button Action(string name) => panel.GetComponentsInChildren<Button>().Single(b => b.name == name);
            Assert.That(panel.GetComponentsInChildren<TMP_InputField>(), Is.Empty);
            Action("Tìm phòng").onClick.Invoke();
            yield return null;
            Assert.That(panel.GetComponentsInChildren<TMP_InputField>().Length, Is.EqualTo(3));
            Action("Vào phòng").onClick.Invoke();
            Assert.That(panel.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "Nhập địa chỉ IPv4 do chủ phòng gửi."), Is.True);
            Assert.That(Object.FindAnyObjectByType<LanSessionSource>().Snapshot.Status, Is.EqualTo(LanSessionStatus.Idle));
            var recording = panel.gameObject.AddComponent<LanSessionSourceFixture>();
            panel.Configure(recording);
            panel.GetComponentsInChildren<TMP_InputField>().Single(f => f.name == "Input Ví dụ: 192.168.1.10")
                .text = "127.0.0.1:17861";
            Action("Vào phòng").onClick.Invoke();
            Assert.That(recording.JoinRequest, Is.EqualTo(("127.0.0.1", "17861")));
            Action("Quay lại").onClick.Invoke();
            Action("Tạo phòng").onClick.Invoke();
            yield return null;
            var fields = panel.GetComponentsInChildren<TMP_InputField>();
            Assert.That(fields.Length, Is.EqualTo(2));
            fields.Single(f => f.contentType == TMP_InputField.ContentType.IntegerNumber).SetTextWithoutNotify("0");
            Action("Mở phòng").onClick.Invoke();
            Assert.That(panel.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "Nhập cổng từ 1 đến 65535."), Is.True);
            Action("Quay lại").onClick.Invoke();
            Action("Cài đặt").onClick.Invoke();
            yield return null;
            Assert.That(PlayerGuide.IsOpen, Is.True);
            Assert.That(Action("Tìm phòng").IsInteractable(), Is.False, "Modal must isolate Home actions");
            Action("Đóng").onClick.Invoke();
            Action("Hướng dẫn").onClick.Invoke();
            Assert.That(PlayerGuide.IsOpen, Is.True);
        }
        [UnityTest] public IEnumerator DesktopLobbyShowsSixSeatsAndKeepsHostOnlyControlsSeparate()
        {
            yield return SceneManager.LoadSceneAsync("DevNetwork");
            yield return null;
            var panel = Object.FindAnyObjectByType<DevNetworkPanel>();
            var fake = panel.gameObject.AddComponent<LanSessionSourceFixture>();
            var names = Enumerable.Range(1, 6).Select(i => $"Nguyễn Trường Sơn {i}").ToArray();
            var peers = names.Select((name, i) => new LobbyPeerView(i + 1, name, LobbyPeerState.Connected,
                false, i == 0, i == 0, -1)).ToArray();
            LanSessionSnapshot State(bool host) => new LanSessionSnapshot(host ? LanSessionStatus.Host : LanSessionStatus.Client,
                LanNotice.None, MatchPhase.Lobby, 0, 0, host ? 1 : 2, 6, 0, false, false, 6, peers,
                false, true, false, false, "", 0, false);
            fake.Value = State(true);
            panel.Configure(fake);
            yield return null;
            var cards = panel.GetComponentsInChildren<RectTransform>().Where(r => r.name.StartsWith("Seat ")).ToArray();
            Assert.That(cards.Length, Is.EqualTo(6));
            Assert.That(cards.Select(r => r.anchoredPosition.x).Distinct().Count(), Is.EqualTo(3));
            Assert.That(cards.Select(r => r.anchoredPosition.y).Distinct().Count(), Is.EqualTo(2));
            var labels = panel.GetComponentsInChildren<TMP_Text>();
            foreach (string name in names)
            {
                var label = labels.Single(t => t.text == name);
                label.ForceMeshUpdate();
                Assert.That(label.isTextOverflowing, Is.False, name);
            }
            Button Get(string name) => panel.GetComponentsInChildren<Button>().SingleOrDefault(b => b.name == name);
            Assert.That(Get("BẮT ĐẦU").IsInteractable(), Is.False);
            Assert.That(Get("Mời bạn bè"), Is.Not.Null);
            float old = PlayerPrefs.GetFloat("saban.ui.size", 1);
            try
            {
                PlayerPrefs.SetFloat("saban.ui.size", 1.1f);
                yield return new WaitForSecondsRealtime(.4f);
                foreach (string name in new[] { "Rời phòng", "Mời bạn bè", "SẴN SÀNG", "BẮT ĐẦU" })
                {
                    var label = Get(name).GetComponentInChildren<TMP_Text>();
                    Fits(label, (name == "Mời bạn bè" || name == "BẮT ĐẦU" ? 28 : 23) * 1.1f);
                }
            }
            finally { PlayerPrefs.SetFloat("saban.ui.size", old); }
            Assert.That(panel.GetComponentsInChildren<RectTransform>().Any(r => r.name == "Room connection details"), Is.False);
            Get("Mời bạn bè").onClick.Invoke();
            Assert.That(panel.GetComponentsInChildren<RectTransform>().Any(r => r.name == "Room connection details"), Is.True);
            fake.Value = State(false);
            panel.Configure(fake);
            yield return null;
            Assert.That(Get("BẮT ĐẦU"), Is.Null);
            Assert.That(Get("Mời bạn bè"), Is.Null);
        }
        [UnityTest] public IEnumerator ReducedFlashesSuppressesBrightImpactButKeepsSmoke()
        {
            var go = new GameObject("Impact regression");
            var view = go.AddComponent<Saban.Combat.CombatFieldView>(); view.enabled = false;
            var type = typeof(Saban.Combat.CombatFieldView);
            type.GetField("effectsRoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(view, go.transform);
            var spawn = type.GetMethod("SpawnImpact", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            try
            {
                Saban.Core.PlayerInputGate.ReduceFlashes = false; spawn.Invoke(view, new object[] {Vector2.zero, 3f});
                Saban.Core.PlayerInputGate.ReduceFlashes = true; spawn.Invoke(view, new object[] {Vector2.one, 3f});
                var normal = go.transform.GetChild(0).GetComponentsInChildren<MeshRenderer>();
                var reduced = go.transform.GetChild(1).GetComponentsInChildren<MeshRenderer>();
                Assert.That(normal.Any(m => m.sharedMaterial.color.r > .8f), Is.True);
                Assert.That(reduced.Any(m => m.sharedMaterial.color.r > .8f), Is.False, "No bright burst with reduced flashes");
                Assert.That(reduced.Length, Is.GreaterThan(0), "Smoke remains visible");
            }
            finally { Object.Destroy(go); }
            yield return null;
        }
        [UnityTest] public IEnumerator ToggleLabelRowReceivesPointerRaycasts()
        {
            yield return SceneManager.LoadSceneAsync("DevNetwork"); yield return null;
            Object.FindAnyObjectByType<PlayerGuide>().Open(true); yield return null;
            foreach (var toggle in Object.FindObjectsByType<Toggle>())
            {
                var rect = (RectTransform)toggle.transform;
                var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
                var hits = new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) {position = point}, hits);
                Assert.That(hits.Count, Is.GreaterThan(0));
                Assert.That(ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject), Is.EqualTo(toggle.gameObject), "The label and whitespace must toggle, not just the small check box");
            }
        }
        [UnityTest] public IEnumerator SliderHandlesStayCentredAndInsideTrackAtEveryEndpoint()
        {
            yield return SceneManager.LoadSceneAsync("DevNetwork"); yield return null;
            Object.FindAnyObjectByType<PlayerGuide>().Open(true); yield return null;
            foreach (var slider in Object.FindObjectsByType<Slider>())
            foreach (float t in new[] {0f, .5f, 1f})
            {
                slider.normalizedValue = t; Canvas.ForceUpdateCanvases();
                var track = (RectTransform)slider.transform;
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(track, slider.handleRect);
                Assert.That(bounds.center.y, Is.EqualTo(track.rect.center.y).Within(.1f));
                Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(track.rect.xMin - .1f));
                Assert.That(bounds.max.x, Is.LessThanOrEqualTo(track.rect.xMax + .1f));
                Assert.That(slider.handleRect.rect.height, Is.EqualTo(30).Within(.1f));
            }
        }
        [UnityTest] public IEnumerator ModalOwnsFocusAndBackgroundNavigationCannotReachHost()
        {
            yield return SceneManager.LoadSceneAsync("DevNetwork");
            yield return null;
            var buttons = Object.FindObjectsByType<Button>();
            var help = buttons.Single(b => b.name == "Hướng dẫn");
            var host = buttons.Single(b => b.name == "Tạo phòng");
            var guide = Object.FindAnyObjectByType<PlayerGuide>();
            EventSystem.current.SetSelectedGameObject(help.gameObject);
            guide.Open(false);
            yield return null;
            var modal = Object.FindObjectsByType<RectTransform>().Single(r => r.name == "Modal backdrop");
            Assert.That(EventSystem.current.currentSelectedGameObject.transform.IsChildOf(modal), Is.True);
            Assert.That(host.IsInteractable(), Is.False);
            guide.Close();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(help.gameObject));
            Assert.That(host.IsInteractable(), Is.True);
        }

        [UnityTest] public IEnumerator ReplayClickReacquiresSamePointAfterUiModuleReset()
        {
            yield return SceneManager.LoadSceneAsync("DevNetwork"); yield return null;
            var module = EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            var mouse = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>("ReplayTest");
            var prior = module.actionsAsset.devices;
            var background = UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior;
            var editorInput = UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode;
            UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode =
                UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            UnityEngine.InputSystem.InputSystem.EnableDevice(mouse);
            var click = typeof(Saban.Networking.NetworkBootstrap).Assembly.GetType("Saban.Networking.FullMatchSmoke")
                .GetMethod("QueueStartClick", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            int clicks = 0;
            try
            {
                module.actionsAsset.devices = new UnityEngine.InputSystem.InputDevice[] { mouse };
                var button = Object.FindObjectsByType<Button>().Single(b => b.name == "Hướng dẫn");
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(() => clicks++);
                var rect = (RectTransform)button.transform;
                Canvas.ForceUpdateCanvases();
                Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
                for (int attempt = 1; attempt <= 2; attempt++)
                {
                    var gesture = (IEnumerator)click.Invoke(null, new object[] {mouse, point});
                    while (gesture.MoveNext())
                    {
                        yield return gesture.Current;
                    }
                    Assert.That(clicks, Is.EqualTo(attempt), $"click {attempt}: intended={point}, screen={Screen.width}x{Screen.height}, device={mouse.position.ReadValue()}, target={module.GetLastRaycastResult(mouse.deviceId).gameObject}");
                    // Lose only the module's cached pointer; leave the device at the previous click position.
                    // Re-enabling the actions would also resample the point, hiding the regression.
                    module.GetType().GetMethod("ResetPointers", System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.NonPublic).Invoke(module, null);
                    yield return null;
                }
            }
            finally
            {
                module.actionsAsset.devices = prior;
                UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = background;
                UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
            }
        }

        private static void Fits(TMP_Text text, float expectedSize)
        {
            Assert.That(text.gameObject.activeInHierarchy, Is.True, text.text);
            text.ForceMeshUpdate();
            Assert.That(text.fontSize, Is.EqualTo(expectedSize).Within(.1f), text.text);
            Assert.That(text.GetPreferredValues(text.text).x, Is.LessThanOrEqualTo(text.rectTransform.rect.width + .1f), text.text);
            Assert.That(text.isTextTruncated || text.isTextOverflowing, Is.False, text.text);
        }

        [UnityTest] public IEnumerator BattleCommandLabelsFitAfterUiScaleChangesDuringHudUse()
        {
            float old = PlayerPrefs.GetFloat("saban.ui.size", 1);
            yield return SceneManager.LoadSceneAsync("DevNetwork"); yield return null;
            var hud = Object.FindAnyObjectByType<NetworkCombatHud>();
            var source = hud.gameObject.AddComponent<FinalLayoutSource>();
            source.CurrentPhase = MatchPhase.Battle;
            hud.Configure(source, (TMP_FontAsset)typeof(NetworkCombatHud).GetField("font", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(hud));
            int oldDetails = PlayerPrefs.GetInt("saban.ui.mapDetails", 0);
            try
            {
                PlayerPrefs.SetFloat("saban.ui.size", 1.1f);
                PlayerPrefs.SetInt("saban.ui.mapDetails", 0);
                yield return new WaitForSecondsRealtime(.3f);
                var compactRoot = hud.transform.Find("Network combat HUD");
                Assert.That(compactRoot.Find("Điều khiển cơ bản").gameObject.activeInHierarchy, Is.True);
                Assert.That(compactRoot.Find("Phím điều khiển").gameObject.activeInHierarchy, Is.False);
                Assert.That(compactRoot.Find("Room actions").gameObject.activeInHierarchy, Is.False);
                Fits(compactRoot.Find("Điều khiển cơ bản").GetComponentInChildren<TMP_Text>(), 22);
                PlayerPrefs.SetInt("saban.ui.mapDetails", 1);
                string[] expected = {"WASD", "Di camera", "Cuộn", "Thu/phóng", "Trái", "Chọn / kéo khung", "Phải", "Đi/đánh", "Q", "Chọn hết", "F", "Nhìn tổ", "Ctrl + 1–6", "Lưu nhóm", "1–6", "Chọn nhóm", "Shift + phải", "Xếp lệnh", "G + phải", "Hộ tống quân mình"};
                foreach (float scale in new[] { 1f, 1.1f, 1f })
                {
                    PlayerPrefs.SetFloat("saban.ui.size", scale);
                    yield return new WaitForSecondsRealtime(.55f);
                    var root = (RectTransform)hud.transform.Find("Network combat HUD");
                    var commands = root.Find("Phím điều khiển");
                    var more = commands.Find("Phím nâng cao").GetComponent<Button>();
                    if (scale == 1f && !commands.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "Lưu nhóm"))
                    {
                        more.onClick.Invoke();
                        yield return new WaitForSecondsRealtime(.55f);
                    }
                    var labels = commands.GetComponentsInChildren<TMP_Text>();
                    foreach (var value in expected) Fits(labels.Single(t => t.text == value), 20 * scale);
                    var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, commands);
                    foreach (string name in new[] {"Room actions", "Tổ đang chọn"})
                        Assert.That(bounds.Intersects(RectTransformUtility.CalculateRelativeRectTransformBounds(root, root.Find(name))), Is.False, name);
                }
            }
            finally
            {
                PlayerPrefs.SetFloat("saban.ui.size", old);
                PlayerPrefs.SetInt("saban.ui.mapDetails", oldDetails);
            }
        }
        [UnityTest] public IEnumerator CtfScoreboardKeepsSixLongSharedPrefixNamesReadableAt110Percent()
        {
            float old = PlayerPrefs.GetFloat("saban.ui.size", 1);
            yield return SceneManager.LoadSceneAsync("DevNetwork"); yield return null;
            var hud = Object.FindAnyObjectByType<NetworkCombatHud>();
            var font = (TMP_FontAsset)typeof(NetworkCombatHud).GetField("font", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(hud);
            var game = new GameObject("CTF name regression");
            var ctf = game.AddComponent<CtfHud>();
            var source = game.AddComponent<CtfSourceFixture>();
            var names = Enumerable.Range(1, 6).Select(slot => slot == 1 ? "Nguyễn Trường Sơn 20" : $"Nguyễn Trường Sơ ({slot})").ToArray();
            source.Value = new CtfSnapshot(55, false, 3, names.Select((name, i) =>
                new CtfPlayerView(i + 1, name, Vector2.zero, Vector2.up, 1, i, i + 1, true, false)).ToArray(),
                System.Array.Empty<CtfFlagView>());
            int oldDetails = PlayerPrefs.GetInt("saban.ui.mapDetails", 0);
            try
            {
                PlayerPrefs.SetInt("saban.ui.mapDetails", 1);
                ctf.Configure(source, font);
                foreach (float scale in new[] {1f, 1.1f})
                {
                    PlayerPrefs.SetFloat("saban.ui.size", scale);
                    yield return new WaitForSecondsRealtime(.4f);
                    var labels = ctf.GetComponentsInChildren<TMP_Text>();
                    foreach (var name in names) Fits(labels.Single(t => t.text == name), 21 * scale);
                    Fits(labels.Single(t => t.text == "Phe Vàng"), 23 * scale);
                    Fits(labels.Single(t => t.text == "Đưa cờ về vùng của bạn"), 22 * scale);
                }
            }
            finally
            {
                PlayerPrefs.SetInt("saban.ui.mapDetails", oldDetails);
                PlayerPrefs.SetFloat("saban.ui.size", old);
            }
        }
        [UnityTest] public IEnumerator DraftTrackUsesDistinctFactionLabelsAndShowsFullRosterNamesAt110Percent()
        {
            float old = PlayerPrefs.GetFloat("saban.ui.size", 1);
            yield return SceneManager.LoadSceneAsync("DevNetwork"); yield return null;
            var panel = Object.FindAnyObjectByType<DraftPanel>();
            Assert.That(panel, Is.Not.Null);
            var game = new GameObject("Draft roster regression");
            var draft = game.AddComponent<DraftSourceFixture>();
            var lan = game.AddComponent<LanSessionSourceFixture>();
            var names = Enumerable.Range(1, 6).Select(slot => slot == 1 ? "Nguyễn Trường Sơn 20" : $"Nguyễn Trường Sơ ({slot})").ToArray();
            lan.Value = new LanSessionSnapshot(LanSessionStatus.Host, LanNotice.None, MatchPhase.Draft, 1, 0,
                1, 6, 0, true, false, 6, names.Select((name, i) => new LobbyPeerView(i + 1, name,
                    LobbyPeerState.Connected, true, i == 0, i == 0, -1)).ToArray(), true, false, false, false, "", 0, false);
            draft.Value = new DraftSnapshot(true, 1, 1, new[] {1, 2, 3, 4, 5, 6, 6, 5, 4, 3, 2, 1}, 0, 0, 30,
                new[] {0, 1, 2, 3, 4, 5, 6}, new int[7], new int[7], System.Array.Empty<DraftUnitView>());
            typeof(DraftPanel).GetField("source", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(panel, draft);
            typeof(DraftPanel).GetField("session", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(panel, lan);
            typeof(DraftPanel).GetMethod("Refresh", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(panel, null);
            try
            {
                foreach (float scale in new[] {1f, 1.1f})
                {
                    PlayerPrefs.SetFloat("saban.ui.size", scale);
                    yield return new WaitForSecondsRealtime(.4f);
                    var labels = panel.GetComponentsInChildren<TMP_Text>();
                    foreach (var name in names) Fits(labels.Single(t => t.text == name), 20 * scale);
                    var chips = panel.GetComponentsInChildren<RectTransform>().Where(t => t.name == "Turn chip").ToArray();
                    Assert.That(chips.Length, Is.EqualTo(12));
                    string[] factions = { "Phe Đỏ", "Phe Lam", "Phe Vàng", "Phe Lục", "Phe Tím", "Phe Xám" };
                    foreach (string faction in factions)
                        Fits(labels.Single(t => t.text == faction && t.transform.parent.name == "Tên " + faction), 20 * scale);
                    for (int i = 0; i < chips.Length; i++)
                    {
                        int slot = draft.Value.Turns[i];
                        var parts = chips[i].GetComponentsInChildren<TMP_Text>();
                        Fits(parts.Single(t => t.text == factions[slot - 1]), 20 * scale);
                        Fits(parts.Single(t => t.text == $"{slot} phiếu"), 20 * scale);
                    }
                }
            }
            finally { PlayerPrefs.SetFloat("saban.ui.size", old); }
        }
    }

    public sealed class CtfSourceFixture : CtfSessionSource
    {
        public CtfSnapshot Value { get; set; }
        public override CtfSnapshot Snapshot => Value;
        public override double Now => 0;
        public override bool IsLocalPractice => false;
        public override void Restart() { }
    }

    public sealed class DraftSourceFixture : DraftSource
    {
        public DraftSnapshot Value { get; set; }
        public override DraftSnapshot Snapshot => Value;
        public override double ServerTime => 0;
        public override void Buy(UnitKind kind) { }
        public override void Pass() { }
        public override void Return(int unitId) { }
    }

    public sealed class LanSessionSourceFixture : LanSessionSource
    {
        public LanSessionSnapshot Value { get; set; }
        public override event System.Action Changed { add { } remove { } }
        public override LanSessionSnapshot Snapshot => Value;
        public override double ServerTime => 0;
        public override string DisplayName { get; set; }
        public override void Host(string port) { }
        public (string address, string port) JoinRequest { get; private set; }
        public override void Join(string address, string port) { JoinRequest = (address, port); }
        public override void Leave() { }
        public override void SetReady(bool ready) { }
        public override void SelectCharacter(int character) { }
        public override void StartScene() { }
        public override void ReturnToLobby() { }
        public override void SendSample() { }
    }
}
