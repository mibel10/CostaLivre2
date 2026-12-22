namespace CostaLivre
{
    internal static class CostaJetPasseio
    {
        internal enum Entrada { Nenhuma, Prova, Passeio, Retomar }
        internal static Entrada Escolher(bool marina, bool atracadouro, bool agachado, bool contextoLivre, bool guardadoNaIlha)
        {
            if (marina) return agachado && contextoLivre && !guardadoNaIlha ? Entrada.Passeio : Entrada.Prova;
            return atracadouro && agachado && contextoLivre && guardadoNaIlha ? Entrada.Retomar : Entrada.Nenhuma;
        }
        internal static bool ManterNaIlha(bool passeio, bool naIlha, bool mesmoDono) =>
            passeio && naIlha && mesmoDono;
    }
}
