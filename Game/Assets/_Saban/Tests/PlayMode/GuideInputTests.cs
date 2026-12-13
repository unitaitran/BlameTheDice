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
    public sealed class GuideInputTests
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
        public IEnumerator OpenGuideBlocksGameplayInputAndHasVietnameseGlyphs()
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("DevNetwork");
            yield return null;
            var panel = Object.FindAnyObjectByType<DevNetworkPanel>();
            var help = panel.GetComponentsInChildren<Button>().Single(b => b.name == "Hướng dẫn");
            help.onClick.Invoke();
            yield return null;
            var gate = typeof(Saban.Core.MatchRules).Assembly.GetType("Saban.Core.PlayerInputGate");
            Assert.That(gate, Is.Not.Null, "Shared input gate must exist across assemblies");
            var blocked = gate.GetProperty("Blocked");
            Assert.That(blocked.GetValue(null), Is.True, "Opening UI must not leak E/F/WASD into gameplay");
            foreach (var label in panel.GetComponentsInChildren<TextMeshProUGUI>())
                foreach (char c in label.text.Where(c => !char.IsWhiteSpace(c)))
                    Assert.That(label.font.HasCharacter(c, true), Is.True, "Missing glyph " + c);
            panel.GetComponentsInChildren<Button>().Single(b => b.name == "Đóng").onClick.Invoke();
            Assert.That(blocked.GetValue(null), Is.False);
        }
    }
}
