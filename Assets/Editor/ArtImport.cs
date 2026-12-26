using UnityEditor;
using UnityEngine;

namespace StarGyre.EditorTools
{
    /// <summary>Import settings for the surface images (RSG-T173) and the licensed fleet and boss parts (RSG-T175, RSG-T196).</summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        const string Surfaces = "Assets/Resources/Surfaces/", Fleet = "Assets/ThirdParty/Fleet/", Parts = "Assets/ThirdParty/Parts/";
        static readonly string[] Cut = { "GalacticLeopard8", "StarSparrow16", "StriderOx12" };

        void OnPreprocessTexture()
        {
            bool surface = assetPath.StartsWith(Surfaces);
            if (!surface && !assetPath.StartsWith(Fleet) && !assetPath.StartsWith(Parts)) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;    // the bumps too: the Skin shader unpacks them itself
            t.sRGBTexture = !surface;                       // surfaces are strengths and slopes, not colours
            t.mipmapEnabled = true;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = surface ? 4 : 2;
            t.wrapMode = TextureWrapMode.Repeat;
            t.maxTextureSize = 2048;
            t.textureCompression = surface ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
        }

        void OnPreprocessModel()
        {
            bool part = assetPath.StartsWith(Parts);
            if (!part && !assetPath.StartsWith(Fleet)) return;
            var m = (ModelImporter)assetImporter;
            m.bakeAxisConversion = true;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.None;
            m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = false;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            m.isReadable = part || System.Array.IndexOf(Cut, file) >= 0;       // Kitbash cuts and joins the parts as it builds; DerelictGrowth breaks those hulls
            m.meshCompression = ModelImporterMeshCompression.Medium;
            m.importTangents = ModelImporterTangents.None;
        }
    }
}
