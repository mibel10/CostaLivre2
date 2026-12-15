using System;

namespace CostaLivre
{
    // IDs 0/1 são as rotas do RoomWork original. Não são IDs dos contratos solo.
    internal static class CostaHeistPlan
    {
        internal enum Fase { Planejamento, Preparacao, Execucao, Fuga, PagamentoPendente, Concluido, Falhou, Abandonado, Interrompido }
        internal enum Abordagem { Furtiva, Forcada }
        internal enum Papel { Operador, Vigia, Motorista, Apoio }
        internal enum Acao { Alvo, Abordagem, Rota, Transporte, Papel, Pronto, Iniciar, Objetivo, Extrair, Abandonar, PularCena }
        internal const int MaxMembros = 4;
        internal const long Duracao = 360000, Reconexao = 60000, JanelaCoordenada = 20000;

        internal static bool AlvoValido(int id) => id is >= 0 and < 4;
        internal static bool Terminal(Fase fase) => fase is Fase.Concluido or Fase.Falhou or Fase.Abandonado or Fase.Interrompido;
        internal static int Premio(CostaHeistRun run) => (run.alvo switch
        {
            0 => 4000, 1 => 4600, 2 => 8200, 3 => run.rota == 0 ? 6800 : 7900,
            _ => throw new ArgumentOutOfRangeException(nameof(run.alvo))
        }) +
            (run.abordagem == Abordagem.Furtiva ? 600 : 0) + (run.transporte == 1 ? 400 : 0);
        // No cassino cada integrante recebe quatro cotas-base e uma por ação concluída.
        // Até o último real é repartido deterministicamente; operações antigas mantêm
        // a divisão igual. A carteira recebe o resultado pelo journal transacional.
        internal static int Parcela(CostaHeistRun run, int indice)
        {
            int premio = Premio(run);
            if (run.alvo != 2)
                return premio / run.membros.Length + (indice == 0 ? premio % run.membros.Length : 0);
            int peso = 0, destaque = 0;
            for (int i = 0; i < run.membros.Length; i++)
            {
                peso += 4 + run.membros[i].contribuicao;
                if (run.membros[i].contribuicao > run.membros[destaque].contribuicao) destaque = i;
            }
            int saldo = premio;
            for (int i = 0; i < run.membros.Length; i++)
                saldo -= premio * (4 + run.membros[i].contribuicao) / peso;
            return premio * (4 + run.membros[indice].contribuicao) / peso + (indice == destaque ? saldo : 0);
        }

        internal static int Objetivos(CostaHeistRun run) => run.fase == Fase.Execucao && run.membros.Length == 4 ? 3 : 2;
        internal static Papel PapelDoObjetivo(CostaHeistRun run, int objetivo) => objetivo == 0 ? Papel.Operador :
            run.fase == Fase.Preparacao && run.membros.Length >= 3 ? Papel.Motorista : objetivo == 2 ? Papel.Apoio : Papel.Vigia;

        internal static bool PapeisValidos(CostaHeistRun run)
        {
            if (run.solo) return run.membros.Length == 1;
            int mask = 0;
            foreach (var membro in run.membros) mask |= 1 << (int)membro.papel;
            int precisa = 3 | (run.membros.Length >= 3 ? 4 : 0) | (run.membros.Length == 4 ? 8 : 0);
            return (mask & precisa) == precisa;
        }
    }
}
