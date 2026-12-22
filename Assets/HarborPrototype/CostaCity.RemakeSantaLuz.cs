using System.Collections.Generic;
using UnityEngine;
using PisoMorro = CostaLivre.CostaAcousticScene.Floor;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // O bairro ocupa asfalto que já existia ao sul da cidade. Nada aqui
        // desloca a malha do cais, a rodovia, endereços ou IDs de missões.
        internal static Rect AreaMorroDaMare => Rect.MinMaxRect(-141f, CostaPlantaAltoDaMare.Sul, -52f, 7f);
        internal static Rect AreaDaQuadraDoMorro => new(-112f, -32f, 32f, 19f);
        internal static Vector3 EntradaMorroDaMare => new(-96f, 0, 4.15f);
        internal static Vector3 QuadraDoMorroDaMare => new(-96f, .032f, -22.5f);
        private const float MorroOeste = -138f, MorroLeste = -54f;
        private const float VielaOesteMorro = -119f, VielaLesteMorro = -75f;
        private const float LarguraVielaMorro = 4f, ComprimentoRampaMorro = 4.2f;
        private const int AreaNaoCaminhavelMorro = 1; // Not Walkable
        private static readonly float[] EixosDasCasasDoMorro = { -133f, -125f, -109f, -99f, -90f, -81f, -66f, -58f };
        private static readonly float[] TerracosDoMorro = { 0, 1.20f, 2.70f, 4.20f };
        private static readonly Color RevestimentoDaEncosta = new(.43f, .36f, .29f);
        private static readonly Color RebocoDoMorro = new(.66f, .59f, .49f);
        private static readonly Color PedraDoMorro = new(.50f, .47f, .43f);
        private static readonly Color FerroDoMorro = new(.16f, .22f, .24f);
        private static readonly Color TerracotaDoMorro = new(.58f, .31f, .22f);
        private static readonly Color AzulDaQuadra = new(.10f, .34f, .53f);
        private static readonly Color VerdeDaQuadra = new(.17f, .39f, .34f);
        private static readonly Color TintaDaQuadra = new(.94f, .87f, .67f);
        private static readonly Color[] CasasDoMorro =
        {
            new(.68f, .35f, .25f), new(.72f, .53f, .33f), new(.31f, .55f, .53f),
            new(.65f, .43f, .51f), new(.71f, .66f, .51f), new(.39f, .52f, .66f)
        };

        private IEnumerable<float> MontarRemakeSantaLuz(CostaWorldBuildSlice fatia)
        {
            bool leve = RuaLeve || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ||
                HarborGraphics.PerfilLeveDoLauncher;
            float passo = 0f;
            MontarAcessoDoMorro();
            var placaMoto = new Vector3(-72.7f, 1.45f, 1.4f);
            var amareloMoto = new Color(.97f, .70f, .29f);
            art.BatchDecoration(placaMoto + Vector3.down * .61f, new Vector3(.10f, 1.68f, .10f), FerroDoMorro);
            art.BatchDecoration(placaMoto, new Vector3(2.12f, .43f, .075f), FerroDoMorro);
            art.Sign("MOTOTÁXI", placaMoto + Vector3.forward * .045f, .17f, amareloMoto, 180f);
            // Marcas nos patamares de encontro, planas e sem colisores. A
            // mais alta está após o fim da última rampa, não sobre a inclinação.
            foreach(Vector3 ponto in new[]{new Vector3(-75f,.016f,-4f),
                new Vector3(-75f,7.266f,-72.3f)})
            {
                for(int lado=-1;lado<=1;lado+=2)
                {
                    art.BatchDecoration(ponto+new Vector3(lado*1.42f,0f,0f),
                        new(.10f,.014f,2.22f),amareloMoto);
                    art.BatchDecoration(ponto+new Vector3(lado*1.18f,0f,1.06f),
                        new(.56f,.014f,.10f),amareloMoto);
                }
            }
            if (fatia.Exhausted) { yield return .10f; fatia.BeginFrame(); }
            foreach (float parte in MontarQuadraDoMorro(fatia, leve)) yield return parte;
            if (fatia.Exhausted) { yield return .20f; fatia.BeginFrame(); }

            for (int nivel = 0; nivel < TerracosDoMorro.Length - 1; nivel++)
            {
                float frente = -33f - nivel * 9f, fundo = frente - 9f;
                float baixo = TerracosDoMorro[nivel], alto = TerracosDoMorro[nivel + 1];
                PisoDoTerraco(MorroOeste, VielaOesteMorro - 2f, frente, fundo, alto);
                PisoDoTerraco(VielaOesteMorro + 2f, VielaLesteMorro - 2f, frente, fundo, alto);
                PisoDoTerraco(VielaLesteMorro + 2f, MorroLeste, frente, fundo, alto);
                PassagemDoMorro(VielaOesteMorro, frente, fundo, baixo, alto, escadaria: true);
                PassagemDoMorro(VielaLesteMorro, frente, fundo, baixo, alto, escadaria: false);
                if (fatia.Exhausted) { yield return .25f + nivel * .20f; fatia.BeginFrame(); }
                for (int i = 0; i < EixosDasCasasDoMorro.Length; i++)
                {
                    // Intervalo em frente às portas no patamar: nunca colocar
                    // fachada na chegada das rampas ou no eixo das vielas.
                    float x = EixosDasCasasDoMorro[i];
                    CasaDoMorro(new Vector3(x, alto, frente - 7.18f), nivel * 8 + i, 1, leve);
                    passo = .27f + nivel * .20f + i * .021f;
                    if (fatia.Exhausted) { yield return passo; fatia.BeginFrame(); }
                }

                // Muretas dianteiras nas bordas altas do patamar. As duas
                // vielas ficam abertas, sem mureta no eixo de subida.
                GuardaDoMorro(MorroOeste + .35f, VielaOesteMorro - 2.06f, alto, frente - .19f);
                GuardaDoMorro(VielaOesteMorro + 2.06f, VielaLesteMorro - 2.06f, alto, frente - .19f);
                GuardaDoMorro(VielaLesteMorro + 2.06f, MorroLeste - .35f, alto, frente - .19f);
            }
            GuardasComDuasSaidasDoAlto(MorroOeste + .24f, MorroLeste - .24f, TerracosDoMorro[3], -59.8f);
            if (fatia.Exhausted) { yield return .83f; fatia.BeginFrame(); }
            foreach (float fracao in MontarAltoDaMare(fatia, leve))
                yield return .83f + fracao * .035f;

            // Ruas baixas abraçam a quadra dos lados e mantêm a saída
            // perpendicular para a cidade sempre no mesmo nível do chão.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = lado < 0 ? -131f : -60f;
                for (int i = 0; i < 3; i++)
                {
                    CasaDoMorro(new Vector3(x + (i == 1 ? lado * 1.15f : 0), 0, -8.4f - i * 8.6f),
                        (lado < 0 ? 24 : 27) + i, 1, leve);
                    if (fatia.Exhausted) { yield return .87f + i * .012f + (lado > 0 ? .048f : 0f); fatia.BeginFrame(); }
                }
            }
            MontarPracaDoMorro(leve);
            MontarVarandaDaQuadra(leve);
            yield return 1f;
        }

        private void MontarAcessoDoMorro()
        {
            // O acessível entronca no chão original; marcação e mosaicos
            // são malhas agrupadas e não simulam superfícies/colliders novos.
            for (int i = 0; i < 6; i++)
            {
                float z = 5.9f - i * 3.05f;
                art.PisoLiso(-96f, z, 4.8f, 3.05f, PedraDoMorro);
                for (int lado = -1; lado <= 1; lado += 2)
                    art.PisoLiso(-96f + lado * 2.32f, z, .12f, 3.01f, RebocoDoMorro);
            }
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = -96f + lado * 3.05f;
                VolumesDoMorro("Pilar do portal do morro", new Vector3(x, 1.61f, 4.0f),
                    new Vector3(.37f, 3.22f, .44f), TerracotaDoMorro);
                art.BatchDecoration(new Vector3(x, 2.93f, 3.75f), new Vector3(.25f, .22f, .15f), TintaDaQuadra);
            }
            art.BatchDecoration(new Vector3(-96f, 3.18f, 4f), new Vector3(6.47f, .61f, .36f), FerroDoMorro);
            art.Sign("MORRO DA MARÉ", new Vector3(-96f, 3.18f, 4.19f), .245f, TintaDaQuadra, 180f);
            art.Sign("CIRCUITO A PÉ", new Vector3(-96f, 2.87f, 4.19f), .122f, TintaDaQuadra, 180f);
        }

        private void PisoDoTerraco(float esquerda, float direita, float frente, float fundo, float altura)
        {
            Vector3 centro = new((esquerda + direita) * .5f, (altura - .12f) * .5f, (frente + fundo) * .5f);
            Vector3 tamanho = new(direita - esquerda, altura + .12f, frente - fundo);
            GameObject piso = art.Box("Patamar de contenção · Morro", centro, tamanho,
                RevestimentoDaEncosta, true, "Concrete", new Vector2(5, 2), bake: false);
            art.AddNavigationBox(centro, Quaternion.identity, tamanho);
            art.MarkFootFloor(piso, PisoMorro.Stone);
            art.BatchDecoration(new Vector3(centro.x, altura - .027f, centro.z),
                new Vector3(tamanho.x - .012f, .067f, tamanho.z - .024f), PedraDoMorro);
            art.BatchDecoration(new Vector3(centro.x, altura - .28f, frente + .018f),
                new Vector3(tamanho.x, .11f, .041f), RebocoDoMorro);
        }

        private void PassagemDoMorro(float x, float frente, float fundo, float baixo, float alto, bool escadaria,
            float comprimentoRampa = ComprimentoRampaMorro)
        {
            float topo = frente - comprimentoRampa;
            float delta = alto - baixo;
            var direcao = Quaternion.Euler(Mathf.Atan2(delta, comprimentoRampa) * Mathf.Rad2Deg, 0, 0);
            float comprimento = Mathf.Sqrt(comprimentoRampa * comprimentoRampa + delta * delta);
            Vector3 meio = new(x, (alto + baixo) * .5f, (topo + frente) * .5f);
            Vector3 tamanho = new(LarguraVielaMorro - .02f, .25f, comprimento + .064f);
            Vector3 centro = meio - direcao * Vector3.up * (.5f * tamanho.y);
            GameObject rampa = art.Box(escadaria ? "Colisão contínua da escadaria" : "Rampa acessível da comunidade",
                centro, tamanho, escadaria ? RevestimentoDaEncosta : PedraDoMorro, true,
                "Concrete", new Vector2(2, 2), bake: false);
            rampa.transform.rotation = direcao;
            art.AddNavigationBox(centro, direcao, tamanho);
            art.MarkFootFloor(rampa, PisoMorro.Stone);

            // A renderização tem degraus e as sondas usam o mesmo plano
            // contínuo da rampa: sem travar a cápsula nem o NavMesh por degrau.
            if (escadaria)
            {
                const int degraus = 9;
                for (int i = 0; i < degraus; i++)
                {
                    float z = frente - (i + .5f) * comprimentoRampa / degraus;
                    float y = baixo + delta * ((i + 1f) / degraus);
                    art.BatchDecoration(new Vector3(x, y - .103f, z),
                        new Vector3(LarguraVielaMorro - .24f, .206f, comprimentoRampa / degraus + .007f),
                        i == 0 || i == degraus - 1 ? RebocoDoMorro : PedraDoMorro);
                    // Nariz claro no degrau, com azulejo azul nas chegadas.
                    // É pintura plana: a inclinação física permanece a mesma.
                    art.MosaicoUrbano(new(x, y + .008f, z + comprimentoRampa / degraus * .32f),
                        LarguraVielaMorro - .68f, .075f,
                        i == 0 || i == degraus - 1 ? AzulDaQuadra : TintaDaQuadra);
                }
            }
            else
            {
                // Contraste no primeiro e no último metro sem apagar a rampa.
                for (int i = 0; i < 2; i++)
                {
                    float t = i == 0 ? .12f : .88f;
                    var faixa = art.Box("Faixa de chegada da rampa",
                        new Vector3(x, baixo + delta * t + .025f, frente - comprimentoRampa * t),
                        new Vector3(LarguraVielaMorro - .48f, .028f, .105f), TintaDaQuadra);
                    faixa.transform.rotation = direcao;
                }
            }
            // A planície no fim de cada rampa é do mesmo nível que todo o
            // patamar; isso permite virar entre as casas sem saltar.
            PisoDoTerraco(x - LarguraVielaMorro * .5f, x + LarguraVielaMorro * .5f,
                topo + .035f, fundo, alto);
        }

        private void GuardaDoMorro(float esquerda, float direita, float baseY, float z)
        {
            float largura = direita - esquerda;
            float x = (esquerda + direita) * .5f;
            VolumesDoMorro("Mureta dos patamares", new Vector3(x, baseY + .36f, z),
                new Vector3(largura, .72f, .23f), RevestimentoDaEncosta);
            art.BatchDecoration(new Vector3(x, baseY + .74f, z), new Vector3(largura, .055f, .32f), RebocoDoMorro);
        }

        private void CasaDoMorro(Vector3 pe, int indice, int frente, bool leve)
        {
            float largura = 5.45f + (indice % 3) * .35f;
            float fundo = 3.39f + (indice % 2) * .26f;
            float altura = 2.64f + indice % 3 * .19f;
            Color cor = CasasDoMorro[(indice * 7 + indice / 3) % CasasDoMorro.Length];
            bool telhaDeBarro = (indice & 3) == 2;
            Color telhado = telhaDeBarro ? TerracotaDoMorro : Zinco;
            bool puxadinho = (indice % 4) is 1 or 2;
            VolumesDoMorro("Casa térrea · Morro da Maré", pe + Vector3.up * altura * .5f,
                new Vector3(largura, altura, fundo), cor, indice % 3 == 0 ? "TijoloDaOrla" : null);
            Footprints.Add(new Rect(pe.x - largura * .5f, pe.z - fundo * .5f, largura, fundo));

            // Painel de argamassa, janela/requadro e porta marcam uma
            // composição própria em cada casa sem recorrer ao material de vidro caro.
            float cara = pe.z + frente * (fundo * .5f + .028f);
            float portaX = pe.x + (indice % 2 == 0 ? -.29f : .28f) * largura;
            Color porta= CostaPlantaAltoDaMare.PortaDaCasaBaixa(indice) switch
            {
                1 => TerracotaDoMorro, 2 => AzulDaQuadra, 3 => PedraDoMorro,
                _ => FerroDoMorro
            };
            art.BatchDecoration(new Vector3(portaX, pe.y + .99f, cara),
                new Vector3(.91f, 1.94f, .081f), porta);
            art.BatchDecoration(new Vector3(portaX, pe.y + 2.01f, cara),
                new Vector3(1.20f, .18f, .24f), RebocoDoMorro);
            for (int j = 0; j < 2; j++)
            {
                float xx = portaX < pe.x ? pe.x + j * 1.34f : pe.x - j * 1.34f;
                JanelaDoMorro(new Vector3(xx, pe.y + 1.56f, cara), frente, leve,
                    CostaPlantaAltoDaMare.JanelaDaCasaBaixa(indice,j));
            }
            if ((indice % 5) == 3)
                art.BatchDecoration(new Vector3(pe.x - .35f, pe.y + 2.21f, cara + frente * .28f),
                    new Vector3(largura * .64f, .12f, .70f), TerracotaDoMorro);
            // O beiral protege a frente; a laje do puxadinho reaproveita a outra cobertura do bairro.
            var centroDoBeiral=pe+new Vector3(0f,altura+.04f,frente*.12f);
            var medidaDoBeiral=new Vector3(largura+.34f,.17f,fundo+.38f);
            // O zinco do Morro baixo recebe a mesma malha frisada já
            // compartilhada pelo Alto. Não aumenta o volume nem o colisor.
            if(!leve&&!telhaDeBarro)art.ChapaFrisadaDaMare(centroDoBeiral,medidaDoBeiral,telhado);
            else art.BatchDecoration(centroDoBeiral,medidaDoBeiral,telhado);

            if (puxadinho)
            {
                float dx = (indice % 2 == 0 ? -.17f : .17f) * largura;
                Vector3 alto = pe + new Vector3(dx, altura - .02f, -.18f);
                float medida = largura * .66f;
                VolumesDoMorro("Puxadinho sobre a laje", alto + Vector3.up * 1.03f,
                    new Vector3(medida, 2.06f, fundo * .84f), CasasDoMorro[(indice + 2) % CasasDoMorro.Length],
                    indice % 3 == 0 ? "TijoloDaOrla" : null);
                var centroDoPuxadinho=alto+Vector3.up*2.14f;
                var medidaDoPuxadinho=new Vector3(medida+.3f,.21f,fundo*.84f+.26f);
                if(!leve&&telhaDeBarro)art.ChapaFrisadaDaMare(centroDoPuxadinho,medidaDoPuxadinho,Zinco);
                else art.BatchDecoration(centroDoPuxadinho,medidaDoPuxadinho,telhaDeBarro?Zinco:TerracotaDoMorro);
                JanelaDoMorro(alto+new Vector3(-.32f,1.23f,frente*(fundo*.42f+.047f)),frente,leve,
                    CostaPlantaAltoDaMare.JanelaDaCasaBaixa(indice,2));
                if (indice % 3 == 0)
                    art.Cisterna(alto + new Vector3(.66f, 2.25f, -.31f), .74f, AzulDaQuadra);
            }
            else if (indice % 3 == 0)
                art.Cisterna(pe + new Vector3(-1.22f, altura + .13f, -.37f), .8f, AzulDaQuadra);
            else if (!leve && indice % 3 == 1)
            {
                Vector3 linha = pe + new Vector3(.31f, altura + .82f, -1.05f);
                art.BatchDecoration(linha, new Vector3(2.32f, .046f, .042f), FerroDoMorro, fine: true);
                for (int j = -1; j <= 1; j++)
                {
                    Color pano = j == 0 ? Terracotta : j < 0 ? LinenSign : Turquoise;
                    art.BatchDecoration(linha + new Vector3(j * .72f, -.265f, .013f),
                        new Vector3(.46f, .53f, .021f), pano, HarborBlockout.Finish.Tecido, fine: true);
                }
            }
        }

        private void JanelaDoMorro(Vector3 vidro, int frente, bool leve, int estilo=0)
        {
            Color moldura=estilo==1?CalDaLaje:estilo==2?Zinco:RebocoDoMorro;
            art.BatchDecoration(vidro, new Vector3(1.01f, .91f, .10f), moldura);
            art.BatchDecoration(vidro + Vector3.forward * (.058f * frente),
                new Vector3(.79f, .70f, .046f), FerroDoMorro);
            art.BatchDecoration(vidro + new Vector3(0, -.43f, .086f * frente),
                new Vector3(1.09f, .13f, .21f), PedraDoMorro);
            if (!leve)
                for (int i = -1; i <= 1; i++)
                {
                    var p=CostaPlantaAltoDaMare.GradeDaJanela(estilo,i);
                    art.BatchDecoration(vidro + new Vector3(p.X,p.Y,frente*.088f),
                        new Vector3(p.Largura,p.Altura,.047f),Zinco,fine:true);
                }
        }

        private IEnumerable<float> MontarQuadraDoMorro(CostaWorldBuildSlice fatia, bool leve)
        {
            Vector3 c = QuadraDoMorroDaMare;
            Rect area = AreaDaQuadraDoMorro;
            // Elevação de três centímetros, sem degrau para entrar no jogo.
            var quadra = art.Box("Piso físico · Quadra da Maré", new Vector3(c.x, -.065f, c.z),
                new Vector3(area.width, .194f, area.height), AzulDaQuadra, true);
            art.MarkFootFloor(quadra, PisoMorro.Stone);
            art.BatchDecoration(new Vector3(c.x, c.y + .009f, c.z), new Vector3(27.1f, .017f, 15.1f), VerdeDaQuadra);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                TracoDaQuadra(c + new Vector3(0, 0, lado * 7.3f), 26.6f, 0);
                TracoDaQuadra(c + new Vector3(lado * 13.3f, 0, 0), 14.6f, 90f);
                TracoDaQuadra(c + new Vector3(lado * 9.5f, 0, 0), 6.7f, 90f);
                for (int z = -1; z <= 1; z += 2)
                    TracoDaQuadra(c + new Vector3(lado * 11.4f, 0, z * 3.35f), 3.8f, 0);
                GolDoMorro(c + Vector3.right * (lado * 13.4f), lado, leve);
                CestaDoMorro(c + Vector3.right * (lado * 14.6f), lado);
                if (fatia.Exhausted) { yield return lado < 0 ? .12f : .14f; fatia.BeginFrame(); }
            }
            TracoDaQuadra(c, 14.6f, 90f);
            const int tracos = 24;
            float passo = 2f * Mathf.PI / tracos, raio = 2.32f;
            for (int i = 0; i < tracos; i++)
            {
                float t = (i + .5f) * passo;
                TracoDaQuadra(c + new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * (raio * Mathf.Cos(passo * .5f)),
                    2f * raio * Mathf.Sin(passo * .5f) + .015f, 90f - t * Mathf.Rad2Deg);
                if ((i & 7) == 7 && fatia.Exhausted) { yield return .15f + i * .001f; fatia.BeginFrame(); }
            }
            // O alambrado é sinalizado, mas mantém as duas laterais abertas
            // para chegar à arquibancada e às vielas sem saltar sobre uma parede.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = c.x + lado * 15.85f;
                for (int i = 0; i < 5; i++)
                {
                    float z = c.z - 8.94f + i * 4.47f;
                    VolumesDoMorro("Poste da quadra da Maré", new Vector3(x, .89f, z),
                        new Vector3(.092f, 1.78f, .112f), FerroDoMorro);
                }
                for (int j = 0; j < 3; j++)
                    VolumesDoMorro("Travessa do alambrado da quadra", new Vector3(x, .24f + j * .68f, c.z),
                        new Vector3(.12f, .102f, 17.86f), FerroDoMorro);
                if (!leve)
                    for (int i = 0; i < 37; i++)
                        art.BatchDecoration(new Vector3(x, .88f, c.z - 8.65f + i * .48f),
                            new Vector3(.025f, 1.26f, .024f), Zinco, fine: true);
                if (fatia.Exhausted) { yield return lado < 0 ? .18f : .19f; fatia.BeginFrame(); }
            }
        }

        // Tabelas e aros são decoração sem colisores novos: o desafio usa
        // o minijogo de lances livres, não simula uma bola física.
        private void CestaDoMorro(Vector3 suporte, int lado)
        {
            Color branco = new(.93f, .91f, .84f), laranja = new(.90f, .36f, .12f);
            art.BatchDecoration(suporte + Vector3.up * 2.08f,
                new Vector3(.16f, 4.16f, .16f), FerroDoMorro);
            art.BatchDecoration(suporte + new Vector3(0, 3.45f, 0),
                new Vector3(.12f, 1.05f, 1.75f), branco);
            // Retângulo de mira voltado para dentro da quadra e suporte
            // engastado entre a tabela e o aro. Reutilizam a cor do aro.
            for (int borda = -1; borda <= 1; borda += 2)
            {
                art.BatchDecoration(suporte + new Vector3(-lado * .068f, 3.39f + borda * .205f, 0),
                    new Vector3(.019f, .038f, .66f), laranja);
                art.BatchDecoration(suporte + new Vector3(-lado * .068f, 3.39f, borda * .311f),
                    new Vector3(.019f, .372f, .038f), laranja);
            }
            art.BatchDecoration(suporte + new Vector3(-lado * .126f, 3.05f, 0),
                new Vector3(.162f, .072f, .084f), laranja);
            Vector3 centro = suporte + new Vector3(-lado * .44f, 3.05f, 0);
            const int partes = 12;
            for (int i = 0; i < partes; i++)
            {
                float a = i * 2f * Mathf.PI / partes;
                art.BatchDecoration(centro + new Vector3(Mathf.Cos(a) * .24f, 0, Mathf.Sin(a) * .24f),
                    new Vector3(.075f, .07f, .075f), laranja, fine: true);
            }
        }

        private void TracoDaQuadra(Vector3 p, float extensao, float angulo)
        {
            var linha = art.Box("Demarcação da quadra da Maré", p + Vector3.up * .043f,
                new Vector3(extensao, .012f, .105f), TintaDaQuadra);
            linha.transform.rotation = Quaternion.Euler(0, angulo, 0);
        }

        private void GolDoMorro(Vector3 boca, int sentido, bool leve)
        {
            for (int lado = -1; lado <= 1; lado += 2)
            {
                VolumesDoMorro("Trave da quadra", boca + new Vector3(0, .96f, lado * 1.55f),
                    new Vector3(.129f, 1.92f, .129f), TintaDaQuadra);
                art.BatchDecoration(boca + new Vector3(sentido * .56f, .13f, lado * 1.55f),
                    new Vector3(1.15f, .067f, .11f), TintaDaQuadra);
            }
            VolumesDoMorro("Travessão da quadra", boca + Vector3.up * 1.91f,
                new Vector3(.13f, .13f, 3.22f), TintaDaQuadra);
            // A rede inclina do travessão aos pés, em vez de flutuar atrás do gol.
            const float peDaRede = .155f, topoDaRede = 1.88f;
            float FundoDaRede(float y) => sentido * Mathf.Lerp(1.10f, .062f, (y - peDaRede) / (topoDaRede - peDaRede));
            for (int i = 0; i <= (leve ? 5 : 12); i++)
            {
                float z = -1.48f + i * 2.96f / (leve ? 5 : 12);
                art.TravessaLitoral(boca + new Vector3(FundoDaRede(peDaRede), peDaRede, z),
                    boca + new Vector3(FundoDaRede(topoDaRede), topoDaRede, z), .027f, .022f, RebocoDoMorro);
            }
            for (int i = 0; i < (leve ? 3 : 6); i++)
            {
                float y = .21f + i * 1.48f / (leve ? 2 : 5);
                art.BatchDecoration(boca + new Vector3(FundoDaRede(y), y, 0),
                    new Vector3(.022f, .025f, 2.98f), RebocoDoMorro);
            }
        }

        private void MontarPracaDoMorro(bool leve)
        {
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = -96f + lado * 17.40f;
                art.BancoDaPraca(new Vector3(x, 0, -9.15f), AzulDaQuadra);
                art.BatchDecoration(new Vector3(x, .016f, -10.22f),
                    new Vector3(5.15f, .032f, 1.05f), TerracotaDoMorro);
                VolumesDoMorro("Jardineira da praça", new Vector3(x + lado * 9.15f, .28f, -6.25f),
                    new Vector3(3.14f, .56f, 2.25f), RebocoDoMorro);
                art.BatchDecoration(new Vector3(x + lado * 9.15f, .579f, -6.25f),
                    new Vector3(2.85f, .05f, 1.96f), Musgo);
                if (!leve) art.Restinga(new Vector3(x + lado * 9.15f, .59f, -6.25f), lado + 2);
            }
            // Banco em dois níveis na arquibancada; não atravessa o acesso
            // pelo centro que liga o pé do morro aos dois caminhos.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = -96f + lado * 8.3f;
                for (int i = 0; i < 2; i++)
                {
                    float y = (i + 1) * .26f;
                    var degrau = art.Box("Arquibancada da Maré", new Vector3(x, y * .5f, -10.62f + i * .82f),
                        new Vector3(5.65f, y, .86f), PedraDoMorro, true);
                    art.MarkFootFloor(degrau, PisoMorro.Stone);
                    art.BatchDecoration(new Vector3(x, y + .027f, -10.62f + i * .82f),
                        new Vector3(5.57f, .06f, .57f), i == 0 ? CasasDoMorro[2] : CasasDoMorro[1]);
                }
            }
            for (int lado = -1; lado <= 1; lado += 2)
                VolumesDoMorro("Pé da placa da quadra", new Vector3(-110.8f + lado * .88f, .64f, -9.04f),
                    new Vector3(.08f, 1.28f, .085f), FerroDoMorro);
            art.BatchDecoration(new Vector3(-110.8f, 1.19f, -9.04f), new Vector3(2.28f, .46f, .10f), AzulDaQuadra);
            art.Sign("QUADRA DA MARÉ", new Vector3(-110.8f, 1.19f, -8.983f), .098f, TintaDaQuadra, 180f);
        }

        private void VolumesDoMorro(string nome, Vector3 centro, Vector3 medida, Color cor, string superficie = null)
        {
            art.Box(nome, centro, medida, cor, true, surface: superficie, bake: false);
            art.AddNavigationBox(centro, Quaternion.identity, medida, AreaNaoCaminhavelMorro);
        }
    }
}
