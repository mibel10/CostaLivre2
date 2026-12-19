using System;
using UnityEngine;
using Piso = CostaLivre.CostaAcousticScene.Floor;
using Estilo = CostaLivre.CostaVehicle.Style;
using Timbre = CostaLivre.CostaSinteseDaOrla.Timbre;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // Contatos controlados: não requer PhysX. Testar bordas fechadas e a
        // próxima coordenada representável, inclusive onde as faixas se repetem.
        private static void TestarAcabamentosDaCidade()
        {
            foreach (float x in new[] { -512f, -16f, 0f, 16f, 512f })
            {
                var cena = new CostaAcousticScene();
                var piso = new Bounds(new Vector3(x, 0, x), new Vector3(32, .26f, 32));
                cena.AddFloor(piso, Piso.Wood);
                for (int i = 0; i < 7; i++)
                    cena.AddFloor(new Bounds(piso.center + Vector3.right * (512 + i), piso.size), Piso.Sand);
                cena.AddFloor(piso, Piso.Metal);
                foreach (float eixo in new[] { MathF.BitDecrement(piso.min.x), piso.min.x, x, piso.max.x, MathF.BitIncrement(piso.max.x) })
                {
                    var pe = new Vector3(eixo, 0, piso.max.z);
                    var esperado = eixo >= piso.min.x && eixo <= piso.max.x ? Piso.Metal : Piso.Stone;
                    Vector3 ponto = pe, normal = Vector3.left;
                    Verificar(cena.AcabamentoDaRoda(pe, Piso.Stone) == esperado &&
                        cena.AcabamentoDoPasso(pe, true, Piso.Stone, ref ponto, ref normal) == esperado &&
                        ponto.y == (esperado == Piso.Metal ? piso.max.y : 0f) && normal == Vector3.left,
                        "empate entre blocos, borda exata e repetição de faixas");
                }
            }

            var praia = new CostaAcousticScene();
            praia.AddFloor(new Bounds(Vector3.zero, new Vector3(1200f, .2f, 1200f)), Piso.Sand);
            praia.AddFloor(new Bounds(Vector3.zero, new Vector3(1200f, .54f, 1200f)), Piso.Water);
            var pes = new Vector3(580, 0, -580);
            foreach (float apoio in new[] { 0f, -.01f })
            {
                Vector3 ponto = pes + Vector3.up * apoio, normal = Vector3.left;
                bool raso = apoio == 0f;
                Verificar(praia.AcabamentoDoPasso(pes, true, Piso.Stone, ref ponto, ref normal) == (raso ? Piso.Water : Piso.Sand)
                    && ponto.y == (raso ? .27f : .10f) && normal == (raso ? Vector3.up : Vector3.left),
                    "intervalo largo e profundidade relativa ao apoio físico, não ao acabamento anterior");
            }
            Vector3 contato = pes, semNormal = Vector3.zero;
            Verificar(praia.AcabamentoDoPasso(pes, false, Piso.Stone, ref contato, ref semNormal) == Piso.Sand &&
                praia.AcabamentoDaRoda(pes, Piso.Stone) == Piso.Sand, "água não cria apoio nem eleva a roda");
        }

        // Usa as plantas e a seleção de fontes do jogo, sem chamar PhysX nem o mixer.
        private static void TestarEscutaDaCidade()
        {
            TestarAcabamentosDaCidade();
            int pontos = 0;
            var cena = new CostaAcousticScene();
            foreach (var areia in CostaCity.Areais)
            {
                for (float x = areia.xMin + .08f; x <= areia.xMax; x += .37f)
                for (float z = areia.yMin + .08f; z <= areia.yMax; z += .43f)
                {
                    var pos = new Vector3(x, 0f, z);
                    Vector3 agua = CostaUrbanAudio.AguaMaisProxima(pos);
                    Verificar(!CostaCity.NaPraia(agua) && !CostaArquipelago.Terra(agua) &&
                        (pos - agua).sqrMagnitude < 17 * 17, "margem fora dos areais");
                    pontos++;
                }
            }
            foreach (var area in new[] { CostaArquipelago.Ilha, CostaArquipelago.Passarela, CostaArquipelago.PierDaMarina })
            {
                for (float x = area.xMin + .11f; x < area.xMax; x += .53f)
                for (float z = area.yMin + .11f; z < area.yMax; z += .87f)
                {
                    var pos = new Vector3(x, 0f, z);
                    Vector3 agua = CostaUrbanAudio.AguaMaisProxima(pos);
                    Verificar(!CostaArquipelago.Terra(agua) && (pos - agua).sqrMagnitude < 17 * 17,
                        "sem som de mar sob cais, passarela ou ilha");
                    pontos++;
                }
            }
            var centro = CostaCity.CentroDaPracaRegional(1);
            var mar = CostaUrbanAudio.AguaMaisProxima(centro);
            Verificar(CostaPaisagemSonora.Agua(cena, centro, mar, 0).Nivel == 0, "não inventar fonte no interior");
            cena.MarcarFonte(Timbre.Chafariz, centro + Vector3.up * 1.52f);
            var fonte = CostaPaisagemSonora.Agua(cena, centro, mar, 0);
            Verificar(fonte.Som == Timbre.Chafariz && fonte.Nivel > 0 && fonte.Ponto.y > 1f &&
                CostaPaisagemSonora.Agua(cena, centro, mar, 1).Nivel < fonte.Nivel, "fonte real e chuva");
            var cais = CostaArquipelago.Porto;
            mar = CostaUrbanAudio.AguaMaisProxima(cais);
            var onda = CostaPaisagemSonora.Agua(cena, cais, mar, 0);
            Verificar(onda.Som == Timbre.Arrebentacao && onda.Nivel > 0 &&
                CostaPaisagemSonora.Agua(cena, cais, mar, 1).Nivel > onda.Nivel, "ondulação com chuva");
            var horarios = new float[(int)Timbre.Total];
            var boia = Vector3.Lerp(CostaArquipelago.AmarraDaMarina, CostaArquipelago.AmarraDaIlha, .25f);
            cena.MarcarFonte(Timbre.Boia, boia + Vector3.forward * 3f);
            cena.MarcarFonte(Timbre.Boia, boia + Vector3.back * 3f);
            var acento = CostaPaisagemSonora.Detalhe(cena, boia + Vector3.back, null, 0, 0, 2, horarios);
            Verificar(acento.Som == Timbre.Boia && acento.Ponto.z < boia.z, "boia correta da travessia");
            horarios[(int)Timbre.Boia] = 10f;
            Verificar(CostaPaisagemSonora.Detalhe(cena, boia, null, 1, 0, 3, horarios).Nivel == 0, "intervalo entre sinos");
            var jardim = new Vector3(32, 0, 118);
            cena.AddFloor(new Bounds(jardim, new Vector3(4.6f, .052f, 46f)), CostaAcousticScene.Floor.Grass);
            Verificar(CostaPaisagemSonora.Detalhe(cena, jardim, null, 1, 0, 2, horarios).Som == Timbre.Grilo &&
                CostaPaisagemSonora.Detalhe(cena, jardim, null, 0, 0, 2, horarios).Nivel == 0 &&
                CostaPaisagemSonora.Detalhe(cena, jardim, null, 1, 1, 2, horarios).Nivel == 0, "parque seco só à noite");
            Verificar(CostaPaisagemSonora.Detalhe(cena, centro, centro + Vector3.left, 1, 1, 2, horarios).Som == Timbre.Calha &&
                CostaPaisagemSonora.Detalhe(cena, centro, null, 1, 1, 2, horarios).Nivel == 0 &&
                CostaPaisagemSonora.Detalhe(cena, centro, centro + Vector3.left * 9, 1, 1, 2, horarios).Nivel == 0,
                "calha somente junto ao vão");
            foreach (var sala in new[] { CostaOrlaPorto.Camara, CostaOrlaPorto.Clube, CostaEnderecos.Emporio.Sala })
            {
                var area = new Bounds(new Vector3(sala.X, 1.5f, sala.Z), new Vector3(sala.L,3,sala.P));
                Vector3 sul = new(sala.Sul.X, 0, sala.Frente), norte = new(sala.Norte.X, 0, sala.Fundo);
                var local = new CostaAcousticScene.Sala(area, sul, Vector3.back, sala.LarguraPorta,
                    CostaAcousticScene.Floor.Stone, norte);
                foreach (var porta in new[] { norte, sul })
                {
                    Vector3 fora = porta == sul ? Vector3.back : Vector3.forward;
                    Vector3 ouvido = porta - fora * .13f + Vector3.up * 1.55f;
                    var portal = local.Abertura(ouvido, out var normal, out var face);
                    Verificar(normal == fora && portal.HasValue && portal.Value == porta + Vector3.up * 1.55f &&
                        Math.Abs(Vector3.Dot(face - ouvido, fora) - .13f) < .001f, "vão nos dois sentidos");
                }
            }
            foreach (var fora in new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.left })
            {
                var local = new CostaAcousticScene.Sala(new Bounds(Vector3.zero, Vector3.one * 8f),
                    fora * 4, fora, 2, CostaAcousticScene.Floor.Asphalt);
                local.Abertura(Vector3.zero, out var normal, out var face);
                Verificar(normal == fora && face == normal * 4, "face da oficina ou da garagem");
            }
            Verificar(CostaUrbanAudio.NivelDeChuva(0f,1f,true,1f) == 0f &&
                CostaUrbanAudio.NivelDeChuva(1f,0f,false,0f) > CostaUrbanAudio.NivelDeChuva(1f,1f,true,0f) &&
                CostaUrbanAudio.NivelDeChuva(1f,1f,true,0f) > CostaUrbanAudio.NivelDeChuva(1f,1f,false,0f) &&
                CostaUrbanAudio.NivelDeChuva(1f,1f,false,0f) > CostaUrbanAudio.NivelDeChuva(1f,1f,false,1f),
                "chuva, cabine, toldo e sala");
            Verificar(CostaAcousticScene.EntradaSuave(0f, 0f) == 1f &&
                CostaAcousticScene.EntradaSuave(.1f, 1f) < .2f &&
                CostaAcousticScene.EntradaSuave(.1f, .36f) > .65f &&
                CostaAcousticScene.EntradaSuave(1f, 1f) == 1f, "parede cega, porta aberta, vidro e profundidade");
            Verificar(CostaUrbanAudio.PerfilDeMotor(Estilo.Vento) == 9 &&
                CostaUrbanAudio.PerfilDeMotor(Estilo.Arraia) == 9 &&
                CostaUrbanAudio.PerfilDeMotor(Estilo.Compact) == 8 &&
                CostaUrbanAudio.PerfilDeMotor(Estilo.Kombi) == 2 &&
                CostaUrbanAudio.PerfilDeMotor(Estilo.Caminhao) == 2 &&
                CostaUrbanAudio.PerfilDeMotor(Estilo.Flecha) == 3 &&
                CostaUrbanAudio.PerfilDeMotor(Estilo.StreetBike) == 3 &&
                CostaUrbanAudio.PerfilDeMotor(Estilo.Cruiser) == 3, "esportivos, populares, pesados e motos");
            Verificar(CostaUrbanAudio.EfeitoDePassagem(7f, 2f, 0f) == 1f &&
                CostaUrbanAudio.EfeitoDePassagem(-1f, 2f, .03f) == 1f &&
                CostaUrbanAudio.EfeitoDePassagem(5f, 50f, .03f) == 1f &&
                CostaUrbanAudio.EfeitoDePassagem(12f, 4f, .21f) == 1f,
                "primeira amostra, pausa e teleporte sem alterar a altura");
            foreach (int hz in new[] {10,30,45,60,90,120})
            {
                float perto = CostaUrbanAudio.EfeitoDePassagem(10f, 10f - 25f/hz, 1f/hz);
                float longe = CostaUrbanAudio.EfeitoDePassagem(10f, 10f + 25f/hz, 1f/hz);
                Verificar(Math.Abs(perto - 343f/318f) < .0001f && Math.Abs(longe - 343f/368f) < .0001f &&
                    CostaUrbanAudio.EfeitoDePassagem(20f, 20f - 120f/hz, 1f/hz) < 1.10f &&
                    CostaUrbanAudio.EfeitoDePassagem(20f, 20f + 120f/hz, 1f/hz) > .90f,
                    "Doppler limitado por velocidade relativa, não por FPS");
                float nivel = 0f;
                for (int i=0; i<hz; ++i)
                {
                    float novo = CostaPaisagemSonora.Rampa(nivel, .28f, 1f/hz);
                    Verificar(novo >= nivel && novo < .28f, "ganho crescente e limitado");
                    nivel = novo;
                }
                Verificar(Math.Abs(nivel - .27845f) < .0001f, "ataque independente do FPS");
                for (int i=0; i<hz; i++) nivel = CostaPaisagemSonora.Rampa(nivel, 0f, 1f/hz);
                Verificar(nivel == 0f, "encerrar sem fonte residual");
            }
            Console.WriteLine($"Paisagem: {pontos} posições de costa, 5 timbres, 6 vãos, 4 orientações, chuva, Doppler e fades de 10–120 Hz.");
        }
    }
}
