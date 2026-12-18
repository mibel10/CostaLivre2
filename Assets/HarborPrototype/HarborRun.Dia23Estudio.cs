using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // No online authority, borrowed world, campaign or gameplay reward.
        // In-menu and overlays deliberately permitted so editors can inspect drafts.
        private bool ContextoCriativo23 => worldReady && enteredRun && !blockingWorldLoad &&
            !worldLoading && !trocandoSlot && IsSinglePlayer &&
            !session.Hosting && !session.Connecting && !session.EmRetomada && !session.Migrating &&
            CampanhaPrincipalPausada && !CenaLocalIsolada && !AberturaAtiva &&
            cinematics?.Active != true && !CampaignShowcaseActive && !UsandoPlanoSolo &&
            secondPlayer == null && player != null && !deathScreen.BlocksGameplay &&
            football == null && !EstouNaLancha && !Mergulhando && !boliche22.Ativo && !ceu22.Ativo &&
            minigames?.BlocksWorld != true && sinucaSolo22 == null && !TemProfissaoAtiva && !RachaEmCurso &&
            !FreteAtivo && !chamado.Ativo && !harborJob && jobs?.InProgress != true && sideJobs?.Active != true &&
            !CheckpointDaProva.HasValue && !CheckpointDaTemporada.HasValue && encounter?.Active != true &&
            state is not (RunState.Delivered or RunState.Caught);

        private Vector3? AlvoCriativo23 => PontoMissaoCriada23 ?? PontoCorridaCriada23;

        private void AbrirEstudioCriativo23()
        {
            if (!ContextoCriativo23 || !inMenu || !pauseMenu) return;
            ResumeRun();
            OpenOverlay(FieldOverlay.Criadores23);
        }

        private void DesenharEstudioCriativo23()
        {
            DrawServiceFrame(L("CREATOR STUDIO", "ESTÚDIO DE CRIAÇÃO"), 355, temaPausa: true);
            try
            {
                if (overlay != FieldOverlay.Criadores23) return;
                if (MissaoCriada23Ativa || CorridaCriada23Ativa)
                {
                    menu.GaragemTexto(new Rect(18, 52, 579, 35), MissaoCriada23Ativa
                        ? StatusMissaoCriada23 : StatusCorridaCriada23, destaque: true);
                    menu.GaragemTexto(new Rect(18, 96, 579, 26),
                        L("The timer is paused. Your saved draft stays intact.",
                          "O relógio está pausado. Seu rascunho salvo continua intacto."));
                    if (menu.GaragemBotao(new Rect(18, 143, 580, 46),
                        L("Resume test", "Continuar teste"), 23434, destaque: true, centralizar: true))
                        CloseOverlay();
                    else if (menu.GaragemBotao(new Rect(18, 201, 580, 46),
                        L("Cancel current test", "Cancelar teste atual"), 23435, centralizar: true))
                    {
                        CancelarAtividadesCriadas23();
                        CloseOverlay();
                        ShowWorldNotice(L("Test cancelled. Draft kept.", "Teste cancelado. Rascunho mantido."));
                    }
                    return;
                }
                menu.GaragemTexto(new Rect(18, 52, 580, 29),
                    L("Create and play in solo Free Roam.", "Crie e jogue no Modo Livre solo."), destaque: true);
                Acao(100, L("Mission editor", "Editor de missões"),
                    L("Place objectives around the world.", "Monte objetivos pelo mapa."), 23431, () => AbrirEditorMissoes23());
                Acao(165, L("Race creator", "Criador de corridas"),
                    L("Save your own routes and take them for a spin.", "Salve seus trajetos e teste no volante."),
                    23432, () => OpenOverlay(FieldOverlay.Corridas23));
                Acao(230, L("Director · photo & free camera", "Diretor · foto e câmera livre"),
                    L("Frame an image or record and play a camera path.", "Enquadre uma foto ou grave e reproduza um movimento de câmera."),
                    23433, () =>
                    {
                        CloseOverlay();
                        if (!TentarAbrirDiretor23()) OpenOverlay(FieldOverlay.Criadores23);
                    });
                menu.GaragemTexto(new Rect(18, 303, 572, 25),
                    L("Local drafts and tests. No multiplayer or cash rewards.",
                      "Rascunhos e testes locais. Sem multiplayer nem prêmio em dinheiro."));

                void Acao(float y, string titulo, string dica, int foco, System.Action abrir)
                {
                    menu.GaragemCartao(new Rect(15, y, 584, 55));
                    menu.GaragemTexto(new Rect(26, y + 3, 548, 21), dica);
                    if (menu.GaragemBotao(new Rect(24, y + 23, 564, 28), titulo, foco, centralizar: false))
                    {
                        if (ContextoCriativo23) abrir();
                        else CloseOverlay();
                    }
                }
            }
            finally { EndServiceFrame(); }
        }

        private void CancelarAtividadesCriadas23()
        {
            CancelarMissaoCriada23();
            CancelarCorridaCriada23();
        }
    }
}
