using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private HarborCharacter[] testemunhasDaOrla;
        private CostaInvestigacao.Caderno CadernoAtual => session.Online ? session.CadernoRecebido : jobs.Account.investigacao;
        private Vector3? AlvoInvestigacao => CadernoAtual is { caso: >= 0 and < 2, etapa: > 0 and <= 3 } c ? CostaInvestigacao.Alvo(c) : null;

        private bool PertoDaInvestigacao() => car == null && !session.UsesChaosRounds &&
            (CostaSede.Perto(player.transform.position, CostaInvestigacao.Arquivo) ||
             AlvoInvestigacao is Vector3 alvo && CostaSede.Perto(player.transform.position, alvo));

        private bool ConversarComMorador(string nome, HarborCharacter pessoa, System.Action depois = null)
        {
            if (pessoa?.Root == null || !pessoa.Root.gameObject.activeInHierarchy || car != null ||
                secondPlayer != null || inMenu || deathScreen.BlocksGameplay || cinematics.Active || vehicleMotion.Active ||
                (session.Online ? session.Local?.wantedLevel > 0 : pursuit || wantedLevel > 0)) return false;
            var cena = Resources.Load<CostaCinematic>("Harbor/Cinematics/" + nome);
            if (cena?.lines == null || cena.lines.Length != 2) return false;
            Vector3 direcao = playerBody.Root.position - pessoa.Root.position;
            direcao.y = 0;
            if (direcao.sqrMagnitude < .04f) return false;
            var anterior = pessoa.Root.rotation;
            var olhar = playerBody.Root.rotation;
            bool online = session.Online;
            pessoa.Root.rotation = Quaternion.LookRotation(direcao);
            playerBody.Root.rotation = Quaternion.LookRotation(-direcao);
            void Restaurar()
            {
                if (pessoa.Root != null) pessoa.Root.rotation = anterior;
                if (playerBody?.Root != null) playerBody.Root.rotation = olhar;
            }
            if (!cinematics.Play(cena, pessoa, player, () =>
            {
                Restaurar();
                touch?.ResetInput();
                if (online != session.Online || inMenu || deathScreen.BlocksGameplay || car != null) return;
                SetCursor(true);
                depois?.Invoke();
            }, resposta: playerBody))
            {
                Restaurar();
                return false;
            }
            SetCursor(false);
            return true;
        }

        private bool UsarInvestigacao()
        {
            if (!PertoDaInvestigacao())
                return false;
            var caso = CadernoAtual;
            if (caso.etapa == 2 && caso.caso is 0 or 1 && CostaSede.Perto(player.transform.position, CostaInvestigacao.Alvo(caso)))
            {
                int i = caso.caso * 2 + ((caso.escolhas >> (caso.caso * 2)) & 1);
                if (ConversarComMorador("pista_" + i, testemunhasDaOrla[i], () =>
                {
                    if (PertoDaInvestigacao()) OpenOverlay(FieldOverlay.Investigacao);
                })) return true;
            }
            OpenOverlay(FieldOverlay.Investigacao);
            return true;
        }

        private void DesenharInvestigacao()
        {
            var caderno = CadernoAtual;
            bool noArquivo = CostaSede.Perto(player.transform.position, CostaInvestigacao.Arquivo);
            DrawServiceFrame(L("WATERFRONT ARCHIVE", "ARQUIVO DA ORLA"), 422);
            int escolha = -1;
            if (caderno.caso >= 2)
            {
                GUI.Label(new Rect(22, 58, 568, 30), L("Both cases have been closed.", "Os dois casos foram encerrados."));
                for (int i = 0; i < 2; i++)
                    GUI.Label(new Rect(22, 94 + i * 29, 568, 24), CostaInvestigacao.Caso(i) + " · " +
                        (CostaInvestigacao.ProtegeFonte(caderno, i) ? L("source protected", "fonte protegida") :
                            L("named testimony", "depoimento identificado")));
            }
            else
            {
                GUI.Label(new Rect(22, 58, 568, 23), CostaInvestigacao.Caso(caderno.caso));
                if (noArquivo && caderno.etapa is 1 or 2)
                {
                    GUI.Label(new Rect(22, 90, 568, 30), L("Your evidence and next lead are saved.", "As pistas e o próximo destino estão salvos."));
                    if (CostaUi.Button(new Rect(22, 130, 310, 40), L("Resume investigation", "Retomar investigação"), serviceButton))
                    {
                        cityMap.Marcar(CostaInvestigacao.Alvo(caderno));
                        CloseOverlay();
                    }
                }
                else
                    escolha = DesenharPassoDoCaso(caderno);
            }
            if (noArquivo)
            {
                GUI.Label(new Rect(22, 234, 568, 25), L("Recent activity in this room", "Atividade recente nesta sala"));
                var noticias = session.Online ? session.NoticiasRecebidas : null;
                if (noticias == null || noticias.Length == 0)
                    GUI.Label(new Rect(22, 261, 568, 23), L("No recorded events", "Sem acontecimentos registrados"));
                else
                    for (int i = 0; i < noticias.Length && i < 5; i++)
                    {
                        string retorno = session.InicioDaAusencia > 0 && noticias[i].momento >= session.InicioDaAusencia
                            ? L("While away · ", "Durante a ausência · ") : "";
                        GUI.Label(new Rect(22, 262 + i * 24, 567, 23), retorno + CostaInvestigacao.NoticiaDaSala(noticias[i]));
                    }
            }
            EndServiceFrame();
            if (escolha < 0)
                return;
            if (session.Online)
                session.Request("investigar", caderno.caso * 8 + caderno.etapa * 2 + escolha);
            else if (jobs.Ledger.AvancarInvestigacao(jobs.Account, escolha, player.transform.position))
            {
                var novo = jobs.Account.investigacao;
                if (novo.etapa > 0)
                    cityMap.Marcar(CostaInvestigacao.Alvo(novo));
            }
            CloseOverlay();
        }

        private int DesenharPassoDoCaso(CostaInvestigacao.Caderno c)
        {
            bool carga = c.caso == 0;
            bool alternativa = (c.escolhas & (1 << (c.caso * 2))) != 0;
            string texto = c.etapa switch
            {
                0 => carga ? L("A boat unloaded unlisted crates at the marina.", "Um barco descarregou caixas fora do manifesto na marina.") :
                    L("Someone is signaling ships from the lookout at night.", "Alguém anda sinalizando para navios do mirante à noite."),
                1 => carga ? L("The crate has a ferry stamp and a note from the waterfront.", "A caixa traz o selo da balsa e um bilhete da orla.") :
                    L("The log mentions both a market lantern and a mechanic.", "O diário menciona uma lanterna do mercado e um mecânico."),
                2 => alternativa ? L("I saw the handoff. I'll name the buyer if you protect me.", "Eu vi a entrega. Conto quem comprou se você me proteger.") :
                    L("I kept a receipt. You can file it under my name or seal it.", "Guardei um recibo. Pode registrar no meu nome ou lacrar."),
                _ => CostaInvestigacao.ProtegeFonte(c, c.caso)
                    ? L("The archive will seal the witness name.", "O arquivo vai manter a identidade da testemunha sob sigilo.")
                    : L("The public report will credit the witness.", "O relatório público vai identificar a testemunha.")
            };
            GUI.Label(new Rect(22, 91, 574, 46), texto, serviceButton);
            string primeiro = c.etapa switch
            {
                0 => L("Accept case", "Aceitar caso"),
                1 => carga ? L("Follow the ferry stamp", "Seguir o selo da balsa") : L("Ask at the market", "Perguntar no mercado"),
                2 => L("Publish named testimony", "Publicar depoimento identificado"),
                _ => L("File report", "Arquivar relatório")
            };
            if (CostaUi.Button(new Rect(22, 147, 273, 43), primeiro, serviceButton))
                return 0;
            if (c.etapa is 1 or 2)
            {
                string segunda = c.etapa == 2 ? L("Protect the source", "Proteger a fonte") : carga ?
                    L("Follow the note", "Seguir o bilhete") : L("Talk to the mechanic", "Falar com o mecânico");
                if (CostaUi.Button(new Rect(310, 147, 277, 43), segunda, serviceButton))
                    return 1;
            }
            return -1;
        }
    }
}
