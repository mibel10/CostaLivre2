using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private enum CampaignIntent { Use, Choice, Retry, Abandon, Reunir, Separar, PularCena }
        private sealed class CampaignAuthorityRun
        {
            // Só a escolta precisa de NavMeshPath e de um vetor com 48 cantos.
            private CostaCaminhoDaTestemunha caminho;
            internal readonly Func<Vector3, Vector3, float, Vector3> MoverTestemunha;
            internal CampaignAuthorityRun() => MoverTestemunha = Mover;
            private Vector3 Mover(Vector3 de, Vector3 ate, float dt) =>
                (caminho ??= new CostaCaminhoDaTestemunha()).Mover(de, ate, dt);
            internal void LimparCaminho() => caminho?.Limpar();

            internal string ExecucaoDaEscolta;
            internal CostaCampaignExecution Execution;
            internal GrupoDaHistoria Grupo;
            internal bool ConcluirPeloDiario;
            internal int PedidoGrupo, RevisaoPedido;
            internal float PedidoAte;
            internal readonly CostaSideJobs Escolta = new();
            internal float NextSave, LastSeen;
            internal float ProximaTatica, UltimoContatoAte;
            internal Vector3 UltimoContato;
            internal int ProximoGuarda;
            internal int EtapaTatica = -1;
            internal int EtapaDoAliado = -1;
            internal string ExecucaoDoAliado;
            internal Vector3 Aliado;
            internal float NovoContatoEm;
            internal bool MesmoContato => EtapaDoAliado == Execution.Data.stage &&
                ExecucaoDoAliado == Execution.Data.runId && Execution.Data.outcome == CostaCampaignExecution.Outcome.Active;
            internal readonly float[] PressaoAte = new float[CostaCampaignExecution.Offsets.Length];
        }

        // No C# 9 da Unity, converter o grupo de métodos no tick aloca até para métodos estáticos.
        private static readonly Func<Vector3, Vector3?> PosicaoDeGuarda = CampaignGuardSpawn;
        private static readonly Func<Vector3, Vector3, bool> VisaoDaCampanha = CampaignVisible;
        private static readonly Action<(CostaSession sala, CampaignAuthorityRun run, Peer ator), int> AlertarNaHistoria =
            static (c, estrelas) => c.sala.IniciarPerseguicaoDaHistoria(c.run, c.ator, estrelas);

        // Identidade vem da conexão autenticada. Cada conta começa com objetivos pessoais;
        // não há voto que sobrescreva decisões pessoais dos demais membros da sala.
        private readonly Dictionary<string, CampaignAuthorityRun> campaignAuthorityRuns = new(StringComparer.Ordinal);
        private readonly List<string> campaignAuthorityExpired = new();
        internal CostaCampaignExecution.State CampaignAuthorityView { get; private set; }

        internal void CampaignAuthorityUse(CostaCampaignExecution.State expected, int codigo = 0) => SendCampaignIntent(CampaignIntent.Use, expected, codigo);
        internal void CampaignAuthorityChoice(int choice) => SendCampaignIntent(CampaignIntent.Choice, CampaignAuthorityView, choice);
        internal void CampaignAuthorityRetry() => SendCampaignIntent(CampaignIntent.Retry, CampaignAuthorityView);
        internal void CampaignAuthorityAbandon() => SendCampaignIntent(CampaignIntent.Abandon, CampaignAuthorityView);

        private void SendCampaignIntent(CampaignIntent intent, CostaCampaignExecution.State expected, int choice = 0)
        {
            if (!Online || expected == null) return;
            Send(new Frame { type = "campaign_authority", index = (int)intent, name = expected.node,
                chatText = expected.runId, option = expected.revision, amount = expected.stage, id = choice,
                transaction = NextTransaction() });
        }

        internal void ApplyCampaignAuthoritySnapshot(CostaCampaignExecution.State state)
        {
            var node = Campaign?.Current(Narrative);
            if (!Online || node == null || node.soloOnly || !CostaCampaignExecution.Valid(state, node))
            { CampaignAuthorityView = null; return; }
            // O transporte entrega estado da autoridade atual; nunca mesclar execuções de outra sala.
            CampaignAuthorityView = state.Copy();
        }

        private bool CampaignActor(Peer peer) => Hosting && ledger != null && peer?.Ready == true && peer.Account != null &&
            peer.Pose != null && peers.Contains(peer) && !string.IsNullOrEmpty(peer.ResumeKey) &&
            string.Equals(peer.ResumeKey, peer.Account.key, StringComparison.Ordinal) && peer.Pose.playing &&
            !peer.Pose.police && peer.Pose.health > 0 && peer.Pose.held == 0 && Time.realtimeSinceStartup >= peer.HeldUntil &&
            Time.realtimeSinceStartup >= peer.DoorUntil && peer.Football == null && peer.Pose.seat < 0 && peer.Pose.lift < 0 &&
            !TemGolpeAtivo(peer.ResumeKey, emCampo: true);

        private CampaignAuthorityRun GetCampaignAuthority(Peer peer)
        {
            if (!CampaignActor(peer) || Campaign == null) return null;
            var node = Campaign.Current(peer.Account.campaign);
            if (node == null || node.soloOnly || node.ending != 0 ||
                peer.Account.campaign != null && (peer.Account.campaign.consequenceVersion > CostaCampaignConsequences.Version ||
                    !string.IsNullOrEmpty(peer.Account.campaign.node) && peer.Account.campaign.node != node.id)) return null;
            string key = peer.ResumeKey;
            if (campaignAuthorityRuns.TryGetValue(key, out var run) && run.Execution.Data.node == node.id)
                return run;
            if (campaignAuthorityRuns.Count >= ResumeLimit && !campaignAuthorityRuns.ContainsKey(key)) return null;
            run = new CampaignAuthorityRun
            {
                Execution = new CostaCampaignExecution(node, peer.Account.campaign?.execution), LastSeen = Time.realtimeSinceStartup
            };
            campaignAuthorityRuns[key] = run;
            return run;
        }

        private CostaCampaignExecution.Observation CampaignObservation(Peer peer)
        {
            int vehicle = peer.Pose.vehicle;
            float speed = 0f;
            bool valid = CampaignActor(peer);
            if (vehicle >= 0)
            {
                valid &= hostCars != null && sceneVehicles != null && vehicle < hostCars.Length && vehicle < sceneVehicles.Length &&
                    hostCars[vehicle] != null && sceneVehicles[vehicle] != null && hostCars[vehicle].driver == peer.Pose.id &&
                    !hostCars[vehicle].wrecked && (hostCars[vehicle].pos - peer.Pose.pos).sqrMagnitude < 4f * 4f;
                if (valid) speed = Mathf.Abs(hostCars[vehicle].speed);
            }
            int target = CostaCampaignExecution.RequiredVehicle(Campaign.Current(peer.Account.campaign));
            bool targetWrecked = target >= 0 && (hostCars == null || target >= hostCars.Length || hostCars[target] == null || hostCars[target].wrecked);
            return new CostaCampaignExecution.Observation(peer.Pose.pos, vehicle, speed, peer.Pose.health,
                peer.Pose.wantedLevel, valid, targetWrecked, peer.Pose.crouched);
        }

        // Chamar uma vez no tick host existente; não há Update/segundo relógio nesta partial.
        internal void TickCampaignAuthorityHost(float dt)
        {
            if (!Hosting || Campaign == null || ledger == null || !float.IsFinite(dt) || dt < 0f) return;
            float now = Time.realtimeSinceStartup;
            foreach (Peer peer in peers)
            {
                if (peer?.Account == null || peer.Pose == null || string.IsNullOrEmpty(peer.ResumeKey)) continue;
                if (campaignAuthorityRuns.TryGetValue(peer.ResumeKey, out var junto) && junto.Grupo != null)
                {
                    if (CampaignActor(peer))
                    {
                        TickCampaignWorkshopSupport(peer);
                        // Na reunião final o grupo não tem ator selecionado até todos chegarem.
                        if (junto.Execution.Data.node == CostaCampaignDefinition.InicioLiberdade &&
                            GrupoJogavel(junto) && Campaign.Current(peer.Account.campaign) is { } no && no.id == junto.Execution.Data.node)
                            PosicionarAliado(junto, no, peer.Pose.pos, now);
                    }
                    continue;
                }
                if (!CampaignActor(peer))
                {
                    if (campaignAuthorityRuns.TryGetValue(peer.ResumeKey, out var paused))
                    {
                        paused.LastSeen = now;
                        if (peer.Pose.health <= 0 || now < peer.HeldUntil || peer.Pose.police) paused.Execution.Fail();
                        SaveCampaignAuthority(peer, paused, now);
                    }
                    continue;
                }
                TickCampaignWorkshopSupport(peer);
                var run = GetCampaignAuthority(peer);
                if (run == null) continue;
                if (!PedidoVigente(peer, run, now)) run.PedidoGrupo = 0;
                AvancarExecucao(peer, run, dt, now);
            }
            AtualizarGruposDaHistoria(dt, now);
            campaignAuthorityExpired.Clear();
            foreach (var pair in campaignAuthorityRuns)
                if (now - pair.Value.LastSeen > ResumeLifetime) campaignAuthorityExpired.Add(pair.Key);
            foreach (string key in campaignAuthorityExpired) campaignAuthorityRuns.Remove(key);
        }

        private void AvancarExecucao(Peer peer, CampaignAuthorityRun run, float dt, float now)
        {
            int revisao = run.Execution.Data.revision;
            run.LastSeen = now;
            var observation = CampaignObservation(peer);
            bool entregue = false;
            var dados = run.Execution.Data;
            var capitulo = Campaign.Current(peer.Account.campaign);
            int carro = observation.Vehicle;
            if (dados.outcome == CostaCampaignExecution.Outcome.Active && observation.CanAct &&
                carro >= 0 && carro == CostaCampaignExecution.VeiculoDaEtapa(capitulo, dados.stage) &&
                capitulo.stages[dados.stage].type == CostaCampaign.StageType.VehicleDelivery &&
                CostaCampaignExecution.EmbarqueDaHistoria(dados.node, dados.stage, dados.resgatado, out var partida) &&
                peer.SideJob?.Active != true && !SeatOccupied(carro, 1) &&
                CostaCampaign.StagePoint(capitulo, capitulo.stages[dados.stage], out var destino))
            {
                entregue = run.Escolta.Escoltar(partida, destino, sceneVehicles[carro],
                    observation.Position, observation.Speed, dt, dados.resgatado);
                if (run.Escolta.TempoEsgotado) run.Execution.Fail();
                else if (!entregue) hostCars[carro].corrida = run.Escolta.Current;
            }
            else if (run.Escolta.Active) run.Escolta.Cancel();
            if (dados.node == "cl2_10" && dados.outcome == CostaCampaignExecution.Outcome.Active &&
                (dados.stage == 1 || dados.stage == 0 && carro == dados.targetVehicle))
                traffic?.AcompanharComboio(dados.stage == 1);
            var progresso = peer.Account.campaign;
            if (run.Grupo != null && dados.outcome == CostaCampaignExecution.Outcome.Active && dados.guards.Length == 0 &&
                capitulo.stages[dados.stage].type == CostaCampaign.StageType.CombatEliminate)
            {
                // Trocar de ator não pode reduzir a dificuldade da equipe.
                var etapa = capitulo.stages[dados.stage];
                foreach (var conta in run.Grupo.Contas)
                    if (CostaCampaignConsequences.GuardCount(capitulo, etapa, conta.campaign) >
                        CostaCampaignConsequences.GuardCount(capitulo, etapa, progresso)) progresso = conta.campaign;
            }
            if (run.ExecucaoDaEscolta != dados.runId)
            {
                run.LimparCaminho();
                run.ExecucaoDaEscolta = dados.runId;
            }
            run.Execution.StepComContexto(observation, progresso, dt, false, PosicaoDeGuarda, VisaoDaCampanha,
                AlertarNaHistoria, (this, run, peer), entregue,
                traffic?.Incident?.interceptado == true ? traffic.Incident.escolta : null, run.MoverTestemunha);
            PosicionarAliado(run, capitulo, observation.Position, now);
            AvancarEsquadraoDaCampanha(run, observation, now);
            int damage = run.Execution.DamageTaken;
            if (damage > 0 && now >= peer.RespawnProtection)
            {
                int absorbed = Math.Min(peer.Pose.armor, (damage + 1) / 2);
                peer.Pose.armor -= absorbed;
                damage -= absorbed;
                if (damage >= peer.Pose.health)
                {
                    run.Execution.Fail();
                    if (peer.Pose.vehicle >= 0) ReleaseVehicle(peer);
                }
                ApplyFallDamage(peer, damage, now);
                peer.Snapshot.harmSource = run.Execution.DamageSource;
            }
            SaveCampaignAuthority(peer, run, now, force: run.Grupo != null && dados.revision != revisao);
            if (run.Grupo == null && !run.ConcluirPeloDiario && run.Execution.Ready && !run.Execution.Dirty && capitulo?.avancoAutomatico == true &&
                Campaign.TryAdvance(ledger, peer.Account, 0, capitulo.id, 0, peer.Pose.pos, carro >= 0,
                    peer.Bag, observation.Speed, proof: run.Execution.Proof(peer.Account.campaign), automatico: true))
            {
                campaignAuthorityRuns.Remove(peer.ResumeKey);
                SetNotice(peer, 39);
            }
        }

        private static void AvancarEsquadraoDaCampanha(CampaignAuthorityRun run,
            CostaCampaignExecution.Observation observacao, float agora)
        {
            var dados = run.Execution.Data;
            var guardas = dados.guards;
            if (dados.outcome != CostaCampaignExecution.Outcome.Active || guardas.Length == 0 ||
                !observacao.CanAct || observacao.Vehicle >= 0)
                return;
            if (run.EtapaTatica != dados.stage)
            {
                run.EtapaTatica = dados.stage;
                run.UltimoContatoAte = run.ProximaTatica = 0f;
                run.ProximoGuarda = 0;
                Array.Clear(run.PressaoAte, 0, run.PressaoAte.Length);
            }
            if (agora < run.ProximaTatica)
                return;
            run.ProximaTatica = agora + (Application.isMobilePlatform ? .24f : .16f);
            int indice = run.ProximoGuarda++ % guardas.Length;
            var guarda = guardas[indice];
            if (guarda.health <= 0)
                return;
            Vector3 dist = observacao.Position - guarda.position;
            if (dist.sqrMagnitude >= 28f * 28f)
                return;
            bool avistou = CampaignVisible(guarda.position + Vector3.up * 1.25f, observacao.Position + Vector3.up);
            if (avistou)
            {
                run.UltimoContato = observacao.Position;
                run.UltimoContatoAte = agora + 2.4f;
            }
            if (guarda.boss || dist.sqrMagnitude < 3.5f * 3.5f)
                return;
            bool pressionado = agora < run.PressaoAte[indice];
            if (pressionado && !avistou)
                return; // mantém a posição protegida, sem sair para perseguir um alvo no escuro
            if (!pressionado && (indice % 3 == 0 || !avistou && agora >= run.UltimoContatoAte))
                return;
            Vector3 vetor = Vector3.ProjectOnPlane(run.UltimoContato - guarda.position, Vector3.up);
            if (vetor.sqrMagnitude < 1f)
                return;
            vetor.Normalize();
            float lado = (indice & 1) != 0 ? 1f : -1f;
            Vector3 lateral = Vector3.Cross(Vector3.up, vetor) * lado;
            if (pressionado)
            {
                // Procura a margem próxima de uma obstrução. Nunca escolhe uma posição
                // vinda do cliente, nem ocupa a cápsula reservada de outro guarda.
                Vector3 recuo = -vetor * .12f;
                for (int ladoDaParede = 1; ladoDaParede >= -1; ladoDaParede -= 2)
                {
                    Vector3 passoDeAbrigo = lateral * (.34f * ladoDaParede) + recuo;
                    if (TentarDeslocarGuardaDaCampanha(guardas, indice, passoDeAbrigo, observacao.Position,
                        exigirAbrigo: true))
                        return;
                }
                TentarDeslocarGuardaDaCampanha(guardas, indice, -vetor * .29f, observacao.Position);
                return;
            }
            Vector3 passo = lateral + vetor * (avistou ? .07f : .53f);
            TentarDeslocarGuardaDaCampanha(guardas, indice, passo * .30f, observacao.Position);
        }

        private static bool TentarDeslocarGuardaDaCampanha(CostaCampaignExecution.GuardState[] guardas,
            int indice, Vector3 passo, Vector3 jogador, bool exigirAbrigo = false)
        {
            var guarda = guardas[indice];
            Vector3 origem = guarda.position;
            if (!NavMesh.SamplePosition(origem + passo, out NavMeshHit malha, .33f, NavMesh.AllAreas) ||
                (malha.position - origem).sqrMagnitude > .52f * .52f ||
                Mathf.Abs(malha.position.y - origem.y) > .20f ||
                (malha.position - jogador).sqrMagnitude < 2.2f * 2.2f ||
                NavMesh.Raycast(origem, malha.position, out _, NavMesh.AllAreas) ||
                !CostaParkour.Sweep(origem, malha.position) || !CostaParkour.Fits(malha.position) ||
                exigirAbrigo && CampaignVisible(malha.position + Vector3.up * 1.25f, jogador + Vector3.up))
                return false;
            for (int i = 0; i < guardas.Length; i++)
                if (i != indice && guardas[i].health > 0 && (malha.position - guardas[i].position).sqrMagnitude < 1.2f * 1.2f)
                    return false;
            guarda.position = malha.position;
            return true;
        }

        private bool SaveCampaignAuthority(Peer peer, CampaignAuthorityRun run, float now, bool force = false)
        {
            if (!run.Execution.Dirty) return true;
            if (!force && now < run.NextSave) return false;
            run.NextSave = now + .75f;
            if (run.Grupo != null)
            {
                if (!ledger.SalvarEtapaCompartilhada(run.Grupo.Contas, run.Execution.Data)) return false;
                run.Execution.Saved();
                return true;
            }
            var old = peer.Account.campaign;
            var next = CostaCampaign.CopyProgress(old) ?? new CostaCampaign.Progress { node = run.Execution.Data.node };
            next.node = run.Execution.Data.node;
            next.execution = run.Execution.Data.Copy();
            next.execution.savePending = false;
            next.stage = next.execution.stage;
            if (!ledger.SaveCampaign(peer.Account, old?.node, 0, next, 0)) return false;
            run.Execution.Saved();
            return true;
        }

        private void TickCampaignWorkshopSupport(Peer peer)
        {
            var old = peer.Account.campaign;
            if (!CostaCampaignConsequences.WorkshopSupport(old) || peer.Pose.health >= CostaEncounter.VidaPadrao || peer.Pose.vehicle >= 0 ||
                peer.Pose.wantedLevel != 0 || !CostaCampaign.TryPoint("oficina", out Vector3 workshop) ||
                !Near(peer.Pose.pos, workshop, 3.4f)) return;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (old.nextSupportUtc > now) return;
            var next = CostaCampaign.CopyProgress(old);
            next.nextSupportUtc = now + 95;
            if (ledger.SaveCampaign(peer.Account, old.node, 0, next, 0)) peer.Pose.health = Math.Min(CostaEncounter.VidaPadrao, peer.Pose.health + 25);
        }

        private static bool CampaignVisible(Vector3 from, Vector3 to) => !Physics.Linecast(from, to,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private static Vector3? CampaignGuardSpawn(Vector3 candidate)
        {
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit nav, 2f, NavMesh.AllAreas) ||
                Mathf.Abs(nav.position.y - candidate.y) > .6f) return null;
            return PisoLivreDaCampanha(nav.position);
        }

        private static Vector3? PisoLivreDaCampanha(Vector3 candidate)
        {
            if (!Physics.Raycast(candidate + Vector3.up * .5f, Vector3.down, out RaycastHit floor, 1.1f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < .7f ||
                Physics.CheckCapsule(floor.point + Vector3.up * .4f, floor.point + Vector3.up * 1.5f, .37f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
            return floor.point;
        }

        private static void PosicionarAliado(CampaignAuthorityRun run, CostaCampaign.Node capitulo,
            Vector3 jogador, float agora)
        {
            var estado = run.Execution.Data;
            if (estado.outcome != CostaCampaignExecution.Outcome.Active ||
                (uint)estado.stage >= (uint)capitulo.stages.Length) return;
            var etapa = capitulo.stages[estado.stage];
            if (string.IsNullOrEmpty(etapa.protegido) ||
                run.MesmoContato && (run.Aliado != Vector3.zero || agora < run.NovoContatoEm) ||
                !CostaCampaign.StagePoint(capitulo, etapa, out Vector3 marco) ||
                (jogador - marco).sqrMagnitude > 68f * 68f) return;
            run.ExecucaoDoAliado = estado.runId;
            run.EtapaDoAliado = estado.stage;
            run.NovoContatoEm = agora + .75f;
            run.Aliado = CostaCampaignExecution.PosicionarContato(etapa, marco, PisoLivreDaCampanha) ?? Vector3.zero;
        }

        private static void EscalateCampaignAuthority(Peer peer, int stars)
        {
            float now = Time.realtimeSinceStartup;
            peer.Pose.wantedLevel = Mathf.Clamp(Math.Max(peer.Pose.wantedLevel, stars), 1, MaxWanted);
            int level = peer.Pose.wantedLevel;
            peer.Rastro.Registrar(peer.Pose.pos, level, now, PerfilProcurado.Para(level).Resposta);
            peer.PursuitPeak = Math.Max(peer.PursuitPeak, level);
        }

        private bool CampaignAuthorityValidateChoice(Peer peer, string node, string expectedRun, int expectedRevision,
            int expectedStage, out CostaCampaign.CompletionProof proof)
        {
            proof = null;
            var run = GetCampaignAuthority(peer);
            if (run == null || run.Execution.Data.node != node || !run.Execution.Matches(expectedRun, expectedRevision, expectedStage) ||
                !run.Execution.Ready || run.Execution.Dirty ||
                !Campaign.Checkpoint(peer.Account.campaign, peer.Pose.pos, peer.Pose.vehicle >= 0, peer.Bag,
                    CampaignObservation(peer).Speed)) return false;
            proof = run.Execution.Proof(peer.Account.campaign);
            return proof != null;
        }

        // Integrar depois dos gates comuns de autenticação/estado do Receive existente.
        private void ReceiveCampaignAuthority(Peer peer, Frame msg)
        {
            if (!CampaignActor(peer) || msg == null || msg.transaction <= 0 || msg.option < 1 || msg.option >= int.MaxValue ||
                msg.index < 0 || msg.index > (int)CampaignIntent.PularCena || msg.name?.Length > 96 || msg.chatText?.Length != 32) return;
            var run = GetCampaignAuthority(peer);
            if (run == null || run.Execution.Data.node != msg.name ||
                !run.Execution.Matches(msg.chatText, (int)msg.option, msg.amount)) { SetNotice(peer, 37); return; }
            var intent = (CampaignIntent)msg.index;
            if (msg.transaction <= peer.UltimoComandoHistoria) return;
            peer.UltimoComandoHistoria = msg.transaction;
            if (intent is CampaignIntent.Reunir or CampaignIntent.Separar or CampaignIntent.PularCena)
            {
                if (!ComandoHistoriaEmGrupo(peer, run, intent)) SetNotice(peer, PedidoHistoriaRecusado);
                return;
            }
            if (run.Grupo != null && (intent is CampaignIntent.Choice or CampaignIntent.Abandon ||
                !GrupoJogavel(run))) { SetNotice(peer, 37); return; }
            int papel = PapelDaEtapa(run);
            if (intent == CampaignIntent.Use && papel >= 0 && run.Grupo.Contas[papel] != peer.Account)
            { SetNotice(peer, AcaoDeOutro); return; }
            bool accepted = false;
            bool alarmeDoTerminal = false;
            if (intent == CampaignIntent.Choice)
            {
                if (CampaignAuthorityValidateChoice(peer, msg.name, msg.chatText, (int)msg.option, msg.amount, out var proof))
                    accepted = Campaign.TryAdvance(ledger, peer.Account, msg.id, msg.name, msg.transaction, peer.Pose.pos,
                        peer.Pose.vehicle >= 0, peer.Bag, CampaignObservation(peer).Speed, proof: proof);
                if (accepted) campaignAuthorityRuns.Remove(peer.ResumeKey);
            }
            else if (intent == CampaignIntent.Retry)
            {
                var candidate = run.Execution.CopyForIntent();
                accepted = candidate.Retry() && CommitCampaignIntent(peer, run, candidate);
            }
            else if (intent == CampaignIntent.Abandon)
            {
                var candidate = run.Execution.CopyForIntent();
                int revision = candidate.Data.revision;
                candidate.Fail(abandon: true);
                accepted = revision != candidate.Data.revision && CommitCampaignIntent(peer, run, candidate);
            }
            else if (run.Execution.Data.outcome == CostaCampaignExecution.Outcome.Active)
            {
                var node = Campaign.Current(peer.Account.campaign);
                if (node == null || run.Execution.Data.stage < 0 || run.Execution.Data.stage >= (node.stages?.Length ?? 0))
                { SetNotice(peer, 37); return; }
                var stage = node.stages[run.Execution.Data.stage];
                if ((stage.type is CostaCampaign.StageType.LootCollect or CostaCampaign.StageType.WorldContact) ||
                    CostaCampaignExecution.PatamarDiscreto(node, stage, out _) ||
                    CostaCampaignExecution.EtapaDeResgate(node.id, run.Execution.Data.stage))
                {
                    var candidate = run.Execution.CopyForIntent();
                    int revision = candidate.Data.revision;
                    var observador = CampaignObservation(peer);
                    if (CostaCampaignExecution.PatamarDiscreto(node, stage, out var patamar) &&
                        CostaCampaignExecution.EntradaDiscreta(observador.Position, patamar, observador.Vehicle < 0,
                            observador.Agachado, observador.Wanted, run.Execution.Data.guards.Length > 0, false)
                            != CostaCampaignExecution.EstadoFurtivo.Pronto)
                        return;
                    if (stage.terminal)
                    {
                        if (!observador.CanAct || observador.Vehicle >= 0 || msg.id == 0 ||
                            !CostaCampaignExecution.TerminalAoAlcance(node, candidate.Data.stage, observador.Position))
                            return;
                        if (CostaCampaignExecution.RadioDoGrandeGolpe(node.id, candidate.Data.stage))
                        {
                            if (!candidate.ConfirmarRadio(observador, msg.id))
                            {
                                SetNotice(peer, 37);
                                return;
                            }
                        }
                        else if (msg.id != CostaHackingMinigame.Codigo(node.id, candidate.Data.stage))
                        {
                            alarmeDoTerminal = true;
                            candidate.Fail();
                        }
                        else
                            candidate.Step(observador, peer.Account.campaign, 0f, true, PosicaoDeGuarda, VisaoDaCampanha, null);
                    }
                    else
                        candidate.Step(observador, peer.Account.campaign, 0f, true,
                            PosicaoDeGuarda, VisaoDaCampanha, null,
                            comboio: traffic?.Incident?.interceptado == true ? traffic.Incident.escolta : null);
                    accepted = revision != candidate.Data.revision && CommitCampaignIntent(peer, run, candidate);
                }
            }
            // Só o fechamento do capítulo concede XP. Retomar, abandonar ou interagir
            // com cada contato não equivale ao recebimento de um prêmio por capítulo.
            if (accepted && alarmeDoTerminal)
            {
                RaiseHeat(peer, Time.realtimeSinceStartup, true);
                SetNotice(peer, 84);
            }
            else
                SetNotice(peer, !accepted ? 37 : intent == CampaignIntent.Choice ? 39 : EtapaHistoriaSalva);
        }

        private bool CommitCampaignIntent(Peer peer, CampaignAuthorityRun run, CostaCampaignExecution candidate)
        {
            var previous = run.Execution;
            float nextSave = run.NextSave;
            run.Execution = candidate;
            if (SaveCampaignAuthority(peer, run, Time.realtimeSinceStartup, force: true)) return true;
            run.Execution = previous;
            run.NextSave = nextSave;
            return false;
        }

        // O chamador já consumiu munição/cooldown e calculou a oclusão e o peer mais próximo.
        // Não expor via pedido de "matei guarda" nem aceitar guardId/dano do cliente.
        private bool TryDamageCampaignAlongRay(Peer shooter, Vector3 origin, Vector3 direction, float closest, int damage, out bool killed)
        {
            killed = false;
            var run = GetCampaignAuthority(shooter);
            if (run == null || damage <= 0 || run.Execution.Data.outcome != CostaCampaignExecution.Outcome.Active ||
                run.Grupo != null && !GrupoJogavel(run)) return false;
            int target = -1;
            foreach (var guard in run.Execution.Data.guards)
            {
                if (guard.health <= 0) continue;
                float distance = CapsuleEntry(origin - (guard.position + Vector3.up * .91f), direction, .56f, .32f);
                if (distance < closest) { closest = distance; target = guard.id; }
            }
            var estado = run.Execution.Data;
            bool AntesDoAlvo(Vector3 posicao) => CapsuleEntry(origin - (posicao + Vector3.up * .91f),
                direction, .58f, .33f) < closest;
            bool feriuTestemunha = estado.temTestemunha && AntesDoAlvo(estado.testemunha);
            if (feriuTestemunha || (run.MesmoContato && run.Aliado != Vector3.zero && AntesDoAlvo(run.Aliado)) ||
                (run.Escolta.APeNaHistoria && Campaign.Current(shooter.Account.campaign).stages[estado.stage].type ==
                    CostaCampaign.StageType.VehicleDelivery && AntesDoAlvo(run.Escolta.Current.passageiro)))
            {
                run.Execution.Fail();
                run.Escolta.Cancel();
                SaveCampaignAuthority(shooter, run, Time.realtimeSinceStartup, force: true);
                int aviso = feriuTestemunha ? 82 : 85;
                if (run.Grupo == null) SetNotice(shooter, aviso);
                else foreach (var membro in run.Grupo.Presentes)
                    if (membro != null) SetNotice(membro, aviso);
                return true;
            }
            if (target < 0 || !run.Execution.Hit(target, damage, out killed)) return false;
            if (!killed)
                run.PressaoAte[target] = Time.realtimeSinceStartup + 2f;
            shooter.Snapshot.hitMarkerSequence++;
            shooter.Snapshot.hitMarkerKill = killed;
            RaiseHeat(shooter, Time.realtimeSinceStartup, true);
            return true;
        }

        private CostaCampaignExecution.State CampaignAuthoritySnapshot(Peer peer)
        {
            if (peer?.ResumeKey == null || !campaignAuthorityRuns.TryGetValue(peer.ResumeKey, out var run) ||
                Campaign?.Current(peer.Account?.campaign)?.id != run.Execution.Data.node) return null;
            // Somente o retrato da própria conexão pode ser reescrito. Os
            // clientes, o livro e a execução continuam com cópias independentes.
            var origem = run.Execution.Data;
            var state = peer.Snapshot.campaignAuthority;
            if (state == null || state.runId != origem.runId || origem.guards?.Length != state.guards.Length)
                state = origem.Copy();
            else
            {
                state.version = origem.version;
                state.edicao = origem.edicao;
                state.node = origem.node;
                state.runId = origem.runId;
                state.revision = origem.revision;
                state.stage = origem.stage;
                state.targetVehicle = origem.targetVehicle;
                state.outcome = origem.outcome;
                state.elapsed = origem.elapsed;
                state.deadlineUtc = origem.deadlineUtc;
                state.escapeStarted = origem.escapeStarted;
                state.sawWanted = origem.sawWanted;
                state.temTestemunha = origem.temTestemunha;
                state.testemunha = origem.testemunha;
                state.tempoLongeDoCombate = origem.tempoLongeDoCombate;
                state.resgatado = origem.resgatado;
                for (int i = 0; i < state.guards.Length; ++i)
                {
                    var guarda = origem.guards[i];
                    if (guarda == null)
                    {
                        state.guards[i] = null;
                        continue;
                    }
                    var copia = state.guards[i] ??= new CostaCampaignExecution.GuardState();
                    copia.id = guarda.id;
                    copia.health = guarda.health;
                    copia.position = guarda.position;
                    copia.yaw = guarda.yaw;
                    copia.boss = guarda.boss;
                }
            }
            state.savePending = run.Execution.Dirty;
            state.aliadoEmCena = run.MesmoContato ? run.Aliado : Vector3.zero;
            return state;
        }

        private void FailCampaignAuthority(Peer peer)
        {
            if (peer?.ResumeKey == null || !campaignAuthorityRuns.TryGetValue(peer.ResumeKey, out var run)) return;
            run.Execution.Fail();
            SaveCampaignAuthority(peer, run, Time.realtimeSinceStartup, force: true);
        }

        internal void ClearCampaignAuthority()
        {
            gruposDaHistoria.Clear(); GrupoHistoria = CenaHistoria = ResponsavelHistoria = 0; VotouHistoria = false;
            campaignAuthorityRuns.Clear(); campaignAuthorityExpired.Clear(); CampaignAuthorityView = null;
        }
    }
}
