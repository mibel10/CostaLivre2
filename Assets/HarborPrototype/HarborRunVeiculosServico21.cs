using UnityEngine;
using Modelo = CostaLivre.CostaVehicle.Style;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private float proximoRetornoSolo21;
        private readonly float[] abandonadoDesdeSolo21 = new float[CostaVehicle.ModeloServicoCount];

        private void RecuperarFrotaDeServicoSolo21()
        {
            float agora = Time.time;
            if (session.Online || session.Hosting || soloFleet == null || agora < proximoRetornoSolo21)
                return;
            proximoRetornoSolo21 = agora + 1f;
            bool mudou = false;
            for (int i = 0; i < CostaVehicle.ModeloServicoCount; ++i)
            {
                var veiculo = soloFleet[CostaVehicle.PrimeiroServicoSolo + i];
                Vector3 pos = veiculo.Root.position;
                if (vehicleMotion.Active || veiculo == car || veiculo.FuelBurning || veiculo.Speed > .12f ||
                    !veiculo.Wrecked && (pos - veiculo.Home).sqrMagnitude < 9f ||
                    PertoPeloOcupante21(player, pos, veiculo.Home) || PertoPeloOcupante21(secondPlayer, pos, veiculo.Home))
                {
                    abandonadoDesdeSolo21[i] = 0f;
                    continue;
                }
                if (abandonadoDesdeSolo21[i] <= 0f)
                {
                    abandonadoDesdeSolo21[i] = agora;
                    continue;
                }
                if (agora < abandonadoDesdeSolo21[i] + 18f ||
                    !veiculo.PodeRestaurarEm(veiculo.Home, Quaternion.Euler(0, veiculo.RumoDeOrigem, 0), null)) continue;
                veiculo.Reset();
                abandonadoDesdeSolo21[i] = 0f;
                mudou = true;
            }
            if (mudou) Physics.SyncTransforms();
        }

        private static bool PertoPeloOcupante21(CharacterController pessoa, Vector3 de, Vector3 para)
        {
            if (pessoa == null) return false;
            Vector3 pos = pessoa.transform.position;
            return (pos - de).sqrMagnitude < 90f * 90f || (pos - para).sqrMagnitude < 90f * 90f;
        }

        private void MontarVeiculosDeServico21(CostaVehicle[] frota)
        {
            // Voltar alguns metros das estações preserva a área de aceitar o
            // contrato e deixa o jogador alinhar no acostamento sem obstáculos.
            Vector3 carga = CostaCargas21.Rotas[CostaCargas21.Frete].Base - Vector3.forward * 10f;
            Vector3 guincho = CostaCargas21.Rotas[CostaCargas21.Guincho].Base + Vector3.forward * 10f;
            Vector3 hospital = CostaServicos21.Base(CostaServicos21.Emergencia) +
                Vector3.right * 4.4f + Vector3.back * 2f;
            Criar(Modelo.Caminhao, carga, 0f, new(.28f,.44f,.52f));
            Criar(Modelo.Guincho, guincho, 180f, new(.91f,.56f,.17f));
            Criar(Modelo.Ambulancia, hospital, 0f, new(.87f,.92f,.92f));

            void Criar(Modelo modelo, Vector3 posicao, float rumo, Color cor) =>
                frota[CostaVehicle.IndiceServico21(modelo, false)] =
                    new CostaVehicle(harbor, transform, posicao, rumo, cor, style: modelo);
        }
    }
}
