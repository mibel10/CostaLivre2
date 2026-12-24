using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        // Criadas durante a montagem do mapa. A vida útil de cada malha é da lista models.
        private readonly Dictionary<(Vector3, Vector3, float), Mesh> modulosMetricos = new();

        internal void BeiralDaRua(Vector3 centro, Vector3 tamanho, Color tinta)
        {
            // Antes entrava em cubeDetails: o streaming o retirava antes da fachada.
            // Integrar como volume estrutural combinável, sem novo colisor ou navegação.
            var volume = Box("Beiral da rua", centro, tamanho, tinta);
            volume.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        }

        private Material AssentarRevestimento(GameObject caixa, string nome, Vector3 centro, Vector3 tamanho,
            Color cor, string superficie, Vector2 escala)
        {
            var filtro = caixa.GetComponent<MeshFilter>();
            var hd = GrupoDaSuperficie(nome, centro, superficie);
            if (superficie == "TijoloDaOrla" && nome is ("Casa térrea · Morro da Maré" or "Puxadinho sobre a laje" or
                "Alto da Maré · casa sob a laje" or "Alto da Maré · puxado de alvenaria"))
                cor = Color.Lerp(cor, Color.white, .72f); // O albedo já carrega a cor do barro.
            // O ateliê pode fornecer peças com quinas e UVs próprias para a mesma fachada.
            if (filtro.sharedMesh != cubeMesh || tamanho.x <= .001f || tamanho.y <= .001f || tamanho.z <= .001f)
                return superficie == null ? null : Surface(superficie, cor, escala, hd);
            if (nome is "Entrance paving" or "Lobby floor" && superficie == "Concrete")
                superficie = nome == "Entrance paving" ? "ExposedPaving" : "LadrilhoInterno";
            if (nome is "Workshop back wall" or "Workshop side wall" or "OFICINA NAVAL" or "ARMAZÉM 04" ||
                nome == "Lobby back" && CostaCity.RegionAt(centro) == CostaCity.RegiaoCalado)
            {
                superficie = "TijoloDaOrla";
                cor = Color.Lerp(cor, new Color(.96f, .88f, .82f), .62f);
            }
            bool beiral = nome is "Beiral da rua" or "Walkable roof cap";
            var modulo = CostaReguaVisual.Modulo(superficie);
            if (beiral || modulo.x > 0)
            {
                float chanfro = CostaReguaVisual.Chanfro(nome, tamanho);
                var fase = beiral ? Vector3.zero : CostaReguaVisual.Fase(centro, modulo);
                var chave = (tamanho, fase, chanfro);
                if (!modulosMetricos.TryGetValue(chave, out var malha))
                {
                    var dados = CostaReguaVisual.Caixa(tamanho, fase, chanfro);
                    malha = new Mesh { name = "Costa · Régua de fachada", vertices = dados.Pontos,
                        uv = dados.Uvs, triangles = dados.Indices };
                    malha.RecalculateNormals();
                    malha.RecalculateTangents();
                    malha.RecalculateBounds();
                    modulosMetricos.Add(chave, malha);
                    models.Add(malha);
                }
                filtro.sharedMesh = malha;
                if (!beiral) escala = new Vector2(1f / modulo.x, 1f / modulo.y);
            }
            return superficie == null ? null : Surface(superficie, cor, escala, hd);
        }
    }

    // Uma unidade Unity = um metro. Geometria independente da API gráfica e
    // das texturas de personagem/carro (não reescrever as UVs desses modelos).
    internal static class CostaReguaVisual
    {
        // CaisCalcada: placas de 40 cm. TijoloDaOrla tem textura própria:
        // 4 × 4 tijolos de 24 × 8 cm, com argamassa e fiadas desencontradas.
        // O CaisMadeira tem quatro réguas de 18 cm de largura.
        internal static Vector2 Modulo(string superficie) => superficie switch
        {
            // Módulo de oito metros contínuo do porto até a rodovia.
            "Asphalt" => new Vector2(8f, 8f),
            "ExposedPaving" or "LadrilhoInterno" => new Vector2(1.60f, 1.60f),
            "TijoloDaOrla" => new Vector2(.96f, .32f),
            "CaisMadeira" or "CaisMadeiraExposta" => new Vector2(2.4f, .72f),
            "Concrete" or "ConcretoExposto" or "AreiaExposta" => new Vector2(2.4f, 2.4f),
            _ => Vector2.zero
        };

        internal enum Piso { Asfalto, Passeio, Faixa, Concreto, Madeira, Areia }

        internal struct RegistroFilme
        {
            private (Color Cor, float Brilho, float Relevo) anterior;
            private bool valido;

            // Comparação exata: nem uma mudança sutil de cor é descartada.
            internal int Mudancas((Color Cor, float Brilho, float Relevo) estado, bool forcar)
            {
                int bits = !valido || forcar ? 7 : 0;
                if (!anterior.Cor.Equals(estado.Cor)) bits |= 1;
                if (anterior.Brilho != estado.Brilho) bits |= 2;
                if (anterior.Relevo != estado.Relevo) bits |= 4;
                anterior = estado;
                valido = true;
                return bits;
            }
        }

        // Multiplicadores para URP/Lit: a tinta selada forma filme primeiro, a
        // calçada porosa absorve mais água. Sem mapa, aplicar a resposta média.
        internal static (Color Cor, float Brilho, float Relevo) Filme(Piso piso, Color tinta, float chuva,
            bool mascara, bool detalhe, bool android)
        {
            chuva = Mathf.Clamp01(chuva);
            if (piso == Piso.Areia)
            {
                // A areia perde luz nos vazios entre grãos antes de formar
                // película. Mesmo encharcada permanece difusa, não vira vidro.
                float absorcao = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.02f, .60f, chuva));
                float pelicula = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, 1f, chuva));
                return (Color.Lerp(tinta, tinta * new Color(.76f, .80f, .85f, 1f), absorcao),
                    Mathf.Lerp(.19f, android ? .29f : .36f, pelicula),
                    Mathf.Lerp(.32f, .13f, absorcao));
            }
            if (piso == Piso.Madeira)
            {
                // A madeira exposta absorve água nas fibras; a camada fina
                // aumenta o brilho só depois de molhada. O deck não vira espelho.
                float absorcao = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.025f, .68f, chuva));
                float filmeMadeira = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, .96f, chuva));
                return (Color.Lerp(tinta, tinta * new Color(.70f, .77f, .80f, 1), absorcao),
                    Mathf.Lerp(mascara ? .92f : .29f, mascara ? 1f : android ? .53f : .65f, filmeMadeira),
                    Mathf.Lerp(detalhe ? .89f : .75f, .48f, filmeMadeira));
            }
            if (piso == Piso.Concreto)
            {
                // O substrato poroso escurece antes de criar um brilho contínuo.
                // Interiores usam as superfícies existentes, não esta classificação.
                float absorcao = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.04f, .62f, chuva));
                float filmeConcreto = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.36f, .98f, chuva));
                return (Color.Lerp(tinta, tinta * (android ? new Color(.67f, .73f, .75f, 1f) : new Color(.61f, .68f, .73f, 1f)), absorcao),
                    Mathf.Lerp(.22f, android ? .55f : .78f, filmeConcreto) * (mascara ? 1f : .82f),
                    Mathf.Lerp(detalhe ? .82f : .64f, .40f, filmeConcreto));
            }
            if (piso == Piso.Passeio)
                return CostaLuzDetalhe.FilmeDoPasseio(tinta, chuva, mascara, detalhe);
            if (piso == Piso.Faixa)
                return CostaLuzDetalhe.FilmeDaTintaViaria(tinta, chuva, mascara, detalhe, android);
            Color agua = android ? new Color(.72f, .75f, .77f, 1) : new Color(.59f, .65f, .72f, 1);
            float filme = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, .92f, chuva));
            float saturacao = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.02f, .69f, chuva));
            return (Color.Lerp(tinta, tinta * agua, saturacao),
                Mathf.Lerp(.28f, android ? .67f : .98f, filme) * (mascara ? 1f : .70f),
                Mathf.Lerp(detalhe ? .82f : android ? .46f : .65f, .33f, chuva));
        }

        internal static Vector3 Fase(Vector3 centro, Vector2 modulo)
        {
            // A mesma coordenada sobre lajes vizinhas deve cair na mesma ripa.
            // 7,20 m é múltiplo dos dois eixos da madeira; nos demais módulos
            // o comprimento horizontal é múltiplo da altura.
            float periodoZ = modulo.y == .72f ? 7.2f : modulo.x;
            return new Vector3(Mathf.Repeat(centro.x, modulo.x), Mathf.Repeat(centro.y, modulo.y),
                Mathf.Repeat(centro.z, periodoZ));
        }

        internal static float Chanfro(string nome, Vector3 tamanho)
        {
            // O detalhe de contorno cresce com a peça, mas não com a altura do prédio.
            // Lajes continuam retangulares para não abrir frestas.
            float largura = Mathf.Min(tamanho.x, tamanho.z);
            return nome switch
            {
                // Só o modelo visual perde a ponta da quina. Mesmo volume físico,
                // sem criar uma peça, colisor ou renderer por tijolo.
                "Casa térrea · Morro da Maré" or "Puxadinho sobre a laje" =>
                    Mathf.Min(.038f, largura * .012f),
                "Commercial block" => Mathf.Min(.078f, largura * .018f),
                "Beiral da rua" or "Walkable roof cap" => Mathf.Min(.115f, largura * .025f),
                "Workshop back wall" or "Workshop side wall" or "Lobby side" or "Lobby back" =>
                    Mathf.Min(.024f, largura * .07f),
                _ => 0f
            };
        }

        internal static (Vector3[] Pontos, Vector2[] Uvs, int[] Indices) Caixa(
            Vector3 escala, Vector3 fase, float recorte)
        {
            float x = escala.x * .5f, z = escala.z * .5f;
            float raio = Mathf.Clamp(recorte, 0f, .45f * Mathf.Min(escala.x, escala.z));
            Vector2[] borda = raio > 0f ? new Vector2[] {
                new(-x, -z + raio), new(-x, z - raio), new(-x + raio, z), new(x - raio, z),
                new(x, z - raio), new(x, -z + raio), new(x - raio, -z), new(-x + raio, -z)
            } : new Vector2[] { new(-x,-z), new(-x,z), new(x,z), new(x,-z) };
            int n = borda.Length;
            var pontos = new Vector3[n * 6];
            var uv = new Vector2[pontos.Length];
            var indices = new int[(n * 4 - 4) * 3];
            int indice = 0;

            for (int i = 0; i < n; i++)
            {
                var a = borda[i];
                var b = borda[(i + 1) % n];
                int v = i * 4;
                bool lado = Mathf.Abs(a.y - b.y) > Mathf.Abs(a.x - b.x);
                Vector2 eixo = (b - a).normalized;
                if (lado ? eixo.y < 0f : eixo.x < 0f) eixo = -eixo;
                for (int j = 0; j < 4; j++)
                {
                    Vector2 q = j == 0 || j == 3 ? a : b;
                    float h = j < 2 ? -.5f : .5f;
                    pontos[v + j] = new Vector3(q.x / escala.x, h, q.y / escala.z);
                    uv[v + j] = new Vector2(Vector2.Dot(eixo, q + new Vector2(fase.x, fase.z)), fase.y + h * escala.y);
                }
                Tri(v, v + 1, v + 2);
                Tri(v, v + 2, v + 3);
                int cima = n * 4 + i, baixo = cima + n;
                pontos[cima] = new Vector3(a.x / escala.x, .5f, a.y / escala.z);
                pontos[baixo] = new Vector3(a.x / escala.x, -.5f, a.y / escala.z);
                uv[cima] = uv[baixo] = a + new Vector2(fase.x, fase.z);
                if (i > 1)
                {
                    Tri(n * 4, cima - 1, cima);
                    Tri(n * 5, baixo, baixo - 1);
                }
            }
            return (pontos, uv, indices);

            void Tri(int a, int b, int c)
            {
                indices[indice++] = a;
                indices[indice++] = b;
                indices[indice++] = c;
            }
        }
    }
}
