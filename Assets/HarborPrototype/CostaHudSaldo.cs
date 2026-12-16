namespace CostaLivre
{
    // Mesmo R$ da mochila e do cooperativo. Mudar o idioma troca o texto,
    // sem iniciar, prolongar ou cancelar o efeito de uma transação.
    internal struct CostaHudSaldo
    {
        internal const float Duracao = 1.55f;
        private int valor, variacao;
        private float ate;
        private bool portugues;
        private string texto, delta;

        internal string Texto => texto;
        internal string Delta => delta ??= (Ganhou ? "+" : "−") + CostaText.Money(System.Math.Abs(variacao));
        internal bool Ganhou => variacao > 0;
        internal float Restante(float agora) => variacao != 0 ? ate - agora : 0f;

        internal void Atualizar(int saldo, float agora)
        {
            if (saldo < 0) return; // O chamador oculta o saldo quando ele está indisponível.
            bool idioma = CostaText.Portuguese;
            if (texto != null && valor == saldo && portugues == idioma)
                return;
            if (texto != null && valor != saldo)
            {
                int mudanca = saldo - valor; // Ambos os saldos são não negativos.
                if (variacao != mudanca) delta = null;
                variacao = mudanca;
                ate = agora + Duracao;
            }
            if (portugues != idioma) delta = null;
            valor = saldo;
            portugues = idioma;
            texto = CostaText.Money(valor);
        }
    }
}
