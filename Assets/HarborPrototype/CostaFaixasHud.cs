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

        internal static (float X, float Y, float W, float H) VistaDupla(bool segundo, bool ladoALado) =>
            ladoALado ? (segundo ? .5f : 0f, 0f, .5f, 1f) :
                (0f, segundo ? 0f : .5f, 1f, .5f);

        internal static (float Esquerda, float Topo, float Largura, float Altura, float Escala) RecorteDupla(
            bool segundo, bool ladoALado, float telaW, float telaH,
            float safeX, float safeY, float safeW, float safeH, float escala)
        {
            var v = VistaDupla(segundo, ladoALado);
            float x = Math.Max(safeX, v.X * telaW);
            float y = Math.Max(safeY, (1f - v.Y - v.H) * telaH);
            float w = Math.Max(0f, Math.Min(safeX + safeW, (v.X + v.W) * telaW) - x);
            float h = Math.Max(0f, Math.Min(safeY + safeH, (1f - v.Y) * telaH) - y);
            return (x, y, w, h, Math.Min(escala, Math.Min(w / 620f, h / 170f)));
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
