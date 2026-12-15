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
    }
}
