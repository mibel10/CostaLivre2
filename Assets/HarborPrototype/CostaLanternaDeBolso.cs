using System;

namespace CostaLivre
{
    internal static class CostaLanternaDeBolso
    {
        internal const float Duracao = 95f;
        internal static bool Orcamento(int luzes,int pressao,bool memoria) => luzes >= 1 && pressao <= 1 && !memoria;
        internal static float DuracaoAtual(bool economia) => economia ? 150f : Duracao;
        internal static float Alcance(bool leve, bool economia = false) => (leve ? 3.7f : 5.2f) * (economia ? .74f : 1f);
        internal static float Intensidade(float usado,bool leve,bool conforto,bool economia = false)
        {
            float duracao = DuracaoAtual(economia);
            if (!float.IsFinite(usado) || usado <= 0f || usado >= duracao) return 0f;
            float ganho = leve ? 1.22f : 1.72f;
            if (economia) ganho *= .60f;
            if (conforto) ganho *= .62f;
            return ganho*Math.Clamp(Math.Min(usado/.33f,(duracao-usado)/.66f),0f,1f);
        }
        internal static float Consumir(float usado,float delta,bool acesa,bool economia)
        {
            if (!acesa || !float.IsFinite(delta) || delta <= 0f) return usado;
            return Math.Min(DuracaoAtual(economia), usado + Math.Min(delta,.10f));
        }

        internal static float LimitarPelaParede(float alcance,float colisao)
        {
            if (!float.IsFinite(alcance) || alcance <= 0f) return .16f;
            return !float.IsFinite(colisao) || colisao < 0f ? alcance :
                Math.Clamp(colisao+.04f,.16f,alcance);
        }
    }
}
