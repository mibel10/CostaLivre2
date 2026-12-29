using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Marca = CostaLivre.HarborBlockout.Marca;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        private static readonly Color Marinho = new(.088f,.19f,.212f);
        private static readonly Color Argila = new(.56f,.275f,.176f);
        private static readonly Color Musgo = new(.22f,.37f,.255f);
        private static readonly Color Zinco = new(.42f,.46f,.45f);
        private static bool RuaLeve => Application.isMobilePlatform || SystemInfo.graphicsMemorySize is > 0 and < 1536;

        private void DetalharQuadra(Vector3 centro, float largura, float fundo, float altura, int bairro,
            int chave, bool coberturaJogavel)
        {
            // Não decorar o caminho do parkour nem esconder a escada de acesso.
            if (coberturaJogavel) return;
            bool leve = RuaLeve;
            ComporEdificio(centro, largura, fundo, altura, bairro, leve);
            bool local = bairro < 0 && centro.z < 157f;
            bool padaria = local && centro.x == -12 && centro.z == 139;
            Vector3 frente = centro + Vector3.back * (fundo * .5f);
            var beiral = centro + Vector3.up * (altura + .28f);
            // Pilastras de canto e friso horizontal acima do térreo para quebrar a silhueta de caixa lisa.
            if (!leve && largura >= 6f && altura >= 5f)
            {
                for (int s = -1; s <= 1; s += 2)
                    art.BatchDecoration(frente + new Vector3(s * (largura * .5f - .08f), altura * .5f, -.07f),
                        new(.24f, altura, .16f), Stone, fine: true);
                if (altura >= 6.4f)
                    art.BatchDecoration(frente + new Vector3(0, 3.85f, -.11f),
                        new(largura + .12f, .18f, .24f), Stone, fine: true);
                // Unidade técnica / AC na metade frontal da cobertura (sem conflito com o recinto traseiro).
                if (fundo >= 7f && (chave & 1) == 0)
                {
                    Vector3 ac = beiral + new Vector3(-largura * .18f, .34f, -fundo * .18f);
                    art.BatchDecoration(ac, new(1.25f, .62f, .92f), LinenSign, fine: true);
                    art.BatchDecoration(ac + Vector3.up * .33f, new(1.06f, .05f, .74f), Zinco, fine: true);
                }
            }
            if (local || (chave % (leve ? 4 : 2) == 0))
            {
                float lado = (chave & 2) == 0 ? -1 : 1;
                // Ombreiras e soleira em primeiro plano criam o recuo do vitral existente.
                for (int s = -1; s <= 1; s += 2)
                    art.BatchDecoration(frente + new Vector3(s * 2.87f,1.41f,-.153f), new(.21f,2.82f,.303f), Stone);
                art.BatchDecoration(frente + new Vector3(0,.115f,-.24f),new(5.96f,.23f,.48f),Pavement);
                art.BatchDecoration(frente + new Vector3(0,.285f,-.153f),new(5.72f,.11f,.306f),Zinco);
                if (padaria)
                {
                    if (!art.MontarNaRua("CidadeFeira", "Pao", frente, Argila))
                    {
                        art.BatchDecoration(frente + new Vector3(0,3.57f,-.097f),new(5.65f,.5f,.18f),Argila);
                    }
                    art.Sign("PADARIA PÃO DA MARÉ",frente + new Vector3(0,3.57f,-.202f),.137f,LinenSign);
                    art.PortaDaPadaria(frente + new Vector3(0,0,-.13f));
                }
                if (altura > 6.1f)
                {
                    var janela = frente + new Vector3(-largura * .5f + 2,5.35f,0);
                    var sacada = janela + new Vector3(2.75f,-.82f,-.62f);
                    if (!art.MontarNaRua("CidadeBairro", leve ? "SacadaLeve" : "Sacada", sacada, Stone))
                    {
                        art.BatchDecoration(sacada,new(2.63f,.17f,1.25f),Stone);
                        art.BatchDecoration(sacada + new Vector3(0,.94f,-.576f), new(2.58f,.079f,.073f),Marinho);
                        for (int j=-2; j<=2; j += leve ? 2 : 1)
                            art.BatchDecoration(sacada + new Vector3(j * .613f,.5f,-.575f),new(.061f,.88f,.063f),Marinho);
                        for (int s=-1; s<=1; s+=2)
                            art.BatchDecoration(sacada + new Vector3(s * 1.221f,.936f,0), new(.063f,.071f,1.16f),Marinho);
                    }
                    for (int s=-1; s<=1; s+=2)
                    {
                        art.BatchDecoration(janela + new Vector3(s * 1.024f,0,-.108f), new(.427f,1.32f,.085f),Musgo);
                        if (!leve)
                            for (int j=-2;j<=2;j++)
                                art.BatchDecoration(janela + new Vector3(s * 1.024f,j*.232f,-.162f),
                                    new(.351f,.069f,.057f),Marinho, fine:true);
                    }
                    var caixa = frente + new Vector3(largura * .5f - 1.34f,4.23f,-.279f);
                    if (!art.MontarNaRua("CidadeBairro", leve ? "CondensadoraLeve" : "Condensadora", caixa, LinenSign))
                    {
                        art.BatchDecoration(caixa,new(1.03f,.56f,.537f),LinenSign);
                        art.BatchDecoration(caixa + Vector3.back*.28f,new(.78f,.348f,.028f),Zinco);
                        if (!leve)
                            for(int f=-2;f<=2;f++)
                                art.BatchDecoration(caixa + new Vector3(f*.135f,0,-.308f),new(.039f,.32f,.035f),Stone,fine:true);
                    }
                }
                if (local)
                {
                    art.ImprimirRua(Marca.Poca, frente + new Vector3(lado * 3.45f,0,-1.12f), 1.94f,.69f,15 * lado);
                    art.BatchDecoration(frente + new Vector3(lado*3.45f,1.38f,-.12f),new(.10f,2.71f,.13f),Zinco);
                }
            }

            if (!local && leve && chave % 3 != 0) return;
            switch ((chave >> 6) % 3)
            {
                case 0:
                    art.Cisterna(beiral + new Vector3(-largura * .25f,0,.8f),1.07f,Glass);
                    var antena = beiral + new Vector3(1.36f,0,-1.85f);
                    if (!art.MontarNaRua("CidadeBairro", "Antena", antena, Zinco))
                    {
                        art.BatchDecoration(antena + Vector3.up * 1.228f,new(.078f,2.49f,.078f),Zinco);
                        for (int f=0;f<3;f++)
                            art.BatchDecoration(antena + Vector3.up * (2.36f - f*.29f),new(.84f + .28f*f,.051f,.05f),Zinco);
                    }
                    break;
                case 1:
                    Vector3 linha = beiral + new Vector3(0,1.69f,-fundo*.36f);
                    for(int s=-1;s<=1;s+=2)
                        art.BatchDecoration(linha + new Vector3(s * 2.33f,-.821f,0),new(.075f,1.75f,.074f),Marinho);
                    art.BatchDecoration(linha, new(4.67f,.042f,.043f),Marinho);
                    for(int f=0;f<4;f++)
                    {
                        float comp = .68f + .139f * ((f + chave%3)%3);
                        var pano = linha + new Vector3(f*.978f - 1.52f, -comp*.5f,.009f);
                        Color cor = f==1 ? Terracotta : f==3 ? Glass : LinenSign;
                        if (!art.MontarNaRua("CidadeBairro", (f & 1)==0 ? "Camisa" : "Toalha", pano, cor, escala: new(.66f,comp,.06f)))
                        {
                            art.BatchDecoration(pano,new(.66f,comp,.06f),cor,HarborBlockout.Finish.Tecido);
                            if (!leve && (f & 1)==0)
                                art.BatchDecoration(pano + new Vector3(0,comp*.31f,0),new(.91f,.25f,.056f),cor,
                                    HarborBlockout.Finish.Tecido);
                        }
                    }
                    break;
                default:
                    Vector3 telha = beiral + new Vector3(.5f,.074f,-fundo * .26f);
                    art.BatchDecoration(telha,new(5.22f,.15f,2.84f),Argila);
                    for(int f=0;f<7;f++)
                        art.BatchDecoration(telha + new Vector3(f*.765f-2.3f,.095f,0),
                            new(.705f,.059f,2.84f),f==chave%7 ? Terracotta : Argila);
                    break;
            }
        }

        private IEnumerable<float> DecorarSantaLuz()
        {
            bool leve = RuaLeve;
            var fatia = new CostaWorldBuildSlice(leve);
            MarcosDaCosta();
            yield return 0.18f;
            fatia.BeginFrame();
            // A montagem pode ceder o frame entre duas quadras.
            for (int rua = 0; rua < Avenues.Length; rua++)
            {
                float x = Avenues[rua];
                for (int q = 0; q < 3; q++)
                {
                    float z = CrossStreets[q];
                    if (z + 21f > FimDaAvenida(x)) continue;
                    float lado = ((rua + q) & 1) == 0 ? 1 : -1;
                    art.ImprimirRua(Marca.Remendo, new(x - 2*lado,0,z + 12.3f + rua*1.36f), 1.56f, 3.7f, lado*4);
                    art.ImprimirRua(Marca.Poca,new(x + lado*4.05f,0,z + 18.5f + q*1.33f),.83f,4.28f,2*lado);
                    if (!leve || lado > 0)
                    {
                        art.ImprimirRua(Marca.Pneu,new(x + 2f * lado,0,z-1.8f),3.46f,6.74f,45*lado);
                        art.ImprimirRua(Marca.Poca,new(x-2*lado,.004f,z+12.3f+rua*1.36f),1.1f,2.42f,6*lado);
                    }
                    if (x != HighwayX && (rua+q)%2==0)
                    {
                        float sx = x + 5.8f;
                        art.AcessoDaCalcada(new(sx,0,z+6.7f));
                        art.ImprimirRua(Marca.Remendo,new(sx,.101f,z+10.17f),1.61f,2.04f,1.8f);
                    }
                    if (fatia.Exhausted)
                    {
                        yield return .19f + (rua*3+q)*.033f;
                        fatia.BeginFrame();
                    }
                }
            }
            yield return .68f;
            for (int i = 0; i < CostaBoletimDeRua.Total; ++i)
            {
                var parada = CostaBoletimDeRua.Parada(i);
                PontoDeOnibus(new(parada.x, parada.y, parada.z), parada.linha);
            }
            art.PneusDaOficina(CostaBuildTuning.CityWorkshop + new Vector3(2.57f,.06f,-3.58f));
            art.PneusDaOficina(CostaBuildTuning.CityWorkshop + new Vector3(1.8f,.06f,-3.61f));
            for(int s=-1; s<=1; s+=2)
                for (int q=0; q<3; q++)
                    for(int lado=-1;lado<=1;lado+=2)
                        art.ImprimirRua(Marca.Contato, new(-30+s*6.31f,.102f,52.50f + 47*q + lado*10),1.94f,1.93f);
            yield return .84f;
            PassagensDeCalado();
            yield return 1f;
        }

        private void PontoDeOnibus(Vector3 p, string linha)
        {
            p.x += CostaBoletimDeRua.DeslocamentoDoPoste(p.x);
            if (!art.MontarNaRua("CidadeOrla", "Ponto", p, Marinho))
            {
                art.BatchDecoration(p + Vector3.up*1.32f,new(.094f,2.64f,.094f),Marinho);
                art.BatchDecoration(p + Vector3.up*2.30f,new(2.56f,.61f,.094f),Marinho);
                art.BatchDecoration(p + Vector3.up*2.65f,new(2.56f,.092f,.093f),NeonGold);
            }
            art.Sign(linha,p + new Vector3(0,2.32f,-.061f),.101f,LinenSign);
            art.Sign("PONTO DE ÔNIBUS",p + new Vector3(0,2.32f,.061f),.089f,LinenSign,180f);
            art.ImprimirRua(Marca.Tinta,p + Vector3.forward*1.1f,.56f,1.82f);
        }

        // O eixo da passagem fica no vão de 5 m entre as quadras. Nenhuma
        // parede nova nem alteração no NavMesh do mercado, garagem ou feira.
        private void PassagensDeCalado()
        {
            float centro = Districts[RegiaoCalado].Center;
            Viela(20, centro-37f, "BECO DA FEIRA");
            Viela(-83, centro-37f, "TRAVESSA DO CAIS");
            // Fim da viela direita: a banca do meio recebe frutas e caixas retornáveis.
            for(int i=0;i<3;i++)
            {
                Vector3 ponto = new(9 + 9*i,1.1f,centro-13f);
                Engradado(ponto + Vector3.left*.86f, i==0 ? NeonGold : Musgo);
                Engradado(ponto + Vector3.right*.3f, i==1 ? Terracotta : NeonGold);
            }
            // A travessa da esquerda se abre para o passeio em frente à entrada do mercado.
            Vector3 saida = new(-83f,0,centro-19.5f);
            for(int j=0;j<5;j++)
                art.BatchDecoration(saida + new Vector3(2.8f*j,.008f,2.1f*j),
                    new(.73f,.013f,.20f),NeonGold);
            var placa = new Vector3(-81.13f,2.66f,centro-26.9f);
            if (!art.MontarNaRua("CidadeOrla", "SinalCais", placa, Marinho))
            {
                art.BatchDecoration(placa + Vector3.down*1.33f,new(.083f,2.66f,.08f),Marinho);
                art.BatchDecoration(placa,new(2.94f,.48f,.09f),Marinho);
            }
            art.Sign("MERCADO DO CAIS  >",placa+Vector3.back*.061f,.109f,LinenSign);
        }

        private void Viela(float x,float z,string nome)
        {
            Vector3 p = new(x,0,z);
            art.BatchDecoration(p+Vector3.up*.011f,new(3.85f,.021f,20.5f),Zinco);
            for(int lado=-1;lado<=1;lado+=2)
                art.BatchDecoration(p+new Vector3(lado*1.84f,.026f,0),new(.095f,.016f,20.5f),NeonGold);
            // Cobertura vazada: recorta o sol baixo que chega de +X/+Z no fim da tarde.
            for(int j=0;j<7;j++)
            {
                Vector3 pe = p + new Vector3(0,3.72f,j*2.41f-7.17f);
                Brise(pe,new(5.2f,.24f,.35f),Argila);
                if (j%2!=0)
                    art.BatchDecoration(pe + Vector3.down*.21f, new(3.3f,.17f,.14f),Turquoise);
            }
            Vector3 t = p + new Vector3(0,3.23f,-7.17f);
            if (!art.MontarNaRua("CidadeOrla", "Entrada", t, Marinho))
            {
                art.BatchDecoration(t,new(3.98f,.79f,.16f),Marinho);
            }
            art.Sign(nome,t+Vector3.back*.093f,.149f,LinenSign);
        }

        private void Engradado(Vector3 p,Color produto)
        {
            if (art.MontarNaRua("CidadeFeira", RuaLeve ? "FrutasLeve" : "Frutas", p, produto)) return;
            art.BatchDecoration(p+Vector3.up*.15f,new(.96f,.30f,.68f),Argila);
            art.BatchDecoration(p+Vector3.up*.298f,new(.852f,.041f,.57f),Musgo);
            art.BatchDecoration(p+new Vector3(0,.176f,-.35f),new(.41f,.079f,.021f),Marinho,fine:true);
            int colunas = RuaLeve ? 3 : 4;
            for(int f=0;f<colunas;f++)
                art.FrutaDaFeira(p + new Vector3((f-(colunas-1)*.5f)*.208f,.33f, f%2==0 ? -.107f : .092f),
                    new(.185f,.192f,.19f),produto);
        }

        private void Brise(Vector3 centro,Vector3 tamanho,Color cor)
        {
            // Sombras apenas nas lâminas estruturais. No perfil leve, ficam
            // no lote sem sombra compartilhado com o restante da quadra.
            if (RuaLeve)
                art.BatchDecoration(centro,tamanho,cor);
            else
                art.Box("Brise de fim de tarde",centro,tamanho,cor)
                    .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        }

        private void MarcosDaCosta()
        {
            // Hotel: coroamento escalonado art déco sem fechar as janelas jogáveis.
            float topo = CostaInteriorPlan.Find(Hotel)?.Height ?? 23f;
            var eixo = new Vector3(Hotel.x,topo,Hotel.z-.6f);
            if (!art.MontarNaRua("CidadeOrla", "Atlantico", eixo, Stone))
            {
                for (int i=0;i<3;i++)
                    art.BatchDecoration(eixo + Vector3.up*(.44f + .86f*i),
                        new(16f-4.2f*i,.9f,2.82f),Stone);
                art.BatchDecoration(eixo+new Vector3(0,1.14f,-1.51f),new(10.67f,1.69f,.23f),Marinho);
                for(int s=-1;s<=1;s+=2)
                    for(int f=0;f<3;f++)
                        art.BatchDecoration(eixo+new Vector3(s*(5.79f+f*.47f),.83f,-1.46f),
                            new(.18f,4.2f-.58f*f,.26f),Terracotta);
            }
            art.Sign("ATLÂNTICO",eixo+new Vector3(0,1.15f,-1.645f),.568f,LinenSign,raised:true);
            for(int f=0;f<6;f++)
                Brise(new(Hotel.x+12.9f,topo*.55f,Hotel.z+.45f+f*2.31f),
                    new(.97f,topo*.86f,.31f),Terracotta);

            // Guindaste já operacional da campanha: elevar só o perfil superior,
            // sem ocupar a barca, a mesa ou a zona percorrida pelo gancho.
            var baseGrua = new Vector3(29f,11.84f,12f);
            for(int s=-1;s<=1;s+=2)
            {
                var torre = baseGrua + new Vector3(0,3.15f,s*3f);
                Brise(torre,new(.39f,6.42f,.41f),Terracotta);
                var haste = art.Box("Tirante do cais", torre+new Vector3(4.79f,.75f,0),
                    new(10.61f,.155f,.16f),Marinho);
                haste.transform.localRotation = Quaternion.Euler(0,0,-26.5f);
                art.BatchDecoration(torre + new Vector3(0,3.04f,0),new(.55f,.28f,.52f),LinenSign);
            }
            art.BatchDecoration(baseGrua + Vector3.up*6.27f,new(.5f,.49f,6.4f),Terracotta);
            art.BatchDecoration(baseGrua + new Vector3(0,2f,0),new(1.9f,2.18f,2.87f),Marinho);
            art.BatchDecoration(baseGrua + new Vector3(0,2.91f,0),new(2.16f,.47f,6.1f),Terracotta);
            art.BatchDecoration(baseGrua + new Vector3(0,1.97f,-1.47f),new(1.6f,.85f,.11f),Glass);

            // Reservatório sobre o quarteirão sem acesso de parkour: a silhueta
            // identifica o lado oeste a partir da avenida e da saída do porto.
            var apoio = new Vector3(-140f,12.28f,65f);
            for(int i=0;i<4;i++)
                art.BatchDecoration(apoio + new Vector3((i%2==0?1:-1)*1.68f,3.75f,(i<2?1:-1)*1.68f),
                    new(.52f,7.5f,.52f),Stone);
            art.BatchDecoration(apoio+Vector3.up*3.52f,new(4f,.33f,4f),Zinco);
            art.BatchDecoration(apoio+Vector3.up*7.57f,new(5.57f,.41f,5.57f),Stone);
            // Contraventos unem os pés aos tabuleiros sem fechar a silhueta.
            for(int lado=-1;lado<=1;lado+=2)
            {
                art.TravessaLitoral(apoio+new Vector3(-lado*1.68f,3.64f,lado*1.68f),
                    apoio+new Vector3(lado*1.68f,7.42f,lado*1.68f),.16f,.18f,Zinco);
                art.TravessaLitoral(apoio+new Vector3(lado*1.68f,3.64f,lado*1.68f),
                    apoio+new Vector3(lado*1.68f,7.42f,-lado*1.68f),.16f,.18f,Zinco);
            }
            art.Cisterna(apoio+Vector3.up*7.76f,3.19f,Turquoise);

            // Placa e drenagem ao lado do estaleiro, fora das marcas de missão.
            var setor = new Vector3(40f,.10f,34.6f);
            for(int l=-1;l<=1;l+=2)
                art.BatchDecoration(setor + new Vector3(l*1.26f,1.28f,0),new(.091f,2.56f,.091f),Marinho);
            art.BatchDecoration(setor + Vector3.up*2.35f,new(3.69f,.77f,.123f),Musgo);
            art.Sign("MARÉ BAIXA",setor + new Vector3(0,2.36f,-.075f),.174f,LinenSign);
            art.ImprimirRua(Marca.Poca,new(35.9f,0,33.04f),3.54f,.87f);
            art.ImprimirRua(Marca.Poca,new(42.2f,0,33.02f),2.73f,.64f);
        }
    }
}
