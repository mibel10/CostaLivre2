using System.Collections.Generic;
using UnityEngine;
using Planta = CostaLivre.CostaPlantaAltoDaMare;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        internal static Rect AltoDaMare => Rect.MinMaxRect(Planta.Oeste, Planta.Sul, Planta.Leste, Planta.Norte);
        internal static readonly Vector3 MiranteDasLajes = new(Planta.MiranteX, Planta.MiranteY, Planta.MiranteZ);
        internal static bool NoAltoDaMare(Vector3 pos) => Planta.NoAlto(pos.x, pos.y, pos.z);
        private static readonly Color TijoloDaLaje = new(.58f, .26f, .175f);
        private static readonly Color RebocoDeCimento = new(.62f, .62f, .54f);
        private static readonly Color AzulDeCaixa = new(.106f, .30f, .58f);
        private static readonly Color CalDaLaje = new(.76f, .75f, .67f);
        private static readonly Color[] FachadasDasLajes =
        {
            new(.73f, .47f, .30f), new(.57f, .69f, .60f), new(.72f, .62f, .61f),
            new(.48f, .59f, .67f), new(.79f, .684f, .45f), new(.67f, .55f, .47f)
        };
        private static readonly string[] PlacasDoAlto = { "MERCADINHO DA LAJE", "OFICINA DE COSTURA", "CAFÉ DO ALTO" };

        private void GuardasComDuasSaidasDoAlto(float oeste, float leste, float altura, float z)
        {
            GuardaDoMorro(oeste, Planta.VielaOeste - 2.06f, altura, z);
            GuardaDoMorro(Planta.VielaOeste + 2.06f, Planta.VielaLeste - 2.06f, altura, z);
            GuardaDoMorro(Planta.VielaLeste + 2.06f, leste, altura, z);
        }

        private IEnumerable<float> MontarAltoDaMare(CostaWorldBuildSlice fatia, bool leve)
        {
            for (int nivel = 0; nivel < Planta.TotalFaixas; ++nivel)
            {
                var (frente, fundo, baixo, alto) = Planta.Faixa(nivel);
                PisoDoTerraco(Planta.Oeste, Planta.VielaOeste - Planta.MeiaViela, frente, fundo, alto);
                PisoDoTerraco(Planta.VielaOeste + Planta.MeiaViela, Planta.VielaLeste - Planta.MeiaViela, frente, fundo, alto);
                PisoDoTerraco(Planta.VielaLeste + Planta.MeiaViela, Planta.Leste, frente, fundo, alto);
                PassagemDoMorro(Planta.VielaOeste, frente, fundo, baixo, alto, true, Planta.Subida);
                PassagemDoMorro(Planta.VielaLeste, frente, fundo, baixo, alto, false, Planta.Subida);
                GuardasComDuasSaidasDoAlto(Planta.Oeste + .22f, Planta.Leste - .22f, alto, frente - .17f);
                ParapeitoLateralDaLaje(Planta.Oeste + .11f, frente, fundo, alto);
                ParapeitoLateralDaLaje(Planta.Leste - .11f, frente, fundo, alto);

                if (fatia.Exhausted) { yield return nivel * .45f + .04f; fatia.BeginFrame(); }
                for (int i = 0; i < Planta.CasasPorFaixa; ++i)
                {
                    var casa = Planta.Casa(nivel, i);
                    if (casa.pavimentos == 0) continue;
                    CasaDoAltoDaMare(new Vector3(casa.x, alto, casa.z), casa.largura, casa.fundo,
                        casa.pavimentos, i + nivel * Planta.CasasPorFaixa, i, nivel, leve);
                    if (fatia.Exhausted)
                    {
                        yield return nivel * .45f + .065f + .36f * i / Planta.CasasPorFaixa;
                        fatia.BeginFrame();
                    }
                }
            }

            GuardaDoMorro(Planta.Oeste + .20f, Planta.Leste - .20f, Planta.MiranteY, Planta.Sul + .15f);
            MontarMiranteDasLajes(leve);
            yield return 1f;
        }

        private void ParapeitoLateralDaLaje(float x, float frente, float fundo, float y)
        {
            var centro = new Vector3(x, y + .44f, (frente + fundo) * .5f);
            var medidas = new Vector3(.21f, .88f, frente - fundo + .02f);
            VolumesDoMorro("Guarda da encosta do Alto da Maré", centro, medidas, RevestimentoDaEncosta);
            art.BatchDecoration(centro + Vector3.up * .47f, new(.30f, .08f, medidas.z), CalDaLaje);
        }

        private void CasaDoAltoDaMare(Vector3 chao, float largura, float fundo, int pavimentos,
            int indice, int i, int nivel, bool leve)
        {
            Color reboco = FachadasDasLajes[(indice * 11 + indice / 4) % FachadasDasLajes.Length];
            Footprints.Add(new Rect(chao.x - largura * .5f, chao.z - fundo * .5f, largura, fundo));
            Vector3 pe = chao;
            float w = largura, d = fundo;
            for (int pavimento = 0; pavimento < pavimentos; ++pavimento)
            {
                float h = (pavimento == 0 ? 2.46f : 2.14f) + (indice + pavimento) % 3 * .13f;
                bool aparente = (indice + pavimento * 2) % 5 is 0 or 2 or 3;
                Color cor = aparente ? TijoloDaLaje : Color.Lerp(reboco, RebocoDeCimento, pavimento * .19f);
                VolumesDoMorro(pavimento == 0 ? "Alto da Maré · casa sob a laje" : "Alto da Maré · puxado de alvenaria",
                    pe + Vector3.up * (h * .5f), new Vector3(w, h, d), cor,
                    aparente ? "TijoloDaOrla" : null);

                // Lajes de concreto e pequenas placas de zinco sem vidro caro,
                // luz em tempo real ou uma malha avulsa por tijolo.
                Vector3 cara = pe + Vector3.forward * (d * .5f + .029f);
                int cobertura=Planta.Cobertura(indice,pavimento);
                Color laje = cobertura switch
                {
                    1 => Zinco,
                    2 => RebocoDeCimento,
                    _ => CalDaLaje
                };
                var centroLaje=pe+Vector3.up*(h+.042f);
                var medidaLaje=new Vector3(w+.23f,.11f,d+.22f);
                if(cobertura==1)art.ChapaFrisadaDaMare(centroLaje,medidaLaje,laje);
                else art.BatchDecoration(centroLaje,medidaLaje,laje);
                if (pavimento == 0)
                {
                    float lado = indice % 2 == 0 ? -1f : 1f;
                    art.BatchDecoration(cara + new Vector3(lado * .87f, 1.04f, 0),
                        new(.81f, 2.04f, .088f), FerroDoMorro);
                    FachadaAltoDetalhe(cara + new Vector3(-lado * .68f, 1.46f, 0), indice, pavimento, leve);
                    if (nivel == 0 && i is 5 or 9 or 14)
                        ComercioDasLajes(cara, i == 5 ? 0 : i == 9 ? 1 : 2, reboco, leve);
                }
                else
                {
                    FachadaAltoDetalhe(cara + new Vector3(w * .18f, 1.22f, 0), indice, pavimento, leve);
                    if (indice % 3 == 0)
                    {
                        var sacada = cara + new Vector3(-w * .17f, .105f, .30f);
                        art.BatchDecoration(sacada, new(1.42f, .14f, .72f), CalDaLaje);
                        art.BatchDecoration(sacada + new Vector3(0, .64f, .35f), new(1.42f, .059f, .045f), FerroDoMorro);
                        for (int k = -1; k <= 1; ++k)
                            art.BatchDecoration(sacada + new Vector3(k * .65f, .33f, .35f),
                                new(.045f, .64f, .045f), FerroDoMorro);
                    }
                }

                if (pavimento + 1 == pavimentos)
                {
                    float cota = pe.y + h;
                    if (indice % 3 != 1)
                        art.Cisterna(new Vector3(pe.x + w * .22f, cota + .135f, pe.z - d * .21f),
                            .63f + indice % 3 * .105f, Planta.CaixaEscura(indice) ? FerroDoMorro : AzulDeCaixa);
                    if (!leve && (indice & 1) == 0)
                    {
                        // Um varal curto e assimétrico evita repetir a silhueta.
                        var varal = new Vector3(pe.x - w * .16f, cota + .84f, pe.z + .20f);
                        art.BatchDecoration(varal, new(1.37f, .035f, .031f), FerroDoMorro, fine: true);
                        for (int k = -1; k <= 1; ++k)
                        {
                            art.BatchDecoration(varal + new Vector3(k * .405f, -.18f + k * .021f, 0),
                                new(.28f + k * .025f, .37f, .023f),
                                Planta.RoupaDoVaral(indice,k) switch { 0=>CremeDoMirante,1=>reboco,_=>AzulDaQuadra },
                                HarborBlockout.Finish.Tecido, fine: true);
                        }
                    }
                    break;
                }
                // Puxados mais estreitos não invadem o lote vizinho ou a viela.
                pe += new Vector3((indice % 2 == 0 ? -.09f : .08f) * w, h, -.035f);
                w *= .81f;
                d *= .9f;
            }
        }

        private static readonly Color CremeDoMirante = new(.88f, .83f, .70f);

        private void FachadaAltoDetalhe(Vector3 janela, int indice, int pavimento, bool leve)
        {
            JanelaDoMorro(janela, 1, leve, Planta.EstiloJanela(indice,pavimento));
            var m = Planta.MarquiseDaJanela(indice,pavimento);
            Color cor = m.tipo == 1 ? Zinco : m.tipo == 2 ? RebocoDeCimento : CalDaLaje;
            // Preserva a borda inferior e a face de apoio no reboco.
            art.BatchDecoration(janela + new Vector3(0f,.44f+m.altura*.5f,(m.fundo-.20f)*.5f),
                new(1.18f,m.altura,m.fundo), cor);
        }

        private void ComercioDasLajes(Vector3 frente, int tipo, Color cor, bool leve)
        {
            // Frentes decorativas; não abrem menus ou lojas que não existem.
            art.BatchDecoration(frente + new Vector3(0f, 2.22f, .02f),
                new(2.71f, .35f, .10f), FerroDoMorro);
            art.Sign(PlacasDoAlto[tipo], frente + new Vector3(0, 2.22f, .089f), .09f, CremeDoMirante, 180f);
            for (int i = -1; i <= 1; i++)
                art.BatchDecoration(frente + new Vector3(i * .77f, 1.95f, .27f),
                    new(.756f, .11f, .53f), i == 0 ? CremeDoMirante : cor);
            if (!leve)
                for (int i = -2; i <= 2; i++)
                    art.BatchDecoration(frente + new Vector3(i * .20f, 1.06f, .093f),
                        new(.085f, .11f, .10f), i % 2 == 0 ? AzulDeCaixa : rebocoDaBanca);
        }

        private static readonly Color rebocoDaBanca = new(.91f, .53f, .27f);

        private void MontarMiranteDasLajes(bool leve)
        {
            Vector3 centro = MiranteDasLajes;
            // Praça de pedestres com pórtico e bancos; mantém as duas rotas
            // laterais, e uma faixa central de 4 m aberta até o mirante.
            art.BatchDecoration(centro + new Vector3(0, .025f, -.9f), new(14.2f, .05f, 4.4f), CremeDoMirante);
            // Azulejaria do Mirante: cruz azul emoldurada por barro queimado.
            // As mesmas 11 peças e os mesmos materiais da fileira anterior;
            // a estampa fica no lote visual, sem alterar o piso de colisão.
            for (int linha = -1; linha <= 1; linha++)
                for (int coluna = -1; coluna <= 1; coluna++)
                    art.BatchDecoration(centro + new Vector3(coluna * .61f, .054f, -.92f + linha * .61f),
                        new(.575f, .018f, .575f), linha == 0 || coluna == 0 ? AzulDaQuadra : TerracotaDoMorro);
            for (int i = -1; i <= 1; i += 2)
                art.BatchDecoration(centro + new Vector3(0, .054f, -.92f + i * 1.50f),
                    new(11.8f, .018f, .12f), TerracotaDoMorro);
            for (int s = -1; s <= 1; s += 2)
            {
                art.BancoDaPraca(centro + new Vector3(s * 4.55f, .049f, -.61f), AzulDaQuadra);
                Vector3 vaso = centro + new Vector3(s * 6.18f, .26f, -1.73f);
                VolumesDoMorro("Vaso do mirante", vaso, new(.74f, .52f, .74f), TerracotaDoMorro);
                if (!leve) art.Restinga(vaso + Vector3.up * .27f, s + 3);
            }
            art.BatchDecoration(centro + new Vector3(0, .65f, -4.19f), new(4.45f, .42f, .16f), FerroDoMorro);
            art.Sign("MIRANTE DAS LAJES", centro + new Vector3(0, .65f, -4.092f), .14f, CremeDoMirante, 180f);
        }
    }
}
