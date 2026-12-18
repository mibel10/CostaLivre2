using UnityEngine;
using static CostaLivre.CostaText;
using Circuito = CostaLivre.CostaCircuitoDoMorro31;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Circuito circuitoDoMorro31;

        private Vector3? AlvoDoCircuito31 => circuitoDoMorro31.Ativo ? MarcoDoCircuito31(circuitoDoMorro31.Proximo) : null;

        private static Vector3 MarcoDoCircuito31(int indice)
        {
            var p = Circuito.Ponto(indice);
            return new Vector3(p.x, p.y, p.z);
        }

        private static string NomeMarcoCircuito31(int indice) => indice switch
        {
            1 => L("Square", "Praça"),
            2 => L("Maré Court", "Quadra da Maré"),
            _ => L("Upper terrace", "Patamar do Morro")
        };

        private static bool PertoMarcoCircuito31(int indice, Vector3 pos) =>
            Circuito.Perto(indice, pos.x, pos.y, pos.z);

        private bool PodeUsarCircuito31 => Lazer22Livre && !ceu22.Ativo && !boliche22.Ativo &&
            !AberturaAtiva && !pursuit && wantedLevel == 0 && car == null && grounded &&
            rollClock <= 0f && !Sliding;

        private void AtualizarCircuito31()
        {
            if (!circuitoDoMorro31.Ativo) return;
            // Abrir mapa ou pausa não perde carimbos; troca de contexto, sim.
            if (!IsSinglePlayer || !CampanhaPrincipalPausada || CenaLocalIsolada ||
                !enteredRun || secondPlayer != null || deathScreen.BlocksGameplay ||
                trocandoSlot || worldLoadFailed || pursuit || wantedLevel > 0 ||
                car != null || TemProfissaoAtiva || RachaEmCurso || FreteAtivo ||
                harborJob || jobs.InProgress || encounter.Active || chamado.Ativo ||
                MissaoCriada23Ativa || CorridaCriada23Ativa || football != null ||
                ceu22.Ativo || boliche22.Ativo || minigames?.BlocksWorld == true ||
                CheckpointDaTemporada.HasValue || CheckpointDaProva.HasValue ||
                (player.transform.position - MarcoDoCircuito31(0)).sqrMagnitude > 105f * 105f)
            {
                circuitoDoMorro31.Cancelar();
                ShowWorldNotice(L("Hill walk ended.", "Circuito do Morro encerrado."));
            }
        }

        private bool UsarCircuito31()
        {
            if (!PodeUsarCircuito31) return false;
            Vector3 pos = player.transform.position;
            if (!PertoMarcoCircuito31(0, pos) &&
                (!circuitoDoMorro31.Ativo || !PertoMarcoCircuito31(circuitoDoMorro31.Proximo, pos)))
                return false;
            switch (circuitoDoMorro31.Usar(pos.x, pos.y, pos.z, GuardarCircuito31))
            {
                case Circuito.Resultado.Iniciou:
                    ShowWorldNotice(L("Hill walk started · Visit the square", "Circuito do Morro iniciado · Vá até a praça"));
                    return true;
                case Circuito.Resultado.Carimbou:
                    ShowWorldNotice(L("Stop stamped!", "Parada carimbada!"));
                    return true;
                case Circuito.Resultado.Cancelou:
                    ShowWorldNotice(L("Hill walk cancelled.", "Circuito do Morro cancelado."));
                    return true;
                case Circuito.Resultado.Concluiu:
                case Circuito.Resultado.FalhaAoSalvar:
                    // A confirmação já informa sucesso/falha e mantém o último carimbo ao falhar.
                    return true;
                default:
                    return false;
            }
        }

        private bool GuardarCircuito31() => TryRewardWorldActivity(Circuito.Recompensa,
            L($"Hill walk completed · +${Circuito.Recompensa}", $"Circuito do Morro concluído · +${Circuito.Recompensa}"));

        private string DicaCircuito31(Vector3 pos, string usar)
        {
            if (!PodeUsarCircuito31) return "";
            if (PertoMarcoCircuito31(0, pos))
                return textoConducao.Acao(usar, circuitoDoMorro31.Ativo
                    ? L("Cancel hill walk", "Cancelar Circuito do Morro") : L("Start hill walk", "Iniciar Circuito do Morro"));
            return circuitoDoMorro31.Ativo && PertoMarcoCircuito31(circuitoDoMorro31.Proximo, pos)
                ? textoConducao.Acao(usar, L("Stamp stop", "Carimbar parada")) : "";
        }

        private string StatusCircuito31()
        {
            int etapa = circuitoDoMorro31.Proximo;
            return L($"Hill walk · {etapa}/{Circuito.Total} · {NomeMarcoCircuito31(etapa)}",
                $"Circuito do Morro · {etapa}/{Circuito.Total} · {NomeMarcoCircuito31(etapa)}");
        }
    }
}
