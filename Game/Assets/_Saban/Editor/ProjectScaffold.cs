using System;
using System.IO;
using System.Linq;
using Saban.Bootstrap;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Saban.Editor
{
    /// <summary>Creates missing starter assets; existing scenes and prefabs are preserved.</summary>
    public static class ProjectScaffold
    {
        public const string BootstrapPath = "Assets/_Saban/Scenes/Bootstrap.unity";
        public const string SandboxPath = "Assets/_Saban/Scenes/DevSandbox.unity";
        private const string BootstrapPrefabPath = "Assets/_Saban/Prefabs/Bootstrap.prefab";

        private static readonly string[] Folders =
        {
            "Scripts/Core", "Scripts/Networking", "Scripts/Minigames/CaptureTheFlag",
            "Scripts/Combat", "Scripts/Maps", "Scripts/UI", "Tests/EditMode",
            "Tests/PlayMode", "Scenes", "Prefabs", "Settings", "Art/Placeholders"
        };

        [MenuItem("Saban/Project/Create missing starter assets")]
        public static void Generate()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play mode first.");
            Require(!Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty),
                "Save open scenes before generating starter assets.");

            foreach (string folder in Folders)
            {
                Directory.CreateDirectory("Assets/_Saban/" + folder);
            }

            AssetDatabase.Refresh();
            ConfigureTarget();
            ImportTextResources();
            CreateBootstrapPrefab();
            CreateSceneIfMissing(BootstrapPath, scene =>
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BootstrapPrefabPath);
                PrefabUtility.InstantiatePrefab(prefab, scene);
            });
            CreateSceneIfMissing(SandboxPath, CreateSandbox);

            var requiredScenes = new[]
            {
                new EditorBuildSettingsScene(BootstrapPath, true),
                new EditorBuildSettingsScene(SandboxPath, true)
            };
            EditorBuildSettings.scenes = requiredScenes.Concat(EditorBuildSettings.scenes
                .Where(scene => scene.path != BootstrapPath && scene.path != SandboxPath)).ToArray();
            AssetDatabase.SaveAssets();
            Validate();
        }

        private static void ConfigureTarget()
        {
            Require(Application.unityVersion == "6000.7.0f1", "Use the locked Unity 6000.7.0f1 editor.");
            Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,
                BuildTarget.StandaloneWindows64), "Windows build support is missing.");
            Require(EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone,
                BuildTarget.StandaloneWindows64), "Could not activate Windows x86_64.");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.runInBackground = true;
            PlayerSettings.companyName = "Saban";
            PlayerSettings.productName = "Sa ban tuoi tho";
            PlayerSettings.bundleVersion = "0.1.0";
            EditorSettings.serializationMode = SerializationMode.ForceText;
            // Domain reload keeps scene/session state predictable during development.
            EditorSettings.enterPlayModeOptionsEnabled = false;
        }

        private static void ImportTextResources()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length != 0)
            {
                return;
            }

            PackageInfo package = PackageInfo.FindForAssembly(typeof(TMP_Settings).Assembly);
            string resources = Path.Combine(package.resolvedPath,
                "Package Resources", "TMP Essential Resources.unitypackage");
            Require(File.Exists(resources), "TMP Essential Resources could not be located.");
            AssetDatabase.ImportPackage(resources, false);
        }

        private static void CreateBootstrapPrefab()
        {
            if (File.Exists(BootstrapPrefabPath))
            {
                return;
            }

            var bootstrap = new GameObject("Bootstrap", typeof(SceneBootstrap));
            try
            {
                PrefabUtility.SaveAsPrefabAsset(bootstrap, BootstrapPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(bootstrap);
            }
        }

        private static void CreateSceneIfMissing(string path, Action<Scene> populate)
        {
            if (File.Exists(path))
            {
                return;
            }

            Scene previous = SceneManager.GetActiveScene();
            bool emptyStartupScene = SceneManager.sceneCount == 1 && string.IsNullOrEmpty(previous.path)
                && previous.GetRootGameObjects().Length == 0;
            Require(emptyStartupScene || !string.IsNullOrEmpty(previous.path),
                "Save the untitled scene before generating starter assets.");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                emptyStartupScene ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                populate(scene);
                Require(EditorSceneManager.SaveScene(scene, path), "Could not save " + path);
            }
            finally
            {
                if (SceneManager.sceneCount > 1)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
                if (previous.IsValid() && previous.isLoaded)
                {
                    SceneManager.SetActiveScene(previous);
                }
            }
        }

        private static void CreateSandbox(Scene scene)
        {
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener),
                typeof(UniversalAdditionalCameraData));
            camera.tag = "MainCamera";
            camera.transform.SetPositionAndRotation(new Vector3(0f, 14f, -12f), Quaternion.Euler(48f, 0f, 0f));
            camera.GetComponent<Camera>().backgroundColor = new Color(0.12f, 0.18f, 0.22f);

            var light = new GameObject("Sun", typeof(Light));
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            light.GetComponent<Light>().type = LightType.Directional;
            light.GetComponent<Light>().intensity = 1.5f;

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(2f, 1f, 2f);
            const string materialPath = "Assets/_Saban/Art/Placeholders/SandboxFloor.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                Require(shader != null, "URP Lit shader is unavailable.");
                material = new Material(shader) { color = new Color(0.34f, 0.43f, 0.29f) };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            floor.GetComponent<Renderer>().sharedMaterial = material;

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var canvasObject = new GameObject("Sandbox HUD", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            var titleObject = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObject.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = titleObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -32f);
            rect.sizeDelta = new Vector2(-64f, 64f);
            TextMeshProUGUI title = titleObject.GetComponent<TextMeshProUGUI>();
            title.text = "Sa ban tuoi tho | Dev Sandbox";
            title.fontSize = 32f;
            title.raycastTarget = false;
        }

        [MenuItem("Saban/Project/Validate target and starter assets")]
        public static void Validate()
        {
            Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64,
                "Active build target must be Windows x86_64.");
            Require(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) ==
                ScriptingImplementation.Mono2x, "Standalone scripting backend must be Mono.");
            Require(PlayerSettings.GetApiCompatibilityLevel(NamedBuildTarget.Standalone) ==
                ApiCompatibilityLevel.NET_Standard, "API compatibility must be .NET Standard 2.1.");
            Require(PlayerSettings.runInBackground, "Run In Background must be enabled.");
            Require((QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline)
                is UniversalRenderPipelineAsset,
                "A URP pipeline asset must be assigned.");
            Require(AssetDatabase.LoadAssetAtPath<GameObject>(BootstrapPrefabPath) != null,
                "Bootstrap prefab is missing.");
            foreach (string path in new[] { BootstrapPath, SandboxPath })
            {
                Require(EditorBuildSettings.scenes.Any(entry => entry.path == path && entry.enabled),
                    "Required build scene is disabled or missing: " + path);
                ValidateScene(path);
            }
            Debug.Log("SABAN_SETUP_PASS Unity=" + Application.unityVersion +
                " Target=StandaloneWindows64 Backend=Mono API=NET_Standard RunInBackground=true");
        }

        private static void ValidateScene(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool alreadyOpen = scene.IsValid() && scene.isLoaded;
            if (!alreadyOpen)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }
            try
            {
                Component[] components = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Component>(true)).ToArray();
                Require(components.All(component => component != null), "Missing script in " + path);
                if (path == BootstrapPath)
                {
                    Require(components.OfType<SceneBootstrap>().Count() == 1,
                        "Bootstrap must contain exactly one SceneBootstrap.");
                }
                else
                {
                    Require(components.OfType<Camera>().Count() == 1, "Sandbox must have one camera.");
                    Require(components.OfType<EventSystem>().Count() == 1, "Sandbox must have one EventSystem.");
                    Require(components.OfType<InputSystemUIInputModule>().Count() == 1,
                        "Sandbox must use the Input System UI module.");
                    Require(components.OfType<Renderer>().All(renderer => renderer.sharedMaterial != null),
                        "A renderer has no material in " + path);
                }
            }
            finally
            {
                if (!alreadyOpen)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
