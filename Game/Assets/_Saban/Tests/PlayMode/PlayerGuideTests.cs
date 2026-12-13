using System.Collections;
using System.Linq;
using NUnit.Framework;
using Saban.UI;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Saban.Tests
{
    public sealed class PlayerGuideTests
    {
        [UnityTearDown]
        public IEnumerator CleanupScene()
        {
            var manager = Object.FindAnyObjectByType<Unity.Netcode.NetworkManager>();
            if (manager != null) { manager.Shutdown(); Object.Destroy(manager.gameObject); }
            yield return null;
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Bootstrap");
            yield return null;
        }
        [UnityTest]
        public IEnumerator GuideCanBeReopenedAndSettingsAreAvailableWithoutConsole()
        {
            var font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Saban/Art/Fonts/DevNetwork Vietnamese.asset");
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("DevNetwork");
            var panel = Object.FindAnyObjectByType<DevNetworkPanel>();
            var owner = panel.gameObject;
            yield return null;
            try
            {
                var buttons = owner.GetComponentsInChildren<Button>();
                var help = buttons.FirstOrDefault(b => b.name == "Hướng dẫn");
                Assert.That(help, Is.Not.Null, "Home must offer replayable onboarding");
                help.onClick.Invoke();
                yield return null;
                var labels = owner.GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text).ToArray();
                Assert.That(labels.Any(t => t.Contains("Nhặt cờ")), Is.True);
                Assert.That(labels.Any(t => t.Contains("Trả cờ")), Is.True);
                var close = owner.GetComponentsInChildren<Button>().Single(b => b.name == "Đóng");
                close.onClick.Invoke();
                help.onClick.Invoke();
                Assert.That(owner.GetComponentsInChildren<Button>().Any(b => b.name == "Sa bàn"), Is.True);
                close.onClick.Invoke();
                buttons.Single(b => b.name == "Cài đặt").onClick.Invoke();
                Assert.That(owner.GetComponentsInChildren<Slider>().Length, Is.EqualTo(2), "Volume and UI size");
                var toggles = owner.GetComponentsInChildren<Toggle>();
                Assert.That(toggles.Length, Is.EqualTo(3), "Motion, flashes and compact HUD preference");
                Assert.That(toggles.Any(t => t.name == "Hiện bảng và phím chi tiết trên sa bàn"));
                Assert.That(owner.GetComponentsInChildren<Button>().Any(b => b.name == "Hướng dẫn chơi"));
            }
            finally { owner.GetComponent<PlayerGuide>()?.Close(); }
        }
    }
}
