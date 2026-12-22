using System;

namespace CostaLivre
{
    internal static class CostaCondicaoVeicular
    {
        internal const float VelocidadeDeServico = .55f;
        private const int Escala = 4095;

        [Serializable]
        internal struct Estado
        {
            // Zero em ambos significa carro novo e tanque cheio, inclusive em saves antigos.
            public float combustivelConsumido, desgaste;

            internal readonly float Combustivel => 1f - combustivelConsumido;
            internal readonly bool TemNitro => Combustivel > .015f;
            internal readonly float Velocidade => (1f - .15f * desgaste) *
                (.34f + .66f * Math.Clamp(Combustivel / .12f, 0f, 1f));
            internal readonly float Motor => (1f - .25f * desgaste) *
                (.42f + .58f * Math.Clamp(Combustivel / .12f, 0f, 1f));

            internal readonly int Nivel() =>
                (Quantizar(combustivelConsumido) << 12) | Quantizar(desgaste);

            internal readonly int Preco(bool manutencao)
            {
                int falta = Quantizar(manutencao ? desgaste : combustivelConsumido);
                if (falta < 17) return 0;
                int baseServico = manutencao ? 220 : 95;
                return (baseServico * falta + Escala - 1) / Escala;
            }

            internal readonly bool CotarAbastecimentoParcial(int saldo, out int preco, out Estado abastecido)
            {
                abastecido = this;
                preco = 0;
                int cheio = Preco(manutencao: false);
                if (saldo <= 0 || saldo >= cheio) return false;
                const int baseAbastecimento = 95;
                int falta = Quantizar(combustivelConsumido);
                int compra = Math.Min(falta, saldo * Escala / baseAbastecimento);
                if (compra <= 0 || compra >= falta) return false;
                preco = (baseAbastecimento * compra + Escala - 1) / Escala;
                abastecido.combustivelConsumido = (falta - compra) / (float)Escala;
                return true;
            }

            internal readonly Estado Servico(bool manutencao) => manutencao
                ? new Estado { combustivelConsumido = combustivelConsumido }
                : new Estado { desgaste = desgaste };

            // O custo é por deslocamento realmente aceito, não por tempo de menu,
            // quadro, teleporte ou acelerador reportado a distância.
            internal bool Rodar(float metros, float velocidade, bool nitro, bool moto, bool derrapagem)
            {
                if (!float.IsFinite(metros) || metros <= 0f || metros > 40f || !float.IsFinite(velocidade))
                    return false;
                float carga = Math.Clamp(Math.Abs(velocidade) / 38f, 0f, 1f);
                float novoCombustivel = Math.Min(1f, combustivelConsumido
                    + metros * (.00016f + .00010f * carga + (nitro ? .00012f : 0f)) * (moto ? .68f : 1f));
                float novoDesgaste = Math.Min(1f, desgaste + metros *
                    (.000067f + .000034f * carga + (derrapagem ? .000081f : 0f)));
                bool mudou = novoCombustivel != combustivelConsumido || novoDesgaste != desgaste;
                combustivelConsumido = novoCombustivel;
                desgaste = novoDesgaste;
                return mudou;
            }

            internal readonly Estado Valido() => new()
            {
                combustivelConsumido = Unidade(combustivelConsumido),
                desgaste = Unidade(desgaste)
            };
        }

        private static float Unidade(float valor) => float.IsFinite(valor) ? Math.Clamp(valor, 0f, 1f) : 0f;
        private static int Quantizar(float valor) => (int)Math.Round(Unidade(valor) * Escala);
        internal static bool NivelValido(int nivel) => (uint)nivel <= 0xffffffu;
        internal static Estado Decodificar(int nivel) => NivelValido(nivel) ? new Estado
        {
            combustivelConsumido = (nivel >> 12) / (float)Escala,
            desgaste = (nivel & Escala) / (float)Escala
        } : default;
    }
}
