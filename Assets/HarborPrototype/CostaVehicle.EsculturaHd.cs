using System.Collections.Generic;
using UnityEngine;
using BuildPart = CostaLivre.CostaBuildTuning.Part;
using Escultura = CostaLivre.CostaEsculturaVeicularHd;
using Finish = CostaLivre.HarborBlockout.Finish;
using Tecido = CostaLivre.CostaEsculturaVeicularHd.Tecido;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        // Usa a paleta existente. Só pintura/couro leem mapas opcionais;
        // emitir o painel não cria ponto de luz nem variante de shader.
        internal Material LigaDaEsculturaHd(Color cor, Finish acabamento) => SolidMaterial(cor, acabamento);
    }

    internal sealed partial class CostaVehicle
    {
        private CostaMalhasVeiculoHd esculturaHd;
        private EstadoEscultura estadoEscultura;
        private bool podeEsculturaHd;

        private sealed class EstadoEscultura
        {
            internal readonly List<(Renderer Peca, bool Traseira, float Lateral)> Luzes = new();
            internal readonly List<(Renderer Peca, bool Oculta)> LentesOriginais = new();
            internal readonly List<(Renderer Peca, bool Oculta)> ArosOriginais = new();
            internal readonly List<Transform> Aros = new();
            internal Renderer Pintura, Mostrador, Couro, LedPonteiro;
            internal Material OriginalDaPintura, OriginalDaLente;
            internal Transform Ponteiro, Frente;
            internal long Configuracao = long.MinValue;
            internal float Fracao = -1f, CentroDoMostrador, DanoDaFrente = float.NaN;
            internal bool ArosTrocados;
        }

        internal void DefinirEsculturaHd(HarborBlockout art, bool ativo)
        {
            if (!podeEsculturaHd || Root == null) return;
            if(!ativo)
            {
                if(estadoEscultura==null)return;
                if(Wrecked)RestaurarPinturaDaAvaria();
                RetirarEsculturaHd();
                if(Wrecked)AplicarFuligemDaAvaria();
                return;
            }
            if (estadoEscultura != null) return;
            if (!Escultura.Obter(style.ToString(), out var m)) return;
            if(Wrecked)RestaurarPinturaDaAvaria();
            estadoEscultura=new();
            esculturaHd = Root.GetComponent<CostaMalhasVeiculoHd>() ?? Root.gameObject.AddComponent<CostaMalhasVeiculoHd>();
            try
            {
                MontarEsculturaHd(art, m);
                SincronizarEsculturaHd();
            }
            catch (System.Exception falha)
            {
                RetirarEsculturaHd();
                podeEsculturaHd = false;
                Debug.LogWarning($"Escultura veicular HD indisponível: {falha.Message}");
            }
            finally{if(Wrecked)AplicarFuligemDaAvaria();}
        }

        private void RetirarEsculturaHd()
        {
            var atual = estadoEscultura;
            if (atual == null) return;
            RestaurarOriginais(atual.LentesOriginais);
            RestaurarOriginais(atual.ArosOriginais);
            estadoEscultura = null;
            // As lentes escondidas não receberam os updates enquanto a
            // óptica HD estava visível. Repintar antes de voltar ao modelo.
            if (caminhoDasLentes.RetirarSubstitutas()) AtualizarFarois();
            if (esculturaHd == null) return;
            esculturaHd.Limpar(); // desliga antes de Destroy diferido do Unity.
            esculturaHd = null;
        }

        private static void RestaurarOriginais(List<(Renderer Peca,bool Oculta)> pecas)
        {
            foreach (var (peca,oculta) in pecas)
                if (peca != null) peca.forceRenderingOff = oculta;
            pecas.Clear();
        }

        private void MontarEsculturaHd(HarborBlockout art, Escultura.Modelo m)
        {
            using var escopo = art.EscopoDoCarroHd(true);
            var e = estadoEscultura;
            e.CentroDoMostrador = Escultura.CentroDoMostrador(m);
            Material escuro = art.LigaDaEsculturaHd(new(.045f,.057f,.067f), Finish.Standard);
            Color cor = new(m.Contraste.X,m.Contraste.Y,m.Contraste.Z);
            Color cromo = m.Layout switch {
                1 => new(.78f,.72f,.58f), 2 => new(.57f,.57f,.53f), 3 => new(.47f,.53f,.62f),
                4 => new(.43f,.42f,.49f), 5 => new(.68f,.73f,.81f), _ => new(.65f,.68f,.69f)
            };
            Material metal = art.LigaDaEsculturaHd(cromo, Finish.Metal);
            Material claro = art.LigaDaEsculturaHd(Color.Lerp(cromo,Color.white,.35f), Finish.Metal);
            Material couro = art.LigaDaEsculturaHd(new(.23f,.24f,.25f), Finish.Couro);
            Material emissor = e.OriginalDaLente = art.RunningLightMaterial(art.LigaDaEsculturaHd(new(.61f,.67f,.71f), Finish.Standard));

            e.Frente = esculturaHd.Grupo(shell, "HD · Carroceria " + m.Nome, Vector3.zero);
            Tecido facial=new(), fendas=new(), chapa=new();
            Escultura.Frente(m,facial,fendas,chapa);
            esculturaHd.Malha(e.Frente,"HD · difusor, tomadas e moldura da frente",facial,escuro);
            esculturaHd.Malha(e.Frente,"HD · grade esculpida e frisos",fendas,metal);
            e.Pintura = esculturaHd.Malha(e.Frente,"HD · vincos pintados do capô",chapa,
                art.LigaDaEsculturaHd(originalPaint,Finish.Paint));
            e.Pintura.probeAnchor = shell;
            e.OriginalDaPintura = e.Pintura.sharedMaterial;
            Transform caimento = esculturaHd.Grupo(shell,"HD · laterais e traseira",Vector3.zero);
            Tecido saia = new(), frisos = new();
            Escultura.SaiaETraseira(m,saia,frisos);
            esculturaHd.Malha(caimento,"HD · saia e difusor traseiro",saia,escuro);
            esculturaHd.Malha(caimento,"HD · frisos e canaletas",frisos,metal);

            if (portasDaOrla)
            {
                foreach (var (peca, _, _, _) in runningLights)
                {
                    e.LentesOriginais.Add((peca,peca.forceRenderingOff));
                    peca.forceRenderingOff = true;
                }
                for(int lado=-1;lado<=1;lado+=2)
                {
                    float frenteY=m.Layout==2?.624f:m.Layout==3?.553f:m.Layout==4?.502f:m.Layout==5?.572f:.584f;
                    float trasY=m.Layout switch {0=>.793f,1=>.779f,2=>.984f,3=>.739f,4=>.709f,_=>.759f};
                    PosicionarOptica(lado,false,new(lado*(m.LarguraFrente-.10f),frenteY,2.216f));
                    PosicionarOptica(lado,true,new(lado*.561f,trasY,-2.224f));
                }
                // Só desviar o trabalho depois de montar as quatro ópticas.
                caminhoDasLentes.AtivarSubstitutas();
            }

            for (int i=0; i<wheels.Length; i++)
            {
                var roda = wheels[i];
                int lado=roda.localPosition.x<0?-1:1;
                Transform aro=esculturaHd.Grupo(roda,"HD · roda "+m.Nome,Vector3.zero);
                Tecido liga=new(), polido=new(), leito=new();
                float raio = m.Layout == 2 ? .185f : m.Layout>=3?.242f:.206f;
                Escultura.Roda(m,lado,.127f,raio,liga,polido,leito);
                esculturaHd.Malha(aro,"HD · aro raiado e cubo",liga,metal);
                esculturaHd.Malha(aro,"HD · fixação e face usinada",polido,claro);
                esculturaHd.Malha(aro,"HD · tambor rebaixado",leito,escuro);
                e.Aros.Add(aro);
            }

            // Use o painel antigo para posição, limpador e volante, sem
            // desenhar os seus três prismas sobre a nova capela.
            for (int i=0; i<shell.childCount; i++)
            {
                var antigo=shell.GetChild(i);
                if (antigo.name is ("Painel" or "Instrumentos" or "Velocímetro") &&
                    antigo.TryGetComponent(out Renderer r))
                {
                    e.LentesOriginais.Add((r,r.forceRenderingOff));
                    r.forceRenderingOff=true;
                }
            }
            Vector3 p = PivoDoVolante;
            Transform console = esculturaHd.Grupo(shell, "HD · cabine "+m.Nome, new(0,p.y-.06f,p.z+.20f));
            Tecido painel=new(), comandos=new(), leds=new(), apoio=new();
            Escultura.Cabine(m,painel,comandos,leds,apoio);
            esculturaHd.Malha(console,"HD · painel moldado e túnel",painel,escuro);
            esculturaHd.Malha(console,"HD · molduras, aletas e comandos",comandos,metal);
            e.Mostrador = esculturaHd.Malha(console,"HD · instrumentos retroiluminados",leds,emissor);
            esculturaHd.Malha(console,"HD · descansa-braço em couro",apoio,couro);
            Tecido ponteiro=new();
            ponteiro.Caixa(new(0,0,-.003f),new(.011f,.025f,.012f),.003f);
            e.LedPonteiro = esculturaHd.Malha(console,"HD · indicador de velocidade",ponteiro,emissor);
            e.Ponteiro = e.LedPonteiro.transform;

            Tecido costura=new(), almofadas=new();
            foreach(int lado in new[] {-1,1})
            {
                Vector3 banco=CentroDoBanco(lado);
                var b=new System.Numerics.Vector3(banco.x,banco.y,banco.z);
                float alta = m.Layout==2?.031f:m.Layout>=3?.006f:.019f;
                foreach(int borda in new[] {-1,1})
                {
                    var entre=b+new System.Numerics.Vector3(.192f*borda,.06f+alta,.018f);
                    almofadas.Caixa(entre,new(.062f,.086f,.43f),.025f,borda*.035f);
                    almofadas.Caixa(entre+new System.Numerics.Vector3(0,.208f,-.231f),new(.060f,.43f,.059f),.023f);
                    for(int i=0;i<12;i++)
                        costura.Caixa(entre+new System.Numerics.Vector3(-.010f*borda,.043f,(i-5.5f)*.032f),
                            new(.0035f,.004f,.016f),.0008f);
                }
                almofadas.Caixa(b+new System.Numerics.Vector3(0,.431f+alta,-.21f),new(.24f,.119f,.117f),.033f);
            }
            Transform bancos = esculturaHd.Grupo(shell,"HD · bancos e pespontos",Vector3.zero);
            e.Couro=esculturaHd.Malha(bancos,"HD · apoios esculpidos em couro",almofadas,couro);
            esculturaHd.Malha(bancos,"HD · pespontos dos bancos",costura,art.LigaDaEsculturaHd(cor, Finish.Standard));

            void PosicionarOptica(int lado, bool traseira, Vector3 centro)
            {
                Transform conjunto = esculturaHd.Grupo(shell,traseira?"HD · lanterna 3D":"HD · farol 3D",centro);
                Tecido caixa=new(), refletor=new(), lente=new();
                Escultura.Optica(m,lado,traseira,caixa,refletor,lente);
                esculturaHd.Malha(conjunto,"HD · alojamento",caixa,escuro);
                esculturaHd.Malha(conjunto,"HD · refletor profundo",refletor,claro);
                var ilumina=esculturaHd.Malha(conjunto,"HD · lente segmentada",lente,emissor);
                e.Luzes.Add((ilumina,traseira,centro.x));
            }
        }

        private void SincronizarEsculturaHd()
        {
            var e = estadoEscultura;
            if (e == null || e.Configuracao == appliedBuild) return;
            e.Configuracao = appliedBuild;
            int nivel = CostaBuildTuning.Option(appliedBuild,BuildPart.Paint);
            int rgb = CostaBuildTuning.Option(appliedBuild,BuildPart.Color);
            Color tinta = rgb == 0 ? originalPaint : new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            if (nivel == 3) tinta = Color.Lerp(tinta,new(.71f,.62f,.88f),.24f);
            paintBlock.SetColor(BaseColor,tinta);
            if (nivel == 0) AplicarAcabamentoFabrica(paintBlock,rgb==0);
            else AplicarVernizDaOficina(paintBlock,nivel);
            e.Pintura.SetPropertyBlock(paintBlock);
            paintBlock.Clear();
            int bancos = CostaBuildTuning.Option(appliedBuild,BuildPart.Seats);
            paintBlock.SetColor(BaseColor,bancos switch {
                1=>new(.65f,.37f,.19f), 2=>new(.64f,.55f,.44f), 3=>new(.20f,.24f,.26f), _=>new(.23f,.24f,.25f)
            });
            e.Couro.SetPropertyBlock(paintBlock);
            paintBlock.Clear();
            bool fabrica = CostaBuildTuning.Option(appliedBuild,BuildPart.Wheels) == 0;
            if (fabrica != e.ArosTrocados)
            {
                e.ArosTrocados = fabrica;
                if (fabrica)
                {
                    foreach (var roda in rodasDaOficina ?? System.Array.Empty<RodaDaOficina>())
                    {
                        if (roda == null) continue;
                        foreach (var (peca,_) in roda.Originais) Ocultar(peca);
                        Ocultar(roda.DistanteOriginal);
                    }
                }
                else
                {
                    // O ApplyBuild acabou de ocultar os aros de fábrica para instalar
                    // os personalizados. Não restaure forceRenderingOff nessa transição.
                    e.ArosOriginais.Clear();
                }
            }
            foreach (var aro in e.Aros) aro.gameObject.SetActive(fabrica);
            AtualizarLuzPainel();
            AtualizarFarois();
            EsculturaPainel(Mathf.Clamp01(Speed / Mathf.Max(1f,TopSpeed)));

            void Ocultar(Renderer peca)
            {
                if (peca == null) return;
                e.ArosOriginais.Add((peca,peca.forceRenderingOff));
                peca.forceRenderingOff=true;
            }
        }

        private void EsculturaFarois(bool soTraseiras, Color farol)
        {
            var e=estadoEscultura;
            if (e == null) return;
            // A peça opcional não mascara a frente original em colisões graves.
            if (e.DanoDaFrente != frontDamage)
            {
                e.DanoDaFrente=frontDamage;
                e.Frente.localPosition = new(0, -.013f * frontDamage, -.053f * frontDamage);
            }
            foreach(var (lente,tras,lateral) in e.Luzes)
            {
                if (soTraseiras && !tras || lente==null) continue;
                lente.GetPropertyBlock(lampProperties);
                AplicarLuzNaLente(lampProperties,lateral,tras,farol);
                lampProperties.SetColor(BaseColor,tras ? new(.62f,.070f,.043f) :
                    Color.Lerp(new(.66f,.72f,.68f),farol,.40f));
                lente.SetPropertyBlock(lampProperties);
                lampProperties.Clear();
            }
        }

        private void EsculturaPainel(float fracao)
        {
            var e=estadoEscultura;
            if (e == null || e.Fracao == fracao) return;
            e.Fracao = fracao;
            e.Ponteiro.localPosition = new(e.CentroDoMostrador-.155f+.31f*fracao,-.012f,-.124f);
        }
    }
}
