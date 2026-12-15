using System;
using System.Collections.Generic;
using System.Linq;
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
            var candidates = new List<string>();
            foreach (string guid in assets)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetImporter importer = AssetImporter.GetAtPath(path);
                bool wouldChange = importer switch
                {
                    TextureImporter texture => WouldChangeTexture(texture),
                    ModelImporter model => WouldChangeModel(model),
                    AudioImporter audio => WouldChangeAudio(audio),
                    _ => false
                };
                if (wouldChange)
                    candidates.Add(path);
            }
            if (candidates.Count == 0)
            {
                Debug.Log("Costa Livre: nenhum asset precisa de otimização mobile.");
                return;
            }
            string preview = string.Join("\n", candidates.Take(20));
            if (candidates.Count > 20)
                preview += $"\n... e mais {candidates.Count - 20} asset(s).";
            if (!EditorUtility.DisplayDialog("Costa Livre - Otimização mobile",
                    $"{candidates.Count} asset(s) serão alterados (readable/streaming/formato mobile):\n{preview}\n\nAplicar?",
                    "Aplicar", "Cancelar"))
                return;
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

        private static bool WouldChangeTexture(TextureImporter importer)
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

            if (CostaTextureStreamingImport.PrecisaAplicar(importer, out _))
                return true;
            foreach (string platform in new[] { "Android", "iPhone" })
            {
                TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platform);
                if (!settings.overridden || settings.format != format)
                    return true;
            }
            return importer.isReadable &&
                !HasLabel(AssetDatabase.LoadMainAssetAtPath(importer.assetPath), KeepReadable);
        }

        private static bool WouldChangeModel(ModelImporter importer) =>
            importer.assetPath == AuditedModel && importer.isReadable && !importer.addCollider &&
            !HasLabel(AssetDatabase.LoadMainAssetAtPath(importer.assetPath), KeepReadable);

        private static bool WouldChangeAudio(AudioImporter importer)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(importer.assetPath);
            if (clip == null || clip.length < 18f || HasLabel(clip, KeepAudioResident))
                return false;
            foreach (BuildTargetGroup platform in new[] { BuildTargetGroup.Android, BuildTargetGroup.iOS })
            {
                if (!importer.ContainsSampleSettingsOverride(platform) ||
                    importer.GetOverrideSampleSettings(platform).loadType != AudioClipLoadType.Streaming)
                    return true;
            }
            return false;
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

        internal static bool PrecisaAplicar(TextureImporter textura, out int prioridade)
        {
            prioridade = 0;
            if (!textura.mipmapEnabled || textura.textureShape != TextureImporterShape.Texture2D)
                return false;
            // Só conjuntos completos revisados. Mapas pequenos de sinalização
            // e do cais ficam residentes; resposta e normais cedem antes do albedo.
            switch (textura.assetPath)
            {
                case Pasta + "AsphaltColor.jpg":
                case Pasta + "ConcreteColor.jpg":
                case Pasta + "SteelColor.jpg":
                    break;
                case Pasta + "AsphaltNormal.jpg":
                case Pasta + "ConcreteNormal.jpg":
                case Pasta + "SteelNormal.jpg":
                case Pasta + "AsphaltResponse.png":
                case Pasta + "ConcreteResponse.png":
                case Pasta + "SteelResponse.png":
                    prioridade = -1;
                    break;
                default:
                    return false;
            }
            return !textura.streamingMipmaps || textura.streamingMipmapsPriority != prioridade;
        }

        internal static bool Aplicar(TextureImporter textura)
        {
            if (!PrecisaAplicar(textura, out int prioridade))
                return false;
            textura.streamingMipmaps = true;
            textura.streamingMipmapsPriority = prioridade;
            return true;
        }
    }
}
