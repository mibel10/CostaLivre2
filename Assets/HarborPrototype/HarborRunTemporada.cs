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
            DesenharAndamentoDaTemporada(v);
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
                menu.GaragemTexto(new Rect(22, 300, 560, 25), aviso);
            }
            EndServiceFrame();
        }

        private enum EstadoDeEtapa { Pendente, Proxima, EmCurso, Concluida, Eliminada }

        private static EstadoDeEtapa EstadoVisualDaEtapa(CostaTemporada.Vista v, int etapa) =>
            v.terminou || etapa < v.etapa ? EstadoDeEtapa.Concluida :
            etapa > v.etapa ? EstadoDeEtapa.Pendente :
            v.eliminado ? EstadoDeEtapa.Eliminada :
            v.ativo ? EstadoDeEtapa.EmCurso : EstadoDeEtapa.Proxima;

        private static int PontosQueFaltam(CostaTemporada.Vista v) =>
            CostaTemporada.Minimo - System.Math.Clamp(v.pontos, 0, CostaTemporada.Minimo);

        private void DesenharAndamentoDaTemporada(CostaTemporada.Vista v)
        {
            for (int i = 0; i <= CostaTemporada.Final; i++)
            {
                var etapa = EstadoVisualDaEtapa(v, i);
                float x = 22f + i * 142f;
                bool atual = etapa is EstadoDeEtapa.Proxima or EstadoDeEtapa.EmCurso;
                menu.GaragemCartao(new Rect(x, 54f, 134f, 45f), painelPrincipal: atual);
                string rotulo = i switch
                {
                    0 => L("1 · Road", "1 · Rodovia"),
                    1 => L("2 · Channel", "2 · Canal"),
                    2 => L("3 · Rooftops", "3 · Terraços"),
                    _ => L("4 · Final", "4 · Final"),
                };
                string progresso = etapa switch
                {
                    EstadoDeEtapa.Concluida => L("Completed", "Concluída"),
                    EstadoDeEtapa.EmCurso => L("In progress", "Em andamento"),
                    EstadoDeEtapa.Proxima => L("Next stage", "Próxima etapa"),
                    EstadoDeEtapa.Eliminada => L("Eliminated", "Eliminado"),
                    _ => L("Upcoming", "A seguir"),
                };
                menu.GaragemTexto(new Rect(x + 7f, 54f, 121f, 23f), rotulo, destaque: atual);
                menu.GaragemTexto(new Rect(x + 7f, 76f, 121f, 20f), progresso);
            }

            string etapaAtual = v.terminou ? L("Final completed", "Final concluída") :
                v.eliminado ? L("Eliminated from the final", "Eliminado da final") :
                CostaTemporada.Nome(v.etapa) + " · " + CostaProvas.Nome(CostaTemporada.ModoDaEtapa(v.etapa));
            menu.GaragemTexto(new Rect(22, 103, 558, 27), etapaAtual, destaque: true);
            int faltam = PontosQueFaltam(v);
            string pontos = L($"Season {v.numero} · {v.pontos} points", $"Temporada {v.numero} · {v.pontos} pontos");
            string corte = v.terminou ? "" : v.eliminado ? L($"Final cutoff: {CostaTemporada.Minimo} points", $"Corte da final: {CostaTemporada.Minimo} pontos") :
                faltam == 0 ? L("Final points requirement met", "Pontuação para a final atingida") :
                L($"{faltam} more to reach the final cutoff", $"Faltam {faltam} para o corte da final");
            menu.GaragemTexto(new Rect(22, 133, 246, 23), pontos);
            menu.GaragemTexto(new Rect(274, 133, 306, 23), corte);
            if (v.ultimoTempo > 0)
                menu.GaragemTexto(new Rect(22, 158, 246, 23),
                    L($"Last stage: {v.ultimoTempo:F2}s", $"Última etapa: {v.ultimoTempo:F2}s"));
            if (!string.IsNullOrEmpty(v.lider))
                menu.GaragemTexto(new Rect(274, 158, 306, 23),
                    L($"Leader: {v.lider} · {v.pontosDoLider} pts", $"Líder: {v.lider} · {v.pontosDoLider} pts"));
        }

        private string StatusTemporada() => TemporadaAtual is { ativo: true } v
            ? $"{CostaTemporada.Nome(v.etapa)} · {L("Checkpoint", "Checkpoint")} {v.proximo + 1} · {v.tempo:F1}s" : "";
    }
}
