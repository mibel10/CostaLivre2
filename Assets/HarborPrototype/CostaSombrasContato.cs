using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Camada de contato próxima, soma ao mapa do sol e não consulta PhysX:
    // o solado usa a amostra do IK e os pneus usam a da suspensão.
    internal sealed class CostaSombrasContato
    {
        private static readonly int Alfa = Shader.PropertyToID("_CostaAlfa");
        // A pose vem do contato em cada quadro. Escala e opacidade são
        // exclusivas de cada quad, inclusive ao trocar entre pé, moto e carro.
        private struct Contato
        {
            internal MeshRenderer Desenho;
            internal float Alfa, Largura, Comprimento;
        }
        private readonly Contato[] contatos = new Contato[4];
        private Material material;
        private Mesh quad;
        private MaterialPropertyBlock bloco;
        private bool tentouShader;

        internal void Atualizar(Transform pai, HarborCharacter pessoa, CostaVehicle carro, bool permitido, bool leve,
            Transform vista, Transform vista2)
        {
            // Só os dois atores locais; use os contatos já medidos pelo
            // IK/suspensão, nunca outro raycast ou passe de tela.
            Transform ator = carro != null ? carro.Root : pessoa?.Root;
            if (!permitido || ator == null || !Perto(ator.position, vista, vista2))
            {
                Ocultar();
                return;
            }

            float alcance = carro != null ? .115f : .16f;
            if (leve)
            {
                for (int i = 1; i < contatos.Length; i++) Ocultar(i);
                Vector3 somaPonto = Vector3.zero, somaNormal = Vector3.zero, frente = default;
                float pesoTotal = 0f;
                int apoios = 0;
                for (int i = 0; i < (carro != null ? contatos.Length : 2); i++)
                {
                    if (!Ler(i, pessoa, carro, out var ponto, out var normal, out var rumo, out var folga)) continue;
                    float peso = CostaLuzDetalhe.SombraDeContato(folga, alcance, carro != null);
                    if (peso <= .005f) continue;
                    somaPonto += ponto * peso;
                    somaNormal += normal * peso;
                    frente = rumo;
                    pesoTotal += peso;
                    apoios++;
                }
                if (apoios == 0 || somaNormal.sqrMagnitude < .00001f) { Ocultar(0); return; }
                // A mancha sob o veículo é curta para não atravessar uma rampa.
                Vector3 largura = carro == null ? new(.52f, 1, .71f) : carro.IsBike ?
                    new(.54f, 1, 1.08f) : new(1.28f, 1, apoios > 2 ? 2.1f : 1.3f);
                Desenhar(0, pai, somaPonto / pesoTotal, somaNormal.normalized, frente,
                    largura, pesoTotal / apoios * (carro == null ? .66f : .77f));
                return;
            }

            for (int i = 0; i < contatos.Length; i++)
            {
                if (!Ler(i, pessoa, carro, out var ponto, out var normal, out var frente, out var folga))
                { Ocultar(i); continue; }
                float peso = CostaLuzDetalhe.SombraDeContato(folga, alcance, carro != null);
                if (peso <= .005f) { Ocultar(i); continue; }
                float penumbra = CostaLuzDetalhe.PenumbraDeContato(folga / alcance);
                Vector3 tamanho = carro == null ? new(.30f * penumbra, 1f, .48f * penumbra)
                    : new((carro.IsBike ? .28f : .37f) * penumbra, 1f, .55f * penumbra);
                Desenhar(i, pai, ponto, normal, frente, tamanho, peso);
            }
        }

        private static bool Ler(int i, HarborCharacter pessoa, CostaVehicle carro,
            out Vector3 ponto, out Vector3 normal, out Vector3 frente, out float folga)
        {
            if (carro != null)
                return carro.LerContatoDeSombra(i, out ponto, out normal, out frente, out folga);
            return pessoa.LerContatoDeSombra(i, out ponto, out normal, out frente, out folga);
        }

        private static bool Perto(Vector3 ponto, Transform vista, Transform vista2) =>
            vista != null && (ponto - vista.position).sqrMagnitude < 34f * 34f ||
            vista2 != null && (ponto - vista2.position).sqrMagnitude < 34f * 34f;

        private void Desenhar(int i, Transform pai, Vector3 ponto, Vector3 normal, Vector3 frente,
            Vector3 tamanho, float peso)
        {
            Vector3 rumo = Vector3.ProjectOnPlane(frente, normal);
            if (rumo.sqrMagnitude < .01f || !CriarRecursos()) { Ocultar(i); return; }
            ref Contato contato = ref contatos[i];
            MeshRenderer r = contato.Desenho;
            if (r == null)
            {
                var go = new GameObject("Sombra de contato local");
                go.transform.SetParent(pai, false);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                r = go.AddComponent<MeshRenderer>();
                r.enabled = false;
                contato = new Contato { Desenho = r };
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            Transform pose = r.transform;
            pose.SetPositionAndRotation(ponto + normal * .012f, Quaternion.LookRotation(rumo, normal));
            bool ativo = r.enabled;
            if (!ativo || contato.Largura != tamanho.x || contato.Comprimento != tamanho.z)
            {
                pose.localScale = tamanho;
                contato.Largura = tamanho.x;
                contato.Comprimento = tamanho.z;
            }
            if (!ativo || contato.Alfa != peso)
            {
                bloco.SetFloat(Alfa, peso);
                r.SetPropertyBlock(bloco);
                contato.Alfa = peso;
            }
            if (!ativo) r.enabled = true;
        }

        private bool CriarRecursos()
        {
            if (tentouShader) return material != null;
            tentouShader = true;
            Shader shader = Resources.Load<Shader>("Harbor/CostaSombrasContato");
            if (shader == null || !shader.isSupported) return false;
            material = new Material(shader) { name = "Material compartilhado de sombra de contato", hideFlags = HideFlags.DontSave };
            bloco = new MaterialPropertyBlock();
            quad = new Mesh { name = "Quad compartilhado de sombra de contato" };
            quad.vertices = new Vector3[] { new(-.5f,0f,-.5f), new(-.5f,0f,.5f), new(.5f,0f,.5f), new(.5f,0f,-.5f) };
            quad.uv = new Vector2[] { new(0f,0f), new(0f,1f), new(1f,1f), new(1f,0f) };
            quad.triangles = new int[] { 0,1,2,0,2,3 };
            quad.UploadMeshData(true);
            return true;
        }

        private void Ocultar(int i)
        {
            var r = contatos[i].Desenho;
            if (r != null && r.enabled) r.enabled = false;
        }

        internal void Ocultar()
        {
            for (int i = 0; i < contatos.Length; i++) Ocultar(i);
        }

        internal void Liberar()
        {
            Ocultar();
            if (material != null) Object.Destroy(material);
            if (quad != null) Object.Destroy(quad);
        }
    }

    internal sealed partial class CostaVehicle
    {
        internal bool LerContatoDeSombra(int i, out Vector3 ponto, out Vector3 normal, out Vector3 frente, out float folga)
        {
            ponto = normal = frente = default;
            folga = 0f;
            if (Wrecked || !LerPegada(i, out ponto, out _)) return false;
            normal = decliveDoPiso[i];
            frente = Root.forward;
            Vector3 sola = wheels[i].position - Vector3.up * (RaioDaRoda(i) * shell.localScale.y);
            folga = Mathf.Max(0f, Vector3.Dot(sola - pontoDoPiso[i], normal));
            // LerPegada inclui o offset específico das marcas de derrapagem.
            ponto.y -= .014f;
            return true;
        }
    }
}
