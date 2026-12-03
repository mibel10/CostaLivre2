using System;

namespace CostaLivre
{
    internal static class CostaBancoCampanha
    {
        internal enum Fase { Livre, Escolha, Desafio, Coleta, Entrega, Concluido, Falha }
        internal enum Modo { Ressonancia, Mosaico }
        internal enum Acao { Iniciar, Escolher, Simbolo, Girar, Conferir, Recolher, Entregar, Cancelar, Perder, BaixarAlerta }

        internal const int Capitulos = 2;
        private const int LimiteAcoes = 512;
        private const int PontosMaximos = 1300;
        private static readonly int[,] partituras = { { 0, 2, 1, 3, 2 }, { 3, 1, 2, 0, 1 } };

        [Serializable]
        internal struct Estado
        {
            public int revisao;
            public int capitulo, dificuldade, progresso, mosaico, erros, acoes, pontuacao;
            public int pagos, melhorCalado, melhorMirante;
            public Fase fase;
            public Modo modo;
            public bool alertaEncerrado;

            internal bool Ativo => fase is Fase.Escolha or Fase.Desafio or Fase.Coleta or Fase.Entrega;
            internal int Melhor(int local) => local == 0 ? melhorCalado : melhorMirante;
        }

        internal static bool Disponivel(Estado estado, int capitulo) =>
            capitulo >= 0 && capitulo < Capitulos && (capitulo == 0 || (estado.pagos & 1) != 0);

        internal static int Passos(Estado estado) => 3 + estado.dificuldade;
        internal static int LimiteErros(Estado estado) => 4 - estado.dificuldade;
        internal static int Alvo(Estado estado, int indice) => partituras[estado.capitulo, indice];
        internal static int Peca(Estado estado, int indice) => (estado.mosaico >> (2 * indice)) & 3;

        internal static Estado Validar(Estado estado)
        {
            // Preserva os recibos mesmo quando um checkpoint do desafio é descartado.
            estado.pagos &= 3;
            estado.melhorCalado = Math.Clamp(estado.melhorCalado, 0, PontosMaximos);
            estado.melhorMirante = Math.Clamp(estado.melhorMirante, 0, PontosMaximos);
            if (estado.revisao is < 0 or >= int.MaxValue - 1)
                estado.revisao = 0;
            if (!Disponivel(estado, estado.capitulo) || estado.fase is < Fase.Livre or > Fase.Falha ||
                estado.modo is < Modo.Ressonancia or > Modo.Mosaico || estado.dificuldade is < 0 or > 2 ||
                estado.progresso < 0 || estado.progresso > Passos(estado) || estado.mosaico is < 0 or > 1023 ||
                estado.erros < 0 || estado.erros > LimiteErros(estado) || estado.acoes is < 0 or > LimiteAcoes ||
                estado.pontuacao is < 0 or > PontosMaximos ||
                estado.alertaEncerrado && estado.fase is not (Fase.Entrega or Fase.Concluido or Fase.Falha) ||
                estado.fase == Fase.Desafio && (estado.progresso >= Passos(estado) || estado.erros >= LimiteErros(estado)) ||
                estado.fase is Fase.Coleta or Fase.Entrega or Fase.Concluido &&
                    (estado.progresso != Passos(estado) || estado.erros >= LimiteErros(estado)) ||
                estado.fase == Fase.Concluido && (estado.pagos & (1 << estado.capitulo)) == 0)
                Limpar(ref estado);
            return estado;
        }

        internal static bool Avancar(Estado atual, int revisao, Acao acao, int valor, out Estado proximo, out int premio)
        {
            proximo = atual;
            premio = 0;
            if (atual.revisao != revisao || revisao < 0)
                return false;

            switch (acao)
            {
                case Acao.Iniciar when !atual.Ativo && Disponivel(atual, valor):
                    Limpar(ref proximo);
                    proximo.capitulo = valor;
                    proximo.fase = Fase.Escolha;
                    break;
                case Acao.Escolher when atual.fase == Fase.Escolha && valor is >= 0 and < 6:
                    proximo.modo = (Modo)(valor / 3);
                    proximo.dificuldade = valor % 3;
                    proximo.fase = Fase.Desafio;
                    if (proximo.modo == Modo.Mosaico)
                        for (int i = 0; i < Passos(proximo); i++)
                            proximo.mosaico |= ((Alvo(proximo, i) + 1 + (i + proximo.capitulo) % 3) & 3) << (2 * i);
                    break;
                case Acao.Simbolo when atual.fase == Fase.Desafio && atual.modo == Modo.Ressonancia && valor is >= 0 and < 4:
                    Contar(ref proximo);
                    if (valor == Alvo(atual, atual.progresso))
                    {
                        if (++proximo.progresso == Passos(atual))
                            proximo.fase = Fase.Coleta;
                    }
                    else
                        Errar(ref proximo);
                    break;
                case Acao.Girar when atual.fase == Fase.Desafio && atual.modo == Modo.Mosaico &&
                    valor >= 0 && valor < Passos(atual):
                    Contar(ref proximo);
                    int deslocamento = valor * 2;
                    proximo.mosaico = (atual.mosaico & ~(3 << deslocamento)) |
                        (((Peca(atual, valor) + 1) & 3) << deslocamento);
                    break;
                case Acao.Conferir when atual.fase == Fase.Desafio && atual.modo == Modo.Mosaico:
                    for (int i = 0; i < Passos(atual); i++)
                        if (Peca(atual, i) != Alvo(atual, i))
                        {
                            Errar(ref proximo);
                            break;
                        }
                    if (proximo.erros == atual.erros)
                    {
                        proximo.progresso = Passos(atual);
                        proximo.fase = Fase.Coleta;
                    }
                    break;
                case Acao.Recolher when atual.fase == Fase.Coleta:
                    proximo.fase = Fase.Entrega;
                    break;
                case Acao.BaixarAlerta when atual.fase == Fase.Entrega && !atual.alertaEncerrado:
                    proximo.alertaEncerrado = true;
                    break;
                case Acao.Entregar when atual.fase == Fase.Entrega && atual.alertaEncerrado:
                    proximo.fase = Fase.Concluido;
                    proximo.pontuacao = Math.Clamp(900 + 200 * atual.dificuldade - 110 * atual.erros
                        - 12 * Math.Max(0, atual.acoes - (atual.modo == Modo.Mosaico ? Passos(atual) * 3 : Passos(atual))), 100, PontosMaximos);
                    if (atual.capitulo == 0)
                        proximo.melhorCalado = Math.Max(atual.melhorCalado, proximo.pontuacao);
                    else
                        proximo.melhorMirante = Math.Max(atual.melhorMirante, proximo.pontuacao);
                    int recibo = 1 << atual.capitulo;
                    if ((atual.pagos & recibo) == 0)
                    {
                        proximo.pagos |= recibo;
                        premio = 900 + atual.capitulo * 300 + proximo.pontuacao;
                    }
                    break;
                case Acao.Cancelar when atual.Ativo:
                    Limpar(ref proximo);
                    break;
                case Acao.Perder when atual.Ativo:
                    proximo.fase = Fase.Falha;
                    break;
                default:
                    return false;
            }
            proximo.revisao = revisao == int.MaxValue - 2 ? 0 : revisao + 1;
            return true;
        }

        private static void Contar(ref Estado estado) => estado.acoes = Math.Min(LimiteAcoes, estado.acoes + 1);

        private static void Errar(ref Estado estado)
        {
            estado.progresso = 0;
            if (++estado.erros >= LimiteErros(estado))
                estado.fase = Fase.Falha;
        }

        private static void Limpar(ref Estado estado)
        {
            estado = new Estado
            {
                revisao = estado.revisao, pagos = estado.pagos,
                melhorCalado = estado.melhorCalado, melhorMirante = estado.melhorMirante
            };
        }
    }
}
