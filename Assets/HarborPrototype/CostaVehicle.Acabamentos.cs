using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using BuildPart = CostaLivre.CostaBuildTuning.Part;
using Finish = CostaLivre.HarborBlockout.Finish;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private readonly Dictionary<(Material,bool), Material> vernizesVeiculares = new();
        private bool consultouVerniz;
        private Shader shaderVerniz;
        internal bool VernizVeicularDisponivel
        {
            get
            {
                if (!CostaPacoteHd.Plataforma) return false;
                if (GraphicsSettings.currentRenderPipeline != null &&
                    GraphicsSettings.currentRenderPipeline.GetType().Name.Contains("HDRenderPipeline"))
                    return false;
                if (!consultouVerniz)
                {
                    consultouVerniz = true;
                    shaderVerniz = Resources.Load<Shader>("Harbor/CostaVernizVeicular");
                }
                return shaderVerniz != null && shaderVerniz.isSupported;
            }
        }

        // Cache a cada troca de perfil/aparência, nunca por frame. A tinta
        // em si continua no MPB; o close não duplica prefab, draw nem sonda.
        internal Material VernizVeicular(Material original, bool lente)
        {
            if (original == null || !VernizVeicularDisponivel) return original;
            if (!vernizesVeiculares.TryGetValue((original,lente),out Material camada))
            {
                camada = new Material(shaderVerniz);
                camada.name = lente ? "Costa • lente e difusor" : "Costa • verniz perolado";
                camada.CopyPropertiesFromMaterial(original);
                camada.SetKeyword(new LocalKeyword(shaderVerniz,"_EMISSION"),lente);
                camada.SetFloat("_ClearCoatSmoothness",.94f);
                vernizesVeiculares.Add((original,lente),camada);
            }
            return camada;
        }

        private void LiberarVernizesVeiculares()
        {
            foreach (var material in vernizesVeiculares.Values) Object.Destroy(material);
            vernizesVeiculares.Clear();
        }
    }

    internal sealed partial class CostaVehicle
    {
        private List<(Renderer Peca,Material Original,bool ParaChoque)> tintasDePerto;
        private List<(Renderer Peca,Material Original)> lentesDePerto;
        private List<(MeshFilter Filtro,Mesh Original,Mesh Optica)> lapidacoes;
        private List<(Renderer Peca,Material Original,Material Capricho)> tecidosDePerto;
        private GameObject guarnicaoDosVidros;
        private bool acabamentoPerto, acabamentoEmHd;
        private long valorDoAcabamento = long.MinValue;
        private EstadoEscultura esculturaDoAcabamento;

        internal Color CorDaPrevia(long build)=>CorDaCarroceria(build,false);

        private Color CorDaCarroceria(long build, bool perolaAngular)
        {
            int rgb = CostaBuildTuning.Option(build,BuildPart.Color);
            Color baseRgb = rgb == 0 ? originalPaint : new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            if (CostaBuildTuning.Option(build,BuildPart.Paint) == 3 && !perolaAngular)
                return Color.Lerp(baseRgb,new(.71f,.62f,.88f),.24f);
            return baseRgb;
        }

        private bool PodeDetalharAcabamento => CostaPacoteHd.Plataforma && customizable;

        private void RegistrarVernizDaOficina(Renderer render, BuildPart parte)
        {
            if (!CostaPacoteHd.Plataforma || parte is not (BuildPart.Paint or BuildPart.Bumper)) return;
            (tintasDePerto ??= new()).Add((render,render.sharedMaterial,parte==BuildPart.Bumper));
        }

        private void CapturarLentesDePerto()
        {
            if (!PodeDetalharAcabamento) return;
            lentesDePerto = new(runningLights.Length);
            foreach (var (peca,_,_,_) in runningLights)
                lentesDePerto.Add((peca,peca.sharedMaterial));
        }

        private void PrepararFarolLapidado(MeshFilter filtro,Mesh original,Mesh optica)
        {
            if (filtro == null) return;
            (lapidacoes ??= new()).Add((filtro,original,optica));
        }

        private void RegistrarGuarnicao(HarborBlockout art, Transform vidro, Mesh geometria)
        {
            // Como irmão, não segue o recolhimento do pano pelo shader nem
            // some quando um para-brisa é quebrado. A mesma pose de fábrica.
            Transform peca = art.FinishedModel(vidro.parent,geometria,new(.058f,.069f,.076f),Finish.Rubber,true);
            peca.localPosition = vidro.localPosition;
            peca.localRotation = vidro.localRotation;
            peca.localScale = vidro.localScale;
            var r = peca.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            guarnicaoDosVidros = peca.gameObject;
            guarnicaoDosVidros.SetActive(false);
        }

        private void RegistrarAcabamentoCabine(HarborBlockout art, GameObject superficie, Color cor,
            Finish acabamento, bool detalhe = false)
        {
            if (!CostaPacoteHd.Plataforma || !superficie.TryGetComponent(out Renderer r)) return;
            Material melhor = art.LigaDaEsculturaHd(detalhe ? Color.Lerp(cor,new(.13f,.19f,.22f),.49f) : cor,acabamento);
            (tecidosDePerto ??= new()).Add((r,r.sharedMaterial,melhor));
            if (acabamentoPerto) r.sharedMaterial = melhor;
        }

        private (Color,Finish) AssentoDeFabrica(Color original) => style switch
        {
            Style.Executive or Style.Vila => (new(.49f,.29f,.20f),Finish.Couro),
            Style.Corvo or Style.Furia or Style.Falcao or Style.Lince or Style.Vento or Style.Track or Style.Super or
                Style.Voluta or Style.Vertice or Style.Arraia or Style.Conversivel or Style.Muscle => (new(.115f,.148f,.177f),Finish.Couro),
            Style.Serra or Style.Duna or Style.Picape => (new(.23f,.28f,.26f),Finish.Jeans),
            Style.Samba => (new(.39f,.34f,.27f),Finish.Tecido),
            _ => (original,Finish.Tecido)
        };

        internal void DefinirAcabamentoDePerto(HarborBlockout art,bool ativo)
        {
            if (!PodeDetalharAcabamento || Root == null) return;
            bool hd = ativo && art.PacoteHdAtivo;
            if (acabamentoPerto == ativo && acabamentoEmHd == hd &&
                valorDoAcabamento == appliedBuild && esculturaDoAcabamento == estadoEscultura) return;
            if (!acabamentoPerto && !ativo)
            {
                if (valorDoAcabamento != appliedBuild && tintasDePerto != null)
                {
                    foreach (var (peca, original, _) in tintasDePerto)
                        if (peca != null && original != null && peca.sharedMaterial != original)
                            peca.sharedMaterial = original;
                }
                valorDoAcabamento = appliedBuild;
                esculturaDoAcabamento = estadoEscultura;
                return;
            }
            if(Wrecked)RestaurarPinturaDaAvaria();
            acabamentoPerto=ativo;
            acabamentoEmHd=hd;
            valorDoAcabamento = appliedBuild;
            esculturaDoAcabamento = estadoEscultura;
            bool optica = ativo && art.VernizVeicularDisponivel;
            bool perola = optica && CostaBuildTuning.Option(appliedBuild,BuildPart.Paint)==3;
            Color cor = CorDaCarroceria(appliedBuild,perola);
            int paraChoques = CostaBuildTuning.Option(appliedBuild,BuildPart.Bumper);
            if (tintasDePerto != null)
                foreach (var (peca,original,paraChoque) in tintasDePerto)
                {
                    bool ativoNestaPeca = !paraChoque || paraChoques == 0;
                    AplicarVerniz(peca,original,cor,perola && ativoNestaPeca,ativoNestaPeca);
                }

            if (guarnicaoDosVidros != null) guarnicaoDosVidros.SetActive(ativo);
            if (lapidacoes != null)
                foreach (var (filtro,original,novo) in lapidacoes)
                    if (filtro != null) filtro.sharedMesh = ativo ? novo : original;
            if (lentesDePerto != null)
                foreach (var (peca,original) in lentesDePerto)
                    if (peca != null) peca.sharedMaterial = optica ? art.VernizVeicular(original,true) : original;
            if (tecidosDePerto != null)
                foreach (var (peca,original,melhor) in tecidosDePerto)
                    if (peca != null) peca.sharedMaterial = ativo ? melhor : original;
            if (estadoEscultura is EstadoEscultura hdAtual)
            {
                AplicarVerniz(hdAtual.Pintura,hdAtual.OriginalDaPintura,cor,perola,true);
                foreach (var (peca,_,_) in hdAtual.Luzes)
                    if (peca != null)
                        peca.sharedMaterial = optica ? art.VernizVeicular(hdAtual.OriginalDaLente,true) : hdAtual.OriginalDaLente;
            }
            if(Wrecked)AplicarFuligemDaAvaria();
            void AplicarVerniz(Renderer peca,Material original,Color rgb,bool perolaAtiva,bool repintar)
            {
                if (peca == null || original == null) return;
                peca.sharedMaterial = perolaAtiva ? art.VernizVeicular(original,false) : original;
                if (!repintar) return; // bumper de grafite permanece grafite
                peca.GetPropertyBlock(paintBlock);
                paintBlock.SetColor(BaseColor,rgb);
                peca.SetPropertyBlock(paintBlock);
                paintBlock.Clear();
            }
        }
    }

    internal static class CostaNivelDeAcabamento
    {
        internal static bool Ativo(int preset, int pressao, bool memoria, bool lancadorLeve) =>
            !lancadorLeve && !memoria && preset >= 2 && pressao < 2;
    }
}
