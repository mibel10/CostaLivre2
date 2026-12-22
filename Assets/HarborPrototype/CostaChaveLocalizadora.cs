using System;

namespace CostaLivre
{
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
