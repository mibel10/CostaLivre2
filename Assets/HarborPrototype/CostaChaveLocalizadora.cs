using System;

namespace CostaLivre
{
    internal static class CostaSinalDeParada
    {
        internal const float Duracao = 26f;

        internal static bool Parado(float velocidade) =>
            float.IsFinite(velocidade) && Math.Abs(velocidade) <= .20f;

        internal static bool AoLado(float x, float y, float z, float meiaLargura, float comprimento)
        {
            float lado = Math.Abs(x);
            return float.IsFinite(meiaLargura) && float.IsFinite(comprimento) && meiaLargura > 0f && comprimento > 0f &&
                lado >= meiaLargura + .20f && lado <= meiaLargura + .85f &&
                Math.Abs(y) <= .63f && Math.Abs(z) <= Math.Min(1.15f, comprimento * .24f);
        }

        internal static int Nivel(float passado, bool conforto)
        {
            if (!float.IsFinite(passado) || passado < 0f || passado >= Duracao) return 0;
            if (conforto) return 1;
            float fase = passado % 1.25f;
            // Pulso discreto, menor que 1 Hz; sem projetar luz no cenário.
            return fase < .61f ? 3 : 0;
        }
    }

    internal static class CostaChaveLocalizadora
    {
        internal const float Duracao = 3.4f;
        internal static bool Proximo(float x,float y,float z,float velocidade) =>
            x*x + z*z >= 9f && x*x + z*z <= 30f*30f && Math.Abs(y) <= 4f &&
            float.IsFinite(velocidade) && Math.Abs(velocidade) <= .25f;

        // Sem piscar: sobe, mantém aceso e volta ao brilho normal. A configuração
        // de conforto reduz o ganho, sem cortar o sinal sonoro.
        internal static int Nivel(float t,bool conforto)
        {
            if (!float.IsFinite(t) || t <= 0f || t >= Duracao) return 0;
            float faixa = Math.Min(t / .30f,(Duracao-t)/.46f);
            return (int)Math.Round(Math.Clamp(faixa,0f,1f)*(conforto ? 3f : 8f));
        }
    }
}
