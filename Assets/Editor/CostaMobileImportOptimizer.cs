using System;
using UnityEditor;
using UnityEngine;

namespace CostaLivre.Editor
{
    internal static class CostaMobileImportOptimizer
    {
        private const string HarborAssets = "Assets/HarborPrototype/Resources/Harbor";
        private const string AuditedModel = HarborAssets + "/Walker.fbx";
        private const string KeepReadable = "CostaKeepReadable";
        private const string KeepAudioResident = "CostaKeepAudioResident";

        [MenuItem("Costa Livre/Otimização/Aplicar importação mobile")]
        public static void Apply()
        {
            string[] assets = AssetDatabase.FindAssets(string.Empty, new[] { HarborAssets });
            int changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in assets)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    AssetImporter importer = AssetImporter.GetAtPath(path);
                    bool dirty = importer switch
                    {
                        TextureImporter texture => OptimizeTexture(texture),
                        ModelImporter model => OptimizeModel(model),
                        AudioImporter audio => OptimizeAudio(audio),
                        _ => false
                    };
                    if (dirty)
                    {
                        importer.SaveAndReimport();
                        changed++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            Debug.Log($"Costa Livre: {changed} assets atualizados para Android/iOS.");
        }

        private static bool OptimizeTexture(TextureImporter importer)
        {
            TextureImporterFormat format;
            switch (importer.textureType)
            {
                case TextureImporterType.Sprite: format = TextureImporterFormat.ASTC_4x4; break;
                case TextureImporterType.NormalMap: format = TextureImporterFormat.ASTC_5x5; break;
                case TextureImporterType.Default:
                    if (importer.textureShape != TextureImporterShape.Texture2D ||
                        importer.assetPath.EndsWith(".hdr", StringComparison.OrdinalIgnoreCase) ||
                        importer.assetPath.EndsWith(".exr", StringComparison.OrdinalIgnoreCase))
                        return false;
                    format = TextureImporterFormat.ASTC_6x6;
                    break;
                default: return false;
            }

            bool changed = CostaTextureStreamingImport.Aplicar(importer);
            changed |= SetTexturePlatform(importer, "Android", format);
            changed |= SetTexturePlatform(importer, "iPhone", format);
            if (importer.isReadable && !HasLabel(AssetDatabase.LoadMainAssetAtPath(importer.assetPath), KeepReadable))
            {
                importer.isReadable = false;
                changed = true;
            }
            return changed;
        }

        private static bool SetTexturePlatform(TextureImporter importer, string platform, TextureImporterFormat format)
        {
            TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platform);
            if (settings.overridden && settings.format == format)
                return false;
            if (!settings.overridden)
                settings = importer.GetDefaultPlatformTextureSettings();
            settings.name = platform;
            settings.overridden = true;
            settings.format = format;
            importer.SetPlatformTextureSettings(settings);
            return true;
        }

        private static bool OptimizeModel(ModelImporter importer)
        {
            if (importer.assetPath != AuditedModel || !importer.isReadable || importer.addCollider ||
                HasLabel(AssetDatabase.LoadMainAssetAtPath(importer.assetPath), KeepReadable))
                return false;
            importer.isReadable = false;
            return true;
        }

        private static bool OptimizeAudio(AudioImporter importer)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(importer.assetPath);
            if (clip == null || clip.length < 18f || HasLabel(clip, KeepAudioResident))
                return false;
            bool changed = SetAudioPlatform(importer, BuildTargetGroup.Android);
            changed |= SetAudioPlatform(importer, BuildTargetGroup.iOS);
            return changed;
        }

        private static bool SetAudioPlatform(AudioImporter importer, BuildTargetGroup platform)
        {
            bool hasOverride = importer.ContainsSampleSettingsOverride(platform);
            AudioImporterSampleSettings settings = hasOverride
                ? importer.GetOverrideSampleSettings(platform) : importer.defaultSampleSettings;
            if (hasOverride && settings.loadType == AudioClipLoadType.Streaming)
                return false;
            settings.loadType = AudioClipLoadType.Streaming;
            if (importer.SetOverrideSampleSettings(platform, settings))
                return true;
            Debug.LogWarning($"Não foi possível ativar Streaming em {importer.assetPath} para {platform}.");
            return false;
        }

        private static bool HasLabel(UnityEngine.Object asset, string label) =>
            asset != null && Array.IndexOf(AssetDatabase.GetLabels(asset), label) >= 0;
    }
    // Importa só superfícies urbanas revisadas. Não toca em HUD, retratos,
    // roupa, normal maps de personagens ou na resolução máxima dos arquivos.
    internal sealed class CostaTextureStreamingImport : AssetPostprocessor
    {
        private const string Pasta = "Assets/HarborPrototype/Resources/Harbor/";

        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            if (assetImporter is TextureImporter texture) Aplicar(texture);
        }

        internal static bool Aplicar(TextureImporter textura)
        {
            if (textura.assetPath is not (Pasta + "AsphaltColor.jpg" or Pasta + "AsphaltNormal.jpg" or
                Pasta + "ConcreteColor.jpg" or Pasta + "ConcreteNormal.jpg") ||
                !textura.mipmapEnabled || textura.textureShape != TextureImporterShape.Texture2D)
                return false;
            int prioridade = textura.textureType == TextureImporterType.NormalMap ? -1 : 0;
            if (textura.streamingMipmaps && textura.streamingMipmapsPriority == prioridade)
                return false;
            textura.streamingMipmaps = true;
            textura.streamingMipmapsPriority = prioridade;
            return true;
        }
    }
}
