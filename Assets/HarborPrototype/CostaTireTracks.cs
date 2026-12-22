using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Uma malha dinâmica para a rua inteira, em vez de até 192 LineRenderers
    // voltados para a câmera. A borracha segue o plano de cada roda.
    internal sealed class CostaTireTracks : MonoBehaviour
    {
        private struct Ponta
        {
            internal Vector3 Centro, Lado;
            internal bool NoChao;
        }

        private struct Trecho
        {
            internal float Inicio, Intensidade;
            internal bool Forte, Visivel;
        }

        private readonly Ponta[] pontas = new Ponta[4];
        private CostaVehicle anterior;
        private float amostra, proxima, limparEm;
        private int proximoTrecho;
        private Mesh desenho;
        private Material material;
        private MeshRenderer faixa;
        private Vector3[] pontos;
        private Color32[] cores;
        private Trecho[] trechos;
        private bool indisponivel, mudou, faixaVisivel;

        internal void Emit(CostaVehicle carro)
        {
            float agora = Time.time;
            if (agora < proxima || indisponivel) return;
            proxima = agora + (Application.isMobilePlatform ? .075f : .055f);
            if (desenho == null && !Preparar())
            {
                indisponivel = true;
                return;
            }
            float intervalo = agora - amostra;
            bool forte = carro.Drifting || carro.NitroActive || carro.RiscandoAoFrear;
            float intensidade = Mathf.InverseLerp(2.5f, 12f, carro.Slip);
            if (carro.Drifting) intensidade = 1f;
            else if (carro.RiscandoAoFrear) intensidade = Mathf.Max(intensidade, .85f);
            else if (carro.NitroActive) intensidade = Mathf.Max(intensidade, .7f);
            bool mesmo = anterior == carro;
            Matrix4x4 local=default;
            bool comMatriz=false;
            for (int i = 0; i < pontas.Length; i++)
            {
                // Eixo traseiro em rolamento; ambos na freada e no impulso.
                if ((!forte && (i & 1) != 0) || !carro.LerPegada(i, out var centro, out var lado))
                {
                    pontas[i] = default;
                    continue;
                }
                Ponta ponta = pontas[i];
                if (mesmo && ponta.NoChao && Vector3.Dot(ponta.Lado, lado) > 0f &&
                    CostaConducao.EmendarPneu(intervalo, (centro - ponta.Centro).sqrMagnitude, carro.Speed))
                {
                    // Roda no ar ou posição repetida não desenha nada; nesse
                    // caso não consulte a matriz nativa do lote.
                    if(!comMatriz){local=transform.worldToLocalMatrix;comMatriz=true;}
                    int slot = proximoTrecho;
                    proximoTrecho = (slot + 1) % trechos.Length;
                    trechos[slot] = new Trecho { Inicio = agora, Intensidade = intensidade, Forte = forte, Visivel = true };
                    int n = 4 * slot;
                    pontos[n] = local.MultiplyPoint3x4(ponta.Centro - ponta.Lado);
                    pontos[n+1] = local.MultiplyPoint3x4(ponta.Centro + ponta.Lado);
                    pontos[n+2] = local.MultiplyPoint3x4(centro + lado);
                    pontos[n+3] = local.MultiplyPoint3x4(centro - lado);
                    mudou = enabled = true;
                }
                pontas[i] = new Ponta { Centro = centro, Lado = lado, NoChao = true };
            }
            anterior = carro;
            amostra = agora;
        }

        private bool Preparar()
        {
            Shader tinta = Resources.Load<Shader>("Harbor/CostaRastroPneus");
            if (tinta == null || !tinta.isSupported) tinta = Resources.Load<Shader>("Harbor/ImpactParticle");
            if (tinta == null || !tinta.isSupported) tinta = Shader.Find("Sprites/Default");
            if (tinta == null || !tinta.isSupported) return false;
            int limite = Application.isMobilePlatform ? 96 : 192;
            pontos = new Vector3[limite * 4];
            cores = new Color32[pontos.Length];
            trechos = new Trecho[limite];
            var uv = new Vector2[pontos.Length];
            var indices = new int[limite * 6];
            for (int i = 0; i < limite; i++)
            {
                int n = 4 * i, t = 6 * i;
                uv[n] = Vector2.zero; uv[n+1] = Vector2.right;
                uv[n+2] = Vector2.one; uv[n+3] = Vector2.up;
                indices[t] = n; indices[t+1] = n+2; indices[t+2] = n+1;
                indices[t+3] = n; indices[t+4] = n+3; indices[t+5] = n+2;
            }
            desenho = new Mesh { name = "Marcas de frenagem" };
            desenho.MarkDynamic();
            desenho.vertices = pontos;
            desenho.colors32 = cores;
            desenho.uv = uv;
            desenho.triangles = indices;
            gameObject.AddComponent<MeshFilter>().sharedMesh = desenho;
            faixa = gameObject.AddComponent<MeshRenderer>();
            faixa.enabled = false;
            material = new Material(tinta);
            faixa.sharedMaterial = material;
            faixa.shadowCastingMode = ShadowCastingMode.Off;
            faixa.receiveShadows = false;
            faixa.reflectionProbeUsage = ReflectionProbeUsage.Off;
            faixa.lightProbeUsage = LightProbeUsage.Off;
            return true;
        }

        private void LateUpdate()
        {
            float agora = Time.time;
            if (desenho == null || (!mudou && agora < limparEm)) return;
            limparEm = agora + .12f;
            bool pintar = false, ativo = false;
            // Cor não muda a caixa da malha. Se já houve emissão, aproveite
            // esta varredura; no tick que só esmaece, não encoste na caixa.
            bool medirArea = mudou;
            Bounds area = default;
            for (int i = 0; i < trechos.Length; i++)
            {
                var tr = trechos[i];
                if (!tr.Visivel) continue;
                int n = i * 4;
                byte alfa = CostaConducao.MarcaDoPneu(agora - tr.Inicio, tr.Forte, tr.Intensidade);
                if (alfa == 0)
                {
                    trechos[i] = default;
                    pontos[n] = pontos[n+1] = pontos[n+2] = pontos[n+3] = default;
                    mudou = true;
                }
                else
                {
                    if (medirArea) IncluirTrecho(n, primeiro: !ativo);
                    ativo = true;
                }
                if (cores[n].a == alfa) continue;
                cores[n] = cores[n+1] = cores[n+2] = cores[n+3] = new Color32(20, 19, 18, alfa);
                pintar = true;
            }
            if (mudou)
            {
                // Uma expiração descoberta durante um tick de cor também
                // encolhe a caixa. Reconstrua só quando restarem trechos, na
                // mesma ordem de vagas/vértices da varredura original.
                if (!medirArea && ativo)
                {
                    bool primeiro = true;
                    for (int i = 0; i < trechos.Length; i++)
                    {
                        if (!trechos[i].Visivel) continue;
                        IncluirTrecho(i * 4, primeiro);
                        primeiro = false;
                    }
                }
                desenho.SetVertices(pontos, 0, pontos.Length, MeshUpdateFlags.DontRecalculateBounds);
                desenho.bounds = area;
                mudou = false;
            }
            if (pintar) desenho.SetColors(cores);
            if (faixaVisivel != ativo)
            {
                faixa.enabled = ativo;
                faixaVisivel = ativo;
            }
            if (!ativo)
            {
                anterior = null;
                enabled = false;
            }

            void IncluirTrecho(int n, bool primeiro)
            {
                if (primeiro) area = new Bounds(pontos[n], Vector3.zero);
                for (int v = n; v < n + 4; v++) area.Encapsulate(pontos[v]);
            }
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (desenho != null) Destroy(desenho);
        }
    }
}
