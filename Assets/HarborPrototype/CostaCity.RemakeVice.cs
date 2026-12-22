using System.Collections.Generic;
using UnityEngine;
using Piso = CostaLivre.CostaAcousticScene.Floor;
using Acabamento = CostaLivre.HarborBlockout.Finish;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        private const int DistritoDoResort = 2;
        private static float EixoDoResortVice => Districts[DistritoDoResort].Center;
        internal static Rect AreaResortVice => new(-13.8f, EixoDoResortVice + 48.35f, 48.1f, 14.05f);
        internal static Rect ConexaoParqueResortVice => new(30.8f, EixoDoResortVice + 52.45f, 11.9f, 2.8f);
        internal static Vector3 EntradaResortVice => new(19.85f, 0f, EixoDoResortVice + 49.2f);
        internal static Vector3 PlacaParaPostalVice => new(-7.35f,3.16f,EixoDoResortVice+52.54f);
        private static Rect EntradaSulResortVice => new(18.15f, EixoDoResortVice + 45.8f, 3.4f, 4.35f);

        private IEnumerable<float> MontarRemakeVice(CostaWorldBuildSlice fatia)
        {
            // Atrás dos blocos de Costa Rosa, dentro do chão existente. A entrada sul
            // atravessa o vão entre banco e bloco leste; a lateral liga à trilha
            // do Parque das Fitas. O anel permite cruzar o resort sem atalhos
            // por cima da piscina, e nenhuma das frentes toca a avenida.
            Rect deck = AreaResortVice;
            Color pedra = new(.87f, .82f, .72f);
            Color marfim = new(.95f, .90f, .78f);
            Color madeira = new(.38f, .235f, .155f);
            Color madeiraClara = new(.61f, .44f, .27f);
            // O mapa já tem a cor das réguas. Na superfície texturizada a
            // tinta suave varia só a temperatura (não escurece cinco faixas).
            Color deckEscuro = Color.Lerp(Color.white, madeira, .28f);
            Color deckClaro = Color.Lerp(Color.white, madeiraClara, .28f);
            Color coral = new(.92f, .49f, .47f);
            Color azul = new(.12f, .48f, .58f);
            Color piscina = new(.13f, .60f, .67f);
            Color espelho = new(.37f, .75f, .77f);
            Color metal = new(.17f, .24f, .27f);

            Assentar(EntradaSulResortVice, pedra, false);
            Assentar(ConexaoParqueResortVice, pedra, false);
            for (int i = 0; i < 5; i++)
            {
                float passo = deck.width / 5f;
                Assentar(new Rect(deck.xMin + passo * i, deck.yMin, passo, deck.height),
                    (i & 1) == 0 ? deckClaro : deckEscuro, true);
                // Linha de latão embutida só na borda sul, sem obstáculo.
                Enfeite(deck.xMin + passo * (i + .5f), .029f, 49.05f, passo - .04f, .012f, .07f, Brass);
                if (fatia.Exhausted) { yield return .06f + .025f * i; fatia.BeginFrame(); }
            }
            yield return .20f;
            fatia.BeginFrame();

            // Espelho ornamental raso (não é uma área de natação nem estende a
            // água jogável). A borda contínua é física, o solo segue à cota
            // original. A lâmina não cria um segundo chão nem um novo oceano.
            const float piscinaX = 8.6f, piscinaZ = 56f, larguraPiscina = 18.4f, fundoPiscina = 7.3f;
            const float borda = .40f, altura = .76f;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float pz = piscinaZ + lado * (fundoPiscina - borda) * .5f;
                float px = piscinaX + lado * (larguraPiscina - borda) * .5f;
                Solido("Mureta do espelho d’água", piscinaX, altura * .5f, pz,
                    larguraPiscina, altura, borda, pedra);
                Solido("Mureta do espelho d’água", px, altura * .5f, piscinaZ,
                    borda, altura, fundoPiscina - 2f * borda, pedra);
                Enfeite(piscinaX, altura + .018f, pz, larguraPiscina, .036f, borda + .06f, marfim);
                Enfeite(px, altura + .018f, piscinaZ, borda + .06f, .036f, fundoPiscina - 2f * borda, marfim);
                Enfeite(piscinaX, .45f, pz - lado * .206f, larguraPiscina - 2f * borda, .17f, .02f, azul);
                Enfeite(px - lado * .206f, .45f, piscinaZ, .02f, .17f, fundoPiscina - 2f * borda, azul);
            }
            // Acabamento opaco de vidro usado no chafariz, sem transparência
            // ordenada ou reflection probe exclusivo. Reflexos apenas estáticos.
            art.LaminaDePiscina(Pos(piscinaX, .508f, piscinaZ),
                new(larguraPiscina - 2f * borda, .023f, fundoPiscina - 2f * borda), piscina);
            if (!RuaLeve)
                for (int i = 0; i < 6; i++)
                    Enfeite(piscinaX - 6.7f + i * 2.55f, .521f, piscinaZ + (i % 3 - 1) * 1.45f,
                        1.06f + .29f * (i % 2), .006f, .028f, espelho, fino: true);
            yield return .36f;
            fatia.BeginFrame();

            // Resort Nácar: um pavilhão de sombras, uma peça de azulejaria de
            // cada lado e a folga da varanda voltada para o mar. A galeria é
            // aberta; pilares, bancos e painéis têm colisão só onde ocupam piso.
            for (int j = 0; j < 2; j++)
            {
                float x = j == 0 ? -7.35f : 26.10f;
                for (int lado = -1; lado <= 1; lado += 2)
                    for (int fundo = -1; fundo <= 1; fundo += 2)
                    {
                        float px = x + lado * 4.04f, pz = 56.3f + fundo * 3.27f;
                        Solido("Pilar da galeria Nácar", px, 1.61f, pz, .24f, 3.22f, .24f, pedra);
                        Enfeite(px, .29f, pz, .37f, .54f, .37f, marfim);
                    }
                Solido("Cobertura da galeria Nácar", x, 3.28f, 56.3f, 8.94f, .26f, 7.31f, marfim);
                Enfeite(x, 3.42f, 56.3f, 8.32f, .13f, 6.97f, coral);
                Enfeite(x, 3.54f, 56.3f, 7.95f, .16f, 6.4f, pedra);
                // Testeira de madeira cobre toda a altura das letras; a
                // assinatura luminosa passa por baixo e não divide o nome.
                Enfeite(x, 3.13f, 52.66f, 8.91f, .32f, .19f, madeira);
                art.NeonTrim(Pos(x, 2.982f, 52.55f), new(5.9f, .035f, .023f), j == 0 ? NeonPink : NeonGold);
                art.MarcarAbrigo(Pos(x, 3.26f, 56.3f), 8.82f, 7.1f);

                // Vazio longitudinal em cada pavilhão, com banco voltado ao
                // espelho e espaço livre para retornar ao passeio.
                Solido("Banco da galeria", x, .234f, 58.53f, 4.9f, .468f, .69f, pedra);
                Enfeite(x, .49f, 58.53f, 4.94f, .052f, .74f, madeiraClara);
                Solido("Painel azulejado do resort", x, .95f, 59.52f, 4.22f, 1.9f, .21f, marfim);
                PainelDoNacar(x, j == 0);
                Footprints.Add(new Rect(x - 4.47f, EixoDoResortVice + 52.64f, 8.94f, 7.31f));
                if (fatia.Exhausted) { yield return .46f + .12f * j; fatia.BeginFrame(); }
            }
            yield return .66f;
            fatia.BeginFrame();

            // Frente recuada para não interromper a entrada sul. A mobília
            // baixa não invade a alameda central de 3,4 m ou o retorno norte.
            for (int j = 0; j < 2; j++)
            {
                float x = j == 0 ? -11.9f : 31.95f, z = j == 0 ? 61.15f : 59.9f;
                Solido("Jardineira do mirante", x, .235f, z, 2.28f, .47f, 1.34f, pedra);
                Enfeite(x, .48f, z, 2.10f, .038f, 1.13f, Musgo);
                art.Restinga(Pos(x - .5f, .50f, z), j + 1);
                art.Restinga(Pos(x + .5f, .50f, z), j + 4);
            }
            Palm(Pos(-11.9f, .49f, 61.15f), litoral: true, giroDaCopa: 24f, porteDaCopa: .77f);
            Palm(Pos(31.95f, .49f, 59.9f), litoral: true, giroDaCopa: 52f, porteDaCopa: .76f);
            // Um único poste usa os mesmos limites de distância, sombras e
            // orçamento noturno do resto do mapa; as sancas não criam luzes.
            Lamp(Pos(31.98f, 0f, 61.0f), Vector3.left);
            art.Sign("RESORT NÁCAR", PlacaParaPostalVice, .285f, LinenSign);
            art.Sign("GALERIA DO MAR", Pos(26.10f, 3.16f, 52.54f), .238f, LinenSign);
            Enfeite(8.6f, .028f, 60.95f, 17.8f, .014f, .073f, metal);
            yield return 1f;

            void PainelDoNacar(float x, bool oeste)
            {
                // Dois murais companheiros: sol e onda espelhados, como se
                // a maré subisse de cada lado da galeria. Mesmos sete relevos.
                float lado = oeste ? 1f : -1f;
                for (int faixa = -2; faixa <= 2; faixa++)
                {
                    float altura = .26f + (faixa == 1 ? .17f : faixa == 2 ? .30f : 0f);
                    Enfeite(x + faixa * .69f * lado, .45f + altura * .5f, 59.40f,
                        .66f, altura, .031f, (faixa & 1) == 0 ? azul : espelho);
                }
                Enfeite(x - .70f * lado, 1.32f, 59.40f, .72f, .32f, .031f, coral);
                Enfeite(x - .70f * lado, 1.58f, 59.40f, .44f, .20f, .031f, coral);
            }

            Vector3 Pos(float x, float y, float z) => new(x, y, EixoDoResortVice + z);

            void Assentar(Rect plano, Color cor, bool madeiraDoDeck)
            {
                var peca = art.Box(madeiraDoDeck ? "Deck do Resort Nácar" : "Acesso ao Resort Nácar",
                    new(plano.center.x, madeiraDoDeck ? .012f : .016f, plano.center.y),
                    new(plano.width, .024f, plano.height), cor, false,
                    madeiraDoDeck ? "CaisMadeiraExposta" : "ExposedPaving", new(plano.width * .44f, plano.height * .56f));
                art.MarkFootFloor(peca, madeiraDoDeck ? Piso.Wood : Piso.Stone);
            }

            void Solido(string nome, float x, float y, float z, float w, float h, float d, Color cor) =>
                art.Box(nome, Pos(x, y, z), new(w, h, d), cor, true);

            void Enfeite(float x, float y, float z, float w, float h, float d, Color cor, bool fino = false) =>
                art.BatchDecoration(Pos(x, y, z), new(w, h, d), cor, fine: fino);
        }
    }
}
