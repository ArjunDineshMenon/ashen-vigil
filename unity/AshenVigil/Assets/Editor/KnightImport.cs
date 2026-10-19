using UnityEditor;
using UnityEngine;

namespace AshenVigil.Unity.Editor
{
    public sealed class KnightImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if(!assetPath.Contains("Characters/RustyKnight/"))return;
            var model=(ModelImporter)assetImporter;model.animationType=ModelImporterAnimationType.Generic;
            model.importAnimation=false;model.materialImportMode=ModelImporterMaterialImportMode.None;
            model.importCameras=false;model.importLights=false;model.isReadable=false;
            model.meshCompression=ModelImporterMeshCompression.Low;
        }
        void OnPreprocessTexture()
        {
            if(!assetPath.Contains("Characters/RustyKnight/"))return;
            var texture=(TextureImporter)assetImporter;texture.maxTextureSize=2048;texture.mipmapEnabled=true;
            texture.textureCompression=TextureImporterCompression.Compressed;texture.anisoLevel=4;
        }
    }
}
