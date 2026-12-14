using System;

namespace CostaLivre
{
    // O último pedaço corrige o início, não aumenta a duração. O consumidor
    // deve copiar cada bloco antes da próxima chamada e só tocar após o último.
    internal sealed class CostaSinteseChuva
    {
        internal const int Taxa = 24000, Duracao = Taxa * 5;
        private const int Transicao = Taxa / 12;
        private readonly float[] bloco = new float[10000];
        private readonly float[] inicio = new float[Transicao];
        private readonly Random acaso = new(321);
        private float grave, medio, gotas;
        private int posicao;
        internal bool Pronta => posicao > Duracao;

        internal float[] Avancar(out int destino)
        {
            destino = 0;
            if (Pronta) return null;
            if (posicao < Duracao)
            {
                for (int i = 0; i < bloco.Length; i++)
                    bloco[i] = Amostra();
                if (posicao == 0)
                    Array.Copy(bloco, inicio, Transicao);
                destino = posicao;
                posicao += bloco.Length;
                return bloco;
            }
            for (int i = 0; i < Transicao; i++)
            {
                float cauda = Amostra();
                inicio[i] = cauda + (inicio[i] - cauda) * (i / (float)Transicao);
            }
            posicao += Transicao;
            return inicio;
        }

        private float Amostra()
        {
            float ruido = (float)(acaso.NextDouble() * 2 - 1);
            grave += (ruido - grave) * .024f;
            medio += (ruido - medio) * .29f;
            gotas *= .87f;
            if (acaso.NextDouble() < .014)
                gotas += (float)(acaso.NextDouble() * .23 - .115);
            return grave * .66f + medio * .24f + (ruido - medio) * .095f + gotas;
        }
    }
}
