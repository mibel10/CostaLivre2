using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Uma unidade = um metro. A mesma referência da cápsula de HarborRun define
    // as proporções arquitetônicas; a altura do avatar animado pode variar.
    internal static class CostaEscalaHumana
    {
        internal const float Altura = 1.80f;
        internal const float Parapeito = Altura * .60f;
        internal const float VaoDaPorta = Altura + .32f;
        internal const float SobToldo = Altura + .72f;
        internal const float Assento = Altura * .25f;
    }

    internal sealed partial class CostaCity
    {
        private static readonly Color Brisa = new(.158f,.445f,.446f);
        private static readonly Color PedraDaSerra = new(.234f,.359f,.313f);
        private static readonly Color SerraDistante = new(.349f,.465f,.501f);
        // Percurso: pórtico do porto → clube e boteco → arquivo no hospital →
        // varandas dos quiosques da entrega. As interações e os pontos de retorno
        // continuam sendo os de CostaSede, CostaInvestigacao e CostaEntregaOrla.
        private IEnumerable<float> CenografiaDaOrla()
        {
            bool leve = RuaLeve;
            EntradaDoPorto();
            LimitesDeSantaLuz(leve);
            yield return .71f;
            float anterior = HighwayStart;
            for (int i = 0; i < Districts.Length; i++)
            {
                Rect area = Districts[i].Area;
                // Taludes dos dois lados da estrada. O pé nunca entra na faixa
                // transitável; os cortes terminam antes dos bairros seguintes.
                float z = area.yMin;
                float extensao = z-anterior-.16f;
                art.Serra(new(HighwayArea.xMin-.04f,0,anterior+.08f), -90, extensao, 66, 12, 3+i, PedraDaSerra, leve);
                art.Serra(new(HighwayArea.xMax+.04f,0,z-.08f), 90, extensao, 71, 7, 5+i, Musgo, leve);
                art.Serra(new(area.xMin-.04f,0,z), -90, area.height, 59, 17+3*i, i*1.73f, PedraDaSerra, leve);
                // O cais de Calado vê o mar; os demais bairros têm uma faixa
                // de restinga baixa entre o muro e a lâmina d'água.
                if (i != RegiaoCalado)
                    art.Serra(new(area.xMax+.04f,0,area.yMax), 90, area.height, 31, 6, 2+i, Musgo, leve);
                anterior = area.yMax;
                yield return .75f + .08f*i;
            }
            art.Serra(new(-182,0,HighwayEnd+.04f), 0, 272, 89, 26, 8, PedraDaSerra, leve);
            yield return 1f;
        }
        private void LimitesDeSantaLuz(bool leve)
        {
            art.Serra(new(-152.04f,0,-67), -90, 235, 49, 15, .65f, PedraDaSerra, leve);
            art.Serra(new(25,0,-64.04f), 180, 205, 57, 13, 3.9f, PedraDaSerra, leve);
            // Contrafortes na saída da cidade. O vão do viaduto fica livre.
            art.Serra(new(-176,0,HighwayStart+.05f), 0, 121, 31, 8, 1.7f, Musgo, leve);
            art.Serra(new(12,0,HighwayStart+.05f), 0, 66, 31, 6, 4.1f, PedraDaSerra, leve);
            // Segunda linha mais azul e alta: mantém paralaxe vista da roda
            // gigante. Dividida em trechos para a câmera recusar os distantes.
            for (int i=0; i<4; i++)
            {
                float x = i < 2 ? -179 : -142;
                art.Serra(new(x,0,-128 + 250*i), -90, 274, 118, 41 + 4*i, 8.6f+i, SerraDistante, leve);
            }
            art.Serra(new(102,0,-100), 180, 320, 128, 42, 2.87f, SerraDistante, leve);
            // Pés submersos antes da borda da lâmina d’água (x=218), além da ilha (x≤179).
            art.Serra(new(211,0,184), 90, 154, 47, 14, 2.3f, SerraDistante, leve, cabo:true);
            art.Serra(new(212,0,373), 90, 96, 72, 21, 9.6f, SerraDistante, leve, cabo:true);
        }
        private void EntradaDoPorto()
        {
            // A pintura industrial se transforma na faixa de Santa Luz entre
            // a última marca do cais (z=18) e a transversal Rua do Mercado.
            for (int i=0;i<3;i++)
            {
                float z = 20.6f + 1.92f*i;
                art.BatchDecoration(new(0,.013f,z), new(.115f,.025f,1.05f), i == 0 ? Brass : LinenSign);
            }
            for (int s=-1;s<=1;s+=2)
            {
                art.BatchDecoration(new(s*4.36f,.013f,20.7f),new(.105f,.025f,6.82f),Brass);
                for (int j=0;j<5;j++)
                    art.BatchDecoration(new(s*4.97f,.013f,18.38f+j*1.18f), new(.77f,.024f,.31f), Brass);
                float x=s*5.92f;
                art.BatchDecoration(new(x,2.66f,21.64f),new(.29f,5.32f,.31f),Marinho);
                art.BatchDecoration(new(x,.39f,21.64f),new(.56f,.78f,.56f),Zinco);
                art.BatchDecoration(new(x,.81f,21.64f),new(.48f,.13f,.48f),Brass);
                art.BatchDecoration(new(x,4.81f,21.64f),new(.61f,.23f,.53f),Brisa);
            }
            art.BatchDecoration(new(0,5.36f,21.64f),new(12.43f,1.01f,.29f),Marinho);
            art.BatchDecoration(new(0,5.87f,21.64f),new(12.67f,.09f,.52f),Brass);
            art.LetrasDoCais("SANTA LUZ",new(0,5.36f,21.47f),.652f,LinenSign);
            art.LetrasDoCais("PORTO",new(0,5.36f,21.81f),.652f,LinenSign,180);
            for (int s=-1;s<=1;s+=2)
                for (int i=0;i<3;i++)
                    art.BatchDecoration(new(s*4.42f,5.16f+i*.19f,21.64f), new(2.2f-.41f*i,.084f,.332f),
                        i==0 ? Brisa : Brass);
            // Réguas de carga e vias de pedestre; nada atravessa o portão móvel do píer.
            for (int i=0; i<9; i++)
                art.BatchDecoration(new(-3.2f+.8f*i,.013f,25.28f),new(.44f,.024f,1.12f),LinenSign);
        }
        private void PortalDaRodovia(string nome, float z, Color tinta, bool volta=false)
        {
            const float altura = 5.52f;
            for (int s=-1; s<=1; s+=2)
            {
                float x = HighwayX + 9.53f*s;
                art.BatchDecoration(new(x,altura*.5f,z),new(.214f,altura,.235f),Zinco);
                art.BatchDecoration(new(x,.33f,z),new(.462f,.66f,.461f),Pavement);
                art.BatchDecoration(new(x,altura-.24f,z),new(.519f,.255f,.413f),Marinho);
            }
            art.BatchDecoration(new(HighwayX,altura,z),new(19.4f,.269f,.244f),Zinco);
            art.BatchDecoration(new(HighwayX,altura,z),new(8.4f,1.086f,.311f),Marinho);
            art.BatchDecoration(new(HighwayX,altura-.509f,z),new(8.4f,.077f,.352f),tinta);
            art.Sign(nome,new(HighwayX,altura,z+(volta ? .182f : -.182f)),.28f,LinenSign,volta?180:0);
        }
    }
}

