using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private static Vector3 DimensoesServico21(Style modelo) => modelo switch
        {
            Style.Caminhao => new(2.34f, 3.14f, 6.52f),
            Style.Guincho => new(2.22f, 2.55f, 5.78f),
            _ => new(2.12f, 2.61f, 5.27f)
        };

        private static float FrenteServico21(Style modelo) => modelo switch
        {
            Style.Caminhao => 3.16f, Style.Guincho => 2.79f, _ => 2.54f
        };

        private static Vector3 PivoServico21(Style modelo) => modelo switch
        {
            Style.Caminhao => new(-.55f, 1.91f, 2.68f),
            Style.Guincho => new(-.53f, 1.50f, 2.32f),
            _ => new(-.49f, 1.48f, 2.05f)
        };

        // Malha original gerada em seções convexas, placas compartilhadas e
        // 4 rodas físicas; os pneus duplos do eixo motriz são parte da roda,
        // não dois contatos extras com o piso a cada amostra.
        private void MontarVeiculoServico21(HarborBlockout art, Color pintura, bool espelhos)
        {
            var tamanho = DimensoesServico21(style);
            float frente = FrenteServico21(style), traseira = -tamanho.z * .5f + .08f;
            float largura = tamanho.x * .5f, raio = style == Style.Caminhao ? .51f : .43f;
            float piso = style == Style.Caminhao ? 1.18f : .88f;
            float ombro = PivoServico21(style).y + .17f, teto = ombro + .53f;
            float portaZ = frente - 1.42f, cabineZ = frente - .88f;
            var borracha = new Color(.058f, .067f, .075f);
            var metal = new Color(.23f, .27f, .31f);
            var fascia = new Color(.08f, .12f, .15f);
            var vidro = new Color(.13f, .23f, .30f, .25f);
            var inox = new Color(.51f, .58f, .61f);
            var amarelo = new Color(.97f, .62f, .15f);
            var socorro = new Color(.91f, .19f, .24f);
            var marinho = new Color(.11f, .28f, .35f);
            void Caixa(string nome, Vector3 centro, Vector3 escala, Color cor, HarborBlockout.Finish material = HarborBlockout.Finish.Standard) =>
                art.Part(shell, PrimitiveType.Cube, nome, centro, escala, cor, finish: material);

            art.FinishedModel(shell, "Chassi longitudinal", fascia, HarborBlockout.Finish.Metal,
                new(traseira, largura * .77f, .51f, .73f), new(traseira + .28f, largura * .98f, .53f, piso),
                new(frente - .28f, largura * .97f, .53f, piso), new(frente, largura * .75f, .55f, piso - .11f));
            art.FinishedModel(shell, "Cabine baixa", pintura, HarborBlockout.Finish.Paint,
                new(portaZ - .40f, largura * .95f, piso, ombro - .12f),
                new(portaZ - .22f, largura * .98f, piso, ombro),
                new(frente - .18f, largura * .98f, piso, ombro),
                new(frente, largura * .92f, piso, ombro - .23f));
            Caixa("Roof", new(0, teto + .035f, cabineZ), new(tamanho.x * .96f, .10f, 1.68f),
                pintura, HarborBlockout.Finish.Paint);
            Caixa("Windshield", new(0, (ombro + teto) * .5f, frente - .105f),
                new(tamanho.x * .87f, teto - ombro, .051f), vidro, HarborBlockout.Finish.VidroTransparente);
            Caixa("Parede traseira da cabine", new(0, (ombro + teto) * .5f, portaZ - .297f),
                new(tamanho.x * .91f, teto - ombro, .068f), pintura, HarborBlockout.Finish.Paint);
            Caixa("Assoalho da cabine", new(0, piso + .08f, cabineZ),
                new(tamanho.x * .92f, .10f, 1.62f), fascia);
            Caixa("Moldura central", new(0, (ombro + teto) * .5f, frente - .070f),
                new(.043f, teto - ombro, .026f), fascia);
            Caixa("Grade dianteira", new(0, piso + .19f, frente + .014f),
                new(tamanho.x * .58f, .44f, .091f), fascia);
            for (int i = 0; i < 4; ++i)
                Caixa("Friso da grade", new(0, piso + .026f + .105f * i, frente + .067f),
                    new(tamanho.x * .56f, .022f, .026f), inox, HarborBlockout.Finish.Metal);
            orlaFront = art.Part(shell, PrimitiveType.Cube, "Deformable front trim", new(0, .66f, frente),
                new(tamanho.x * .95f, .22f, .18f), metal, finish: HarborBlockout.Finish.Metal).transform;
            orlaRear = art.Part(shell, PrimitiveType.Cube, "Deformable rear trim", new(0, .59f, traseira),
                new(tamanho.x * .96f, .21f, .16f), metal, finish: HarborBlockout.Finish.Metal).transform;

            int roda = 0;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = lado * (largura - .16f);
                for (int eixo = -1; eixo <= 1; eixo += 2)
                {
                    Transform pivot = new GameObject("Roda de serviço").transform;
                    pivot.SetParent(shell, false);
                    pivot.localPosition = new(x, raio, eixo > 0 ? frente - .81f : traseira + 1.05f);
                    wheels[roda++] = pivot;
                    Part(art, pivot, PrimitiveType.Cylinder, "Tire", Vector3.zero,
                        new(raio * 2f, .143f, raio * 2f), borracha, 90);
                    if (eixo < 0 && style != Style.Ambulancia)
                        Part(art, pivot, PrimitiveType.Cylinder, "Tire", Vector3.left * (lado * .24f),
                            new(raio * 2f, .105f, raio * 2f), borracha, 90);
                    Part(art, pivot, PrimitiveType.Cylinder, "Alloy rim", Vector3.right * (lado * .151f),
                        new(raio * 1.16f, .022f, raio * 1.16f), inox, 90);
                    Part(art, pivot, PrimitiveType.Cylinder, "Engine", Vector3.right * (lado * .177f),
                        new(.20f, .045f, .20f), metal, 90);
                }

                var porta = new GameObject("Dobradiça de serviço").transform;
                porta.SetParent(shell, false);
                porta.localPosition = new(lado * largura * .975f, piso, frente - .23f);
                doors[DoorIndex(lado)] = porta;
                Part(art, porta, PrimitiveType.Cube, "Door skin", new(0, (ombro - piso) * .57f, -.69f),
                    new(.065f, (ombro - piso) * 1.02f, 1.24f), pintura);
                art.Part(porta, PrimitiveType.Cube, "Glass cabin", new(0, (ombro + teto) * .5f - piso, -.68f),
                    new(.047f, teto - ombro - .016f, 1.12f), vidro, finish: HarborBlockout.Finish.VidroTransparente);
                Part(art, porta, PrimitiveType.Cube, "Door handle", new(lado * .042f, ombro - piso - .16f, -1.01f),
                    new(.045f, .048f, .18f), inox);
                Caixa("Estribo", new(lado * largura * .89f, piso - .31f, portaZ + .49f),
                    new(.23f, .11f, .87f), metal, HarborBlockout.Finish.Metal);
                Caixa("Headlamp", new(lado * largura * .79f, piso + .015f, frente + .036f),
                    new(.28f, .17f, .038f), new Color(.81f, .84f, .72f));
                Caixa("Tail lamp", new(lado * largura * .78f, .72f, traseira - .07f),
                    new(.25f, .16f, .043f), socorro);
                Caixa("Seta lateral", new(lado * largura, .78f, portaZ - .51f),
                    new(.048f, .079f, .18f), amarelo);
                Caixa("Mirror", new(lado * largura * 1.115f, ombro + .07f, frente - .52f),
                    new(.17f, .29f, .11f), fascia);
                if (espelhos)
                    art.Mirrors?.Install(shell, new Vector3(lado * largura * 1.115f, ombro + .07f, frente - .585f),
                        new Vector3(lado * .24f, 0, -1f), new Vector2(.113f, .23f), this);
            }
            MontarVolante(art, fascia);
            MontarPainel(art, espelhos);
            MontarBancos(art, metal, 1f);

            float cargaDe = traseira + .1f, cargaAte = portaZ - .38f;
            float cargaZ = (cargaAte + cargaDe) * .5f, cargaP = cargaAte - cargaDe;
            if (style == Style.Guincho)
            {
                Caixa("Plataforma antiderrapante", new(0, .96f, cargaZ),
                    new(tamanho.x * .96f, .17f, cargaP), metal, HarborBlockout.Finish.Metal);
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    Caixa("Guia da plataforma", new(lado * largura * .84f, 1.09f, cargaZ),
                        new(.17f, .13f, cargaP), amarelo);
                    Caixa("Farolete guincho", new(lado * .54f, teto + .19f, portaZ),
                        new(.47f, .13f, .18f), amarelo);
                }
                Caixa("Apoio de recolhimento", new(0, 1.19f, cargaAte - .11f),
                    new(1.88f, .41f, .27f), metal, HarborBlockout.Finish.Metal);
                Caixa("Carretel", new(0, 1.34f, cargaAte - .40f), new(.66f, .31f, .40f), fascia);
                Caixa("Barra de acoplamento", new(0, .58f, traseira + .12f),
                    new(.36f, .15f, .49f), inox, HarborBlockout.Finish.Metal);
                TituloDoServico21(art, shell, "GUINCHO", new(0, .91f, frente + .073f), 0f, amarelo, .10f);
                return;
            }

            bool ambulancia = style == Style.Ambulancia;
            float topo = tamanho.y - .065f;
            float caixaX = largura * .99f, caixaBase = ambulancia ? .91f : 1.05f;
            Color corCaixa = ambulancia ? new(.85f, .88f, .87f) : new(.47f, .57f, .60f);
            art.FinishedModel(shell, ambulancia ? "Módulo de atendimento" : "Baú de carga rígido", corCaixa,
                HarborBlockout.Finish.Paint,
                new(cargaDe, caixaX * .94f, caixaBase, topo - .07f),
                new(cargaDe + .14f, caixaX, caixaBase, topo),
                new(cargaAte - .12f, caixaX, caixaBase, topo),
                new(cargaAte, caixaX * .95f, caixaBase, topo - .07f));
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Color faixa = ambulancia ? socorro : marinho;
                Caixa("Faixa do serviço", new(lado * (caixaX + .008f), caixaBase + .39f, cargaZ),
                    new(.022f, ambulancia ? .24f : .39f, cargaP * .94f), faixa);
                TituloDoServico21(art, shell, ambulancia ? "RESGATE" : "COSTA CARGAS",
                    new(lado * (caixaX + .025f), caixaBase + .39f, cargaZ), lado > 0 ? 90f : -90f, Color.white,
                    ambulancia ? .12f : .135f);
                if (ambulancia)
                {
                    Caixa("Emblema transversal", new(lado * (caixaX + .012f), topo - .50f, cargaAte - .55f),
                        new(.025f, .103f, .38f), socorro);
                    Caixa("Emblema vertical", new(lado * (caixaX + .012f), topo - .50f, cargaAte - .55f),
                        new(.025f, .38f, .103f), socorro);
                    Caixa("Farolete de emergência", new(lado * .48f, topo + .075f, cargaAte - .07f),
                        new(.56f, .14f, .22f), lado == -1 ? socorro : new Color(.15f, .47f, .85f));
                }
                else
                    for (int i = 0; i < 4; ++i)
                        Caixa("Longarina lateral", new(lado * (caixaX + .016f), caixaBase + .72f + .28f * i, cargaZ),
                            new(.036f, .036f, cargaP * .91f), inox, HarborBlockout.Finish.Metal);
                Caixa("Fecho de porta traseira", new(lado * .32f, caixaBase + .34f, cargaDe - .024f),
                    new(.083f, .48f, .037f), metal, HarborBlockout.Finish.Metal);
            }
            Caixa("Recorte das portas traseiras", new(0, (topo + caixaBase) * .5f, cargaDe - .009f),
                new(.024f, topo - caixaBase - .10f, .032f), fascia);
        }

        private static void TituloDoServico21(HarborBlockout art, Transform pai, string texto, Vector3 pos,
            float rumo, Color cor, float altura)
        {
            var placa = art.Sign(texto, pai.TransformPoint(pos), altura, cor, rumo);
            if (placa != null)
            {
                placa.transform.SetParent(pai, false);
                placa.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, rumo, 0f));
            }
        }
    }
}
