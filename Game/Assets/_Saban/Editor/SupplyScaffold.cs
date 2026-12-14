using System;
using System.IO;
using TMPro;
using Saban.Networking;
using Saban.UI;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Saban.Editor
{
    public static class SupplyScaffold
    {
        private const string Scene="Assets/_Saban/Scenes/SupplyBoard.unity";
        [MenuItem("Saban/Create Supply Board Scene")]
        public static void Create(){
            if(File.Exists(Scene))return;
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Saban/Art/Fonts/DevNetwork Vietnamese.asset");
            if(font==null)throw new InvalidOperationException("Vietnamese font unavailable.");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var net=new GameObject("Supply LAN",typeof(NetworkManager));
            DirectIpConnectionProvider.CreateTransport(net);
            var session=net.AddComponent<SupplySession>();
            var events=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var camera=new GameObject("Board camera",typeof(Camera));
            camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);
            camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor=new Color32(18,29,23,255);
            var ui=new GameObject("Supply board").AddComponent<SupplyBoardScreen>();
            var data=new SerializedObject(ui);
            data.FindProperty("font").objectReferenceValue=font;
            data.FindProperty("session").objectReferenceValue=session;
            data.ApplyModifiedPropertiesWithoutUndo();
            if(!EditorSceneManager.SaveScene(scene,Scene))throw new InvalidOperationException("Could not save the isolated supply scene.");
            AssetDatabase.SaveAssets();
        }
        [Serializable] private sealed class Meta{public string title,englishTitle,vietnameseTitle,mode,edition,editor,target,backend,utc;public bool development;}
        public static void Build(){
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64 ||
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone)!=ScriptingImplementation.Mono2x)
                throw new InvalidOperationException("Windows x64 Mono must be active.");
            var a=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(a,"-saban-output");
            if(i<0||i+1>=a.Length)throw new ArgumentException("Missing output path.");
            string project=Directory.GetParent(Application.dataPath).FullName;
            string root=Path.GetFullPath(Path.Combine(project,"..","Builds","Windows-Mono"))+Path.DirectorySeparatorChar;
            string path=Path.GetFullPath(a[i+1]);string folder=Path.GetDirectoryName(path);
            if(!path.StartsWith(root,StringComparison.OrdinalIgnoreCase)||Path.GetFileName(path)!="BlameTheDice.exe"||Directory.Exists(folder))
                throw new ArgumentException("Provide a new versioned Windows Mono folder.");
            Create();
            Directory.CreateDirectory(folder);
            bool development=Array.IndexOf(a,"-saban-development")>=0;
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{Scene},locationPathName=path,target=BuildTarget.StandaloneWindows64,options=BuildOptions.StrictMode|(development?BuildOptions.Development:BuildOptions.None)});
            if(result.summary.result!=BuildResult.Succeeded||!File.Exists(path))throw new InvalidOperationException("Supply build failed.");
            File.WriteAllText(Path.Combine(folder,"build-info.json"),JsonUtility.ToJson(new Meta {
                title="Blame the Dice!",englishTitle="Blame the Dice!",vietnameseTitle="Gieo Xong Tính",mode="SupplyBoard",edition="CuChi-Spotlight-Cutaway",editor=Application.unityVersion,target="StandaloneWindows64",
                backend="Mono",utc=DateTime.UtcNow.ToString("O"),development=development},true));
            Debug.Log("[Supply Build] PASS "+result.summary.totalSize);
        }
    }
}










