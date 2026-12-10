using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaWorldDamage
    {
        internal enum Surface { Concrete, Metal, Wood, Glass, Earth }

        private sealed class Piece
        {
            internal int Index;
            internal GameObject Object;
            internal int Limit;
            internal int Damage;
            internal Surface Material;
            internal Vector3 Rest;
            internal Quaternion RestRotation;
            internal Collider Collider;
            internal Renderer Renderer;
            internal float FellAt;
        }

        private readonly Dictionary<Collider, Surface> surfaces = new();
        private readonly Dictionary<Collider, int> indices = new();
        private readonly List<Piece> pieces = new();
        private readonly List<Piece> toppling = new();
        private readonly MaterialPropertyBlock color = new();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private int[] snapshot;
        private readonly Collider[] vehicleGlassHits = new Collider[24];

        internal void BreakGlassAtBumper(Vector3 position, float yaw, float speed, float length)
        {
            if (Mathf.Abs(speed) <= 8f)
                return;
            Vector3 bumper = position + Vector3.up * .75f +
                Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (Mathf.Sign(speed) * length * .5f);
            int count = Physics.OverlapSphereNonAlloc(bumper, .8f, vehicleGlassHits,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = vehicleGlassHits[i];
                if (Resolve(hit) == Surface.Glass)
                    Hit(hit, int.MaxValue);
            }
        }

        internal void Mark(GameObject target, Surface surface, int durability)
        {
            if (!target.TryGetComponent(out Collider collider))
                return;
            surfaces[collider] = surface;
            if (durability <= 0)
                return;
            indices[collider] = pieces.Count;
            pieces.Add(new Piece
            {
                Index = pieces.Count, Object = target, Limit = durability, Material = surface, Collider = collider,
                Rest = target.transform.localPosition, RestRotation = target.transform.localRotation,
                Renderer = target.GetComponent<Renderer>()
            });
            snapshot = null;
        }

        internal Surface Resolve(Collider collider) =>
            surfaces.TryGetValue(collider, out Surface surface) ? surface : Surface.Concrete;

        internal bool Hit(Collider collider, int power)
        {
            if (!indices.TryGetValue(collider, out int index))
                return false;
            Piece piece = pieces[index];
            if (piece.Damage >= piece.Limit)
                return false;
            Set(piece, piece.Damage + Mathf.Clamp(power, 0, piece.Limit - piece.Damage));
            return piece.Damage >= piece.Limit;
        }

        internal int[] Capture()
        {
            if (snapshot == null)
            {
                snapshot = new int[pieces.Count];
                for (int i = 0; i < pieces.Count; i++)
                    snapshot[i] = pieces[i].Damage;
            }
            return snapshot;
        }

        internal void Apply(int[] state)
        {
            if (state?.Length != pieces.Count)
                return;
            for (int i = 0; i < pieces.Count; i++)
                Set(pieces[i], Mathf.Clamp(state[i], 0, pieces[i].Limit));
        }

        internal void Reset()
        {
            foreach (Piece piece in pieces)
                Set(piece, 0);
            CostaKnockdownProp.RestoreAll();
        }

        internal void Animate()
        {
            for (int i = toppling.Count - 1; i >= 0; i--)
            {
                Piece piece = toppling[i];
                float t = Mathf.Clamp01((Time.unscaledTime - piece.FellAt) / .39f);
                piece.Object.transform.SetLocalPositionAndRotation(
                    piece.Rest + new Vector3(.12f * t, -.046f * Mathf.Sin(t * Mathf.PI), .28f * t),
                    piece.RestRotation * Quaternion.Euler(Mathf.SmoothStep(0, 90, t), 8f * t, 0));
                if (t >= 1)
                    toppling.RemoveAt(i);
            }
        }

        private void Set(Piece piece, int damage)
        {
            if (piece.Damage == damage)
                return;
            bool wasBroken = piece.Damage >= piece.Limit;
            piece.Damage = damage;
            if (snapshot != null)
                snapshot[piece.Index] = damage;
            bool intact = damage < piece.Limit;
            if (piece.Material == Surface.Wood)
            {
                piece.Collider.enabled = intact;
                if (!intact && !wasBroken)
                {
                    piece.FellAt = Time.unscaledTime;
                    toppling.Add(piece);
                }
                else if (intact && wasBroken)
                {
                    toppling.Remove(piece);
                    piece.Object.transform.SetLocalPositionAndRotation(piece.Rest, piece.RestRotation);
                }
                return;
            }
            if (piece.Object.activeSelf != intact)
                piece.Object.SetActive(intact);
            if (piece.Material == Surface.Concrete && piece.Renderer != null)
            {
                piece.Renderer.GetPropertyBlock(color);
                color.SetColor(BaseColor, piece.Renderer.sharedMaterial.color * Mathf.Lerp(1, .62f, damage / (float)piece.Limit));
                piece.Renderer.SetPropertyBlock(color);
            }
        }
    }

    /// <summary>
    /// Enables realistic Rigidbody knockdown and 45s auto-respawn for street lamps and trees hit by vehicles.
    /// </summary>
    internal sealed class CostaKnockdownProp : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private Collider propCollider;
        private Vector3 restLocalPos;
        private Quaternion restLocalRot;
        private int originalLayer;
        private Rigidbody rb;
        private Renderer[] renderers;
        private Color[] originalColors;
        private MaterialPropertyBlock mpb;
        private float settleAt;
        private float respawnAt;
        private Camera cachedCamera;
        private static readonly List<CostaKnockdownProp> registrados = new();

        internal bool IsKnocked { get; private set; }

        internal static void Attach(GameObject propRoot, Collider collider)
        {
            if (propRoot == null || collider == null)
                return;
            CostaKnockdownProp prop = propRoot.AddComponent<CostaKnockdownProp>();
            prop.propCollider = collider;
            prop.restLocalPos = propRoot.transform.localPosition;
            prop.restLocalRot = propRoot.transform.localRotation;
            prop.originalLayer = collider.gameObject.layer;
            prop.mpb = new MaterialPropertyBlock();
            prop.AnexarDifusorDoPoste();
            prop.CapturarRenderizadores();
            registrados.Add(prop);
        }

        // Copas e frondes são criados depois do Attach: recapturar antes da queda inclui-os no fade.
        private void CapturarRenderizadores()
        {
            renderers = GetComponentsInChildren<Renderer>();
            originalColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                originalColors[i] = r != null && r.sharedMaterial != null ? r.sharedMaterial.color : Color.white;
            }
        }

        // O difusor do poste nasce na raiz do mundo, fora da subárvore: sem o vínculo ele
        // ficaria flutuando após a queda (e seria combinado no streaming externo).
        private void AnexarDifusorDoPoste()
        {
            Transform carenagem = null;
            for (int i = 0; i < transform.childCount && carenagem == null; i++)
                if (transform.GetChild(i).name == "Luminária • liga pintada")
                    carenagem = transform.GetChild(i);
            Transform pai = transform.parent;
            if (carenagem == null || pai == null)
                return;
            Vector3 ponta = carenagem.position + carenagem.forward * .67f;
            Transform difusor = null;
            float melhor = 2.25f;
            for (int i = pai.childCount - 1; i >= 0 && melhor > .09f; i--)
            {
                Transform irmao = pai.GetChild(i);
                if (irmao.name != "Street lamp diffuser")
                    continue;
                float distancia = (irmao.position - ponta).sqrMagnitude;
                if (distancia < melhor)
                {
                    difusor = irmao;
                    melhor = distancia;
                }
            }
            if (difusor != null)
                difusor.SetParent(transform, true);
        }

        internal void KnockDown(Vector3 carVelocity, Vector3 hitPoint)
        {
            if (IsKnocked || propCollider == null)
                return;
            CapturarRenderizadores();
            IsKnocked = true;
            respawnAt = Time.time + 45f;
            settleAt = Time.time + 3.5f;

            propCollider.gameObject.layer = 2; // Ignore Raycast while falling so car passes smoothly
            rb = gameObject.GetComponent<Rigidbody>();
            if (rb == null)
                rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.mass = 1.8f;
            rb.linearDamping = 0.35f;
            rb.angularDamping = 0.45f;

            Vector3 impulse = carVelocity * 1.25f + Vector3.up * Mathf.Clamp(carVelocity.magnitude * 0.32f, 2.5f, 6.5f);
            rb.AddForceAtPosition(impulse, hitPoint, ForceMode.VelocityChange);
            Vector3 torqueAxis = Vector3.Cross(Vector3.up, carVelocity.normalized);
            rb.AddTorque(torqueAxis * 12f, ForceMode.VelocityChange);
        }

        private void Update()
        {
            if (!IsKnocked)
                return;
            if (rb != null && !rb.isKinematic && Time.time >= settleAt)
            {
                rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                rb.isKinematic = true;
                if (propCollider != null)
                    propCollider.enabled = false;
            }
            if (Time.time >= respawnAt - 3f)
            {
                float fade = Mathf.Clamp01((respawnAt - Time.time) / 3f);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    Color c = originalColors[i];
                    c.a *= fade;
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    r.SetPropertyBlock(mpb);
                }
            }
            if (Time.time >= respawnAt)
            {
                if (cachedCamera == null)
                    cachedCamera = Camera.main;
                Camera cam = cachedCamera;
                if (cam != null && (cam.transform.position - transform.position).sqrMagnitude < 25f * 25f)
                {
                    respawnAt = Time.time + 5f;
                    return;
                }
                Restore();
            }
        }

        internal void Restore()
        {
            if (rb != null)
            {
                Destroy(rb);
                rb = null;
            }
            transform.localPosition = restLocalPos;
            transform.localRotation = restLocalRot;
            for (int i = 0; renderers != null && i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, originalColors[i]);
                mpb.SetColor(ColorId, originalColors[i]);
                r.SetPropertyBlock(mpb);
            }
            if (propCollider != null)
            {
                propCollider.gameObject.layer = originalLayer;
                propCollider.enabled = true;
            }
            IsKnocked = false;
        }

        internal static void RestoreAll()
        {
            for (int i = registrados.Count - 1; i >= 0; i--)
                if (registrados[i].IsKnocked)
                    registrados[i].Restore();
        }

        private void OnDestroy() => registrados.Remove(this);
    }
}
