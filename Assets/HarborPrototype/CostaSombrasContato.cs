using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Camada de contato próxima, soma ao mapa do sol e não consulta PhysX:
    // o solado usa a amostra do IK e os pneus usam a da suspensão.
    internal sealed class CostaSombrasContato
    {
        private static readonly int Alfa = Shader.PropertyToID("_CostaAlfa");
        private readonly MeshRenderer[] renderers = new MeshRenderer[4];
        private Material material;
        private Mesh quad;
        private MaterialPropertyBlock bloco;
        private bool tentouShader;

        internal void Atualizar(Transform pai, HarborCharacter pessoa, CostaVehicle carro, bool permitido, bool leve)
        {
            // No perfil econômico, a mancha única do chassi já desenhada
            // pelo cenário substitui as quatro transparências dos pneus.
            if (!permitido || (leve && carro != null)) { Ocultar(); return; }
            for (int i = 0; i < renderers.Length; i++)
            {
                Vector3 ponto = default, normal = default, frente = default;
                float folga = 0f;
                bool validado = carro != null
                    ? carro.LerContatoDeSombra(i, out ponto, out normal, out frente, out folga)
                    : pessoa != null && pessoa.LerContatoDeSombra(i, out ponto, out normal, out frente, out folga);
                float alcance = carro != null ? .115f : .16f;
                float peso = validado ? CostaLuzDetalhe.SombraDeContato(folga, alcance, carro != null) : 0f;
                if (peso <= .005f)
                {
                    if (renderers[i] != null) renderers[i].enabled = false;
                    continue;
                }
                if (!CriarRecursos()) return;
                MeshRenderer r = renderers[i];
                if (r == null)
                {
                    var go = new GameObject("Sombra de contato local");
                    go.transform.SetParent(pai, false);
                    go.AddComponent<MeshFilter>().sharedMesh = quad;
                    r = renderers[i] = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = material;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
                Vector3 rumo = Vector3.ProjectOnPlane(frente, normal);
                if (rumo.sqrMagnitude < .01f)
                {
                    r.enabled = false;
                    continue;
                }
                r.transform.SetPositionAndRotation(ponto + normal * .012f, Quaternion.LookRotation(rumo, normal));
                float penumbra = CostaLuzDetalhe.PenumbraDeContato(folga / alcance);
                r.transform.localScale = carro == null ? new Vector3(.30f * penumbra, 1f, .48f * penumbra)
                    : new Vector3((carro.IsBike ? .28f : .37f) * penumbra, 1f, .55f * penumbra);
                bloco.SetFloat(Alfa, peso);
                r.SetPropertyBlock(bloco);
                if (!r.enabled) r.enabled = true;
            }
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

        internal void Ocultar()
        {
            foreach (MeshRenderer r in renderers)
                if (r != null && r.enabled) r.enabled = false;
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
