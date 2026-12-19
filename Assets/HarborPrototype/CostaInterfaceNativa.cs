using System;

namespace CostaLivre
{
    // Coordenadas físicas de entrada, com a origem já convertida para o topo da tela.
    // O grupo de 616 unidades é o contrato dos serviços, inclusive o diário e as lojas.
    internal static class CostaInterfaceNativa
    {
        internal const float AlturaDaOficina = 516;
        internal readonly struct Painel
        {
            internal const float Largura = 616;
            internal readonly float X, Y, Escala, Rodape;
            internal Painel(float largura, float altura, float corpo, bool celular, bool tv, bool assistindo, float preferencia)
            {
                largura = Math.Max(1, largura);
                altura = Math.Max(1, altura);
                preferencia = float.IsFinite(preferencia) ? Math.Clamp(preferencia, .8f, 1.3f) : 1f;
                Rodape = celular || assistindo ? 0 : tv ? 43 : 32;
                float h = corpo + Rodape;
                float disponivel = assistindo ? altura * .48f : altura;
                float baseDeLeitura = Math.Min(largura / (celular ? 660 : tv ? 790 : 920),
                    altura / (celular ? 512 : tv ? 560 : 618));
                float teto = Math.Min(largura / (Largura + (celular ? 16 : 40)), disponivel / (h + 16));
                Escala = Math.Min(teto, baseDeLeitura * preferencia);
                X = (largura - Largura * Escala) * .5f;
                float folga = altura - h * Escala;
                // Preservar a câmera da transmissão. Em telefone vertical, aproximar as ações do polegar.
                Y = assistindo ? folga - 8f * Escala :
                    celular && altura > largura ? folga * .80f : folga * .50f;
            }
        }

        internal readonly struct Editor
        {
            internal const float Largura = 704, Altura = 192;
            internal readonly float Escala, X, Y;
            internal Editor(float largura, float altura, float faixa, bool embaixo)
            {
                // No Android, o editor em cima ocupa só a faixa reservada ao HUD.
                // A barra pode mudar de lado para liberar inclusive um layout personalizado.
                Escala = Math.Min(largura / (Largura + 16), Math.Min(altura / 482f, faixa / (Altura + 12)));
                X = (largura / Escala - Largura) * .5f;
                Y = embaixo ? altura / Escala - Altura - 6 : 6;
            }
        }

        internal readonly struct ConfirmacaoDaDupla
        {
            internal const float Largura = 532f, Altura = 184f, LarguraBotao = 243f, AlturaBotao = 52f;
            internal const float Margem = 18f, Linha = 111f, Intervalo = 10f;
            internal readonly float X, Y;
            internal ConfirmacaoDaDupla(float largura, float altura, bool tv)
            {
                // Em TVs, reservar o mesmo rodapé do menu de pausa para B.
                X = (largura - Largura) * .5f;
                Y = (altura - (tv ? 39f : 0f) - Altura) * .5f;
            }

            internal enum Estado { Invalidada, Abertura, Pronta }

            internal static Estado Avaliar(bool dupla, bool temAcao, int abriuNoQuadro, int quadro) =>
                !dupla || !temAcao ? Estado.Invalidada : abriuNoQuadro == quadro ? Estado.Abertura : Estado.Pronta;

            internal static string Acao(bool dupla) => dupla
                ? CostaText.L("End split screen", "Encerrar tela dividida")
                : CostaText.L("Split screen (2 players)", "Tela dividida (2 jogadores)");
            internal static string Pergunta => CostaText.L("End split screen?", "Encerrar tela dividida?");
            internal static string Aviso => CostaText.L("Player 2 leaves. Player 1 keeps playing.",
                "O jogador 2 sai. O jogador 1 continua.");
            internal static string Cancelar => CostaText.L("Keep playing together", "Continuar em dupla");
            internal static string Confirmar => CostaText.L("End split screen", "Encerrar 2P");
        }

        internal static string RotuloVoltar(bool temAnterior) =>
            temAnterior ? CostaText.L("Back", "Voltar") : CostaText.L("Close", "Fechar");

        internal enum PaginaDiario { Inicio, Filtros, Contatos, Resumo, Repeticoes, ReplayAtivo, Elenco, PlanoGrandeGolpe, Retomada, Desfecho }

        internal struct Diario
        {
            private PaginaDiario origemDasRepeticoes;
            internal PaginaDiario Pagina { get; private set; }
            internal int Filtro { get; set; }
            internal int PaginaDeRepeticoes { get; set; }
            internal string VoltarDasRepeticoes => origemDasRepeticoes == PaginaDiario.Filtros
                ? CostaText.L("Back to filters", "Voltar aos filtros")
                : CostaText.L("Back to journal", "Voltar ao diário");

            internal void Abrir(PaginaDiario pagina)
            {
                if (pagina == PaginaDiario.Repeticoes)
                {
                    origemDasRepeticoes = Pagina == PaginaDiario.Filtros ? Pagina : PaginaDiario.Inicio;
                    PaginaDeRepeticoes = 0;
                }
                Pagina = pagina;
            }

            internal bool TemVolta(bool emReplay) => !emReplay && Pagina != PaginaDiario.Inicio;

            internal bool Voltar(bool emReplay)
            {
                if (!TemVolta(emReplay)) return false;
                Pagina = Pagina switch
                {
                    PaginaDiario.Repeticoes => origemDasRepeticoes,
                    PaginaDiario.Elenco => PaginaDiario.Contatos,
                    _ => PaginaDiario.Inicio
                };
                return true;
            }

            internal int Escopo(bool emReplay)
            {
                PaginaDiario tela = emReplay ? PaginaDiario.ReplayAtivo : Pagina;
                int secao = tela == PaginaDiario.Filtros ? Filtro :
                    tela == PaginaDiario.Repeticoes ? PaginaDeRepeticoes : 0;
                // Fora dos escopos do menu, dos painéis de serviço e do 2P.
                return 8192 + 256 * (int)tela + Math.Clamp(secao, 0, 255);
            }
        }

        // Um gesto, um dono. Não confirmar ao voltar à origem depois de arrastar,
        // nem aceitar a soltura de um segundo dedo como confirmação do primeiro.
        internal struct Gesto
        {
            internal bool Ativo { get; private set; }
            internal int Dedo { get; private set; }
            private bool arrastou;
            private float x, y;

            internal void Iniciar(int dedo, float origemX, float origemY)
            {
                if (Ativo || dedo < 0) return;
                Ativo = true;
                Dedo = dedo;
                x = origemX;
                y = origemY;
                arrastou = false;
            }

            internal bool Atualizar(int dedo, float px, float py, float tolerancia, bool segurando, bool terminou)
            {
                if (!Ativo || dedo != Dedo) return false;
                float dx = px - x, dy = py - y;
                arrastou |= !(dx * dx + dy * dy <= tolerancia * tolerancia);
                Ativo = segurando;
                return !Ativo && terminou && !arrastou;
            }
        }

        // Para o direcional da TV, trate botões altos/largos pela faixa
        // que ocupam, não apenas pelo ponto central. Um recorte mínimo
        // evita escolher a linha ao lado só porque dois cantos se tocam.
        internal static (bool MesmoTrilho, float Custo) PontuarFoco(float avanco, float lateral,
            float meiaOrigem, float meioDestino, float tolerancia, bool tv)
        {
            if (!(avanco >= 2f)) return (false, float.PositiveInfinity);
            lateral = Math.Abs(lateral);
            float menor = Math.Min(meiaOrigem, meioDestino);
            float alinhamento = Math.Max(0f, meiaOrigem + meioDestino - menor * .8f);
            bool mesmoTrilho = tv && lateral <= Math.Max(tolerancia, alinhamento);
            float offset = mesmoTrilho ? Math.Max(0f, lateral - alinhamento) + lateral * .10f : lateral;
            return (mesmoTrilho, avanco + 3f * offset + offset * offset / avanco);
        }

        // Histerese independente do direcional. Não repetir todos os passos
        // atrasados de uma vez quando o jogo recuperar de um quadro muito lento.
        internal struct Percurso
        {
            private int sentido;
            private float proximo;
            private bool aguardarSoltura;

            internal int Ler(float eixo, float tempo, bool habilitado)
            {
                if (!habilitado || !float.IsFinite(eixo))
                {
                    aguardarSoltura = !(Math.Abs(eixo) < .32f);
                    sentido = 0;
                    return 0;
                }
                if (Math.Abs(eixo) < .32f)
                {
                    aguardarSoltura = false;
                    sentido = 0;
                    return 0;
                }
                if (aguardarSoltura || Math.Abs(eixo) < .66f) return 0;
                int passo = eixo > 0 ? -1 : 1;
                if (passo == sentido && tempo < proximo) return 0;
                proximo = tempo + (passo != sentido ? .38f : .14f);
                sentido = passo;
                return passo;
            }
        }
    }
}
