using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool SaidaPorPortaDisponivel => car != null && !car.IsBike && !car.Wrecked &&
            !car.FuelBurning && !car.AcrobaciaPendente && IndiceCivilDaCondicao() >= 0 &&
            CostaLadoAoDescer.Estacionado(car.SignedSpeed) && Lazer22Livre &&
            !entradaP1Suspensa && !trocandoSlot && !photoActive && !pursuit && wantedLevel == 0;

        private bool EscolherSaidaDoCarro(int ladoPadrao, out int lado, out UnityEngine.Vector3 saida)
        {
            if (SaidaPorPortaDisponivel)
            {
                var direcao = MovementInput();
                int pedido = CostaLadoAoDescer.Preferencia(car.SignedSpeed, direcao.x, direcao.y);
                if (pedido != 0 && car.TryExit(car.Root.position, car.Root.rotation, pedido, out saida))
                {
                    lado = pedido;
                    return true;
                }
            }
            return car.TryBestExit(ladoPadrao, out lado, out saida);
        }

        private string DicaDeSairDoCarro(string sair) => textoConducao.Acao(sair, SaidaPorPortaDisponivel
            ? L("Exit · Steer left/right to choose door", "Sair · Vire esq./dir. para escolher a porta")
            : L("Exit", "Sair"));
    }
}
