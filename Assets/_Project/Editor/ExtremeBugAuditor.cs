using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace CostaLivre.Scenarios.Editor
{
    public static class ExtremeBugAuditor
    {
        struct Issue { public string scene; public string go; public string msg; }
        static readonly List<Issue> issues = new List<Issue>();

        [MenuItem("Costa Livre/QA/Run Extreme Audit (3 passes)")]
        public static void RunThreePasses()
        {
            string[] scenes = GetSceneFiles();
            string[] prefabs = GetPrefabFiles();
            for (int pass = 1; pass <= 3; pass++)
            {
                issues.Clear();
                Debug.Log("===== QA AUDIT PASS " + pass + " =====");
                AuditScenes(scenes);
                AuditPrefabs(prefabs);
                WriteReport(pass);
                Debug.Log("Pass " + pass + " issues: " + issues.Count);
                if (issues.Count == 0) { Debug.Log("ZERO DEFECTS reached on pass " + pass); break; }
            }
        }

        [MenuItem("Costa Livre/QA/Run Extreme Audit (single)")]
        public static void RunSingle()
        {
            string[] scenes = GetSceneFiles();
            string[] prefabs = GetPrefabFiles();
            issues.Clear();
            AuditScenes(scenes);
            AuditPrefabs(prefabs);
            WriteReport(1);
            Debug.Log("Audit issues: " + issues.Count);
        }

        [MenuItem("Costa Livre/QA/Apply Extreme Audit Auto-Fixes...", false, 201)]
        public static void RunAutoFix()
        {
            string[] scenes = GetSceneFiles();
            string[] prefabs = GetPrefabFiles();
            if (HasModifiedOpenScenes())
            {
                EditorUtility.DisplayDialog("Extreme Audit - Auto-Fix cancelado",
                    "Há cenas abertas com alterações não salvas. Salve-as ou feche-as antes de aplicar correções; nenhuma alteração foi feita.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Confirmar Auto-Fix",
                    "Esta ação pode alterar e salvar cenas e prefabs do projeto. Deseja continuar?", "Aplicar correções", "Cancelar"))
                return;

            AutoFix(scenes, prefabs);
            issues.Clear();
            AuditScenes(scenes);
            AuditPrefabs(prefabs);
            WriteReport(1);
            Debug.Log("Audit issues after explicit Auto-Fix: " + issues.Count);
        }

        static bool HasModifiedOpenScenes()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty) return true;
            return false;
        }

        static bool IsSceneOpen(string path)
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (string.Equals(EditorSceneManager.GetSceneAt(i).path, path, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static string[] GetSceneFiles()
        {
            if (!Directory.Exists("Assets/_Project")) return Array.Empty<string>();
            return Directory.GetFiles("Assets/_Project", "*.unity", SearchOption.AllDirectories);
        }

        static string[] GetPrefabFiles()
        {
            if (!Directory.Exists("Assets/_Project")) return Array.Empty<string>();
            return Directory.GetFiles("Assets/_Project", "*.prefab", SearchOption.AllDirectories);
        }

        static void AuditScenes(string[] scenes)
        {
            foreach (var s in scenes)
            {
                if (string.IsNullOrEmpty(s)) continue;
                try
                {
                    bool wasOpen = IsSceneOpen(s);
                    var scene = EditorSceneManager.OpenScene(s, OpenSceneMode.Additive);
                    if (!scene.IsValid()) continue;
                    foreach (var root in scene.GetRootGameObjects())
                        AuditGO(root, s);
                    if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
                }
                catch (Exception ex)
                {
                    issues.Add(new Issue { scene = s, go = "<scene>", msg = "Failed to open scene: " + ex.Message });
                }
            }
        }

        static void AuditPrefabs(string[] prefabs)
        {
            foreach (var p in prefabs)
            {
                if (string.IsNullOrEmpty(p)) continue;
                try
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    if (go != null) AuditGO(go, p);
                }
                catch (Exception ex)
                {
                    issues.Add(new Issue { scene = p, go = "<prefab>", msg = "Failed to load prefab: " + ex.Message });
                }
            }
        }

        static void AuditGO(GameObject go, string ctx)
        {
            if (go == null) return;
            // negative scale
            Vector3 ls = go.transform.localScale;
            if (ls.x < 0 || ls.y < 0 || ls.z < 0)
                issues.Add(new Issue { scene = ctx, go = PathOf(go), msg = "Negative scale" });
            // missing scripts
            var comps = go.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                var c = comps[i];
                if (c == null) { issues.Add(new Issue { scene = ctx, go = PathOf(go), msg = "Missing Script component" }); continue; }
                var r = c as Renderer;
                if (r != null && r.sharedMaterial == null)
                    issues.Add(new Issue { scene = ctx, go = PathOf(go), msg = "Missing Material on renderer" });
                var mc = c as MeshCollider;
                if (mc != null && !mc.convex)
                {
                    var rb = go.GetComponent<Rigidbody>();
                    if (rb != null && !rb.isKinematic)
                        issues.Add(new Issue { scene = ctx, go = PathOf(go), msg = "Non-convex MeshCollider on dynamic Rigidbody" });
                    if (mc.isTrigger)
                        issues.Add(new Issue { scene = ctx, go = PathOf(go), msg = "Non-convex MeshCollider marked trigger" });
                }
            }
            // capsule/character min passage check (colliders on small objects) - informational
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
                AuditGO(t.GetChild(i).gameObject, ctx);
        }

        static string PathOf(GameObject go)
        {
            if (go == null) return "<null>";
            string p = go.name;
            var t = go.transform.parent;
            while (t != null) { p = t.name + "/" + p; t = t.parent; }
            return p;
        }

        static void AutoFix(string[] scenes, string[] prefabs)
        {
            // Safe fixes: negative scale and non-convex trigger MeshCollider.
            // Missing script components are reported but not auto-removed.
            foreach (var s in scenes)
            {
                if (string.IsNullOrEmpty(s)) continue;
                try
                {
                    bool wasOpen = IsSceneOpen(s);
                    var scene = EditorSceneManager.OpenScene(s, OpenSceneMode.Additive);
                    if (!scene.IsValid()) continue;
                    bool changed = false;
                    foreach (var root in scene.GetRootGameObjects())
                        changed |= FixGO(root);
                    if (changed) EditorSceneManager.SaveScene(scene);
                    if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[ExtremeBugAuditor] AutoFix scene failed: " + s + " :: " + ex.Message);
                }
            }

            bool prefabChanged = false;
            foreach (var p in prefabs)
            {
                if (string.IsNullOrEmpty(p)) continue;
                try
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    if (go == null) continue;
                    if (FixGO(go))
                    {
                        PrefabUtility.SavePrefabAsset(go);
                        prefabChanged = true;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[ExtremeBugAuditor] AutoFix prefab failed: " + p + " :: " + ex.Message);
                }
            }
            if (prefabChanged) AssetDatabase.SaveAssets();
        }

        static bool FixGO(GameObject go)
        {
            if (go == null) return false;
            bool changed = false;
            var ls = go.transform.localScale;
            if (ls.x < 0 || ls.y < 0 || ls.z < 0)
            {
                go.transform.localScale = new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z));
                changed = true;
            }
            var mc = go.GetComponent<MeshCollider>();
            if (mc != null && !mc.convex && mc.isTrigger)
            {
                mc.isTrigger = false;
                changed = true;
            }
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
                changed |= FixGO(t.GetChild(i).gameObject);
            return changed;
        }

        static void WriteReport(int pass)
        {
            var lines = new List<string>(issues.Count + 4);
            lines.Add("# QA EXTREME AUDIT REPORT - Pass " + pass);
            lines.Add("Generated: " + DateTime.Now);
            lines.Add("Total issues: " + issues.Count);
            lines.Add("");
            foreach (var i in issues)
                lines.Add("- [" + i.scene + "] " + i.go + " :: " + i.msg);
            try
            {
                File.WriteAllText("QA_EXTREME_AUDIT_REPORT.md", string.Join("\n", lines));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ExtremeBugAuditor] Failed to write report: " + ex.Message);
            }
        }
    }
}
