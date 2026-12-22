using System.Collections.Generic;
using UnityEngine;
using Piso = CostaLivre.CostaAcousticScene.Floor;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        internal readonly struct Largo
        {
            internal readonly Rect Planta;
            internal readonly Vector3 Chegada, Banco;
            internal readonly string Nome, Ingles;

            internal Largo(Rect planta, Vector3 chegada, Vector3 banco, string nome, string ingles)
            {
                Planta = planta;
                Chegada = chegada;
                Banco = banco;
                Nome = nome;
                Ingles = ingles;
            }
        }

        // As chegadas são superfícies abertas, não centros geométricos:
        // a fonte ocupa (-56,39) e o monumento ocupa a ala oeste do museu.
        internal static readonly Largo[] Largos =
        {
            new(new(-67,35.75f,21.6f,9.9f),new(-56,0,44),new(-64,0,43.35f),
                "Praça das Marés","Tide Square"),
            new(new(-114.6f,82.75f,23.5f,10.2f),new(-99,0,87),new(-94.4f,0,91.2f),
                "Largo das Velas","Sail Square"),
            new(new(-20.35f,82.75f,30,10.2f),new(-10,0,87),new(-17.3f,0,90.05f),
                "Praça dos Ofícios","Artisans’ Square")
        };

        private IEnumerable<float> RenovarSantaLuz()
        {
            bool leve = RuaLeve;
            // Só a construção é parcelada; o conjunto de colisores, as
            // alturas e os pontos de atividade são idênticos em todo perfil.
            for (int i = 0; i < Largos.Length; i++)
            {
                AssentarPraca(i, leve);
                yield return .1f * (i + 1);
            }
            CentroCivico(leve);
            yield return .46f;
            EixoComercial(leve);
            yield return .61f;
            for (int i = 0; i < Estate.Length; i++)
            {
                ReconstruirVila(i, leve);
                yield return .7f + .1f * i;
            }
            PassagensDeBairro();
            yield return 1;
        }

        private void PisoPublico(Vector3 centro, float largura, float fundo, Color cor)
        {
            int partes = Mathf.CeilToInt(largura / 22f);
            float passo = largura / partes;
            for (int i=0; i<partes; i++)
            {
                var p = centro + new Vector3(-largura*.5f + passo*(i+.5f),.01f,0);
                var piso = art.Box("Pedra lavada · passeio público",p,new(passo,.06f,fundo),cor,
                    true,"ExposedPaving",new(passo*.47f,fundo*.47f));
                art.MarkFootFloor(piso,Piso.Stone);
            }
        }

        private void AssentarPraca(int indice, bool leve)
        {
            Largo largo = Largos[indice];
            Rect a = largo.Planta;
            Color filete = indice == 0 ? Brisa : indice == 1 ? Marinho : Argila;
            float meio = a.center.x;
            PisoPublico(new(meio,0,a.center.y),a.width,a.height,Pavement);
            for (int lado=-1; lado<=1; lado+=2)
            {
                float z = a.center.y + lado*(a.height*.5f - .44f);
                art.OndaDePedra(new(meio,.048f,z),a.width - .91f,filete,lado < 0);
                if (!leve)
                    art.MosaicoUrbano(new(meio,.048f,z-lado*.34f),a.width-.91f,.073f,Brass);
                float x = meio + lado*(a.width*.5f - .29f);
                art.MosaicoUrbano(new(x,.048f,a.center.y),.19f,a.height-.42f,filete);
            }

            // Visual e ponto de interação compartilham a mesma origem.
            art.BancoDaPraca(largo.Banco + Vector3.up*.04f,filete);
            if (indice == 0)
            {
                // A fonte antiga só tinha o collider. A rota até a porta do
                // hotel não pode ser calculada através da bacia.
                art.AddNavigationBox(new(-56,.27f,39),Quaternion.identity,new(6.35f,.54f,4.15f));
                art.AddNavigationBox(new(-56,.27f,39),Quaternion.identity,new(4.15f,.54f,6.35f));
                CanteiroBaixo(new(-65.25f,0,38.35f),filete);
            }
            else if (indice == 1)
            {
                // Duas velas de pedra, no eixo da galeria. O acesso à
                // exposição e a vaga do sedã em (-88,85) ficam livres.
                var vela = new Vector3(-108.5f,0,87.35f);
                art.Box("Velas · embasamento",vela+Vector3.up*.21f,new(4.2f,.42f,2.13f),Marinho,true);
                art.Box("Velas · mastro",vela+Vector3.up*2.9f,new(.16f,5.8f,.18f),Brass,true);
                for (int i=0; i<2; i++)
                {
                    int lado = i==0 ? -1 : 1;
                    float altura = i==0 ? 4.12f : 3.12f;
                    // O volume de colisão acompanha a parte acessível da vela.
                    art.Box("Velas · quilha",vela+new Vector3(lado*.89f,.66f,0),
                        new(1.7f,.48f,.34f),Stone,true);
                    int n = leve ? 5 : 10;
                    for (int j=0; j<n; j++)
                    {
                        float w = 1.6f - j*1.46f/n;
                        // Faixa náutica no terço superior; usa as mesmas peças e cores do monumento.
                        float fracao = (j + .5f) / n;
                        Color pano = fracao >= .62f && fracao < .86f ? (i == 0 ? Brisa : Stone) : (i == 0 ? Stone : Brisa);
                        art.BatchDecoration(vela+new Vector3(lado*(.115f+w*.5f),.90f+(j+.5f)*altura/n,0),
                            new(w,altura/n,.245f),pano);
                    }
                }
                CanteiroBaixo(new(-112.8f,0,90.95f),filete);
            }
            else
            {
                CanteiroBaixo(new(-17.3f,0,84.86f),filete);
                FeiraCoberta(new(3.4f,0,87.9f),leve);
            }
        }

        private void CanteiroBaixo(Vector3 centro, Color filete)
        {
            art.Box("Canteiro de restinga",centro+Vector3.up*.23f,new(2.85f,.46f,1.46f),Stone,true);
            art.BatchDecoration(centro+Vector3.up*.31f,new(2.88f,.10f,1.49f),filete);
            art.BatchDecoration(centro+Vector3.up*.467f,new(2.54f,.04f,1.21f),Musgo);
            for (int i=-1; i<=1; i++)
                art.Restinga(centro+new Vector3(i*.85f,.48f,0),i+1);
        }

        // O beiral forma uma rota seca à frente da porta. Os batentes estão
        // nas alas, não no percurso dos NPCs nem no giro da porta do hotel.
        private void Galeria(Vector3 entrada, float largura, int vaos, Color cor, bool curva, bool leve)
        {
            float z = entrada.z - 4.85f;
            var teto = new Vector3(entrada.x,3.14f,z + 1.302f);
            art.Box("Marquise sobre o passeio",teto,new(largura+.44f,.20f,3.08f),Stone,true);
            art.MarcarAbrigo(teto,largura+.44f,3.08f);
            art.BatchDecoration(new(entrada.x,3.14f,z-.255f),new(largura+.46f,.15f,.061f),cor);
            float passo = largura / vaos;
            for (int i=0; i<=vaos; i++)
            {
                float x = entrada.x - largura*.5f + i*passo;
                art.Box("Pilar da galeria",new(x,1.52f,z),new(.32f,3.04f,.32f),cor,true);
                art.BatchDecoration(new(x,.34f,z),new(.395f,.68f,.395f),Stone);
                art.BatchDecoration(new(x,2.99f,z),new(.46f,.21f,.46f),Stone);
                if (i == vaos) continue;
                if (curva)
                    art.ArcoDeSantaLuz(new(x+passo*.5f,2.54f,z),passo-.18f,Stone);
                else
                {
                    art.BatchDecoration(new(x+passo*.5f,2.91f,z),new(passo-.32f,.25f,.19f),cor);
                    int aletas = leve ? 3 : 6;
                    for (int j=0; j<aletas; j++)
                        art.BatchDecoration(new(x+passo*(j+.5f)/aletas,2.965f,z+1.45f),new(.097f,.165f,2.56f),cor);
                }
            }
        }

        private void CentroCivico(bool leve)
        {
            // Lobby, acesso traseiro, elevador e terraço foram preservados.
            // O vão leste da galeria termina antes da parede da oficina.
            Galeria(Hotel,12.96f,3,Argila,true,leve);
            Galeria(Museum,24f,5,Marinho,true,leve);
            PisoPublico(new(-56,0,48.28f),14.85f,5.16f,Pavement);
            art.LetrasDoCais("SANTA LUZ",new(-99,7.36f,95.89f),.86f,LinenSign,leve:leve);
            art.Box("Coroamento do museu",new(-99,7.27f,96.18f),new(12.34f,1.5f,.52f),Marinho,true);
            art.BatchDecoration(new(-99,8.04f,96.18f),new(12.65f,.13f,.68f),Brass);

            // A delegacia recebe pórticos laterais sem pilares à frente
            // da viatura estacionada, das sentinelas ou da entrada central.
            for (int lado=-1; lado<=1; lado+=2)
            {
                float x = Station.x + lado*9.56f;
                art.Box("Ala cívica",new(x,3.40f,94.91f),new(3.60f,.3f,4.05f),Marinho,true);
                art.MarcarAbrigo(new(x,3.40f,94.91f),3.6f,4.05f);
                art.BatchDecoration(new(x,3.29f,92.84f),new(3.62f,.086f,.113f),Brass);
                int n = leve ? 3 : 6;
                for (int i=0; i<n; i++)
                    art.BatchDecoration(new(x-1.39f+2.78f*i/(n-1),5.06f,96.76f),new(.11f,3.09f,.37f),Marinho);
            }
        }

        private void EixoComercial(bool leve)
        {
            Galeria(Electronics,17.4f,3,Brisa,false,leve);
            Galeria(Jeweler,15.30f,3,Brass,false,leve);
            // Uma via de pedestres na frente da Áurea; não invade a
            // cozinha da lanchonete, o beco da campanha ou a vaga do táxi.
            PisoPublico(new(1.45f,0,48.84f),21.86f,4.15f,Stone);
            PisoPublico(new(.57f,0,41.23f),20.10f,11f,Pavement);
            for (int lado=-1; lado<=1; lado+=2)
                for (int i=0; i<7; i++)
                {
                    float x = -4.24f + lado*.49f, z = 37.16f + 2.02f*i;
                    art.MosaicoUrbano(new(x,.047f,z),.75f,.31f,i%2==0 ? Brisa : Brass,30*lado);
                }

            RelevoDaAurea(CostaInteriorPlan.Find(Jeweler));
            // A loja de informática conserva as aletas verticais.
            for (int s=-1; s<=1; s+=2)
            {
                var p = new Vector3(Electronics.x + s*7.76f, 9.48f, Electronics.z-2.17f);
                art.BatchDecoration(p,new(1.19f,.96f,.29f),Marinho);
                for (int j=-1; j<=1; j++)
                    art.BatchDecoration(p + new Vector3(j*.32f,0,-.176f),new(.11f,.78f,.095f),Brass);
            }
        }

        private void MoldurarVitrineDaAurea(Vector3 vitrine, float vao, Color cor)
        {
            // O terceiro montante vira o travessão; o centro da mostra fica
            // aberto à altura dos olhos, sem alterar o vidro ou a persiana.
            const float espessura = .065f;
            float lado = vao*.23f;
            for (int s=-1; s<=1; s++)
            {
                if (s == 0)
                    art.BatchDecoration(vitrine + Vector3.up*.47f,new(2f*lado+espessura,espessura,.048f),cor);
                else
                    art.BatchDecoration(vitrine + Vector3.right*(s*lado),new(espessura,1.45f,.048f),cor);
            }
        }

        private void RelevoDaAurea(CostaInteriorPlan planta)
        {
            if (planta == null || !planta.Vertical) return;
            // Quatro módulos por lado como antes. A chapa apoia na verga do
            // segundo andar; os frisos em degraus já não repetem a informática.
            float segundoAndar = planta.Y(1);
            for (int lado=-1; lado<=1; lado+=2)
            {
                var p = new Vector3(planta.Entry.x+lado*(planta.Width*.5f-1.24f),
                    segundoAndar+2.73f,planta.Front-.08f);
                art.BatchDecoration(p,new(1.62f,.81f,.18f),Marinho);
                for (int ordem=0; ordem<3; ordem++)
                    art.BatchDecoration(p + new Vector3(0,-.22f+ordem*.22f,-.106f),
                        new(1.32f-ordem*.31f,.075f,.063f),Brass);
            }
        }

        private void FeiraCoberta(Vector3 p, bool leve)
        {
            art.Box("Pavilhão dos ofícios",p+Vector3.up*3.12f,new(8.86f,.22f,5.33f),Argila,true);
            art.MarcarAbrigo(p+Vector3.up*3.12f,8.86f,5.33f);
            art.BatchDecoration(p+new Vector3(0,3.11f,-2.69f),new(8.74f,.17f,.12f),Brass);
            for (int lado=-1; lado<=1; lado+=2)
            {
                float x = lado*3.87f;
                for (int s=-1;s<=1;s+=2)
                    art.Box("Esteio da feira",p+new Vector3(x,1.52f,s*2.18f),new(.18f,3.04f,.18f),Marinho,true);
                var balcao = p+new Vector3(lado*2.76f,.56f,.31f);
                art.Box("Produtos da feira",balcao,new(1.49f,1.12f,3.04f),Stone,true);
                for (int j=-1; j<=1; j++)
                    Engradado(balcao+new Vector3(0,.56f,j*.88f),j == 0 ? Brass : Terracotta);
            }
            int panos = leve ? 9 : 17;
            for (int i=0; i<panos; i++)
            {
                float x=-4.29f+(i+.5f)*8.58f/panos;
                // O pano desce sobre cada balcão, mantendo a linha superior no beiral.
                float caimento=.19f+.21f*(1f-Mathf.Clamp01(Mathf.Abs(Mathf.Abs(x)-2.03f)/2.3f));
                art.BatchDecoration(p+new Vector3(x,3.02f-caimento*.5f,-2.53f),
                    new(8.58f/panos,caimento,.16f),i%2==0 ? Stone : Brisa);
            }
            art.BatchDecoration(p+new Vector3(0,3.55f,-2.38f),new(5.28f,.73f,.13f),Marinho);
            art.Sign("FEIRA DOS OFÍCIOS",p+new Vector3(0,3.57f,-2.46f),.168f,LinenSign);
        }

        private void ReconstruirVila(int indice, bool leve)
        {
            Vector3 casa = Estate[indice];
            Color cor = indice == 0 ? Argila : indice == 1 ? Musgo : Brisa;
            float cume = indice == 0 ? 1.60f : indice == 1 ? 1.19f : 1.86f;
            var eixo = casa + new Vector3(0,4.31f,3.5f);
            // A peça colidível recebe a mesma inclinação da água do telhado.
            // O Box não pode fazer bake antes da rotação.
            const float meia = 5.85f;
            float angulo = Mathf.Atan2(cume,meia)*Mathf.Rad2Deg;
            float comp = Mathf.Sqrt(meia*meia + cume*cume);
            for (int s=-1; s<=1; s+=2)
            {
                Vector3 p = eixo + new Vector3(0,cume*.5f,s*meia*.5f);
                var giro = Quaternion.Euler(angulo*s,0,0);
                var dimensao = new Vector3(16.65f,.18f,comp+.045f);
                var aba = art.Box("Vila · telha de barro",p,dimensao,indice==2 ? Marinho : Terracotta,
                    true,bake:false);
                aba.transform.localRotation = giro;
                art.AddNavigationBox(aba.transform.position,giro,dimensao);
                art.EmpenaDaVila(eixo+new Vector3(7.94f*s,-.018f,0),11.30f,cume,Stone);
                art.BatchDecoration(eixo+new Vector3(0,-.041f,s*meia),new(16.67f,.13f,.15f),cor);
                // Alpendre, jardim e venezianas ocupam as alas; corredor
                // central livre para o giro da porta e os 4 destinos de rotina.
                float x = casa.x + s*5.44f;
                var teto = new Vector3(x,2.97f,casa.z-3.50f);
                art.Box("Vila · alpendre",teto,new(5.2f,.17f,2.67f),cor,true);
                art.MarcarAbrigo(teto,5.2f,2.67f);
                for(int t=-1; t<=1; t+=2)
                {
                    art.Box("Vila · esteio",new(x+t*2.17f,1.47f,casa.z-4.62f),new(.17f,2.94f,.17f),Stone,true);
                    art.BatchDecoration(new(x+t*2.17f,2.795f,casa.z-4.62f),new(.35f,.18f,.35f),Stone);
                }
                int ripas = leve ? 3 : 7;
                for (int j=0; j<ripas; j++)
                    art.BatchDecoration(new(casa.x+s*7.29f,1.11f+j*1.12f/(ripas-1),casa.z-2.29f),
                        new(.88f,.087f,.089f),cor);
                if (indice != 1 || s > 0)
                {
                    var caixa = new Vector3(x,.279f,casa.z-4.62f);
                    art.Box("Jardineira da varanda",caixa,new(3.56f,.56f,.45f),cor,true);
                    art.BatchDecoration(caixa+Vector3.up*.283f,new(3.36f,.062f,.35f),Musgo);
                    if (!leve) art.Restinga(caixa+Vector3.up*.31f,indice);
                }
            }
            art.BatchDecoration(eixo+Vector3.up*(cume+.073f),new(16.8f,.2f,.38f),cor);
            float de = indice == 0 ? 35.74f : 129.74f;
            float ate = casa.z - 5.05f;
            PisoPublico(new(casa.x,0,(de+ate)*.5f),16.56f,ate-de,Pavement);
            for (int s=-1; s<=1; s+=2)
                art.MosaicoUrbano(new(casa.x+s*1.44f,.047f,(de+ate)*.5f),.16f,ate-de,cor);
        }

        private void PassagensDeBairro()
        {
            // O beco da relíquia fica livre atrás da Vila 02 e as duas
            // residências de furtividade mantêm seus vãos e coordenadas.
            PisoPublico(new(-86.55f,0,150.75f),44.3f,2.37f,Stone);
            PisoPublico(new(-55.05f,0,128.34f),35.02f,2.69f,Pavement);
            PisoPublico(new(-86.2f,0,140.83f),2.07f,17.23f,Pavement);
            PisoPublico(new(-113.23f,0,49.55f),4.81f,16.43f,Pavement);
            for (int i=0; i<3; i++)
            {
                Vector3 p = Estate[i]+new Vector3(0,.048f,-6.17f);
                art.OndaDePedra(p,13.7f,i==2 ? Brisa : Argila,false);
            }
        }
    }
}
