using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace CostaLivre.Editor
{
    public static class CostaPlatformBuild
    {
        [MenuItem("Costa Livre/Build/Android APK")]
        public static void Android() => Build(BuildTarget.Android, "Builds/Android/CostaLivre2.apk");

        // Entrada exclusivamente local da ferramenta de QA. Cada revisão instala
        // ao lado do jogo e usa outros PlayerPrefs e persistentDataPath no Android.
        public static void AndroidPercurso()
        {
            string revisao = Environment.GetEnvironmentVariable("COSTA_ENSAIO_REVISAO");
            if (revisao == null || revisao.Length != 40 || revisao.Any(c => !"0123456789abcdef".Contains(c)))
                throw new InvalidOperationException("O ensaio exige o SHA Git completo em COSTA_ENSAIO_REVISAO.");
            string pacote = "com.costalivre2.ensaio.r" + revisao;
            var alvo = NamedBuildTarget.Android;
            string anterior = PlayerSettings.GetApplicationIdentifier(alvo);
            string nome = PlayerSettings.productName;
            // Não reutilizar uma configuração deixada por uma sessão interrompida.
            if (anterior != "com.costalivre2.game")
                throw new InvalidOperationException("Verifique o identificador Android do projeto antes do ensaio.");
            try
            {
                PlayerSettings.productName = "Costa QA " + revisao.Substring(0, 7);
                PlayerSettings.SetApplicationIdentifier(alvo, pacote);
                if (PlayerSettings.GetApplicationIdentifier(alvo) != pacote)
                    throw new InvalidOperationException("Não foi possível isolar o pacote de ensaio.");
                Build(BuildTarget.Android, "Builds/Ensaio/Costa-" + revisao + ".apk", ensaio: true);
            }
            finally
            {
                PlayerSettings.productName = nome;
                PlayerSettings.SetApplicationIdentifier(alvo, anterior);
            }
        }

        [MenuItem("Costa Livre/Build/Windows (x64)")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/CostaLivre2.exe");

        [MenuItem("Costa Livre/Build/Linux (x64)")]
        public static void Linux() => Build(BuildTarget.StandaloneLinux64, "Builds/Linux/CostaLivre2.x86_64");

        private static void Build(BuildTarget target, string defaultOutput, bool ensaio = false)
        {
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                throw new InvalidOperationException($"Unity build support for {target} is unavailable.");

            string[] scenes = CostaCenasDoBuild.Habilitadas();
            bool desktop = target == BuildTarget.StandaloneWindows64 || target == BuildTarget.StandaloneLinux64;
            if (desktop) CostaCenasDoBuild.ExigirCenasDesktop(scenes);

            string output = ensaio ? null : Environment.GetEnvironmentVariable("COSTA_BUILD_OUTPUT");
            output = Path.GetFullPath(string.IsNullOrWhiteSpace(output) ? defaultOutput : output);
            string outputDir = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(outputDir)) Directory.CreateDirectory(outputDir);

            bool previousAppBundle = EditorUserBuildSettings.buildAppBundle;
            bool useCompactIl2Cpp = !ensaio && target == BuildTarget.Android &&
                Environment.GetEnvironmentVariable("COSTA_ANDROID_COMPACT_IL2CPP") == "1";
            var previousCodeGeneration = useCompactIl2Cpp
                ? PlayerSettings.GetIl2CppCodeGeneration(NamedBuildTarget.Android) : default;
            string previousVersion = PlayerSettings.bundleVersion;
            int previousAndroidVersionCode = PlayerSettings.Android.bundleVersionCode;
            bool previousUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            string previousKeystoreName = PlayerSettings.Android.keystoreName;
            string previousKeystorePass = PlayerSettings.Android.keystorePass;
            string previousKeyaliasName = PlayerSettings.Android.keyaliasName;
            string previousKeyaliasPass = PlayerSettings.Android.keyaliasPass;
            bool versaoAlterada = false;
            bool codigoAndroidAlterado = false;
            bool keystoreAlterada = false;
            StripCrossCompiledStp = target == BuildTarget.StandaloneWindows64 && Application.platform != RuntimePlatform.WindowsEditor;
            try
            {
                string versao = Environment.GetEnvironmentVariable("COSTA_BUILD_VERSION");
                if (string.IsNullOrWhiteSpace(versao))
                    versao = Environment.GetEnvironmentVariable("VERSION");
                if (!string.IsNullOrWhiteSpace(versao))
                {
                    versao = versao.Trim();
                    if (versao != "none" && !Regex.IsMatch(versao, @"^[0-9]+\.[0-9]+\.[0-9]+([-.][0-9A-Za-z.-]+)?$"))
                        throw new InvalidOperationException($"Versão de build inválida: {versao}");
                    if (versao != "none")
                    {
                        PlayerSettings.bundleVersion = versao;
                        versaoAlterada = true;
                    }
                }

                if (target == BuildTarget.Android)
                {
                    string codigo = Environment.GetEnvironmentVariable("COSTA_ANDROID_VERSION_CODE");
                    if (string.IsNullOrWhiteSpace(codigo))
                        codigo = Environment.GetEnvironmentVariable("ANDROID_VERSION_CODE");
                    if (!string.IsNullOrWhiteSpace(codigo))
                    {
                        if (!int.TryParse(codigo.Trim(), out int codigoNumerico) || codigoNumerico <= 0)
                            throw new InvalidOperationException($"Código de versão Android inválido: {codigo}");
                        PlayerSettings.Android.bundleVersionCode = codigoNumerico;
                        codigoAndroidAlterado = true;
                    }

                    string caminhoKeystore = Environment.GetEnvironmentVariable("COSTA_ANDROID_KEYSTORE_PATH");
                    if (string.IsNullOrWhiteSpace(caminhoKeystore))
                        caminhoKeystore = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_NAME");
                    if (!ensaio && !string.IsNullOrWhiteSpace(caminhoKeystore))
                    {
                        string senhaKeystore = Environment.GetEnvironmentVariable("COSTA_ANDROID_KEYSTORE_PASS");
                        if (string.IsNullOrWhiteSpace(senhaKeystore))
                            senhaKeystore = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
                        string alias = Environment.GetEnvironmentVariable("COSTA_ANDROID_KEYALIAS_NAME");
                        if (string.IsNullOrWhiteSpace(alias))
                            alias = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME");
                        string senhaAlias = Environment.GetEnvironmentVariable("COSTA_ANDROID_KEYALIAS_PASS");
                        if (string.IsNullOrWhiteSpace(senhaAlias))
                            senhaAlias = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS");
                        if (string.IsNullOrWhiteSpace(senhaKeystore) || string.IsNullOrWhiteSpace(alias) || string.IsNullOrWhiteSpace(senhaAlias))
                            throw new InvalidOperationException(
                                "Configure a keystore Android com caminho, senha, alias e senha do alias (COSTA_ANDROID_KEYSTORE_*/KEYALIAS_* ou ANDROID_KEYSTORE_*/KEYALIAS_*).");
                        caminhoKeystore = caminhoKeystore.Trim();
                        string projetoRaiz = Path.GetDirectoryName(Application.dataPath);
                        string caminhoCompleto = Path.IsPathRooted(caminhoKeystore)
                            ? Path.GetFullPath(caminhoKeystore)
                            : Path.GetFullPath(Path.Combine(projetoRaiz, caminhoKeystore));
                        if (!File.Exists(caminhoCompleto))
                            throw new InvalidOperationException($"Keystore Android não encontrada: {caminhoCompleto}");
                        PlayerSettings.Android.useCustomKeystore = true;
                        PlayerSettings.Android.keystoreName = Path.IsPathRooted(caminhoKeystore) ? caminhoCompleto : caminhoKeystore;
                        PlayerSettings.Android.keystorePass = senhaKeystore;
                        PlayerSettings.Android.keyaliasName = alias;
                        PlayerSettings.Android.keyaliasPass = senhaAlias;
                        keystoreAlterada = true;
                        Debug.Log("Android APK: assinatura de release configurada.");
                    }
                    else if (!ensaio && !PlayerSettings.Android.useCustomKeystore)
                    {
                        Debug.LogWarning("Android APK sem keystore de release: a build será assinada com a chave de debug. Configure os secrets Android no CI ou as variáveis COSTA_ANDROID_KEYSTORE_* antes de publicar.");
                    }
                }

                if (target == BuildTarget.Android)
                    EditorUserBuildSettings.buildAppBundle = false;
                if (useCompactIl2Cpp)
                {
                    PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
                    Debug.Log("Android IL2CPP: optimizing generated code size for this build.");
                }

                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    target = target,
                    locationPathName = output,
                    options = desktop ? BuildOptions.DetailedBuildReport : BuildOptions.None,
                    extraScriptingDefines = ensaio ? new[] { "COSTA_ENSAIO_ANDROID" } : StripCrossCompiledStp
                        ? new[] { "COSTA_STP_NO_DIRECT3D" } : Array.Empty<string>()
                });

                if (report == null)
                    throw new InvalidOperationException($"{target} build returned no report.");
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException(
                        $"{target} build {report.summary.result} ({report.summary.totalErrors} errors, {report.summary.totalWarnings} warnings) at {output}.");

                if (desktop)
                    foreach (var pacote in report.packedAssets)
                        foreach (var asset in pacote.contents)
                            if (CostaCenasDoBuild.SoParaAutoria(asset.sourceAssetPath))
                                throw new InvalidOperationException(
                                    $"Build desktop contém material só de autoria: {asset.sourceAssetPath} em {pacote.shortPath}.");

                Debug.Log($"{target} build saved at {output} ({report.summary.totalWarnings} warnings, {report.summary.totalTime}).");
            }
            finally
            {
                if (useCompactIl2Cpp)
                    PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, previousCodeGeneration);
                if (versaoAlterada)
                    PlayerSettings.bundleVersion = previousVersion;
                if (codigoAndroidAlterado)
                    PlayerSettings.Android.bundleVersionCode = previousAndroidVersionCode;
                if (keystoreAlterada)
                {
                    PlayerSettings.Android.useCustomKeystore = previousUseCustomKeystore;
                    PlayerSettings.Android.keystoreName = previousKeystoreName;
                    PlayerSettings.Android.keystorePass = previousKeystorePass;
                    PlayerSettings.Android.keyaliasName = previousKeyaliasName;
                    PlayerSettings.Android.keyaliasPass = previousKeyaliasPass;
                }
                StripCrossCompiledStp = false;
                EditorUserBuildSettings.buildAppBundle = previousAppBundle;
            }

            // GameCI validates this exact success marker for custom build methods.
            Console.WriteLine("Build succeeded!");
        }

        internal static bool StripCrossCompiledStp { get; private set; }
    }

    internal sealed class CostaCrossBuildStp : IPreprocessComputeShaders
    {
        public int callbackOrder => -100;

        public void OnProcessComputeShader(ComputeShader shader, string kernelName, IList<ShaderCompilerData> variants)
        {
            if (!CostaPlatformBuild.StripCrossCompiledStp ||
                shader.name is not ("StpSetup" or "StpPreTaa" or "StpTaa") ||
                !AssetDatabase.GetAssetPath(shader).StartsWith("Packages/com.unity.render-pipelines.core/Runtime/STP/", StringComparison.Ordinal))
                return;

            for (int i = variants.Count - 1; i >= 0; i--)
                if (variants[i].shaderCompilerPlatform == ShaderCompilerPlatform.D3D)
                    variants.RemoveAt(i);
        }
    }
}
