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

        internal static bool NoInicio(float x,float lateral,float y,float rumo,float vel) =>
            Math.Abs(x-XInicial) <= 1.10f && Math.Abs(lateral) <= .75f && Math.Abs(y) <= .60f &&
            float.IsFinite(rumo) && rumo >= .986f && Math.Abs(vel) <= .25f;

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
                !NoCorredor(x,lateral,y,rumo) || vDepois < -.15f) return Terminar(Resposta.Fora);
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
}
