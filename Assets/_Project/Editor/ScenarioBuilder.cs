using System;
using UnityEngine;
using UnityEditor;

namespace CostaLivre.Scenarios
{
    /// <summary>
    /// Utilitarios de blockout procedural para cenarios AAA.
    /// </summary>
    public static class ScenarioBuilder
    {
        public static GameObject Root(string name)
        {
            var go = new GameObject(name);
            go.transform.position = Vector3.zero;
            return go;
        }

        public static Material Mat(string name, Color albedo, float metallic = 0f, float smoothness = 0.5f, Color? emission = null, bool transparent = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader);
            m.name = name;
            m.SetColor("_BaseColor", albedo);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            if (transparent)
            {
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 0);
                m.renderQueue = 3000;
            }
            return m;
        }

        public static GameObject Box(string name, Vector3 pos, Vector3 size, Material mat, Transform parent = null, bool collider = true, bool staticFlag = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = size;
            if (parent != null) go.transform.SetParent(parent, true);
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            if (staticFlag) go.isStatic = true;
            return go;
        }

        public static GameObject Plane(string name, Vector3 pos, Vector3 size, Material mat, Transform parent = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(size.x / 10f, 1f, size.z / 10f);
            if (parent != null) go.transform.SetParent(parent, true);
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        public static GameObject Sphere(string name, Vector3 pos, float radius, Material mat, Transform parent = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * radius * 2f;
            if (parent != null) go.transform.SetParent(parent, true);
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        public static GameObject Cylinder(string name, Vector3 pos, float radius, float height, Material mat, Transform parent = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
            if (parent != null) go.transform.SetParent(parent, true);
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        public static GameObject Capsule(string name, Vector3 pos, float radius, float height, Material mat, Transform parent = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
            if (parent != null) go.transform.SetParent(parent, true);
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        public static Light AddLight(string name, Transform parent, Vector3 pos, LightType type, Color color, float intensity, float range = 20f, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        public static AudioSource AddAudio(string name, Transform parent, Vector3 pos, AudioClip clip, bool loop, float volume, float minDist = 2f, float maxDist = 40f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var a = go.AddComponent<AudioSource>();
            a.clip = clip;
            a.loop = loop;
            a.volume = volume;
            a.spatialBlend = 1f;
            a.minDistance = minDist;
            a.maxDistance = maxDist;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            return a;
        }

        public static ParticleSystem AddParticles(string name, Transform parent, Vector3 pos, int count, Color color, float size, float lifetime, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = color;
            main.startSize = size;
            main.startLifetime = lifetime;
            main.maxParticles = count * 4;
            main.loop = loop;
            var em = ps.emission;
            em.rateOverTime = count;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            return ps;
        }

        public static void SavePrefab(GameObject go, string path)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(go, path);
        }

        public static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parts = path.Split('/');
                string cur = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = cur + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(cur, parts[i]);
                    cur = next;
                }
            }
        }
    }
}
