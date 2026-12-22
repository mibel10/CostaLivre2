using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CostaLivre.Editor
{
    public static class CostaUwpBuild
    {
        private static void VerificarModuloUwp()
        {
            if (Application.platform != RuntimePlatform.WindowsEditor)
                throw new InvalidOperationException("A geração do projeto UWP requer o Editor Unity para Windows.");

            string metro = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "MetroSupport");
            string il2cpp = Path.Combine(metro, "Players", "UAP", "il2cpp");
            if (!Directory.Exists(il2cpp))
                throw new InvalidOperationException($"Módulo UWP com IL2CPP indisponível nesta instalação do Unity: {il2cpp}");

            string baselib = Path.Combine(il2cpp, "x64", "Master", "baselib.dll.lib");
            Debug.Log($"[Costa UWP] Módulo UWP IL2CPP presente. Baselib x64/Master: {(File.Exists(baselib) ? "presente" : "não encontrada no caminho esperado")}.");
        }

        public static void BuildUwp()
        {
            VerificarModuloUwp();
            BuildTarget target = BuildTarget.WSAPlayer;
            BuildTargetGroup group = BuildTargetGroup.WSA;
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                throw new InvalidOperationException("Unity UWP (WSAPlayer) build support is unavailable.");

            string output = Environment.GetEnvironmentVariable("COSTA_UWP_OUTPUT");
            output = Path.GetFullPath(string.IsNullOrWhiteSpace(output) ? "Builds/UWP" : output);

            string[] scenes = CostaCenasDoBuild.Habilitadas();

            Directory.CreateDirectory(output);

            BuildTarget previousTarget = EditorUserBuildSettings.activeBuildTarget;
            BuildTargetGroup previousGroup = BuildPipeline.GetBuildTargetGroup(previousTarget);
            ScriptingImplementation previousBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.WindowsStoreApps);
            string previousPackageName = PlayerSettings.WSA.packageName;
            bool previousInternetClient = PlayerSettings.WSA.GetCapability(PlayerSettings.WSACapability.InternetClient);
            bool previousInternetClientServer = PlayerSettings.WSA.GetCapability(PlayerSettings.WSACapability.InternetClientServer);
            bool previousPrivateNetworkClientServer = PlayerSettings.WSA.GetCapability(PlayerSettings.WSACapability.PrivateNetworkClientServer);
            WSAUWPBuildType previousUwpBuildType = EditorUserBuildSettings.wsaUWPBuildType;
            string previousWsaArchitecture = EditorUserBuildSettings.wsaArchitecture;
            string previousVersion = PlayerSettings.bundleVersion;
            bool versaoAlterada = false;

            var savedProps = new List<(SerializedObject Obj, string PropName, int IntValue, bool BoolValue, bool IsBool)>();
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

                if (EditorUserBuildSettings.activeBuildTarget != target)
                {
                    bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.WindowsStoreApps, target);
                    if (!switched)
                        throw new InvalidOperationException("Failed to switch active build target to WSAPlayer.");
                }

                PlayerSettings.SetScriptingBackend(NamedBuildTarget.WindowsStoreApps, ScriptingImplementation.IL2CPP);
                PlayerSettings.WSA.packageName = "CostaLivre2";
                PlayerSettings.WSA.SetCapability(PlayerSettings.WSACapability.InternetClient, true);
                PlayerSettings.WSA.SetCapability(PlayerSettings.WSACapability.InternetClientServer, true);
                PlayerSettings.WSA.SetCapability(PlayerSettings.WSACapability.PrivateNetworkClientServer, true);

                EditorUserBuildSettings.wsaUWPBuildType = WSAUWPBuildType.D3D;
                EditorUserBuildSettings.wsaArchitecture = "x64";

                void SetIntProp(SerializedObject so, string propName, int newValue)
                {
                    var prop = so.FindProperty(propName);
                    if (prop != null && prop.intValue != newValue)
                    {
                        savedProps.Add((so, propName, prop.intValue, false, false));
                        prop.intValue = newValue;
                    }
                }

                void SetBoolProp(SerializedObject so, string propName, bool newValue)
                {
                    var prop = so.FindProperty(propName);
                    if (prop != null && prop.boolValue != newValue)
                    {
                        savedProps.Add((so, propName, 0, prop.boolValue, true));
                        prop.boolValue = newValue;
                    }
                }

                var touchedObjects = new HashSet<UnityEngine.Object>();
                foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets/Settings" }))
                {
                    var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                    if (asset == null)
                        continue;
                    var so = new SerializedObject(asset);
                    SetIntProp(so, "m_GPUResidentDrawerMode", 0);
                    SetBoolProp(so, "m_GPUResidentDrawerEnableOcclusionCullingInCameras", false);
                    SetBoolProp(so, "m_UseSRPBatcher", false);
                    SetBoolProp(so, "m_EnableLODCrossFade", false);
                    if (so.ApplyModifiedPropertiesWithoutUndo())
                    {
                        EditorUtility.SetDirty(asset);
                        touchedObjects.Add(asset);
                    }
                }

                foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" }))
                {
                    var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                    if (renderer == null)
                        continue;
                    var so = new SerializedObject(renderer);
                    SetIntProp(so, "m_RenderingMode", 0);
                    SetBoolProp(so, "m_UseNativeRenderPass", false);
                    if (so.ApplyModifiedPropertiesWithoutUndo())
                    {
                        EditorUtility.SetDirty(renderer);
                        touchedObjects.Add(renderer);
                    }
                }

                if (touchedObjects.Count > 0)
                    AssetDatabase.SaveAssets();

                Debug.Log($"[Costa UWP] Iniciando geração UWP x64 com {scenes.Length} cena(s); empacotamento MSIX roda separadamente no CI.");
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    target = target,
                    locationPathName = output,
                    options = BuildOptions.None
                });

                if (report == null)
                    throw new InvalidOperationException("UWP build returned no report.");
                if (report.summary.result != BuildResult.Succeeded)
                {
                    foreach (var step in report.steps)
                    {
                        if (step.messages.Any(message => message.type == LogType.Error || message.type == LogType.Exception))
                            Debug.Log($"[Costa UWP] Falha na etapa: {step.name}");
                    }
                    throw new InvalidOperationException($"UWP build failed: {report.summary.result} ({report.summary.totalErrors} errors, {report.summary.totalWarnings} warnings).");
                }

                Debug.Log($"UWP Visual Studio project generated at {output} ({report.summary.totalWarnings} warnings, {report.summary.totalTime}).");
            }
            finally
            {
                try
                {
                    if (savedProps.Count > 0)
                    {
                        var restoredObjects = new HashSet<SerializedObject>();
                        foreach (var entry in savedProps)
                        {
                            var prop = entry.Obj.FindProperty(entry.PropName);
                            if (prop != null)
                            {
                                if (entry.IsBool)
                                    prop.boolValue = entry.BoolValue;
                                else
                                    prop.intValue = entry.IntValue;
                                restoredObjects.Add(entry.Obj);
                            }
                        }
                        foreach (var so in restoredObjects)
                        {
                            so.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(so.targetObject);
                        }
                        AssetDatabase.SaveAssets();
                    }
                }
                catch (Exception restoreEx)
                {
                    Debug.LogWarning("[Costa UWP] Falha ao restaurar propriedades URP: " + restoreEx.Message);
                }

                try
                {
                    if (versaoAlterada)
                        PlayerSettings.bundleVersion = previousVersion;
                    PlayerSettings.SetScriptingBackend(NamedBuildTarget.WindowsStoreApps, previousBackend);
                    PlayerSettings.WSA.packageName = previousPackageName;
                    PlayerSettings.WSA.SetCapability(PlayerSettings.WSACapability.InternetClient, previousInternetClient);
                    PlayerSettings.WSA.SetCapability(PlayerSettings.WSACapability.InternetClientServer, previousInternetClientServer);
                    PlayerSettings.WSA.SetCapability(PlayerSettings.WSACapability.PrivateNetworkClientServer, previousPrivateNetworkClientServer);
                    EditorUserBuildSettings.wsaUWPBuildType = previousUwpBuildType;
                    EditorUserBuildSettings.wsaArchitecture = previousWsaArchitecture;
                }
                catch (Exception restoreEx)
                {
                    Debug.LogWarning("[Costa UWP] Falha ao restaurar PlayerSettings/UWP: " + restoreEx.Message);
                }

                try
                {
                    if (previousTarget != target &&
                        !EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.FromBuildTargetGroup(previousGroup), previousTarget))
                        Debug.LogWarning("[Costa UWP] Falha ao restaurar o build target ativo anterior.");
                }
                catch (Exception restoreEx)
                {
                    Debug.LogWarning("[Costa UWP] Falha ao restaurar o build target ativo: " + restoreEx.Message);
                }
            }

            // GameCI validates this exact success marker for custom build methods.
            Console.WriteLine("Build succeeded!");
        }
    }
}
