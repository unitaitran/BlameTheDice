using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Saban.Bootstrap
{
    /// <summary>Loads the initial view while keeping the bootstrap scene alive.</summary>
    public sealed class SceneBootstrap : MonoBehaviour
    {
        private const string InitialScene = "DevSandbox";

        private IEnumerator Start()
        {
            if (!SceneManager.GetSceneByName(InitialScene).isLoaded)
            {
                yield return SceneManager.LoadSceneAsync(InitialScene, LoadSceneMode.Additive);
            }

            SceneManager.SetActiveScene(SceneManager.GetSceneByName(InitialScene));
        }
    }
}
