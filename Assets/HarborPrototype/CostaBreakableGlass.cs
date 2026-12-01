using System;
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaBreakableGlass
    {
        private static readonly Collider[] Hits = new Collider[24];

        private static bool IsGlassName(string value) =>
            value.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0 ||
            value.IndexOf("window", StringComparison.OrdinalIgnoreCase) >= 0 ||
            value.IndexOf("vidro", StringComparison.OrdinalIgnoreCase) >= 0 ||
            value.IndexOf("janela", StringComparison.OrdinalIgnoreCase) >= 0;

        internal static void TryBreak(Vector3 point, Vector3 velocity)
        {
            if (velocity.sqrMagnitude < 25f) return;
            int hitCount = Physics.OverlapSphereNonAlloc(point, 1.2f, Hits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = Hits[i];
                if (hit == null || !hit.enabled) continue;
                Renderer r = hit.GetComponent<Renderer>();
                if (r == null) continue;
                bool glass = IsGlassName(hit.name);
                if (!glass)
                {
                    Material shared = r.sharedMaterial;
                    glass = shared != null && IsGlassName(shared.name);
                }
                if (!glass) continue;
                hit.enabled = false;
                r.enabled = false;
                Material shardMaterial = r.sharedMaterial;
                for (int s = 0; s < 6; s++)
                {
                    GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    shard.transform.position = point + UnityEngine.Random.insideUnitSphere * 0.4f;
                    shard.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.03f, 0.09f);
                    var sr = shard.GetComponent<Renderer>();
                    if (sr != null && shardMaterial != null) sr.sharedMaterial = shardMaterial;
                    Rigidbody rb = shard.AddComponent<Rigidbody>();
                    rb.mass = 0.05f;
                    rb.AddExplosionForce(120f, point, 2f);
                    UnityEngine.Object.Destroy(shard, 4f);
                }
                break;
            }
        }
    }
}
