#if (UNITY_ANDROID && COSTA_ENSAIO_ANDROID && !UNITY_EDITOR) || TESTE_ROTEIRO_ANDROID
using System;

namespace CostaLivre
{
    // Só existe no APK de ensaio e nos testes isolados. A sequência e os comandos
    // são fixos, não o tempo de frame, as colisões ou a população observada.
    internal static class CostaRoteiroAndroid
    {
        internal const int Versao = 1;
        internal const int Rotas = 3;
        internal const string Prefixo = "com.costalivre2.ensaio.r";
        internal const int Semente = 271828;
        internal const int Mercado = 7;
        internal const float XDaAvenida = -30f;
        internal enum Rota { Bairro, Combate, ChuvaNoite }

        internal static bool Hexadecimal(string valor, int tamanho)
        {
            if (valor == null || valor.Length != tamanho) return false;
            foreach (char c in valor)
                if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'f')) return false;
            return true;
        }

        internal static bool PacoteDeEnsaio(string pacote) =>
            pacote?.StartsWith(Prefixo, StringComparison.Ordinal) == true &&
            Hexadecimal(pacote.Substring(Prefixo.Length), 40);

        internal static bool CiclosValidos(int ciclos) => ciclos is 1 or 3 or 20 or 40;

        internal readonly struct Plano
        {
            internal readonly Rota Cena;
            internal readonly int Numero, Ciclo;
            internal bool Chove => Cena == Rota.ChuvaNoite;
            internal bool Combate => Cena == Rota.Combate;
            internal float Hora => Chove ? 22f : 9f;
            internal float ZInicial => Combate ? 265f : Chove ? 168f : 29f;
            internal float XInicial => Combate ? 15f : XDaAvenida;
            internal float Velocidade => Combate ? 0f : Chove ? 15f : 4.7f;

            internal Plano(int numero)
            {
                if (numero < 0 || numero >= 40 * Rotas) throw new ArgumentOutOfRangeException(nameof(numero));
                Numero = numero;
                Ciclo = numero / Rotas;
                Cena = (Rota)(numero % Rotas);
            }

            // Mesmo comando por segundo de jogo, nunca um deslocamento por frame.
            // Aceleração, aderência, obstáculos, física e suspensão continuam os do carro.
            internal float Pedal(bool gravando, float maxima) =>
                gravando && maxima > 0f && float.IsFinite(maxima) ? Math.Min(1f, Velocidade / maxima) : 0f;

            internal float Panoramica(double segundos) =>
                Combate ? 180f + 12f * (float)Math.Sin(segundos * Math.PI / 5d) : 0f;
        }

        [Serializable]
        internal sealed class Medicao
        {
            public int versao = Versao, semente = Semente;
            public string ensaio, revisao, modelo, sistema, bateria, rota;
            public int numero, ciclo, ciclos, fpsPedido, vsync;
            public float hora, velocidadeAlvo, cargaInicio, cargaFim;
            public double telaHz, inicioS, fimS;
            public int quadrosEmCombate, quadrosComReacao, quadrosComObstaculo;
            public int termicoInicial = -1, termicoFinal = -1, termicoMaximo = -1;
            public int leiturasTermicas, falhasTermicas;

            internal Medicao(Plano p, int ciclos)
            {
                if (!CiclosValidos(ciclos) || p.Ciclo >= ciclos)
                    throw new ArgumentOutOfRangeException(nameof(ciclos));
                numero = p.Numero;
                ciclo = p.Ciclo;
                this.ciclos = ciclos;
                rota = p.Cena.ToString();
                hora = p.Hora;
                velocidadeAlvo = p.Velocidade;
            }

            // PowerManager informa estados 0..6, não °C. A partir de SEVERE
            // parar inclusive o ensaio curto; nos longos exigir o sensor.
            internal bool PodeContinuar(int estado)
            {
                if (estado is < 0 or > 6)
                {
                    falhasTermicas++;
                    termicoFinal = -1;
                    return ciclos < 20;
                }
                if (++leiturasTermicas == 1) termicoInicial = estado;
                termicoMaximo = Math.Max(termicoMaximo, estado);
                termicoFinal = estado;
                return estado < 3;
            }

            internal void Observar(bool emCombate, bool reagiu, bool obstaculo)
            {
                if (emCombate) quadrosEmCombate++;
                if (emCombate && reagiu) quadrosComReacao++;
                if (obstaculo) quadrosComObstaculo++;
            }
        }
    }
}
#endif
