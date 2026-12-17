using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // Duas pistas sobre os eixos de CostaTrafficViagens (+/- 2,25).
        // Faixas externas de emergência e passeio, sem estreitar as rotas
        // da escolta nem criar juntas físicas no contato das rodas.
        internal const float MeiaPista = 4.5f;
        private const float RecuoCruzamento = 11.5f;

        private static bool PasseioLivre(float z)
        {
            foreach (var bairro in Districts)
                if (Mathf.Abs(z-bairro.Center) < RecuoCruzamento ||
                    Mathf.Abs(Mathf.Abs(z-bairro.Center)-26f) < 3.5f ||
                    Mathf.Abs(z-(bairro.Area.yMin+6)) < 2.7f ||
                    Mathf.Abs(z-(bairro.Area.yMax-6)) < 2.7f) return false;
            return Mathf.Abs(z-HighwayStart-5) > 2.7f;
        }

        private IEnumerable<float> MontarPistas(CostaWorldBuildSlice fatia)
        {
            // Não pintar sob os retornos da via local. Cada módulo cabe em
            // uma célula de 24 m e reutiliza o quad de sinalização do porto.
            float inicio = HighwayStart;
            bool leve = RuaLeve;
            Color acostamento = new(.315f,.318f,.326f), passeio = new(.53f,.515f,.45f);
            for (int i = 0; i <= Districts.Length; i++)
            {
                float fim = i == Districts.Length ? HighwayEnd-.6f : Districts[i].Center-RecuoCruzamento;
                for (float z = inicio; z < fim; z += 15f)
                {
                    float comprimento = Mathf.Min(15f,fim-z);
                    float centro = z+comprimento*.5f;
                    for (int lado=-1; lado<=1; lado+=2)
                    {
                        art.PinturaDoPorto(HighwayX+lado*.135f,centro,.118f,comprimento,NeonGold);
                        art.PinturaDoPorto(HighwayX+lado*MeiaPista,centro,.17f,comprimento,LinenSign);
                        art.PisoDaRodovia(HighwayX+lado*5.8f,centro,2.38f,comprimento,acostamento,false);
                        art.PinturaDoPorto(HighwayX+lado*7.1f,centro,.17f,comprimento,LinenSign);
                        art.PisoDaRodovia(HighwayX+lado*8.34f,centro,2.26f,comprimento,passeio,true);
                        if (comprimento >= 7)
                        {
                            // Marcadores de borda nas baias. Não afetam a suspensão.
                            int n = leve ? 1 : 3;
                            for (int m=0;m<n;m++)
                                art.BatchDecoration(new(HighwayX+lado*6.78f,.022f,
                                    z+comprimento*(m+.5f)/n),new(.29f,.01f,.38f),LinenSign, fine:true);
                        }
                    }
                    if (fatia.Exhausted)
                    {
                        yield return (z+comprimento-HighwayStart)/(HighwayEnd-HighwayStart);
                        fatia.BeginFrame();
                    }
                }
                if (i == Districts.Length) break;
                var distrito = Districts[i];
                AcessoDaRodovia(distrito);
                inicio = distrito.Center+RecuoCruzamento;
            }
            // Quatro depressões nos cantos da aproximação. Cada marca tem
            // o mesmo registro espacial do respingo, sem collider adicional.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                art.ImprimirRua(HarborBlockout.Marca.Poca, new(HighwayX + lado * 3.65f, .004f,
                    HighwayEnd - (lado < 0 ? 19f : 22f)), .83f, 3.15f, lado * 3f);
                art.ImprimirRua(HarborBlockout.Marca.Poca, new(HighwayX + lado * 4.12f, .004f,
                    HighwayEnd - (lado < 0 ? 3.8f : 2.4f)), .57f, 1.48f, 0f);
            }
            // Desaceleração perceptível antes da cancela de fim de mapa.
            for (int i=0;i<7;i++)
                art.PinturaDoPorto(HighwayX+MeiaPista*.5f,HighwayEnd-5f-i*(1.35f+i*.34f),
                    3.94f,.27f,i%2==0 ? NeonGold : LinenSign);
        }

        private void AcessoDaRodovia(District distrito)
        {
            for (int lado=-1; lado<=1; lado+=2)
            {
                float x = HighwayX+lado*2.25f, z = distrito.Center;
                // As saídas são bilaterais. Livre a caixa de conflito de 9 x 9 m.
                for (int passo = 0; passo < 11; passo++)
                {
                    var (faixa, ordem) = CostaOrlaPorto.TracoDaFaixa(passo, 5, (int)z + lado);
                    art.FaixaDePedestres(HighwayX+faixa*.84f,z-lado*7.45f,.43f,2.65f,LinenSign,ordem);
                    art.FaixaDePedestres(HighwayX+lado*7.45f,z+faixa*.84f,2.65f,.43f,LinenSign,ordem);
                }
                art.PinturaDoPorto(x,z-lado*9.46f,4.15f,.43f,LinenSign);
                art.PinturaDoPorto(HighwayX-lado*9.46f,z-lado*2.25f,.43f,4.15f,LinenSign);
                // Seta de aproximação. A ponta encontra a haste, sem placas coplanares.
                float ponta = z-lado*16.5f;
                art.PinturaDoPorto(x,ponta-lado*1.42f,.28f,2.84f,LinenSign);
                for (int s=-1;s<=1;s+=2)
                    art.PinturaDoPorto(x+s*.51f,ponta-lado*.60f,.23f,1.33f,LinenSign,-s*lado*31);
                // Totens às margens alinhados com o pórtico, fora de travessias
                // e antes do ponto de decisão nos dois sentidos de viagem.
                Vector3 eixo = new(HighwayX+lado*9.6f,0,z-lado*26f);
                art.Box("Marco rodoviário",eixo+Vector3.up*1.27f,new(.18f,2.54f,.18f),Zinco,true);
                art.BatchDecoration(eixo+Vector3.up*2.48f,new(3.67f,1.1f,.16f),Marinho);
                art.BatchDecoration(eixo+Vector3.up*1.94f,new(3.67f,.13f,.21f),distrito.Accent);
                art.Sign(distrito.Name.ToUpperInvariant(),eixo+new Vector3(0,2.48f,-.11f*lado),
                    .155f,LinenSign,lado==1 ? 0 : 180);
            }
        }
    }
}
