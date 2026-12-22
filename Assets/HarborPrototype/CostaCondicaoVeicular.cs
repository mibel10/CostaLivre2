using System;

namespace CostaLivre
{
    internal static class CostaCondicaoVeicular
    {
        internal const float VelocidadeDeServico = .55f;
        private const int Escala = 4095;

        // Desafio de quilometragem deriva do odômetro: não precisa de
        // save extra, bônus de dinheiro ou regra autoritativa online.
        internal static int MarcoDaRodagem(double metros) =>
            !double.IsFinite(metros) || metros < 1000d ? 0 :
            metros < 5000d ? 1 : metros < 10000d ? 5 : metros < 25000d ? 10 :
            metros < 50000d ? 25 : metros < 100000d ? 50 : 100;

        internal static int ProximoMarcoDaRodagem(double metros) => MarcoDaRodagem(metros) switch
        {
            0 => 1, 1 => 5, 5 => 10, 10 => 25, 25 => 50, 50 => 100, _ => 0
        };

        internal static int MetrosNoMostrador(double valor)
        {
            int metros = double.IsFinite(valor) ? (int)Math.Clamp(valor, 0d, 1_000_000_000d) : 0;
            return metros < 1000 ? metros : metros / 100 * 100;
        }

        // Meta de condução suave baseada na distância efetiva, e não no FPS.
        internal static bool TrechoEconomico(float velocidadeAssinada,bool nitro,bool derrapagem,bool contato)
            => float.IsFinite(velocidadeAssinada)&&velocidadeAssinada>0f&&
                velocidadeAssinada<=50f/3.6f&&!nitro&&!derrapagem&&!contato;

        internal static int MarcoEco(double metros) => !double.IsFinite(metros)||metros<500d?0:
            metros<1000d?500:metros<2500d?1000:metros<5000d?2500:5000;

        internal static int ProximoMarcoEco(double metros) => MarcoEco(metros) switch
        {
            0=>500,500=>1000,1000=>2500,2500=>5000,_=>0
        };

        // Computador de bordo da sessão: não altera o save nem a economia.
        // Conta apenas o mesmo deslocamento horizontal aceito pela rodagem.
        internal struct Viagem
        {
            internal double Metros { get; private set; }
            internal float PicoKmH { get; private set; }
            internal double MetrosComConsumo { get; private set; }
            internal double Consumo { get; private set; }
            internal double MetrosEco { get; private set; }
            internal int PercentualEco => Metros>=50d ? (int)Math.Clamp(Math.Round(MetrosEco*100d/Metros),0d,100d) : -1;
            internal int MarcoEconomico => MarcoEco(MetrosEco);
            internal bool Registrar(float metros,float velocidade,float antes = -1f,float depois = -1f,bool eco = false)
            {
                if (!float.IsFinite(metros) || metros < .0001f || metros > 40f ||
                    !float.IsFinite(velocidade) || Math.Abs(velocidade)>200f) return false;
                Metros+=metros;
                if(eco)MetrosEco+=metros;
                PicoKmH=Math.Max(PicoKmH,Math.Abs(velocidade)*3.6f);
                // O trecho que esgota o tanque pode ter sido parcialmente
                // movido sem combustível. Não o use para projetar autonomia.
                if (float.IsFinite(antes) && float.IsFinite(depois) && antes >= 0 && depois < 1f &&
                    depois > antes && depois - antes <= metros * .0004f + .000001f)
                {
                    MetrosComConsumo += metros;
                    Consumo += (double)depois - antes;
                }
                return true;
            }
            internal bool TemLeitura => Metros>=1d;
            internal int AutonomiaEstimada(float restante)
            {
                if (!float.IsFinite(restante) || restante < 0f || restante > 1f ||
                    MetrosComConsumo < 50d || Consumo < .005d) return -1;
                double estimativa = MetrosComConsumo * restante / Consumo;
                return double.IsFinite(estimativa) && estimativa <= 20000d
                    ? (int)Math.Floor(estimativa / 100d) * 100 : -1;
            }
        }

        // Zera só o computador de bordo do veículo escolhido. Não altera
        // odômetro permanente, combustível, desgaste ou o carro vizinho.
        internal static bool ZerarViagem(Viagem[] viagens, int indice)
        {
            if (viagens == null || (uint)indice >= (uint)viagens.Length ||
                !viagens[indice].TemLeitura) return false;
            viagens[indice] = default;
            return true;
        }

        [Serializable]
        internal struct Estado
        {
            // Zero em ambos significa carro novo e tanque cheio, inclusive em saves antigos.
            public float combustivelConsumido, desgaste;
            // Exclusivo da rodagem solo do veículo próprio. Ausente em
            // saves antigos é zero; não altera a palavra de rede Nivel().
            public double odometroMetros;

            internal bool RegistrarOdometro(float metros, float velocidade)
            {
                if (!float.IsFinite(metros) || metros < .0001f || metros > 40f ||
                    !float.IsFinite(velocidade) || Math.Abs(velocidade) > 200f) return false;
                double antes = OdometroValido(odometroMetros);
                odometroMetros = Math.Min(1_000_000_000d, antes + metros);
                return odometroMetros != antes;
            }

            private static double OdometroValido(double metros) =>
                double.IsFinite(metros) ? Math.Clamp(metros, 0d, 1_000_000_000d) : 0d;

            internal readonly float Combustivel => 1f - combustivelConsumido;
            internal readonly bool TemNitro => Combustivel > .015f;
            internal readonly int FaixaDoCombustivel => Combustivel <= .01f ? 2 : Combustivel <= .12f ? 1 : 0;
            internal readonly int ServicoSugerido => Combustivel <= .25f ? 0 : desgaste >= .60f ? 1 : -1;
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
                ? new Estado { combustivelConsumido = combustivelConsumido, odometroMetros = OdometroValido(odometroMetros) }
                : new Estado { desgaste = desgaste, odometroMetros = OdometroValido(odometroMetros) };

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
                desgaste = Unidade(desgaste),
                odometroMetros = OdometroValido(odometroMetros)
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
