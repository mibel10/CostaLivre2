using System;

namespace CostaLivre
{
    internal static class CostaAmostraDesempenho
    {
        internal const int Segundos = 30;
        internal const int Aquecimento = 5;
        internal const int Capacidade = 32768;
        internal const double DuracaoMs = Segundos * 1000d;

        [Serializable]
        internal struct Intervalo
        {
            public int amostras, dobroDoOrcamento, acima50ms, acima100ms;
            public int dentroDoAlvo,dentroDe60;
            public double tempoMs;
            public float picoMs;

            internal void Somar(float ms, int fps)
            {
                amostras++;
                tempoMs += ms;
                if (ms > picoMs) picoMs = ms;
                // Contagem real por quadro; não confundir média de 60
                // com todos os quadros chegando em 16,7 ms.
                if(fps>0)
                {
                    float limite=1000f/fps;
                    if(ms<=limite)dentroDoAlvo++;
                    if(ms>=limite*2f)dobroDoOrcamento++;
                }
                if(ms<=1000f/60f)dentroDe60++;
                if (ms >= 50f) acima50ms++;
                if (ms >= 100f) acima100ms++;
            }
        }

        internal static double PercentualNoOrcamento(int dentro,int total)=>
            total>0&&dentro>=0&&dentro<=total?100d*dentro/total:-1d;

        internal static bool ParcialExportavel(int n, Intervalo medicao) =>
            n > 0 && n <= Capacidade && n == medicao.amostras &&
            double.IsFinite(medicao.tempoMs) && medicao.tempoMs > 0d &&
            float.IsFinite(medicao.picoMs) && medicao.picoMs > 0f;

        // A janela corresponde ao segundo em que cada quadro COMEÇOU;
        // um engasgo de três segundos continua sendo um quadro, não três.
        internal static double FpsDaJanela(Intervalo i)=>
            i.amostras>0&&double.IsFinite(i.tempoMs)&&i.tempoMs>0d?1000d*i.amostras/i.tempoMs:-1d;

        // Relógio absoluto do início de cada quadro. Não acumula erro de
        // float nem corta um travamento longo pelo limite do tempo de física.
        internal struct Relogio
        {
            private double inicio, ultimo;
            internal double TempoMs => (ultimo - inicio) * 1000d;
            internal bool Terminou => TempoMs >= DuracaoMs;

            internal void Iniciar(double agora) => inicio = ultimo = agora;

            internal bool Avancar(double agora, out int trecho, out float ms)
            {
                trecho = 0;
                ms = (float)((agora - ultimo) * 1000d);
                if (!(ms > 0) || !float.IsFinite(ms) || Terminou)
                    return false;
                // O quadro pertence ao segundo em que começou. Um engasgo
                // maior que 1 s é uma única amostra, sem inventar quadros.
                trecho = Math.Min(Segundos - 1, (int)(TempoMs / 1000d));
                ultimo = agora;
                return true;
            }
        }

        internal readonly struct Medidas
        {
            internal readonly double Media, P95, P99, Pior1, Pior01;
            internal Medidas(double media, double p95, double p99, double pior1, double pior01) =>
                (Media, P95, P99, Pior1, Pior01) = (media, p95, p99, pior1, pior01);
        }

        internal static Medidas Resumir(float[] ms, int n)
        {
            if (ms == null || n <= 0 || n > ms.Length) return default;
            Array.Sort(ms, 0, n);
            double soma = 0;
            for (int i = 0; i < n; ++i)
            {
                if (!(ms[i] > 0f) || !float.IsFinite(ms[i])) return default;
                soma += ms[i];
            }
            return new Medidas(soma / n, ms[(int)Math.Ceiling(n * .95) - 1],
                ms[(int)Math.Ceiling(n * .99) - 1], n >= 100 ? Cauda(ms, n, .01) : 0,
                n >= 1000 ? Cauda(ms, n, .001) : 0);
        }

        private static double Cauda(float[] ms, int n, double fracao)
        {
            int k = (int)Math.Ceiling(fracao * n);
            double soma = 0;
            for (int i = n - k; i < n; ++i) soma += ms[i];
            return 1000d * k / soma;
        }
    }
}
