using System;
using System.IO;
using System.Linq;
using Saban.Ctf;
using Saban.Networking;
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
    /// Reproducible DevCTF assets for step 05: input actions, student and flag prefabs, the local scene and a
    /// Windows x64 Mono development build. Generate only creates what is missing; Regenerate rebuilds these five
    /// generated assets and nothing else.
    /// </summary>
    public static class CtfScaffold
    {
        public const string ScenePath = "Assets/_Saban/Scenes/DevCTF.unity";
        public const string ControlsPath = "Assets/_Saban/Settings/CtfControls.inputactions";
        public const string StudentPath = "Assets/_Saban/Prefabs/CtfStudent.prefab";
        public const string FlagPath = "Assets/_Saban/Prefabs/CtfFlag.prefab";
        /// <summary>Networked arena (step 06), loaded additively over DevNetwork by NGO scene management.</summary>
        public const string ArenaScenePath = "Assets/_Saban/Scenes/CtfArena.unity";
        /// <summary>Far from the lobby diorama at the origin, so the arena camera never sees it.</summary>
        public static readonly Vector3 ArenaOrigin = new Vector3(0, 0, 400);
        private const string FontPath = "Assets/_Saban/Art/Fonts/DevNetwork Vietnamese.asset";
        private const string MaterialPath = "Assets/_Saban/Art/Resources/SabanLit.mat";

        [MenuItem("Saban/CTF/Create missing DevCTF assets")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
                throw new InvalidOperationException("Save open scenes and stop Play mode first.");

            if (!File.Exists(ControlsPath))
                CreateControls();
            if (!File.Exists(StudentPath))
                CreateStudent();
            if (!File.Exists(FlagPath))
                CreateFlag();
            if (!File.Exists(ScenePath))
                CreateScene(ScenePath, Populate);
            if (!File.Exists(ArenaScenePath))
                CreateScene(ArenaScenePath, PopulateArena);

            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Where(scene => scene.path != ScenePath && scene.path != ArenaScenePath)
                .Concat(new[] { new EditorBuildSettingsScene(ScenePath, true),
                    new EditorBuildSettingsScene(ArenaScenePath, true) }).ToArray();
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Saban/CTF/Regenerate DevCTF assets")]
        public static void Regenerate()
        {
            foreach (string path in new[] { ScenePath, ArenaScenePath, StudentPath, FlagPath, ControlsPath })
                if (File.Exists(path) && !AssetDatabase.DeleteAsset(path))
                    throw new IOException("Could not delete " + path);
            Generate();
        }

        public static void Validate()
        {
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            InputActionMap map = controls != null ? controls.FindActionMap(LocalCtfSession.MapName) : null;
            Require(map != null && new[] { "Move", "Pickup", "Tag", "SwitchPlayer", "Restart" }
                .All(action => map.FindAction(action) != null), "CTF input actions are incomplete.");
            Require(AssetDatabase.LoadAssetAtPath<CtfAvatarView>(StudentPath) != null, "Missing student prefab.");
            Require(AssetDatabase.LoadAssetAtPath<CtfFlagModel>(FlagPath) != null, "Missing flag prefab.");
            Require(EditorBuildSettings.scenes.Any(scene => scene.path == ScenePath && scene.enabled),
                "DevCTF is not in the build list.");
            Require(EditorBuildSettings.scenes.Any(scene => scene.path == ArenaScenePath && scene.enabled),
                "CtfArena is not in the build list.");
            Require(Path.GetFileNameWithoutExtension(ArenaScenePath) == NetworkBootstrap.ArenaScene,
                "CtfArena scene name differs from NetworkBootstrap.ArenaScene.");
            Debug.Log("[Saban CTF] DevCTF assets valid.");
        }

        public static void BuildDevCtf()
        {
            Generate();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
                throw new InvalidOperationException("DevCTF build requires Windows x64 and Mono.");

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
                throw new InvalidOperationException($"DevCTF build {report.summary.result}.");
            Debug.Log($"[Saban CTF] Windows x64 Mono DevCTF build {report.summary.result}; {report.summary.totalSize} bytes");
        }

        private static void CreateControls()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            try
            {
                InputActionMap map = asset.AddActionMap(LocalCtfSession.MapName);
                InputAction move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
                move.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
                move.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                    .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
                move.AddBinding("<Gamepad>/leftStick");
                map.AddAction("Pickup", InputActionType.Button, "<Keyboard>/e").AddBinding("<Gamepad>/buttonSouth");
                map.AddAction("Tag", InputActionType.Button, "<Keyboard>/f").AddBinding("<Gamepad>/buttonWest");
                map.AddAction("SwitchPlayer", InputActionType.Button, "<Keyboard>/tab");
                map.AddAction("Restart", InputActionType.Button, "<Keyboard>/r");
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

        private static void CreateStudent()
        {
            var root = new GameObject("CtfStudent");
            try
            {
                var figure = Child("Figure", root.transform, Vector3.zero);
                var socket = Child("Carry socket", figure, new Vector3(.12f, .45f, -.2f));
                var marker = Child("Local marker", root.transform, new Vector3(0, 1.62f, 0));

                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "Faction ring";
                UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
                ring.transform.SetParent(root.transform, false);
                ring.transform.localPosition = new Vector3(0, .015f, 0);
                ring.transform.localScale = new Vector3(.8f, .02f, .8f);
                var renderer = ring.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = LoadMaterial();
                renderer.shadowCastingMode = ShadowCastingMode.Off;

                var view = root.AddComponent<CtfAvatarView>();
                var serialized = new SerializedObject(view);
                serialized.FindProperty("figureRoot").objectReferenceValue = figure;
                serialized.FindProperty("ring").objectReferenceValue = renderer;
                serialized.FindProperty("carrySocket").objectReferenceValue = socket;
                serialized.FindProperty("localMarker").objectReferenceValue = marker;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Directory.CreateDirectory(Path.GetDirectoryName(StudentPath));
                Require(PrefabUtility.SaveAsPrefabAsset(root, StudentPath) != null, "Could not save " + StudentPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void CreateFlag()
        {
            var root = new GameObject("CtfFlag");
            try
            {
                var model = Child("Model", root.transform, Vector3.zero);
                var cloth = Child("Cloth", model, new Vector3(0, .88f, 0));
                var view = root.AddComponent<CtfFlagModel>();
                var serialized = new SerializedObject(view);
                serialized.FindProperty("model").objectReferenceValue = model;
                serialized.FindProperty("cloth").objectReferenceValue = cloth;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Require(PrefabUtility.SaveAsPrefabAsset(root, FlagPath) != null, "Could not save " + FlagPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void CreateScene(string path,
            Action<InputActionAsset, CtfAvatarView, CtfFlagModel, TMP_FontAsset> populate)
        {
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            var student = AssetDatabase.LoadAssetAtPath<CtfAvatarView>(StudentPath);
            var flag = AssetDatabase.LoadAssetAtPath<CtfFlagModel>(FlagPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Require(controls != null && student != null && flag != null, "Create CTF controls and prefabs first.");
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
                populate(controls, student, flag, font);
                Require(EditorSceneManager.SaveScene(scene, path), "Could not save " + path);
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

        private static void Populate(InputActionAsset controls, CtfAvatarView student, CtfFlagModel flag, TMP_FontAsset font)
        {
            var sessionObject = new GameObject("DevCTF Session");
            var session = sessionObject.AddComponent<LocalCtfSession>();
            session.Configure(controls, 4);
            sessionObject.AddComponent<CtfReviewDriver>().Configure(session);

            var arena = new GameObject("Arena").AddComponent<CtfArenaView>();
            arena.Configure(session, student, flag);

            var cameraObject = new GameObject("CTF Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.58f, 0.77f, 0.75f);
            camera.fieldOfView = 38;
            camera.nearClipPlane = .3f;
            camera.farClipPlane = 120;
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraObject.AddComponent<CtfCameraRig>().Configure(session);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .95f, .85f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .55f;
            sun.transform.rotation = Quaternion.Euler(56, -38, 0);
            var fill = new GameObject("Cool fill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(.72f, .87f, 1f);
            fill.intensity = .35f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(33, 140, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.71f, .82f, .92f);
            RenderSettings.ambientEquatorColor = new Color(.57f, .66f, .62f);
            RenderSettings.ambientGroundColor = new Color(.37f, .34f, .26f);

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            // Assign serialized fields directly; CtfHud.Configure would build its canvas in the saved scene.
            var hud = new GameObject("CTF HUD").AddComponent<CtfHud>();
            var serialized = new SerializedObject(hud);
            serialized.FindProperty("source").objectReferenceValue = session;
            serialized.FindProperty("font").objectReferenceValue = font;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The arena holds no NetworkObject: the server state lives on DevNetwork's "LAN State". Lights and ambient
        /// come from the DevNetwork scene; the camera draws over the lobby diorama camera (depth 5).
        /// </summary>
        private static void PopulateArena(InputActionAsset controls, CtfAvatarView student, CtfFlagModel flag,
            TMP_FontAsset font)
        {
            var root = new GameObject("CTF Arena Root").transform;
            root.position = ArenaOrigin;

            var source = new GameObject("CTF Network Input").AddComponent<NetworkCtfSource>();
            source.transform.SetParent(root, false);
            source.Configure(controls);

            var arena = new GameObject("Arena").AddComponent<CtfArenaView>();
            arena.transform.SetParent(root, false);
            arena.Configure(source, student, flag);

            var cameraObject = new GameObject("CTF Camera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.58f, 0.77f, 0.75f);
            camera.fieldOfView = 38;
            camera.nearClipPlane = .3f;
            camera.farClipPlane = 120;
            camera.depth = 10;
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraObject.AddComponent<CtfCameraRig>().Configure(source, root);

            var hud = new GameObject("CTF HUD").AddComponent<CtfHud>();
            var serialized = new SerializedObject(hud);
            serialized.FindProperty("source").objectReferenceValue = source;
            serialized.FindProperty("font").objectReferenceValue = font;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Child(string name, Transform parent, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static Material LoadMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Require(material != null, "Missing " + MaterialPath + "; run the network scaffold first.");
            return material;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
