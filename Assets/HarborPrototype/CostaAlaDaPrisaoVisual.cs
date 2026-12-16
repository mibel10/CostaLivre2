using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Cenografia da carceragem. Os volumes e estados jogáveis continuam em CostaPrisonEscape.
    internal sealed class CostaAlaDaPrisaoVisual
    {
        private readonly Transform abertaCela, abertoPatio;
        private static readonly Color Metal = new(.115f, .17f, .185f);
        private static readonly Color Zinco = new(.29f, .38f, .393f);
        private static readonly Color Concreto = new(.48f, .49f, .442f);
        private static readonly Color Faixa = new(.24f, .407f, .40f);
        private static readonly Color Laranja = new(.77f, .48f, .23f);
        private static readonly Color Tecido = new(.35f, .404f, .323f);
        private static readonly Color Louca = new(.70f, .72f, .664f);
        private static readonly Color Luz = new(.83f, .91f, .77f);
        private static readonly Color Junta = new(.31f, .32f, .295f);

        internal CostaAlaDaPrisaoVisual(HarborBlockout arte, Transform ala, Vector3 cela, Vector3 patio,
            Vector3 painel, GameObject porta, GameObject portao, GameObject oeste, GameObject leste)
        {
            // O box de cada porta original permanece o único colisor e abre no mesmo quadro.
            Ocultar(art: porta);
            Ocultar(art: portao);
            Ocultar(art: oeste);
            Ocultar(art: leste);
            var fixos = Raiz("Metal, mobiliário e sinalização da carceragem", ala, cela);
            var lote = new Lote(arte, fixos);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                // Grades acompanham exatamente as duas divisórias existentes. As
                // barras são visuais: a malha nunca altera navegação ou tiro.
                float x = lado * 1.6f;
                for (int j = 0; j < 13; j++)
                    lote.Caixa(Zinco, new(x, 1.445f, -1.38f + .25f * j), new(.065f, 2.79f, .065f));
                foreach (float y in new[] { .23f, 1.26f, 2.76f })
                    lote.Caixa(Metal, new(x, y, .20f), new(.13f, .11f, 3.40f));
                lote.Caixa(Metal, new(x, 1.43f, 1.82f), new(.16f, 2.85f, .15f));

                float muro = lado * 4.86f;
                lote.Caixa(Concreto, new(muro, 2.85f, 3.0f), new(.13f, .36f, 9.24f));
                lote.Caixa(Faixa, new(muro, 1.10f, 3.0f), new(.10f, .39f, 9.20f));
                lote.Caixa(Metal, new(muro, .14f, 3.0f), new(.12f, .15f, 9.20f));
                for (int j = 0; j < 8; j++)
                    lote.Caixa(Junta, new(muro, .59f, -.72f + j * 1.0f), new(.072f, 1.07f, .016f));

                // Teto só sobre as celas. Pátio aberto preserva a leitura da saída.
                lote.Caixa(Concreto, new(lado * 2.89f, 3.25f, .15f), new(4.10f, .15f, 3.95f));
                lote.Caixa(Metal, new(lado * 2.55f, 3.14f, 2.04f), new(4.65f, .20f, .19f));
                lote.Caixa(Zinco, new(lado * 3.85f, 2.71f, 4.2f), new(.095f, .075f, 5.6f));
                lote.Caixa(Luz, new(lado * 3.72f, 2.67f, 3.40f), new(.075f, .05f, .84f));
                lote.Caixa(Luz, new(lado * 3.72f, 2.67f, 6.2f), new(.075f, .05f, .84f));

                lote.Caixa(Metal, new(lado * 1.48f, 1.62f, 7.52f), new(.15f, 3.23f, .33f));
                lote.Caixa(Laranja, new(lado * 1.47f, .61f, 7.38f), new(.17f, .26f, .062f));
                lote.Caixa(Faixa, new(lado * 3.18f, 1.12f, 7.36f), new(3.30f, .36f, .085f));
                for (int j = 0; j < 7; j++)
                    lote.Caixa(Laranja, new(lado * (.23f + j * .22f), .019f, 7.14f), new(.10f, .022f, .35f));
            }

            lote.Caixa(Concreto, new(0, 3.31f, .24f), new(1.66f, .19f, 3.94f));
            lote.Caixa(Metal, new(0, 3.18f, 1.89f), new(3.50f, .42f, .25f));
            lote.Caixa(Faixa, new(0, 1.10f, -1.446f), new(9.61f, .39f, .085f));
            lote.Caixa(Metal, new(0, .10f, -1.452f), new(9.60f, .15f, .09f));
            for (int j = -4; j <= 4; j++)
                lote.Caixa(Junta, new(j, .58f, -1.443f), new(.018f, 1.11f, .029f));
            lote.Caixa(Metal, new(0, 2.64f, -.57f), new(.70f, .12f, .35f));
            lote.Caixa(Luz, new(0, 2.568f, -.57f), new(.54f, .035f, .24f));
            lote.Caixa(Metal, new(0, 2.9f, 7.50f), new(3f, .34f, .40f));

            // Beliche, bancada com pia e luminária embutida; fora do eixo de
            // saída. Não adicionam colliders: o casco de gameplay permanece igual.
            foreach (float x in new[] { -1.45f, -.79f })
            foreach (float z in new[] { -1.17f, .52f })
                lote.Caixa(Metal, new(x, .83f, z), new(.063f, 1.65f, .07f));
            foreach (float y in new[] { .31f, 1.34f })
            {
                lote.Caixa(Zinco, new(-1.12f, y, -.32f), new(.72f, .077f, 1.81f));
                lote.Caixa(Tecido, new(-1.12f, y + .085f, -.32f), new(.66f, .10f, 1.73f), .06f);
                lote.Caixa(Louca, new(-1.12f, y + .153f, -.95f), new(.47f, .075f, .34f), .035f);
                lote.Caixa(Faixa, new(-1.12f, y + .141f, -.11f), new(.63f, .033f, 1.13f), .03f);
            }

            lote.Caixa(Louca, new(1.02f, .73f, -1.27f), new(.63f, .14f, .41f), .07f);
            lote.Caixa(Zinco, new(1.03f, .79f, -1.13f), new(.30f, .029f, .18f), .05f);
            lote.Caixa(Zinco, new(.99f, .95f, -1.39f), new(.055f, .21f, .061f));
            lote.Caixa(Zinco, new(.99f, 1.018f, -1.31f), new(.06f, .04f, .16f));
            lote.Caixa(Metal, new(1.03f, .42f, -1.40f), new(.13f, .54f, .11f));

            // Linhas de passagem e um pequeno posto de controle no pátio.
            lote.Caixa(Laranja, new(-1.85f, .012f, 4.95f), new(.055f, .015f, 3.75f));
            lote.Caixa(Laranja, new(1.85f, .012f, 4.95f), new(.055f, .015f, 3.75f));
            lote.Caixa(Metal, new(4.28f, 1.50f, 5.87f), new(.26f, 2.9f, .47f));
            lote.Caixa(Zinco, new(3.72f, 1.37f, 5.48f), new(.45f, .61f, .10f));
            lote.Caixa(Metal, new(3.72f, 1.47f, 5.408f), new(.35f, .20f, .041f));
            lote.Caixa(Luz, new(3.74f, 1.482f, 5.382f), new(.14f, .07f, .026f));
            lote.Caixa(Faixa, new(3.82f, 2.30f, 6.97f), new(1.96f, .11f, .85f));
            lote.Fechar("Ala prisional");

            Placa(arte, fixos, "CELA 01", cela + new Vector3(0, 3.12f, 1.723f), .205f);
            Placa(arte, fixos, "PÁTIO  •  SAÍDA", patio + new Vector3(0, 2.925f, -.225f), .176f);
            Placa(arte, fixos, "CONTROLE", painel + new Vector3(.10f, .83f, -.17f), .115f);
            Lampada(fixos, new(0, 2.48f, -.57f), new Color(.78f, .92f, .86f), 6.2f, .85f);
            if (!Application.isMobilePlatform && !HarborGraphics.PerfilLeveDoLauncher)
                Lampada(fixos, new(3.55f, 2.58f, 5.14f), new Color(.94f, .79f, .57f), 6.4f, .62f);

            // Folhas fechadas são filhas do mesmo objeto que a regra desativa.
            Folha(arte, porta.transform, porta.transform.position, 3.20f, 2.85f, 0, true);
            Folha(arte, portao.transform, portao.transform.position, 2.80f, 2.82f, 0);
            // No online (sem tranca), o centro fica aberto e as grades continuam visíveis ao lado.
            abertaCela = Raiz("Grade da cela recolhida", ala, cela + new Vector3(-1.66f, 1.42f, 1.90f));
            Folha(arte, abertaCela, abertaCela.position + new Vector3(0, 0, 1.6f), 3.20f, 2.85f, 90, true);
            abertoPatio = Raiz("Grade do portão aberta", ala, patio + new Vector3(-1.48f, 1.50f, .09f));
            Folha(arte, abertoPatio, abertoPatio.position + new Vector3(0, 0, 1.38f), 2.80f, 2.82f, 90);
            Atualizar(porta, portao);
        }

        internal void Atualizar(GameObject porta, GameObject portao)
        {
            abertaCela.gameObject.SetActive(!porta.activeSelf);
            abertoPatio.gameObject.SetActive(!portao.activeSelf);
        }

        private static Transform Raiz(string nome, Transform pai, Vector3 posicao)
        {
            Transform t = new GameObject(nome).transform;
            t.SetParent(pai, true);
            t.position = posicao;
            return t;
        }

        private static void Ocultar(GameObject art)
        {
            if (art.TryGetComponent<Renderer>(out var renderer)) renderer.enabled = false;
        }

        private static void Placa(HarborBlockout arte, Transform pai, string texto, Vector3 posicao, float escala)
        {
            var placa = arte.Sign(texto, posicao, escala, Luz);
            if (placa != null) placa.transform.SetParent(pai, true);
        }

        private static void Lampada(Transform pai, Vector3 p, Color c, float alcance, float intensidade)
        {
            var obj = new GameObject("Luminária de serviço").transform;
            obj.SetParent(pai, false);
            obj.localPosition = p;
            var luz = obj.gameObject.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = c;
            luz.range = alcance;
            luz.intensity = intensidade;
            luz.shadows = LightShadows.None;
        }

        private static void Folha(HarborBlockout arte, Transform pai, Vector3 centro,
            float largura, float altura, float yaw, bool placa = false)
        {
            var raiz = Raiz("Folha de aço gradeada", pai, centro);
            raiz.rotation = Quaternion.Euler(0, yaw, 0);
            var lote = new Lote(arte, raiz);
            for (int i = 0; i < 14; i++)
            {
                float x = Mathf.Lerp(-largura * .47f, largura * .47f, i / 13f);
                lote.Caixa(Zinco, new(x, 0, 0), new(.066f, altura - .10f, .06f));
            }
            for (int i = -1; i <= 1; i++)
                lote.Caixa(Metal, new(0, i * (altura * .5f - .064f), 0), new(largura, .105f, .125f));
            foreach (float x in new[] { -largura * .5f + .05f, largura * .5f - .05f })
                lote.Caixa(Metal, new(x, 0, 0), new(.105f, altura, .155f));
            if (placa)
            {
                lote.Caixa(Metal, new(0, -.43f, -.14f), new(.48f, .42f, .102f), .045f);
                lote.Caixa(Laranja, new(0, -.434f, -.205f), new(.21f, .21f, .034f), .025f);
                lote.Caixa(Zinco, new(.10f, -.47f, -.24f), new(.18f, .056f, .068f));
            }
            lote.Fechar("Grades");
        }

        // Uma malha por acabamento, criada só uma vez com a ala. As malhas
        // passam pelo dono normal da cena e são soltas em ReleaseMaterials.
        private sealed class Lote
        {
            private sealed class Dados
            {
                internal readonly List<Vector3> Vertices = new();
                internal readonly List<Vector2> UV = new();
                internal readonly List<int> Indices = new();
            }

            private readonly HarborBlockout arte;
            private readonly Transform pai;
            private readonly Dictionary<Color, Dados> porCor = new();

            internal Lote(HarborBlockout arte, Transform pai)
            {
                this.arte = arte;
                this.pai = pai;
            }

            internal void Caixa(Color cor, Vector3 p, Vector3 medida, float chanfro = 0)
            {
                if (!porCor.TryGetValue(cor, out Dados dados))
                    porCor[cor] = dados = new Dados();
                var baseCaixa = CostaReguaVisual.Caixa(medida, p, chanfro);
                int inicio = dados.Vertices.Count;
                foreach (Vector3 v in baseCaixa.Pontos) dados.Vertices.Add(p + Vector3.Scale(v, medida));
                dados.UV.AddRange(baseCaixa.Uvs);
                foreach (int i in baseCaixa.Indices) dados.Indices.Add(inicio + i);
            }

            internal void Fechar(string nome)
            {
                foreach (var par in porCor)
                {
                    Dados dados = par.Value;
                    var mesh = new Mesh { name = nome };
                    mesh.SetVertices(dados.Vertices);
                    mesh.SetUVs(0, dados.UV);
                    mesh.SetTriangles(dados.Indices, 0);
                    mesh.RecalculateNormals();
                    mesh.UploadMeshData(true);
                    Transform t = arte.FinishedModel(pai, mesh, par.Key, HarborBlockout.Finish.Standard);
                    if (t.TryGetComponent<Renderer>(out var render))
                    {
                        render.shadowCastingMode = ShadowCastingMode.Off;
                        render.receiveShadows = !Application.isMobilePlatform;
                    }
                }
            }
        }
    }
}
