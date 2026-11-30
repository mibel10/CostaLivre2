using UnityEngine;

namespace CostaLivre
{
    internal static class CostaBreakableGlass
    {
        internal static void TryBreak(Vector3 point, Vector3 velocity)
        {
            if (velocity.sqrMagnitude < 25f) return;
            Collider[] hits = Physics.OverlapSphere(point, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Renderer r = hits[i].GetComponent<Renderer>();
                if (r == null || !hits[i].enabled) continue;
                string n = (hits[i].name + " " + (r.sharedMaterial != null ? r.sharedMaterial.name : "")).ToLowerInvariant();
                if (!n.Contains("glass") && !n.Contains("window") && !n.Contains("vidro") && !n.Contains("janela")) continue;
                hits[i].enabled = false;
                r.enabled = false;
                for (int s = 0; s < 6; s++)
                {
                    GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    shard.transform.position = point + Random.insideUnitSphere * 0.4f;
                    shard.transform.localScale = Vector3.one * Random.Range(0.03f, 0.09f);
                    var sr = shard.GetComponent<Renderer>();
                    if (sr != null) sr.sharedMaterial = r.sharedMaterial;
                    Rigidbody rb = shard.AddComponent<Rigidbody>();
                    rb.mass = 0.05f;
                    rb.AddExplosionForce(120f, point, 2f);
                    Object.Destroy(shard, 4f);
                }
                break;
            }
        }
    }
}
