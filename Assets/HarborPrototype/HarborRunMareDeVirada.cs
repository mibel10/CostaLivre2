using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaCampaign campanhaMare;
        private CostaCampaign CampanhaAtual => session?.Online == true ? session.Campaign : campanhaMare;
        private string mareTokenRitmo;
        private CostaEntradaDePalco ingressoDaPraca;
        private float temporalCampanhaMare;
        private GameObject cargaMare, quadroMare, bloqueioMareA, bloqueioMareB;
        private GameObject reguaMare, laudoMare, mesaMare, luzMesaMare;
        private string cenarioMareAnterior;
        private int cenarioMareEtapa = -1, acesasPonteMare = -1;
        private GameObject geradorMare, gradeMare, postesMare, festaNoPier;
        private readonly GameObject[] luzesPonteMare = new GameObject[3];

        private void AtualizarCenarioMare(bool online)
        {
            string no = !online && enteredRun && !inMenu && campanhaMare != null ? campaignRunner?.NoEmExecucao : null;
            int etapa = no == null ? -1 : campaignRunner.EtapaEmExecucao;
            float chuva = no == "mare_08" ? .69f : no == "mare_14" ? .87f : no == "mare_15" ? .53f : 0f;
            temporalCampanhaMare = online ? 0f : Mathf.MoveTowards(temporalCampanhaMare, chuva, Time.unscaledDeltaTime * .25f);
            if (no == "mare_11" && etapa is 1 or 2)
                MoverCancelaMare(etapa == 1, campaignRunner.AberturaDaCancela);
            if (no == "mare_12" && luzMesaMare != null && luzMesaMare.activeSelf != campaignRunner.MesaNoVerde)
                luzMesaMare.SetActive(campaignRunner.MesaNoVerde);
            int acesas = no == "mare_14" ? campaignRunner.LuzesDaPonte : 0;
            if (no == cenarioMareAnterior && etapa == cenarioMareEtapa && acesas == acesasPonteMare)
                return;
            acesasPonteMare = acesas;
            CenarioDoDesfechoMare(no, etapa);
            cenarioMareAnterior = no;
            cenarioMareEtapa = etapa;
            if (no == "mare_03" && cargaMare == null && CostaCampaign.TryPoint("mare_alvo_pier", out Vector3 caixa))
                cargaMare = harbor.Box("Maré de Virada · equipamento municipal", caixa - Vector3.up * .37f,
                    new Vector3(1.75f, 1.38f, 1.36f), new Color(.72f,.40f,.13f), bake: false);
            if ((no == "mare_02" || no == "mare_12") && quadroMare == null && CostaCampaign.TryPoint("mare_quadro", out Vector3 quadro))
                quadroMare = harbor.Box("Maré de Virada · quadro elétrico", quadro + Vector3.up * .54f,
                    new Vector3(.48f, 1.02f, .34f), new Color(.14f,.34f,.39f), bake: false);
            if (no == "mare_09" && laudoMare == null && CostaCampaign.TryPoint("mare_laudo", out Vector3 laudo))
            {
                laudoMare = harbor.Box("Maré · laudo assinado", laudo, new Vector3(.96f, 1.21f, .048f),
                    new Color(.94f,.87f,.72f), bake: false);
                for (int i = 0; i < 5; i++)
                {
                    var linha = harbor.Box(i == 4 ? "Maré · rubrica de Rui" : "Maré · registro",
                        laudo + new Vector3(i == 4 ? .13f : 0f, .37f - .19f * i, -.03f),
                        new Vector3(i == 4 ? .43f : .71f, i == 0 ? .12f : .037f, .016f),
                        i == 4 ? new Color(.68f,.09f,.09f) : new Color(.12f,.21f,.26f), bake: false);
                    linha.transform.SetParent(laudoMare.transform, true);
                }
            }
            if (no == "mare_12" && mesaMare == null && CostaCampaign.TryPoint("mare_show", out Vector3 palco))
            {
                // A fonte do Mirante ocupa o lado leste do palco (raio de 3,35 m).
                Vector3 mesa = palco + new Vector3(-1.85f, .62f, -1.2f);
                mesaMare = harbor.Box("Maré · transmissão", mesa, new Vector3(1.3f, 1.24f, .75f),
                    new Color(.13f,.23f,.27f), bake: false);
                luzMesaMare = FaixaNeonDaMare("Maré · sinal estável", mesa + Vector3.up * .72f,
                    new Vector3(1.1f, .19f, .64f), new Color(.14f,.97f,.45f));
                luzMesaMare.transform.SetParent(mesaMare.transform, true);
                luzMesaMare.SetActive(campaignRunner.MesaNoVerde);
            }
            if (no == "mare_11" && bloqueioMareA == null && CostaCampaign.TryPoint("mare_saida", out Vector3 localA) &&
                CostaCampaign.TryPoint("mare_outro_acesso", out Vector3 localB))
            {
                // Barreiras temporárias da missão não bloqueiam a saída de outros sistemas.
                bloqueioMareA = harbor.Box("Maré de Virada · barreira 1", localA + new Vector3(1.5f,.45f,-.7f),
                    new Vector3(2.7f,.9f,.28f), new Color(.9f,.57f,.1f), bake: false);
                bloqueioMareB = harbor.Box("Maré de Virada · barreira 2", localB + new Vector3(1.5f,.45f,-.7f),
                    new Vector3(2.7f,.9f,.28f), new Color(.9f,.57f,.1f), bake: false);
            }
            if (no == "mare_05" && reguaMare == null && CostaCampaign.TryPoint("mare_regua", out Vector3 posto))
            {
                reguaMare = harbor.Box("Maré · régua de enchente", posto + Vector3.up * .86f,
                    new Vector3(.24f, 1.72f, .15f), new Color(.99f, .73f, .12f), bake: false);
                for (int i = 0; i < 6; i++)
                {
                    var escala = harbor.Box("Maré · cota", posto + Vector3.up * (.3f + .24f * i),
                        new Vector3(i % 2 == 0 ? .29f : .16f, .048f, .17f),
                        i >= 4 ? new Color(.8f,.14f,.08f) : new Color(.09f,.16f,.19f), bake: false);
                    escala.transform.SetParent(reguaMare.transform, true);
                }
            }
            laudoMare?.SetActive(no == "mare_09" && etapa == 0);
            mesaMare?.SetActive(no == "mare_12" && etapa == 2);
            reguaMare?.SetActive(no == "mare_05" && etapa < 3);
            cargaMare?.SetActive(no == "mare_03");
            quadroMare?.SetActive((no == "mare_02" || no == "mare_12") && etapa == 0);
            bloqueioMareA?.SetActive(no == "mare_11" && etapa < 2);
            bloqueioMareB?.SetActive(no == "mare_11" && etapa < 3);
        }

        private GameObject FaixaNeonDaMare(string nome, Vector3 posicao, Vector3 tamanho, Color cor)
        {
            var faixa = harbor.Box(nome, posicao, tamanho, cor, bake: false);
            if (faixa.GetComponent<Renderer>() is { } superficie)
                superficie.sharedMaterial = harbor.MaterialNeon(cor);
            return faixa;
        }

        private void CenarioDoDesfechoMare(string no, int etapa)
        {
            if (no == "mare_13" && geradorMare == null && CostaCampaign.TryPoint("porto_gerador", out var gerador) &&
                CostaCampaign.TryPoint("porto_grade", out var entrada))
            {
                gradeMare = harbor.Box("Maré · comando do portão 4", entrada + new Vector3(.55f,.68f,0),
                    new Vector3(.42f,1.36f,.35f), new Color(.17f,.34f,.43f), bake: false);
                geradorMare = harbor.Box("Maré · gerador reserva", gerador + new Vector3(0,.63f,1.04f),
                    new Vector3(1.65f,1.26f,.94f), new Color(.83f,.49f,.16f), bake: false);
                for (int i = 0; i < 5; i++)
                {
                    var grade = harbor.Box("Maré · refrigeração", gerador + new Vector3(.21f,.39f + i * .13f,.56f),
                        new Vector3(.78f,.055f,.04f), new Color(.16f,.21f,.24f), bake: false);
                    grade.transform.SetParent(geradorMare.transform, true);
                }
            }
            gradeMare?.SetActive(no == "mare_13" && etapa < 2);
            geradorMare?.SetActive(no == "mare_13" && etapa < 3);
            if (no == "mare_14" && postesMare == null)
            {
                postesMare = new GameObject("Maré · ponte das três luzes");
                postesMare.transform.SetParent(transform, false);
                for (int i = 0; i < luzesPonteMare.Length; i++)
                {
                    Vector3 poste = CostaMareDeVirada.PosteDaPonte(i) + new Vector3(-1f, 0f, 0f);
                    var coluna = harbor.Box("Maré · relé", poste + Vector3.up * 1.18f,
                        new Vector3(.32f,2.36f,.32f), new Color(.24f,.31f,.39f), bake: false);
                    coluna.transform.SetParent(postesMare.transform, true);
                    luzesPonteMare[i] = FaixaNeonDaMare("Maré · luz de serviço", poste + Vector3.up * 2.37f,
                        new Vector3(.53f,.54f,.53f), new Color(.99f,.72f,.26f));
                    luzesPonteMare[i].transform.SetParent(postesMare.transform, true);
                }
            }
            postesMare?.SetActive(no == "mare_14");
            if (no == "mare_14")
                for (int i = 0; i < luzesPonteMare.Length; i++)
                    luzesPonteMare[i].SetActive(i < acesasPonteMare);

            // Emissivos compartilhados, sem luzes dinâmicas nem pisca-pisca.
            bool orlaAcesa = no == "mare_final" || no == "mare_16" && etapa >= 2;
            if (orlaAcesa && festaNoPier == null)
            {
                festaNoPier = harbor.Box("Maré · cordão do cais", new Vector3(29f,4.85f,12f),
                    new Vector3(.044f,.044f,6f), new Color(.14f,.21f,.24f), bake: false);
                for (int i = 0; i < 7; i++)
                {
                    var luz = FaixaNeonDaMare("Maré · festa na orla", new Vector3(29f,4.71f,9.6f + i * .8f),
                        new Vector3(.19f,.26f,.19f), i % 2 == 0 ? new Color(1f,.68f,.22f) : new Color(.2f,.91f,.83f));
                    luz.transform.SetParent(festaNoPier.transform, true);
                }
            }
            festaNoPier?.SetActive(orlaAcesa);
        }

        private void MoverCancelaMare(bool norte, float abertura)
        {
            var barra = norte ? bloqueioMareA : bloqueioMareB;
            if (barra == null || !CostaCampaign.TryPoint(norte ? "mare_saida" : "mare_outro_acesso", out var baseDoEixo))
                return;
            float giro = abertura * 85f, angulo = giro * Mathf.PI / 180f;
            barra.transform.SetPositionAndRotation(baseDoEixo + new Vector3(.15f + 1.35f * Mathf.Cos(angulo),
                .45f + 1.35f * Mathf.Sin(angulo), -.7f), Quaternion.Euler(0, 0, giro));
        }

        private void LigarAtividadesMare(CostaCampaignRunner runner)
        {
            runner.AtividadeMare = AtualizarAtividadeMare;
            runner.FotografarMare = FotografarEvidenciaMare;
        }

        private bool PodeAlternarMare(bool mare) => jobs.Account.campaign?.node != null &&
            (!mare || jobs.Account.campanhaArquivada != null) && IsSinglePlayer && !session.Hosting &&
            !session.Connecting && !FreteAtivo && !harborJob && !jobs.InProgress && !encounter.Active &&
            !pursuit && wantedLevel == 0 && car == null && !EstouNaLancha && !Mergulhando && grounded &&
            !jobs.Ledger.GravacaoOcupada && suspendedCampaign == null && !UsandoPlanoSolo && !segundaFrentePorto &&
            !chamado.Ativo && sideJobs?.Active != true && minigames?.BlocksWorld != true &&
            football == null && CurrentSeat < 0 && CurrentLift < 0 && cinematics?.Active != true;

        private bool AlternarCampanhaMare(bool paraMare)
        {
            if (!PodeAlternarMare(!paraMare) || !jobs.Ledger.TrocarCampanhaSolo(jobs.Account, paraMare))
            {
                ShowWorldNotice(L("Could not switch campaigns. Your save was kept.",
                    "Não foi possível trocar a campanha. Seu save foi preservado."));
                return false;
            }
            ingressoDaPraca = default;
            mareTokenRitmo = null;
            CloseOverlay();
            if (!RestoreCheckpoint(notify: false))
                ResetRun();
            if (paraMare && CampanhaAtual.Current(CampaignProgress).id == CostaMareDeVirada.Primeiro)
                MostrarAberturaDaCosta();
            else
                ShowWorldNotice(L("Campaign switched. The other story remains saved.",
                    "Campanha trocada. A outra história continua salva."));
            return true;
        }

        private bool AtualizarAtividadeMare(string token, bool usar)
        {
            if (!IsSinglePlayer || session.Connecting || !enteredRun)
                return false;
            if (token == CostaMareDeVirada.Frete)
                return ProgressoFrete == 2 && !FreteAtivo;
            if (token != CostaMareDeVirada.Duelo && token != CostaMareDeVirada.Show)
                return false;
            if (ingressoDaPraca.Consumir(campaignRunner.ExecucaoSolo, campaignRunner.EtapaEmExecucao, token))
                return true;
            if (!usar || desafioDeRitmo.Ativo)
                return false;
            var tipo = token == CostaMareDeVirada.Duelo
                ? CostaDesafioDeRitmo.Missao.Pose : CostaDesafioDeRitmo.Missao.Refrao;
            if (!PodeComecarDesafio(true))
            {
                ShowWorldNotice(RequisitoDoDesafio());
                return false;
            }
            // Não confundir faixa em carregamento com conteúdo ausente: a
            // campanha não deve dar a etapa como concluída durante a espera.
            if (AguardarFaixa(tipo))
                return false;
            IniciarDesafio(tipo, etapaDaCampanha: true);
            if (desafioDeRitmo.Ativo)
            {
                mareTokenRitmo = token;
                ingressoDaPraca.Abrir(campaignRunner.ExecucaoSolo, campaignRunner.EtapaEmExecucao, token);
                return false;
            }

            // Distribuições sem os convidados não podem fechar o caminho da campanha.
            // Não inventa vitória, pontuação nem recompensa do desafio ausente.
            ShowWorldNotice(L("Guest scene is unavailable in this build. The story will continue.",
                "Cena de convidados indisponível nesta build. A história vai continuar."));
            return true;
        }

        private void RegistrarSaidaDoDesafioMare()
        {
            string token = mareTokenRitmo;
            mareTokenRitmo = null;
            if (token == null) return;
            if (!IsSinglePlayer || campaignRunner?.AtividadeAtualMare != token)
            {
                ingressoDaPraca = default;
                return;
            }
            bool resultado = desafioDeRitmo.Etapa == CostaDesafioDeRitmo.Fase.Resultado;
            ingressoDaPraca.Fechar(campaignRunner.ExecucaoSolo, campaignRunner.EtapaEmExecucao, token,
                resultado, desafioDeRitmo.Venceu);
            if (resultado && token == CostaMareDeVirada.Duelo && !desafioDeRitmo.Venceu)
                ShowWorldNotice(L("Try again at the square. Follow the floor marks and answer all three cues.",
                    "Tente de novo na praça. Siga as marcas no chão e acerte os três sinais."));
        }

        private bool FotografarEvidenciaMare(Vector3 alvo)
        {
            bool laudo = campaignRunner?.NoEmExecucao == "mare_09";
            GameObject evidencia = laudo ? laudoMare : cargaMare;
            if (!IsSinglePlayer || followCamera == null || evidencia == null || !evidencia.activeInHierarchy)
                return false;
            var vista = followCamera.transform;
            Vector3 direcao = alvo - vista.position;
            float distancia = direcao.magnitude;
            if (!float.IsFinite(distancia) || distancia < .1f || distancia > 55f ||
                !CostaMareDeVirada.Enquadrada(followCamera.WorldToViewportPoint(alvo)))
            {
                ShowWorldNotice(laudo
                    ? L("Frame the signed report on the outside wall.", "Enquadre a vistoria na parede externa.")
                    : L("Center the orange crate through the pier gate.", "Centralize a caixa laranja pelo vão do píer."));
                return false;
            }
            // Verifique toda a linha, inclusive se o próprio jogador estiver
            // entre a câmera de terceira pessoa e o objeto. Só no clique da foto.
            foreach (var hit in Physics.RaycastAll(vista.position, direcao / distancia, distancia,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == player || hit.transform.IsChildOf(player.transform) ||
                    hit.transform.IsChildOf(evidencia.transform))
                    continue;
                ShowWorldNotice(L("View obstructed. Move sideways.", "Visão obstruída. Mova-se para o lado."));
                return false;
            }
            effects.Play(CostaEffects.Cue.PanelOpen, .3f);
            ShowWorldNotice(laudo
                ? L("Rui signed it. Ask him why.", "A assinatura é do Rui. Pergunte a ele por quê.")
                : L("Photo evidence added to the case.", "Foto da carga preparada como evidência."));
            return true;
        }
    }
}
