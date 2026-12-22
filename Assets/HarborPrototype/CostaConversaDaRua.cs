using System;

namespace CostaLivre
{
    internal static class CostaConversaDaRua
    {
        internal const float Janela = 11f;
        internal static bool AindaPode(float passou, bool mesmaPessoa, bool mesmaConta) =>
            float.IsFinite(passou) && passou >= 0f && passou <= Janela && mesmaPessoa && mesmaConta;

        internal static bool PodeMarcarDica(bool mapa, bool gps, bool obrigatorio, bool missao,bool aberto=true) =>
            mapa && !gps && !obrigatorio && !missao && aberto;

        internal static bool DicaDisponivel(bool feiraNoturna,bool atendimentoAberto,float hora)=>
            atendimentoAberto&&(!feiraNoturna||CostaFeiraDoBeco.Abre(hora));

        internal static bool PrecisaDeCuidados(int vida,int maximo) =>
            maximo>0&&vida>0&&vida<maximo&&(long)vida*100<=55L*maximo;

        internal static float Nota(float x,float z,bool abrigo,bool chuva,bool cuidado=false,bool precisa=false,float altura=0f)
        {
            if(!float.IsFinite(altura)||Math.Abs(altura)>25f)return float.PositiveInfinity;
            float d=x*x+z*z;
            float minimo=cuidado&&precisa?2.5f:9f;
            if (!float.IsFinite(d) || d < minimo*minimo || d > 155f*155f || cuidado&&!precisa) return float.PositiveInfinity;
            // Uma pessoa ferida recebe indicação de um serviço real antes
            // da dica turística, mesmo que esteja chovendo.
            // A vantagem de estar logo acima/abaixo não transforma o patamar
            // em um vizinho no mesmo piso. Mantém destinos reais nas rampas.
            d+=altura*altura*6f;
            if(cuidado)return d-50000f;
            return d + (chuva && !abrigo || !chuva && abrigo ? 25000f : 0f);
        }

        internal static int Rumo(float x, float z)
        {
            if (!float.IsFinite(x) || !float.IsFinite(z) || Math.Abs(x)+Math.Abs(z) < .001f)
                return -1;
            return (int)Math.Floor((Math.Atan2(x,z)*4 / Math.PI + 8.5) % 8);
        }
    }
}
