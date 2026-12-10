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
        private Vector3 anterior, anterior2, olhar, olhar2;
        private bool mediu, mediu2;
        private float revisarEm, anteriorEm;
        private readonly List<Parte> pendentes = new();
        private static readonly Comparison<Parte> PorDistancia = (a, b) => a.Prioridade.CompareTo(b.Prioridade);
        private int proxima;
        private long bytesResidentes;
        private static readonly bool PlataformaLeve = Application.isMobilePlatform ||
            CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;

        internal long BytesResidentesEstimados => bytesResidentes;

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
            internal GameObject Objeto;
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

        internal void Atualizar(Camera vista, Camera segunda, int pressao, bool memoria) =>
            Atualizar(vista, segunda, Time.unscaledTime, pressao, memoria);

        internal void Atualizar(Camera vista, Camera segunda, float agora, int pressao = 0, bool memoria = false)
        {
            if (partes.Count == 0 || vista == null || !vista.isActiveAndEnabled)
                return;
            Vector3 pos = vista.transform.position;
            bool dupla = segunda != null && segunda.isActiveAndEnabled;
            Vector3 pos2 = dupla ? segunda.transform.position : pos;
            long orcamento = CostaOrcamentoExterior.Limite(PlataformaLeve, pressao, memoria);
            bool excedeuOrcamento = bytesResidentes > orcamento;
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

                // Uma remoção por pesquisa. Não desaloque uma região inteira num único frame.
                pendentes.Clear();
                proxima = 0;
                int despejo = -1;
                float maisAntigo = float.PositiveInfinity;
                for (int i = 0; i < partes.Count; i++)
                {
                    Parte p = partes[i];
                    Vector3 centro = p.Pai.TransformPoint(p.Centro);
                    p.PertoDaCamera = PertoImediato(centro - pos,p.Raio) || dupla && PertoImediato(centro - pos2,p.Raio);
                    bool quer = Quer(p, centro, pos, olhar, vista.farClipPlane, dupla,
                        pos2, olhar2, dupla ? segunda.farClipPlane : 0f);
                    if (quer && (!excedeuOrcamento || p.PertoDaCamera))
                        p.UltimoUso = agora;
                    if (quer && p.Objeto == null)
                    {
                        p.Prioridade = (centro - pos).sqrMagnitude;
                        if (dupla) p.Prioridade = Mathf.Min(p.Prioridade, (centro - pos2).sqrMagnitude);
                        if (p.PertoDaCamera) p.Prioridade -= 1_000_000f;
                        if (p.PertoDaCamera || bytesResidentes + p.BytesEstimados <= orcamento)
                            pendentes.Add(p);
                    }
                    else if ((!quer || excedeuOrcamento) && !p.PertoDaCamera && p.Objeto != null &&
                        agora - p.UltimoUso >= Retencao && p.UltimoUso < maisAntigo)
                    {
                        despejo = i;
                        maisAntigo = p.UltimoUso;
                    }
                }
                if (despejo >= 0)
                    Soltar(partes[despejo]);
                pendentes.Sort(PorDistancia);
            }

            while (proxima < pendentes.Count)
            {
                Parte p = pendentes[proxima++];
                if (!p.PertoDaCamera && bytesResidentes + p.BytesEstimados > orcamento)
                    continue;
                Montar(p);
                bytesResidentes += p.BytesEstimados;
                break;
            }
        }

        private static bool PertoImediato(Vector3 delta, float raio) =>
            delta.x * delta.x + delta.z * delta.z <= (raio + 65f) * (raio + 65f);

        private static bool Quer(Parte p, Vector3 c, Vector3 pos, Vector3 futuro, float alcance,
            bool dupla, Vector3 pos2, Vector3 futuro2, float alcance2)
        {
            bool residente = p.Objeto != null;
            return Perto(c - pos, alcance) || Perto(c - futuro, alcance) ||
                dupla && (Perto(c - pos2, alcance2) || Perto(c - futuro2, alcance2));

            bool Perto(Vector3 delta, float distancia) => Folga(delta.x, delta.z, p.Raio, distancia, residente) >= 0f;
        }

        private static void Montar(Parte p)
        {
            using (CriarMarcador.Auto())
            {
                var mesh = new Mesh { name = "Detalhe externo da região" };
                if (p.IndiceLongo)
                    mesh.indexFormat = IndexFormat.UInt32;
                mesh.CombineMeshes(p.Fontes);
                mesh.UploadMeshData(true);
                p.Malha = mesh;
                GameObject obj = new("Detalhe externo da região");
                p.Objeto = obj;
                obj.transform.SetParent(p.Pai, false);
                obj.transform.localPosition = p.Centro;
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = p.Material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = p.RecebeSombras;
                renderer.reflectionProbeUsage = p.Reflexos;
                renderer.lightProbeUsage = p.Luz;
                if (p.Limiar > 0)
                {
                    var lod = obj.AddComponent<LODGroup>();
                    lod.fadeMode = LODFadeMode.CrossFade;
                    lod.SetLODs(new[] { new LOD(p.Limiar, new Renderer[] { renderer }) { fadeTransitionWidth = .16f } });
                    lod.RecalculateBounds();
                }
            }
        }

        private void Soltar(Parte p)
        {
            using (SoltarMarcador.Auto())
            {
                if (p.Objeto != null)
                {
                    p.Objeto.SetActive(false);
                    Object.Destroy(p.Objeto);
                    p.Objeto = null;
                }
                if (p.Malha != null)
                {
                    Object.Destroy(p.Malha);
                    bytesResidentes = Math.Max(0, bytesResidentes - p.BytesEstimados);
                    p.Malha = null;
                }
            }
        }

        internal void Liberar()
        {
            foreach (Parte p in partes)
                if (p.Objeto != null || p.Malha != null)
                    Soltar(p);
            partes.Clear();
            bytesResidentes = 0;
            pendentes.Clear();
            proxima = 0;
            revisarEm = 0;
            mediu = mediu2 = false;
        }
    }
}
