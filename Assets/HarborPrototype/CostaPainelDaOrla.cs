using System;

namespace CostaLivre
{
    // Coordenadas lógicas. O IMGUI transforma um painel inteiro, nunca só sua pintura.
    internal static class CostaPainelDaOrla
    {
        internal readonly struct Capa
        {
            internal readonly float X, Y, Largura, Passo, TopoMarca, XBilhete, YBilhete, LarguraBilhete;

            internal Capa(float largura, float altura, bool android, bool xbox, bool campanha,
                bool garagem, bool seletor, int linhas)
            {
                var baseCapa = CostaControlesHud.Capa(largura, altura, android, xbox, campanha, garagem, seletor, linhas);
                Passo = baseCapa.Passo;
                Y = baseCapa.Y;
                X = Math.Clamp((largura - 640f) * .1f, 24, 96);
                LarguraBilhete = Math.Clamp(largura * .265f, 218f, 312f);
                XBilhete = largura - 24f - LarguraBilhete;
                Largura = Math.Min(baseCapa.Largura, XBilhete - X - 22f);
                TopoMarca = Y - 100f;
                // No modo leve, preservar a faixa do pôr do sol entre a marca e o bilhete.
                YBilhete = Math.Clamp(TopoMarca, 18f, altura * (largura < 800f ? .05f : .14f));
            }
        }

        // Preserva o tamanho vertical dos alvos na capa, sem adicionar outra linha.
        internal static (float X, float Largura) ModoDaCapa(float x, float largura, bool livre)
        {
            const float vao = 8f;
            float metade = (largura - vao) * .5f;
            return (livre ? x + metade + vao : x, metade);
        }

        internal static bool AtalhoPrincipal(bool voltar, bool confirmacaoDoFoco, bool capa, bool atalho) =>
            !voltar && !confirmacaoDoFoco && capa && atalho;

        // A pausa pode ganhar uma coluna de contexto, sem reduzir os alvos nem
        // deslocar os submenus de largura fixa (história, multiplayer, inventário).
        internal static float ColunaDePausa(CostaControlesHud.FolhaDePausa folha, float largura, bool principal)
        {
            const float coluna = 242f;
            return principal && (folha.Largura + coluna) * folha.Escala <= largura - 28f ? coluna : 0f;
        }

        internal enum Contexto { Livre, Campanha, Contrato, Online, Servico }

        // O livro solo não representa a partida da rede. Na saída de um serviço
        // o aviso tem prioridade, mesmo se o jogador tiver um capítulo salvo.
        internal static Contexto Pausa(bool servico, bool online, bool contrato, bool campanha) =>
            servico ? Contexto.Servico : online ? Contexto.Online : contrato ? Contexto.Contrato :
                campanha ? Contexto.Campanha : Contexto.Livre;

        // Manter o limite salvo mesmo se o aparelho trocar de tela ou de frequência.
        internal static bool ExibirLimite(int limite, bool android, double hz, int atual)
        {
            if (!android || limite == 30 || limite == 60 || limite == atual) return true;
            if (!(hz >= 1 && hz <= 1000)) return false;
            return limite == 45 ? hz >= 89.5 && CostaCadenciaMobile.Efetiva(45, hz) == 45 : hz >= limite - .5;
        }

        // PTT é a nona tecla de Geral. Reservar a coluna inteira para os
        // atalhos; o reset e a sensibilidade ficam em outra coluna.
        internal static (float Y, float Altura) Tecla(int indice, int quantidade)
        {
            float passo = Math.Min(34f, 284f / Math.Max(1, quantidade));
            return (80f + indice * passo, passo - 4f);
        }

        internal static (float X, float Largura) BotaoDoLimite(int indice, int total)
        {
            const float intervalo = 6f;
            float largura = (464f - (total - 1) * intervalo) / total;
            return (124f + indice * (largura + intervalo), largura);
        }
    }

    // Ordem única de navegação. TV/paisagem ganham uma lista lateral;
    // retrato usa uma grade em duas linhas e telas baixas, uma faixa compacta.
    internal readonly struct FolhaDaOrla
    {
        internal readonly bool Sidebar, DuasLinhas;
        internal readonly float X, Y, Scale, Width, Height, BodyX, BodyY;
        private static readonly int[] Larguras = { 103, 97, 61, 75, 83, 139 };

        internal FolhaDaOrla(float width, float height, bool compact, bool android, bool xbox, bool pause, float extra=0f)
        {
            float left = pause || compact ? 10 : 230;
            float top = pause || !compact ? 10 : android ? 39 : 85;
            float right = width - 10;
            float bottom = height - (xbox ? 39 : !pause && compact && android ? 66 : 10);
            float w = right - left, h = bottom - top;
            Sidebar = w >= 736f && w >= 1.3f * h;
            DuasLinhas = !Sidebar && h >= 557f;
            BodyX = Sidebar ? 202 : 16;
            BodyY = Sidebar ? 77 : DuasLinhas ? 173 : 123;
            Width = BodyX + 604;
            Height = BodyY + 404 + (float.IsFinite(extra)?Math.Clamp(extra,0f,48f):0f);
            Scale = Math.Min(1.28f, Math.Min(w / Width, h / Height));
            X = left + (w - Width * Scale) * .5f;
            Y = top + (h - Height * Scale) * .5f;
        }

        internal (float X, float Y, float Largura, float Altura) Guia(int i)
        {
            if (Sidebar) return (16, 77 + i * 58, 163, 49);
            if (DuasLinhas) return (16 + i % 3 * 198, 68 + i / 3 * 49, 192, 43);
            int x = 16;
            for (int j = 0; j < i; j++) x += Larguras[j] + 6;
            return (x, 68, Larguras[i], 43);
        }
    }
}
