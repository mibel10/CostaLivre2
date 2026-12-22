using System;

namespace CostaLivre
{
    internal static class CostaProntidaoDaGaragem
    {
        // Nenhum ponto: veículo não apropriado para a sugestão. Só filtra,
        // não bloqueia a retirada manual (a garagem continua aceitando todos).
        internal static int Nota(float combustivel,float desgaste,float avaria,float velocidade,
            float distancia2,bool pneusLivres)
        {
            if (!pneusLivres || !float.IsFinite(combustivel) || !float.IsFinite(desgaste) ||
                !float.IsFinite(avaria) || !float.IsFinite(velocidade) || !float.IsFinite(distancia2) ||
                combustivel < .22f || combustivel > 1f || desgaste is < 0f or > .65f ||
                avaria is < 0f or > .60f || Math.Abs(velocidade) > .30f || distancia2 < 0f)
                return -1;
            int estado = (int)(combustivel * 500f + (1f-desgaste)*300f + (1f-avaria)*200f);
            int proximidade = (int)Math.Max(0f, 100f-distancia2*.025f);
            return estado + proximidade + (distancia2 <= 25f*25f ? 2000 : 0);
        }
    }
}
