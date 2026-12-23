using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Os postes são derrubáveis: não podem entrar na malha soldada da cidade.
    // Em pé têm pivô fixo; a rede elétrica avisa ao cair, reaparecer ou sair.
    internal sealed class CostaLotesDePostes
    {
        // O Unity testa a caixa do lote inteiro. Não unir rodovia e cidade em
        // uma única caixa. O limite também acomoda as duas matrizes por instância.
        private const int Lado = 96, Minimo = 3, Maximo = 128;
        private readonly struct Passe : IEquatable<Passe>
        {
            private readonly (int, uint, bool, int, int, int, int, int) valores;
            private Passe((int, uint, bool, int, int, int, int, int) valores) => this.valores = valores;

            internal static Passe De(MeshRenderer r) => new((r.gameObject.layer, r.renderingLayerMask, r.receiveShadows,
                (int)r.shadowCastingMode, (int)r.lightProbeUsage, (int)r.reflectionProbeUsage,
                (int)r.motionVectorGenerationMode, r.rendererPriority));
            public bool Equals(Passe outro) => valores.Equals(outro.valores);
            public override bool Equals(object outro) => outro is Passe passe && Equals(passe);
            public override int GetHashCode() => valores.GetHashCode();
        }

        private readonly Dictionary<(int X, int Z, Mesh, Material, Passe), Lote> montagem = new();
        private readonly Dictionary<int, List<Lote>> porPoste = new();
        private readonly List<Lote> lotes = new();
        private readonly List<MeshRenderer> pecas = new(3);
        private readonly List<Material> materiais = new(1);
        private bool selado, ativo;

        internal bool Suportado { get; } = SystemInfo.supportsInstancing &&
            SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

        // Submissões, não draw calls da GPU: passes, sombras e descarte por
        // câmera são contabilizados depois, pelo pipeline.
        internal int Instancias { get; private set; }
        internal int Envios { get; private set; }

        internal void Registrar(CostaKnockdownProp poste, int id)
        {
            if (!Suportado || selado || poste == null) return;
            Vector3 ponto = poste.transform.position;
            int x = Mathf.FloorToInt(ponto.x / Lado), z = Mathf.FloorToInt(ponto.z / Lado);
            poste.GetComponentsInChildren(false, pecas);
            foreach (var r in pecas)
            {
                r.GetSharedMaterials(materiais);
                if (materiais.Count != 1 || !r.TryGetComponent<MeshFilter>(out var filtro)) continue;
                var malha = filtro.sharedMesh;
                var tinta = materiais[0];
                // Apenas o Lit já empacotado com variantes de instancing em
                // HarborSurface e StreetLamp. Nunca reescrever shader ou criar
                // cópias: cada fileira continua recebendo sua emissão noturna.
                if (malha == null || malha.subMeshCount != 1 || tinta == null ||
                    tinta.shader == null || !tinta.shader.isSupported ||
                    (tinta.shader.name != "Universal Render Pipeline/Lit" && tinta.shader.name != "HDRP/Lit") ||
                    tinta.renderQueue > (int)RenderQueue.GeometryLast ||
                    r.forceRenderingOff || r.HasPropertyBlock() || r.isPartOfStaticBatch ||
                    r.lightmapIndex >= 0 || r.probeAnchor != null ||
                    r.lightProbeUsage is not (LightProbeUsage.Off or LightProbeUsage.BlendProbes)) continue;

                var passe = Passe.De(r);
                var chave = (x, z, malha, tinta, passe);
                if (!montagem.TryGetValue(chave, out var lote) || lote.Cheio)
                {
                    lote = new Lote(malha, tinta, r, passe);
                    lotes.Add(lote);
                    montagem[chave] = lote;
                }
                lote.Adicionar(poste, id, filtro, r);
            }
            pecas.Clear();
            materiais.Clear();
        }

        internal void Finalizar()
        {
            if (selado) return;
            selado = true;
            montagem.Clear();
            for (int i = lotes.Count - 1; i >= 0; --i)
            {
                Lote lote = lotes[i];
                if (!lote.Preparar()) lotes.RemoveAt(i);
                else lote.Indexar(porPoste);
            }
        }

        internal void Invalidar(int id)
        {
            if (!porPoste.TryGetValue(id, out var afetados)) return;
            foreach (var lote in afetados) lote.Invalidar();
        }

        internal void Desenhar(bool mundoAtivo)
        {
            if (!mundoAtivo) { Suspender(); return; }
            if (!selado || lotes.Count == 0) return;
            ativo = true;
            Instancias = Envios = 0;
            foreach (var lote in lotes)
            {
                int n = lote.Enviar();
                if (n == 0) continue;
                Instancias += n;
                ++Envios;
            }
        }

        internal void Suspender()
        {
            if (!ativo) return;
            foreach (var lote in lotes) lote.Devolver();
            Instancias = Envios = 0;
            ativo = false;
        }

        internal void Liberar()
        {
            Suspender();
            selado = true;
            montagem.Clear();
            porPoste.Clear();
            lotes.Clear();
        }

        private sealed class Lote
        {
            private readonly Mesh malha;
            private readonly RenderParams parametros;
            private readonly Passe passe;
            private readonly List<(CostaKnockdownProp Poste, int Id, MeshFilter Filtro, MeshRenderer Original)> fontes = new();
            private MeshRenderer[] substituidos;
            private Matrix4x4[] poses;
            private int quantidade;
            private bool revisar = true, enviado, recusado;

            internal bool Cheio => fontes.Count >= Maximo;

            internal Lote(Mesh malha, Material tinta, MeshRenderer r, Passe passe)
            {
                this.malha = malha;
                this.passe = passe;
                parametros = new RenderParams(tinta)
                {
                    camera = null, // Todas: inclui segunda tela, espelhos e fotografias.
                    layer = r.gameObject.layer,
                    renderingLayerMask = r.renderingLayerMask,
                    receiveShadows = r.receiveShadows,
                    shadowCastingMode = r.shadowCastingMode,
                    lightProbeUsage = r.lightProbeUsage,
                    reflectionProbeUsage = r.reflectionProbeUsage,
                    motionVectorMode = r.motionVectorGenerationMode,
                    rendererPriority = r.rendererPriority
                };
            }

            internal void Adicionar(CostaKnockdownProp poste, int id, MeshFilter filtro, MeshRenderer r) =>
                fontes.Add((poste, id, filtro, r));

            internal void Indexar(Dictionary<int, List<Lote>> indice)
            {
                foreach (var fonte in fontes)
                {
                    if (!indice.TryGetValue(fonte.Id, out var afetados))
                        indice.Add(fonte.Id, afetados = new List<Lote>(3));
                    // Finalizar visita um lote inteiro antes do próximo.
                    if (afetados.Count == 0 || afetados[afetados.Count - 1] != this)
                        afetados.Add(this);
                }
            }

            internal bool Preparar()
            {
                if (fontes.Count < Minimo) return false;
                poses = new Matrix4x4[fontes.Count];
                substituidos = new MeshRenderer[fontes.Count];
                try
                {
                    parametros.material.enableInstancing = true;
                }
                catch (Exception erro) when (FalhaDeInstancia(erro))
                {
                    Debug.LogWarning($"Material dos postes em modo individual: {erro.Message}");
                    return false;
                }
                if (!parametros.material.enableInstancing) return false;
                Reunir(); // Preparar as matrizes antes do primeiro quadro jogável.
                return true;
            }

            internal void Invalidar() => revisar = true;

            private void Reunir()
            {
                Devolver();
                revisar = false;
                foreach (var fonte in fontes)
                {
                    var r = fonte.Original;
                    if (fonte.Poste == null || fonte.Poste.IsKnocked || r == null || !r.enabled ||
                        !r.gameObject.activeInHierarchy || r.forceRenderingOff || r.HasPropertyBlock() ||
                        fonte.Filtro == null || fonte.Filtro.sharedMesh != malha ||
                        r.sharedMaterial != parametros.material || !Passe.De(r).Equals(passe)) continue;
                    Matrix4x4 pose = r.localToWorldMatrix;
                    if (!(pose.determinant > 0)) continue;
                    substituidos[quantidade] = r;
                    poses[quantidade++] = pose;
                }
            }

            private static bool FalhaDeInstancia(Exception erro) =>
                erro is InvalidOperationException or ArgumentException or NotSupportedException or UnityException;

            internal int Enviar()
            {
                if (recusado) return 0;
                if (revisar) Reunir();
                if (quantidade < Minimo) return 0;
                try
                {
                    Graphics.RenderMeshInstanced(parametros, malha, 0, poses, quantidade);
                }
                catch (Exception erro) when (FalhaDeInstancia(erro))
                {
                    // O driver ainda pode recusar o lote. Não insistir a cada
                    // quadro nem desativar outros lotes já enviados neste quadro.
                    Devolver();
                    recusado = true;
                    Debug.LogWarning($"Postes em modo individual: {erro.Message}");
                    return 0;
                }
                if (!enviado)
                {
                    for (int i = 0; i < quantidade; ++i) substituidos[i].forceRenderingOff = true;
                    enviado = true;
                }
                return quantidade;
            }

            internal void Devolver()
            {
                if (enviado)
                    for (int i = 0; i < quantidade; ++i)
                        if (substituidos[i] != null) substituidos[i].forceRenderingOff = false;
                quantidade = 0;
                enviado = false;
                revisar = true;
            }
        }
    }
}
