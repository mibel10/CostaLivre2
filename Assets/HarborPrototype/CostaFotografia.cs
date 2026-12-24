using System;
using System.Threading.Tasks;

namespace CostaLivre
{
    // Política sem dependência de Unity para validar as transições no teste local.
    internal static class CostaFotografia
    {
        internal enum Borda { Rapida, Morfologica, Temporal }
        internal enum Foco { Desligado, Fundo, Bokeh }
        internal enum Grade { Nenhuma, Tercos, Aurea, Vertical }

        // Estilos só da foto. Aproveitam a curva de cor já presente na
        // apresentação do mundo, sem outra textura ou passe de pós-processo.
        internal enum Estilo { Natural, Dourado, Frio, Monocromatico }
        internal static Estilo ProximoEstilo(Estilo atual)=>((int)atual) switch
        {0=>Estilo.Dourado,1=>Estilo.Frio,2=>Estilo.Monocromatico,_=>Estilo.Natural};

        internal static (float Contraste,float Saturacao,float Temperatura,float Matiz)
            CorDoEstilo(Estilo estilo,float contraste,float saturacao,float temperatura,float matiz)
        {
            if(estilo==Estilo.Natural||(uint)estilo>3u)return (contraste,saturacao,temperatura,matiz);
            float C(float v)=>Math.Clamp(float.IsFinite(v)?v:0f,-100f,100f);
            return estilo switch
            {
                Estilo.Dourado=>(C(contraste+6f),C(saturacao+7f),C(temperatura+16f),C(matiz+2f)),
                Estilo.Frio=>(C(contraste+5f),C(saturacao-6f),C(temperatura-18f),C(matiz-3f)),
                _=>(C(contraste+12f),-100f,C(temperatura),C(matiz))
            };
        }
        internal static string NomeDoEstilo(Estilo estilo,bool pt)=>estilo switch
        {
            Estilo.Dourado=>pt?"Dourado":"Golden",
            Estilo.Frio=>pt?"Frio":"Cool",
            Estilo.Monocromatico=>pt?"P&B":"B&W",
            _=>pt?"Natural":"Natural"
        };

        internal enum TemaDoTempo { Dia=0, Dourado=1,Noite=2,Chuva=3 }
        internal static int TemaDaCaptura(float hora,float chuva)
        {
            if(!float.IsFinite(hora)||!float.IsFinite(chuva)||hora<0f||hora>=24f||chuva<0f||chuva>1f)return -1;
            if(chuva>=.48f)return (int)TemaDoTempo.Chuva;
            if(hora>=5f&&hora<7.5f||hora>=16.5f&&hora<19f)return (int)TemaDoTempo.Dourado;
            if(hora<5f||hora>=19f)return (int)TemaDoTempo.Noite;
            return (int)TemaDoTempo.Dia;
        }
        internal static int RegistrarTema(int mascara,int tema)=>(mascara&15)|((uint)tema<4u?1<<tema:0);
        internal static int TemasVisitados(int mascara)
        {
            int total=0;for(int i=0;i<4;i++)total+=(mascara>>i)&1;return total;
        }
        internal static string NomeDoTema(int tema,bool pt)=>tema switch{
            (int)TemaDoTempo.Dia=>pt?"Dia":"Daylight",
            (int)TemaDoTempo.Dourado=>pt?"Hora dourada":"Golden hour",
            (int)TemaDoTempo.Noite=>pt?"Noite":"Night",
            (int)TemaDoTempo.Chuva=>pt?"Chuva":"Rain",
            _=>""
        };

        internal const int TotalPostais = 8;
        internal const int MascaraPostais = (1 << TotalPostais) - 1;

        internal enum RotaPostal { Bloqueada, Local, Travessia }
        internal enum BloqueioPostal { Nenhum, ColetadoOuInvalido, Contexto, Marcador, Objetivo, MapaIndisponivel, DestinoInvalido }
        internal static BloqueioPostal MotivoGpsPostal(int id,int mascara,bool contexto,bool temMarcador,bool temObjetivo) =>
            (uint)id >= TotalPostais || (NormalizarPostais(mascara)&(1<<id))!=0 ? BloqueioPostal.ColetadoOuInvalido :
            !contexto ? BloqueioPostal.Contexto : temMarcador ? BloqueioPostal.Marcador :
            temObjetivo ? BloqueioPostal.Objetivo : BloqueioPostal.Nenhum;

        internal static string MensagemGpsPostal(BloqueioPostal motivo,bool pt) => motivo switch
        {
            BloqueioPostal.ColetadoOuInvalido => pt ? "Postal já coletado ou indisponível." : "Postcard collected or unavailable.",
            BloqueioPostal.Contexto => pt ? "Use o GPS no Modo Livre solo, sem perseguição." : "Use GPS in solo Free Roam, without pursuit.",
            BloqueioPostal.Marcador => pt ? "Limpe seu marcador atual antes." : "Clear your current marker first.",
            BloqueioPostal.Objetivo => pt ? "Seu objetivo atual continua no mapa." : "Your current objective remains on the map.",
            BloqueioPostal.MapaIndisponivel => pt ? "Mapa indisponível neste momento." : "Map unavailable right now.",
            BloqueioPostal.DestinoInvalido => pt ? "Local do postal indisponível. Nenhuma rota alterada." : "Postcard location unavailable. No route changed.",
            _ => ""
        };

        internal static RotaPostal PrepararRotaPostal(int id, int mascara, bool contexto,
            bool temMarcador, bool temObjetivo, bool mesmaMargem) =>
            MotivoGpsPostal(id,mascara,contexto,temMarcador,temObjetivo)!=BloqueioPostal.Nenhum ? RotaPostal.Bloqueada :
            mesmaMargem ? RotaPostal.Local : RotaPostal.Travessia;

        internal readonly struct CandidatoPostal
        {
            internal readonly float Distancia2;
            internal readonly bool MesmaMargem, Valido;
            internal CandidatoPostal(float distancia2,bool mesmaMargem,bool valido)
            { Distancia2=distancia2;MesmaMargem=mesmaMargem;Valido=valido; }
        }

        // Privilegia um local ainda não coletado na margem atual. Uma
        // travessia só é sugerida quando os postais restantes estão do outro lado.
        internal static int ProximoPostal(int mascara,ReadOnlySpan<CandidatoPostal> candidatos)
        {
            mascara=NormalizarPostais(mascara);
            int melhor=-1;
            float distancia=float.PositiveInfinity;
            bool local=false;
            for(int i=0;i<Math.Min(TotalPostais,candidatos.Length);i++)
            {
                var p=candidatos[i];
                if((mascara&(1<<i))!=0||!p.Valido||!float.IsFinite(p.Distancia2)||p.Distancia2<0f)continue;
                if(melhor>=0&&(local&&!p.MesmaMargem||local==p.MesmaMargem&&p.Distancia2>=distancia))continue;
                melhor=i;distancia=p.Distancia2;local=p.MesmaMargem;
            }
            return melhor;
        }

        // Sugestão visual, nunca autorização para colecionar. O clique da
        // câmera continua validando visibilidade e conta no próprio quadro.
        internal static bool ContaDosPostaisValida(string chave) => string.Equals(chave,"solo",StringComparison.Ordinal);

        internal struct DicaDeEnquadramentoPostal
        {
            private bool ativa;
            private float amostra;
            private int id;
            internal bool Amostrar(float agora,bool pode)
            {
                if(!pode||!float.IsFinite(agora)){this=default;return false;}
                if(ativa&&agora>=amostra&&agora-amostra<.25f)return false;
                amostra=agora;ativa=true;id=-1;
                return true;
            }
            internal void Registrar(int postal) => id=(uint)postal<TotalPostais?postal:-1;
            internal int Ler(float agora,int mascara,bool pode) =>
                ativa&&pode&&float.IsFinite(agora)&&agora>=amostra&&agora-amostra<=.40f&&
                (uint)id<TotalPostais&&(NormalizarPostais(mascara)&(1<<id))==0?id:-1;
        }

        internal static bool CartaoVisivel(float x, float y, float z, float distancia2,
            float minimo, float maximo, bool obstruido) =>
            !obstruido && float.IsFinite(x) && float.IsFinite(y) && float.IsFinite(z) &&
            z > 0f && x >= .12f && x <= .88f && y >= .12f && y <= .88f &&
            DistanciaPostalValida(distancia2,minimo,maximo);

        internal static bool DistanciaPostalValida(float distancia2,float minimo,float maximo) =>
            float.IsFinite(distancia2) && distancia2>=minimo*minimo && distancia2<=maximo*maximo;

        // Negativo nunca foi um álbum válido. Máscara -1 de dado corrompido
        // não pode fabricar a coleção inteira nem impedir novos postais.
        internal static int NormalizarPostais(int mascara) => mascara < 0 ? 0 : mascara & MascaraPostais;

        internal static int RegistrarPostal(int mascara, int id) =>
            id >= 0 && id < TotalPostais ? NormalizarPostais(mascara) | (1 << id) : NormalizarPostais(mascara);

        internal static int ContarPostais(int mascara)
        {
            int total = 0;
            mascara = NormalizarPostais(mascara);
            for (int i = 0; i < TotalPostais; i++) total += (mascara >> i) & 1;
            return total;
        }

        internal static float EscalarSeguro(float valor, float minimo, float maximo, float padrao = 0f) =>
            float.IsFinite(valor) ? Math.Clamp(valor, minimo, maximo) : padrao;

        internal static bool MesmoContextoDeImagem(object conta, int slot, object ponto,
            object contaAtual, int slotAtual, object pontoAtual, bool trocando) =>
            !trocando && conta != null && ponto != null && slot == slotAtual &&
            ReferenceEquals(conta, contaAtual) && ReferenceEquals(ponto, pontoAtual);

        internal static bool AreaDeCapturaValida(int largura, int altura) =>
            largura > 0 && altura > 0 && (long)largura * altura <= 9_000_000L;

        internal struct Temporizador
        {
            private double fim,ultimo;
            internal bool Ativo {get;private set;}
            internal void Cancelar()=>this=default;
            internal bool Iniciar(double agora,bool permitido)
            {
                if(Ativo||!permitido||!double.IsFinite(agora)||agora<0||agora>1e12)return false;
                Ativo=true;ultimo=agora;fim=agora+3d;return true;
            }
            internal bool Avancar(double agora,bool permitido)
            {
                if(!Ativo)return false;
                // Uma pausa/relógio regressivo não pode tirar a foto depois.
                if(!permitido||!double.IsFinite(agora)||agora<ultimo||agora-ultimo>1d)
                {Cancelar();return false;}
                ultimo=agora;
                if(agora<fim)return false;
                Cancelar();return true;
            }
            internal int Restante(double agora)=>
                Ativo&&double.IsFinite(agora)&&agora>=ultimo?(int)Math.Clamp(Math.Ceiling(fim-agora),1d,3d):0;
        }

        internal sealed class CapturaPendente
        {
            private bool quadro;
            private Task<bool> gravacao;
            internal bool Ocupada => quadro || gravacao != null;
            internal bool Iniciar()
            {
                if (Ocupada) return false;
                quadro = true;
                return true;
            }

            internal void EntregarQuadro(Task<bool> tarefa)
            {
                if (!quadro) return;
                quadro = false;
                gravacao = tarefa;
            }

            internal bool CancelarAntesDoQuadro()
            {
                if (!quadro) return false;
                quadro = false;
                return true;
            }

            internal bool Concluir(out bool salvo)
            {
                salvo = false;
                if (gravacao?.IsCompleted != true) return false;
                var tarefa = gravacao;
                gravacao = null;
                salvo = tarefa.Status == TaskStatus.RanToCompletion && tarefa.Result;
                if (!salvo) _ = tarefa.Exception;
                return true;
            }

            internal void Abandonar()
            {
                quadro = false;
                var tarefa = gravacao;
                gravacao = null;
                if (tarefa != null)
                    _ = tarefa.ContinueWith(t => { _ = t.Exception; },
                        System.Threading.CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted,
                        TaskScheduler.Default);
            }
        }

        internal static int PaginaDoAlbum(int achados, int porPagina)
        {
            if (achados <= 0 || porPagina <= 0) return 0;
            return (achados - 1) / porPagina + 1;
        }

        internal static int MascaraDoAlbum(int mascara, object conta, int slot, object atual, int slotAtual) =>
            conta != null && ReferenceEquals(conta, atual) && slot == slotAtual ? NormalizarPostais(mascara) : 0;

        internal static Grade ProximaGrade(Grade grade) => grade switch
        {
            Grade.Nenhuma => Grade.Tercos, Grade.Tercos => Grade.Aurea,
            Grade.Aurea=>Grade.Vertical, _=>Grade.Nenhuma
        };

        // Área de enquadramento 9:16 dentro da imagem. Guia local: o PNG
        // conserva a resolução e nunca inclui a máscara do modo foto.
        internal static (float X,float Y,float W,float H) GuiaVertical(float largura,float altura)
        {
            if(!float.IsFinite(largura)||!float.IsFinite(altura)||largura<=0||altura<=0||
                largura>65536f||altura>65536f)return default;
            float w=Math.Min(largura,altura*(9f/16f));
            float h=Math.Min(altura,largura*(16f/9f));
            return ((largura-w)*.5f,(altura-h)*.5f,w,h);
        }

        internal static float PosicaoDaGrade(Grade grade, float lado, int linha)
        {
            if (linha is < 1 or > 2 || !float.IsFinite(lado) || lado <= 0f) return 0f;
            if (grade == Grade.Aurea) return lado * (linha == 1 ? .38196601125f : .61803398875f);
            return grade == Grade.Tercos ? lado * linha / 3f : 0f;
        }


        internal static Foco FocoDoPlano(bool plano, bool movel, bool console, bool moderno,
            bool limitado, int perfil, int pressao)
        {
            if (!plano || limitado || perfil < 2 || pressao >= (movel ? 1 : 3) ||
                (movel || console) && perfil < 3)
                return Foco.Desligado;
            return !moderno || movel || console || pressao > 0 ? Foco.Fundo : Foco.Bokeh;
        }

        internal static bool CurvaFilmica(bool escritorioModerno, int perfil, bool extremo, bool hdrDaTela) =>
            escritorioModerno && perfil >= 3 && !extremo && !hdrDaTela;

        internal static float LimiarDoHalo(float padrao, float noite)
        {
            float tempo = float.IsFinite(noite) ? Math.Clamp(noite, 0f, 1f) : 0f;
            return Math.Max(float.IsFinite(padrao) ? padrao : 1f, 1.48f - .22f * tempo);
        }

        // Usa só Bloom/Vignette do volume já instalado. Sem LUT, câmera ou blit novo.
        internal static bool LenteDeCenaDisponivel(bool escritorio, bool limitado, bool claroes,
            bool dividido, int perfil, int pressao, int contexto) =>
            escritorio && !limitado && !claroes && !dividido && perfil >= 3 &&
            pressao == 0 && (contexto == 0 || contexto == 1);

        internal static float PesoDaLente(float atual, bool disponivel, bool cena, float delta)
        {
            if (!disponivel || !float.IsFinite(delta) || delta < 0f || delta > .14f)
                return 0f;
            atual = float.IsFinite(atual) ? Math.Clamp(atual, 0f, 1f) : 0f;
            return Math.Clamp(atual + delta * (cena ? 4f : -3f), 0f, 1f);
        }

        internal static (float Halo, float Vinheta, float Borda) Lente(float halo, float vinheta, float peso)
        {
            peso = float.IsFinite(peso) ? Math.Clamp(peso, 0f, 1f) : 0f;
            // Zero do preset/acessibilidade é absoluto, não reativa nada.
            if (halo > 0f) halo *= 1f + .26f * peso;
            if (vinheta > 0f) vinheta += .025f * peso;
            return (halo, vinheta, .51f + .12f * peso);
        }

        internal static Borda Antisserrilhado(bool escritorioModerno, bool pleno, bool telaDividida,
            bool dataCameraCompativel, int perfil, int pressao, int escala)
        {
            if (!escritorioModerno || perfil < 2 || pressao >= 3 || telaDividida || !dataCameraCompativel)
                return Borda.Rapida;
            return pleno && perfil >= 3 && pressao <= 1 && escala == 100
                ? Borda.Temporal : Borda.Morfologica;
        }

        // O RCAS já faz parte do FSR 1. Quanto mais baixa a entrada, menor o
        // contraste a recuperar com segurança, sem anéis fortes em contornos.
        internal static float NitidezFsr(int escala, bool leve)
        {
            float t = Math.Clamp((escala - 45f) / 45f, 0f, 1f);
            return (leve ? .10f : .15f) + t * (leve ? .09f : .17f);
        }

        internal static bool Corte(bool observado, float saltoQuadrado, float alinhamento, float deltaFov,
            int quadro, int anterior, float delta)
        {
            return !observado || quadro > anterior + 1 || quadro < anterior ||
                !float.IsFinite(saltoQuadrado) || saltoQuadrado > 49f ||
                !float.IsFinite(alinhamento) || alinhamento < .9659f ||
                !float.IsFinite(deltaFov) || Math.Abs(deltaFov) > 6f ||
                !float.IsFinite(delta) || delta > .14f || delta < 0f;
        }

        private static float LimitarEv(float ev) => float.IsFinite(ev) ? Math.Clamp(ev, -.24f, .26f) : 0f;

        internal static float Exposicao(float atual, float alvo, float delta, bool cena)
        {
            // Limitar também a origem: o primeiro quadro pode herdar o valor
            // do volume anterior sem ainda ter delta para corrigi-lo.
            atual = LimitarEv(atual);
            alvo = LimitarEv(alvo);
            delta = float.IsFinite(delta) ? Math.Clamp(delta, 0f, .10f) : 0f;
            // Durante o plano físico não carregar a compensação da sala anterior.
            float taxa = cena ? 8f : alvo < atual ? 7.5f : 1.30f;
            return atual + (alvo - atual) * (1f - MathF.Exp(-taxa * delta));
        }

        internal static float DesfoqueObjetos(int percent, int fps, bool ultraleve)
        {
            if (ultraleve || fps < 1) return 0f;
            // A exposição simulada nunca ultrapassa uma fração do quadro.
            return Math.Clamp(percent, 0, 100) * (fps <= 33 ? .0036f : .0048f);
        }

        internal static float AdaptacaoOcularSuave(float atualEv, bool interiorOuTunel, float delta)
        {
            float atual = float.IsFinite(atualEv) ? Math.Clamp(atualEv, -.6f, .8f) : 0f;
            float alvo = interiorOuTunel ? .32f : 0f;
            if (!float.IsFinite(delta) || delta <= 0f) return atual;
            float taxa = interiorOuTunel ? 2.2f : 5.5f;
            return atual + (alvo - atual) * (1f - MathF.Exp(-taxa * Math.Min(delta, .20f)));
        }
    }
}
