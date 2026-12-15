namespace CostaLivre
{
    // Arbitra intenção de controle, não o resultado da ação. A resposta em
    // uma sala continua vindo do anfitrião. Uma transição que barra o toque
    // não o entrega depois para outro estado/equipamento.
    internal struct CostaJanelaDeAcao
    {
        internal enum Restricao : byte { Livre, EmCobertura, Postura, Transicao, Inativa }

        internal readonly struct Comando
        {
            internal readonly bool Toque, Mantido, Recarga;
            internal readonly Restricao Recusado;
            internal Comando(bool toque, bool mantido, bool recarga, Restricao recusado) =>
                (Toque, Mantido, Recarga, Recusado) = (toque, mantido, recarga, recusado);
        }

        private bool esperarSoltura;

        internal static Restricao Classificar(bool ativo, bool emTransicao, bool posturaIncompativel,
            bool coberto, bool abertura)
        {
            if (!ativo) return Restricao.Inativa;
            if (emTransicao) return Restricao.Transicao;
            if (posturaIncompativel) return Restricao.Postura;
            if (coberto && !abertura) return Restricao.EmCobertura;
            return Restricao.Livre;
        }

        internal Comando Resolver(ref float prazo, float agora, Restricao estado,
            bool toque, bool segurando, bool trocou, bool repondo, bool podeRepor, bool pediuReposicao, bool vazio)
        {
            bool manual = pediuReposicao && podeRepor && !repondo &&
                estado != Restricao.Inativa && estado != Restricao.Transicao;
            // Um novo toque reconhecido também rearma o comando se a soltura
            // intermediária ocorreu entre dois frames no touchscreen.
            if (!segurando || toque) esperarSoltura = false;
            if (estado != Restricao.Livre || (trocou && !toque))
            {
                prazo = 0f;
                esperarSoltura = segurando;
                var recusa = toque && !manual && estado != Restricao.Inativa ? estado : Restricao.Livre;
                return new Comando(false, false, manual, recusa);
            }
            if (esperarSoltura)
            {
                prazo = 0f;
                return new Comando(false, false, manual, Restricao.Livre);
            }

            bool pendente = agora < prazo;
            bool automatica = !repondo && podeRepor && vazio && (pendente || segurando);
            if (repondo || manual || automatica)
            {
                prazo = 0f;
                return new Comando(false, false, manual || automatica, Restricao.Livre);
            }
            return new Comando(pendente, segurando, false, Restricao.Livre);
        }
    }
}
