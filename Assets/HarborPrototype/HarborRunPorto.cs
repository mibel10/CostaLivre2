using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool segundaFrentePorto;
        private Vector3 rafaPorto;
        private float yawRafaPorto;
        private HarborCharacter aliadoPorto, rafaAguardando;
        private GameObject cancelaPorto;
        private int rotaServicoPorto;
        private bool segundaFrenteDaCooperativa;
        private bool ModoDoAliadoPorto => segundaFrentePorto && session?.Online != true;
        private string NomeDoAliadoPorto => segundaFrenteDaCooperativa ? "Lia" : "Rui";
        private float RitmoDoAliadoPorto => !ModoDoAliadoPorto ? 1f : segundaFrenteDaCooperativa ? 1.055f : .91f;
        private float ApoioDoAliadoPorto(bool braking) => !ModoDoAliadoPorto ? 1f : segundaFrenteDaCooperativa
            ? (braking ? 1.12f : 1.16f) : (braking ? 1.24f : .92f);
        private static readonly Vector3 PostoPorto = new(21f, 0f, 12f);

        private void PrepararCampanhaPorto()
        {
            campaignRunner.TrocarFrente = TrocarFrentePorto;
            arsenal.AcertoInicialDaCampanha = AplicarAcertoInicialDaCampanha;
            campaignRunner.ReplicaOnline = () => session != null && (session.Online || session.Connecting || session.Hosting);
            campaignRunner.ReplicaState = () => session?.CampaignAuthorityView;
            campaignRunner.RequestUse = state => session?.CampaignAuthorityUse(state);
            campaignRunner.Vehicles = () => cars;
            campaignRunner.CurrentVehicle = () => car == null ? -1 : System.Array.IndexOf(cars, car);
            if (stealthHeist != null)
                stealthHeist.CanInteract = () => session?.Online == false && encounter.Health > 0 && !deathScreen.BlocksGameplay;
        }

        private bool AplicarAcertoInicialDaCampanha(Vector3 origem, Vector3 direcao, int dano, float raio)
        {
            if (session.Online || campaignRunner?.AtingirGuardaNaOrigem(origem, direcao, dano, out bool baixa, raio) != true)
                return false;
            RegisterCombatHit(baixa);
            return true;
        }

        private bool TrocarFrentePorto(string node, CostaCampaign.Stage stage, int nextStage)
        {
            if (session.Online || car != null || !CostaCampaign.TryPoint(stage.transfer, out Vector3 target))
                return false;
            bool assumirAliado = stage.targetCount == 1;
            if (assumirAliado == segundaFrentePorto)
                return false;

            Vector3 rafa = assumirAliado ? player.transform.position : rafaPorto;
            float rafaYaw = assumirAliado ? Mathf.DeltaAngle(0f, yaw) : yawRafaPorto;
            if (!assumirAliado)
                target = rafa;
            if (!Physics.Raycast(target + Vector3.up * .75f, Vector3.down, 2f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
                return false;
            if (suspendedCampaign == null)
            {
                CostaCheckpoint snapshot = CaptureCheckpoint(node);
                if (snapshot == null)
                {
                    ShowWorldNotice(L("Stop at the switch point to save both sides", "Pare no ponto de troca para salvar as duas frentes"));
                    return false;
                }
                snapshot.operacaoSalva = true;
                snapshot.etapaOperacao = nextStage;
                snapshot.segundaFrente = assumirAliado;
                snapshot.posicaoRafa = rafa;
                snapshot.rotacaoRafa = rafaYaw;
                snapshot.position = target;
                snapshot.pitch = 0f;
                snapshot.yaw = assumirAliado ? 90f : rafaYaw;
                snapshot.atObjective = false;
                if (snapshot.execution != null)
                {
                    snapshot.execution.stage = nextStage;
                    snapshot.execution.outcome = CostaCampaignExecution.Outcome.Active;
                    snapshot.execution.elapsed = 0f;
                    snapshot.execution.revision++;
                }
                if (!jobs.Ledger.SaveCheckpoint(jobs.Account, snapshot))
                {
                    ShowWorldNotice(jobs.Ledger.GravacaoOcupada
                        ? L("A save is in progress. Try again in a moment.", "Ainda estou salvando. Tente daqui a pouco.")
                        : L("Checkpoint could not be saved", "Não foi possível salvar o checkpoint"));
                    return false;
                }
            }
            rafaPorto = rafa;
            yawRafaPorto = rafaYaw;
            MoverFrentePorto(target, assumirAliado ? 90f : rafaYaw);
            AplicarAtorPorto(assumirAliado, node);
            string nome = assumirAliado ? NomeDoAliadoPorto : "Rafa";
            transitions.Begin(nome, 1.65f, 0f, assumirAliado
                ? segundaFrenteDaCooperativa ? L("Dockworkers' side", "Frente dos estivadores")
                    : L("Workshop side", "Frente da oficina") : L("Main gate", "Portão principal"));
            return true;
        }

        private void MoverFrentePorto(Vector3 target, float heading)
        {
            player.enabled = false;
            player.transform.position = target;
            playerModel.rotation = Quaternion.Euler(0f, heading, 0f);
            player.enabled = true;
            yaw = heading;
            pitch = 0f;
            verticalSpeed = 0f;
            groundVelocity = Vector3.zero;
            airbornePeak = target.y;
            LimparCobertura();
            PositionCamera(false, true);
        }

        private void AplicarAtorPorto(bool alternate, string node)
        {
            segundaFrentePorto = alternate;
            segundaFrenteDaCooperativa = alternate && CostaCampaignDefinition.FrenteDaCooperativa(node);
            if (rafaAguardando != null)
            {
                rafaAguardando.Release();
                Destroy(rafaAguardando.Root.gameObject);
                rafaAguardando = null;
            }
            if (localLook == null)
                return;
            if (alternate)
            {
                rafaAguardando = harbor.Person("Rafa · Aguardando no portão", transform, rafaPorto,
                    new Color(.47f, .55f, .60f));
                rafaAguardando.Root.rotation = Quaternion.Euler(0f, yawRafaPorto, 0f);
                rafaAguardando.Animate(HarborCharacter.Motion.Idle, snap: true);
            }
            if (alternate)
                localLook.Apply(segundaFrenteDaCooperativa ? 38 : 71, false);
            else
                localLook.Apply(onlinePanel.Outfit, false, jobs.Account.fashionEquipped);
        }

        private void RestaurarFrentes(CostaCheckpoint snapshot)
        {
            campaignRunner?.RetomarOperacao(snapshot);
            rafaPorto = snapshot.posicaoRafa;
            yawRafaPorto = snapshot.rotacaoRafa;
            AplicarAtorPorto(snapshot.operacaoSalva && snapshot.segundaFrente, snapshot.node);
        }

        private bool PodeAbrirInicioDoPorto() => !session.Online && !CampanhaPrincipalPausada && car == null &&
            CampanhaAtual?.PodeIniciarPorto(CampaignProgress) == true &&
            CostaJobs.Near(player.transform.position, CostaCampaign.EntradaPorto, 4.2f);

        private bool TentarIniciarArcoPorto()
        {
            string old = CampaignProgress?.node;
            if (session.Online || old == null)
                return false;
            if (jobs.Ledger.GravacaoOcupada)
            {
                ShowWorldNotice(L("Wait until the current save finishes.",
                    "Aguarde o salvamento atual terminar."));
                return false;
            }
            CostaCheckpoint snapshot = CaptureCheckpoint(old);
            if (!CampanhaAtual.IniciarPorto(jobs.Ledger, jobs.Account, snapshot))
            {
                ShowWorldNotice(L("Stop safely at the dock marker to begin", "Pare em segurança no marcador do cais para começar"));
                return false;
            }
            CloseOverlay();
            ShowWorldNotice(L("Dock Shift unlocked", "Turno do Cais liberado"));
            return true;
        }

        private string ServicoPorto(bool use)
        {
            if (session.Online || !CostaJobs.Near(player.transform.position, PostoPorto, 3.4f) || rotaServicoPorto == 0)
                return "";
            // Mesmo cooldown pessoal da oficina (nextSupportUtc): UTC gravado antes do
            // benefício, para reload/troca de slot não renovar o suprimento do cais.
            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var old = jobs.Account.campaign;
            if (old == null || old.nextSupportUtc > now)
                return L("Dock post · Supplies restocking", "Posto do cais · Repondo suprimentos");
            if (use && car == null)
            {
                var next = CostaCampaign.CopyProgress(old);
                next.nextSupportUtc = now + 95;
                if (!jobs.Ledger.SaveCampaign(jobs.Account, old.node, 0, next, 0))
                    return L("Dock post · Supplies restocking", "Posto do cais · Repondo suprimentos");
                if (rotaServicoPorto == 1)
                    encounter.RestoreHealth(30);
                else
                    arsenal.SuprirCarregadores();
                ShowWorldNotice(L("Ally assistance received", "Apoio do aliado recebido"));
            }
            return rotaServicoPorto == 1 ? L("Use · First aid with Lia", "Usar · Primeiros socorros com Lia")
                : L("Use · Collect ammunition from Rui", "Usar · Receber munição com Rui");
        }

        private void AtualizarPorto()
        {
            AtualizarApoioDaOficina();
            var node = CampanhaAtual?.Current(CampaignProgress);
            int rota = session.Online || node == null ? 0 : node.id == "porto_final_coop" ? 1 :
                node.id == "porto_final_oficina" ? 2 : 0;
            if (rota != rotaServicoPorto)
            {
                rotaServicoPorto = rota;
                if (aliadoPorto != null)
                {
                    aliadoPorto.Release();
                    Destroy(aliadoPorto.Root.gameObject);
                    aliadoPorto = null;
                }
                if (rota != 0)
                    aliadoPorto = harbor.Person(rota == 1 ? "Lia · Cooperativa" : "Rui · Apoio do píer",
                        transform, PostoPorto, rota == 1 ? new Color(.24f, .69f, .54f) : new Color(.42f, .53f, .76f));
            }
            aliadoPorto?.Animate(HarborCharacter.Motion.Idle);
            bool trancada = segundaFrentePorto && !session.Online &&
                campaignRunner?.NoAtual is ("porto_fase_coop" or "porto_fase_oficina");
            if (trancada && cancelaPorto == null)
            {
                var pos = PostoPorto + new Vector3(-1.5f, .68f, -4.2f);
                cancelaPorto = harbor.Part(transform, PrimitiveType.Cube, "Cancela da operação",
                    pos, new Vector3(3.4f, 1.2f, .24f), HarborBlockout.Amber, true);
            }
            if (cancelaPorto != null && cancelaPorto.activeSelf != trancada)
                cancelaPorto.SetActive(trancada);
        }

        private void AtualizarApoioDaOficina()
        {
            // Serviço pessoal, derivado da decisão salva; nenhum efeito é reexecutado ao carregar.
            // Cooldown UTC é gravado antes da cura, para reload não gerar suprimento infinito.
            if (session.Online || inMenu || suspendedCampaign != null || encounter.Health <= 0 || encounter.Health >= encounter.MaximumHealth ||
                car != null || wantedLevel != 0 || pursuit || !CostaCampaignConsequences.WorkshopSupport(CampaignProgress) ||
                !CostaCampaign.TryPoint("oficina", out Vector3 point) || !CostaJobs.Near(player.transform.position, point, 3.4f)) return;
            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var old = jobs.Account.campaign;
            if (old == null || old.nextSupportUtc > now) return;
            var next = CostaCampaign.CopyProgress(old);
            next.nextSupportUtc = now + 95;
            if (!jobs.Ledger.SaveCampaign(jobs.Account, old.node, 0, next, 0)) return;
            encounter.RestoreHealth(25);
            ShowWorldNotice(L("Duda's workshop · +25 health (personal, 95s)", "Oficina da Duda · +25 vida (pessoal, 95s)"));
        }
    }
}
