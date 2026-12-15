using System;
using static CostaLivre.CostaGestoDeAcao;

namespace CostaLivre
{
    // Todas as fases vêm do progresso absoluto já calculado no jogo ou
    // recebido do anfitrião. Não iniciar outro relógio ao receber uma réplica.
    internal readonly struct CostaGestoDeContato
    {
        internal readonly float Alcance, Pressao, Recolher, Flexao, Giro, Apoio;

        private readonly bool coleta, porta;

        internal CostaGestoDeContato(float fase, bool coleta, bool porta, float forca)
        {
            this = default;
            this.coleta = coleta;
            this.porta = porta;
            if (!(fase > 0f && fase < 1f)) return;
            float vigor = forca is >= 0f and <= 1f ? forca : .5f;
            if (coleta)
            {
                // Antecipação do tronco, contato, subida da carga e entrega.
                Alcance = Faixa(fase, .04f, .41f, .74f, 1f);
                Pressao = .78f * Faixa(fase, .35f, .49f, .73f, .94f);
                Recolher = Suave((fase - .49f) / .28f);
                Flexao = (22f + 9f * vigor) * Faixa(fase, 0f, .32f, .46f, .86f);
                Giro = -8f * Alcance + 10f * Janela(fase, .48f, .74f, 1f);
                Apoio = .65f * Faixa(fase, .16f, .55f, .76f, .96f);
            }
            else if (porta)
            {
                // A maçaneta é móvel; manter o contato sem puxá-la duas vezes.
                Alcance = Faixa(fase, 0f, .27f, .72f, 1f);
                Pressao = .72f * Faixa(fase, .22f, .35f, .65f, .79f);
                Flexao = 9f * Janela(fase, 0f, .28f, .69f) - 3f * Janela(fase, .42f, .7f, 1f);
                Giro = -9f * Alcance + 17f * Janela(fase, .28f, .68f, 1f);
            }
            else
            {
                Alcance = Faixa(fase, .04f, .39f, .57f, 1f);
                Pressao = .18f * Janela(fase, .27f, .48f, .75f);
                Flexao = (3f + 6f * vigor) * Janela(fase, 0f, .34f, .96f);
                Giro = -(4f + 5f * vigor) * Alcance;
            }
        }

        // Há marcadores no centro de prédios, nos pés de NPCs ou fora da
        // cena. Apontar sem torcer o braço para trás nem atravessar o peito.
        internal (float X, float Y, float Z, float DedosY) Destino(float lado, float altura,
            bool registrado, float x, float y, float z)
        {
            x = registrado ? lado * Math.Clamp(lado * x, -.13f, .75f) : lado * .225f;
            y = registrado ? Math.Clamp(y, (coleta ? .51f : .82f) + altura, 1.68f + altura)
                : (coleta ? .86f : 1.16f) + altura;
            z = registrado ? Math.Clamp(z, .19f, .84f) : coleta ? .415f : .47f;
            float dedosY = 0f;
            if (coleta)
            {
                x += (lado * .165f - x) * Recolher;
                y += (1.09f + altura - y) * Recolher;
                z += (.32f - z) * Recolher;
                dedosY = -.69f + .51f * Recolher;
            }
            else if (porta) dedosY = .25f - .50f * Pressao;
            return (x, y, z, dedosY);
        }

        private static float Faixa(float t, float inicio, float chegada, float saida, float fim) =>
            Suave((t - inicio) / (chegada - inicio)) * Suave((fim - t) / (fim - saida));
    }
}
