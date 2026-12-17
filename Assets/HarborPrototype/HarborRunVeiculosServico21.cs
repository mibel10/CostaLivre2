using UnityEngine;
using Modelo = CostaLivre.CostaVehicle.Style;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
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
