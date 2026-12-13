using System;

namespace CostaLivre
{
    // Resposta espacial: a cadência do toque não altera o curso do analógico.
    internal static class CostaControlesHud
    {
        internal static (float X, float Y) Analogo(float x, float y, float raio, bool dirigindo)
        {
            if (!(raio > .01f) || float.IsInfinity(raio))
                return default;
            float distancia = (float)Math.Sqrt(x * x + y * y);
            if (!(distancia > raio * .12f) || float.IsInfinity(distancia))
                return default;

            float t = (Math.Min(1f, distancia / raio) - .12f) / .88f;
            if (!dirigindo)
            {
                // Mais curso andando devagar; preserve a zona externa da corrida.
                float forca = t * (.78f + .22f * t);
                return (x / distancia * forca, y / distancia * forca);
            }

            // Um pequeno desvio do polegar não vira o carro ao acelerar/recuar.
            // A compensação é angular: permanece igual fora do círculo visível.
            float lateral = Math.Max(0f, Math.Abs(x) - .09f * Math.Abs(y)) / distancia;
            float longitudinal = Math.Max(0f, Math.Abs(y) - .06f * Math.Abs(x)) / distancia;
            float ganho = t / (float)Math.Sqrt(lateral * lateral + longitudinal * longitudinal);
            return (Math.Sign(x) * ganho * lateral, Math.Sign(y) * ganho * longitudinal);
        }

        // Antes, a 20 px do jogador o destino já virava um anel de chegada
        // e perdia a direção. A chegada é em metros, não em pixels da tela.
        internal static float SepararDestino(float px, float metrosXZ, float raioLivre)
        {
            if (!(px > 0f) || !(metrosXZ > 2.5f) || float.IsInfinity(px))
                return 0f;
            return Math.Max(px, raioLivre);
        }

        // Medidas em unidades da área segura (mínimo 650 x 482; Android 650 x 558).
        // A etiqueta de aviso e o rodapé continuam disponíveis até com cinco ações.
        internal static (float X, float Y, float Largura, float Passo) Capa(float largura, float altura,
            bool android, bool xbox, bool campanha, bool garagem, bool seletor, int linhas)
        {
            linhas = Math.Max(1, Math.Min(5, linhas));
            float w = Math.Min(android ? 356f : xbox ? 402f : 326f, largura - (seletor ? 278f : 56f));
            bool alcance = garagem || android && largura >= altura * 1.15f;
            float x = alcance ? 24f : (largura - w) * .5f;
            if (seletor) x = Math.Min(x, largura - 254f - w);
            float minimo = altura * (garagem ? .115f : .21f) + 65f;
            float fim = altura - 72f;
            float passo = Math.Min(android ? 62f : xbox ? 56f : 49f, (fim - minimo) / linhas);
            float inicio = altura * (campanha ? .36f : .445f);
            if (android && !campanha) inicio = fim - linhas * passo;
            return (x, Math.Max(minimo, Math.Min(inicio, fim - linhas * passo)), w, passo);
        }

        internal readonly struct FolhaDePausa
        {
            internal readonly float X, Y, Escala, Largura, Altura, Primario, Linha, Passo;

            internal FolhaDePausa(float largura, float altura, bool android, bool xbox, bool principal, bool dividido)
            {
                // Conservar o espaço do rodapé em 4:3. O grupo inteiro, incluindo o
                // teclado da sala, recebe uma única transformação para pintura e toque.
                float livre = altura - (xbox ? 39f : 0f);
                Largura = !principal ? 624 : android ? 496 : xbox ? 516 : 440;
                Primario = android ? 104 : xbox ? 108 : 123;
                Linha = Primario + (android ? 68 : 65);
                Passo = android ? 60 : xbox ? 54 : 49;
                Altura = principal ? Linha + (dividido ? 5 : 4) * Passo + 14 : 498;
                Escala = Math.Min(1f, Math.Min((largura - 20) / Largura, (livre - 18) / Altura));
                X = (largura - Largura * Escala) * .5f;
                Y = (livre - Altura * Escala) * .5f;
            }
        }

        internal static int MudarGuia(int atual, int total, bool anterior, bool proxima)
        {
            if (total < 2 || atual < 0 || atual >= total || anterior == proxima)
                return atual;
            return (atual + (anterior ? total - 1 : 1)) % total;
        }

        // Só substitui um pulso por outro mais fraco se o primeiro já decaiu.
        internal static bool ManterPico(float anterior, float novo, float idade, float duracao) =>
            anterior > novo && idade >= 0f && idade < Math.Min(.07f, duracao * .3f);
    }
}
