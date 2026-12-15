using System;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Só leitura. A pausa não valida, avança nem recupera capítulos do arquivo antigo.
    // Um recibo pode estar ausente em réplicas; não apresentar a estimativa como depósito.
    internal sealed class CostaFichas
    {
        internal const int Quantidade = 16;
        internal readonly CostaCampaign Campanha;
        private readonly CostaCampaign.Node[] nos;
        internal int Total => nos.Length;
        internal int AposCapitulo(int numero) => numero <= Quantidade ? 0 :
            Array.IndexOf(nos, Campanha.Desvios[numero - Quantidade - 1].Entrada) + 1;
        internal CostaFichas(CostaCampaign historia)
        {
            Campanha = historia;
            nos = new CostaCampaign.Node[Quantidade + historia.Desvios.Count];
            for (int i = 0; i < Quantidade; i++)
                nos[i] = historia.Current(new CostaCampaign.Progress { node = $"cl2_{i+1:00}" });
            for (int i = Quantidade; i < Total; i++)
                nos[i] = historia.Desvios[i - Quantidade].Missao;
        }

        internal int Atual(CostaCampaign.Progress progresso)
        {
            var atual = Campanha.Current(progresso);
            int i = Array.IndexOf(nos, atual);
            return i >= 0 ? i + 1 : atual.ending > 0 ? Quantidade : 1;
        }

        internal int Concluidas(CostaCampaign.Progress progresso)
        {
            int concluidas = 0;
            for (int i = 0; i < Quantidade; i++)
                if (EscolhaFinal(nos[i], progresso) != null) concluidas++;
            return concluidas;
        }

        private static CostaCampaign.Choice EscolhaFinal(CostaCampaign.Node no, CostaCampaign.Progress progresso)
        {
            foreach (var opcao in no.choices ?? Array.Empty<CostaCampaign.Choice>())
                if (!opcao.optional && CostaCampaignConsequences.Decided(progresso, opcao.id))
                    return opcao;
            return null;
        }

        internal Ficha Ler(int numero, CostaCampaign.Progress progresso)
        {
            var no = nos[numero - 1];
            var escolha = EscolhaFinal(no, progresso);
            bool emCurso = escolha == null && Campanha.Current(progresso) == no;
            return new Ficha(no, escolha, emCurso, progresso);
        }

        internal readonly struct Ficha
        {
            internal readonly CostaCampaign.Node Missao;
            internal readonly CostaCampaign.Choice Escolha;
            internal readonly bool EmCurso;
            internal readonly int Minimo, Maximo, Recebido;
            internal readonly string Descricao;
            internal bool Concluida => Escolha != null;
            internal string Recompensa => Recebido >= 0 ? L($"Received: ${Recebido:N0}", $"Recebido: ${Recebido:N0}") :
                Minimo == Maximo ? L($"Reward: ${Maximo:N0}", $"Recompensa: ${Maximo:N0}") :
                L($"Reward: ${Minimo:N0} to ${Maximo:N0}", $"Recompensa: ${Minimo:N0} a ${Maximo:N0}");

            internal Ficha(CostaCampaign.Node no, CostaCampaign.Choice escolha, bool emCurso, CostaCampaign.Progress progresso)
            {
                Missao = no;
                Escolha = escolha;
                EmCurso = emCurso;
                Recebido = -1;
                int minimo = int.MaxValue, maximo = 0;
                foreach (var opcao in no.choices ?? Array.Empty<CostaCampaign.Choice>())
                {
                    if (opcao.optional || escolha != null && opcao != escolha ||
                        emCurso && !CostaCampaign.Available(opcao, progresso)) continue;
                    int valor = Math.Max(0, opcao.pay);
                    bool bonus = opcao.bonusFlags != 0 && ((progresso?.flags ?? 0) & opcao.bonusFlags) == opcao.bonusFlags;
                    int adicional = opcao.bonusFlags != 0 ? Math.Max(0, opcao.bonusPay) : 0;
                    minimo = Math.Min(minimo, valor + (bonus ? adicional : 0));
                    maximo = Math.Max(maximo, valor + (!emCurso || bonus ? adicional : 0));
                }
                Minimo = minimo == int.MaxValue ? 0 : minimo;
                Maximo = maximo;
                if (escolha != null)
                    foreach (var recibo in progresso.consequences ?? Array.Empty<CostaCampaignConsequences.Receipt>())
                        if (recibo?.node == no.id && recibo.choice == escolha.id && recibo.reward >= 0)
                        {
                            Recebido = recibo.reward;
                            break;
                        }

                var etapas = no.stages;
                int etapa = emCurso ? Math.Clamp(progresso?.stage ?? 0, 0, etapas.Length - 1) : 0;
                string objetivo = etapas[etapa].Title;
                Descricao = emCurso ? L($"Stage {etapa+1}/{etapas.Length} · {objetivo}", $"Etapa {etapa+1}/{etapas.Length} · {objetivo}") :
                    escolha != null && no.choices.Length > 1 ? objetivo + " · " + escolha.Caption :
                    etapas.Length > 2 ? objetivo + " · " + etapas[etapas.Length - 2].Title : CostaCampaign.Dialogue(no, progresso);
            }
        }
    }
}
