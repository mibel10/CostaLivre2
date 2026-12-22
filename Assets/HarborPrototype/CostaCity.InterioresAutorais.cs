using UnityEngine;
using Sala = CostaLivre.CostaOrlaPorto.Sala;
using Acabamento = CostaLivre.HarborBlockout.Finish;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        private static readonly Color MadeiraDosInteriores = new(.48f, .32f, .20f);
        private static readonly Color LatãoDosInteriores = new(.68f, .50f, .25f);
        private static readonly Color VerdeDosInteriores = new(.30f, .56f, .47f);
        private static readonly Color AreiaDosInteriores = new(.89f, .78f, .59f);

        // Mesmo volume de parede e navegação da fachada original. Só a malha
        // visível muda: vidro é uma barreira sólida (sem portas/estado extra em rede).
        private void ParedeComJanelaAutoral(Vector3 baseParede, float largura, float altura, float espessura,
            float vidro, float peitoril, float lintel, Color parede, Color moldura)
        {
            float lateral = (largura - vidro) * .5f;
            void Painel(float x, float y0, float y1, float l)
            {
                art.Box("Alvenaria · vitrine atravessada pela luz",
                    baseParede + new Vector3(x, (y0 + y1) * .5f, 0f),
                    new(l, y1 - y0, espessura), parede, true, "Concrete");
            }
            Painel(0, 0, peitoril, largura);
            Painel(0, lintel, altura, largura);
            Painel(-(vidro+lateral)*.5f, peitoril, lintel, lateral);
            Painel((vidro+lateral)*.5f, peitoril, lintel, lateral);
            var p = baseParede + Vector3.up * ((peitoril+lintel)*.5f);
            var janela = art.Box("Vitrine transparente · vidro laminado", p, new(vidro, lintel-peitoril, espessura),
                new Color(.57f, .69f, .67f, .20f), true, bake: false, finish: Acabamento.VidroPredio);
            art.Acoustics.MarcarMaterialSonoro(janela, CostaWorldDamage.Surface.Glass);
            art.AddNavigationBox(p, Quaternion.identity, new(vidro, lintel-peitoril, espessura));

            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 face = Vector3.forward * (lado * (espessura * .5f + .025f));
                art.BatchDecoration(p+face, new(.055f, lintel-peitoril, .055f), moldura, Acabamento.Metal);
                art.BatchDecoration(baseParede+face+Vector3.up*peitoril,
                    new(vidro+.13f,.065f,.16f), moldura, Acabamento.Metal);
            }
        }

        private void MontarMercadoAutoral(Vector3 centro)
        {
            Color[] feira = { new(.68f,.25f,.18f), new(.90f,.61f,.22f), VerdeDosInteriores, AreiaDosInteriores };
            for (int lado = -1; lado <= 1; lado += 2)
            {
                // Duas ilhas independentes deixam 8.25 m livres no eixo da porta.
                Vector3 ilha = centro + new Vector3(lado * 5.4f, 0, -.62f);
                art.Box("Mercado · balcão da feira", ilha+Vector3.up*.47f, new(2.55f,.94f,3.44f),
                    MadeiraDosInteriores, true, "CaisMadeira", new(2, 2));
                art.BatchDecoration(ilha+Vector3.up*.94f, new(2.65f,.10f,3.54f), AreiaDosInteriores);
                art.BatchDecoration(ilha+new Vector3(0,.67f,-1.738f), new(2.51f,.14f,.032f),
                    feira[lado < 0 ? 0 : 2]);
                for (int linha = 0; linha < 3; linha++)
                for (int coluna = 0; coluna < 2; coluna++)
                {
                    Vector3 caixa = ilha + new Vector3((coluna-.5f)*1.16f, 1.07f, (linha-1)*.96f);
                    Engradado(caixa-Vector3.up*.078f, feira[(linha+coluna+(lado>0?1:0))%4]);
                }
                var g = centro + new Vector3(lado * 9.65f, 0, 3.0f);
                art.Box("Mercado · despensa de produtos", g+Vector3.up*.92f, new(1.03f,1.84f,4.15f),
                    Marinho, true, "Steel", new(1, 2));
                for (int prateleira = 0; prateleira < 3; prateleira++)
                {
                    float y = .52f + prateleira * .52f;
                    art.BatchDecoration(g+new Vector3(-lado*.54f,y,0), new(.28f,.10f,4.16f), MadeiraDosInteriores);
                    int produtos = RuaLeve ? 3 : 6;
                    for (int n = 0; n < produtos; n++)
                    {
                        // Caixas baixas, pacotes altos e latas largas, apoiados na prateleira.
                        int tipo = (prateleira + n) % 3;
                        Vector3 volume = tipo == 0 ? new(.28f, .184f, .56f) :
                            tipo == 1 ? new(.22f, .285f, .29f) : new(.26f, .23f, .43f);
                        art.BatchDecoration(g + new Vector3(-lado * .54f, y + .049f + volume.y * .5f,
                            (n + .5f) * 4f / produtos - 2f), volume, feira[(prateleira + n) % 4]);
                    }
                }
                art.Sign(lado < 0 ? "HORTIFRÚTI" : "PEIXARIA • GELO",
                    ilha+new Vector3(0,1.30f,-1.79f),.122f,LinenSign);
                PisoDeAcessoAutoral(centro+new Vector3(lado*3.48f,.052f,-1.93f), 1.08f, 6.50f, feira[2]);
            }
        }

        private void MontarOficinaAutoral(Vector3 centro, Color acento)
        {
            // Fixado à bancada existente, sem ocupar área de manobra nem o elevador.
            Vector3 bancada = centro + new Vector3(-7.10f, 0, -1.80f);
            art.BatchDecoration(bancada+new Vector3(-.44f,1.81f,0), new(.11f,1.19f,3.22f), Marinho, Acabamento.Metal);
            art.BatchDecoration(bancada+Vector3.up*1.052f, new(1.14f,.085f,3.25f), MadeiraDosInteriores);
            for (int gaveta = 0; gaveta < 4; gaveta++)
            {
                float y = .21f + gaveta*.22f;
                art.BatchDecoration(bancada+new Vector3(.565f,y,0), new(.038f,.15f,3.14f), acento, Acabamento.Metal);
                art.BatchDecoration(bancada+new Vector3(.60f,y,.14f), new(.069f,.041f,.47f), AreiaDosInteriores, Acabamento.Metal);
            }
            for (int ferramenta = 0; ferramenta < (RuaLeve ? 4 : 8); ferramenta++)
            {
                float z = (ferramenta+.5f) * 2.90f/(RuaLeve ? 4 : 8)-1.45f;
                float h = .25f + .078f*(ferramenta%4);
                art.BatchDecoration(bancada+new Vector3(-.366f,1.62f+h*.5f,z),
                    new(.058f,h,.041f), LinenSign, Acabamento.Metal);
                art.BatchDecoration(bancada+new Vector3(-.366f,1.64f,z),
                    new(.062f,.049f,.111f), acento, Acabamento.Rubber);
            }
            art.Sign("CALIBRAÇÃO / FERRAMENTAS", bancada+new Vector3(-.368f,2.25f,0),.098f,LinenSign,270f);
            art.Sign("VISTORIA", bancada+new Vector3(.31f,1.45f,1.02f),.105f,LinenSign,270f);
            art.BatchDecoration(bancada+new Vector3(.05f,1.20f,1.02f),new(.51f,.24f,.43f),LatãoDosInteriores,Acabamento.Metal);
            art.BatchDecoration(centro+new Vector3(-5.48f,.070f,0.0f),
                new(.06f,.013f,3.50f),acento);
        }

        private void MontarPostoAutoral(Sala sala, int distrito, Color acento)
        {
            // Miolo aparafusado nas peças já presentes. Corredor sul ↔ norte
            // e guichê/garagem traseira mantêm todas as folgas originais.
            var balcao = new Vector3(sala.X+3.52f,0,sala.Z+.62f);
            var armario = new Vector3(sala.X+3.38f,0,sala.Z-2.94f);
            Color frio = new(.75f,.85f,.82f);
            art.BatchDecoration(armario+new Vector3(0,1.02f,.326f),new(2.89f,1.82f,.037f),Marinho);
            for (int nivel=0; nivel<3; nivel++)
            {
                float y = .52f+nivel*.56f;
                art.BatchDecoration(armario+new Vector3(0,y,.356f),new(2.87f,.067f,.052f),frio);
                int colunas = RuaLeve ? 4 : 7;
                for(int i=0;i<colunas;i++)
                    art.BatchDecoration(armario+new Vector3((i+.5f)*2.70f/colunas-1.35f,y+.18f,.387f),
                        new(.24f,.25f+(i%3)*.037f,.032f),i%3==0 ? AreiaDosInteriores : i%3==1 ? frio : acento);
            }
            art.Sign(distrito==0 ? "BEBIDAS GELADAS" : distrito==1 ? "MAPAS / VIAGEM" : "LOJA DE CONVENIÊNCIA",
                armario+new Vector3(0,2.11f,.39f),.096f,LinenSign,180f);
            art.BatchDecoration(balcao+new Vector3(-1.49f,.57f,0),new(.039f,.67f,.76f),acento);
            art.BatchDecoration(balcao+new Vector3(-.72f,1.21f,-.14f),new(.34f,.30f,.23f),Marinho,Acabamento.Metal);
            art.BatchDecoration(balcao+new Vector3(-.902f,1.22f,-.14f),new(.028f,.18f,.16f),frio);
            Vector3 banco = new(sala.X-4.71f,.527f,sala.Z);
            art.BatchDecoration(banco,new(.76f,.12f,3.70f),MadeiraDosInteriores);
            art.BatchDecoration(banco+new Vector3(-.36f,.27f,0),new(.09f,.5f,3.70f),acento,Acabamento.Tecido);
        }

        private void MontarGaragemAutoral(CostaInteriorPlan plano)
        {
            Vector3 eixo = plano.Entry;
            float piso = plano.Y(0);
            // Fica rente à face leste, além da faixa de estacionamento e fora
            // do sofá/computador, do acesso à escada e da cabine do elevador.
            for (int modulo=0; modulo<3; modulo++)
            {
                float z = plano.Front + (modulo==2 ? 8.65f : 3.35f+modulo*1.77f);
                Vector3 armario = new(plano.Right-.66f,piso,z);
                art.Box("Garagem do Cais · armário de serviço", armario+Vector3.up*.92f,
                    new(.72f,1.84f,1.40f), Marinho, true, "Steel", new(1, 1));
                for (int gaveta=0; gaveta<4; gaveta++)
                {
                    float y=.24f+gaveta*.41f;
                    art.BatchDecoration(armario+new Vector3(-.374f,y,0),new(.043f,.33f,1.34f),
                        modulo%2==0 ? plano.Accent : VerdeDosInteriores,Acabamento.Metal);
                    art.BatchDecoration(armario+new Vector3(-.405f,y+.06f,0),new(.034f,.06f,.28f),
                        LatãoDosInteriores,Acabamento.Metal);
                }
            }
            for (int lado=-1;lado<=1;lado+=2)
                PisoDeAcessoAutoral(new(eixo.x+lado*1.72f,.057f,plano.Front+5.18f),.10f,7.3f,AreiaDosInteriores);
            art.Sign("SERVIÇO • GARAGEM DO CAIS",
                new(plano.Right-.464f,2.37f,plano.Front+5.22f), .128f,LinenSign,90f);
        }

        private void MontarHotelAutoral(CostaInteriorPlan plano)
        {
            float piso=plano.Y(0);
            Vector3 frente=plano.Entrance+Vector3.up*(piso+.028f);
            // A passadeira termina antes das portas de serviço; os dois
            // conjuntos laterais não entram no eixo entre entradas.
            art.BatchDecoration(frente+new Vector3(0,.012f,6.42f),new(2.84f,.024f,7.64f),
                new Color(.38f,.17f,.17f),Acabamento.Tecido);
            for(int lado=-1;lado<=1;lado+=2)
            {
                PisoDeAcessoAutoral(frente+new Vector3(lado*1.29f,.024f,6.42f),.16f,7.52f,LatãoDosInteriores);
                Vector3 p=frente+new Vector3(lado*6.12f,0,4.29f);
                Color tecido=lado<0 ? new(.26f,.41f,.34f) : new(.59f,.38f,.26f);
                art.Box("Grand Hotel · divã estofado",p+Vector3.up*.23f,new(2.28f,.46f,.80f),
                    tecido,true, finish: Acabamento.Tecido);
                art.BatchDecoration(p+new Vector3(0,.59f,.31f),new(2.24f,.61f,.23f),tecido,Acabamento.Tecido);
                for(int braço=-1;braço<=1;braço+=2)
                    art.BatchDecoration(p+new Vector3(braço*1.055f,.50f,-.06f),
                        new(.19f,.53f,.73f),MadeiraDosInteriores);
                Vector3 mesa=p+new Vector3(0,0,1.83f);
                art.Box("Grand Hotel · mesa do salão",mesa+Vector3.up*.24f,new(1.16f,.48f,.77f),
                    MadeiraDosInteriores,true,"CaisMadeira");
                art.BatchDecoration(mesa+Vector3.up*.487f,new(1.22f,.045f,.83f),AreiaDosInteriores);
                art.BatchDecoration(mesa+new Vector3(-.22f,.5375f,-.055f),new(.36f,.058f,.28f),tecido);
                art.BatchDecoration(mesa+new Vector3(.20f,.529f,.17f),new(.24f,.041f,.22f),LatãoDosInteriores);
                art.BatchDecoration(frente+new Vector3(lado*6.12f,2.96f,4.68f),
                    new(2.17f,.11f,1.12f),LatãoDosInteriores,Acabamento.Metal);
                art.BatchDecoration(frente+new Vector3(lado*6.12f,2.88f,4.68f),
                    new(1.81f,.062f,.79f),AreiaDosInteriores);
            }
            Vector3 placa = frente + new Vector3(-6.12f, 2.55f, 5.76f);
            art.BatchDecoration(placa, new(2.42f,.28f,.075f), Marinho);
            for (int gancho=-1;gancho<=1;gancho+=2)
                art.BatchDecoration(placa+new Vector3(gancho*.93f,.432f,0),new(.04f,.59f,.04f),LatãoDosInteriores);
            art.Sign("SALÃO DO ATLÂNTICO",placa+Vector3.back*.053f,.103f,LinenSign);
        }

        private void PisoDeAcessoAutoral(Vector3 p, float largura, float comprimento, Color cor) =>
            art.BatchDecoration(p,new(largura,.014f,comprimento),cor);
    }
}
