using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        // Letra de cais: desenho vetorial original, em uma grade 7 × 9. Os pontos
        // descrevem polilinhas, não pixels. Cantos cortados, travessa baixa e
        // avanço comum permitem ler as placas de ambos os lados da rodovia.
        private static string TracosDoCais(char glifo) => glifo switch
        {
            'A' => "000629597670 0373",
            'B' => "00095977765505 5573715000",
            'C' => "7859190702105071",
            'E' => "79090070 0464",
            'I' => "1959 3930 1050",
            'L' => "09011070",
            'N' => "0009 0970 7079",
            'O' => "290702205072775929",
            'P' => "00095978755303",
            'R' => "00095978755303 3370",
            'S' => "7959190706156472716000",
            'T' => "0979 3930",
            'U' => "090220507279",
            'Z' => "09790070 1454",
            _ => ""
        };

        internal static Mesh DesenharLetrasDoCais(string texto, float alturaNoPortico = 0, bool leve = false)
        {
            var vertices = new List<Vector3>(texto.Length * 16 + (alturaNoPortico > 0 ? 80 : 0));
            var indices = new List<int>(texto.Length * 36 + (alturaNoPortico > 0 ? 132 : 0));
            const float largura = .68f;
            float meio = ((texto.Length - 1) * 10f + 7f) * .5f;
            for (int k = 0; k < texto.Length; k++)
            {
                if (texto[k] == ' ') continue;
                foreach (string pontos in TracosDoCais(texto[k]).Split(' '))
                {
                    int n = pontos.Length / 2;
                    if (n < 2) continue;
                    Vector2 Ler(int i) => new(pontos[2*i]-'0', pontos[2*i+1]-'0');
                    bool fechado = Ler(0) == Ler(n-1);
                    int inicio = vertices.Count;
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p = Ler(i);
                        Vector2 a = i > 0 ? p - Ler(i-1) : fechado ? p - Ler(n-2) : Ler(1) - p;
                        Vector2 b = i+1 < n ? Ler(i+1) - p : fechado ? Ler(1) - p : a;
                        Vector2 eixo = (a.normalized + b.normalized).normalized;
                        float espessura = largura / Mathf.Max(.5f, Vector2.Dot(eixo, a.normalized));
                        Vector2 desvio = new Vector2(-eixo.y, eixo.x) * espessura;
                        p += new Vector2(10*k - meio, -4.5f);
                        vertices.Add((p + desvio) * .1f);
                        vertices.Add((p - desvio) * .1f);
                        if (i == 0) continue;
                        int j = inicio + 2*i;
                        indices.Add(j-2); indices.Add(j); indices.Add(j-1);
                        indices.Add(j-1); indices.Add(j); indices.Add(j+1);
                    }
                }
            }
            if (alturaNoPortico > 0)
                SolDaOrla(vertices, indices, alturaNoPortico, meio*.1f, leve);
            Mesh mesh = new() {name = "Santa Luz • letras de cais • " + texto};
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Emblema do porto: sol nascente, reflexo na água e frisos de proa.
        // Mesma face e malha das letras. As medidas são em metros para manter
        // a silhueta nas duas direções, apesar dos comprimentos dos nomes.
        private static void SolDaOrla(List<Vector3> v, List<int> t, float altura, float meio, bool leve)
        {
            void P(float x, float y) => v.Add(new Vector3(x,y,0)/altura);
            void Faixa(float x0, float x1, float y, float h, float corte)
            {
                int a = v.Count;
                P(x0,y); P(x0+corte,y+h); P(x1-corte,y+h); P(x1,y);
                t.Add(a); t.Add(a+1); t.Add(a+2);
                t.Add(a); t.Add(a+2); t.Add(a+3);
            }

            const float horizonte = 1.135f;
            int n = leve ? 8 : 16;
            int centro = v.Count;
            P(0,horizonte);
            for (int i=0; i<=n; i++)
            {
                float angulo = Mathf.PI*i/n;
                P(.414f*Mathf.Cos(angulo), horizonte+.414f*Mathf.Sin(angulo));
                if (i == 0) continue;
                t.Add(centro); t.Add(centro+i+1); t.Add(centro+i);
            }
            Faixa(-.85f,.85f,.975f,.086f,.064f);
            Faixa(-.54f,.54f,.827f,.072f,.052f);

            float margem = meio*altura+.37f;
            for (int lado=-1; lado<=1; lado+=2)
            {
                int linhas = leve ? 2 : 3;
                for (int i=0; i<linhas; i++)
                {
                    float y = -.30f + .50f*i/(linhas-1);
                    float inicio = margem+.16f*i;
                    float fim = 5.79f-.11f*i;
                    Faixa(lado < 0 ? -fim : inicio, lado < 0 ? -inicio : fim, y,.10f,.065f);
                }
                if (!leve)
                {
                    float x = lado*.773f;
                    Faixa(x-.22f,x+.22f,1.154f,.073f,.044f);
                    Faixa(x-.148f,x+.148f,1.317f,.068f,.044f);
                }
            }
        }

        // Reusa o quad já compartilhado pela pintura da rua. Nenhuma lateral
        // ou face inferior oculta das antigas caixas entra no lote regional.
        internal void PinturaDoPorto(float x, float z, float largura, float fundo, Color cor, float giro = 0)
        {
            var p = new Vector3(x,.016f,z);
            modulosUrbanos.Add((p, Recorte(Marca.Tinta),
                Matrix4x4.TRS(p, Quaternion.Euler(0,giro,0), new Vector3(largura,1,fundo)),
                SolidMaterial(cor, Finish.Standard)));
        }

        // As palavras entram no lote da quadra antes de FinishDecoration. Não há
        // um objeto, textura, fonte de SO ou material exclusivo por glifo.
        internal void LetrasDoCais(string texto, Vector3 centro, float altura, Color cor, float giro = 0,
            bool portico = false, bool leve = false)
        {
            Mesh letras = DesenharLetrasDoCais(texto, portico ? altura : 0, leve);
            models.Add(letras);
            modulosUrbanos.Add((centro, letras,
                Matrix4x4.TRS(centro, Quaternion.Euler(0, giro, 0), Vector3.one * altura),
                portico ? MaterialNeon(cor) : SolidMaterial(cor, Finish.Standard)));
        }

        // Faixas irregulares de relevo, com contravertente de verdade para a
        // câmera elevada. O pé fica atrás da muralha; não altera colisão ou NavMesh.
        // As três dobras usam fases distintas, sem randomizar a cada carregamento.
        internal static Mesh PerfilDaSerra(float comprimento, float fundo, float cota, float fase, int segmentos, bool cabo = false)
        {
            const int colunas = 6;
            // Vértices independentes mantêm as normais da encosta suaves junto à base.
            int baseInicio = (segmentos + 1) * colunas;
            int lateral = baseInicio + 2 * (segmentos + 1);
            var v = new Vector3[lateral + (cabo ? 0 : 2 * (colunas + 1))];
            var t = new int[segmentos * colunas * 6 + (cabo ? 0 : 6 * (colunas - 1))];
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
                v[j]   = new(x, -2.4f, 0);
                v[j+1] = new(x, altura * .26f, fundoLocal * (.12f + ranhura));
                v[j+2] = new(x, altura * (.62f - ranhura), fundoLocal * (.28f + ranhura));
                v[j+3] = new(x, altura, fundoLocal * (.53f + ranhura));
                v[j+4] = new(x, altura * .63f, fundoLocal * (.76f - ranhura));
                v[j+5] = new(x, -2.4f, fundoLocal);
                if (cabo && borda == 0)
                    for (int k=j+1; k<j+5; k++) v[k].y=-2.4f;
                int b = baseInicio + 2 * i;
                v[b] = v[j];
                v[b+1] = v[j+5];
                if (i == 0) continue;
                t[id++] = b-2; t[id++] = b; t[id++] = b-1;
                t[id++] = b; t[id++] = b+1; t[id++] = b-1;
                for (int k = j; k < j + colunas-1; k++)
                {
                    t[id++] = k - colunas; t[id++] = k - colunas + 1; t[id++] = k;
                    t[id++] = k; t[id++] = k - colunas + 1; t[id++] = k + 1;
                }
            }
            // Nas pontas do cabo o perfil já termina achatado sob a água.
            if (!cabo)
            {
                int fim = lateral + colunas + 1;
                System.Array.Copy(v, 0, v, lateral, colunas);
                System.Array.Copy(v, segmentos * colunas, v, fim, colunas);
                // A projeção do cume na base enxerga as duas encostas mesmo
                // quando a borda inferior é côncava.
                v[lateral + colunas] = new Vector3(0, -2.4f, v[lateral + 3].z);
                v[fim + colunas] = new Vector3(comprimento, -2.4f, v[fim + 3].z);
                for (int k = 0; k < colunas - 1; k++)
                {
                    t[id++] = lateral + colunas; t[id++] = lateral + k + 1; t[id++] = lateral + k;
                    t[id++] = fim + colunas; t[id++] = fim + k; t[id++] = fim + k + 1;
                }
            }
            Mesh forma = new() {name = "Encosta da baía", vertices = v, triangles = t};
            forma.RecalculateNormals();
            forma.RecalculateBounds();
            return forma;
        }

        internal void Serra(Vector3 inicio, float giro, float comprimento, float profundidade, float altura,
            float fase, Color cor, bool leve, bool cabo = false)
        {
            int segmentos = Mathf.Clamp(Mathf.CeilToInt(comprimento / (leve ? 7f : 4f)), 8, 128);
            Mesh forma = PerfilDaSerra(comprimento, profundidade, altura, fase, segmentos, cabo);
            models.Add(forma);
            // Não agrupar uma serra num único lote do comércio: o streaming
            // daquela célula esconderia o horizonte enquanto ainda está na câmera.
            MeshDaCidade("Serra atrás do cais", forma, inicio, Vector3.one, Quaternion.Euler(0, giro, 0),
                SolidMaterial(cor, Finish.Standard), staticDetail: false);
        }
    }
}

