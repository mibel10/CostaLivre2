using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Só para objetos do cenário, na thread principal. O teto limita blocos vazios
    // em espera, nunca a quantidade de destroços, nem o que cada jogador vê.
    internal static class CostaBlocosDoCenario
    {
        private static readonly MaterialPropertyBlock[] livres = new MaterialPropertyBlock[64];
        private static int quantidade;

        internal static MaterialPropertyBlock Alugar()
        {
            if (quantidade == 0) return new MaterialPropertyBlock();
            MaterialPropertyBlock bloco = livres[--quantidade];
            livres[quantidade] = null;
            return bloco;
        }

        internal static void Devolver(ref MaterialPropertyBlock bloco)
        {
            MaterialPropertyBlock devolvido = bloco;
            bloco = null;
            if (devolvido == null || quantidade == livres.Length) return;
            devolvido.Clear();
            livres[quantidade++] = devolvido;
        }
    }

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
            internal MaterialPropertyBlock BlocoOriginal;
            internal float FellAt;
        }

        private readonly Dictionary<Collider, Surface> surfaces = new();
        private readonly Dictionary<Collider, int> indices = new();
        private readonly List<Piece> pieces = new();
        private readonly List<Piece> toppling = new();
        private readonly MaterialPropertyBlock color = new();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorAlternativa = Shader.PropertyToID("_Color");
        private int[] snapshot;
        private readonly Collider[] vehicleGlassHits = new Collider[24];

        internal bool BreakGlassAtBumper(Vector3 position, float yaw, float speed, float length)
        {
            if (Mathf.Abs(speed) <= 8f)
                return false;
            Vector3 bumper = position + Vector3.up * .75f +
                Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (Mathf.Sign(speed) * length * .5f);
            int count = Physics.OverlapSphereNonAlloc(bumper, .8f, vehicleGlassHits,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool quebrou = false;
            for (int i = 0; i < count; i++)
            {
                Collider hit = vehicleGlassHits[i];
                if (Resolve(hit) == Surface.Glass && Hit(hit, int.MaxValue))
                    quebrou = true;
            }
            return quebrou;
        }

        // Para sólidos já configurados pelo criador do mapa, sem acrescentar
        // um item destrutível nem tocar no snapshot.
        internal void MarcarSuperficie(Collider collider, Surface surface) => surfaces[collider] = surface;

        internal void Mark(GameObject target, Surface surface, int durability)
        {
            if (!target.TryGetComponent(out Collider collider))
                return;
            MarcarSuperficie(collider, surface);
            if (durability <= 0)
                return;
            indices[collider] = pieces.Count;
            target.transform.GetLocalPositionAndRotation(out Vector3 rest, out Quaternion rotation);
            pieces.Add(new Piece
            {
                Index = pieces.Count, Object = target, Limit = durability, Material = surface, Collider = collider,
                Rest = rest, RestRotation = rotation,
                Renderer = target.GetComponent<Renderer>()
            });
            snapshot = null;
        }

        // Só para um objeto transitório que nunca entrou no snapshot.
        internal bool RemoverSuperficieTemporaria(Collider collider) =>
            !ReferenceEquals(collider, null) && !indices.ContainsKey(collider) && surfaces.Remove(collider);

        internal Surface Resolve(Collider collider) =>
            collider != null && surfaces.TryGetValue(collider, out Surface surface) ? surface : Surface.Concrete;

        internal bool Hit(Collider collider, int power)
        {
            if (collider == null || !indices.TryGetValue(collider, out int index))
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
            {
                Piece piece = pieces[i];
                // O cliente recebe muitas peças sem alteração. Compare com a
                // peça, não com a identidade do array que a rede pode reutilizar.
                int damage = state[i];
                if (damage != piece.Damage)
                    Set(piece, Mathf.Clamp(damage, 0, piece.Limit));
            }
        }

        internal void Reset()
        {
            foreach (Piece piece in pieces)
                Set(piece, 0);
            CostaKnockdownProp.RestoreAll();
        }

        internal void Animate()
        {
            if (toppling.Count == 0) return;
            float now = Time.unscaledTime;
            int ultimaFase = 0;
            bool faseValida = false;
            Vector3 deslocamento = default;
            Quaternion inclinacao = default;
            for (int i = toppling.Count - 1; i >= 0; i--)
            {
                Piece piece = toppling[i];
                GameObject alvo = piece.Object;
                if (alvo == null)
                {
                    toppling.RemoveAt(i);
                    continue;
                }
                float t = Mathf.Clamp01((now - piece.FellAt) / .39f);
                // Peças vizinhas no lote podem começar a cair no mesmo quadro.
                int fase = System.BitConverter.SingleToInt32Bits(t);
                if (!faseValida || ultimaFase != fase)
                {
                    faseValida = true;
                    ultimaFase = fase;
                    deslocamento = new Vector3(.12f * t, -.046f * Mathf.Sin(t * Mathf.PI), .28f * t);
                    inclinacao = Quaternion.Euler(Mathf.SmoothStep(0, 90, t), 8f * t, 0);
                }
                alvo.transform.SetLocalPositionAndRotation(piece.Rest + deslocamento, piece.RestRotation * inclinacao);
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
            // O fim da sessão pode chegar depois que a cena removeu algumas
            // peças. Atualize o estado lógico no mesmo índice sem acessar Unity.
            GameObject alvo = piece.Object;
            if (alvo == null)
            {
                if (wasBroken && piece.Material == Surface.Wood) toppling.Remove(piece);
                CostaBlocosDoCenario.Devolver(ref piece.BlocoOriginal);
                return;
            }

            bool intact = damage < piece.Limit;
            if (piece.Material == Surface.Wood)
            {
                if (piece.Collider != null) piece.Collider.enabled = intact;
                if (!intact && !wasBroken)
                {
                    piece.FellAt = Time.unscaledTime;
                    toppling.Add(piece);
                }
                else if (intact && wasBroken)
                {
                    toppling.Remove(piece);
                    alvo.transform.SetLocalPositionAndRotation(piece.Rest, piece.RestRotation);
                }
                return;
            }
            if (alvo.activeSelf != intact)
                alvo.SetActive(intact);
            if (piece.Material == Surface.Concrete)
                AtualizarCorDoConcreto(piece);
        }

        private void AtualizarCorDoConcreto(Piece peca)
        {
            Renderer malha = peca.Renderer;
            if (peca.Damage == 0 || malha == null)
            {
                // Devolver também a ausência de bloco, sem fixar a cor do material
                // no renderer em futuras trocas de qualidade ou iluminação.
                if (peca.BlocoOriginal != null)
                {
                    if (malha != null)
                        malha.SetPropertyBlock(peca.BlocoOriginal.isEmpty ? null : peca.BlocoOriginal);
                    CostaBlocosDoCenario.Devolver(ref peca.BlocoOriginal);
                }
                return;
            }

            Material material = malha.sharedMaterial;
            if (material == null) return;
            int propriedade = BaseColor;
            if (!material.HasProperty(BaseColor))
            {
                if (!material.HasProperty(ColorAlternativa)) return;
                propriedade = ColorAlternativa;
            }

            // Captura local no primeiro dano, não em cada pacote nem para toda a cidade.
            // Um segundo impacto parte da mesma cor intacta, nunca da já escurecida.
            if (peca.BlocoOriginal == null)
            {
                peca.BlocoOriginal = CostaBlocosDoCenario.Alugar();
                malha.GetPropertyBlock(peca.BlocoOriginal);
            }
            Color tinta = peca.BlocoOriginal.HasColor(propriedade)
                ? peca.BlocoOriginal.GetColor(propriedade) : material.GetColor(propriedade);
            float brilho = Mathf.Lerp(1f, .62f, peca.Damage / (float)peca.Limit);
            tinta.r *= brilho;
            tinta.g *= brilho;
            tinta.b *= brilho;
            malha.GetPropertyBlock(color);
            color.SetColor(propriedade, tinta);
            malha.SetPropertyBlock(color);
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
        private MaterialPropertyBlock[] antesDaQueda;
        private MaterialPropertyBlock mpb;
        private bool aguardandoRetorno;
        private float proximaConsulta;
        private float settleAt;
        private float respawnAt;
        private static Camera[] camerasDeRetorno = new Camera[4];
        private static readonly List<CostaKnockdownProp> registrados = new();

        internal enum TipoProp { Padrao, Poste, Hidrante, Mobiliario }
        internal static event System.Action<TipoProp, Vector3, Vector3> AoDerrubarProp;

        internal bool IsKnocked { get; private set; }
        internal TipoProp Tipo { get; private set; }

        private HarborStreetLights rede;
        private Renderer difusor;
        private int indiceDoPoste;

        internal void MarcarTipo(TipoProp tipo) => Tipo = tipo;

        internal static CostaKnockdownProp Attach(GameObject propRoot, Collider collider)
        {
            if (propRoot == null || collider == null)
                return null;
            CostaKnockdownProp prop = propRoot.AddComponent<CostaKnockdownProp>();
            prop.propCollider = collider;
            propRoot.transform.GetLocalPositionAndRotation(out prop.restLocalPos, out prop.restLocalRot);
            prop.originalLayer = collider.gameObject.layer;
            // O collider continua elegível ao BoxCast. Não há Update, Rigidbody,
            // registro estático ou blocos de material para a cidade inteira em pé.
            prop.enabled = false;
            return prop;
        }

        // Capture uma única vez, só no início do fade. Copas, folhas e difusores
        // já foram anexados; preserve também a tonalidade particular de cada árvore.
        private void IniciarEsmaecimento()
        {
            mpb = CostaBlocosDoCenario.Alugar();
            renderers = GetComponentsInChildren<Renderer>(true);
            antesDaQueda = new MaterialPropertyBlock[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].HasPropertyBlock()) continue;
                antesDaQueda[i] = CostaBlocosDoCenario.Alugar();
                renderers[i].GetPropertyBlock(antesDaQueda[i]);
            }
        }

        // Vínculo explícito: não procurar pela primeira luminária com nome
        // semelhante entre todos os irmãos da cidade durante a construção.
        internal void LigarPoste(HarborStreetLights luzes, int id, Renderer emissor)
        {
            rede = luzes;
            indiceDoPoste = id;
            difusor = emissor;
            Tipo = TipoProp.Poste;
            difusor.transform.SetParent(transform, true);
        }

        internal void KnockDown(Vector3 carVelocity, Vector3 hitPoint)
        {
            if (IsKnocked || propCollider == null)
                return;
            IsKnocked = true;
            rede?.Alimentar(indiceDoPoste, false);
            if (difusor != null) difusor.enabled = false;
            AoDerrubarProp?.Invoke(Tipo, hitPoint, Vector3.up);
            registrados.Add(this);
            enabled = true;
            float now = Time.time;
            respawnAt = now + 45f;
            settleAt = now + 3.5f;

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
            float now = Time.time;
            if (now >= settleAt)
            {
                // O Rigidbody pode ter sido retirado ou já colocado em repouso.
                // A colisão do obstáculo termina uma vez, independentemente disso.
                settleAt = float.PositiveInfinity;
                if (rb != null && !rb.isKinematic)
                {
                    rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                    rb.isKinematic = true;
                }
                if (propCollider != null)
                    propCollider.enabled = false;
            }
            if (now >= respawnAt - 3f && !aguardandoRetorno)
            {
                if (renderers == null) IniciarEsmaecimento();
                float fade = Mathf.Clamp01((respawnAt - now) / 3f);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    Material material = r.sharedMaterial;
                    if (material == null) continue;
                    int propriedade = BaseColorId;
                    if (!material.HasProperty(BaseColorId))
                    {
                        if (!material.HasProperty(ColorId)) continue;
                        propriedade = ColorId;
                    }
                    var antes = antesDaQueda[i];
                    Color c = antes != null && antes.HasColor(propriedade)
                        ? antes.GetColor(propriedade) : material.GetColor(propriedade);
                    c.a *= fade;
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    r.SetPropertyBlock(mpb);
                }
            }
            if (now >= respawnAt && now >= proximaConsulta)
            {
                if (HaObservadorProximo())
                {
                    aguardandoRetorno = true;
                    proximaConsulta = now + 2f;
                    return;
                }
                Restore();
            }
        }

        // A tela do P2 e a câmera de espectador não dependem da tag MainCamera.
        // Só consultar na hora de devolver a peça, depois no máximo a cada 2 s.
        private bool HaObservadorProximo()
        {
            int total = Camera.allCamerasCount;
            if (total == 0) return false;
            if (total > camerasDeRetorno.Length) camerasDeRetorno = new Camera[total];
            int lidas = Camera.GetAllCameras(camerasDeRetorno);
            Camera principal = Camera.main;
            Transform raiz = transform;
            Transform pai = raiz.parent;
            Vector3 origem = pai != null ? pai.TransformPoint(restLocalPos) : restLocalPos;
            Vector3 destroco = raiz.position;
            bool perto = false;
            for (int i = 0; i < lidas; i++)
            {
                Camera cam = camerasDeRetorno[i];
                camerasDeRetorno[i] = null; // não reter jogadores nem câmeras de outra cena
                if (perto || cam == null || !cam.isActiveAndEnabled) continue;
                if (cam != principal && (cam.cameraType != CameraType.Game || cam.targetTexture != null))
                    continue; // vitrine, espelho e editor
                Vector3 olho = cam.transform.position;
                // Só liberar quando ambas as distâncias forem seguramente grandes.
                perto = !DistanciaSegura((olho - origem).sqrMagnitude) ||
                    !DistanciaSegura((olho - destroco).sqrMagnitude);
            }
            return perto;
        }

        private static bool DistanciaSegura(float metrosQuadrados) =>
            metrosQuadrados >= 25f * 25f && metrosQuadrados <= float.MaxValue;

        internal void Restore()
        {
            if (rb != null)
            {
                Destroy(rb);
                rb = null;
            }
            transform.localPosition = restLocalPos;
            transform.localRotation = restLocalRot;
            EncerrarEsmaecimento(restaurarCor: true);
            if (propCollider != null)
            {
                propCollider.gameObject.layer = originalLayer;
                propCollider.enabled = true;
            }
            IsKnocked = aguardandoRetorno = false;
            rede?.Alimentar(indiceDoPoste, true);
            if (difusor != null) difusor.enabled = true;
            proximaConsulta = 0f;
            registrados.Remove(this);
            enabled = false;
        }

        private void EncerrarEsmaecimento(bool restaurarCor)
        {
            for (int i = 0; renderers != null && i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (restaurarCor && r != null)
                    r.SetPropertyBlock(antesDaQueda[i]); // Unity copia o conteúdo do bloco.
                CostaBlocosDoCenario.Devolver(ref antesDaQueda[i]);
            }
            renderers = null;
            antesDaQueda = null;
            CostaBlocosDoCenario.Devolver(ref mpb);
        }

        internal static void RestoreAll()
        {
            for (int i = registrados.Count - 1; i >= 0; i--)
            {
                if (registrados[i] == null || !registrados[i].IsKnocked)
                    registrados.RemoveAt(i);
                else registrados[i].Restore();
            }
        }

        private void OnDestroy()
        {
            EncerrarEsmaecimento(restaurarCor: false);
            rede?.Alimentar(indiceDoPoste, false);
            if (IsKnocked) registrados.Remove(this);
        }
    }
}
