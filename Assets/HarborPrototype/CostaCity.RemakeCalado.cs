using System.Collections.Generic;
using UnityEngine;
using PisoCalado = CostaLivre.CostaAcousticScene.Floor;
using AcabamentoCalado = CostaLivre.HarborBlockout.Finish;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // Implantação relativa à avenida de Calado. Mantém os Cais, Mercado,
        // Garagem, Banco, rotas do Dia 21 e as coordenadas dos saves intactos.
        internal static Vector3 EntradaTerminalCalado => new(20.25f, 0f, Districts[RegiaoCalado].Center + 48.7f);
        internal static Vector3 PassagemTerminalCalado => new(23.5f, 0f, Districts[RegiaoCalado].Center + 55.5f);
        internal static Rect PatioTerminalCalado => new(5.2f, Districts[RegiaoCalado].Center + 46.6f, 38f, 5.6f);
        internal static Rect FaixaTerminalCalado => new(3.9f, Districts[RegiaoCalado].Center + 53.95f, 41f, 3.1f);
        internal static Rect AcessoOesteTerminalCalado => new(2.9f, Districts[RegiaoCalado].Center + 8.5f, 2.6f, 48.6f);
        internal static Rect AcessoLesteTerminalCalado => new(42.7f, Districts[RegiaoCalado].Center + 17.5f, 2.6f, 39.6f);

        internal BoxCollider ColisorPortaDoEntreposto { get; private set; }
        private Transform laminaPortaDoEntreposto;
        private float fracaoPortaVisivel = -1f;

        internal void ApresentarPortaDoEntreposto(float fracao,bool bloqueia)
        {
            if (ColisorPortaDoEntreposto == null || laminaPortaDoEntreposto == null) return;
            if (ColisorPortaDoEntreposto.enabled != bloqueia) ColisorPortaDoEntreposto.enabled = bloqueia;
            if (fracaoPortaVisivel == fracao) return;
            fracaoPortaVisivel = fracao;
            float altura = Mathf.Max(.042f,CostaPortaDoEntreposto.Altura*(1f-fracao));
            Vector3 centro = laminaPortaDoEntreposto.localPosition;
            centro.y = CostaPortaDoEntreposto.Altura - altura*.5f;
            laminaPortaDoEntreposto.localPosition = centro;
            laminaPortaDoEntreposto.localScale = new Vector3(CostaPortaDoEntreposto.Largura,altura,.103f);
        }

        private void MontarPortaDoEntreposto(float origem,Color tinta,Color batente)
        {
            const float x = CostaPortaDoEntreposto.X, h = CostaPortaDoEntreposto.Altura;
            const float largura = CostaPortaDoEntreposto.Largura;
            float z = origem + CostaPortaDoEntreposto.ZRelativo;
            var centro = new Vector3(x,h*.5f,z);
            laminaPortaDoEntreposto = art.Box("Terminal · lâmina da porta lateral",centro,new(largura,h,.103f),
                tinta,bake:false,finish:AcabamentoCalado.Metal).transform;
            var goleira = new GameObject("Terminal · bloqueio da porta lateral");
            goleira.transform.SetParent(root,false);
            goleira.transform.localPosition = centro;
            ColisorPortaDoEntreposto = goleira.AddComponent<BoxCollider>();
            ColisorPortaDoEntreposto.size = new(largura,h,.22f);
            // A rota de NPCs e o mapa conservam a fachada antiga, mesmo com a porta do jogador aberta.
            art.AddNavigationBox(centro,Quaternion.identity,new(largura,h,.32f),1);
            Footprints.Add(new Rect(x-largura*.5f,z-.11f,largura,.22f));
            art.BatchDecoration(new(x,h+.12f,z-.127f),new(largura+.2f,.16f,.12f),batente);
            art.BatchDecoration(new(x,h+.12f,z+.151f),new(largura+.2f,.16f,.12f),batente);
        }

        private IEnumerable<float> MontarRemakeCalado(CostaWorldBuildSlice fatia)
        {
            const float esquerda = 8f, direita = 39f, sul = 51.9f, norte = 62.7f;
            const float bocaSul = 53.95f, bocaNorte = 57.05f;
            float origem = Districts[RegiaoCalado].Center;
            var corPiso = new Color(.43f, .45f, .43f);
            var corPatio = new Color(.31f, .33f, .34f);
            var zinco = new Color(.61f, .67f, .66f);
            var chapa = new Color(.42f, .49f, .49f);
            var brise = new Color(.30f, .41f, .42f);
            var marinho = new Color(.067f, .16f, .19f);
            var marola = new Color(.14f, .40f, .39f);
            var ferrugem = new Color(.66f, .30f, .19f);
            var sinal = new Color(.96f, .73f, .31f);
            var difusor = new Color(.99f, .83f, .58f);

            Vector3 Em(float x, float y, float z) => new(x, y, origem + z);

            void Pavimento(Rect faixa, string nome, Color cor, PisoCalado piso, float y, string material)
            {
                // O piso largo divide-se em pedaços que o agrupador consegue
                // retirar de cena. A base física já é a laje de Calado.
                int partesX = Mathf.Max(1, Mathf.CeilToInt(faixa.width / 15f));
                int partesZ = Mathf.Max(1, Mathf.CeilToInt(faixa.height / 15f));
                float w = faixa.width / partesX, p = faixa.height / partesZ;
                for (int ix = 0; ix < partesX; ix++)
                    for (int iz = 0; iz < partesZ; iz++)
                    {
                        Vector3 pos = new(faixa.xMin + (ix + .5f) * w, y, faixa.yMin + (iz + .5f) * p);
                        art.MarkFootFloor(art.Box(nome, pos, new(w, .016f, p), cor,
                            surface: material, tiling: new(w / 2.8f, p / 2.8f)), piso);
                    }
            }

            void ParedeX(string nome, float x0, float x1, float z, float h, Color cor, float esp = .22f)
            {
                art.Box(nome, Em((x0 + x1) * .5f, h * .5f, z), new(x1 - x0, h, esp), cor, solid: true);
                Footprints.Add(new Rect(x0, origem + z - esp * .5f, x1 - x0, esp));
            }

            void ParedeZ(string nome, float x, float z0, float z1, float h, Color cor)
            {
                art.Box(nome, Em(x, h * .5f, (z0 + z1) * .5f), new(.22f, h, z1 - z0), cor, solid: true);
                Footprints.Add(new Rect(x - .11f, origem + z0, .22f, z1 - z0));
            }

            void Pinta(float x, float z, float w, float p, Color cor, bool leve = false) =>
                art.BatchDecoration(Em(x, .039f, z), new(w, .012f, p), cor, fine: leve);

            Pavimento(AcessoOesteTerminalCalado, "Calado · acesso do banco ao terminal", corPiso, PisoCalado.Stone, .014f, "ExposedPaving");
            Pavimento(AcessoLesteTerminalCalado, "Calado · passeio industrial da orla", corPiso, PisoCalado.Stone, .014f, "ExposedPaving");
            // Concreto de carga sem a malha quadriculada de calçadão. A
            // superfície descoberta responde à chuva; sob a cobertura fica seca.
            Pavimento(PatioTerminalCalado, "Calado · pátio pavimentado de manobra",
                corPatio, PisoCalado.Stone, .016f, "ConcretoExposto");
            if (fatia.Exhausted) { yield return .15f; fatia.BeginFrame(); }

            Pavimento(new Rect(esquerda, origem + sul, direita - esquerda, norte - sul),
                "Calado · piso coberto do entreposto", corPiso, PisoCalado.Stone, .019f, "Concrete");
            Pavimento(FaixaTerminalCalado, "Calado · travessia coberta e permeável", marola, PisoCalado.Stone, .026f, "Concrete");

            for (int i = 0; i < 4; i++)
            {
                float x = 10.5f + i * 7.3f;
                Pinta(x, 54.1f, 4.6f, .09f, sinal);
                Pinta(x, 56.9f, 4.6f, .09f, sinal);
                Pinta(x, 49.7f, .11f, 4.1f, sinal);
                Pinta(x + 4.85f, 49.7f, .11f, 4.1f, sinal);
                Pinta(x + 2.425f, 47.65f, 4.85f, .11f, sinal);
            }
            for (int i = 0; i < 10; i++)
            {
                Pinta(4.2f, 12.5f + i * 4.1f, .09f, 1.38f, Zinco, leve: true);
                if (i < 8) Pinta(43.9f, 20.1f + i * 4.1f, .09f, 1.38f, Zinco, leve: true);
            }
            if (fatia.Exhausted) { yield return .29f; fatia.BeginFrame(); }

            // Fachadas permeáveis: dois portais de 3,1 m e a boca de
            // carga na frente. Nenhum collider (nem teto) cruza a rota
            // no plano dos agentes. A física do pátio é a do bairro.
            ParedeX("Terminal · anteparo norte", esquerda, direita, norte, 4.78f, chapa);
            ParedeX("Terminal · fachada oeste", esquerda, 17.5f, sul, 4.56f, zinco);
            const float bocaPedestreEsquerda = CostaPortaDoEntreposto.X - CostaPortaDoEntreposto.Largura*.5f;
            const float bocaPedestreDireita = CostaPortaDoEntreposto.X + CostaPortaDoEntreposto.Largura*.5f;
            const float hDaPorta = CostaPortaDoEntreposto.Altura;
            ParedeX("Terminal · fachada leste", 23.0f, bocaPedestreEsquerda, sul, 4.56f, zinco);
            ParedeX("Terminal · fachada leste", bocaPedestreDireita, direita, sul, 4.56f, zinco);
            art.Box("Terminal · parede sobre a porta lateral", Em(CostaPortaDoEntreposto.X,(hDaPorta+4.56f)*.5f,sul),
                new(CostaPortaDoEntreposto.Largura,4.56f-hDaPorta,.22f),zinco,true);
            MontarPortaDoEntreposto(origem,marola,sinal);
            foreach (float x in new[] { esquerda, direita })
            {
                ParedeZ("Terminal · empena rasa", x, sul, bocaSul, 4.58f, chapa);
                ParedeZ("Terminal · empena profunda", x, bocaNorte, norte, 4.58f, chapa);
                art.BatchDecoration(Em(x, 3.0f, 55.5f), new(.26f, .20f, 3.4f), sinal);
                art.NeonTrim(Em(x, 2.88f, 55.5f), new(.21f, .07f, 2.55f), difusor);
            }
            if (fatia.Exhausted) { yield return .43f; fatia.BeginFrame(); }

            for (int i = 0; i < 4; i++)
            {
                float x = 11.875f + i * 7.75f;
                // Silhueta serrilhada típica dos galpões ventilados. Uma
                // claraboia opaca em cada dente evita materiais transparentes.
                float h = i % 2 == 0 ? 5.36f : 5.0f;
                art.TravessaLitoral(Em(x, h + .56f, sul - .51f), Em(x, h - .42f, 56.95f),
                    7.88f, .20f, i % 2 == 0 ? chapa : zinco);
                art.TravessaLitoral(Em(x, h - .42f, 56.92f), Em(x, h + .24f, norte + .38f),
                    7.88f, .20f, i % 2 == 0 ? zinco : chapa);
                art.BatchDecoration(Em(x, h - .61f, 56.28f), new(7.55f, .18f, .30f), marinho);
                art.NeonTrim(Em(x, h - .71f, 56.25f), new(5.74f, .07f, .13f), difusor);
                art.BatchDecoration(Em(x, 4.30f, sul - .17f), new(7.55f, .38f, .20f), marola);
                art.BatchDecoration(Em(x, 4.77f, sul - .22f), new(7.52f, .37f, .22f), brise);
                art.BatchDecoration(Em(x, 4.75f, sul - .34f), new(7.39f, .06f, .055f), sinal);
                for (int k = 0; k < (RuaLeve ? 3 : 6); k++)
                {
                    if ((i & 1) == 0)
                    {
                        float px = x + (k - (RuaLeve ? 1f : 2.5f)) * (RuaLeve ? 2.0f : 1.10f);
                        art.BatchDecoration(Em(px, 4.84f, sul - .356f), new(.10f, .32f, .07f), marinho,
                            fine: !RuaLeve);
                    }
                    else
                    {
                        // Alternar veneziana industrial com os montantes.
                        // O filete amarelo fica legível entre as réguas.
                        float py=RuaLeve?k switch { 0=>4.63f,1=>4.82f,_=>4.92f }:
                            k<3?4.615f+k*.045f:4.81f+(k-3)*.05f;
                        art.BatchDecoration(Em(x,py,sul-.356f),new(7.18f,.022f,.07f),marinho,fine:!RuaLeve);
                    }
                }
                if (fatia.Exhausted) { yield return .50f + i * .06f; fatia.BeginFrame(); }
            }

            // Mesas/estantes encostadas ao fundo, fora dos acessos. São
            // estáticas; nenhuma caixa móvel, luz em tempo real ou Update.
            for (int i = 0; i < 3; i++)
            {
                float x = 13.6f + i * 9.5f;
                art.Box("Terminal · estante de separação", Em(x, .58f, 61.0f), new(4.1f, 1.16f, 1.58f),
                    i == 1 ? ferrugem : marola, solid: true, surface: "Steel", tiling: new(1.8f, 1f));
                Footprints.Add(new Rect(x - 2.05f, origem + 60.21f, 4.1f, 1.58f));
                art.BatchDecoration(Em(x, 1.17f, 61.0f), new(4.16f, .12f, 1.65f), marinho);
                CargasNaEstante(x, i, RuaLeve);
            }
            if (fatia.Exhausted) { yield return .77f; fatia.BeginFrame(); }

            void CargasNaEstante(float x, int estante, bool leve)
            {
                // Em vez de caixas soltas idênticas, cargas industriais sobre
                // bases metálicas de transporte. O mesmo total de peças, nenhuma
                // colisão extra, e base de cada carga apoiada na estante.
                int total = leve ? 1 : 2;
                for (int k = 0; k < total; k++)
                {
                    float px = x + (leve ? 0f : (k - .5f) * 1.74f);
                    bool lataAlta = ((estante + k) & 1) == 0;
                    float altura = lataAlta ? .66f : .49f;
                    float largura = lataAlta ? .78f : .98f;
                    art.BatchDecoration(Em(px, 1.29f, 60.98f), new(1.17f, .12f, 1.09f),
                        lataAlta ? zinco : ferrugem);
                    art.BatchDecoration(Em(px, 1.35f + altura * .5f, 60.98f), new(largura, altura, .82f),
                        lataAlta ? ferrugem : zinco);
                }
            }

            // Pórtico de manutenção enclausurado num recuo a leste, não
            // palpita na avenida nem invade a passagem para o banco.
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? 37.12f : 41.12f;
                art.Box("Terminal · pé do pórtico", Em(x, .27f, 49.9f), new(.64f, .54f, .76f),
                    chapa, solid: true);
                art.Box("Terminal · montante do pórtico", Em(x, 2.18f, 49.9f), new(.32f, 4.36f, .38f),
                    ferrugem, solid: true, finish: AcabamentoCalado.Metal);
                art.BatchDecoration(Em(x, .78f, 49.65f), new(.40f, .22f, .05f), sinal);
            }
            art.BatchDecoration(Em(39.12f, 4.42f, 49.9f), new(4.76f, .36f, .46f), ferrugem);
            art.BatchDecoration(Em(39.12f, 4.16f, 49.9f), new(1.03f, .18f, .43f), marinho);
            art.BatchDecoration(Em(39.12f, 3.89f, 49.9f), new(.081f, .40f, .081f), chapa);
            art.NeonTrim(Em(39.12f, 4.18f, 49.61f), new(.59f, .06f, .09f), difusor);

            art.BatchDecoration(Em(20.24f, 3.52f, sul - .18f), new(5.72f, .57f, .22f), marinho);
            art.Sign("ENTREPOSTO CALADO", Em(20.24f, 3.57f, sul - .31f), .173f, LinenSign);
            art.Sign("PÁTIO 03", Em(32.45f, 3.38f, sul - .147f), .119f, marinho);
            art.Sign("PASSAGEM DA ORLA", Em(esquerda - .18f, 3.37f, 55.5f), .110f, LinenSign, 90f);
            art.Sign("SAÍDA · MERCADO", Em(direita + .18f, 3.37f, 55.5f), .110f, LinenSign, 270f);
            yield return 1f;
        }
    }
}
