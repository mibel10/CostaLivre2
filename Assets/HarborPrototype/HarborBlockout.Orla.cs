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

        internal static Mesh DesenharLetrasDoCais(string texto)
        {
            var vertices = new List<Vector3>(texto.Length * 16);
            var indices = new List<int>(texto.Length * 36);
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
            Mesh mesh = new() {name = "Santa Luz • letras de cais • " + texto};
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // As palavras entram no lote da quadra antes de FinishDecoration. Não há
        // um objeto, textura, fonte de SO ou material exclusivo por glifo.
        internal void LetrasDoCais(string texto, Vector3 centro, float altura, Color cor, float giro = 0)
        {
            Mesh letras = DesenharLetrasDoCais(texto);
            models.Add(letras);
            modulosUrbanos.Add((centro, letras,
                Matrix4x4.TRS(centro, Quaternion.Euler(0, giro, 0), Vector3.one * altura),
                SolidMaterial(cor, Finish.Standard)));
        }

        // Faixas irregulares de relevo, com contravertente de verdade para a
        // câmera elevada. O pé fica atrás da muralha; não altera colisão ou NavMesh.
        // As três dobras usam fases distintas, sem randomizar a cada carregamento.
    }
}

