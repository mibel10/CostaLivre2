using System;

namespace CostaLivre
{
    // Relógio visual compartilhado. Não desloca a cápsula nem muda os limites
    // aceitos pelo anfitrião: [0, .77] voo, [.78, 1] pouso, -1 sem salto.
    internal static class CostaTravessia
    {
        internal const float Contato = .78f;
        private const float FimDoVoo = .77f;

        private static float Unitario(float t) => !(t > 0) ? 0f : Math.Min(1f, t);
        private static float Suave(float t)
        {
            t = Unitario(t);
            return t * t * (3f - 2f * t);
        }

        // No ápice a velocidade zera tanto na gravidade normal quanto no Caos.
        // Sair andando de um telhado já começa na descida, sem novo impulso.
        internal static float Voo(float vertical) =>
            FimDoVoo * Unitario(.5f - vertical / (2f * 5.8f));

        // Walker: descarrega o pé traseiro em ~10%, dobra máxima em ~40%.
        // Não reproduzir a antecipação sob o piso nem comprimir no ar.
        internal static float Clipe(float fase)
        {
            if (fase >= Contato) return fase;
            float t = Unitario(fase / FimDoVoo);
            return .10f + .56f * t + .10f * t * (1f - t);
        }

        internal static float Recolher(float fase) =>
            Suave(fase / .29f) * Suave((FimDoVoo - fase) / .40f);

        // A mesma amostra que posiciona o corpo fornece a pose. Nunca
        // extrapolar um contato com o chão em perda de pacotes, nem lerpar
        // entre -1 e .77 fabricando um salto ao sair da animação.
        internal static float Interpolar(float a, float b, float t)
        {
            if (t >= 1f) return b;
            if (a < 0f || b < 0f || b < a) return a;
            if (a < Contato && b >= Contato)
                return a + (FimDoVoo - a) * Unitario(t);
            return a + (b - a) * Unitario(t);
        }
    }
}
