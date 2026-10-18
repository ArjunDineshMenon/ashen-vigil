using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AshenVigil.Unity.Editor
{
    // Keep NPOT atlas dimensions unchanged: sprite metadata refers to exact pixels.
    public sealed class GraveyardTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/Resources/Art/"))return;
            var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Default;
            t.npotScale=TextureImporterNPOTScale.None;t.maxTextureSize=2048;t.mipmapEnabled=false;
            t.alphaIsTransparency=true;t.wrapMode=assetPath.Contains("-tile")?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            t.filterMode=FilterMode.Bilinear;t.textureCompression=TextureImporterCompression.Compressed;
        }
    }
    [InitializeOnLoad]
    public static class GraveyardProject
    {
        const string ScenePath="Assets/Scenes/ForsakenGraveyard.unity";
        static GraveyardProject(){EditorApplication.delayCall+=PrepareFirstImport;}
        static void PrepareFirstImport()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||File.Exists(ScenePath))return;
            Directory.CreateDirectory("Assets/Scenes");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            EditorSceneManager.SaveScene(scene,ScenePath);EditorSceneManager.CloseScene(scene,true);
            if(previous.IsValid())SceneManager.SetActiveScene(previous);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PlayerSettings.companyName="Ashen Vigil";PlayerSettings.productName="Ashen Vigil";
            PlayerSettings.defaultScreenWidth=1366;PlayerSettings.defaultScreenHeight=768;
            PlayerSettings.runInBackground=false;
            // The C# input adapter uses keyboard polling through Unity's built-in input module.
            var assets=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if(assets.Length>0)
            {
                var settings=new SerializedObject(assets);
                var input=settings.FindProperty("activeInputHandler");
                if(input!=null){input.intValue=0;settings.ApplyModifiedPropertiesWithoutUndo();}
            }
            AssetDatabase.Refresh();
        }
        [MenuItem("Ashen Vigil/Open Graveyard")]
        public static void Open()
        {
            PrepareFirstImport();
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("Ashen Vigil/Build Browser Game")]
        public static void BuildWeb()
        {
            PrepareFirstImport();
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL,BuildTarget.WebGL))
            {EditorUtility.DisplayDialog("Web support is missing","In Unity Hub, add WebGL Build Support to this Editor installation.","OK");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.WebGL)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL,BuildTarget.WebGL);
                Debug.Log("Switching to Web. After Unity finishes importing and compiling, choose Ashen Vigil > Build Browser Game again.");
                return;
            }
            // Uncompressed first builds work with ordinary local static servers.
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            string target=Path.GetFullPath(Path.Combine(Application.dataPath,"../Builds/Web"));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=target,target=BuildTarget.WebGL,options=BuildOptions.None});
            if(report.summary.result==BuildResult.Succeeded)EditorUtility.RevealInFinder(target);
            else Debug.LogError("Browser build failed. Read the first error in the Unity Console.");
        }
    }
}
