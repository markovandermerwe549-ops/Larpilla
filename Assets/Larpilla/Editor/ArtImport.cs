using System.IO;
using UnityEditor;
using UnityEngine;

namespace Larpilla.EditorTools
{
    /// <summary>
    /// Import settings for everything the art pipeline writes, decided by path and name. They apply the first time a
    /// file is seen; change them in the Inspector afterwards and your choice stays.
    /// </summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        const string Root = "Assets/Larpilla/";
        public override int GetPostprocessOrder() => -100;
        bool Mine => assetPath.StartsWith(Root) && assetImporter.importSettingsMissing;
        string Name => Path.GetFileNameWithoutExtension(assetPath);

        void OnPreprocessTexture()
        {
            if (!Mine) return;
            var t = (TextureImporter)assetImporter; var s = new TextureImporterSettings(); t.ReadTextureSettings(s); string n = Name;
            bool array = n.EndsWith("_Albedo") && !n.StartsWith("T_Ape") || n.EndsWith("_Surface") || n == "T_OrderProbe", light = n.EndsWith("_LightA") || n.EndsWith("_LightB"), data = light || n.EndsWith("_Surface") || n == "T_OrderProbe" || n is "T_Ape_Normal" or "T_ApeLegs_Normal" || n == "T_LarpFont" || n == "T_Noise";
            s.textureType = TextureImporterType.Default; s.npotScale = TextureImporterNPOTScale.None; s.sRGBTexture = !data; s.alphaIsTransparency = false; s.alphaSource = n.StartsWith("T_Ape") || n is "T_Flame" or "T_Particles" or "T_Glow" or "T_Logo" or "T_Auras" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            s.mipmapEnabled = !light && n != "T_OrderProbe"; s.streamingMipmaps = false; s.filterMode = light || n == "T_Particles" ? FilterMode.Bilinear : FilterMode.Trilinear; s.wrapMode = light || n is "T_Flame" or "T_Particles" or "T_Glow" or "T_Props" or "T_Logo" or "T_Icon" or "T_Auras" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; s.aniso = array ? 4 : n.StartsWith("T_Ape") || n == "T_LarpFont" ? 2 : 1;
            if (n.EndsWith("_Reflect")) { s.textureShape = TextureImporterShape.TextureCube; s.generateCubemap = TextureImporterGenerateCubemap.Cylindrical; s.cubemapConvolution = TextureImporterCubemapConvolution.Specular; s.seamlessCubemap = true; s.wrapMode = TextureWrapMode.Clamp; }
            if (array) { s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = 4; s.flipbookRows = n.StartsWith("T_Neon") ? 1 : 5; }
            if (n == "T_OrderProbe") s.readable = true;
            t.SetTextureSettings(s); t.maxTextureSize = n.EndsWith("_Reflect") ? 128 : 8192; if (n == "T_FishGlow") t.sRGBTexture = false; t.textureCompression = n is "T_OrderProbe" or "T_Icon" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            if (n is "T_OrderProbe" or "T_Icon") return;
            var quest = light ? TextureImporterFormat.ASTC_5x5 : n == "T_LarpFont" ? TextureImporterFormat.ASTC_4x4 : n.StartsWith("T_Ape") ? TextureImporterFormat.ASTC_5x5 : n.EndsWith("_Surface") ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6; // bumps forgive more than colours
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = t.maxTextureSize, format = quest, compressionQuality = 50 }); t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = t.maxTextureSize, format = TextureImporterFormat.BC7, compressionQuality = 50 });
        }

        void OnPreprocessModel()
        {
            if (!Mine) return;
            var m = (ModelImporter)assetImporter; string n = Name; bool collision = n.EndsWith("_Collision"), skinned = n == "Larpilla_Ape" || n.EndsWith("_skin");
            m.globalScale = 1f; m.useFileScale = true; m.bakeAxisConversion = false; m.preserveHierarchy = true; m.importCameras = false; m.importLights = false; m.importVisibility = false; m.importConstraints = false; m.importAnimation = false; m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = skinned ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None; if (skinned) { m.avatarSetup = ModelImporterAvatarSetup.NoAvatar; m.optimizeGameObjects = false; m.skinWeights = ModelImporterSkinWeights.Standard; }
            m.importBlendShapes = n == "Larpilla_Ape"; if (m.importBlendShapes) m.importBlendShapeNormals = ModelImporterNormals.None; m.isReadable = collision; m.addCollider = false; m.weldVertices = true; m.meshCompression = ModelImporterMeshCompression.Off; m.meshOptimizationFlags = MeshOptimizationFlags.Everything; m.indexFormat = ModelImporterIndexFormat.Auto; m.keepQuads = false; m.generateSecondaryUV = false; m.swapUVChannels = false;
            m.importNormals = collision ? ModelImporterNormals.None : ModelImporterNormals.Import; m.importTangents = collision || !(n is "Larpilla_Ape" or "legs_skin" || assetPath.Contains("/Maps/")) ? ModelImporterTangents.None : ModelImporterTangents.CalculateMikk;
        }

        void OnPreprocessAudio()
        {
            if (!Mine) return;
            var a = (AudioImporter)assetImporter; bool loop = assetPath.Contains("/Loops/"); a.forceToMono = false; a.loadInBackground = loop;
            a.defaultSampleSettings = new AudioImporterSampleSettings { loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad, compressionFormat = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM, quality = 0.55f, sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate, preloadAudioData = !loop };
        }
    }
}
