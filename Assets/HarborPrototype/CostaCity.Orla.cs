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
        private static readonly Color PedraDaSerra = new(.234f,.359f,.313f);
        private static readonly Color SerraDistante = new(.349f,.465f,.501f);
        // Percurso: pórtico do porto → clube e boteco → arquivo no hospital →
        // varandas dos quiosques da entrega. As interações e os pontos de retorno
        // continuam sendo os de CostaSede, CostaInvestigacao e CostaEntregaOrla.
        private IEnumerable<float> CenografiaDaOrla()
        {
            bool leve = RuaLeve;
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
    }
}

