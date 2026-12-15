using System;
using System.Collections.Generic;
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
        private static readonly ProfilerMarker SoltarMarcador = new("Costa.City.Exterior.Evict");
        private const int MaxFontesPorParte = 96;
        private const float Intervalo = .16f, Retencao = 2.5f, Margem = 32f;
        private readonly List<Parte> partes = new();
        private readonly List<Casca> cascas = new();
        private float revisarCascasEm;

        private sealed class Casca
        {
            internal MeshRenderer Renderer;
            internal MeshFilter Filtro;
            internal Material Perto, Longe;
            internal Mesh MalhaPerto, MalhaLonge;
            internal Bounds Limites;
            internal ShadowCastingMode Sombras;
            internal bool RecebeSombras, Distante;
        }

        internal void RegistrarCasca(GameObject objeto, Material material, Mesh proxy = null)
        {
            var renderer = objeto.GetComponent<MeshRenderer>();
            var filtro = objeto.GetComponent<MeshFilter>();
            if (renderer == null || filtro == null) return;
            cascas.Add(new Casca
            {
                Renderer = renderer, Filtro = filtro, Limites = renderer.bounds,
                Perto = renderer.sharedMaterial, Longe = material, MalhaPerto = filtro.sharedMesh,
                MalhaLonge = proxy ?? filtro.sharedMesh, Sombras = renderer.shadowCastingMode,
                RecebeSombras = renderer.receiveShadows
            });
        }

        private void AtualizarCascas(Vector3 pos, Vector3 pos2, bool dupla, float alcance, float agora)
        {
            if (agora < revisarCascasEm) return;
            revisarCascasEm = agora + .22f;
            foreach (Casca casca in cascas)
            {
                if (casca.Renderer == null) continue;
                float limite = Mathf.Clamp(alcance, 55f, 175f) + (casca.Distante ? -8f : 8f);
                float distancia = casca.Limites.SqrDistance(pos);
                if (dupla) distancia = Mathf.Min(distancia, casca.Limites.SqrDistance(pos2));
                bool distante = distancia > limite * limite;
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
        private readonly List<Parte> pendentes = new();
        private static readonly Comparison<Parte> PorDistancia = (a, b) => a.Prioridade.CompareTo(b.Prioridade);
        private static readonly Comparison<Parte> PorAntiguidade = (a, b) => a.UltimoUso.CompareTo(b.UltimoUso);
        private readonly List<Parte> candidatosDespejo = new();
        private const int MaxRevalidacoes = 16;
        private long bytesResidentes, bytesRetidos;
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
        }
        private static readonly bool PlataformaLeve = Application.isMobilePlatform ||
            CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;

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
            internal bool IndiceLongo, PertoDaCamera;
            internal long BytesEstimados;
            internal Transform Pai;
            internal float Limiar, Prioridade, UltimoUso = float.NegativeInfinity;
            internal Visual Visual;
            internal Mesh Malha;
        }

        internal void Registrar(Transform pai, Vector3 centro, Material material, bool recebeSombras,
            ReflectionProbeUsage reflexos, LightProbeUsage luz, CombineInstance[] fontes, float limiar)
        {
            for (int inicio = 0; inicio < fontes.Length; inicio += MaxFontesPorParte)
            {
                int tamanho = Math.Min(MaxFontesPorParte, fontes.Length - inicio);
                CombineInstance[] grupo;
                if (tamanho == fontes.Length) grupo = fontes;
                else
                {
                    grupo = new CombineInstance[tamanho];
                    Array.Copy(fontes, inicio, grupo, 0, tamanho);
                }
                float raio = 0f;
                long vertices = 0, indices = 0;
                foreach (CombineInstance fonte in grupo)
                {
                    vertices += fonte.mesh.vertexCount;
                    indices += fonte.mesh.GetIndexCount(fonte.subMeshIndex);
                    Bounds b = fonte.mesh.bounds;
                    Matrix4x4 m = fonte.transform;
                    Vector3 x = m.MultiplyVector(new Vector3(b.extents.x, 0f, 0f));
                    Vector3 z = m.MultiplyVector(new Vector3(0f, 0f, b.extents.z));
                    Vector3 y = m.MultiplyVector(new Vector3(0f, b.extents.y, 0f));
                    Vector3 c = m.MultiplyPoint3x4(b.center);
                    raio = Mathf.Max(raio, Horizontal(c) + Horizontal(x) + Horizontal(y) + Horizontal(z));
                }
                partes.Add(new Parte {
                    Pai = pai, Centro = centro, Raio = raio, Material = material,
                    RecebeSombras = recebeSombras, Reflexos = reflexos, Luz = luz, Fontes = grupo, Limiar = limiar, IndiceLongo = vertices > ushort.MaxValue,
                    BytesEstimados = vertices * 64 + indices * (vertices > ushort.MaxValue ? 4 : 2)
                });
            }
        }

        private static float Horizontal(Vector3 pos) => Mathf.Sqrt(pos.x * pos.x + pos.z * pos.z);

        internal static float Folga(float x, float z, float raio, float alcance, bool residente)
        {
            float limite = alcance + raio + Margem + (residente ? Margem : 0f);
            return limite * limite - (x * x + z * z);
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
            if (memoria || pressao > 0) LimitarRetencao(0, 0);
            if (vista == null || !vista.isActiveAndEnabled)
                return;
            Vector3 pos = vista.transform.position;
            bool dupla = segunda != null && segunda.isActiveAndEnabled;
            Vector3 pos2 = dupla ? segunda.transform.position : pos;
            AtualizarCascas(pos, pos2, dupla, alcanceDetalhes, agora);
            if (partes.Count == 0) return;
            long orcamento = CostaOrcamentoExterior.Limite(PlataformaLeve, pressao, memoria);
            bool excedeuOrcamento = bytesResidentes > orcamento;
            bool reter = !memoria && pressao <= 0 && !excedeuOrcamento;
            long teto = reter ? Math.Min(orcamento - bytesResidentes, PlataformaLeve ? 1048576L : 4194304L) : 0L;
            int vagas = reter ? (PlataformaLeve ? 2 : 4) : 0;
            LimitarRetencao(vagas, teto);
            int limiteReserva = memoria ? 0 : PlataformaLeve ? 4 : 12;
            // Sob pressão de memória esvazia a reserva de uma vez; senão, uma por chamada.
            while (reserva.Count > limiteReserva)
            {
                Object.Destroy(reserva.Pop().Objeto);
                if (!memoria)
                    break;
            }
            if (agora >= revisarEm || (pos - anterior).sqrMagnitude > 32f * 32f ||
                dupla != mediu2 || dupla && (pos2 - anterior2).sqrMagnitude > 32f * 32f)
            {
                olhar = mediu ? Prever(pos, anterior, agora - anteriorEm) : pos;
                olhar2 = dupla && mediu2 ? Prever(pos2, anterior2, agora - anteriorEm) : pos2;
                mediu = true;
                mediu2 = dupla;
                anteriorEm = agora;
                anterior = pos;
                anterior2 = pos2;
                revisarEm = agora + Intervalo;

                // Fora de pressão, uma remoção por pesquisa. Sob pressão, várias até voltar
                // ao orçamento (limitado), para não reter o excesso por muitos segundos.
                pendentes.Clear();
                candidatosDespejo.Clear();
                Vector3 avanco = olhar - pos, avanco2 = olhar2 - pos2;
                float alcance = Mathf.Min(vista.farClipPlane, alcanceDetalhes);
                float alcance2 = dupla ? Mathf.Min(segunda.farClipPlane, alcanceDetalhes) : 0f;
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
                    if (p.Visual != null && !Disponivel(p.Visual))
                        Soltar(p, 0);
                    Vector3 centro = p.Pai.TransformPoint(p.Centro);
                    p.PertoDaCamera = PertoImediato(centro - pos,p.Raio) || dupla && PertoImediato(centro - pos2,p.Raio);
                    bool quer = Quer(p, centro, pos, olhar, alcance, dupla, pos2, olhar2, alcance2);
                    if (quer && (!excedeuOrcamento || p.PertoDaCamera))
                        p.UltimoUso = agora;
                    if (quer && p.Visual == null)
                    {
                        p.Prioridade = CostaOrcamentoExterior.Prioridade(
                            centro.x - pos.x, centro.z - pos.z, avanco.x, avanco.z);
                        if (dupla) p.Prioridade = Mathf.Min(p.Prioridade, CostaOrcamentoExterior.Prioridade(
                            centro.x - pos2.x, centro.z - pos2.z, avanco2.x, avanco2.z));
                        if (p.PertoDaCamera) p.Prioridade -= 1_000_000f;
                        if (p.PertoDaCamera || bytesResidentes + p.BytesEstimados <= orcamento)
                            pendentes.Add(p);
                    }
                    else if ((!quer || excedeuOrcamento) && !p.PertoDaCamera && p.Visual != null &&
                        agora - p.UltimoUso >= Retencao)
                        candidatosDespejo.Add(p);
                }
                if (candidatosDespejo.Count > 0)
                {
                    candidatosDespejo.Sort(PorAntiguidade);
                    int limiteDespejo = excedeuOrcamento ? 16 : 1;
                    int despejados = 0;
                    foreach (Parte candidato in candidatosDespejo)
                    {
                        if (despejados >= limiteDespejo || despejados > 0 && bytesResidentes <= orcamento)
                            break;
                        Soltar(candidato, limiteReserva, vagas, teto);
                        despejados++;
                    }
                }
                CostaOrcamentoExterior.Preparar(pendentes, PorDistancia);
            }

            // Uma curva ou mudança de orçamento pode invalidar muitas peças.
            // Retome a fila no quadro seguinte em vez de esgotá-la de uma vez.
            if (pendentes.Count == 0) return;
            float limite = Mathf.Min(vista.farClipPlane, alcanceDetalhes);
            float limite2 = dupla ? Mathf.Min(segunda.farClipPlane, alcanceDetalhes) : 0f;
            int montagens = memoria || pressao > 1 ? 1 : PlataformaLeve ? 3 : 6;
            for (int i = 0; i < MaxRevalidacoes && pendentes.Count > 0; ++i)
            {
                Parte p = CostaOrcamentoExterior.Retirar(pendentes, PorDistancia);
                if (p.Pai == null) continue;
                // Confere as posições atuais antes de montar uma peça enfileirada em
                // revisão anterior (por exemplo, depois de descer de um carro rápido).
                Vector3 centro = p.Pai.TransformPoint(p.Centro);
                bool perto = PertoImediato(centro - pos, p.Raio) || dupla && PertoImediato(centro - pos2, p.Raio);
                if (!Quer(p, centro, pos, olhar, limite, dupla, pos2, olhar2, limite2) ||
                    !perto && bytesResidentes + p.BytesEstimados > orcamento)
                    continue;
                if (recentes.Remove(p))
                {
                    bytesRetidos -= p.BytesEstimados;
                    if (p.Malha != null) MalhasReutilizadas++;
                }
                LimitarRetencao(vagas, Math.Min(teto, orcamento - bytesResidentes - p.BytesEstimados));
                Montar(p);
                bytesResidentes += p.BytesEstimados;
                if (--montagens == 0) break;
            }
        }

        private static bool PertoImediato(Vector3 delta, float raio) =>
            delta.x * delta.x + delta.z * delta.z <= (raio + 65f) * (raio + 65f);

        private static bool Quer(Parte p, Vector3 c, Vector3 pos, Vector3 futuro, float alcance,
            bool dupla, Vector3 pos2, Vector3 futuro2, float alcance2)
        {
            bool residente = p.Visual != null;
            return Perto(c - pos, alcance) || Perto(c - futuro, alcance) ||
                dupla && (Perto(c - pos2, alcance2) || Perto(c - futuro2, alcance2));

            bool Perto(Vector3 delta, float distancia) => Folga(delta.x, delta.z, p.Raio, distancia, residente) >= 0f;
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
                        mesh.CombineMeshes(p.Fontes);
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
                    visual.Niveis[0].screenRelativeTransitionHeight = p.Limiar;
                    visual.Lod.SetLODs(visual.Niveis);
                    visual.Lod.RecalculateBounds();
                }
                visual.Objeto.SetActive(true);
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
            LimitarRetencao(0, 0);
            MalhasReutilizadas = 0;
            foreach (Parte p in partes)
                if (p.Visual != null || p.Malha != null)
                    Soltar(p, 0);
            while (reserva.Count > 0)
                Object.Destroy(reserva.Pop().Objeto);
            VisuaisCriados = VisuaisReutilizados = 0;
            partes.Clear();
            bytesResidentes = 0;
            pendentes.Clear();
            candidatosDespejo.Clear();
            revisarEm = 0;
            mediu = mediu2 = false;
        }
    }
}
