using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool PodeTreinarTresPosicoes => Lazer22Livre && player != null && grounded && car == null &&
            !pursuit && wantedLevel == 0 && !trocandoSlot && !photoActive && !Sliding && rollClock <= 0f &&
            !BecoAtivo && !EventoSantaLuzAtivo && !bandejaDoMorro.Ativa && !mototaxiDaMare.Ativo;

        private string DicaTresPosicoes(CostaWorldInteractive.Node node, string usar) =>
            CostaTresPosicoes.QuadraAceita(node.Id) && CostaWorldInteractive.IsOpen(node, InteriorHour) && PodeTreinarTresPosicoes
                ? textoConducao.Acao(usar, crouching ? L("Three-spot practice","Treino de três posições")
                    : L("Free throws · Crouch for three spots","Lances livres · Agache para treinar")) : null;

        private void EscolherBasqueteSolo()
        {
            Vector3 p = player.transform.position;
            bool treino = PodeTreinarTresPosicoes && crouching &&
                CostaTresPosicoes.QuadraAceita(worldInteractive.FindNearby(p, false)?.Id);
            StartMinigame(() => minigames.StartBasketball(CapturarPremioDeMinijogo(), followCamera, p,
                treino ? MostrarResultadoTresPosicoes : null));
        }

        private string DicaPesqueESolte(CostaWorldInteractive.Node node, string usar) =>
            node.Id == "minigame_fish" && PodeTreinarTresPosicoes
                ? textoConducao.Acao(usar, crouching ? L("Catch & release practice", "Treino de pesque e solte")
                    : L("Quay fishing · Crouch to practise", "Pesca no cais · Agache para treinar")) : null;

        private void EscolherPescaSolo()
        {
            bool treino = PodeTreinarTresPosicoes && crouching &&
                worldInteractive.FindNearby(player.transform.position, false)?.Id == "minigame_fish";
            StartMinigame(() => minigames.StartFishing(CapturarPremioDeMinijogo(CostaFashion.Source.Fishing), treino ? MostrarResultadoDaSoltura : null));
        }

        private void MostrarResultadoDaSoltura(int soltos, int tentativas) =>
            ShowWorldNotice(L($"Catch & release · {soltos}/{tentativas} fish released · No cash",
                $"Pesque e solte · {soltos}/{tentativas} peixes devolvidos · Sem recompensa"));

        private void MostrarResultadoTresPosicoes(int cestas, int tentadas)
        {
            ShowWorldNotice(L($"Three spots · {cestas}/3 baskets · {tentadas}/3 shots",
                $"Três posições · {cestas}/3 cestas · {tentadas}/3 arremessos"));
        }
    }
}
