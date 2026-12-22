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
                new(x + margemX, y + margemY, Mathf.Max(1f, Largura - 2f * margemX),
                    Mathf.Max(1f, Altura - 2f * margemY));
        }

        internal static Caixa Medir(GUIStyle linha, GUIStyle quebra, GUIContent texto, float larguraMaxima,
            float alturaMinima, float escala, float margemX = 6f, float margemY = 3f)
        {
            // CalcSize trata a linha inteira. Só usamos CalcHeight com o estilo final de quebra.
            // Reservamos dois pixels físicos para o arredondamento entre medição e desenho no GUI.matrix.
            float folga = 2f / Mathf.Max(.01f, escala);
            Vector2 tamanho = linha.CalcSize(texto);
            float larguraIdeal = Mathf.Ceil(tamanho.x + folga + 2f * margemX);
            float largura = Mathf.Clamp(larguraIdeal, 2f * margemX + 1f, Mathf.Max(2f * margemX + 1f, larguraMaxima));
            bool quebrar = quebra != null && (larguraIdeal > largura || (texto.text?.IndexOf('\n') ?? -1) >= 0);
            float altura = quebrar
                ? Mathf.Max(tamanho.y, quebra.CalcHeight(texto, Mathf.Max(1f, largura - 2f * margemX - folga)))
                : tamanho.y;
            altura = Mathf.Ceil(Mathf.Max(alturaMinima, altura + 2f * margemY + folga));
            return new Caixa(largura, altura, quebrar, margemX, margemY);
        }

        internal enum TipoAviso { Info, Sucesso, Erro }

        // The existing HUD receives localized text from several independent
        // systems. Only classify unambiguous phrases; unrecognized notices stay informational.
        internal static TipoAviso ClassificarAviso(string text)
        {
            if (string.IsNullOrEmpty(text)) return TipoAviso.Info;
            bool Tem(string part) => text.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (Tem("não foi possível") || Tem("not enough") || Tem("insuficiente") ||
                Tem("could not") || Tem("couldn't") || Tem("failed") || Tem("falhou") || Tem("explodiu") || Tem("exploded") || Tem("pegando fogo") || Tem("car on fire"))
                return TipoAviso.Erro;
            if (Tem("completed") || Tem("concluí") || Tem("unlocked") || Tem("desbloque") ||
                Tem("police evaded") || Tem("polícia despistada") || Tem("recompensa recebida") || Tem("reward received"))
                return TipoAviso.Sucesso;
            return TipoAviso.Info;
        }

        private const int LimiteCacheDistancia = 512;
        private static string[] cacheDist, cacheDistAcima, cacheDistAbaixo;

        internal static string Distancia(int metros)
        {
            if ((uint)metros <= LimiteCacheDistancia)
            {
                cacheDist ??= new string[LimiteCacheDistancia + 1];
                return cacheDist[metros] ??= string.Concat(metros.ToString(), "\u00a0m");
            }
            return string.Concat(metros.ToString(), "\u00a0m");
        }

        internal static int NivelRelativo(float relative) => relative >= 2.25f ? 1 : relative <= -2.25f ? -1 : 0;

        internal static string NivelIcone(int nivel) => nivel > 0 ? "↑" : nivel < 0 ? "↓" : "";

        internal static string DistanciaComNivel(int metros, int nivel)
        {
            if (nivel == 0) return Distancia(metros);
            if ((uint)metros <= LimiteCacheDistancia)
            {
                ref string[] tabela = ref (nivel > 0 ? ref cacheDistAcima : ref cacheDistAbaixo);
                tabela ??= new string[LimiteCacheDistancia + 1];
                return tabela[metros] ??= string.Concat(NivelIcone(nivel), "  ", Distancia(metros));
            }
            return string.Concat(NivelIcone(nivel), "  ", Distancia(metros));
        }
    }
}
