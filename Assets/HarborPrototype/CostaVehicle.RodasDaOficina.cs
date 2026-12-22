using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private sealed class RodaDaOficina
        {
            internal readonly List<(Renderer Peca, bool OriginalOculta)> Originais = new(1);
            internal Bounds Limites;
            internal MeshFilter Filtro, FiltroDistante;
            internal MeshRenderer Renderer, RendererDistante;
            internal Renderer DistanteOriginal;
            internal bool OcultoOriginal;
        }

        private RodaDaOficina[] rodasDaOficina;
        private int arosAplicados;
        private LODGroup lodDosPneusDaOficina;
        private LOD[] arosDeFabrica, lodArosDaOficina;

        private void RegistrarRodaDaOficina(Renderer peca, bool distante)
        {
            if (peca.GetComponent<MeshFilter>()?.sharedMesh is not Mesh malha) return;
            Transform raiz = peca.transform.parent;
            int indice = System.Array.IndexOf(wheels, raiz);
            if (indice < 0) return;
            rodasDaOficina ??= new RodaDaOficina[wheels.Length];
            var roda = rodasDaOficina[indice] ??= new RodaDaOficina();
            if (distante)
            {
                roda.DistanteOriginal = peca;
                roda.OcultoOriginal = peca.forceRenderingOff;
                return;
            }
            Bounds local = malha.bounds;
            Matrix4x4 matriz = raiz.worldToLocalMatrix * peca.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 v = local.center + Vector3.Scale(local.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 ponto = matriz.MultiplyPoint3x4(v);
                if (i == 0 && roda.Originais.Count == 0) roda.Limites = new Bounds(ponto, Vector3.zero);
                else roda.Limites.Encapsulate(ponto);
            }
            roda.Originais.Add((peca, peca.forceRenderingOff));
        }

        private void AplicarArosDaOficina(int nivel)
        {
            if (nivel == arosAplicados) return;
            if (nivel == 0 && rodasDaOficina == null) return;
            rodasDaOficina ??= new RodaDaOficina[wheels.Length];
            Mesh desenho = nivel > 0 ? workshopArt.MalhaDoAroDaOficina(nivel) : null;
            Mesh longe = nivel > 0 && lodDosPneusDaOficina != null ? workshopArt.MalhaDoAroDaOficina(nivel, true) : null;
            Material material = nivel > 0 ? workshopArt.LigaDaOficina(nivel) : null;
            if (nivel == 0 && arosDeFabrica != null && lodDosPneusDaOficina != null)
                lodDosPneusDaOficina.SetLODs(arosDeFabrica);
            for (int i = 0; i < wheels.Length; i++)
            {
                if (nivel == 0)
                {
                    RodaDaOficina antiga = rodasDaOficina[i];
                    if (antiga == null) continue;
                    if (antiga.Filtro != null) antiga.Filtro.gameObject.SetActive(false);
                    if (antiga.FiltroDistante != null) antiga.FiltroDistante.gameObject.SetActive(false);
                    if (antiga.DistanteOriginal != null) antiga.DistanteOriginal.forceRenderingOff = antiga.OcultoOriginal;
                    foreach (var original in antiga.Originais)
                        if (original.Peca != null) original.Peca.forceRenderingOff = original.OriginalOculta;
                    continue;
                }

                RodaDaOficina roda = rodasDaOficina[i] ??= new RodaDaOficina();
                if (roda.Filtro == null) MontarAroEm(i, roda);
                roda.Filtro.sharedMesh = desenho;
                roda.Renderer.sharedMaterial = material;
                roda.Filtro.gameObject.SetActive(true);
                if (roda.FiltroDistante != null)
                {
                    roda.FiltroDistante.sharedMesh = longe;
                    roda.RendererDistante.sharedMaterial = material;
                    roda.FiltroDistante.gameObject.SetActive(true);
                    roda.DistanteOriginal.forceRenderingOff = true;
                }
                // O disco, a pinça e o pneu permanecem nos seus próprios meshes.
                foreach (var original in roda.Originais)
                    if (original.Peca != null) original.Peca.forceRenderingOff = true;
            }
            if (nivel != 0 && arosAplicados == 0) UsarLodDosAros();
            arosAplicados = nivel;
        }

        private void MontarAroEm(int indice, RodaDaOficina roda)
        {
            Transform pivo = wheels[indice];
            float lado = Mathf.Sign(wheelRest[indice].x);
            bool temAroDeFabrica = roda.Originais.Count > 0;
            Bounds medida = roda.Limites;
            float raio = temAroDeFabrica ? Mathf.Clamp(Mathf.Max(medida.extents.y, medida.extents.z), .145f, .273f) :
                IsBike && style == Style.Cruiser && indice == 0 ? .204f : IsBike ? .235f : .218f;
            float largura = IsBike ? (temAroDeFabrica ? Mathf.Clamp(medida.extents.x, .032f, .106f) : .079f) : .038f;
            float face = temAroDeFabrica ? (lado < 0 ? -medida.min.x : medida.max.x) : .132f;
            if (!temAroDeFabrica && IsBike) largura = .116f;
            Vector3 posicao = new(IsBike ? 0 : lado * (face - largura), 0, 0);
            Vector3 escala = new(largura, raio, raio);
            (roda.Filtro, roda.Renderer) = CriarAro(pivo, posicao, escala, "Aro de liga da oficina");
            if (roda.DistanteOriginal != null && lodDosPneusDaOficina != null)
                (roda.FiltroDistante, roda.RendererDistante) =
                    CriarAro(pivo, posicao, escala, "Aro de liga da oficina distante");
        }

        private (MeshFilter, MeshRenderer) CriarAro(Transform pivo, Vector3 posicao, Vector3 escala, string nome)
        {
            var go = new GameObject(nome);
            go.layer = pivo.gameObject.layer;
            go.transform.SetParent(pivo, false);
            go.transform.localPosition = posicao;
            go.transform.localScale = escala;
            var filtro = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.probeAnchor = shell;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
            return (filtro, renderer);
        }

        private void UsarLodDosAros()
        {
            if (lodDosPneusDaOficina == null) return;
            if (lodArosDaOficina == null)
            {
                arosDeFabrica = lodDosPneusDaOficina.GetLODs();
                lodArosDaOficina = (LOD[])arosDeFabrica.Clone();
                for (int nivel = 0; nivel < lodArosDaOficina.Length; nivel++)
                {
                    var renderers = (Renderer[])arosDeFabrica[nivel].renderers.Clone();
                    for (int r = 0; r < renderers.Length; r++)
                    {
                        Renderer original = renderers[r];
                        foreach (RodaDaOficina roda in rodasDaOficina)
                        {
                            if (original == roda.DistanteOriginal && roda.RendererDistante != null)
                            {
                                renderers[r] = roda.RendererDistante;
                                break;
                            }
                            if (roda.Originais.Exists(x => x.Peca == original))
                            {
                                renderers[r] = roda.Renderer;
                                break;
                            }
                        }
                    }
                    lodArosDaOficina[nivel].renderers = renderers;
                }
            }
            lodDosPneusDaOficina.SetLODs(lodArosDaOficina);
        }
    }

    internal sealed partial class HarborBlockout
    {
        private readonly Mesh[] arosDaOficina = new Mesh[6];

        internal Material LigaDaOficina(int nivel) => SolidMaterial(nivel switch
        {
            1 => new Color(.24f, .253f, .268f), 2 => new Color(.68f, .47f, .235f),
            _ => new Color(.66f, .73f, .79f)
        }, Finish.Metal);

        internal Mesh MalhaDoAroDaOficina(int nivel, bool distante = false)
        {
            int indice = nivel - 1 + (distante ? 3 : 0);
            if (arosDaOficina[indice] != null) return arosDaOficina[indice];
            var pontos = new List<Vector3>(400);
            var normais = new List<Vector3>(400);
            var uv = new List<Vector2>(400);
            var triangulos = new List<int>(650);
            const float volta = 2f * Mathf.PI;
            // Malha única compartilhada: apenas pivô/escala por roda. Perfis
            // distintos definidos por geometria, não por tinta ou roda inflada.
            Anel(.80f, 1f, 1f, distante ? 12 : 16);
            Anel(.28f, .29f, 1f, distante ? 6 : 10);
            int grupos = nivel == 1 ? 5 : nivel == 2 || distante ? 7 : 9;
            for (int i = 0; i < grupos; i++)
            {
                float centro = i * volta / grupos;
                if (nivel == 2 && !distante)
                {
                    Raio(centro, -.103f, -.18f, .076f);
                    Raio(centro, .103f, .19f, .076f);
                }
                else Raio(centro, 0, nivel == 1 ? .073f : .36f, nivel == 1 ? .207f : .124f);
            }
            var malha = new Mesh { name = "Aro da oficina · " + nivel };
            malha.SetVertices(pontos);
            malha.SetNormals(normais);
            malha.SetUVs(0, uv);
            malha.SetTriangles(triangulos, 0);
            malha.RecalculateTangents();
            malha.UploadMeshData(true);
            return arosDaOficina[indice] = malha;

            static Vector3 P(float x, float r, float a) => new(x, r * Mathf.Cos(a), r * Mathf.Sin(a));

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 externa)
            {
                int offset = pontos.Count;
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(normal, externa) < 0f) (b, d) = (d, b);
                normal = Vector3.Cross(b - a, c - a).normalized;
                pontos.Add(a); pontos.Add(b); pontos.Add(c); pontos.Add(d);
                for (int i = 0; i < 4; i++) normais.Add(normal);
                // UV por face: o microacabamento metálico da oficina não se
                // estica em degraus ou desaparece nos chanfros.
                uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
                triangulos.Add(offset); triangulos.Add(offset + 1); triangulos.Add(offset + 2);
                triangulos.Add(offset); triangulos.Add(offset + 2); triangulos.Add(offset + 3);
            }

            void Anel(float interno, float externo, float profundidade, int lados)
            {
                float x = profundidade;
                float baixo = interno < .3f ? 0f : interno;
                for (int i = 0; i < lados; i++)
                {
                    float a = i * volta / lados, b = (i + 1) * volta / lados;
                    Vector3 radial = P(0, 1, (a + b) * .5f);
                    if (baixo > 0f)
                        Face(P(-x, baixo, a), P(-x, baixo, b), P(x, baixo, b), P(x, baixo, a), -radial);
                    Face(P(-x, externo, a), P(x, externo, a), P(x, externo, b), P(-x, externo, b), radial);
                    if (baixo == 0f)
                    {
                        // Triângulos em leque no cubo (sem quads degenerados).
                        Tampa(P(x, externo, a), P(x, externo, b), x);
                        Tampa(P(-x, externo, a), P(-x, externo, b), -x);
                    }
                    else
                    {
                        Face(P(x, baixo, a), P(x, externo, a), P(x, externo, b), P(x, baixo, b), Vector3.right);
                        Face(P(-x, baixo, a), P(-x, baixo, b), P(-x, externo, b), P(-x, externo, a), Vector3.left);
                    }
                }
            }

            void Tampa(Vector3 a, Vector3 b, float x)
            {
                int i = pontos.Count;
                var centro = new Vector3(x, 0, 0);
                if (Vector3.Cross(a - centro, b - centro).x * x < 0f) (a, b) = (b, a);
                pontos.Add(centro); pontos.Add(a); pontos.Add(b);
                Vector3 normal = x > 0 ? Vector3.right : Vector3.left;
                normais.Add(normal); normais.Add(normal); normais.Add(normal);
                uv.Add(new(.5f, .5f)); uv.Add(new(.5f + a.y, .5f + a.z)); uv.Add(new(.5f + b.y, .5f + b.z));
                triangulos.Add(i); triangulos.Add(i + 1); triangulos.Add(i + 2);
            }

            void Raio(float a, float desvio, float curva, float largura)
            {
                float raiz = a + desvio, ponta = a + curva;
                // Frente forjada com prato côncavo. O cubo cobre a raiz e
                // o anel recebe a ponta, sem faces adicionais ou mudar o pneu.
                float frenteRaiz = nivel==1?.83f:nivel==2?.68f:.58f;
                const float frentePonta = .89f;
                Vector3 a0 = P(frenteRaiz, .267f, raiz - largura * .8f), b0 = P(frentePonta, .84f, ponta - largura);
                Vector3 c0 = P(frentePonta, .84f, ponta + largura), d0 = P(frenteRaiz, .267f, raiz + largura * .8f);
                Vector3 a1 = a0, b1 = b0, c1 = c0, d1 = d0;
                a1.x = d1.x = -frenteRaiz;
                b1.x = c1.x = -frentePonta;
                Face(a0, b0, c0, d0, Vector3.right);
                Face(a1, b1, c1, d1, Vector3.left);
                Vector3 tangente = P(0, 1, (raiz + ponta) * .5f + Mathf.PI * .5f);
                Face(a0, a1, b1, b0, -tangente); Face(c0, c1, d1, d0, tangente);
            }
        }

        private void LiberarArosDaOficina()
        {
            foreach (Mesh malha in arosDaOficina) Object.Destroy(malha);
        }
    }
}
