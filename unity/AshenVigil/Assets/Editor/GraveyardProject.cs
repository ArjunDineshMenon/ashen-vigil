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
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene,ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PlayerSettings.companyName="Ashen Vigil";PlayerSettings.productName="Ashen Vigil";
            PlayerSettings.defaultScreenWidth=1366;PlayerSettings.defaultScreenHeight=768;
            PlayerSettings.defaultIsNativeResolution=true;PlayerSettings.resizableWindow=true;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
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
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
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

        [MenuItem("Ashen Vigil/Build Windows App")]
        public static void BuildWindows()
        {
            PrepareFirstImport();
            const BuildTarget target=BuildTarget.StandaloneWindows64;
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))
            {
                EditorUtility.DisplayDialog("Windows build support is missing","Add Windows Build Support (Mono) to this Editor from Unity Hub, then try again.","OK");
                return;
            }
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(EditorUserBuildSettings.activeBuildTarget!=target)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone,target);
                Debug.Log("Switching to Windows 64-bit. Wait for Unity to finish importing and compiling, then choose Ashen Vigil > Build Windows App again.");
                return;
            }
            string output=Path.GetFullPath(CharacterReview.Argument("-vigilOutput",Path.Combine(Application.dataPath,"../Builds/Windows/AshenVigil.exe")));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=new[]{ScenePath},locationPathName=output,target=target,options=BuildOptions.None
            });
            if(report.summary.result==BuildResult.Succeeded){Debug.Log("WINDOWS_BUILD_COMPLETE: "+output);if(!Application.isBatchMode)EditorUtility.RevealInFinder(output);}
            else throw new UnityEditor.Build.BuildFailedException("Windows app build failed. Read the first error in the Unity Console.");
        }
    }
}
