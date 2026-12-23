using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CostaLivre
{
    // A geometria só visual é produzida em fatias no thread principal. NavMesh,
    // física, missões e a silhueta dos bairros não dependem destas malhas.
    internal sealed class CostaExteriorStreaming
    {
        private static readonly ProfilerMarker CriarMarcador = new("Costa.City.Exterior.Create");
        private static readonly ProfilerMarker CombinarMarcador = new("Costa.City.Exterior.Combine");
        private static readonly ProfilerMarker EnviarMarcador = new("Costa.City.Exterior.Upload");
        private static readonly ProfilerMarker SoltarMarcador = new("Costa.City.Exterior.Evict");
        private const int MaxFontesPorParte = 96;
        private const long MaxBytesPorParte = 768L * 1024L;
        private const float Intervalo = .16f;
        // A RAM física não muda durante uma sessão; não consultar o motor
        // para cada fachada nem duas vezes por quadro. Pressão continua dinâmica.
        private readonly int memoriaFisicaMiB = SystemInfo.systemMemorySize;
        private readonly List<Parte> partes = new();
        private readonly List<Casca> cascas = new();
        private const float AlcanceDosOclusores = 90f, LadoDosOclusores = 64f, ExtensaoLocalMaxima = 96f;
        private readonly Dictionary<int, List<Casca>> macicosPorFaixa = new();
        private readonly List<Casca> macicosLongos = new();
        private int totalMacicos;
        private readonly CostaCorteDeQuadras<Visual>.Oclusor[] bloqueiosA = new CostaCorteDeQuadras<Visual>.Oclusor[CostaCorteDeQuadras<Visual>.MaxOclusoresPorVista];
        private readonly CostaCorteDeQuadras<Visual>.Oclusor[] bloqueiosB = new CostaCorteDeQuadras<Visual>.Oclusor[CostaCorteDeQuadras<Visual>.MaxOclusoresPorVista];
        private readonly float[] distanciasDosBloqueios = new float[CostaCorteDeQuadras<Visual>.MaxOclusoresPorVista];
        private readonly int[] ordemDosBloqueios = new int[CostaCorteDeQuadras<Visual>.MaxOclusoresPorVista];
        private const int MaxTintasPorConsulta = 16;
        private readonly Dictionary<Material, bool> tintasDosBloqueios = new(MaxTintasPorConsulta);
        private readonly Dictionary<Shader, bool> shadersLit = new(8);
        private float revisarCascasEm;
        private (Vector3 Pos, Vector3 Pos2, bool Dupla, float Raio, int Total) ultimaRevisaoDasCascas;
        private bool revisaoDasCascasValida;
        private int fachadasComTransicao;
        private const int MaxFachadasComTransicao = 48;

        private sealed class Casca
        {
            internal MeshRenderer Renderer;
            internal MeshFilter Filtro;
            internal Material Perto, Longe;
            internal Mesh MalhaPerto, MalhaLonge;
            internal Bounds Limites;
            internal ShadowCastingMode Sombras;
            internal bool RecebeSombras, Distante, FaixaValida;
            internal LODGroup Transicao;
            internal LOD[] Niveis;
            internal int AlcanceAplicado, OrdemOclusor;
        }

        internal void RegistrarCasca(GameObject objeto, Material material, Mesh proxy = null, bool fachada = false, bool macico = false)
        {
            var renderer = objeto.GetComponent<MeshRenderer>();
            var filtro = objeto.GetComponent<MeshFilter>();
            if (renderer == null || filtro == null) return;
            var casca = new Casca
            {
                Renderer = renderer, Filtro = filtro, Limites = renderer.bounds,
                Perto = renderer.sharedMaterial, Longe = material, MalhaPerto = filtro.sharedMesh,
                MalhaLonge = proxy ?? filtro.sharedMesh, Sombras = renderer.shadowCastingMode,
                RecebeSombras = renderer.receiveShadows
            };
            // A cidade se estende no eixo Z. Só antecipar o teste em caixas
            // regulares, no espaço da cidade, sem substituir a distância nas bordas.
            Vector3 e = casca.Limites.extents;
            casca.FaixaValida = NoMapa(casca.Limites.center) && NoMapa(e) && e.x >= 0f && e.y >= 0f && e.z >= 0f;
            bool fachadasDesktop = !PlataformaLeve && !HarborGraphics.PerfilLeveDoLauncher &&
                memoriaFisicaMiB >= 6144 && fachadasComTransicao < MaxFachadasComTransicao;
            // Serras têm proxy de geometria real. Para o restante, testar só
            // fachadas de textura diferente: não duplicar asfalto ou prédio idêntico.
            if ((proxy != null && proxy != filtro.sharedMesh ||
                fachada && fachadasDesktop && casca.Perto != casca.Longe) &&
                casca.MalhaPerto != null && casca.MalhaLonge != null &&
                SuportaTransicao(casca.Perto) && SuportaTransicao(casca.Longe) &&
                objeto.GetComponent<LODGroup>() == null)
            {
                var distante = new GameObject("Silhueta LOD") { layer = objeto.layer };
                distante.transform.SetParent(objeto.transform, false);
                distante.AddComponent<MeshFilter>().sharedMesh = casca.MalhaLonge;
                var longe = distante.AddComponent<MeshRenderer>();
                longe.sharedMaterial = casca.Longe;
                longe.shadowCastingMode = ShadowCastingMode.Off;
                longe.receiveShadows = false;
                longe.lightProbeUsage = renderer.lightProbeUsage;
                longe.reflectionProbeUsage = renderer.reflectionProbeUsage;
                casca.Transicao = objeto.AddComponent<LODGroup>();
                casca.Transicao.fadeMode = LODFadeMode.CrossFade;
                casca.Transicao.animateCrossFading = false;
                casca.Niveis = new[] { new LOD(.08f, new Renderer[] { renderer }),
                    new LOD(0f, new Renderer[] { longe }) };
                casca.Transicao.SetLODs(casca.Niveis);
                casca.Transicao.RecalculateBounds();
                AtualizarFaixaDaCasca(casca, 175);
                if (proxy == null) fachadasComTransicao++;
            }
            cascas.Add(casca);
            // Só volumes certificados na origem, nunca a caixa de um prédio
            // com vãos, vidro, paredes agrupadas ou um proxy de silhueta.
            Vector3 dimensao = casca.Limites.size;
            if (macico && casca.FaixaValida && casca.Transicao == null && proxy == null &&
                dimensao.x >= 2f && dimensao.y >= 2f && dimensao.z >= 2f)
            {
                casca.OrdemOclusor = totalMacicos++;
                if (casca.Limites.extents.z > ExtensaoLocalMaxima)
                    macicosLongos.Add(casca);
                else
                {
                    int faixa = FaixaDoOclusor(casca.Limites.center.z);
                    if (!macicosPorFaixa.TryGetValue(faixa, out var candidatos))
                        macicosPorFaixa.Add(faixa, candidatos = new());
                    candidatos.Add(casca);
                }
            }
        }

        private static int FaixaDoOclusor(float z) => Mathf.FloorToInt(z / LadoDosOclusores);

        private static bool SuportaTransicao(Material material) => material != null &&
            material.shader != null &&
            (material.shader.name == "Universal Render Pipeline/Lit" || material.shader.name == "HDRP/Lit");

        private static void AtualizarFaixaDaCasca(Casca casca, int alcance)
        {
            Vector3 tamanho = casca.Limites.size;
            float h = CostaPerfisVisuais.AlturaDeCasca(Mathf.Max(tamanho.x, Mathf.Max(tamanho.y, tamanho.z)), alcance);
            // Toda a malha distante fica visível quando nenhum detalhe couber na tela.
            casca.Niveis[0].screenRelativeTransitionHeight = h;
            casca.Niveis[0].fadeTransitionWidth = CostaPerfisVisuais.FaixaDeLod(1f, h,
                PlataformaLeve ? .15f : .24f);
            casca.Transicao.SetLODs(casca.Niveis);
            casca.AlcanceAplicado = alcance;
        }

        private static bool NoMapa(Vector3 p) =>
            Math.Abs(p.x) <= 8192f && Math.Abs(p.y) <= 8192f && Math.Abs(p.z) <= 8192f;

        private void AtualizarCascas(Vector3 pos, Vector3 pos2, bool dupla, float alcance, float agora)
        {
            if (agora < revisarCascasEm) return;
            revisarCascasEm = agora + .22f;
            float raio = Mathf.Clamp(alcance, 55f, 175f);
            // Em repouso as duas margens da histerese não podem inverter uma
            // escolha recém-feita. Igualdade exata, sem ampliar a zona morta.
            var ultima = ultimaRevisaoDasCascas;
            if (revisaoDasCascasValida && pos.Equals(ultima.Pos) && raio == ultima.Raio &&
                dupla == ultima.Dupla && cascas.Count == ultima.Total && (!dupla || pos2.Equals(ultima.Pos2)))
                return;
            ultimaRevisaoDasCascas = (pos, pos2, dupla, raio, cascas.Count);
            revisaoDasCascasValida = true;
            int faixa = 5 * Mathf.RoundToInt(raio / 5f);
            bool usarFaixa = NoMapa(pos) && (!dupla || NoMapa(pos2));
            foreach (Casca casca in cascas)
            {
                if (casca.Renderer == null) continue;
                if (casca.Transicao != null)
                {
                    if (casca.AlcanceAplicado != faixa) AtualizarFaixaDaCasca(casca, faixa);
                    continue;
                }
                float limite = raio + (casca.Distante ? -8f : 8f);
                // Mesmo a distância em um eixo já basta para descartar um prédio
                // de outro bairro. Um metro de folga deixa as duas fronteiras e
                // qualquer arredondamento de AABB com o teste original da Unity.
                if (casca.Distante && usarFaixa && casca.FaixaValida)
                {
                    float z = casca.Limites.center.z, margem = casca.Limites.extents.z + limite + 1f;
                    if (Math.Abs(z - pos.z) > margem && (!dupla || Math.Abs(z - pos2.z) > margem))
                        continue;
                }
                float limite2 = limite * limite;
                float distancia = casca.Limites.SqrDistance(pos);
                if (dupla && !(distancia <= limite2))
                    distancia = Mathf.Min(distancia, casca.Limites.SqrDistance(pos2));
                bool distante = distancia > limite2;
                if (distante == casca.Distante) continue;
                casca.Distante = distante;
                casca.Renderer.sharedMaterial = distante ? casca.Longe : casca.Perto;
                casca.Renderer.shadowCastingMode = distante ? ShadowCastingMode.Off : casca.Sombras;
                casca.Renderer.receiveShadows = !distante && casca.RecebeSombras;
                casca.Filtro.sharedMesh = distante ? casca.MalhaLonge : casca.MalhaPerto;
            }
        }
        private Vector3 anterior, anterior2, olhar, olhar2;
        private bool mediu, mediu2;
        private float revisarEm, anteriorEm;
        private CostaRegioesExternas grade;
        private CostaRegioesExternas.Plano atual = new(), proximo = new();
        private bool planoValido;
        private readonly Dictionary<Transform, Matrix4x4> raizes = new();
        private bool calculando;
        private int auditar;
        private const int MaxRevalidacoes = 16;
        private long bytesResidentes, bytesRetidos;
        private long orcamentoAnterior = -1;
        private bool limiteEstritoAnterior;
        private readonly List<Parte> recentes = new(4);
        internal int MalhasReutilizadas { get; private set; }
        internal int MalhasRetidas => recentes.Count;
        private readonly Stack<Visual> reserva = new();
        internal int VisuaisCriados { get; private set; }
        internal int VisuaisReutilizados { get; private set; }
        internal int VisuaisEmReserva => reserva.Count;

        private sealed class Visual
        {
            internal GameObject Objeto;
            internal MeshFilter Filtro;
            internal MeshRenderer Renderer;
            internal LODGroup Lod;
            internal LOD[] Niveis;
            internal CostaCorteDeQuadras<Visual>.Quadra Quadra;
        }
        private static readonly bool PlataformaLeve = Application.isMobilePlatform ||
            CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;

        private readonly CostaCorteDeQuadras<Visual> corte = new((v, ocultar) =>
        {
            if (v.Renderer != null) v.Renderer.forceRenderingOff = ocultar;
        });
        private readonly Plane[] planosA = new Plane[6], planosB = new Plane[6];
        private Matrix4x4 matrizA, matrizB;
        private Camera origemPlanosA, origemPlanosB;
        private Camera principal, adicional;
        private bool vinculado;
        private static readonly ProfilerMarker CorteMarcador = new("Costa.City.Exterior.Cull");
        private static readonly ProfilerMarker BloqueiosMarcador = new("Costa.City.Exterior.Occluders");
        private static readonly int ZWrite = Shader.PropertyToID("_ZWrite");

        // Depois da atualização da câmera, inclusive em cortes de cena. As
        // duas vistas divididas são unidas; uma sonda, foto ou retrovisor
        // independente recebe o conjunto completo e usa o culling nativo.
        private void AntesDaCamera(ScriptableRenderContext _, Camera camera)
        {
            using (CorteMarcador.Auto())
            {
                if (corte.Total < CostaCorteDeQuadras<Visual>.Minimo ||
                    !VistaPrincipalDisponivel(principal) ||
                    camera == null || !camera.isActiveAndEnabled || (camera != principal && camera != adicional) ||
                    camera.cameraType != CameraType.Game || camera.stereoEnabled)
                {
                    corte.Revelar();
                    return;
                }
                bool dupla = adicional != null && adicional.isActiveAndEnabled;
                ExtrairPlanos(principal, planosA, ref matrizA, ref origemPlanosA);
                if (dupla) ExtrairPlanos(adicional, planosB, ref matrizB, ref origemPlanosB);
                else origemPlanosB = null;
                int bloqueios1, bloqueios2;
                using (BloqueiosMarcador.Auto())
                {
                    try
                    {
                        bloqueios1 = PrepararBloqueios(principal, planosA, bloqueiosA);
                        bloqueios2 = dupla ? PrepararBloqueios(adicional, planosB, bloqueiosB) : 0;
                    }
                    finally
                    {
                        // Nada reaproveitado em outro callback, mesmo no mesmo
                        // quadro: um material pode mudar antes da próxima câmera.
                        tintasDosBloqueios.Clear();
                    }
                }
                corte.Atualizar(planosA, dupla ? planosB : null,
                    bloqueiosA.AsSpan(0, bloqueios1), bloqueiosB.AsSpan(0, bloqueios2));
            }
        }

        private bool TintaOpacaDosBloqueios(Material tinta)
        {
            if (tinta == null) return false;
            if (tintasDosBloqueios.TryGetValue(tinta, out bool aprovada)) return aprovada;
            Shader shader = tinta.shader;
            bool ehLit = false;
            if (shader != null && !shadersLit.TryGetValue(shader, out ehLit))
            {
                ehLit = shader.name == "Universal Render Pipeline/Lit" || shader.name == "HDRP/Lit";
                if (shadersLit.Count < 32)
                    shadersLit.Add(shader, ehLit);
            }
            aprovada = ehLit && shader.isSupported &&
                tinta.renderQueue <= (int)RenderQueue.GeometryLast &&
                tinta.HasProperty(ZWrite) && tinta.GetFloat(ZWrite) == 1f &&
                !tinta.IsKeywordEnabled("_ALPHATEST_ON") && !tinta.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT");
            // Materiais da cidade são compartilhados; só reservar espaço para
            // os primeiros. As provas do renderer e da caixa continuam por objeto.
            if (tintasDosBloqueios.Count < MaxTintasPorConsulta)
                tintasDosBloqueios.Add(tinta, aprovada);
            return aprovada;
        }

        private int PrepararBloqueios(Camera vista, Plane[] planos, CostaCorteDeQuadras<Visual>.Oclusor[] destino)
        {
            if (totalMacicos == 0 || vista.orthographic || vista.stereoEnabled || vista.cameraType != CameraType.Game)
                return 0;
            Vector3 olho = vista.transform.position;
            if (!NoMapa(olho)) return 0;
            Matrix4x4 view = vista.worldToCameraMatrix;
            // A prova usa a origem física da câmera. Uma vista espelhada ou
            // deslocada por matriz customizada não pode usar essa origem.
            if (!(view.MultiplyPoint3x4(olho).sqrMagnitude < .0001f)) return 0;
            int quantidade = 0, camadas = vista.cullingMask;
            Plane perto = planos[4];
            Vector3 n = perto.normal;
            var normalAbs = new Vector3(Math.Abs(n.x), Math.Abs(n.y), Math.Abs(n.z));
            // Uma caixa local pode alcançar a vista mesmo com centro fora
            // dos 90 m. Inclua sua maior extensão antes de consultar as faixas.
            float margem = AlcanceDosOclusores + ExtensaoLocalMaxima;
            int fim = FaixaDoOclusor(olho.z + margem);
            for (int faixa = FaixaDoOclusor(olho.z - margem); faixa <= fim; faixa++)
                if (macicosPorFaixa.TryGetValue(faixa, out var candidatos))
                    foreach (Casca casca in candidatos) Considerar(casca);
            foreach (Casca casca in macicosLongos) Considerar(casca);
            return quantidade;

            bool Antes(float d, int ordem, int i) => d < distanciasDosBloqueios[i] ||
                d == distanciasDosBloqueios[i] && ordem < ordemDosBloqueios[i];

            void Considerar(Casca casca)
            {
                float d = casca.Limites.SqrDistance(olho);
                int ordem = casca.OrdemOclusor;
                if (!(d > 1f && d <= AlcanceDosOclusores * AlcanceDosOclusores) ||
                    quantidade == destino.Length && !Antes(d, ordem, quantidade - 1)) return;
                // A caixa registrada deve coincidir exatamente com a caixa atual
                // mais abaixo. Descarte o plano próximo antes de consultar GPU/material.
                if (!(perto.GetDistanceToPoint(casca.Limites.center) -
                    Vector3.Dot(normalAbs, casca.Limites.extents) > .2f)) return;
                var r = casca.Renderer;
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff ||
                    r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || (camadas & (1 << r.gameObject.layer)) == 0 ||
                    casca.Filtro == null || casca.Filtro.sharedMesh != casca.MalhaPerto || r.HasPropertyBlock()) return;
                if (!TintaOpacaDosBloqueios(r.sharedMaterial)) return;
                Matrix4x4 m = r.localToWorldMatrix;
                // AABB só é sólida se o cubo continua alinhado aos eixos.
                if (m.m01 != 0 || m.m02 != 0 || m.m10 != 0 || m.m12 != 0 || m.m20 != 0 || m.m21 != 0) return;
                var volume = r.bounds;
                if (!volume.Equals(casca.Limites))
                    return; // Se a caixa mudou, a aprovação anterior não pode ser reutilizada.
                volume.Expand(-.4f); // Folga de 20 cm por face, até em ângulos rasantes.
                int i = Math.Min(quantidade, destino.Length - 1);
                while (i > 0 && Antes(d, ordem, i - 1))
                {
                    destino[i] = destino[i - 1];
                    distanciasDosBloqueios[i] = distanciasDosBloqueios[i - 1];
                    ordemDosBloqueios[i] = ordemDosBloqueios[i - 1];
                    i--;
                }
                destino[i] = new CostaCorteDeQuadras<Visual>.Oclusor(olho, volume);
                distanciasDosBloqueios[i] = d;
                ordemDosBloqueios[i] = ordem;
                if (quantidade < destino.Length) quantidade++;
            }
        }

        private bool VistaPrincipalDisponivel(Camera vista)
        {
            if (vista != null && vista.isActiveAndEnabled) return true;
            origemPlanosA = origemPlanosB = null;
            return false;
        }

        private static void ExtrairPlanos(Camera camera, Plane[] planos, ref Matrix4x4 anterior, ref Camera origem)
        {
            // Ler cullingMatrix, não reconstruir a projeção: a câmera pode ter
            // substituído os planos, até entre callbacks de um mesmo quadro.
            Matrix4x4 matriz = camera.cullingMatrix;
            // Comparação por bits: não engolir jitter, mudança de frustum ou
            // matriz especial que difere em um único coeficiente.
            if (ReferenceEquals(origem, camera) && matriz.m23 == anterior.m23 && matriz.m03 == anterior.m03 &&
                matriz.m13 == anterior.m13 &&
                MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref matriz, 1))
                    .SequenceEqual(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref anterior, 1)))) return;
            GeometryUtility.CalculateFrustumPlanes(matriz, planos);
            anterior = matriz;
            origem = camera;
        }

        private void IncluirNoCorte(Visual v)
        {
            if (v.Renderer == null || v.Renderer.shadowCastingMode != ShadowCastingMode.Off) return;
            v.Quadra = corte.Incluir(v, v.Renderer.bounds);
            if (vinculado || corte.Total < CostaCorteDeQuadras<Visual>.Minimo) return;
            RenderPipelineManager.beginCameraRendering += AntesDaCamera;
            vinculado = true;
        }

        internal long BytesResidentesEstimados => bytesResidentes + bytesRetidos;

        private sealed class Parte
        {
            internal Vector3 Centro;
            internal float Raio;
            internal Material Material;
            internal bool RecebeSombras;
            internal ReflectionProbeUsage Reflexos;
            internal LightProbeUsage Luz;
            internal CombineInstance[] Fontes;
            internal bool IndiceLongo;
            internal int Id;
            internal long BytesEstimados;
            internal Transform Pai;
            internal float Limiar, TamanhoDoGrupoOriginal;
            internal Visual Visual;
            internal Mesh Malha;
        }

        private const int LimiteMetadadosDaParte = 64;
        private readonly Dictionary<(Mesh, int), (int Vertices, uint Indices, Bounds Limites)> metadadosDaParte = new(16);
        private readonly List<CombineInstance> fontesDaParte = new();

        internal void Registrar(Transform pai, Vector3 centro, Material material, bool recebeSombras,
            ReflectionProbeUsage reflexos, LightProbeUsage luz, CombineInstance[] fontes, float limiar)
        {
            if (grade != null) Invalidar();
            var agrupadas = fontesDaParte;
            int capacidade = Math.Min(fontes.Length, MaxFontesPorParte);
            if (agrupadas.Capacity < capacidade) agrupadas.Capacity = capacidade;
            float raio = 0f;
            long vertices = 0, indices = 0;
            Mesh anterior = null;
            int submalhaAnterior = -1, verticesDaMalha = 0;
            uint indicesDaSubmalha = 0;
            Bounds limites = default, grupoOriginal = default;
            bool temLimites = false;
            int primeiraParte = partes.Count;
            // Usado só durante esta chamada síncrona. Os lotes conservam seus próprios arrays.
            try
            {
                foreach (CombineInstance fonte in fontes)
                {
                    Mesh malha = fonte.mesh;
                    int submalha = fonte.subMeshIndex;
                    if (malha == null) continue;
                    if (!ReferenceEquals(anterior, malha) || submalha != submalhaAnterior)
                    {
                        var chave = (malha, submalha);
                        if (!metadadosDaParte.TryGetValue(chave, out var dados))
                        {
                            if (!malha.isReadable || (uint)submalha >= (uint)malha.subMeshCount) continue;
                            dados = (malha.vertexCount, malha.GetIndexCount(submalha), malha.bounds);
                            if (metadadosDaParte.Count < LimiteMetadadosDaParte) metadadosDaParte.Add(chave, dados);
                        }
                        (verticesDaMalha, indicesDaSubmalha, limites) = dados;
                        anterior = malha;
                        submalhaAnterior = submalha;
                    }
                    if (verticesDaMalha == 0 || indicesDaSubmalha == 0) continue;
                    long novosVertices = vertices + verticesDaMalha;
                    long novosIndices = indices + indicesDaSubmalha;
                    // O limite de fontes sozinho não limita um CombineMeshes
                    // caro. Permitir uma fonte grande só se não puder ser dividida.
                    if (agrupadas.Count > 0 && (agrupadas.Count >= MaxFontesPorParte ||
                        EstimarBytes(novosVertices, novosIndices) > MaxBytesPorParte))
                        FecharParte();

                    agrupadas.Add(fonte);
                    vertices += verticesDaMalha;
                    indices += indicesDaSubmalha;
                    Matrix4x4 m = fonte.transform;
                    Vector3 e = limites.extents;
                    Vector3 x = m.MultiplyVector(new Vector3(e.x, 0f, 0f));
                    Vector3 z = m.MultiplyVector(new Vector3(0f, 0f, e.z));
                    Vector3 y = m.MultiplyVector(new Vector3(0f, e.y, 0f));
                    Vector3 c = m.MultiplyPoint3x4(limites.center);
                    raio = Mathf.Max(raio, Horizontal(c) + Horizontal(x) + Horizontal(y) + Horizontal(z));
                    if (limiar > 0f)
                    {
                        Vector3 ext = new(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                            Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
                        Bounds fonteNoGrupo = new(c, ext * 2f);
                        if (temLimites) grupoOriginal.Encapsulate(fonteNoGrupo);
                        else { grupoOriginal = fonteNoGrupo; temLimites = true; }
                    }
                }
                FecharParte();
                if (temLimites && partes.Count - primeiraParte > 1)
                {
                    Vector3 tamanho = grupoOriginal.size;
                    float maior = Mathf.Max(tamanho.x, Mathf.Max(tamanho.y, tamanho.z));
                    for (int i = primeiraParte; i < partes.Count; i++)
                        partes[i].TamanhoDoGrupoOriginal = maior;
                }
            }
            finally
            {
                agrupadas.Clear();
                metadadosDaParte.Clear();
            }

            void FecharParte()
            {
                if (agrupadas.Count == 0) return;
                var grupo = agrupadas.Count == fontes.Length ? fontes : agrupadas.ToArray();
                partes.Add(new Parte {
                    Pai = pai, Centro = centro, Raio = raio, Material = material,
                    RecebeSombras = recebeSombras, Reflexos = reflexos, Luz = luz, Fontes = grupo, Limiar = limiar,
                    IndiceLongo = vertices > ushort.MaxValue, BytesEstimados = EstimarBytes(vertices, indices)
                });
                agrupadas.Clear();
                vertices = indices = 0;
                raio = 0f;
            }
        }

        private static long EstimarBytes(long vertices, long indices) =>
            vertices * 64 + indices * (vertices > ushort.MaxValue ? 4 : 2);

        private static float Horizontal(Vector3 pos) => Mathf.Sqrt(pos.x * pos.x + pos.z * pos.z);

        private void Invalidar()
        {
            corte.Limpar();
            if (vinculado) RenderPipelineManager.beginCameraRendering -= AntesDaCamera;
            vinculado = false;
            origemPlanosA = origemPlanosB = null;
            proximo.Cancelar();
            proximo = new CostaRegioesExternas.Plano();
            calculando = false;
            atual = new CostaRegioesExternas.Plano();
            planoValido = false;
            grade = null;
            raizes.Clear();
            revisarEm = 0f;
            mediu = mediu2 = false;
            auditar = 0;
        }

        private bool MudouOrigem()
        {
            foreach (var par in raizes)
                if (par.Key == null || par.Key.localToWorldMatrix != par.Value) return true;
            return false;
        }

        // O centro do lote já é a célula de 24 m calculada por FinishDecoration.
        // Se a cena mover/remover uma raiz, compacte os ids ANTES do próximo plano.
        private void Indexar(float agora)
        {
            if (grade != null) Invalidar();
            var indice = new CostaRegioesExternas(partes.Count);
            for (int i = 0; i < partes.Count; i++)
            {
                Parte p = partes[i];
                if (p.Pai == null)
                {
                    DescartarOrfa(p);
                    partes[i] = partes[partes.Count - 1];
                    partes.RemoveAt(partes.Count - 1);
                    i--;
                    continue;
                }
                if (!raizes.TryGetValue(p.Pai, out var matriz))
                {
                    matriz = p.Pai.localToWorldMatrix;
                    raizes.Add(p.Pai, matriz);
                }
                Vector3 centro = matriz.MultiplyPoint3x4(p.Centro);
                p.Id = i;
                indice.Adicionar(CostaCity.RegionAt(centro), centro.x, centro.z, p.Raio, p.BytesEstimados);
                if (p.Visual != null)
                {
                    indice.Montou(i, agora);
                    if (Disponivel(p.Visual)) IncluirNoCorte(p.Visual);
                }
            }
            grade = indice;
        }

        // Antecipar o primeiro plano enquanto a Unity calcula o NavMesh. Não depende da câmera do menu.
        internal IEnumerable<float> Preparar(Vector3 ponto)
        {
            if (partes.Count == 0 || grade != null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                yield break;
            float agora = Time.unscaledTime;
            Indexar(agora);
            var vista = new CostaRegioesExternas.Vista(ponto.x, ponto.z, ponto.x, ponto.z, 80f);
            orcamentoAnterior = CostaOrcamentoExterior.Limite(PlataformaLeve, 0, false);
            limiteEstritoAnterior = false;
            proximo.Iniciar(grade, new CostaRegioesExternas.Janela(vista, default, false),
                agora, orcamentoAnterior - bytesResidentes);
            calculando = true;
            anterior = olhar = ponto;
            mediu = true;
            anteriorEm = agora;
            revisarEm = agora + Intervalo;
            // Aquecimento oportunista. Nunca segurar a tela indefinidamente por trabalho visual.
            for (int i = 0; i < 8 && !proximo.Pronto; i++) yield return 0f;
            Receber();
            if (!planoValido) yield break;
            int limite = Math.Min(PlataformaLeve ? 20 : 40, atual.Entradas);
            long teto = orcamentoAnterior / 4;
            var fatia = new CostaWorldBuildSlice(PlataformaLeve);
            for (int i = 0; i < limite; i++)
            {
                Parte p = partes[atual.ProximaEntrada()];
                if (p.Pai == null || p.Visual != null || bytesResidentes + p.BytesEstimados > teto) continue;
                Montar(p);
                bytesResidentes += p.BytesEstimados;
                grade.Montou(p.Id, Time.unscaledTime);
                if (fatia.Exhausted)
                {
                    yield return (i + 1f) / limite;
                    fatia.BeginFrame();
                }
            }
        }

        internal static Vector3 Prever(Vector3 atual, Vector3 anterior, float dt)
        {
            Vector3 trecho = atual - anterior;
            trecho.y = 0f;
            float dist = Horizontal(trecho);
            // Uma mudança de câmera ou teleporte não deve preaquecer a direção anterior.
            if (!(dt >= .04f && dt <= .35f) || !(dist >= .25f && dist <= dt * 63f))
                return atual;
            return atual + trecho * (Mathf.Min(64f, dist * 1.05f / dt) / dist);
        }

        internal void Atualizar(Camera vista, Camera segunda, int pressao, bool memoria, float alcanceDetalhes) =>
            Atualizar(vista, segunda, Time.unscaledTime, pressao, memoria, alcanceDetalhes);

        internal void Atualizar(Camera vista, Camera segunda, float agora, int pressao = 0, bool memoria = false, float alcanceDetalhes = float.PositiveInfinity)
        {
            principal = vista;
            adicional = segunda;
            if (vinculado && (GraphicsSettings.currentRenderPipeline == null ||
                vista == null || !vista.isActiveAndEnabled)) corte.Revelar();
            if (memoria || pressao > 0) LimitarRetencao(0, 0);
            // O aviso de RAM ainda vale na troca de câmera ou após a saída da última região.
            bool poucaReserva = PlataformaLeve || HarborGraphics.PerfilLeveDoLauncher ||
                memoriaFisicaMiB is > 0 and <= 4096;
            int limiteReserva = memoria ? 0 : poucaReserva ? 4 : 12;
            // Sob pressão de memória esvazia a reserva de uma vez; senão, uma por chamada.
            while (reserva.Count > limiteReserva)
            {
                Object.Destroy(reserva.Pop().Objeto);
                if (!memoria)
                    break;
            }
            if (!VistaPrincipalDisponivel(vista)) return;
            Vector3 pos = vista.transform.position;
            bool dupla = segunda != null && segunda.isActiveAndEnabled;
            Vector3 pos2 = dupla ? segunda.transform.position : pos;
            AtualizarCascas(pos, pos2, dupla, alcanceDetalhes, agora);
            if (partes.Count == 0) return;
            long orcamento = CostaOrcamentoExterior.Limite(PlataformaLeve, pressao, memoria);
            bool excedeuOrcamento = bytesResidentes > orcamento;
            bool mudouOrcamento = orcamentoAnterior != orcamento || limiteEstritoAnterior != memoria;
            orcamentoAnterior = orcamento;
            limiteEstritoAnterior = memoria;
            bool reter = !memoria && pressao <= 0 && !excedeuOrcamento;
            // Só a reserva inativa fica menor. Não diminua o alcance,
            // nem remova geometria atualmente visível em PCs de pouca RAM.
            long teto = reter ? Math.Min(orcamento - bytesResidentes, poucaReserva ? 1048576L : 4194304L) : 0L;
            int vagas = reter ? (poucaReserva ? 2 : 4) : 0;
            LimitarRetencao(vagas, teto);
            if (grade == null || MudouOrigem()) Indexar(agora);
            if (partes.Count == 0) return;
            // Verificação amortizada de componentes removidos sem destruir a raiz.
            for (int i = 0; i < Math.Min(MaxRevalidacoes, partes.Count); i++)
            {
                Parte p = partes[auditar];
                if (++auditar == partes.Count) auditar = 0;
                if (p.Visual != null && !Disponivel(p.Visual)) Soltar(p, 0);
            }

            bool salto = !mediu || (pos - anterior).sqrMagnitude > 32f * 32f ||
                dupla != mediu2 || dupla && (pos2 - anterior2).sqrMagnitude > 32f * 32f;
            if (salto || mudouOrcamento)
            {
                if (calculando) proximo.Cancelar();
                // Invalide a fila, mas retenha seus buffers para o próximo ciclo.
                planoValido = false;
                revisarEm = agora; // Replaneje mesmo se o worker anterior levar mais um quadro para sair.
            }
            Receber();
            bool revisar = !calculando && agora >= revisarEm;
            // O plano pode chegar ou ser invalidado a cada quadro. Só pule a
            // leitura de farClipPlane depois desses dois passos e sem fila útil.
            if (!revisar && (!planoValido || atual.Entradas == 0 && atual.Saidas == 0)) return;
            if (revisar)
            {
                olhar = mediu ? Prever(pos, anterior, agora - anteriorEm) : pos;
                olhar2 = dupla && mediu2 ? Prever(pos2, anterior2, agora - anteriorEm) : pos2;
                mediu = true;
                mediu2 = dupla;
                anteriorEm = agora;
                anterior = pos;
                anterior2 = pos2;
                revisarEm = agora + Intervalo;
            }
            // A mesma fotografia serve para o worker e para as filas neste
            // quadro. Nunca reutilize a posição ou o alcance do quadro anterior.
            var janela = Visao();
            if (revisar)
            {
                long saldo = orcamento - bytesResidentes;
                if (!planoValido || !atual.Reaproveitar(grade, janela, agora, saldo, memoria))
                {
                    proximo.Iniciar(grade, janela, agora, saldo, limiteEstrito: memoria);
                    calculando = true;
                    Receber();
                }
            }
            if (!planoValido) return;
            // Sempre revalidar na posição corrente. Na troca de câmera, a fila antiga
            // não pode desmontar o segundo jogador nem criar lote que ficou para trás.
            bool maquinaLeve = PlataformaLeve || HarborGraphics.PerfilLeveDoLauncher || memoriaFisicaMiB <= 4096;
            var fatia = new CostaOrcamentoExterior.Fatia(Time.realtimeSinceStartupAsDouble,
                maquinaLeve || memoria || pressao > 0);
            int limiteSaidas = excedeuOrcamento ? 12 : 2;
            for (int i = 0; i < limiteSaidas && atual.Saidas > 0; i++)
            {
                if (!memoria && !fatia.PodeContinuar(Time.realtimeSinceStartupAsDouble)) break;
                Parte p = partes[atual.ProximaSaida()];
                if (p.Pai == null || p.Visual == null) continue;
                Vector3 centro = p.Pai.TransformPoint(p.Centro);
                bool liberarEmEmergencia = memoria && bytesResidentes > orcamento;
                if (!liberarEmEmergencia && (janela.Imediata(centro.x, centro.z, p.Raio) ||
                    bytesResidentes <= orcamento && janela.Quer(centro.x, centro.z, p.Raio, true))) continue;
                Soltar(p, limiteReserva, vagas, teto);
                fatia.Registrar(false);
            }
            // Destroy é adiado pela Unity; não combine novas malhas no mesmo quadro de recuperação.
            if (memoria && excedeuOrcamento) return;
            int montagens = memoria || pressao > 1 ? 1 : PlataformaLeve ? 3 : 6;
            for (int i = 0; i < MaxRevalidacoes && atual.Entradas > 0; ++i)
            {
                if (!fatia.PodeContinuar(Time.realtimeSinceStartupAsDouble)) break;
                Parte p = partes[atual.EspiarEntrada()];
                if (p.Pai == null || p.Visual != null)
                {
                    atual.ProximaEntrada();
                    continue;
                }
                Vector3 centro = p.Pai.TransformPoint(p.Centro);
                bool perto = janela.Imediata(centro.x, centro.z, p.Raio);
                if (!janela.Quer(centro.x, centro.z, p.Raio, false) ||
                    !CostaOrcamentoExterior.PodeMontar(p.BytesEstimados, orcamento - bytesResidentes, perto, memoria))
                {
                    atual.ProximaEntrada();
                    continue;
                }
                bool frio = p.Malha == null;
                if (frio && !fatia.PodeMontarFrio) break;
                atual.ProximaEntrada();
                if (recentes.Remove(p))
                {
                    bytesRetidos -= p.BytesEstimados;
                    if (p.Malha != null) MalhasReutilizadas++;
                }
                LimitarRetencao(vagas, Math.Min(teto, orcamento - bytesResidentes - p.BytesEstimados));
                Montar(p);
                bytesResidentes += p.BytesEstimados;
                grade.Montou(p.Id, agora);
                fatia.Registrar(frio);
                if (--montagens == 0) break;
            }

            CostaRegioesExternas.Janela Visao() => new(
                new(pos.x, pos.z, olhar.x, olhar.z, Mathf.Min(vista.farClipPlane, alcanceDetalhes)),
                new(pos2.x, pos2.z, olhar2.x, olhar2.z, dupla ? Mathf.Min(segunda.farClipPlane, alcanceDetalhes) : 0f), dupla);
        }

        private void Receber()
        {
            if (!calculando || !proximo.Pronto) return;
            calculando = false;
            if (proximo.Falha != null) throw new InvalidOperationException("Falha no plano de regiões.", proximo.Falha);
            if (!proximo.Confirmar(grade, atual)) return;
            var anteriorPlano = atual;
            atual = proximo;
            proximo = anteriorPlano;
            planoValido = true;
        }

        private void DescartarOrfa(Parte p)
        {
            if (p.Visual != null)
            {
                Soltar(p, 0);
                return;
            }
            if (recentes.Remove(p))
                bytesRetidos = Math.Max(0, bytesRetidos - p.BytesEstimados);
            if (p.Malha != null) Object.Destroy(p.Malha);
            p.Malha = null;
        }

        private static bool Disponivel(Visual v) =>
            v.Objeto != null && v.Filtro != null && v.Renderer != null && v.Lod != null;

        private Visual ObterVisual()
        {
            while (reserva.Count > 0)
            {
                Visual v = reserva.Pop();
                if (!Disponivel(v))
                {
                    if (v.Objeto != null) Object.Destroy(v.Objeto);
                    continue;
                }
                VisuaisReutilizados++;
                return v;
            }
            var obj = new GameObject("Detalhe externo da região");
            obj.SetActive(false);
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var lod = obj.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.CrossFade;
            VisuaisCriados++;
            return new Visual {
                Objeto = obj, Filtro = obj.AddComponent<MeshFilter>(), Renderer = renderer,
                Lod = lod, Niveis = new[] { new LOD(0f, new Renderer[] { renderer }) { fadeTransitionWidth = .16f } }
            };
        }

        private void Montar(Parte p)
        {
            using (CriarMarcador.Auto())
            {
                Mesh mesh = p.Malha;
                if (mesh == null)
                {
                    mesh = new Mesh { name = "Detalhe externo da região" };
                    try
                    {
                        if (p.IndiceLongo)
                            mesh.indexFormat = IndexFormat.UInt32;
                        using (CombinarMarcador.Auto())
                            mesh.CombineMeshes(p.Fontes);
                        using (EnviarMarcador.Auto())
                            mesh.UploadMeshData(true);
                    }
                    catch
                    {
                        Object.Destroy(mesh);
                        throw;
                    }
                }
                Visual visual = ObterVisual();
                p.Malha = mesh;
                p.Visual = visual;
                visual.Objeto.transform.SetParent(p.Pai, false);
                visual.Objeto.transform.localPosition = p.Centro;
                visual.Filtro.sharedMesh = mesh;
                visual.Renderer.sharedMaterial = p.Material;
                visual.Renderer.receiveShadows = p.RecebeSombras;
                visual.Renderer.reflectionProbeUsage = p.Reflexos;
                visual.Renderer.lightProbeUsage = p.Luz;
                visual.Lod.enabled = p.Limiar > 0f;
                if (visual.Lod.enabled)
                {
                    Vector3 tamanho = mesh.bounds.size;
                    float maior = Mathf.Max(tamanho.x, Mathf.Max(tamanho.y, tamanho.z));
                    float tamanhoReferencia = p.TamanhoDoGrupoOriginal > 0f ? p.TamanhoDoGrupoOriginal : maior;
                    float h = CostaCorteDeQuadras<Visual>.Limiar(p.Limiar, tamanhoReferencia, PlataformaLeve);
                    // Escale o limiar pelo tamanho para manter a distância
                    // de desaparecimento do grupo completo após repartir.
                    if (tamanhoReferencia > 0f) h *= Mathf.Min(1f, maior / tamanhoReferencia);
                    visual.Niveis[0].screenRelativeTransitionHeight = h;
                    visual.Niveis[0].fadeTransitionWidth = CostaPerfisVisuais.FaixaDeLod(1f, h, PlataformaLeve ? .19f : .26f);
                    visual.Lod.SetLODs(visual.Niveis);
                    visual.Lod.RecalculateBounds();
                }
                visual.Objeto.SetActive(true);
                IncluirNoCorte(visual);
            }
        }

        private void LimitarRetencao(int vagas, long teto)
        {
            while (recentes.Count > 0 && (recentes.Count > vagas || bytesRetidos > teto))
            {
                Parte antiga = recentes[0];
                recentes.RemoveAt(0);
                bytesRetidos -= antiga.BytesEstimados;
                if (antiga.Malha != null) Object.Destroy(antiga.Malha);
                antiga.Malha = null;
            }
        }

        private void Soltar(Parte p, int limiteReserva, int vagas = 0, long teto = 0)
        {
            using (SoltarMarcador.Auto())
            {
                Visual visual = p.Visual;
                p.Visual = null;
                if (visual != null)
                {
                    corte.Retirar(visual, visual.Quadra);
                    visual.Quadra = null;
                }
                grade?.Soltou(p.Id);
                if (visual != null)
                    bytesResidentes = Math.Max(0, bytesResidentes - p.BytesEstimados);
                if (visual != null && !Disponivel(visual))
                {
                    if (visual.Objeto != null) Object.Destroy(visual.Objeto);
                }
                else if (visual != null)
                {
                    visual.Objeto.SetActive(false);
                    visual.Filtro.sharedMesh = null;
                    visual.Renderer.sharedMaterial = null;
                    if (reserva.Count < limiteReserva)
                        reserva.Push(visual);
                    else
                        Object.Destroy(visual.Objeto);
                }
                if (p.Malha != null)
                {
                    if (vagas > 0 && p.BytesEstimados <= teto)
                    {
                        LimitarRetencao(vagas - 1, teto - p.BytesEstimados);
                        recentes.Add(p);
                        bytesRetidos += p.BytesEstimados;
                    }
                    else
                    {
                        Object.Destroy(p.Malha);
                        p.Malha = null;
                    }
                }
            }
        }

        internal void Liberar()
        {
            principal = adicional = null;
            LimitarRetencao(0, 0);
            MalhasReutilizadas = 0;
            foreach (Parte p in partes)
                if (p.Visual != null || p.Malha != null)
                    Soltar(p, 0);
            while (reserva.Count > 0)
                Object.Destroy(reserva.Pop().Objeto);
            VisuaisCriados = VisuaisReutilizados = 0;
            partes.Clear();
            cascas.Clear();
            revisaoDasCascasValida = false;
            macicosPorFaixa.Clear();
            macicosLongos.Clear();
            totalMacicos = 0;
            fachadasComTransicao = 0;
            shadersLit.Clear();
            bytesResidentes = 0;
            Invalidar();
        }
    }
}
