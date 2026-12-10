using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CostaLivre.Editor
{
    [InitializeOnLoad]
    internal static class CostaPolishValidationRunner
    {
        private const string Running = "Costa.Polish.Validation";

        static CostaPolishValidationRunner()
        {
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        [MenuItem("Costa Livre/Validação/Polimento")]
        public static void Run()
        {
            string profile = Environment.GetEnvironmentVariable("COSTA_VALIDATION_PROFILE");
            var comparison = Application.platform == RuntimePlatform.WindowsEditor
                ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            string profileFull = string.IsNullOrEmpty(profile) ? null :
                Path.GetFullPath(profile).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string persistentFull = Path.GetFullPath(Application.persistentDataPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (profileFull == null || !persistentFull.StartsWith(profileFull + Path.DirectorySeparatorChar, comparison))
                throw new InvalidOperationException("Use um perfil XDG_CONFIG_HOME isolado e indique-o em COSTA_VALIDATION_PROFILE.");

            const string controller = "Assets/HarborPrototype/Resources/Harbor/DirectionalGait.controller";
            if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controller) == null)
                CostaLocomotionAuthoring.Rebuild();
            EditorSceneManager.OpenScene("Assets/Scenes/HarborRun.unity");
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false))
                return;
            SessionState.SetBool(Running, false);
            var world = UnityEngine.Object.FindAnyObjectByType<HarborRun>();
            if (world == null)
            {
                Debug.LogError("CostaPolishValidationRunner: HarborRun not found in scene after entering Play Mode.");
                Finish(1);
                return;
            }

            try
            {
                world.ValidatePolish(Finish);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Finish(1);
            }
        }

        private static void Finish(int result)
        {
            if (Application.isBatchMode)
                EditorApplication.delayCall += () => EditorApplication.Exit(result);
            else
                EditorApplication.ExitPlaymode();
        }
    }
}
