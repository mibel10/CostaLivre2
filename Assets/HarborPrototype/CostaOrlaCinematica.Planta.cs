using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Cenografia em metros, apoiada nas estruturas que a versão base já monta.
    // Nenhuma peça vira colisor, gatilho, origem de missão ou fonte de NavMesh.
    internal static class CostaPlantaDaOrlaCinematica
    {
        internal enum Material { Pedra, Latonado, Azul, Ceramica, Madeira, Vidro, Lente }
        internal enum Perfil { Caixa, Octogono, Cilindro }
        internal readonly struct Peca
        {
            internal readonly Vector3 Centro, Medida;
            internal readonly Material Superficie;
            internal readonly Perfil Forma;
            internal readonly float Giro;
            internal Peca(Vector3 centro, Vector3 medida, Material superficie, Perfil forma, float giro) =>
                (Centro, Medida, Superficie, Forma, Giro) = (centro, medida, superficie, forma, giro);
        }

        internal readonly struct Letra
        {
            internal readonly string Texto;
            internal readonly Vector3 Centro;
            internal readonly float Tamanho, Giro;
            internal Letra(string texto, Vector3 centro, float tamanho, float giro = 0) =>
                (Texto, Centro, Tamanho, Giro) = (texto, centro, tamanho, giro);
        }

        internal sealed class Trecho
        {
            internal readonly string Nome;
            internal readonly Vector3 Centro;
            internal readonly List<Peca> Pecas = new();
            internal readonly List<Letra> Placas = new();
            internal readonly List<Vector3> Luzes = new();
            internal Trecho(string nome, Vector3 centro) => (Nome, Centro) = (nome, centro);
            internal void P(float x, float y, float z, float largura, float altura, float fundo, Material mat,
                Perfil forma = Perfil.Caixa, float giro = 0) =>
                Pecas.Add(new Peca(new(x, y, z), new(largura, altura, fundo), mat, forma, giro));
        }

        internal const float LadoSeguroDoPasseio = 62.05f;
        internal const float LadoDaPista = 62.4f;
        internal const float EntradaDoPasseio = 59.06f;
        internal const float DistanciaDeDetalhe = 126f;
        internal const float DistanciaDaLuz = 13.6f;

        internal static Trecho[] Montar() => new[] { Parada(), Fachadas(), Mercado(), Postes() };

        private static Trecho Parada()
        {
            var t = new Trecho("Linha 02 · marquise e sinal", new(29, 2.8f, 36.9f));
            // Sobre a marquise existente. Preserve o banco e a altura livre.
            t.P(29,3.02f,36.91f,6.63f,.22f,2.52f,Material.Azul);
            t.P(29,3.164f,36.93f,6.48f,.071f,2.45f,Material.Pedra);
            t.P(29,2.986f,35.604f,5.78f,.026f,.04f,Material.Lente);
            t.P(29,3.076f,35.596f,6.47f,.049f,.068f,Material.Latonado);
            t.P(29,3.42f,36.081f,3.4f,.46f,.17f,Material.Azul);
            t.P(29,3.198f,35.969f,3.43f,.042f,.076f,Material.Latonado);
            t.Placas.Add(new("LINHA 02  ·  CALÇADÃO",new(29,3.42f,35.981f),.112f));
            for (int i = 0; i < 9; i++)
                t.P(26.20f + i*.70f,3.247f,36.93f,.08f,.09f,2.31f,i % 2 == 0 ? Material.Latonado : Material.Madeira);
            t.Luzes.Add(new Vector3(29, 2.70f, 36.13f));
            return t;
        }

        private static Trecho Fachadas()
        {
            var t = new Trecho("Sede da Orla · boteco e fachada costeira",new(43,4.2f,46));
            var sede = CostaOrlaPorto.Clube;
            float face = sede.Frente;
            // Sacada ornamental no nível das coberturas; não interfere no
            // letreiro personalizável ou nas duas portas da sede.
            t.P(sede.X,3.23f,face-.26f,7.95f,.23f,1.08f,Material.Pedra);
            t.P(sede.X,3.29f,face-.806f,7.78f,.055f,.08f,Material.Latonado);
            t.P(sede.X,4.18f,face-.76f,7.74f,.065f,.11f,Material.Azul);
            t.P(sede.X,3.52f,face-.762f,7.72f,.08f,.07f,Material.Azul);
            for (int i=0; i<13; i++)
                t.P(sede.X-3.72f+i*.62f,3.85f,face-.767f,.045f,.698f,.053f,
                    i%3==0 ? Material.Latonado : Material.Azul);
            for (int lado=-1; lado<=1; lado+=2)
            {
                float x=sede.X+lado*3.81f;
                t.P(x,4.17f,face-.386f,.066f,.086f,.74f,Material.Azul);
                t.P(sede.X+lado*2.60f,3.62f,face-.397f,.87f,.45f,.50f,Material.Ceramica,Perfil.Octogono);
                t.P(sede.X+lado*2.60f,3.865f,face-.395f,.97f,.095f,.57f,Material.Pedra,Perfil.Octogono);
            }
            t.P(sede.X,3.181f,face-.714f,6.34f,.024f,.055f,Material.Lente);
            t.Luzes.Add(new(sede.X,3.13f,face-.63f));

            // No balcão real, acima das superfícies que já formam o boteco.
            var b = CostaSede.Boteco;
            t.P(b.x,2.59f,b.z+2.12f,5.55f,.078f,.16f,Material.Latonado);
            t.P(b.x,2.555f,b.z+2.056f,4.95f,.036f,.066f,Material.Lente);
            for (int ala=-1; ala<=1; ala+=2)
            {
                float x=b.x+ala*1.66f;
                t.P(x,1.88f,b.z+2.47f,1.78f,1.20f,.102f,Material.Azul);
                t.P(x,1.31f,b.z+2.361f,1.86f,.08f,.28f,Material.Madeira);
                t.P(x,1.78f,b.z+2.361f,1.86f,.066f,.28f,Material.Madeira);
                for (int i=0; i<5; i++)
                    Garrafa(t,x-.68f+.34f*i,1.35f+(i%2)*.47f,b.z+2.33f,i);
            }
            t.Luzes.Add(new(b.x,2.53f,b.z+2.15f));

            // Ritmo de brises e peitoris no lado leste do hospital, ancorado
            // nas duas faixas de piso existentes; não cobre a entrada do sul.
            var h=CostaInteriorPlan.Hospital;
            for(int i=0; i<4; i++)
            {
                float z=h.Front+2.32f+i*3.38f;
                t.P(h.Right+.33f,6.15f,z,.42f,4.22f,.116f,Material.Azul);
                t.P(h.Right+.45f,4.08f,z,.52f,.18f,1.12f,Material.Pedra);
                t.P(h.Right+.45f,7.31f,z,.52f,.16f,1.12f,Material.Pedra);
                t.P(h.Right+.536f,6.16f,z,.098f,4.14f,.091f,Material.Latonado);
            }
            t.P(h.Right+.316f,8.504f,h.Front+7.46f,.19f,.043f,10.55f,Material.Lente);
            return t;
        }

        private static void Garrafa(Trecho t,float x,float y,float z,int especie)
        {
            float h=.142f+.028f*(especie%3);
            t.P(x,y+h*.5f,z,.12f,h,.12f,especie%2==0 ? Material.Ceramica : Material.Vidro,Perfil.Octogono);
            t.P(x,y+h+.029f,z,.052f,.058f,.052f,Material.Latonado,Perfil.Octogono);
            t.P(x,y+h*.50f,z-.062f,.084f,.05f,.011f,Material.Pedra);
        }

        private static Trecho Mercado()
        {
            var t = new Trecho("Mercado das Velas · quiosques", new(58.5f,1,59));
            for(int i=2; i<=5; i++)
            {
                Vector3 baseAntiga=CostaEntregaOrla.PontosSeguros[i];
                float x=baseAntiga.x+3.5f, z=baseAntiga.z, h=baseAntiga.y;
                Material tinta=i%2==0 ? Material.Azul : Material.Ceramica;
                // Máximo X = 58.99: fora do corredor caminhável (59.06+).
                // Máximo Y abaixo do teto: nenhum obstáculo no parkour.
                t.P(x+.032f,h-.13f,z,.089f,.163f,3.72f,tinta);
                t.P(x+.145f,h-.261f,z,.29f,.079f,3.68f,Material.Latonado);
                t.P(x+.190f,h-.31f,z,.11f,.024f,3.45f,Material.Lente);
                t.P(x+.197f,.214f,z,.32f,.427f,3.42f,Material.Azul);
                for(int r=0; r<11; r++)
                    t.P(x+.364f,.212f,z-1.62f+r*.324f,.043f,.395f,.069f,Material.Madeira);
                if(i!=3 && i!=4)
                    continue;
                // Vitrine-cenário de balcão para cada quiosque alto, sem
                // converter as plataformas sólidas em salas atravessáveis.
                t.P(x+.077f,h*.49f,z,.118f,h*.50f,3.30f,Material.Vidro);
                t.P(x+.238f,.529f,z,.39f,.099f,3.64f,Material.Pedra);
                t.P(x+.224f,.772f,z,.36f,.068f,3.11f,Material.Madeira);
                for(int lado=-1; lado<=1; lado+=2)
                    t.P(x+.225f,h*.49f,z+lado*1.71f,.35f,h*.69f,.095f,tinta);
                for(int item=0; item<7; item++)
                {
                    float zz=z-1.30f+item*.43f;
                    if(i==3)
                    {
                        t.P(x+.28f,.84f,zz,.179f,.073f,.31f,Material.Madeira);
                        t.P(x+.298f,.924f,zz,.106f,.099f,.112f,item%2==0 ? Material.Ceramica : Material.Latonado,Perfil.Cilindro);
                    }
                    else
                        for(int caixa=0; caixa<3; caixa++)
                            t.P(x+.219f+.083f*(caixa%2),.866f+.079f*(caixa/2),zz+caixa*.083f-.081f,
                                .103f,.107f,.109f,caixa%2==0 ? Material.Ceramica : Material.Latonado,Perfil.Octogono);
                }
                t.Placas.Add(new(i==3 ? "CAFÉ DA MARÉ" : "FRUTAS DA ORLA",new(x+.081f,h-.128f,z),.071f,-90f));
                t.Luzes.Add(new(x+.42f,h-.38f,z));
            }
            return t;
        }

        private static Trecho Postes()
        {
            var t=new Trecho("Alameda de lanternas · Linha 02",new(62.23f,2,54));
            foreach(float z in new[] {42.15f, 49.35f, 57.63f, 65.0f})
            {
                const float x=62.23f;
                // Base no último 35 cm junto à guia da Av. 67, fora
                // da faixa de passagem x=59,06..62,05. Braço acima de 3,18 m.
                t.P(x,.078f,z,.32f,.156f,.32f,Material.Pedra,Perfil.Octogono);
                t.P(x,.279f,z,.258f,.318f,.258f,Material.Azul,Perfil.Octogono);
                t.P(x,1.921f,z,.115f,3.21f,.115f,Material.Azul,Perfil.Cilindro);
                t.P(x,3.154f,z,.18f,.053f,.18f,Material.Latonado,Perfil.Octogono);
                t.P(x-.275f,3.491f,z,.66f,.11f,.104f,Material.Azul);
                t.P(x-.558f,3.454f,z,.10f,.227f,.108f,Material.Latonado);
                t.P(x-.561f,3.361f,z,.45f,.104f,.39f,Material.Azul,Perfil.Octogono);
                t.P(x-.561f,3.272f,z,.338f,.11f,.303f,Material.Lente,Perfil.Octogono);
                t.P(x-.561f,3.208f,z,.347f,.041f,.313f,Material.Latonado,Perfil.Octogono);
                t.Luzes.Add(new(x-.561f,3.15f,z));
            }
            return t;
        }

        internal static float Distancia2(Vector3 alvo,Vector3 vista,Vector3? segunda)
        {
            float d=(alvo-vista).sqrMagnitude;
            return segunda.HasValue ? Mathf.Min(d,(alvo-segunda.Value).sqrMagnitude) : d;
        }
    }
}
