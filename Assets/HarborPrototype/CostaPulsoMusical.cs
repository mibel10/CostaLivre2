using System;

namespace CostaLivre
{
    // Relógio absoluto: a simulação nunca soma deltaTime para achar o compasso.
    internal sealed class CostaPulsoMusical
    {
        internal enum Acerto { Nenhum, Fora, Bom, Perfeito }
        internal enum Nivel { Assistido, Padrao, Expert }
        private readonly int[] batidas;
        private int proxima;
        private double inicio, intervalo, ajuste, janela, ultimoAcerto;
        internal double Janela => janela;
        internal static bool ShowCompleto(int formacoes, int acertos, int depoisDoApagao) =>
            formacoes == 3 && acertos >= 8 && depoisDoApagao >= 4;

        // Sem crédito retroativo por todo o intervalo de suspensão ao voltar ao aplicativo.
        internal static float Segurar(float anterior, float intervalo, double desdeAbertura)
        {
            if (!double.IsFinite(desdeAbertura) || !float.IsFinite(intervalo) || intervalo <= 0f) return anterior;
            if (intervalo > .25f) return 0f;
            return anterior + (float)Math.Clamp(desdeAbertura, 0d, intervalo);
        }
        internal int Pontos { get; private set; }
        internal int Combo { get; private set; }
        internal int MelhorCombo { get; private set; }
        internal int Acertos { get; private set; }
        internal int Total => batidas.Length;
        internal bool Terminou => proxima >= Total;
        internal double ProximoTempo => Terminou ? double.PositiveInfinity : inicio + batidas[proxima] * intervalo;

        internal CostaPulsoMusical(params int[] mapa)
        {
            batidas = (int[])mapa.Clone();
            for (int i = 0; i < batidas.Length; i++)
                if (batidas[i] < 0 || i > 0 && batidas[i] <= batidas[i - 1])
                    throw new ArgumentException("O mapa precisa de batidas crescentes, sem duplicatas.");
        }

        internal void Iniciar(double primeiroTempo, double duracaoBatida, Nivel nivel, double latencia)
        {
            if (!double.IsFinite(primeiroTempo) || !double.IsFinite(duracaoBatida) || duracaoBatida <= 0)
                throw new ArgumentOutOfRangeException(nameof(duracaoBatida));
            inicio = primeiroTempo;
            intervalo = duracaoBatida;
            janela = Math.Min(intervalo * .43, nivel switch { Nivel.Assistido => .24, Nivel.Expert => .115, _ => .175 });
            ajuste = double.IsFinite(latencia) ? Math.Clamp(latencia, -.20, .20) : 0;
            proxima = Pontos = Combo = MelhorCombo = Acertos = 0;
            ultimoAcerto = double.NegativeInfinity;
        }

        // O mesmo deslocamento serve para acertar e para vencer uma janela.
        internal void Avancar(double agora)
        {
            if (!double.IsFinite(agora)) return;
            while (!Terminou && agora - ajuste - ProximoTempo > janela)
            {
                proxima++;
                Combo = 0;
            }
        }

        internal Acerto Tocar(double agora)
        {
            Avancar(agora);
            if (Terminou || !double.IsFinite(agora)) return Acerto.Nenhum;
            // O mesmo toque também pode chegar pelo controle lógico no quadro seguinte.
            if (agora - ultimoAcerto < Math.Min(.08d, intervalo * .25d)) return Acerto.Nenhum;
            double erro = Math.Abs(agora - ajuste - ProximoTempo);
            if (erro > janela)
            {
                Combo = 0;
                return Acerto.Fora;
            }
            ultimoAcerto = agora;
            proxima++;
            Acertos++;
            Combo++;
            MelhorCombo = Math.Max(MelhorCombo, Combo);
            bool perfeito = erro <= janela * .38;
            Pontos += (perfeito ? 150 : 100) * Math.Min(4, 1 + (Combo - 1) / 3);
            return perfeito ? Acerto.Perfeito : Acerto.Bom;
        }

        internal static int Milissegundos(int valor) => Math.Clamp(valor, -200, 200);
    }
}
