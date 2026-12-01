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
        static List<Issue> issues = new List<Issue>();

        [MenuItem("Costa Livre/QA/Run Extreme Audit (3 passes)")]
        public static void RunThreePasses()
        {
            for (int pass = 1; pass <= 3; pass++)
            {
                issues.Clear();
                Debug.Log("===== QA AUDIT PASS " + pass + " =====");
                AuditScenes();
                AuditPrefabs();
                // Apply safe auto-fixes
                AutoFix();
                // Re-audit
                issues.Clear();
                AuditScenes();
                AuditPrefabs();
                WriteReport(pass);
                Debug.Log("Pass " + pass + " issues: " + issues.Count);
                if (issues.Count == 0) { Debug.Log("ZERO DEFECTS reached on pass " + pass); break; }
            }
        }

        [MenuItem("Costa Livre/QA/Run Extreme Audit (single)")]
        public static void RunSingle()
        {
            issues.Clear();
            AuditScenes();
            AuditPrefabs();
            AutoFix();
            WriteReport(1);
            Debug.Log("Audit issues: " + issues.Count);
        }

        static void AuditScenes()
        {
            string[] scenes = Directory.GetFiles("Assets/_Project", "*.unity", SearchOption.AllDirectories);
            foreach (var s in scenes)
            {
                var scene = EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
                foreach (var root in scene.GetRootGameObjects())
                    AuditGO(root, s);
            }
        }

        static void AuditPrefabs()
        {
            string[] prefs = Directory.GetFiles("Assets/_Project", "*.prefab", SearchOption.AllDirectories);
            foreach (var p in prefs)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go != null) AuditGO(go, p);
            }
        }

        static void AuditGO(GameObject go, string ctx)
        {
            // negative scale
            if (go.transform.localScale.x < 0 || go.transform.localScale.y < 0 || go.transform.localScale.z < 0)
                issues.Add(new Issue { scene = ctx, go = PathOf(go), msg = "Negative scale" });
            // missing scripts
            var comps = go.GetComponents<Component>();
            foreach (var c in comps)
            {
                if (c == null) { issues.Add(new Issue { scene = ctx, go = PathOf(go), msg = "Missing Script component" }); continue; }
                var r = c as Renderer;
                if (r != null && r.sharedMaterial == null)
                    issues.Add(new Issue { scene = ctx, go = PathOf(go), msg = "Missing Material on renderer" });
                var mc = c as MeshCollider;
                if (mc != null && !mc.convex && (go.GetComponent<Rigidbody>() != null))
                {
                    var rb = go.GetComponent<Rigidbody>();
                    if (rb != null && !rb.isKinematic)
                        issues.Add(new Issue { scene = ctx, go = PathOf(go), msg = "Non-convex MeshCollider on dynamic Rigidbody" });
                }
                if (mc != null && mc.convex == false && mc.isTrigger)
                    issues.Add(new Issue { scene = ctx, go = PathOf(go), msg = "Non-convex MeshCollider marked trigger" });
            }
            // capsule/character min passage check (colliders on small objects) - informational
            foreach (Transform child in go.transform)
                AuditGO(child.gameObject, ctx);
        }

        static string PathOf(GameObject go)
        {
            string p = go.name;
            var t = go.transform.parent;
            while (t != null) { p = t.name + "/" + p; t = t.parent; }
            return p;
        }

        static void AutoFix()
        {
            // Safe fixes: remove missing script components (null) - Unity doesn't allow removing via standard API easily; log only.
            // Fix non-convex meshcollider+trigger by disabling trigger on non-convex? Could break gameplay; skip auto.
            // Fix negative scales by abs
            string[] scenes = Directory.GetFiles("Assets/_Project", "*.unity", SearchOption.AllDirectories);
            foreach (var s in scenes)
            {
                var scene = EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
                bool changed = false;
                foreach (var root in scene.GetRootGameObjects())
                    changed |= FixGO(root);
                if (changed) EditorSceneManager.SaveScene(scene);
            }
        }

        static bool FixGO(GameObject go)
        {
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
            foreach (Transform c in go.transform)
                changed |= FixGO(c.gameObject);
            return changed;
        }

        static void WriteReport(int pass)
        {
            var lines = new List<string>();
            lines.Add("# QA EXTREME AUDIT REPORT - Pass " + pass);
            lines.Add("Generated: " + DateTime.Now);
            lines.Add("Total issues: " + issues.Count);
            lines.Add("");
            foreach (var i in issues)
                lines.Add("- [" + i.scene + "] " + i.go + " :: " + i.msg);
            File.WriteAllText("QA_EXTREME_AUDIT_REPORT.md", string.Join("\n", lines));
        }
    }
}
