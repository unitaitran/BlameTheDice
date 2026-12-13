using System;
using System.IO;
using System.Linq;
using Saban.Combat;
using Saban.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Saban.Editor
{
    /// <summary>
    /// Reproducible DevCombat assets for step 08: combat input actions, the line material, the squad prefab, the
    /// local two-side scene and a Windows x64 Mono development build. Generate only creates what is missing;
    /// Regenerate rebuilds these generated assets and nothing else.
    /// </summary>
    public static class CombatScaffold
    {
        public const string ScenePath = "Assets/_Saban/Scenes/DevCombat.unity";
        public const string ControlsPath = "Assets/_Saban/Settings/CombatControls.inputactions";
        public const string SquadPath = "Assets/_Saban/Prefabs/CombatSquad.prefab";
        public const string LinePath = "Assets/_Saban/Art/Resources/SabanLine.mat";
        private const string FontPath = "Assets/_Saban/Art/Fonts/DevNetwork Vietnamese.asset";

        private static readonly string[] Actions =
        {
            "Point", "Select", "Command", "Hold", "Retreat", "SwitchSide", "StartBattle", "NextRound", "RevealAll",
            "SelectAll", "Pan", "Zoom"
        };

        [MenuItem("Saban/Combat/Create missing DevCombat assets")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
                throw new InvalidOperationException("Save open scenes and stop Play mode first.");

            if (!File.Exists(ControlsPath))
                CreateControls();
            if (!File.Exists(LinePath))
                CreateLineMaterial();
            if (!File.Exists(SquadPath))
                CreateSquad();
            if (!File.Exists(ScenePath))
                CreateScene();

            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Where(scene => scene.path != ScenePath)
                .Concat(new[] { new EditorBuildSettingsScene(ScenePath, true) }).ToArray();
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Saban/Combat/Regenerate DevCombat assets")]
        public static void Regenerate()
        {
            foreach (string path in new[] { ScenePath, SquadPath, ControlsPath, LinePath })
                if (File.Exists(path) && !AssetDatabase.DeleteAsset(path))
                    throw new IOException("Could not delete " + path);
            Generate();
        }

        public static void Validate()
        {
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            InputActionMap map = controls != null ? controls.FindActionMap(LocalCombatSession.MapName) : null;
            Require(map != null && Actions.All(action => map.FindAction(action) != null), "Combat input actions are incomplete.");
            Require(AssetDatabase.LoadAssetAtPath<SquadView>(SquadPath) != null, "Missing squad prefab.");
            Require(AssetDatabase.LoadAssetAtPath<Material>(LinePath) != null, "Missing line material.");
            Require(EditorBuildSettings.scenes.Any(scene => scene.path == ScenePath && scene.enabled),
                "DevCombat is not in the build list.");
            Debug.Log("[Saban Combat] DevCombat assets valid.");
        }

        public static void BuildDevCombat()
        {
            Generate();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
                throw new InvalidOperationException("DevCombat build requires Windows x64 and Mono.");

            string[] args = Environment.GetCommandLineArgs();
            int outputArg = Array.IndexOf(args, "-saban-output");
            if (outputArg < 0 || outputArg + 1 >= args.Length)
                throw new ArgumentException("Provide -saban-output with an explicit .exe path.");

            string output = Path.GetFullPath(args[outputArg + 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"DevCombat build {report.summary.result}.");
            Debug.Log($"[Saban Combat] Windows x64 Mono DevCombat build {report.summary.result}; {report.summary.totalSize} bytes");
        }

        private static void CreateControls()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            try
            {
                InputActionMap map = asset.AddActionMap(LocalCombatSession.MapName);
                map.AddAction("Point", InputActionType.Value, "<Pointer>/position", expectedControlLayout: "Vector2");
                map.AddAction("Select", InputActionType.Button, "<Mouse>/leftButton");
                map.AddAction("Command", InputActionType.Button, "<Mouse>/rightButton");
                map.AddAction("Hold", InputActionType.Button, "<Keyboard>/h");
                map.AddAction("Retreat", InputActionType.Button, "<Keyboard>/r");
                map.AddAction("SwitchSide", InputActionType.Button, "<Keyboard>/tab");
                map.AddAction("StartBattle", InputActionType.Button, "<Keyboard>/space");
                map.AddAction("NextRound", InputActionType.Button, "<Keyboard>/n");
                map.AddAction("RevealAll", InputActionType.Button, "<Keyboard>/v");
                map.AddAction("SelectAll", InputActionType.Button, "<Keyboard>/q");
                InputAction pan = map.AddAction("Pan", InputActionType.Value, expectedControlLayout: "Vector2");
                pan.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
                pan.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                    .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
                map.AddAction("Zoom", InputActionType.Value, "<Mouse>/scroll/y", expectedControlLayout: "Axis");
                Directory.CreateDirectory(Path.GetDirectoryName(ControlsPath));
                File.WriteAllText(ControlsPath, asset.ToJson());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
            AssetDatabase.ImportAsset(ControlsPath, ImportAssetOptions.ForceSynchronousImport);
            Require(AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath) != null, "Input actions did not import.");
        }

        /// <summary>Vertex-coloured unlit material for LineRenderers; in Resources so its shader ships in builds.</summary>
        private static void CreateLineMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            Require(shader != null, "Sprites/Default shader not found.");
            Directory.CreateDirectory(Path.GetDirectoryName(LinePath));
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(new Material(shader) { name = "SabanLine" }, LinePath);
            AssetDatabase.SaveAssets();
        }

        private static void CreateSquad()
        {
            var root = new GameObject("CombatSquad");
            try
            {
                var figures = new GameObject("Figures").transform;
                figures.SetParent(root.transform, false);
                var bars = new GameObject("Bars").transform;
                bars.SetParent(root.transform, false);
                bars.localPosition = new Vector3(0, 1.25f, 0);
                var view = root.AddComponent<SquadView>();
                var serialized = new SerializedObject(view);
                serialized.FindProperty("figures").objectReferenceValue = figures;
                serialized.FindProperty("bars").objectReferenceValue = bars;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Directory.CreateDirectory(Path.GetDirectoryName(SquadPath));
                Require(PrefabUtility.SaveAsPrefabAsset(root, SquadPath) != null, "Could not save " + SquadPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void CreateScene()
        {
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            var squad = AssetDatabase.LoadAssetAtPath<SquadView>(SquadPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Require(controls != null && squad != null, "Create combat controls and the squad prefab first.");
            Require(font != null, "Missing Vietnamese font; run Saban/Network/Create missing DevNetwork scenes first.");

            Scene previous = SceneManager.GetActiveScene();
            bool emptyStartup = SceneManager.sceneCount == 1 && string.IsNullOrEmpty(previous.path) &&
                previous.GetRootGameObjects().Length == 0;
            Require(emptyStartup || !string.IsNullOrEmpty(previous.path), "Save the untitled scene first.");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                emptyStartup ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                Populate(controls, squad, font);
                Require(EditorSceneManager.SaveScene(scene, ScenePath), "Could not save " + ScenePath);
            }
            finally
            {
                if (!emptyStartup)
                {
                    SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void Populate(InputActionAsset controls, SquadView squad, TMP_FontAsset font)
        {
            // Assign serialized fields only: the components build their objects at runtime, not in the saved scene.
            var sessionObject = new GameObject("DevCombat Session");
            sessionObject.SetActive(false);
            var session = sessionObject.AddComponent<LocalCombatSession>();
            session.Configure(controls, 2);

            var field = new GameObject("Field").AddComponent<CombatFieldView>();
            field.Configure(session, squad);

            var cameraObject = new GameObject("Combat Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.42f, 0.55f, 0.56f);
            camera.fieldOfView = 40;
            camera.nearClipPlane = .3f;
            camera.farClipPlane = 220;
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rig = cameraObject.AddComponent<CombatCamera>();
            rig.Configure(session);

            var driver = sessionObject.AddComponent<CombatReviewDriver>();
            driver.Configure(session, rig);
            sessionObject.SetActive(true);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .95f, .86f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .5f;
            sun.transform.rotation = Quaternion.Euler(58, -32, 0);
            var fill = new GameObject("Cool fill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(.72f, .87f, 1f);
            fill.intensity = .35f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(33, 140, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.72f, .80f, .88f);
            RenderSettings.ambientEquatorColor = new Color(.58f, .62f, .60f);
            RenderSettings.ambientGroundColor = new Color(.36f, .34f, .30f);

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var hud = new GameObject("Combat HUD").AddComponent<CombatHud>();
            hud.Configure(session, font);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
