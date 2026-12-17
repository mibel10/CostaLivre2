using UnityEngine;

namespace CostaLivre
{
    internal static class CostaPostosVeiculares
    {
        private static readonly int Civis = MascaraDosCivis();

        private static int MascaraDosCivis()
        {
            int mascara = 0;
            foreach (var modelo in CostaDealership.Catalog)
                if ((uint)modelo.VehicleIndex < CostaVehicle.GarageSize)
                    mascara |= 1 << modelo.VehicleIndex;
            return mascara;
        }

        internal static bool Civil(int indice) =>
            (uint)indice < CostaVehicle.GarageSize && (Civis & (1 << indice)) != 0;

        internal static Vector3 Ponto(int regiao, bool manutencao)
        {
            var posto = CostaEnderecos.Postos[regiao];
            var p = manutencao ? posto.Cobertas[0] : posto.Externas[0];
            return new Vector3(p.X, 0f, p.Z);
        }

        internal static bool NoPonto(Vector3 posicao, bool manutencao)
        {
            if (!float.IsFinite(posicao.y) || Mathf.Abs(posicao.y) > .8f)
                return false;
            for (int i = 0; i < CostaEnderecos.Postos.Length; i++)
            {
                Vector3 d = posicao - Ponto(i, manutencao);
                if (d.x * d.x + d.z * d.z <= 2.35f * 2.35f) return true;
            }
            return false;
        }

        internal static bool Cotar(Vector3 posicao, float velocidade, bool manutencao,
            CostaCondicaoVeicular.Estado estado, out int preco)
        {
            preco = 0;
            if (!float.IsFinite(velocidade) || Mathf.Abs(velocidade) > CostaCondicaoVeicular.VelocidadeDeServico ||
                !NoPonto(posicao, manutencao))
                return false;
            preco = estado.Preco(manutencao);
            return preco > 0;
        }
    }
}
