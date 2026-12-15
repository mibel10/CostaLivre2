using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    [Serializable]
    internal sealed class CostaCheckpoint
    {
        internal const string Livre = "modo_livre";

        public string node;
        public Vector3 position, vehiclePosition;
        public Vector2 damage;
        public int health, vehicle = -1;
        public int healthMaximum;
        public float yaw, pitch, stamina, vehicleYaw;
        public double daylight;
        public long gravadoEmUtc;
        public long ordemGravacao;
        public bool atObjective;
        public bool modoLivreEscolhido;
        public bool operacaoSalva, segundaFrente;
        public bool chegadaMareBaixa;
        public int etapaOperacao;
        public Vector3 posicaoRafa;
        public float rotacaoRafa;
        public CostaCampaignExecution.State execution;

        internal CostaCheckpoint CopiarParaGravacao()
        {
            var copy = (CostaCheckpoint)MemberwiseClone();
            copy.execution = execution?.Copy();
            return copy;
        }

        // Na suspensão as tolerâncias são estreitas: eliminar só a duplicata do mesmo evento.
        internal bool EquivalenteNoModoLivre(CostaCheckpoint anterior, bool mesmaInterrupcao = false)
        {
            if (anterior == null || node != Livre || anterior.node != Livre ||
                modoLivreEscolhido != anterior.modoLivreEscolhido ||
                vehicle != anterior.vehicle || health != anterior.health || healthMaximum != anterior.healthMaximum)
                return false;
            float distancia = mesmaInterrupcao ? .05f : 3f;
            float angulo = mesmaInterrupcao ? .25f : 12f;
            float folego = mesmaInterrupcao ? .005f : .12f;
            float desgaste = mesmaInterrupcao ? .005f : .06f;
            return (position - anterior.position).sqrMagnitude < distancia * distancia &&
                Mathf.Abs(Mathf.DeltaAngle(yaw, anterior.yaw)) < angulo &&
                Mathf.Abs(pitch - anterior.pitch) < angulo &&
                Mathf.Abs(stamina - anterior.stamina) < folego &&
                Math.Abs(daylight - anterior.daylight) < (mesmaInterrupcao ? 1d : 90d) &&
                (vehicle < 0 ||
                    (vehiclePosition - anterior.vehiclePosition).sqrMagnitude < distancia * distancia &&
                    Mathf.Abs(Mathf.DeltaAngle(vehicleYaw, anterior.vehicleYaw)) < angulo &&
                    (damage - anterior.damage).sqrMagnitude < desgaste * desgaste);
        }

        internal bool Valid(string expected) => node == expected && !string.IsNullOrEmpty(node) &&
            Point(position) && (vehicle < 0 || Point(vehiclePosition)) && vehicle is >= -1 and < CostaVehicle.GarageSize &&
            health is > 0 and <= 125 && float.IsFinite(yaw) && yaw is >= -180 and <= 180 && float.IsFinite(pitch) && pitch is >= -90 and <= 90 &&
            float.IsFinite(stamina) && stamina >= 0 && double.IsFinite(daylight) && daylight >= 0 &&
            float.IsFinite(vehicleYaw) && float.IsFinite(damage.x) && float.IsFinite(damage.y) &&
            damage.x is >= 0 and <= 1 && damage.y is >= 0 and <= 1 &&
            (!chegadaMareBaixa || node == CostaCampaignDefinition.MareBaixa && !operacaoSalva && vehicle == -1) &&
            (!operacaoSalva || etapaOperacao is >= 1 and <= 4 && (!segundaFrente ||
                Point(posicaoRafa) && float.IsFinite(rotacaoRafa) && vehicle == -1));

        private static bool Point(Vector3 value) =>
            value.x is > -700 and < 700 && value.y is > -3 and < 140 && value.z is > -300 and < 1060;
    }

    public sealed partial class HarborRun
    {
        private CostaCheckpoint CaptureCheckpoint(string node, Vector3? chegadaMareBaixa = null, bool usarPortaoMare = false)
        {
            // Exclusivo do autosave da etapa seguinte a um portão da Maré.
            // Modo livre, decisões, trocas e campanha antiga continuam exigindo parada.
            var portao = usarPortaoMare && CostaMareDeVirada.Pertence(node) && campaignRunner?.NoEmExecucao == node
                ? campaignRunner.PortaoRecenteMare : null;
            if (portao.HasValue && (car != portao.Value.carro || car.Wrecked))
                portao = null;
            if (!IsSinglePlayer || prisao?.Ativa == true || wantedLevel != 0 || pursuit || vehicleMotion.Active || Sliding ||
                soloSeat >= 0 || soloLift >= 0 || encounter.Active || encounter.Health <= 0 ||
                (!chegadaMareBaixa.HasValue && (car == null ? !grounded || groundVelocity.sqrMagnitude > .64f :
                    !portao.HasValue && car.Speed > .8f)))
                return null;
            Vector3 position = chegadaMareBaixa ?? portao?.local ?? player.transform.position;
            Vector3 road = chegadaMareBaixa ?? portao?.local ?? car?.Root.position ?? position;
            if (!Physics.Raycast(road + Vector3.up * .05f, Vector3.down, .78f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return null;
            var checkpoint = new CostaCheckpoint
            {
                node = node, position = position, yaw = Mathf.DeltaAngle(0f, yaw), pitch = pitch, health = encounter.Health,
                healthMaximum = encounter.MaximumHealth,
                stamina = stamina, daylight = soloDaySeconds,
                atObjective = !chegadaMareBaixa.HasValue && campaignRunner?.ReadyForChoice == true,
                chegadaMareBaixa = chegadaMareBaixa.HasValue,
                execution = !chegadaMareBaixa.HasValue && node != CostaCheckpoint.Livre ? campaignRunner?.CaptureState() : null
            };
            if ((car?.RetiradoDoFluxo == true || car != null && car == prisao?.Carro) && !chegadaMareBaixa.HasValue)
            {
                // O carro da rua não ocupa uma vaga persistente na garagem.
                if (!car.TryBestExit(-1, out _, out Vector3 saida)) return null;
                checkpoint.position = saida;
            }
            else if (car != null && !chegadaMareBaixa.HasValue)
            {
                checkpoint.vehicle = Array.IndexOf(cars, car);
                if (checkpoint.vehicle < 0)
                    return null;
                checkpoint.vehiclePosition = portao?.local ?? car.Root.position;
                checkpoint.vehicleYaw = portao?.rumo ?? car.Root.eulerAngles.y;
                checkpoint.damage = car.Damage;
                if (portao.HasValue)
                {
                    // A volta parte do portão, com carro parado. Só substitua o
                    // checkpoint anterior se a mesma busca de Continuar achar piso e espaço.
                    if (checkpoint.execution?.outcome != CostaCampaignExecution.Outcome.Active ||
                        !EncontrarVagaSalva(checkpoint, out var seguro))
                        return null;
                    checkpoint.position = checkpoint.vehiclePosition = seguro;
                    checkpoint.execution.elapsed = 0f;
                }
            }
            return checkpoint.Valid(node) ? checkpoint : null;
        }

        private void SalvarChegadaDaMareBaixa()
        {
            if (!IsSinglePlayer || suspendedCampaign != null || harborJob || FreteAtivo ||
                jobs.InProgress || jobs.Account.checkpoint?.chegadaMareBaixa == true)
                return;
            Vector3? local = car == null && grounded ? PosicaoSeguraDaMareBaixa(player.transform.position) : null;
            local ??= PosicaoSeguraDaMareBaixa(HarborBlockout.Cargo + new Vector3(2.4f, 0, -3.3f));
            local ??= PosicaoSeguraDaMareBaixa(HarborBlockout.Cargo + new Vector3(3.8f, 0, 3.5f));
            CostaCheckpoint snapshot = local.HasValue ? CaptureCheckpoint(CostaCampaignDefinition.MareBaixa, local) : null;
            if (snapshot != null && jobs.Ledger.SaveCheckpoint(jobs.Account, snapshot, preservarModoLivre: true))
                ShowWorldNotice(L("Low Tide · quay checkpoint saved", "Maré Baixa · checkpoint no cais salvo"));
        }

        private static Vector3? PosicaoSeguraDaMareBaixa(Vector3 local)
        {
            const int camadas = Physics.DefaultRaycastLayers;
            const QueryTriggerInteraction gatilhos = QueryTriggerInteraction.Ignore;
            if (!Physics.Raycast(local + Vector3.up * .34f, Vector3.down, out RaycastHit chao, .80f, camadas, gatilhos) ||
                chao.normal.y < .65f)
                return null;
            Vector3 ponto = chao.point;
            return Physics.CheckCapsule(ponto + Vector3.up * .42f, ponto + Vector3.up * 1.42f, .36f, camadas, gatilhos)
                ? null : ponto;
        }

        private void TrySaveStage(bool fronteira = false)
        {
            if (!IsSinglePlayer || CampanhaAtual == null ||
                suspendedCampaign != null || segundaFrentePorto || FalhaDaCampanhaAtiva || deathScreen.BlocksGameplay ||
                harborJob || FreteAtivo || jobs.InProgress || cinematics?.Active == true || CampaignShowcaseActive ||
                jobs.Ledger.GravacaoOcupada || !fronteira && Time.unscaledTime < checkpointRetry)
                return;

            checkpointRetry = Time.unscaledTime + 1.25f;
            CostaCampaign.Node node = CampanhaAtual.Current(jobs.Account.campaign);
            CostaCheckpoint saved = jobs.Account.checkpoint;
            if (saved?.node == node.id && (saved.atObjective || saved.operacaoSalva))
                return;
            bool noMarco = CanOpenCampaign();
            if (!noMarco)
            {
                if (campaignRunner?.CompletedStages <= 0 ||
                    !CostaCampaignExecution.PodeAutossalvarEtapa(node, campaignRunner?.CaptureState(), saved?.execution))
                    return;
                if (car == null && !TemEspacoDeRetomada(player.transform.position))
                    return;
            }
            CostaCheckpoint snapshot = CaptureCheckpoint(node.id, usarPortaoMare: !noMarco);
            if (snapshot != null && jobs.Ledger.SaveCheckpoint(jobs.Account, snapshot))
            {
                modoLivreEscolhido = false;
                ShowWorldNotice(L("Stage checkpoint saved", "Checkpoint da etapa salvo"));
            }
        }

        private bool modoLivreEscolhido;
        private float checkpointRetry;

        private float proximoAutosave;

        private void TentarAutosave(bool interrompendo = false)
        {
            if (!worldReady || !enteredRun || !IsSinglePlayer ||
                !modoLivreEscolhido && CostaSlots.GuardaEtapa(jobs.Account.checkpoint) ||
                harborJob || FreteAtivo || jobs.InProgress || suspendedCampaign != null || segundaFrentePorto ||
                jobs.Account.checkpoint?.operacaoSalva == true || state != RunState.FindCargo ||
                photoActive || cinematics?.Active == true || CampaignShowcaseActive || deathScreen.BlocksGameplay || FalhaDaCampanhaAtiva ||
                football != null || minigames?.BlocksWorld == true || secondPlayer != null || EstouNaLancha || Mergulhando ||
                (!interrompendo && (inMenu || pausedForFocus || overlay != FieldOverlay.None || Time.unscaledTime < proximoAutosave)))
                return;
            proximoAutosave = Time.unscaledTime + 8f;
            if (!interrompendo && jobs.Ledger.BankWritePending)
                return;
            CostaCheckpoint snapshot = CaptureCheckpoint(CostaCheckpoint.Livre);
            if (snapshot == null) return;
            snapshot.modoLivreEscolhido = modoLivreEscolhido;
            if (!interrompendo && snapshot.EquivalenteNoModoLivre(jobs.Account.retomadaLivre))
                return;
            snapshot.atObjective = false;
            if (jobs.Ledger.IniciarAutosave(jobs.Account, snapshot, enfileirarSeOcupado: interrompendo))
                proximoAutosave = Time.unscaledTime + 28f;
        }

        private bool HasFreeCheckpoint => jobs.Account.retomadaLivre?.Valid(CostaCheckpoint.Livre) == true;

        private bool RestoreAutoCheckpoint(bool notify = true) =>
            CostaSlots.Continuacao(jobs.Account).Modo == CostaSlots.Retomada.Livre
                ? RestoreCheckpoint(notify, livre: true) || RestoreCheckpoint(notify)
                : RestoreCheckpoint(notify);

        private static bool TemPisoDeRetomada(Vector3 posicao, out RaycastHit piso) =>
            Physics.Raycast(posicao + Vector3.up * .12f, Vector3.down, out piso, .9f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && piso.normal.y >= .65f;

        private readonly Collider[] obstaculosDaRetomada = new Collider[24];
        private readonly RaycastHit[] vizinhancaDaRetomada = new RaycastHit[16];

        private bool TemEspacoDeRetomada(Vector3 posicao)
        {
            float r = player.radius * .9f;
            int n = Physics.OverlapCapsuleNonAlloc(posicao + Vector3.up * (r + .08f),
                posicao + Vector3.up * (1.8f - r), r, obstaculosDaRetomada, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            bool livre = n < obstaculosDaRetomada.Length;
            for (int i = 0; i < n; i++)
            {
                Collider obstaculo = obstaculosDaRetomada[i];
                obstaculosDaRetomada[i] = null;
                if (obstaculo != player && !obstaculo.transform.IsChildOf(player.transform))
                    livre = false;
            }
            return livre;
        }

        private CostaVagaDeRetomada VagaDoJogador(Vector3 ponto, CostaVehicle veiculo, float angulo)
        {
            float diametro = player.radius * 2f;
            return veiculo != null ? veiculo.VagaEm(ponto, angulo) :
                new CostaVagaDeRetomada(ponto.x, ponto.y, ponto.z, diametro, 1.8f, diametro, 0f);
        }

        private bool CabeDepoisDoReset(Vector3 ponto, CostaVehicle veiculo, float angulo)
        {
            var vaga = VagaDoJogador(ponto, veiculo, angulo);
            foreach (CostaVehicle outro in cars)
                if (outro != null && outro != veiculo && vaga.OcupadaPor(outro.VagaInicial))
                    return false;
            return true;
        }

        private bool VizinhoAcessivel(Vector3 origem, Vector3 ponto, CostaVehicle veiculo)
        {
            Vector3 delta = ponto - origem;
            float alcance = delta.magnitude;
            if (alcance <= .01f) return true;
            int n = Physics.SphereCastNonAlloc(origem + Vector3.up * .94f, .23f, delta / alcance,
                vizinhancaDaRetomada, alcance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (n == vizinhancaDaRetomada.Length) return false;
            for (int i = 0; i < n; i++)
            {
                var c = vizinhancaDaRetomada[i].collider;
                if (c != null && c != player && !c.transform.IsChildOf(player.transform) &&
                    (veiculo == null || !c.transform.IsChildOf(veiculo.Root)))
                    return false;
            }
            return true;
        }

        private bool EncontrarVagaSalva(CostaCheckpoint salvo, out Vector3 destino)
        {
            destino = default;
            CostaVehicle veiculo = salvo.vehicle >= 0 ? cars[salvo.vehicle] : null;
            if (salvo.vehicle >= 0 && (veiculo == null || veiculo.Root == null))
                return false;
            Vector3 origem = veiculo == null ? salvo.position : salvo.vehiclePosition;
            Quaternion rotacao = Quaternion.Euler(0f, salvo.vehicleYaw, 0f);
            // O ponto exato tem preferência. Se estiver obstruído, procure de
            // forma limitada no mesmo piso sem atravessar paredes nem alterar o save.
            for (int i = -1; i < 24; i++)
            {
                Vector3 candidato = origem;
                if (i >= 0)
                {
                    float a = (i % 8) * Mathf.PI * .25f;
                    float raio = (veiculo == null ? 1.2f : 2.8f) + 1.2f * (i / 8);
                    candidato += new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * raio;
                }
                if (!TemPisoDeRetomada(candidato, out RaycastHit piso) ||
                    Mathf.Abs(piso.point.y - origem.y) > .52f || piso.collider.attachedRigidbody != null ||
                    AcertouVeiculoDaRetomada(piso.collider, cars) ||
                    AcertouVeiculoDaRetomada(piso.collider, traffic?.VehiclesForAudio))
                    continue;
                Vector3 local = i == -1 ? candidato : piso.point;
                if (!CabeDepoisDoReset(local, veiculo, salvo.vehicleYaw) ||
                    (i >= 0 && !VizinhoAcessivel(origem, local, veiculo)) ||
                    (veiculo == null ? !TemEspacoDeRetomada(local) : !veiculo.PodeRestaurarEm(local, rotacao, player)))
                    continue;
                destino = local;
                return true;
            }
            return false;
        }

        private bool RestoreCheckpoint(bool notify = true, bool livre = false, bool capturarCursor = true)
        {
            if (session.Online || session.Hosting || suspendedCampaign != null || jobs.InProgress)
                return false;
            CostaCheckpoint saved = livre ? jobs.Account.retomadaLivre : jobs.Account.checkpoint;
            string esperado = livre ? CostaCheckpoint.Livre : CampanhaAtual?.Current(jobs.Account.campaign).id;
            if (saved == null || !saved.Valid(esperado) || saved.vehicle >= cars.Length)
                return false;

            Physics.SyncTransforms();
            if (!EncontrarVagaSalva(saved, out Vector3 restaurada))
                return false;

            ResetRun(capturarCursor: capturarCursor);
            StopPursuit();
            harborJob = false;
            cargo.SetActive(false);
            player.enabled = false;
            player.transform.position = restaurada;
            playerModel.rotation = Quaternion.Euler(0, saved.yaw, 0);
            airbornePeak = restaurada.y;
            yaw = saved.yaw;
            pitch = Mathf.Clamp(saved.pitch, -68, 78);
            stamina = Mathf.Clamp(saved.stamina, 0, MaxStamina);
            soloDaySeconds = saved.daylight;
            if (encounter != null)
            {
                bool vitalidade = HasSoloPerk(CostaProgression.Perk.Vitality);
                int maximaAnterior = saved.healthMaximum is CostaEncounter.VidaPadrao or CostaEncounter.VidaComVitalidade
                    ? saved.healthMaximum : vitalidade ? 125 : 100;
                int maxima = vitalidade ? CostaEncounter.VidaComVitalidade : CostaEncounter.VidaPadrao;
                encounter.SetMaximumHealth(maxima);
                int vida = Mathf.Clamp(Mathf.RoundToInt((float)saved.health / maximaAnterior * maxima), 1, maxima);
                encounter.RestoreHealth(vida - encounter.Health);
            }
            player.enabled = true;

            if (saved.vehicle >= 0)
            {
                CostaVehicle vehicle = cars[saved.vehicle];
                vehicle.Root.SetPositionAndRotation(restaurada, Quaternion.Euler(0, saved.vehicleYaw, 0));
                vehicle.FollowPresentation();
                vehicle.SetDamage(saved.damage);
                EnterVehicle(vehicle);
                player.transform.position = vehicle.Root.position;
            }

            modoLivreEscolhido = livre && saved.modoLivreEscolhido;
            if (!livre) RestaurarFrentes(saved);
            PositionCamera(false, true);
            ApplyWorldHour();
            if (notify)
                transitions.Begin(livre ? L("Free roam restored", "Modo livre restaurado") : L("Stage restored", "Etapa restaurada"), 1.35f, .83f);
            return true;
        }
    }
}
