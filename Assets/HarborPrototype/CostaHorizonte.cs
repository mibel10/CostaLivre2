using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Maquetes além da serra oeste. O eixo local +X olha para a avenida.
    // Os dois lotes de malha são construídos uma vez, sem objetos por janela.
    internal static class CostaHorizonte
    {
        private enum Coroa { Laje, Proa, Popa, Farol, Terraco }

        private readonly struct Lote
        {
            internal readonly float Recuo, Largura, Altura, Fundo;
            internal readonly Coroa Topo;

            internal Lote(float recuo, float largura, float altura, float fundo, Coroa topo = Coroa.Laje)
            {
                Recuo = recuo;
                Largura = largura;
                Altura = altura;
                Fundo = fundo;
                Topo = topo;
            }
        }

        // Corte de sul para norte, em metros: recuo, frente, cota do topo e da segunda fila.
        // Cotas máximas anteriores: 36,5 / 43,5 / 37,5 m. Não elevar a linha do céu.
        private static readonly Lote[][] Bairros = {
            // Calado: galpões em dente de serra e torre escalonada junto ao cais.
            new Lote[] {
                new(11, 10, 24, 25), new(5, 9, 29, 27, Coroa.Proa), new(2, 10, 33, 30, Coroa.Proa),
                new(8, 8, 25, 28), new(13, 10, 20, 23), new(6, 9, 28, 24, Coroa.Popa),
                new(0, 8, 36.5f, 31, Coroa.Farol), new(3, 9, 32, 29), new(11, 8, 23, 26),
                new(15, 10, 22, 24), new(8, 9, 30, 27, Coroa.Proa)
            },
            // Vértice: torres em pares, cortes espelhados dos dois lados da avenida.
            new Lote[] {
                new(14, 8, 27, 25), new(9, 10, 33, 29), new(2, 8, 39, 34, Coroa.Popa),
                new(7, 9, 35, 30, Coroa.Proa), new(13, 10, 28, 27), new(4, 8, 42, 37, Coroa.Proa),
                new(1, 8, 43.5f, 35, Coroa.Popa), new(11, 10, 32, 29), new(15, 9, 29, 27),
                new(6, 8, 37, 32, Coroa.Proa), new(10, 10, 31, 28)
            },
            // Costa Rosa: hotéis com terraços e dois coroamentos art déco.
            new Lote[] {
                new(9, 10, 26, 24, Coroa.Terraco), new(12, 8, 22, 26), new(5, 10, 31, 28, Coroa.Terraco),
                new(1, 9, 37.5f, 33, Coroa.Farol), new(7, 9, 30, 28), new(14, 8, 23, 25),
                new(16, 10, 21, 24), new(8, 10, 28, 26, Coroa.Terraco), new(3, 8, 35, 32, Coroa.Farol),
                new(6, 10, 32, 29, Coroa.Terraco), new(11, 9, 24, 25)
            }
        };

        // Cada linha é uma fachada: seis vãos por andar, de cima para baixo.
        // Um trecho contínuo aceso vira uma faixa só. Sem sorteio por frame,
        // e a versão leve conserva o desenho exato do pavimento mais alto.
        private static readonly string[] Ocupacao = {
            "....../.##..#/..#.../..###.",
            "#..##./.#..../....../..##..",
            ".###../....../..##.#/.....#",
            "..##.#/##..../....../#..##.",
            "....../...##./..#.../##....",
            "...#../.##.#./.####./......",
            "#...##/..##../....../.#.##.",
            ".####./....#./#...#./......",
            "...##./#...#./..##../#.....",
            "#..#../....../....##/..##..",
            "....../.####./#.#.../.#...."
        };

        internal sealed class Malha
        {
            internal readonly List<Vector3> Pontos;
            internal readonly List<int> Indices;

            internal Malha(int paineis)
            {
                Pontos = new(paineis * 4);
                Indices = new(paineis * 6);
            }

            // Não compartilhar quinas entre faces: as normais ficam retas.
            internal void Painel(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int inicio = Pontos.Count;
                Pontos.Add(a); Pontos.Add(b); Pontos.Add(c); Pontos.Add(d);
                Indices.Add(inicio); Indices.Add(inicio + 1); Indices.Add(inicio + 2);
                Indices.Add(inicio); Indices.Add(inicio + 2); Indices.Add(inicio + 3);
            }
        }

        internal static (Malha Predios, Malha Janelas) Gerar(int bairro, bool leve)
        {
            var predios = new Malha(leve ? 142 : 172);
            var janelas = new Malha(leve ? 24 : 82);
            var lotes = Bairros[bairro % Bairros.Length];
            for (int j = 0; j < lotes.Length; j++)
            {
                Lote lote = lotes[j];
                float x = -lote.Recuo, z = (j - 5) * 11, h = lote.Altura, l = lote.Largura;
                float corpo = h;
                if (lote.Topo == Coroa.Farol)
                {
                    corpo = h - 5;
                    Volume(predios, x, z, 8, l - 2.5f, corpo, h - 2, h - 2);
                    Volume(predios, x, z, 6, l - 5, h - 2, h, h);
                }
                else if (lote.Topo == Coroa.Terraco)
                {
                    corpo = h - 3;
                    Volume(predios, x, z + 1.5f, 8, l - 4, corpo, h, h);
                }
                // Galpões baixos em Calado; torres mais recortadas em Vértice.
                float corte = bairro == 0 ? 2.62f : bairro == 1 ? 4.80f : 4f;
                float sul = corpo - (lote.Topo == Coroa.Proa ? corte : 0f);
                float norte = corpo - (lote.Topo == Coroa.Popa ? corte : 0f);
                Volume(predios, x, z, 10, l, -2, sul, norte);
                if (!leve || (j & 1) == 0)
                    Volume(predios, -28 - (5*j + 3*bairro) % 9, z - 5, 12, 10, -2, lote.Fundo, lote.Fundo);

                // O lado leste fica voltado para toda a área jogável.
                Iluminar(janelas, x + 5.10f, z, l, sul, norte, bairro, j, leve);
            }
            return (predios, janelas);
        }

        private static void Iluminar(Malha luz, float x, float z, float largura, float sul, float norte,
            int bairro, int lote, bool leve)
        {
            string acesas = Ocupacao[(lote + 3 * bairro) % Ocupacao.Length];
            float vao = largura * .14f;
            float margem = bairro == 1 ? .44f : .24f;
            for (int andar = 0; andar < (leve ? 1 : 4); andar++)
            {
                // O último pavimento de Vértice já tem o friso; usar vergas mais baixas
                // evita dobrar a área emissiva nas silhuetas de qualidade leve.
                float altura = bairro switch
                {
                    1 => andar == 0 ? .70f : 1.13f,
                    2 => andar == 0 ? .82f : .96f,
                    _ => .95f
                };
                float y = Mathf.Min(sul, norte) - 1.8f - 3 * andar;
                for (int i = 0; i < 6; i++)
                {
                    if (acesas[andar * 7 + i] == '.') continue;
                    float a = z + (i - 3 + margem * .5f) * vao;
                    while (i < 5 && acesas[andar * 7 + i + 1] == '#') i++;
                    float b = z + (i - 2 - margem * .5f) * vao;
                    luz.Painel(new(x,y,a), new(x,y+altura,a), new(x,y+altura,b), new(x,y,b));
                }
            }

            // Friso sob a diagonal da cobertura das torres de Vértice.
            if (bairro == 1 && sul != norte)
            {
                float a = z - largura * .4f, b = z + largura * .4f;
                float yA = Mathf.Lerp(sul, norte, .1f) - .64f;
                float yB = Mathf.Lerp(sul, norte, .9f) - .64f;
                luz.Painel(new(x,yA,a), new(x,yA+.20f,a), new(x,yB+.20f,b), new(x,yB,b));
            }
        }

        private static void Volume(Malha m, float x, float z, float d, float l, float pe, float sul, float norte)
        {
            float f = x + d * .5f, t = x - d * .5f, s = z - l * .5f, n = z + l * .5f;
            m.Painel(new(f,pe,s), new(f,sul,s), new(f,norte,n), new(f,pe,n));
            m.Painel(new(t,pe,s), new(t,pe,n), new(t,norte,n), new(t,sul,s));
            m.Painel(new(t,pe,s), new(t,sul,s), new(f,sul,s), new(f,pe,s));
            m.Painel(new(f,pe,n), new(f,norte,n), new(t,norte,n), new(t,pe,n));
            m.Painel(new(f,sul,s), new(t,sul,s), new(t,norte,n), new(f,norte,n));
            // O fundo dos terraços encosta no topo anterior: nenhuma face coplanar.
            if (pe < 0) m.Painel(new(t,pe,s), new(f,pe,s), new(f,pe,n), new(t,pe,n));
        }
    }
}
