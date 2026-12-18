#if UNITY_STANDALONE_LINUX
using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // Uses only the opt-in batch Player with an isolated save profile.
        private void ValidarDia24NoPlayer()
        {
            Verificar21(PodeConsultarAchados24, "Dia24: caderno indisponível no Modo Livre");
            AbrirCadernoDosAchados24();
            Verificar21(overlay == FieldOverlay.Achados24, "Dia24: caderno não abriu");
            CloseOverlay();
            var catalogo = CostaSegredos24.Todos;
            Vector3 origem = player.transform.position;
            int carteira = jobs.Account.cash, antigos = jobs.Account.relics;
            var chao = new Vector3[catalogo.Length];
            for (int i = 0; i < chao.Length; i++)
                Verificar21(AssentarAchado24(catalogo[i].Posicao, out chao[i]),
                    "Dia24: esconderijo sem piso livre: " + catalogo[i].NomePt);

            int pago = 0;
            foreach (int i in new[] { 0, 7 })
            {
                player.enabled = false;
                player.transform.position = chao[i] + Vector3.up * .04f;
                player.enabled = true;
                grounded = true;
                Physics.SyncTransforms();
                revisarAchadosApos24 = 0f;
                AtualizarVisuaisDosAchados24();
                Verificar21(AchadoAoAlcance24(player.transform.position) == i && TentarColetarAchado24(),
                    "Dia24: não foi possível coletar " + catalogo[i].NomePt);
                pago += catalogo[i].Premio;
                Verificar21((jobs.Account.segredos24 & (1 << i)) != 0 && jobs.Account.cash == carteira + pago,
                    "Dia24: descoberta e dinheiro não foram confirmados juntos");
                Verificar21(!TentarColetarAchado24() && !visuaisDosAchados24[i].activeSelf,
                    "Dia24: segunda coleta ou visual ainda ativo");
            }
            Verificar21((jobs.Account.ownedVehicles & (1 << catalogo[0].Veiculo)) != 0 &&
                jobs.Account.relics == antigos, "Dia24: carro ausente ou relíquias antigas alteradas");
            player.enabled = false;
            player.transform.position = origem;
            player.enabled = true;
            Physics.SyncTransforms();
            Debug.Log("COSTA_DIA24_RUNTIME_OK: caderno, piso de 20 achados, duas coletas, recompensa e garagem.");
        }
    }
}
#endif
