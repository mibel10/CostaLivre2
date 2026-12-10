using System;

namespace CostaLivre
{
    internal static class CostaAmostraDesempenho
    {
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
