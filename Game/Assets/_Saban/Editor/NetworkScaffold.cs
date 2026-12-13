using System;
using System.IO;
using System.Linq;
using Saban.Networking;
using Saban.Combat;
using UnityEngine.InputSystem;
using Saban.UI;
using TMPro;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace Saban.Editor
{
    public static class NetworkScaffold
    {
        public const string NetworkScenePath = "Assets/_Saban/Scenes/DevNetwork.unity";
        public const string MatchScenePath = "Assets/_Saban/Scenes/DevNetworkMatch.unity";
        private const string FontPath = "Assets/_Saban/Art/Fonts/DevNetwork Vietnamese.asset";
        private const string VisualMaterialPath = "Assets/_Saban/Art/Resources/SabanLit.mat";

        [MenuItem("Saban/Network/Create missing DevNetwork scenes")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
                throw new InvalidOperationException("Save open scenes and stop Play mode first.");

            EnsureVisualMaterial();
            TMP_FontAsset font = GetNetworkFont();
            GenerateIfMissing(NetworkScenePath, () => CreateNetworkScene(font));
            GenerateIfMissing(MatchScenePath, CreateMatchScene);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Where(scene => scene.path != NetworkScenePath && scene.path != MatchScenePath)
                .Concat(new[] { new EditorBuildSettingsScene(NetworkScenePath, true),
                    new EditorBuildSettingsScene(MatchScenePath, true) }).ToArray();
            AssetDatabase.SaveAssets();
            CtfScaffold.Generate();
            CombatScaffold.Generate();
            EnsureCtfState();
        }

        /// <summary>
        /// Step 06: DevNetwork predates the CTF state. Adds CtfNetworkState to the in-scene "LAN State" object and
        /// wires it both ways, leaving everything else in the scene untouched. Idempotent.
        /// </summary>
        private static void EnsureCtfState()
        {
            Scene scene = SceneManager.GetSceneByPath(NetworkScenePath);
            bool opened = !scene.isLoaded;
            if (opened)
                scene = EditorSceneManager.OpenScene(NetworkScenePath, OpenSceneMode.Additive);
            try
            {
                NetworkBootstrap bootstrap = scene.GetRootGameObjects()
                    .Select(root => root.GetComponentInChildren<NetworkBootstrap>(true)).FirstOrDefault(found => found);
                DevSessionState state = scene.GetRootGameObjects()
                    .Select(root => root.GetComponentInChildren<DevSessionState>(true)).FirstOrDefault(found => found);
                if (bootstrap == null || state == null)
                    throw new InvalidOperationException("DevNetwork lacks NetworkBootstrap or LAN State.");

                bool changed = false;
                CtfNetworkState ctf = state.GetComponent<CtfNetworkState>();
                if (ctf == null)
                {
                    ctf = state.gameObject.AddComponent<CtfNetworkState>();
                    changed = true;
                }
                var ctfFields = new SerializedObject(ctf);
                SerializedProperty back = ctfFields.FindProperty("bootstrap");
                if (back.objectReferenceValue != bootstrap)
                {
                    back.objectReferenceValue = bootstrap;
                    ctfFields.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
                var bootstrapFields = new SerializedObject(bootstrap);
                SerializedProperty forward = bootstrapFields.FindProperty("ctf");
                if (forward.objectReferenceValue != ctf)
                {
                    forward.objectReferenceValue = ctf;
                    bootstrapFields.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
                changed |= EnsureDraft(scene, bootstrap, state);
                changed |= EnsureCombat(scene, bootstrap, state);
                if (changed && !EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save " + NetworkScenePath);
                Debug.Log($"[Saban LAN] CTF and Draft state {(changed ? "added to" : "already in")} DevNetwork.");
            }
            finally
            {
                if (opened && SceneManager.sceneCount > 1)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>
        /// Step 07: DraftNetworkState on "LAN State", NetworkDraftSource next to the bootstrap and a "Draft Panel"
        /// UI object, all wired through serialized fields. Returns true if anything was added or rewired.
        /// </summary>
        private static bool EnsureDraft(Scene scene, NetworkBootstrap bootstrap, DevSessionState state)
        {
            bool changed = false;
            DraftNetworkState draft = state.GetComponent<DraftNetworkState>();
            if (draft == null)
            {
                draft = state.gameObject.AddComponent<DraftNetworkState>();
                changed = true;
            }
            changed |= SetReference(draft, "bootstrap", bootstrap);
            changed |= SetReference(bootstrap, "draft", draft);

            NetworkDraftSource source = bootstrap.GetComponent<NetworkDraftSource>();
            if (source == null)
            {
                source = bootstrap.gameObject.AddComponent<NetworkDraftSource>();
                changed = true;
            }
            changed |= SetReference(source, "bootstrap", bootstrap);
            changed |= SetReference(source, "state", draft);

            DraftPanel panel = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<DraftPanel>(true))
                .FirstOrDefault(found => found);
            if (panel == null)
            {
                var holder = new GameObject("Draft Panel");
                SceneManager.MoveGameObjectToScene(holder, scene);
                panel = holder.AddComponent<DraftPanel>();
                changed = true;
            }
            changed |= SetReference(panel, "source", source);
            changed |= SetReference(panel, "session", bootstrap);
            changed |= SetReference(panel, "font", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath));
            return changed;
        }

        private static bool EnsureCombat(Scene scene, NetworkBootstrap bootstrap, DevSessionState state)
        {
            bool changed = false;
            CombatNetworkState network = state.GetComponent<CombatNetworkState>();
            if (network == null)
            {
                network = state.gameObject.AddComponent<CombatNetworkState>();
                changed = true;
            }

            NetworkCombatSource source = bootstrap.GetComponent<NetworkCombatSource>();
            if (source == null)
            {
                source = bootstrap.gameObject.AddComponent<NetworkCombatSource>();
                changed = true;
            }
            changed |= SetReference(network, "bootstrap", bootstrap);
            changed |= SetReference(bootstrap, "combat", network);
            changed |= SetReference(source, "bootstrap", bootstrap);
            changed |= SetReference(source, "state", network);
            changed |= SetReference(source, "controls", AssetDatabase.LoadAssetAtPath<InputActionAsset>(CombatScaffold.ControlsPath));
            changed |= SetReference(source, "squadPrefab", AssetDatabase.LoadAssetAtPath<SquadView>(CombatScaffold.SquadPath));

            DevNetworkPanel panel = scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<DevNetworkPanel>(true)).Single(p => p != null);
            changed |= SetReference(panel, "combatHudSource", source);
            NetworkCombatHud hud = scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<NetworkCombatHud>(true)).FirstOrDefault(p => p != null);
            if (hud == null)
            {
                var holder = new GameObject("LAN Combat HUD");
                SceneManager.MoveGameObjectToScene(holder, scene);
                hud = holder.AddComponent<NetworkCombatHud>();
                changed = true;
            }
            changed |= SetReference(hud, "source", source);
            changed |= SetReference(hud, "font", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath));
            return changed;
        }

        private static bool SetReference(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
                throw new InvalidOperationException($"{target.GetType().Name} has no field '{field}'.");
            if (property.objectReferenceValue == value)
                return false;
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        public static void BuildSmoke()
        {
            Generate();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
                throw new InvalidOperationException("Smoke build requires Windows x64 and Mono.");

            // The game opens full screen at the desktop resolution; DevNetworkPanel also enforces it at start.
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;

            string[] args = Environment.GetCommandLineArgs();
            int outputArg = Array.IndexOf(args, "-saban-output");
            if (outputArg < 0 || outputArg + 1 >= args.Length)
                throw new ArgumentException("Provide -saban-output with an explicit .exe path.");

            string output = Path.GetFullPath(args[outputArg + 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { NetworkScenePath, MatchScenePath, CtfScaffold.ArenaScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows Mono smoke build {report.summary.result}.");

            Debug.Log($"[Saban LAN] Windows x64 Mono build {report.summary.result}; {report.summary.totalSize} bytes");
        }

        [Serializable]
        private sealed class ReleaseInfo
        {
            public string product, version, editor, target, backend, utc, packageLockSha256;
            public int contentVersion;
            public bool development;
        }

        public static void BuildRelease()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
                throw new InvalidOperationException("Release requires Windows x64 and Mono; no backend was changed.");

            string[] args = Environment.GetCommandLineArgs();
            int outputArg = Array.IndexOf(args, "-saban-output");
            if (outputArg < 0 || outputArg + 1 >= args.Length)
                throw new ArgumentException("Provide -saban-output with a new release .exe path.");

            string project = Directory.GetParent(Application.dataPath).FullName;
            string builds = Path.GetFullPath(Path.Combine(project, "..", "Builds", "Windows-Mono")) +
                Path.DirectorySeparatorChar;
            string output = Path.GetFullPath(args[outputArg + 1]);
            string directory = Path.GetDirectoryName(output);
            if (!output.StartsWith(builds, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.GetExtension(output), ".exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(directory + Path.DirectorySeparatorChar, builds, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Use a new versioned subdirectory within Builds/Windows-Mono.");
            if (Directory.Exists(directory))
                throw new IOException("Release directory already exists; the existing build will not be overwritten.");

            string[] scenes = { NetworkScenePath, MatchScenePath, CtfScaffold.ArenaScenePath };
            if (scenes.Any(scene => !File.Exists(Path.Combine(project, scene))))
                throw new FileNotFoundException("A required production scene is unavailable.");

            Directory.CreateDirectory(directory);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = output,
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded ||
                !File.Exists(output) || !Directory.Exists(Path.Combine(directory, "MonoBleedingEdge")))
                throw new InvalidOperationException($"Windows Mono release is incomplete: {report.summary.result}.");

            using var sha = System.Security.Cryptography.SHA256.Create();
            using var stream = File.OpenRead(Path.Combine(project, "Packages", "packages-lock.json"));
            string packageHash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            var info = new ReleaseInfo
            {
                product = PlayerSettings.productName, version = PlayerSettings.bundleVersion,
                editor = Application.unityVersion, target = "StandaloneWindows64", backend = "Mono",
                utc = DateTime.UtcNow.ToString("O"), packageLockSha256 = packageHash,
                contentVersion = JoinRequest.ContentVersion, development = false
            };
            File.WriteAllText(Path.Combine(directory, "build-info.json"), JsonUtility.ToJson(info, true));
            Debug.Log($"[Saban Release] Windows x64 Mono release Succeeded; {report.summary.totalSize} bytes");
        }

        private static void GenerateIfMissing(string path, Action setup)
        {
            if (File.Exists(path))
                return;

            Scene previous = SceneManager.GetActiveScene();
            bool emptyStartup = SceneManager.sceneCount == 1 && string.IsNullOrEmpty(previous.path) &&
                previous.GetRootGameObjects().Length == 0;
            if (!emptyStartup && string.IsNullOrEmpty(previous.path))
                throw new InvalidOperationException("Save the untitled scene before creating network scenes.");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                emptyStartup ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                if (!EditorSceneManager.SaveScene(scene, path))
                    throw new IOException($"Could not save {path}.");

                setup();
                if (!EditorSceneManager.SaveScene(scene, path))
                    throw new IOException($"Could not save assets to {path}.");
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

        /// <summary>
        /// Base material for the procedural diorama. Kept in Resources so builds always include URP Lit; runtime code
        /// copies it per colour.
        /// </summary>
        private static void EnsureVisualMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(VisualMaterialPath) != null)
                return;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("URP Lit shader not found.");
            Directory.CreateDirectory(Path.GetDirectoryName(VisualMaterialPath));
            AssetDatabase.Refresh();
            var material = new Material(shader) { name = "SabanLit", enableInstancing = true };
            material.SetFloat("_Smoothness", 0.12f);
            material.SetFloat("_EnvironmentReflections", 1f);
            AssetDatabase.CreateAsset(material, VisualMaterialPath);
            AssetDatabase.SaveAssets();
        }

        private static TMP_FontAsset GetNetworkFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (existing != null)
                return existing;

            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset") == null)
            {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Settings).Assembly);
                AssetDatabase.ImportPackage(Path.Combine(package.resolvedPath,
                    "Package Resources", "TMP Essential Resources.unitypackage"), false);
                AssetDatabase.Refresh();
            }

            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (source == null)
                throw new InvalidOperationException("Import TMP Essential Resources before creating DevNetwork.");

            Directory.CreateDirectory(Path.GetDirectoryName(FontPath));
            AssetDatabase.Refresh();
            var asset = TMP_FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, false);
            uint[] codepoints = Enumerable.Range(32, 95)
                .Concat(Enumerable.Range(0x1EA0, 0x1EF9 - 0x1EA0 + 1))
                .Concat("ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư–—·".Select(character => (int)character))
                .Distinct().Select(character => (uint)character).ToArray();
            if (!asset.TryAddCharacters(codepoints, out uint[] missing))
                throw new InvalidOperationException("Missing DevNetwork font glyphs: " +
                    string.Join(", ", missing.Select(codepoint => $"U+{codepoint:X4}")));

            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(asset, FontPath);
            foreach (Texture2D texture in asset.atlasTextures)
                AssetDatabase.AddObjectToAsset(texture, asset);

            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static void CreateNetworkScene(TMP_FontAsset font)
        {
            var systems = new GameObject("LAN Session");
            var transport = DirectIpConnectionProvider.CreateTransport(systems);
            var manager = systems.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = true,
                ConnectionApproval = true
            };

            var source = systems.AddComponent<NetworkBootstrap>();
            systems.AddComponent<NetworkSmoke>().Configure(source);

            var stateObject = new GameObject("LAN State", typeof(NetworkObject));
            var state = stateObject.AddComponent<DevSessionState>();
            state.Configure(source);
            var ctf = stateObject.AddComponent<CtfNetworkState>();
            ctf.Configure(source);
            source.Configure(manager, transport, state, ctf);

            var panel = new GameObject("DevNetwork Panel").AddComponent<DevNetworkPanel>();
            panel.Configure(source);
            panel.ConfigureFont(font);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var camera = new GameObject("DevNetwork Camera", typeof(Camera)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.09f, 0.12f);
            camera.cullingMask = 0;
            camera.gameObject.AddComponent<AudioListener>();
        }

        private static void CreateMatchScene()
        {
            new GameObject("DevNetwork Match Scene Acknowledgement");
        }
    }
}
