using System.Collections;
using NUnit.Framework;
using Saban.Bootstrap;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Saban.Tests
{
    public sealed class BootstrapSceneTests
    {
        [UnityTest]
        public IEnumerator BootstrapLoadsOneSandboxAndKeepsItsOwnSceneAlive()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!SceneManager.GetSceneByName("DevSandbox").isLoaded &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            yield return null;

            Assert.That(SceneManager.GetSceneByName("DevSandbox").isLoaded, Is.True);
            Assert.That(SceneManager.GetSceneByName("Bootstrap").isLoaded, Is.True);
            Assert.That(Object.FindObjectsByType<SceneBootstrap>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<InputSystemUIInputModule>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
