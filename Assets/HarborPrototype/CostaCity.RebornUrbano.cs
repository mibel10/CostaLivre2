using System.Collections.Generic;
using UnityEngine;
using Piso = CostaLivre.CostaAcousticScene.Floor;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        private IEnumerable<float> RenovarSantaLuz()
        {
            bool leve = RuaLeve;
            // Só a construção é parcelada; o conjunto de colisores, as
            // alturas e os pontos de atividade são idênticos em todo perfil.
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

            // As vitrines e letreiros continuam sendo os das lojas que
            // realmente abrem. Aletas de cobre e treliça nas empenas.
            foreach (Vector3 entrada in new[] { Jeweler, Electronics })
            {
                float n = entrada == Jeweler ? 6.13f : 9.48f;
                for (int s=-1; s<=1; s+=2)
                {
                    var p = new Vector3(entrada.x + s*7.76f, n, entrada.z-2.17f);
                    art.BatchDecoration(p,new(1.19f,.96f,.29f),Marinho);
                    for (int j=-1; j<=1; j++)
                        art.BatchDecoration(p + new Vector3(j*.32f,0,-.176f),new(.11f,.78f,.095f),Brass);
                }
            }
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
