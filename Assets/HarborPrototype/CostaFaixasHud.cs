using System;

namespace CostaLivre
{
    // Unidades de HUD. A faixa do objetivo nunca invade nem o mapa, nem a
    // coluna de estado, inclusive quando o jogador fixou esses elementos.
    internal static class CostaFaixasHud
    {
        internal readonly struct Canal
        {
            internal readonly float Centro, Largura;
            internal Canal(float larguraTela, float fimDoMapa, float inicioDoEstado)
            {
                float a = Math.Max(0, fimDoMapa + 10f);
                float b = Math.Min(larguraTela, inicioDoEstado - 10f);
                Largura = Math.Max(1f, Math.Min(520f, b - a));
                Centro = Math.Max(a + Largura / 2, Math.Min(larguraTela / 2, b - Largura / 2));
            }
        }

        // Interseção em pixels físicos de cada viewport com a área segura.
        // O entalhe superior não é reaplicado no centro da TV, e a margem
        // inferior nunca é descontada da altura livre da metade superior.
        internal static (float Topo, float Altura, float Escala) Metade(bool segundo,
            float alturaTela, float topoSeguro, float alturaSegura, float larguraSegura, float escala)
        {
            float inicio = segundo ? alturaTela * .5f : 0f;
            float topo = Math.Max(inicio, topoSeguro);
            float fim = Math.Min(inicio + alturaTela * .5f, topoSeguro + alturaSegura);
            float altura = Math.Max(0f, fim - topo);
            return (topo, altura, Math.Min(escala, Math.Min(larguraSegura / 620f, altura / 170f)));
        }

        // Se há pouco espaço, a orientação de curva é a primeira a ceder.
        // A mensagem de interação nunca perde o lugar para uma dica de rota.
        internal static bool CabeCurva(float y, float limite, float alturaObjetivo,
            bool acao, bool aviso) => y + 27f + alturaObjetivo +
                (acao ? 42f : 0f) + (aviso ? 35f : 0f) <= limite;

        internal static int Segundos(float tempo) => tempo >= 0 && float.IsFinite(tempo)
            ? (int)Math.Min(Math.Ceiling(tempo), int.MaxValue) : -1;
    }
}
