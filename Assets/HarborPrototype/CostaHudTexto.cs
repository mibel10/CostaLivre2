using UnityEngine;

namespace CostaLivre
{
    internal static class CostaHudTexto
    {
        internal readonly struct Caixa
        {
            internal readonly float Largura, Altura;
            internal readonly bool Quebrar;
            private readonly float margemX, margemY;

            internal Caixa(float largura, float altura, bool quebrar, float margemX, float margemY)
            {
                Largura = largura;
                Altura = altura;
                Quebrar = quebrar;
                this.margemX = margemX;
                this.margemY = margemY;
            }

            internal Rect Interior(float x, float y) =>
                new(x + margemX, y + margemY, Largura - 2f * margemX, Altura - 2f * margemY);
        }

        internal static Caixa Medir(GUIStyle linha, GUIStyle quebra, GUIContent texto, float larguraMaxima,
            float alturaMinima, float escala, float margemX = 6f, float margemY = 3f)
        {
            // CalcSize trata a linha inteira. Só usamos CalcHeight com o estilo final de quebra.
            // Reservamos dois pixels físicos para o arredondamento entre medição e desenho no GUI.matrix.
            float folga = 2f / Mathf.Max(.01f, escala);
            Vector2 tamanho = linha.CalcSize(texto);
            float larguraIdeal = Mathf.Ceil(tamanho.x + folga + 2f * margemX);
            float largura = Mathf.Min(larguraMaxima, larguraIdeal);
            bool quebrar = quebra != null && larguraIdeal > larguraMaxima;
            float altura = quebrar
                ? Mathf.Max(tamanho.y, quebra.CalcHeight(texto, Mathf.Max(1f, largura - 2f * margemX - folga)))
                : tamanho.y;
            altura = Mathf.Ceil(Mathf.Max(alturaMinima, altura + 2f * margemY + folga));
            return new Caixa(largura, altura, quebrar, margemX, margemY);
        }

        internal static string Distancia(int metros) => metros.ToString() + "\u00a0m";

        internal static int NivelRelativo(float relative) => relative >= 2.25f ? 1 : relative <= -2.25f ? -1 : 0;

        internal static string NivelIcone(int nivel) => nivel > 0 ? "↑" : nivel < 0 ? "↓" : "";

        internal static string DistanciaComNivel(int metros, int nivel) =>
            nivel == 0 ? Distancia(metros) : NivelIcone(nivel) + "  " + Distancia(metros);
    }
}
