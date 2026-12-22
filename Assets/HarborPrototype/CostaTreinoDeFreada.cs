using System;

namespace CostaLivre
{
    internal struct CostaTreinoDeFreada
    {
        internal enum Etapa { Inativa, Aproximacao, Freando }
        internal enum Resposta { Nada, Freou, Completo, FreouCedo, FreouTarde, Fora, Soltou, Impacto, Lento, Rapido }
        internal const float XInicial = 10.4f, IniciarFreio = 14.3f, FimDaFaixa = 17.9f, LimiteX = 22f;
        internal const float Minimo = 3.6f, Maximo = 5.4f; // ~13–19 km/h
        internal Etapa Atual { get; private set; }
        internal float Velocidade { get; private set; }
        internal float Distancia { get; private set; }
        private float inicioDoFreio, baixoDesde, inicioDaProva;

        // Selo de treino da sessão: os dois exercícios com a MESMA
        // preparação. Não é habilitação, prêmio financeiro ou save novo.
        internal struct Selo
        {
            private long preparo;
            private int mascara;
            internal int Total(long build)=>preparo==build?(mascara&1)+((mascara>>1)&1):0;
            internal bool Registrar(long build,bool re)
            {
                if(preparo!=build){preparo=build;mascara=0;}
                int antes=mascara;
                mascara|=re?2:1;
                return antes!=3&&mascara==3;
            }
        }

        internal static bool PosicaoNoInicio(float x,float lateral,float y) =>
            Math.Abs(x-XInicial) <= 1.10f && Math.Abs(lateral) <= .75f && Math.Abs(y) <= .60f;

        internal static bool NoInicio(float x,float lateral,float y,float rumo,float vel) =>
            PosicaoNoInicio(x,lateral,y) && float.IsFinite(rumo) && rumo >= .986f && Math.Abs(vel) <= .25f;

        // Índice lúdico comparável à mesma velocidade, sem pagar recompensa.
        internal static float IndiceDaParada(float metros, float velocidade)
        {
            if (!float.IsFinite(metros) || !float.IsFinite(velocidade) || metros <= .01f ||
                velocidade < Minimo || velocidade > Maximo) return float.PositiveInfinity;
            return metros * (25f / (velocidade * velocidade));
        }

        private static bool NoCorredor(float x,float lateral,float y,float rumo) =>
            x >= XInicial - 1.4f && x <= LimiteX && Math.Abs(lateral) <= .93f && Math.Abs(y) <= .60f &&
            float.IsFinite(rumo) && rumo >= .974f;

        internal void Iniciar(float agora)
        {
            this = default;
            Atual = Etapa.Aproximacao;
            inicioDaProva = agora;
        }
        internal void Cancelar() => Atual = Etapa.Inativa;
        private Resposta Terminar(Resposta r) { Cancelar(); return r; }

        internal Resposta Observar(float agora,float xAntes,float x,float lateral,float y,float rumo,
            float vAntes,float vDepois,bool freio,bool nitro,bool choque)
        {
            if (Atual == Etapa.Inativa) return Resposta.Nada;
            if (!float.IsFinite(vAntes) || !float.IsFinite(vDepois) || !float.IsFinite(xAntes) ||
                !float.IsFinite(agora) || agora - inicioDaProva >= 24f || agora < inicioDaProva ||
                !NoCorredor(x,lateral,y,rumo) || x < xAntes - .05f || vDepois < -.15f) return Terminar(Resposta.Fora);
            if (choque) return Terminar(Resposta.Impacto);
            if (nitro || vAntes > Maximo + .25f) return Terminar(Resposta.Rapido);
            bool iniciou = false;
            if (Atual == Etapa.Aproximacao)
            {
                if (xAntes > FimDaFaixa) return Terminar(Resposta.FreouTarde);
                if (!freio || (xAntes < XInicial + 1.3f && vAntes < .30f)) return Resposta.Nada;
                if (xAntes < IniciarFreio) return Terminar(Resposta.FreouCedo);
                if (vAntes < Minimo) return Terminar(Resposta.Lento);
                if (vAntes > Maximo) return Terminar(Resposta.Rapido);
                Atual = Etapa.Freando;
                inicioDoFreio = xAntes;
                Velocidade = vAntes;
                baixoDesde = float.PositiveInfinity;
                iniciou = true;
            }
            if (!freio) return Terminar(Resposta.Soltou);
            if (vDepois > .17f) baixoDesde = float.PositiveInfinity;
            else if (!float.IsFinite(baixoDesde)) baixoDesde = agora;
            if (agora - baixoDesde < .16f)
                return iniciou ? Resposta.Freou : Resposta.Nada;
            Distancia = Math.Max(0f,x-inicioDoFreio);
            return Terminar(Resposta.Completo);
        }
    }
    internal struct CostaTreinoDeRe
    {
        internal enum Resposta { Nada, Completo, Fora, Rapido, Impacto, Expirou }
        internal enum Dica { Alinhar, Frear, Segurar, Re, Avancar }
        internal const float Inicio = 21.25f, Alvo = 16.10f;
        internal bool Ativo { get; private set; }
        internal float Erro { get; private set; }
        internal float Duracao { get; private set; }
        private float iniciou, paradoDesde, inicioX;

        internal static bool NoInicio(float x, float lateral, float y, float rumo, float velocidade) =>
            Math.Abs(x - Inicio) <= .75f && Math.Abs(lateral) <= .65f && Math.Abs(y) <= .60f &&
            float.IsFinite(rumo) && rumo >= .986f && Math.Abs(velocidade) <= .25f;

        internal static (Dica Acao, int Decimetros) Guia(float x, float lateral, float rumo, float velocidade)
        {
            if (!float.IsFinite(x) || !float.IsFinite(lateral) || !float.IsFinite(rumo) ||
                !float.IsFinite(velocidade) || Math.Abs(lateral) > .50f || rumo < .986f)
                return (Dica.Alinhar, 0);
            float dx = x - Alvo;
            if (Math.Abs(dx) <= .65f) return (Math.Abs(velocidade) <= .17f ? Dica.Segurar : Dica.Frear, 0);
            return (dx > 0f ? Dica.Re : Dica.Avancar, (int)MathF.Round(Math.Min(100f, Math.Abs(dx)) * 10f));
        }

        internal void Iniciar(float agora, float x)
        {
            this = default;
            if (!float.IsFinite(agora) || !float.IsFinite(x)) return;
            Ativo = true;
            iniciou = agora;
            inicioX = x;
            paradoDesde = float.PositiveInfinity;
        }
        internal void Cancelar() => Ativo = false;
        private Resposta Terminar(Resposta resposta) { Cancelar(); return resposta; }

        internal Resposta Observar(float agora, float anteriorX, float x, float lateral, float y,
            float rumo, float velocidade, bool nitro, bool choque)
        {
            if (!Ativo) return Resposta.Nada;
            if (!float.IsFinite(agora) || agora < iniciou || agora - iniciou >= 30f)
                return Terminar(Resposta.Expirou);
            if (!float.IsFinite(anteriorX) || !float.IsFinite(x) || !float.IsFinite(lateral) ||
                !float.IsFinite(y) || !float.IsFinite(rumo) || !float.IsFinite(velocidade) ||
                Math.Abs(x-anteriorX) > 2f || x < 14.6f || x > 22.4f ||
                Math.Abs(lateral) > .90f || Math.Abs(y) > .60f || rumo < .974f)
                return Terminar(Resposta.Fora);
            if (choque) return Terminar(Resposta.Impacto);
            if (nitro || Math.Abs(velocidade) > 3.6f) return Terminar(Resposta.Rapido);
            float dx = x - Alvo;
            bool noCentro = Math.Abs(dx) <= .65f && Math.Abs(lateral) <= .50f &&
                inicioX - x >= 3f && Math.Abs(velocidade) <= .17f && rumo >= .986f;
            if (!noCentro) { paradoDesde = float.PositiveInfinity; return Resposta.Nada; }
            if (!float.IsFinite(paradoDesde)) paradoDesde = agora;
            if (agora - paradoDesde < .45f) return Resposta.Nada;
            Erro = MathF.Sqrt(dx*dx + lateral*lateral);
            Duracao = agora - iniciou;
            return Terminar(Resposta.Completo);
        }

        internal struct Recorde
        {
            private bool existe;
            internal float Erro { get; private set; }
            internal float Tempo { get; private set; }
            internal bool Registrar(float erro, float tempo)
            {
                if (!float.IsFinite(erro) || erro < 0f || erro > .83f ||
                    !float.IsFinite(tempo) || tempo <= 0f || tempo > 30f) return false;
                // O critério mostrado ao jogador é cm inteiros. Comparar a
                // mesma unidade impede piorar o recorde aos poucos em empates.
                int novoCm = (int)MathF.Round(erro * 100f);
                int antigoCm = (int)MathF.Round(Erro * 100f);
                if (existe && (novoCm > antigoCm || novoCm == antigoCm && tempo >= Tempo - .05f))
                    return false;
                existe = true;
                Erro = erro;
                Tempo = tempo;
                return true;
            }
        }
    }
    // Treino opcional na vaga R1 real de qualquer garagem. A avaliação usa
    // o retângulo do colisor do próprio carro, não um ponto no meio do veículo.
    internal struct CostaTreinoNaVaga
    {
        internal enum Resposta { Nada,Completo,Fora,Rapido,Impacto,Expirou }
        internal const float Partida=5f,Comprimento=5.8f,Largura=3.52f;
        internal bool Ativo{get;private set;}
        internal float Erro{get;private set;}
        internal float Angulo{get;private set;}
        internal float Duracao{get;private set;}
        internal int Medalha{get;private set;}
        private float inicio,paradoDesde;
        internal static bool NoInicio(float x,float z,float y,float frenteX,float vel)=>
            Math.Abs(x-Partida)<=.65f&&Math.Abs(z)<=.65f&&Math.Abs(y)<=.6f&&
            float.IsFinite(frenteX)&&frenteX>=.986f&&frenteX<=1.001f&&Math.Abs(vel)<=.25f;
        internal static bool Dentro(float x,float z,float frenteX,float frenteZ,float comprimento,float largura)
        {
            if(!float.IsFinite(x)||!float.IsFinite(z)||!float.IsFinite(frenteX)||!float.IsFinite(frenteZ)||
                !float.IsFinite(comprimento)||!float.IsFinite(largura)||comprimento<=0f||largura<=0f||
                Math.Abs(frenteX*frenteX+frenteZ*frenteZ-1f)>.015f||frenteX<.95f)return false;
            float meiaX=(Math.Abs(frenteX)*comprimento+Math.Abs(frenteZ)*largura)*.5f;
            float meiaZ=(Math.Abs(frenteZ)*comprimento+Math.Abs(frenteX)*largura)*.5f;
            return Math.Abs(x)+meiaX<=Comprimento*.5f-.05f&&Math.Abs(z)+meiaZ<=Largura*.5f-.05f;
        }
        internal void Iniciar(float agora)
        {
            this=default;
            if(!float.IsFinite(agora))return;
            inicio=agora;paradoDesde=float.PositiveInfinity;Ativo=true;
        }
        internal void Cancelar()=>Ativo=false;
        private Resposta Terminar(Resposta resposta){Cancelar();return resposta;}
        internal Resposta Observar(float agora,float xAntes,float zAntes,float x,float z,float y,
            float fx,float fz,float comprimento,float largura,float velocidade,bool nitro,bool choque)
        {
            if(!Ativo)return Resposta.Nada;
            if(!float.IsFinite(agora)||agora<inicio||agora-inicio>=40f)return Terminar(Resposta.Expirou);
            if(!float.IsFinite(xAntes)||!float.IsFinite(zAntes)||!float.IsFinite(x)||!float.IsFinite(z)||
                !float.IsFinite(y)||!float.IsFinite(velocidade)||!float.IsFinite(fx)||!float.IsFinite(fz)||
                !float.IsFinite(comprimento)||!float.IsFinite(largura)||comprimento<=0f||largura<=0f||
                comprimento>Comprimento-.1f||largura>Largura-.1f||
                Math.Abs(fx*fx+fz*fz-1f)>.015f||
                x< -3.2f||x>8f||Math.Abs(z)>3.3f||Math.Abs(y)>.6f||
                (x-xAntes)*(x-xAntes)+(z-zAntes)*(z-zAntes)>4f)return Terminar(Resposta.Fora);
            if(choque)return Terminar(Resposta.Impacto);
            if(nitro||Math.Abs(velocidade)>3.6f)return Terminar(Resposta.Rapido);
            bool dentro=Dentro(x,z,fx,fz,comprimento,largura)&&Math.Abs(velocidade)<=.17f;
            if(!dentro){paradoDesde=float.PositiveInfinity;return Resposta.Nada;}
            if(!float.IsFinite(paradoDesde))paradoDesde=agora;
            if(agora-paradoDesde<.7f)return Resposta.Nada;
            Erro=MathF.Sqrt(x*x+z*z);
            Angulo=MathF.Abs(MathF.Atan2(fz,fx))*180f/MathF.PI;
            Duracao=agora-inicio;
            Medalha=Erro<=.20f&&Angulo<=4f?3:Erro<=.45f&&Angulo<=8f?2:1;
            return Terminar(Resposta.Completo);
        }
    }

}
