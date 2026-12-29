using UnityEngine;

namespace CostaLivre
{
    internal static class CostaPostosVeiculares
    {
        private static readonly long Civis = MascaraDosCivis();

        private static long MascaraDosCivis()
        {
            long mascara = 0;
            foreach (var modelo in CostaDealership.Catalog)
                if ((uint)modelo.VehicleIndex < CostaVehicle.GarageSize)
                    mascara |= 1L << modelo.VehicleIndex;
            return mascara;
        }

        internal static bool Civil(int indice) =>
            (uint)indice < CostaVehicle.GarageSize && (Civis & (1L << indice)) != 0;

        internal static Vector3 Ponto(int regiao, bool manutencao)
        {
            var posto = CostaEnderecos.Postos[regiao];
            var p = manutencao ? posto.Cobertas[0] : posto.Externas[0];
            return new Vector3(p.X, 0f, p.Z);
        }

        internal static Vector3 PontoTreinoNaVaga(int regiao)
        {
            var vaga=CostaEnderecos.Postos[regiao].Externas[1];
            return new Vector3(vaga.X,0f,vaga.Z);
        }

        internal static Vector3 PontoLavagem(int regiao)
        {
            var vaga=CostaEnderecos.Postos[regiao].Externas[2];
            return new Vector3(vaga.X,0f,vaga.Z);
        }

        // A lavagem ocupa a vaga R2 existente, sem reservar, bloquear ou
        // alterar a lógica de retirada. A área não cruza o ponto de combustível.
        internal static bool NoPontoLavagem(Vector3 posicao,float velocidade)
        {
            if(!float.IsFinite(velocidade)||Mathf.Abs(velocidade)>CostaCondicaoVeicular.VelocidadeDeServico||
                !float.IsFinite(posicao.x)||!float.IsFinite(posicao.y)||!float.IsFinite(posicao.z)||
                Mathf.Abs(posicao.y)>.8f)return false;
            for(int i=0;i<CostaEnderecos.Postos.Length;i++)
            {
                Vector3 d=posicao-PontoLavagem(i);
                if(d.x*d.x+d.z*d.z<=1.45f*1.45f)return true;
            }
            return false;
        }

        internal static bool MaisProximo(Vector3 posicao, out Vector3 ponto, bool manutencao = false)
        {
            ponto = default;
            if (!float.IsFinite(posicao.x) || !float.IsFinite(posicao.z)) return false;
            float melhor = float.PositiveInfinity;
            bool achou = false;
            for (int i = 0; i < CostaEnderecos.Postos.Length; i++)
            {
                Vector3 candidato = Ponto(i, manutencao);
                float dx = candidato.x - posicao.x, dz = candidato.z - posicao.z;
                float distancia = dx * dx + dz * dz;
                if (!(distancia < melhor)) continue;
                melhor = distancia;
                ponto = candidato;
                achou = true;
            }
            return achou;
        }

        internal static bool NoPonto(Vector3 posicao, bool manutencao)
        {
            if (!float.IsFinite(posicao.x) || !float.IsFinite(posicao.y) || !float.IsFinite(posicao.z) || Mathf.Abs(posicao.y) > .8f)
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
