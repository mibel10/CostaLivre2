using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaTemporada temporadaSolo = new();
        private int quadroDaTemporada = -1;
        private CostaTemporada.Vista vistaTemporadaSolo;
        private const string PilotoSolo = "local";

        private CostaTemporada.Vista TemporadaAtual
        {
            get
            {
                if (session.Online)
                    return session.TemporadaRecebida;
                if (quadroDaTemporada != Time.frameCount)
                {
                    quadroDaTemporada = Time.frameCount;
                    vistaTemporadaSolo = temporadaSolo.Para(PilotoSolo, Time.unscaledTime);
                }
                return vistaTemporadaSolo;
            }
        }

        private Vector3? CheckpointDaTemporada => TemporadaAtual is { ativo: true } v ? v.alvo : null;

        private void AtualizarTemporadaSolo()
        {
            if (session.Online || inMenu || overlay != FieldOverlay.None || pausedForFocus || deathScreen.BlocksGameplay)
                return;
            var estado = temporadaSolo.Estado(PilotoSolo);
            var modo = CostaTemporada.ModoDaEtapa(estado.etapa);
            if (estado.ativo && EmModoLocal(modo) && temporadaSolo.Avancar(PilotoSolo, PosicaoDeProva(modo), Time.unscaledTime))
                ShowWorldNotice(L("Championship stage finished", "Etapa do campeonato concluída"));
        }

        private void DesenharTemporada()
        {
            var v = TemporadaAtual;
            DrawServiceFrame(L("COASTAL CHAMPIONSHIP", "CAMPEONATO DA ORLA"), 345);
            if (v == null)
            {
                EndServiceFrame();
                return;
            }
            GUI.Label(new Rect(22, 57, 560, 24), L($"Season {v.numero} · {v.pontos} points", $"Temporada {v.numero} · {v.pontos} pontos"));
            string estado = v.eliminado ? L("Eliminated · 45 points required for the final", "Eliminado · A final exige 45 pontos") :
                v.terminou ? L("Final completed", "Final concluída") :
                CostaTemporada.Nome(v.etapa) + " · " + CostaProvas.Nome(CostaTemporada.ModoDaEtapa(v.etapa));
            GUI.Label(new Rect(22, 92, 570, 24), estado);
            if (!string.IsNullOrEmpty(v.lider))
                GUI.Label(new Rect(22, 122, 570, 24), L($"Leader {v.lider} · {v.pontosDoLider} points", $"Líder {v.lider} · {v.pontosDoLider} pontos"));
            if (v.ultimoTempo > 0)
                GUI.Label(new Rect(22, 150, 570, 24), L($"Last stage {v.ultimoTempo:F2}s", $"Última etapa {v.ultimoTempo:F2}s"));
            if (v.ativo)
            {
                if (CostaUi.Button(new Rect(22, 192, 265, 42), L("Follow checkpoints", "Seguir checkpoints"), serviceButton))
                {
                    cityMap.ClearWaypoint();
                    CloseOverlay();
                }
                if (CostaUi.Button(new Rect(305, 192, 277, 42), L("Cancel attempt", "Cancelar tentativa"), serviceButton))
                {
                    if (session.Online) session.Request("temporada_cancelar", v.numero);
                    else temporadaSolo.Cancelar(PilotoSolo);
                }
            }
            else if (!v.terminou && !v.eliminado && !RachaEmCurso)
            {
                if (CostaUi.Button(new Rect(22, 192, 265, 42), L("Enter stage", "Entrar na etapa"), serviceButton))
                {
                    if (session.Online) session.Request("temporada_inscrever", v.numero * 4 + v.etapa);
                    else
                    {
                        criadorSolo.Cancelar(1);
                        temporadaSolo.Inscrever(PilotoSolo, L("You", "Você"), v.etapa);
                    }
                    cityMap.ClearWaypoint();
                    CloseOverlay();
                }
            }
            if (!session.Online || session.AdministraClube)
            {
                bool habilitado = GUI.enabled;
                GUI.enabled = habilitado && v.podeReiniciar;
                if (CostaUi.Button(new Rect(22, 251, 265, 42), L("New season", "Nova temporada"), serviceButton))
                {
                    if (session.Online) session.Request("temporada_nova", v.numero);
                    else temporadaSolo.Reiniciar();
                }
                GUI.enabled = habilitado;
                string aviso = session.Online ? session.CurrentNotice : "";
                if (aviso.Length == 0 && !v.podeReiniciar)
                    aviso = L("A result is required and all attempts must be inactive.",
                        "É preciso ter um resultado e nenhuma tentativa em andamento.");
                GUI.Label(new Rect(22, 300, 560, 25), aviso);
            }
            EndServiceFrame();
        }

        private string StatusTemporada() => TemporadaAtual is { ativo: true } v
            ? $"{CostaTemporada.Nome(v.etapa)} · {L("Checkpoint", "Checkpoint")} {v.proximo + 1} · {v.tempo:F1}s" : "";
    }
}
