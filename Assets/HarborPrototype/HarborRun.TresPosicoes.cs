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
            node.Id == "minigame_basket" && CostaWorldInteractive.IsOpen(node, InteriorHour) && PodeTreinarTresPosicoes
                ? textoConducao.Acao(usar, crouching ? L("Three-spot practice","Treino de três posições")
                    : L("Free throws · Crouch for three spots","Lances livres · Agache para treinar")) : null;

        private void EscolherBasqueteSolo()
        {
            Vector3 p = player.transform.position;
            bool treino = PodeTreinarTresPosicoes && crouching &&
                worldInteractive.FindNearby(p, false)?.Id == "minigame_basket";
            StartMinigame(() => minigames.StartBasketball(RewardWorldActivity, followCamera, p,
                treino ? MostrarResultadoTresPosicoes : null));
        }

        private void MostrarResultadoTresPosicoes(int cestas, int tentadas)
        {
            ShowWorldNotice(L($"Three spots · {cestas}/3 baskets · {tentadas}/3 shots",
                $"Três posições · {cestas}/3 cestas · {tentadas}/3 arremessos"));
        }
    }
}
