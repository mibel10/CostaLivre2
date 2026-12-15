using System;

namespace CostaLivre
{
    // Cinco timbres originais, sintetizados uma vez por partida. Não usa
    // OnAudioFilterRead, UnityEngine.Random, arquivos nem trabalho na thread de áudio.
    internal sealed class CostaSinteseDaOrla
    {
        internal enum Timbre { Arrebentacao, Chafariz, Grilo, Boia, Calha, Total }
        internal const int Taxa = 16000, Bloco = 2000;
        private const int Emenda = 1000;
        private const float Volta = 2f * MathF.PI;

        private readonly float[] bloco = new float[Bloco], inicio = new float[Emenda];
        private uint semente;
        private int posicao;
        private float mar, espuma, gotejo, frequencia, fase;
        internal Timbre Som { get; private set; }
        internal bool Pronta { get; private set; } = true;
        internal static bool Continuo(Timbre som) => som == Timbre.Arrebentacao || som == Timbre.Chafariz;

        internal static int Tamanho(Timbre som) => som switch
        {
            Timbre.Arrebentacao => Bloco * 44,
            Timbre.Chafariz => Bloco * 18,
            Timbre.Grilo => Bloco * 6,
            Timbre.Boia => Bloco * 14,
            Timbre.Calha => Bloco * 5,
            _ => throw new ArgumentOutOfRangeException(nameof(som))
        };

        internal void Iniciar(Timbre som)
        {
            Som = som;
            Pronta = false;
            semente = 0xd31a4bc7u ^ ((uint)som << 19);
            posicao = 0;
            mar = espuma = gotejo = frequencia = fase = 0f;
        }

        // SetData copia cada bloco antes de reutilizá-lo. Emenda de potência
        // constante só nos loops de ruído, sem trecho mudo entre repetições.
        internal float[] Avancar(out int destino)
        {
            destino = 0;
            if (Pronta) return null;
            int tamanho = Tamanho(Som);
            if (posicao == tamanho)
            {
                for (int i = 0; i < Emenda; i++)
                {
                    float k = i / (Emenda - 1f);
                    inicio[i] = Limitar(Amostra(posicao++) * MathF.Sqrt(1f - k) + inicio[i] * MathF.Sqrt(k));
                }
                Pronta = true;
                return inicio;
            }

            destino = posicao;
            bool repetir = Continuo(Som);
            for (int i = 0; i < Bloco; ++i, ++posicao)
            {
                float valor = Amostra(posicao);
                if (!repetir)
                    valor *= Math.Min(1f, Math.Min(posicao / 80f, (tamanho - posicao - 1) / 640f));
                bloco[i] = Limitar(valor);
            }
            if (repetir && destino == 0) Array.Copy(bloco, inicio, Emenda);
            Pronta = !repetir && posicao == tamanho;
            return bloco;
        }

        private static float Limitar(float n) => Math.Max(-.96f, Math.Min(.96f, n));

        private float Aleatorio()
        {
            semente ^= semente << 13;
            semente ^= semente >> 17;
            semente ^= semente << 5;
            return (semente >> 8) * (1f / 16777216f);
        }

        private float Amostra(int n)
        {
            float t = n * (1f / Taxa);
            float ruido = Aleatorio() * 2f - 1f;
            switch (Som)
            {
                case Timbre.Arrebentacao:
                    // Duas ondas desiguais, sopro mais agudo só na crista.
                    mar += (ruido - mar) * .043f;
                    espuma += (ruido - espuma) * .51f;
                    float onda = .53f + .30f * MathF.Sin(t * Volta / 2.75f)
                        + .14f * MathF.Sin(t * Volta / 5.5f + .7f);
                    return mar * (.65f + .64f * onda) +
                        (espuma - mar) * (.032f + .31f * onda * onda) + (ruido - espuma) * .09f * onda;

                case Timbre.Chafariz:
                    mar += (ruido - mar) * .12f;
                    espuma += (ruido - espuma) * .58f;
                    if (Aleatorio() < .003f)
                    {
                        gotejo = .08f + Aleatorio() * .20f;
                        frequencia = (.046f + .13f * Aleatorio()) * Volta;
                        fase = 0;
                    }
                    gotejo *= .984f;
                    frequencia = Math.Min(Volta * .38f, frequencia * 1.003f);
                    fase += frequencia;
                    return .12f * (ruido - mar) + .23f * (espuma - mar) + MathF.Sin(fase) * gotejo;

                case Timbre.Grilo:
                    // Uma frase curta. A cadência e a altura variam em cada disparo.
                    float ciclo = t > .41f ? t - .41f : t;
                    if (ciclo > .235f) return 0f;
                    float fracao = ciclo % .059f;
                    if (fracao >= .034f) return 0f;
                    float pulso = MathF.Sin(MathF.PI * fracao / .034f);
                    float trinado = MathF.Sin(Volta * fracao * (3780f + 3500f * fracao));
                    return (.46f * trinado + .027f * ruido) * pulso * pulso * (t > .41f ? .62f : 1f);

                case Timbre.Boia:
                    // Badalo com parciais inarmônicos e batimento no corpo de metal.
                    return (.26f * MathF.Sin(Volta * 456f * t) + .17f * MathF.Sin(Volta * 458.1f * t)) * MathF.Exp(-3f * t)
                        + .22f * MathF.Sin(Volta * 1120f * t) * MathF.Exp(-5.3f * t)
                        + .12f * MathF.Sin(Volta * 1783f * t) * MathF.Exp(-12f * t)
                        + .15f * ruido * MathF.Exp(-150f * t);

                default: // Três gotas escoando pelo batente.
                    return Gota(t, 740f, ruido) + .57f * Gota(t - .124f, 570f, ruido)
                        + .82f * Gota(t - .338f, 850f, ruido);
            }
        }

        private static float Gota(float t, float tom, float ruido)
        {
            if (t <= 0f || t > .21f) return 0f;
            return Math.Min(1f, t * 400f) * (.47f * MathF.Sin(Volta * t * (tom + 3900f * t)) * MathF.Exp(-51f * t)
                + .33f * ruido * MathF.Exp(-89f * t));
        }
    }
}
