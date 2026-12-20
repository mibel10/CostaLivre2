using UnityEngine;

namespace CostaLivre
{
    // As mesmas regras de espaço e veículos valem para local, controle e sala online.
    internal static class CostaMareAltaMundo
    {
        internal static Vector3 Alvo(CostaMareAltaEtapa etapa, int slot) => slot == 0
            ? new Vector3(etapa.X, etapa.Y, etapa.Z)
            : new Vector3(etapa.NavegadorX, etapa.NavegadorY, etapa.NavegadorZ);

        internal static bool Perto(Vector3 pos, Vector3 alvo, float raio, float toleranciaVertical)
        {
            float dx = pos.x - alvo.x, dz = pos.z - alvo.z;
            return Mathf.Abs(pos.y - alvo.y) <= toleranciaVertical && dx * dx + dz * dz <= raio * raio;
        }

        internal static CostaMareAltaAmostra Amostrar(CostaMareAltaEtapa etapa, Vector3 pos,
            bool presente, bool pe, bool carro, Vector3 posCarro, float velCarro,
            bool lancha, Vector3 posLancha, float velLancha)
        {
            if (!presente) return default;
            if (etapa == null) return new CostaMareAltaAmostra(true, false, false);
            Vector3 alvo = Alvo(etapa, 0);
            bool piloto = etapa.Modo switch
            {
                CostaMareAltaModo.Road => carro && Mathf.Abs(velCarro) <= etapa.VelocidadeMaxima &&
                    Perto(posCarro, alvo, etapa.Raio, 1.55f),
                CostaMareAltaModo.Boat => lancha && Mathf.Abs(velLancha) <= etapa.VelocidadeMaxima &&
                    Perto(posLancha, alvo, etapa.Raio, 1.10f),
                _ => pe && Perto(pos, alvo, etapa.Raio, 1.25f),
            };
            return new CostaMareAltaAmostra(true, piloto,
                pe && Perto(pos, Alvo(etapa, 1), etapa.NavegadorRaio, 1.25f));
        }
    }
}
