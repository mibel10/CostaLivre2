using UnityEngine;

namespace CostaLivre
{
    internal static class CostaSerra
    {
        // Construção pura, compartilhada pelo litoral e pelos dois níveis da rodovia.
        internal static (Vector3[], int[]) Gerar(float comprimento, float fundo, float cota, float fase,
            int segmentos, bool cabo, bool janelaParaOMar = false)
        {
            const int colunas = 6;
            // Vértices independentes mantêm as normais da encosta suaves junto à base.
            int baseInicio = (segmentos + 1) * colunas;
            int lateral = baseInicio + 3 * (segmentos + 1);
            var v = new Vector3[lateral + 2 * (colunas + 1)];
            var t = new int[segmentos * (colunas + 1) * 6 + 6 * (colunas - 1)];
            int id = 0;
            for (int i=0; i<=segmentos; i++)
            {
                float x = comprimento * i / segmentos;
                float u = x / Mathf.Max(10, cota) + fase;
                float ondula = Mathf.Sin(u * 1.52f) * .18f + Mathf.Sin(u * 2.77f + 2f) * .105f
                    + Mathf.Sin(u * 5.76f - .7f) * .067f + Mathf.Sin(u * .58f) * .17f;
                float altura = cota * (.77f + ondula);
                float ranhura = .06f * Mathf.Sin(u*4.1f - 1.6f);
                int j = i * colunas;
                // Em mar aberto os dois extremos afinam até uma praia estreita
                // e acabam debaixo d’água. Evita ver por dentro da encosta ao
                // retornar da ilha. Nos taludes contíguos a largura não muda.
                float fundoLocal = fundo;
                int borda = Mathf.Min(i, segmentos-i);
                if (cabo)
                {
                    float rampa = Mathf.Clamp01((borda-1f) / Mathf.Max(1f, segmentos*.14f));
                    rampa *= rampa * (3f - 2f*rampa);
                    fundoLocal = Mathf.Lerp(4f, fundo, rampa);
                    altura *= rampa;
                }
                if (janelaParaOMar)
                {
                    float vista = CostaPanorama.PesoDaAbertura(x / comprimento);
                    fundoLocal = Mathf.Lerp(fundoLocal, 10.5f, vista);
                    // A restinga ainda se ergue no quadro junto à estrada,
                    // mas a crista não oculta o mar visto do carro.
                    altura = Mathf.Lerp(altura, .46f, vista);
                }
                v[j]   = new(x, -2.4f, 0);
                v[j+1] = new(x, altura * .26f, fundoLocal * (.12f + ranhura));
                v[j+2] = new(x, altura * (.62f - ranhura), fundoLocal * (.28f + ranhura));
                v[j+3] = new(x, altura, fundoLocal * (.53f + ranhura));
                v[j+4] = new(x, altura * .63f, fundoLocal * (.76f - ranhura));
                v[j+5] = new(x, -2.4f, fundoLocal);
                // Ponta submersa, não achatada: uma seção colinear deixa uma
                // borda aberta mesmo quando a superfície da água a esconde.
                if (cabo && borda == 0)
                    for (int k=j+1; k<j+5; k++) v[k].y = -1.32f;
                int b = baseInicio + 3 * i;
                v[b] = v[j];
                v[b+1] = new(x, -2.4f, v[j+3].z);
                v[b+2] = v[j+5];
                if (i == 0) continue;
                // A projeção do cume divide também a base. Assim as tampas
                // compartilham as arestas inteiras, não dois meios de uma só.
                for (int k = b; k < b + 2; k++)
                {
                    t[id++] = k-3; t[id++] = k; t[id++] = k-2;
                    t[id++] = k; t[id++] = k+1; t[id++] = k-2;
                }
                for (int k = j; k < j + colunas-1; k++)
                {
                    t[id++] = k - colunas; t[id++] = k - colunas + 1; t[id++] = k;
                    t[id++] = k; t[id++] = k - colunas + 1; t[id++] = k + 1;
                }
            }
            int fim = lateral + colunas + 1;
            System.Array.Copy(v, 0, v, lateral, colunas);
            System.Array.Copy(v, segmentos * colunas, v, fim, colunas);
            v[lateral + colunas] = v[baseInicio+1];
            v[fim + colunas] = v[baseInicio+3*segmentos+1];
            for (int k = 0; k < colunas - 1; k++)
            {
                t[id++] = lateral + colunas; t[id++] = lateral + k + 1; t[id++] = lateral + k;
                t[id++] = fim + colunas; t[id++] = fim + k; t[id++] = fim + k + 1;
            }
            return (v, t);
        }
    }
}
