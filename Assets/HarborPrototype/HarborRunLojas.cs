using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int lojaP2 = -1;
        private float coletaLojaP2, avisoDaLojaP2Ate;
        private string avisoDaLojaP2 = "";
        private GUIStyle estiloRouboLocal;

        private bool LojasNoModoLivre => robberies != null && session != null &&
            (session.Online ? !session.UsesChaosRounds && session.Sites?.Length > CostaRobberies.LegacySites :
                CampanhaPrincipalPausada && !AberturaAtiva && !UsandoPlanoSolo && !FreteAtivo &&
                deposito == null && !harborJob && !jobs.InProgress && !duoSystem.IsSwitching);

        private bool PodeTentarLojaP1 => LojasNoModoLivre && CanReachRobbery() &&
            CurrentSeat < 0 && CurrentLift < 0 && !EstouNaLancha && !Mergulhando && grounded && !ParkourActive;

        private string BloqueioLoja(int local, int outroJogador)
        {
            if (local < 0) return "";
            ref readonly var loja = ref CostaRobberies.Sites[local];
            if (!loja.Aberta(InteriorHour)) return L("Shop closed", "Loja fechada");
            var comercio = session.Online ? session.ComercioRecebido : jobs.Account.comercio;
            if (loja.DoJogador(comercio)) return L("This shop is yours", "Esta loja é sua");
            if (outroJogador == local || (session.Online && session.Alarms is { } alarmes &&
                local < alarmes.Length && alarmes[local])) return L("Already being looted", "Já estão recolhendo");
            if (!robberies.Ready(local, session.Online ? session.Sites : null))
                return L("Restocking", "Repondo estoque");
            if (!CurrentBag.CanLoot(local)) return L("Backpack full", "Mochila cheia");
            return "";
        }

        private bool NaFrenteDoSaque(Vector3 posicao, int local)
        {
            if (local < 0) return false;
            Vector3 ponto = CostaRobberies.Sites[local].Point;
            return (posicao - ponto).sqrMagnitude <= 2.05f * 2.05f &&
                !Physics.Linecast(posicao + Vector3.up * 1.2f, ponto + Vector3.up * 1.2f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private bool TentarRouboDeLojaP1(bool pressionou)
        {
            if (!pressionou || !PodeTentarLojaP1)
                return false;
            int local = CostaRobberies.PertoDoBalcao(player.transform.position, incluirLegados: false);
            if (!NaFrenteDoSaque(player.transform.position, local)) return false;
            if (soloLootSite >= 0) return true;
            string bloqueio = BloqueioLoja(local, lojaP2);
            if (bloqueio.Length > 0)
                ShowWorldNotice(bloqueio);
            else if (session.Online)
                session.Request("loot", local);
            else
            {
                soloLootSite = local;
                soloLootProgress = 0.001f;
                GestureAt(HarborCharacter.Gesture.Reach, CostaRobberies.PickupTarget(local));
                effects.Play(CostaEffects.Cue.Discovery, .36f);
            }
            return true;
        }

        private string DicaRouboDeLojaP1()
        {
            if (soloLootSite >= CostaRobberies.LegacySites)
                return L($"Collecting · {soloLootProgress:P0}", $"Recolhendo · {soloLootProgress:P0}");
            if (!PodeTentarLojaP1 || aimingPose) return "";
            int local = CostaRobberies.PertoDoBalcao(player.transform.position, incluirLegados: false);
            if (!NaFrenteDoSaque(player.transform.position, local)) return "";
            string bloqueio = BloqueioLoja(local, lojaP2);
            if (bloqueio.Length > 0) return bloqueio;
            string comando = NomeDoAtalho(4, "Reload", "Recarregar");
            return L($"{comando} Rob shop", $"{comando} Roubar loja");
        }

        private void EncerrarRouboLojaP2()
        {
            lojaP2 = -1;
            coletaLojaP2 = 0;
            avisoDaLojaP2 = "";
            avisoDaLojaP2Ate = 0f;
        }

        private CharacterController alvoPolicialP2;

        private void EncerrarCapturaDoP2(bool preso)
        {
            alvoPolicialP2 = null;
            policeSystem.ResetAll();
            wantedLevel = 0;
            arrestProgress = 0f;
            pursuit = false;
            cityMap.PoliceSearchCenter = null;
            if (jobs.Bag.Count > 0) jobs.ConfiscateLoot();
            cargoPack.SetActive(jobs.Bag.Count > 0);

            ReiniciarProfissoesP2();
            EncerrarRouboLojaP2();
            secondPlayer.enabled = false;
            secondPlayer.transform.position = HarborBlockout.Spawn;
            secondPlayer.enabled = true;
            secondHealth = 100;
            secondFall = 0f;
            saltoP2 = default;
            travessiaP2 = default;
            velocidadeP2 = Vector3.zero;
            secondBody.ClearFootContacts();
            secondArsenal.CancelarRecarga();
            PositionSecondCamera(false, true);
            AvisarLojaP2(preso
                ? L("P2 detained · returned to the starting point", "P2 detido · de volta ao ponto inicial")
                : L("P2 received emergency care", "P2 recebeu atendimento de emergência"));
        }

        private void AvisarLojaP2(string mensagem)
        {
            avisoDaLojaP2 = mensagem;
            avisoDaLojaP2Ate = Time.unscaledTime + 3.1f;
        }

        private bool AtualizarRouboLojaP2(bool acao, bool disponivel)
        {
            if (secondPlayer == null || session.Online || !LojasNoModoLivre)
            {
                EncerrarRouboLojaP2();
                return false;
            }
            Vector3 posicao = secondPlayer.transform.position;
            if (lojaP2 >= 0)
            {
                int local = lojaP2;
                if (!disponivel || soloLootSite == local || !NaFrenteDoSaque(posicao, local) || !robberies.Ready(local))
                {
                    EncerrarRouboLojaP2();
                    AvisarLojaP2(L("Collection interrupted", "Coleta interrompida"));
                    return false;
                }
                coletaLojaP2 += Mathf.Min(.10f, Time.deltaTime);
                if (coletaLojaP2 < CostaRobberies.Sites[local].SegundosDeColeta) return acao;
                EncerrarRouboLojaP2();
                if (!robberies.Take(local, jobs))
                {
                    AvisarLojaP2(L("Could not collect the loot", "Não deu para recolher o saque"));
                    return acao;
                }
                achievements.OnRobbery();
                progression.Award(150);
                effects.Play(CostaEffects.Cue.Loot);
                cargoPack.SetActive(true);
                StartPursuit(.45f, origemDoCrime: posicao, crimeP2: true);
                AvisarLojaP2(L("Loot in shared backpack", "Saque na mochila da dupla"));
                return acao;
            }

            if (!acao || !disponivel) return false;
            int alvo = CostaRobberies.PertoDoBalcao(posicao, incluirLegados: true);
            if (!NaFrenteDoSaque(posicao, alvo)) return false;
            string bloqueio = BloqueioLoja(alvo, soloLootSite);
            if (bloqueio.Length > 0)
                AvisarLojaP2(bloqueio);
            else
            {
                lojaP2 = alvo;
                coletaLojaP2 = .001f;
                effects.Play(CostaEffects.Cue.Discovery, .36f);
            }
            return true;
        }

        private void DesenharRouboLojaP2(Rect vista)
        {
            if (secondPlayer == null || !LojasNoModoLivre || vista.width < 120f) return;
            string dica = Time.unscaledTime < avisoDaLojaP2Ate ? avisoDaLojaP2 : "";
            if (lojaP2 >= 0)
            {
                float percentual = Mathf.Clamp01(coletaLojaP2 / CostaRobberies.Sites[lojaP2].SegundosDeColeta);
                dica = L($"Collecting · {percentual:P0}", $"Recolhendo · {percentual:P0}");
            }
            else if (dica.Length == 0)
            {
                Vector3 posicao = secondPlayer.transform.position;
                int local = CostaRobberies.PertoDoBalcao(posicao, incluirLegados: true);
                if (NaFrenteDoSaque(posicao, local))
                {
                    string bloqueio = BloqueioLoja(local, soloLootSite);
                    dica = bloqueio.Length == 0 ? L("X · Rob shop", "X · Roubar loja") : bloqueio;
                }
            }
            DesenharDicaDeSaqueLocal(vista, dica);
        }

        private void DesenharDicaDeSaqueLocal(Rect vista, string dica, bool urgente = false)
        {
            if (dica.Length == 0 || vista.width < 120f || vista.height < 100f) return;
            estiloRouboLocal ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            estiloRouboLocal.wordWrap = urgente;
            estiloRouboLocal.fontSize = urgente && vista.width < 220f ? 12 : vista.height >= 400f ? 17 : 14;
            estiloRouboLocal.normal.textColor = urgente ? new Color(1f,.90f,.80f) : Color.white;
            float altura = urgente ? 43f : 29f;
            var caixa = new Rect(vista.center.x - Mathf.Min(160f, (vista.width - 14f) * .5f),
                CostaFaixasHud.TopoCartaoLocal(Screen.height - vista.yMin, vista.height, altura),
                Mathf.Min(320f, vista.width - 14f), altura);
            var anterior = GUI.color;
            GUI.color = new(.055f, .077f, .097f, .94f);
            GUI.DrawTexture(caixa, Texture2D.whiteTexture);
            GUI.color = anterior;
            GUI.Label(caixa, dica, estiloRouboLocal);
        }
    }
}
