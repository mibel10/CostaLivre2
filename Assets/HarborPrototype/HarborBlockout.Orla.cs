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

        // UVs em metros, não uma textura esticada de 10 cm até 15 m. Variações
        // centimétricas partilham o mesmo quad; a posição/escala física é exata.
        private readonly Dictionary<Vector3Int, Mesh> recortesDaVia = new();

        internal void PinturaDoPorto(float x, float z, float largura, float fundo, Color cor, float giro = 0) =>
            RevestirVia(x, z, largura, fundo, giro, 0, Surface("TintaViaria", cor, Vector2.one));

        // Só nas travessias. Eixos contínuos e setas mantêm a orientação original.
        internal void FaixaDePedestres(float x, float z, float largura, float fundo, Color cor, int ordem)
        {
            var tinta = CostaOrlaPorto.Carimbo(largura, fundo, ordem);
            RevestirVia(x, z, tinta.L, tinta.P, tinta.Giro, tinta.Fase, Surface("TintaViaria", cor, Vector2.one));
        }

        internal void PisoDaRodovia(float x, float z, float largura, float fundo, Color cor, bool passeio)
        {
            string piso = passeio ? "ExposedPaving" : "Acostamento";
            float periodo = CostaReguaVisual.Modulo(passeio ? piso : "Asphalt").x;
            float fase = Mathf.Repeat(z - fundo * .5f, periodo);
            RevestirVia(x, z, largura, fundo, 0, fase, Surface(piso, cor, Vector2.one / periodo));
        }

        private void RevestirVia(float x, float z, float largura, float fundo, float giro, float fase, Material piso)
        {
            var chave = new Vector3Int(Mathf.Max(1, Mathf.RoundToInt(largura * 100)),
                Mathf.Max(1, Mathf.RoundToInt(fundo * 100)), Mathf.RoundToInt(fase * 100));
            if (!recortesDaVia.TryGetValue(chave, out var quad))
            {
                float u = chave.x * .01f, v = chave.y * .01f, de = chave.z * .01f;
                var molde = Recorte(Marca.Tinta);
                quad = new Mesh
                {
                    name = "Demarcação viária", vertices = molde.vertices, triangles = molde.triangles,
                    uv = new Vector2[] { new(0,de), new(0,de+v), new(u,de+v), new(u,de) }
                };
                quad.RecalculateNormals();
                quad.RecalculateTangents();
                recortesDaVia.Add(chave, quad);
                models.Add(quad);
            }
            var p = new Vector3(x,.016f,z);
            modulosUrbanos.Add((p, quad,
                Matrix4x4.TRS(p, Quaternion.Euler(0,giro,0), new Vector3(largura,1,fundo)), piso));
        }

        // Preservar as cores chapadas de areia e lona das praias.
        internal void PisoLiso(float x, float z, float largura, float fundo, Color cor, float giro = 0)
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

        private static readonly int EmissaoDoHorizonte = Shader.PropertyToID("_EmissionColor");
        private readonly Material[] janelasDoHorizonte = new Material[3];
        private float noiteDoHorizonte;

        internal void IluminarHorizonte(float noite)
        {
            if (noiteDoHorizonte == noite) return;
            noiteDoHorizonte = noite;
            for (int i = 0; i < janelasDoHorizonte.Length; i++)
                if (janelasDoHorizonte[i] != null)
                    janelasDoHorizonte[i].SetColor(EmissaoDoHorizonte, CostaLuzDetalhe.EmissaoDoHorizonte(i, noite));
        }

        // Duas malhas por bairro, sem fontes de luz ou objetos por janela.
        // Não depender do streaming das lojas do outro lado da serra.
        internal void SilhuetaDoBairro(int bairro, float z, Color cor, bool leve)
        {
            var corte = CostaHorizonte.Gerar(bairro, leve);
            Agrupar(corte.Predios, SolidMaterial(cor, Finish.Standard));
            // Material exclusivo do horizonte: as lâmpadas da rua não são
            // modificadas ao mudar a hora. Mantém a mesma malha e o mesmo passe.
            Material vidro = janelasDoHorizonte[bairro];
            if (vidro == null)
            {
                vidro = janelasDoHorizonte[bairro] = NovaSuperficie(ModeloLampadaRua());
                vidro.name = "Vidro do horizonte";
                vidro.color = cor * new Color(.59f, .72f, .82f, 1f);
                vidro.EnableKeyword("_EMISSION");
                vidro.SetColor(EmissaoDoHorizonte, CostaLuzDetalhe.EmissaoDoHorizonte(bairro, noiteDoHorizonte));
            }
            Agrupar(corte.Janelas, vidro);

            void Agrupar(CostaHorizonte.Malha lote, Material acabamento)
            {
                Mesh forma = new() { name = "Bairro ao longe" };
                forma.SetVertices(lote.Pontos);
                forma.SetTriangles(lote.Indices, 0);
                forma.RecalculateNormals();
                forma.UploadMeshData(true);
                models.Add(forma);
                MeshDaCidade(forma.name, forma, new(-152, 0, z), Vector3.one, Quaternion.identity, acabamento, false);
            }
        }

        internal static Mesh PerfilDaSerra(float comprimento, float fundo, float cota, float fase, int segmentos, bool cabo = false, bool janelaParaOMar = false)
        {
            var (v, t) = CostaSerra.Gerar(comprimento, fundo, cota, fase, segmentos, cabo, janelaParaOMar);
            Mesh forma = new() {name = "Encosta da baía", vertices = v, triangles = t};
            forma.RecalculateNormals();
            forma.RecalculateBounds();
            return forma;
        }

        internal void Serra(Vector3 inicio, float giro, float comprimento, float profundidade, float altura,
            float fase, Color cor, bool leve, bool cabo = false, bool janelaParaOMar = false)
        {
            int segmentos = Mathf.Clamp(Mathf.CeilToInt(comprimento / (leve ? 7f : 4f)), 8, 128);
            Mesh forma = PerfilDaSerra(comprimento, profundidade, altura, fase, segmentos, cabo, janelaParaOMar);
            models.Add(forma);
            // Não agrupar uma serra num único lote do comércio: o streaming
            // daquela célula esconderia o horizonte enquanto ainda está na câmera.
            Material material = SolidMaterial(cor, Finish.Standard);
            var serra = MeshDaCidade("Serra atrás do cais", forma, inicio, Vector3.one, Quaternion.Euler(0, giro, 0),
                material, staticDetail: false);
            Mesh silhueta = PerfilDaSerra(comprimento, profundidade, altura, fase, Mathf.Max(janelaParaOMar ? 8 : 4, segmentos / 4), cabo, janelaParaOMar);
            models.Add(silhueta);
            exterior.RegistrarCasca(serra, material, silhueta);
        }
    }
}

