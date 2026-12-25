using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaCampaignRunner
    {
        private sealed class Guard
        {
            internal HarborCharacter Character;
            internal CapsuleCollider Hitbox;
            internal GameObject Flash;
            internal bool FlashAtivo;
            internal Transform Adereco;
            internal int Health = 70;
            internal bool Boss;
            internal int Flanco;
            internal float ReverFlanco;
            internal NavMeshAgent Agent;
            internal float AimTime, AimInterval, FlashTime;
            internal int Ordem, Disparos;
            internal float ProximaVisao;
            internal bool ViuJogador;
            internal float BuscarAbrigoAte;
            internal Vector3? Abrigo;
        }

        private static readonly Vector3[] GuardOffsets =
        {
            new(-3.4f, 0, -1.6f), new(3.5f, 0, -1.3f), new(-2.4f, 0, 3.2f),
            new(3.1f, 0, 3.0f), new(0, 0, -4.0f), new(-5.1f, 0, 1.2f),
            new(5.0f, 0, 1.4f), new(0, 0, 4.6f)
        };
        private static readonly Vector3[] RecuosDaMareBaixa =
        {
            new(-1.75f, 0f, -.7f), new(3.5f, 0f, -1.3f),
            new(-1.8f, 0f, 2.4f), new(3.1f, 0f, 3f)
        };
        private readonly Vector3[] posicoesDosCapangas = new Vector3[GuardOffsets.Length];
        private float proximaTentativaDeAparicao;
        private const int LimiteDeTentativasDeAparicao = 8;
        private int tentativasDeAparicao;
        private string motivoDaFalha;

        private readonly HarborBlockout art;
        private HarborCharacter testemunha;
        private CapsuleCollider caixaDaTestemunha, caixaDoContato, caixaDoPassageiro;
        private float tempoLongeDoCombate;
        private CostaCaminhoDaTestemunha caminhoDaTestemunha;
        private Func<Vector3, Vector3, float, Vector3> moverTestemunha;
        private readonly Transform root;
        private readonly CostaEffects effects;
        private readonly CostaCampaign campaign;
        private readonly bool emReplay;
        private readonly Func<CostaCampaign.Progress> progress;
        private readonly Action<int> escalate;
        private readonly Action<string> notice;
        private readonly List<Guard> guards = new();
        private AudioClip enemyShot;
        private GameObject scene;
        private HarborCharacter worldContact;
        private HarborCharacter liaAguardando, ruiAguardando;
        private readonly List<HarborCharacter> aliadosEmCena = new(4);
        private int mascaraAliadosEmCena = -1;
        private string cenaAliadosNo;
        private int cachedEscortFaixa = -1;
        private int resgatado;
        internal int PessoaResgatada => nodeId == "cl2_12" ? resgatado : 0;
        private Transform ultimoCarroAlegorico;
        internal bool ApagaoAtivo => nodeId == "cl2_08" && Active && stageIndex > 0 &&
            Current?.id == "cl2_08";
        private float tentarContatoEm;
        private string nodeId;
        private int decisionCount, stageIndex, kills;
        private int falasDaEtapa;
        private float tempoEmbarcadoHistoria;
        private bool portaoArmado, portaoAvisado;
        private CostaTrechoDaMare trecho;
        private CostaPassagemDeCarro passagemDeCarro;
        private int segundosExibidos = -1;
        private float elapsed;
        private Vector3 ultimoAlvoDoGrupo;
        private float lembrarAlvoAte;
        private bool complete, failed, escapeStarted, sawWanted;
        private int health = 100;
        private string cachedStatus;
        private string cachedStatusNode;
        private string[] cachedStatusDecisions;
        private int cachedStatusFlags, cachedStatusMare;
        private int cachedStatusStage;
        private int cachedStatusKills;
        private string cachedEscortStatus, cachedEscortNode;
        private int cachedEscortStage, cachedEscortSeconds;
        private bool cachedEscortPortuguese;
        private bool cachedStatusComplete;
        private bool cachedStatusPortuguese;
        internal Func<bool> ReplicaOnline;
        internal Func<CostaCampaignExecution.State> ReplicaState;
        internal Action<CostaCampaignExecution.State> RequestUse;
        internal Func<CostaVehicle[]> Vehicles;
        internal Func<int> CurrentVehicle;
        internal Func<int, CostaSideJobs.View> CorridaDaSala;
        internal Func<bool> ServicoAtivo;
        private CostaSideJobs escoltaSolo;
        internal Func<string, bool, bool> AtividadeMare;
        internal Func<Vector3, bool> FotografarMare;
        internal string AtividadeAtualMare
        {
            get
            {
                var no = Current;
                var etapas = no?.stages;
                if (!Active || no?.id != nodeId || etapas == null || (uint)stageIndex >= (uint)etapas.Length)
                    return null;
                var etapa = etapas[stageIndex];
                return etapa?.type == CostaCampaign.StageType.CampaignActivity ? etapa.transfer : null;
            }
        }
        private string replicaRun;
        private bool wasReplica;
        private string soloRun = Guid.NewGuid().ToString("N");
        private bool IsReplica => ReplicaOnline?.Invoke() == true;
        internal CostaCampaign.CompletionProof Proof => !emReplay && !IsReplica && ReadyForChoice && Current != null
            ? new CostaCampaign.CompletionProof(progress?.Invoke(), Current.id, PessoaResgatada) : null;

        internal CostaCampaignExecution.State CaptureState()
        {
            var current = Current;
            if (emReplay || IsReplica || current == null || current.id != nodeId || trecho.Aguardando) return null;
            // O ID no snapshot é o veículo ocupado. Não assine um resgate com outro carro.
            if (nodeId == "mare_08" && stageIndex == 2 && (veiculoResgate < 0 || CurrentVehicle?.Invoke() != veiculoResgate))
                return null;
            var state = new CostaCampaignExecution.State
            {
                node = nodeId, edicao = CostaCampaignExecution.Edicao(current), runId = soloRun, stage = CompletedStages,
                targetVehicle = CostaCampaignExecution.RequiredVehicle(current),
                outcome = complete ? CostaCampaignExecution.Outcome.Ready : failed ? CostaCampaignExecution.Outcome.Failed :
                    CostaCampaignExecution.Outcome.Active,
                elapsed = elapsed, escapeStarted = escapeStarted, sawWanted = sawWanted, resgatado = PessoaResgatada,
                guards = Array.Empty<CostaCampaignExecution.GuardState>()
            };
            if (Active && testemunha?.Root != null && current.stages != null &&
                (uint)state.stage < (uint)current.stages.Length &&
                current.stages[state.stage]?.escoltarTestemunha == true)
            {
                state.temTestemunha = true;
                state.testemunha = testemunha.Root.position;
            }
            if (!complete && current.stages != null && state.stage < current.stages.Length &&
                current.stages[state.stage]?.type == CostaCampaign.StageType.CombatEliminate)
            {
                state.guards = new CostaCampaignExecution.GuardState[guards.Count];
                for (int i = 0; i < guards.Count; i++)
                {
                    Guard guard = guards[i];
                    state.guards[i] = new CostaCampaignExecution.GuardState
                    {
                        id = i, health = Mathf.Clamp(guard.Health, 0, guard.Boss ? BossMaxHealth : 70),
                        boss = guard.Boss, position = guard.Character?.Root?.position ?? default,
                        yaw = guard.Character?.Root?.eulerAngles.y ?? 0f
                    };
                }
            }
            return state;
        }

        internal CostaCampaignRunner(HarborBlockout art, Transform parent, CostaEffects effects, CostaCampaign campaign,
            Func<CostaCampaign.Progress> progress, Action<int> escalate, Action<string> notice, bool emReplay = false)
        {
            this.art = art;
            this.effects = effects;
            this.campaign = campaign;
            this.emReplay = emReplay;
            this.progress = progress;
            this.escalate = escalate;
            this.notice = notice;
            root = new GameObject("Costa campaign stages").transform;
            root.SetParent(parent, false);
        }

        internal int DamageTaken { get; private set; }
        internal Vector3? DamageSource { get; private set; }
        internal Vector3? EntradaDoCombate { get; private set; }
        internal bool Failed => failed;
        internal bool PassagemSilenciosa { get; private set; }
        internal bool Complete => complete;
        internal bool Active => nodeId != null && !failed && !complete;
        internal bool BloqueiaAtividadeLocal(Vector3 jogador)
        {
            if (!Active)
                return false;
            var no = Current;
            var etapas = no?.stages;
            if (etapas == null || stageIndex < 0 || stageIndex >= etapas.Length || etapas[stageIndex] == null)
                return true;
            var etapa = etapas[stageIndex];
            if (etapa.timeLimit > 0f || etapa.type == CostaCampaign.StageType.EscapePolice)
                return true;
            if (etapa.type == CostaCampaign.StageType.ReachLocation)
                return false;
            if (!CostaCampaign.TryPoint(no.anchor, out Vector3 ponto))
                return true;
            if (CostaCampaign.TryPoint(etapa.anchor, out Vector3 pontoDaEtapa))
                ponto = pontoDaEtapa;
            // O mesmo raio em que a campanha pode ativar os guardas.
            return (jogador - ponto).sqrMagnitude < 68f * 68f;
        }
        internal int BossHealth
        {
            get
            {
                foreach (Guard guard in guards)
                    if (guard.Boss)
                        return guard.Health;
                return 0;
            }
        }
        internal void BuscarAlvoDeMira(ref CostaAssistenciaMira mira)
        {
            if (!Active)
                return;
            foreach (Guard guarda in guards)
                if (guarda.Health > 0)
                    mira.Considerar(guarda.Hitbox);
        }

        internal const int BossMaxHealth = 245;
        internal event Action<Vector3> Showcase;
        internal event Action ChegouNaMareBaixa;
        internal Func<string, CostaCampaign.Stage, int, bool> TrocarFrente;
        private CostaCheckpoint retomadaOperacao;
        private bool protegidoNaCobertura;
        private Vector3 alturaEspiada;
        internal void RetomarOperacao(CostaCheckpoint checkpoint)
        {
            if (emReplay || IsReplica) return;
            // O primeiro Step pode ser adiado pela introdução, pausa ou menu de
            // slot. Não deixe a falha, prova ou alvos da execução antiga ativos.
            ClearScene();
            failed = complete = false;
            stageIndex = 0;
            DamageTaken = 0;
            DamageSource = EntradaDoCombate = EntradaDaEtapa = null;
            trecho = default;
            retomadaOperacao = checkpoint;
            nodeId = null;
        }
        private int observedAct;
        private int ultimaApresentacaoDeCombate = -1;

        // Mesmo sem uma gravação possível (trânsito, perseguição, IO ocupado),
        // repetir deve partir da entrada, não levar o jogador ao objetivo futuro.
        internal Vector3? EntradaDaEtapa { get; private set; }
        internal int VeiculoNaEntrada { get; private set; } = -1;
        private void MarcarEntrada(Vector3 local)
        {
            EntradaDaEtapa = CostaCampaignExecution.Point(local) ? local : null;
            VeiculoNaEntrada = CurrentVehicle?.Invoke() ?? -1;
        }
        internal Vector3? MarcoDaRetomada
        {
            get
            {
                CostaCampaign.Node no = Current;
                if (no == null || no.id != nodeId || !CostaCampaign.TryPoint(no.anchor, out Vector3 marco))
                    return null;
                if (trecho.Partida.HasValue) return trecho.Partida;
                CostaCampaign.Stage[] etapas = no.stages;
                if (etapas != null && stageIndex >= 0 && stageIndex < etapas.Length &&
                    CostaCampaign.TryPoint(etapas[stageIndex]?.anchor, out Vector3 marcoDaEtapa))
                    marco = marcoDaEtapa;
                return marco;
            }
        }
        internal bool ReadyForChoice => Current != null && (Current.ending != 0 ||
            (nodeId != null && nodeId == Current.id && complete));
        internal int CompletedStages
        {
            get
            {
                CostaCampaign.Node node = Current;
                int total = node?.stages?.Length ?? 0;
                if (node == null || node.ending != 0 || total == 0)
                    return total;
                return node.id != nodeId ? 0 : complete ? total : Mathf.Clamp(stageIndex, 0, total);
            }
        }

        internal bool ResolverTerminal(Vector3 posicao, bool sucesso)
        {
            var node = Current;
            if (IsReplica || !Active || node == null || node.id != nodeId ||
                !CostaCampaignExecution.TerminalAoAlcance(node, stageIndex, posicao) ||
                CostaCampaignExecution.RadioDoGrandeGolpe(node.id, stageIndex))
                return false;
            if (sucesso) CompleteStage();
            else Fail(L("The terminal raised the alarm.", "O terminal disparou o alarme."));
            return true;
        }

        internal static readonly CostaVozFrete.Recado RadioGrandeGolpe = new("golpe_radio_sintonizado", 4.2f,
            "Duda: Signal locked. See you at the pier.",
            "Duda: Rádio sintonizado. Te vejo no píer.");
        internal Action<CostaVozFrete.Recado> TocarRecado;

        internal bool ResolverRadioDoGrandeGolpe(Vector3 posicao, string execucao, int codigo)
        {
            var no = Current;
            if (IsReplica || !Active || no == null || no.id != nodeId || execucao != soloRun ||
                codigo == 0 || codigo != CostaCampaignExecution.SequenciaDoRadio(soloRun) ||
                !CostaCampaignExecution.RadioDoGrandeGolpe(no.id, stageIndex) ||
                !CostaCampaignExecution.TerminalAoAlcance(no, stageIndex, posicao))
                return false;
            CompleteStage();
            TocarRecado?.Invoke(RadioGrandeGolpe);
            notice?.Invoke(RadioGrandeGolpe.Texto);
            return true;
        }

        internal int VeiculoDaRetomada => !IsReplica && failed && Current?.id == nodeId
            ? CostaCampaignExecution.VeiculoDaEtapa(Current, stageIndex) : -1;
        internal string NoAtual => Current?.id;
        internal string NoEmExecucao => nodeId;
        internal int EtapaEmExecucao => stageIndex;
        internal string ExecucaoSolo => IsReplica || !Active ? null : soloRun;
        internal CostaCampaign.Node Current => campaign?.Current(progress?.Invoke());

        // Uma réplica sem execução confirmada ainda não tem um alvo para mostrar.
        // Não confundir a etapa zero com um pedido de espera ou reconexão.
        private bool AguardandoExecucao(CostaCampaign.Node no) => IsReplica &&
            (replicaRun == null || nodeId != no?.id || ReplicaState?.Invoke()?.runId != replicaRun);
        internal string ExecucaoParaCinema => IsReplica ? replicaRun : soloRun;
        internal CostaCampaign.Stage EtapaParaCinema
        {
            get
            {
                var no = Current;
                return Active && no?.id == nodeId && no.stages is { } etapas &&
                    (uint)stageIndex < (uint)etapas.Length && !AguardandoExecucao(no)
                    ? etapas[stageIndex] : null;
            }
        }

        private CostaPerseguicaoCinema.Rota rotaEmExibicao;
        private (string No, string Execucao, int Etapa, int Veiculo) chavesDaRota;
        private Vector3 PortaoComMargem(CostaCampaign.Node no, int idx, int veiculo, Vector3 posicao, Vector3 normal, Vector3 alternativa)
        {
            var chave = (no.id, ExecucaoParaCinema, idx, veiculo);
            if (chavesDaRota != chave)
            {
                rotaEmExibicao = default;
                chavesDaRota = chave;
            }
            return rotaEmExibicao.Escolher((normal - posicao).sqrMagnitude,
                (alternativa - posicao).sqrMagnitude) ? alternativa : normal;
        }

        private bool agachadoNaCampanha, aPeNaCampanha;
        private int alertaNaCampanha;
        private static readonly Func<Vector3, Vector3, bool> VisaoDoPatamar =
            static (de, ate) => !Physics.Linecast(de, ate, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private CostaCampaignExecution.EstadoFurtivo EstadoDoPatamar(Vector3 ator, Vector3 marco,
            bool aPe, bool agachado, int alerta)
        {
            var condicao = CostaCampaignExecution.EntradaDiscreta(ator, marco, aPe, agachado, alerta,
                guards.Count > 0, false);
            if (condicao != CostaCampaignExecution.EstadoFurtivo.Pronto) return condicao;
            foreach (Guard guarda in guards)
                if (guarda.Health > 0 && (guarda.Character?.Root == null ||
                    CostaCampaignExecution.GuardaVePassagem(guarda.Character.Root.position, ator, VisaoDoPatamar)))
                    return CostaCampaignExecution.EstadoFurtivo.Avistado;
            return condicao;
        }

        private static string DicaDoPatamar(CostaCampaignExecution.EstadoFurtivo estado, string usar) => estado switch
        {
            CostaCampaignExecution.EstadoFurtivo.PrecisaAgachar => L("Crouch to take the quiet route", "Agache para usar a rota discreta"),
            CostaCampaignExecution.EstadoFurtivo.EmAlerta => L("Quiet route unavailable during an alert", "Rota discreta indisponível durante um alerta"),
            CostaCampaignExecution.EstadoFurtivo.SemCobertura => L("Wait for the scene to load", "Aguarde a cena carregar"),
            CostaCampaignExecution.EstadoFurtivo.Avistado => L("In sight · quiet route blocked", "À vista · rota discreta bloqueada"),
            CostaCampaignExecution.EstadoFurtivo.Pronto => L($"{usar} Continue unnoticed", $"{usar} Passe despercebido"),
            _ => ""
        };

        private Vector3 posicaoDaEscolha;
        internal Vector3? Objective
        {
            get
            {
                CostaCampaign.Node node = Current;
                if (node == null || node.ending != 0 || failed || AguardandoExecucao(node) ||
                    !CostaCampaign.ChoicePoint(node, out Vector3 anchor))
                    return null;
                if (trecho.Aguardando && node.id == nodeId)
                {
                    int id = CostaCampaignExecution.VeiculoDaEtapa(node, stageIndex);
                    if (node.id == CostaCampaignDefinition.OndaCurta && id >= 0 && CurrentVehicle?.Invoke() != id &&
                        Vehicles?.Invoke() is { } carros && id < carros.Length && carros[id]?.Root != null)
                        return carros[id].Root.position;
                    return trecho.Partida;
                }
                CostaCampaign.Stage[] stages = node.stages;
                int idx = Mathf.Clamp(stageIndex, 0, (stages?.Length ?? 1) - 1);
                if (!complete && stages != null && idx >= 0 && idx < stages.Length && stages[idx] != null)
                {
                    if (stages[idx].type == CostaCampaign.StageType.EscapePolice)
                        return CostaCampaignExecution.ConclusaoLimpaDaFuga(node, stages[idx]) && alertaNaCampanha == 0 &&
                            CostaCampaign.StagePoint(node, stages[idx], out var fechamento) ? fechamento : (Vector3?)null;
                    if (CostaCampaign.TryPoint(stages[idx].anchor, out Vector3 stagePoint))
                        anchor = stagePoint;
                    if (node.id == "cl2_10" && idx <= 1 && CostaTraffic.Current?.Incident is { } fluxo &&
                        fluxo.escolta.z > 0)
                        anchor = idx == 0 && !fluxo.interceptado && fluxo.escolta.z <= 330f
                            ? fluxo.escolta + Vector3.forward * 10f
                            : fluxo.escolta;
                    var etapa = stages[idx];
                    if (aPeNaCampanha && agachadoNaCampanha && alertaNaCampanha == 0 &&
                        CostaCampaignExecution.PatamarDiscreto(node, etapa, out var patamar))
                        return patamar;
                    if (etapa.anchor == "cais_calado") return CostaCampaignExecution.AreaDeBuscaDoDesfile;
                    if (CostaCampaignExecution.EtapaDeResgate(node.id, idx) && resgatado == 0 &&
                        CostaCampaignExecution.PontoDeResgate(1, out var lia) &&
                        CostaCampaignExecution.PontoDeResgate(2, out var rui))
                        return (posicaoDaEscolha - lia).sqrMagnitude < (posicaoDaEscolha - rui).sqrMagnitude ? lia : rui;
                    if (node.id == "cl2_07" && CostaCampaign.TryPoint(etapa.transfer, out var saida) &&
                        (posicaoDaEscolha - saida).sqrMagnitude < (posicaoDaEscolha - anchor).sqrMagnitude)
                        return saida;
                    if (Active && node.id == nodeId && ObjetivoEspecialMare() is Vector3 especial)
                        return especial;
                    if ((etapa.type == CostaCampaign.StageType.VehicleDelivery || etapa.type == CostaCampaign.StageType.DriveGate) &&
                        etapa.vehicleId >= 0 && Vehicles?.Invoke() is { } fleet && etapa.vehicleId < fleet.Length &&
                        fleet[etapa.vehicleId]?.Root != null)
                    {
                        Vector3 veiculo = fleet[etapa.vehicleId].Root.position;
                        if (CurrentVehicle?.Invoke() != etapa.vehicleId)
                        {
                            rotaEmExibicao = default;
                            return veiculo;
                        }
                        if (etapa.type == CostaCampaign.StageType.VehicleDelivery && CostaCampaignExecution.EmbarqueDaHistoria(node.id, idx, resgatado, out var partida))
                        {
                            var vista = IsReplica ? CorridaDaSala?.Invoke(etapa.vehicleId) : escoltaSolo?.Current;
                            if (vista?.historia != true || !vista.boarded) return partida;
                        }
                        if (etapa.type == CostaCampaign.StageType.DriveGate && DesvioLiberado(etapa) is Vector3 alternativo)
                            return PortaoComMargem(node, idx, etapa.vehicleId, veiculo, anchor, alternativo);
                        rotaEmExibicao = default;
                    }
                }
                if (!complete && stages != null && idx >= 0 && idx < stages.Length && stages[idx] != null && stages[idx].type == CostaCampaign.StageType.CombatEliminate)
                {
                    Vector3? closest = null;
                    float distance = float.PositiveInfinity;
                    foreach (Guard guard in guards)
                    {
                        if (guard.Health <= 0 || guard.Character == null)
                            continue;
                        float separation = (guard.Character.Root.position - anchor).sqrMagnitude;
                        if (separation < distance)
                        {
                            distance = separation;
                            closest = guard.Character.Root.position;
                        }
                    }
                    if (closest.HasValue)
                        return closest;
                }
                return anchor;
            }
        }

        internal string Status
        {
            get
            {
                CostaCampaign.Progress progressoAtual = progress?.Invoke();
                CostaCampaign.Node node = campaign?.Current(progressoAtual);
                if (AguardandoExecucao(node))
                    return L("Waiting for the host's campaign state", "Aguardando a campanha validada pelo anfitrião");
                if (failed)
                    return IsReplica ? L("Campaign interrupted · retry in the journal", "Campanha interrompida · retome no diário")
                        : motivoDaFalha ?? L("Retry from the last checkpoint", "Retome do último checkpoint");
                if (node == null)
                    return "";
                CostaCampaign.Stage[] stages = node.stages;
                if (node.ending != 0 || stages == null || stages.Length == 0)
                    return node.Title;
                if (trecho.Aguardando && node.id == nodeId && node.id == CostaCampaignDefinition.OndaCurta &&
                    CurrentVehicle?.Invoke() != CostaCampaignExecution.VeiculoDaEtapa(node, stageIndex))
                    return L("Get back in the marked car", "Volte para o carro marcado");
                if (trecho.Aguardando && node.id == nodeId)
                    return L("Drive through the last gate to restart the timer",
                        "Cruze o último portão de carro para reiniciar o prazo");
                if (Active && node.id == nodeId && AvisoEspecialMare() is string aviso)
                    return aviso;
                bool pt = CostaText.Portuguese;
                int clampedStage = Mathf.Clamp(stageIndex, 0, stages.Length - 1);
                CostaCampaign.Stage currentStage = stages[clampedStage];
                if (node.id == CostaCampaignDefinition.InicioLiberdade && !failed && node.id == nodeId &&
                    DicaDaCorrida(currentStage) is string dica) return dica;
            if (!complete && currentStage?.type == CostaCampaign.StageType.VehicleDelivery &&
                CostaCampaignExecution.EmbarqueDaHistoria(node.id, clampedStage, resgatado, out _) &&
                CurrentVehicle?.Invoke() == currentStage.vehicleId)
            {
                var viagem = IsReplica ? CorridaDaSala?.Invoke(currentStage.vehicleId) : escoltaSolo?.Current;
                if (viagem?.historia != true || !viagem.boarded)
                    return resgatado == 1 ? L("Stop for Lia and keep the door clear", "Pare pra Lia e deixe a porta livre") :
                        resgatado == 2 ? L("Stop for Rui and keep the door clear", "Pare pro Rui e deixe a porta livre") :
                        L("Stop by the passenger and wait for boarding", "Pare junto ao passageiro e aguarde o embarque");
                if (viagem.seconds >= 0f)
                {
                    int restante = Mathf.CeilToInt(viagem.seconds);
                    if (cachedEscortStatus == null || cachedEscortNode != node.id || cachedEscortStage != clampedStage ||
                        cachedEscortSeconds != restante || cachedEscortPortuguese != pt)
                    {
                        cachedEscortNode = node.id;
                        cachedEscortStage = clampedStage;
                        cachedEscortSeconds = restante;
                        cachedEscortPortuguese = pt;
                        string destino = node.id == CostaCampaignDefinition.InicioLiberdade
                            ? L("Take her to the square", "Leve a passageira à praça") : currentStage.Title;
                        cachedEscortStatus = $"{restante}s · {destino}";
                    }
                    return cachedEscortStatus;
                }
            }
            if (!complete && nodeId == node.id && CostaCampaignExecution.PatamarDiscreto(node, currentStage, out _))
            {
                bool primeiro = currentStage.transfer == "patamar_hotel_2";
                if (alertaNaCampanha > 0)
                    return L("Under alert · fight or regain the quiet route", "Em alerta · enfrente os guardas ou recupere a rota discreta");
                if (agachadoNaCampanha && aPeNaCampanha)
                    return primeiro ? L("Quiet route · 2F landing", "Rota discreta · patamar do 2º andar")
                        : L("Quiet route · 6F landing", "Rota discreta · patamar do 6º andar");
                return primeiro ? L("Lobby · fight or crouch for the quiet route",
                    "Saguão · enfrente os guardas ou agache para ver a rota discreta")
                    : L("5F corridor · fight or crouch for the quiet route",
                    "Corredor do 5º · enfrente os guardas ou agache para ver a rota discreta");
            }
            if (node.id == "cl2_10" && !complete && clampedStage == 0 &&
                CurrentVehicle?.Invoke() == currentStage.vehicleId && CostaTraffic.Current?.Incident is { } comboio)
                return comboio.interceptado ? L("Stop beside the escort", "Pare ao lado da escolta") :
                    comboio.escolta.z > 330f ? L("The van is empty. Follow its escort", "A van está vazia. Siga a escolta") :
                    L("Follow the van across the bridge", "Siga a van pela ponte");
            if (node.id == "cl2_10" && !complete && clampedStage == 1 && CurrentVehicle?.Invoke() >= 0)
                return L("Get out beside the escort and collect the manifest",
                    "Desça junto à escolta e recolha o manifesto");
            if (!complete && CostaCampaignExecution.EtapaDeResgate(node.id, clampedStage))
                return resgatado == 0 ? L("One seat left. Approach Lia or Rui", "Uma vaga no carro. Vá até Lia ou Rui") :
                    resgatado == 1 ? L("Get Lia to the square", "Leve Lia até a praça") : L("Get Rui to the square", "Leve Rui até a praça");
            if (!complete && currentStage?.escoltarTestemunha == true && testemunha?.Root != null)
            {
                float dist2 = (posicaoDaEscolha - testemunha.Root.position).sqrMagnitude;
                int faixa = dist2 > 30f * 30f ? 2 : dist2 > 12f * 12f ? 1 : 0;
                int restante = currentStage.timeLimit > 0f ? Mathf.CeilToInt(Mathf.Max(0f, currentStage.timeLimit - elapsed)) : -1;
                if (cachedEscortStatus == null || cachedEscortNode != node.id || cachedEscortStage != clampedStage ||
                    cachedEscortSeconds != restante || cachedEscortFaixa != faixa || cachedEscortPortuguese != pt)
                {
                    cachedEscortNode = node.id;
                    cachedEscortStage = clampedStage;
                    cachedEscortSeconds = restante;
                    cachedEscortFaixa = faixa;
                    cachedEscortPortuguese = pt;
                    string texto = faixa == 2
                        ? L("Go back for the witness — she stopped far behind", "Volte buscar a testemunha — ela parou longe")
                        : faixa == 1
                            ? L("Slow down · the witness fell behind", "Reduza o passo · a testemunha ficou para trás")
                            : L("Escort the witness to the hospital exit", "Acompanhe a testemunha até a saída do hospital");
                    cachedEscortStatus = restante >= 0 ? $"{restante}s · {texto}" : texto;
                }
                return cachedEscortStatus;
            }
            if (!complete && CostaCampaignExecution.ConclusaoLimpaDaFuga(node, currentStage) && alertaNaCampanha > 0)
                return node.id switch
                {
                    "cl2_04" => L("Lose the patrol before confirming the toll receipt in Calado",
                        "Despiste a patrulha antes de confirmar o recibo em Calado"),
                    "cl2_08" => L("Lose the patrol before confirming the vault drop in Vértice",
                        "Despiste a patrulha antes de confirmar o cofre em Vértice"),
                    _ => L("Lose the active patrol before entering the press office",
                        "Despiste a patrulha antes de chegar à redação")
                };
            int segundos = !complete && currentStage?.timeLimit > 0f
                ? Mathf.CeilToInt(Mathf.Max(0f, currentStage.timeLimit - elapsed)) : -1;
            // Temporizadores da escolta e do objetivo não compartilham o
            // mesmo texto. A placa confirmada e decisões persistidas também
            // fazem parte da chave: etapa/número de segundos não bastam.
            int mare = node.id == "mare_15" && clampedStage == 1
                ? placaConfirmada ? 2 : tempoLocalMare > 0f ? 1 : 0 : 0;
            int flags = progressoAtual?.flags ?? 0;
            string[] decisoes = progressoAtual?.decisions;
            if (cachedStatus != null && segundos == segundosExibidos && cachedStatusNode == node.id
                    && cachedStatusStage == clampedStage && cachedStatusComplete == complete
                    && cachedStatusPortuguese == pt && cachedStatusMare == mare &&
                    cachedStatusFlags == flags && ReferenceEquals(cachedStatusDecisions, decisoes)
                    && (currentStage?.type != CostaCampaign.StageType.CombatEliminate || cachedStatusKills == kills))
                    return cachedStatus;
            string result;
            if (complete)
                result = node.id == CostaCampaignDefinition.MareBaixa
                    ? L("Choose who gets the manifest at the quay", "Escolha o destino do manifesto no cais")
                    : L("Mission complete · return to the marker", "Missão concluída · volte ao marcador");
            else if (currentStage == null)
                result = node.Title;
            else
            {
                if (currentStage.type == CostaCampaign.StageType.CombatEliminate)
                {
                    int totalGuardas = CostaCampaignConsequences.GuardCount(node, currentStage, progressoAtual);
                    result = $"{currentStage.Title} · {Mathf.Min(Mathf.Max(0, kills), totalGuardas)}/{totalGuardas}";
                }
                else result = currentStage.type == CostaCampaign.StageType.DriveGate && currentStage.alternateFlag != 0 &&
                    (flags & currentStage.alternateFlag) != 0
                        ? L("Intercept them · driver's bridge shortcut available", "Intercepte · atalho do piloto pela ponte disponível")
                        : currentStage.Title;
                if (mare == 2)
                    result = L("Car identified · cross the waterfront gate", "Carro identificado · cruze o portão da orla");
                else if (mare == 1)
                    result = L("Reading the plate · keep following", "Lendo a placa · continue seguindo");
            }
                if (segundos >= 0)
                    result = $"{segundos}s · {result}";
                segundosExibidos = segundos;
                cachedStatus = result;
                cachedStatusNode = node.id;
                cachedStatusDecisions = decisoes;
                cachedStatusFlags = flags;
                cachedStatusMare = mare;
                cachedStatusStage = clampedStage;
                cachedStatusKills = kills;
                cachedStatusComplete = complete;
                cachedStatusPortuguese = pt;
                return result;
            }
        }

        private string DicaDaCorrida(CostaCampaign.Stage etapa)
        {
            if (complete)
                return L("Hand the pass to Rui in the alley", "Entregue o crachá a Rui no beco");
            if (etapa?.type is not (CostaCampaign.StageType.VehicleDelivery or CostaCampaign.StageType.DriveGate))
                return null;
            if (CurrentVehicle?.Invoke() != etapa.vehicleId)
                return L("Get in the marked cab", "Entre no táxi marcado");
            if (etapa.type == CostaCampaign.StageType.DriveGate)
                return etapa.Title;
            if (ServicoAtivo?.Invoke() == true)
                return L("Finish the current job before picking up the fare",
                    "Termine o serviço atual antes de buscar a passageira");
            var viagem = IsReplica ? CorridaDaSala?.Invoke(etapa.vehicleId) : escoltaSolo?.Current;
            if (viagem?.historia != true)
                return L("Drive to the pickup marker", "Dirija até o ponto de embarque");
            if (viagem.transicao > 0f)
                return viagem.boarded ? L("Hold still while she gets out", "Aguarde a passageira sair")
                    : L("Hold still while she gets in", "Aguarde a passageira entrar");
            if (!viagem.boarded)
                return viagem.andando ? L("She's coming. Hold still", "Ela está chegando. Fique parado")
                    : L("Stop by the passenger with a free door", "Pare junto à passageira com uma porta livre");
            if (CostaJobs.Near(posicaoDaEscolha, viagem.target, 4.5f))
                return L("Stop at the square and leave a door clear", "Pare na praça e deixe uma porta livre");
            return null; // em trânsito, exibir o prazo real da escolta
        }

        internal bool ContatoAtivoPerto(Vector3 jogador)
        {
            CostaCampaign.Node no = Current;
            CostaCampaign.Stage[] etapas = no?.stages;
            if (!Active || no?.id != nodeId || etapas == null || stageIndex < 0 || stageIndex >= etapas.Length)
                return false;
            CostaCampaign.Stage etapa = etapas[stageIndex];
            if (CostaCampaignExecution.PatamarDiscreto(no, etapa, out var patamar))
                return CostaCampaignExecution.EntradaDiscreta(jogador, patamar, true, true, 0, true, false)
                    == CostaCampaignExecution.EstadoFurtivo.Pronto;
            if (CostaCampaignExecution.EtapaDeResgate(no.id, stageIndex) && resgatado == 0)
                return CostaCampaignExecution.PessoaAoAlcance(jogador) != 0;
            if (etapa?.type == CostaCampaign.StageType.LootCollect && no.id.StartsWith("cl2_", StringComparison.Ordinal))
                return !string.IsNullOrEmpty(Prompt(jogador, ""));
            // UsarUltimoFrete tem ações e raio próprios. Não ocultar seu texto com o
            // prompt vazio da etapa que apenas observa a conclusão da entrega.
            return etapa != null && !(etapa.type == CostaCampaign.StageType.CampaignActivity &&
                etapa.transfer == CostaMareDeVirada.Frete) && (etapa.type is CostaCampaign.StageType.WorldContact or
                CostaCampaign.StageType.CampaignActivity or CostaCampaign.StageType.Photograph ||
                CostaMareDeVirada.Pertence(no.id) && etapa.type == CostaCampaign.StageType.LootCollect) &&
                CostaCampaignExecution.Habilitada(no, etapa, progress?.Invoke()) &&
                CostaCampaign.TryPoint(etapa.anchor, out Vector3 marco) &&
                CostaJobs.Near(jogador, PontoDeUsoMare(marco), 4.5f) &&
                (!CostaMareDeVirada.Pertence(no.id) || Mathf.Abs(jogador.y - marco.y) <= 1.5f);
        }

        internal string Prompt(Vector3 player, string use)
        {
            CostaCampaign.Node node = Current;
            if (node == null || node.ending != 0 || failed || complete || AguardandoExecucao(node) ||
                !CostaCampaign.TryPoint(node.anchor, out Vector3 anchor))
                return "";
            CostaCampaign.Stage[] stages = node.stages;
            int idx = Mathf.Clamp(stageIndex, 0, (stages?.Length ?? 1) - 1);
            if (stages == null || idx < 0 || idx >= stages.Length)
                return "";
            CostaCampaign.Stage stage = stages[idx];
            if (CostaCampaignExecution.EtapaDeResgate(node.id, idx) && resgatado == 0)
                return aPeNaCampanha ? CostaCampaignExecution.PessoaAoAlcance(player) switch
                {
                    1 => L($"{use} Take Lia", $"{use} Levar Lia"),
                    2 => L($"{use} Take Rui", $"{use} Levar Rui"),
                    _ => ""
                } : "";
            if (stage != null && CostaCampaign.TryPoint(stage.anchor, out Vector3 authored))
                anchor = authored;
            if (CostaCampaignExecution.PatamarDiscreto(node, stage, out var patamar))
                return DicaDoPatamar(EstadoDoPatamar(player, patamar, aPeNaCampanha, agachadoNaCampanha, alertaNaCampanha), use);
            if (node.id == "cl2_11" && stage?.anchor == "lista_hotel")
            {
                var estado = CostaCampaignExecution.EntradaDiscreta(player, anchor, aPeNaCampanha, agachadoNaCampanha,
                    alertaNaCampanha, true, false, 2.2f);
                return estado == CostaCampaignExecution.EstadoFurtivo.Pronto
                    ? L($"{use} Copy the guest list", $"{use} Copiar a lista de hóspedes") : DicaDoPatamar(estado, use);
            }
            if (node.id == nodeId)
                anchor = PontoDeUsoMare(anchor);
            if (node.id == "cl2_10" && idx <= 1 && CostaTraffic.Current?.Incident is { } fluxo)
            {
                if (!fluxo.interceptado) return "";
                anchor = fluxo.escolta;
            }
            if (node.id == "cl2_07" && CostaCampaign.TryPoint(stage?.transfer, out var saida) &&
                CostaJobs.Near(player, saida, 4.5f)) anchor = saida;
            bool mensageiro = stage?.anchor == "cais_calado";
            if (mensageiro) anchor = CostaCampaignExecution.Mensageiro(elapsed);
            if (stage == null || !CostaJobs.Near(player, anchor, mensageiro ? 2.6f : 4.5f) ||
                (CostaMareDeVirada.Pertence(node.id) || node.id.StartsWith("cl2_", StringComparison.Ordinal)) &&
                Mathf.Abs(player.y - anchor.y) > 1.5f)
                return "";
            if (stage.terminal && !CostaCampaignExecution.TerminalAoAlcance(node, idx, player, abrindo: true))
                return "";
            if (CostaCampaignExecution.PericiaDaPraia(node, stage))
                return PromptDaCaixa(player, anchor, use);
            return stage.type switch
            {
                CostaCampaign.StageType.WorldContact when CostaCampaignExecution.RadioDoGrandeGolpe(node.id, idx)
                    => L($"{use} Tune the radio", $"{use} Sintonizar o rádio"),
                CostaCampaign.StageType.WorldContact => L($"{use} Talk to {ContatoDaEtapa(stage)}", $"{use} Falar com {ContatoDaEtapa(stage)}"),
                CostaCampaign.StageType.CombatEliminate when node.id == CostaCampaignDefinition.MareBaixa && !IsReplica &&
                    kills == 0 && guards.Count > 0 => L($"{use} Slip past from cover, out of sight",
                        $"{use} Passe sem ser visto enquanto estiver em cobertura"),
                CostaCampaign.StageType.PortSwitch => stage.targetCount == 2
                    ? L($"{use} Control Rafa", $"{use} Controlar Rafa")
                    : CostaCampaignDefinition.FrenteDaCooperativa(node.id) ? L($"{use} Control Lia", $"{use} Controlar Lia")
                        : L($"{use} Control Rui", $"{use} Controlar Rui"),
                CostaCampaign.StageType.CampaignActivity when stage.transfer != CostaMareDeVirada.Frete =>
                    L($"{use} Start the challenge", $"{use} Iniciar desafio"),
                CostaCampaign.StageType.Photograph => L($"{use} Photograph evidence", $"{use} Fotografar evidência"),
                CostaCampaign.StageType.DriveGate => stage.vehicleId == CostaVehicle.VentoIndex
                    ? L("Cross in the Vento Corsa", "Cruze no Vento Corsa") : L("Cross by car", "Cruze de carro"),
                CostaCampaign.StageType.LootCollect when mensageiro =>
                    L($"{use} Talk to the courier", $"{use} Falar com o mensageiro"),
                CostaCampaign.StageType.LootCollect when CostaMareDeVirada.Pertence(node.id) ||
                    node.id.StartsWith("cl2_", StringComparison.Ordinal) => $"{use} · {stage.Title}",
                CostaCampaign.StageType.LootCollect => L($"{use} Collect", $"{use} Recolher"),
                CostaCampaign.StageType.KeyChoice => L($"{use} Decide", $"{use} Decidir"),
                CostaCampaign.StageType.VehicleDelivery => L($"Park marked vehicle #{stage.vehicleId} here (stopped)", $"Estacione o veículo marcado #{stage.vehicleId} aqui (parado)"),
                _ => ""
            };
        }

        internal bool Step(Vector3 player, bool driving, float speed, bool use, bool invulnerable, int wanted,
            float delta, bool inCover = false, Vector3 peek = default, int? vidaSolo = null, bool agachado = false)
        {
            posicaoDaEscolha = player;
            agachadoNaCampanha = agachado;
            aPeNaCampanha = !driving;
            alertaNaCampanha = wanted;
            protegidoNaCobertura = inCover;
            alturaEspiada = peek;
            DamageTaken = 0;
            DamageSource = null;
            if (wasReplica != IsReplica)
            {
                trecho = default;
                ClearScene(); nodeId = null; replicaRun = null; complete = failed = false;
                wasReplica = IsReplica;
            }
            if (IsReplica)
            {
                ApplyReplica();
                if (nodeId == CostaCampaignDefinition.InicioLiberdade && !failed)
                    ApresentarFimDaCorrida(player);
                if (Active && ReplicaState?.Invoke() is { } state && Current?.stages is { } etapas &&
                    (uint)state.stage < (uint)etapas.Length)
                {
                    var etapa = etapas[state.stage];
                    if (CostaCampaignExecution.EtapaDeResgate(state.node, state.stage))
                    {
                        if (CorridaDaSala?.Invoke(etapa.vehicleId)?.historia == true)
                            RetirarEscolhaDoResgate();
                        else ApresentarEscolhaDoResgate(player);
                        if (use && !driving && resgatado == 0 &&
                            CostaCampaignExecution.PessoaAoAlcance(player) != 0)
                        {
                            RequestUse?.Invoke(state);
                            return true;
                        }
                    }
                    if (etapa.type == CostaCampaign.StageType.DriveGate && etapa.vehicleId >= 0 &&
                        CurrentVehicle?.Invoke() == etapa.vehicleId && DesvioLiberado(etapa) is Vector3 desvio &&
                        CostaCampaign.TryPoint(etapa.anchor, out var principal))
                        MostrarSegundoPortao(principal, desvio);
                    else if (CostaCampaignExecution.PatamarDiscreto(Current, etapa, out var patamar) &&
                        CostaCampaign.TryPoint(etapa.anchor, out var combate))
                        MostrarSegundoPortao(combate, patamar);
                    else segundoPortaoMare?.Set(null);
                    if (etapa.anchor == "cais_calado") ApresentarMensageiro(player);
                    if (state.node == "cl2_14" && state.stage >= 5) ApresentarAliadosNoMirante(player);
                    else if (state.node == "cl2_15" && state.stage == 2) ApresentarApoioNoPier(player);
                    if (nodeId == Current?.id) AtualizarFalasEmTransito(Current, etapa, player, delta);
                    if (state.node == CostaCampaignDefinition.MareDeTinta &&
                        CostaCampaign.StagePoint(Current, etapa, out var pista))
                        MostrarPistas(etapa, pista, player);
                    if (!string.IsNullOrEmpty(etapa.protegido) && etapa.type != CostaCampaign.StageType.KeyChoice &&
                        CostaCampaign.StagePoint(Current, etapa, out var local) && state.aliadoEmCena != Vector3.zero)
                        ApresentarContato(etapa, local, player);
                    if (use && !driving && CostaCampaignExecution.PatamarDiscreto(Current, etapa, out var rotaFurtiva) &&
                        CostaCampaignExecution.EntradaDiscreta(player, rotaFurtiva, true, true, 0, true, false) ==
                            CostaCampaignExecution.EstadoFurtivo.Pronto)
                    {
                        var condicao = EstadoDoPatamar(player, rotaFurtiva, true, agachado, wanted);
                        if (condicao == CostaCampaignExecution.EstadoFurtivo.Pronto)
                            RequestUse?.Invoke(state);
                        else notice?.Invoke(DicaDoPatamar(condicao, ""));
                        return true;
                    }
                    if (use && !driving && !etapa.terminal && etapa.type is CostaCampaign.StageType.LootCollect or CostaCampaign.StageType.WorldContact &&
                        !string.IsNullOrEmpty(Prompt(player, "")))
                    {
                        if (Current.id == "cl2_11" && etapa.anchor == "lista_hotel" &&
                            CostaCampaign.TryPoint(etapa.anchor, out var lista) &&
                            !CostaCampaignExecution.PodeCopiarLista(player, lista, true, agachado, wanted))
                            notice?.Invoke(Prompt(player, ""));
                        else RequestUse?.Invoke(state);
                        return true;
                    }
                }
                return false;
            }
            CostaCampaign.Progress prog = progress?.Invoke();
            CostaCampaign.Node node = campaign?.Current(prog);
            if (node == null)
            {
                ClearScene();
                return false;
            }

            int decisions = prog?.decisions?.Length ?? 0;
            if (node.id != nodeId)
            {
                nodeId = node.id;
                decisionCount = decisions;
                stageIndex = 0;
                falasDaEtapa = 0;
                tempoEmbarcadoHistoria = 0f;
                PassagemSilenciosa = false;
                soloRun = Guid.NewGuid().ToString("N");
                ultimaApresentacaoDeCombate = -1;
                bool restoredReady = false;
                CostaCampaignExecution.State savedExecution = null;
                if (retomadaOperacao != null && retomadaOperacao.node == node.id)
                {
                    var adaptada = CostaCampaignExecution.RetomadaSolo(node, retomadaOperacao.execution);
                    if (adaptada != null)
                    {
                        savedExecution = adaptada;
                        stageIndex = savedExecution.stage;
                        // A fotografia da etapa persiste, mas o ingresso de palco em memória
                        // não pode passar para outra execução do mesmo checkpoint.
                        if (!CostaMareDeVirada.Pertence(node.id))
                            soloRun = savedExecution.runId;
                        restoredReady = savedExecution.outcome == CostaCampaignExecution.Outcome.Ready;
                    }
                    else
                    {
                        // Migração do checkpoint solo antigo. Não é usado como prova online.
                        restoredReady = retomadaOperacao.execution == null && retomadaOperacao.atObjective &&
                            !retomadaOperacao.operacaoSalva && !node.id.StartsWith("cl2_", StringComparison.Ordinal);
                        int etapaMigrada = retomadaOperacao.operacaoSalva ? retomadaOperacao.etapaOperacao :
                            node.id == CostaCampaignDefinition.MareBaixa && retomadaOperacao.chegadaMareBaixa ? 1 : 0;
                        stageIndex = restoredReady ? node.stages?.Length ?? 0 :
                            Mathf.Clamp(etapaMigrada, 0, Math.Max(0, (node.stages?.Length ?? 0) - 1));
                    }
                }
                MarcarEntrada(player);
                int carroSalvo = savedExecution != null ? retomadaOperacao.vehicle : -1;
                trecho = CostaTrechoDaMare.Em(node, stageIndex, prog?.flags ?? 0, retomadaOperacao?.position ?? player);
                retomadaOperacao = null;
                kills = 0;
                EntradaDoCombate = null;
                elapsed = savedExecution?.elapsed ?? 0f;
                resgatado = savedExecution?.resgatado ?? 0;
                complete = restoredReady || node.ending != 0 || node.stages == null || node.stages.Length == 0;
                failed = savedExecution?.outcome is CostaCampaignExecution.Outcome.Failed or CostaCampaignExecution.Outcome.Abandoned;
                // O procurado não é persistido: reabrir uma perseguição não equivale a concluí-la.
                escapeStarted = false;
                sawWanted = false;
                health = 100;
                ClearScene();
                if (!failed && !complete && savedExecution?.temTestemunha == true)
                    ApresentarTestemunha(savedExecution.testemunha);
                if (!failed && node.id == "mare_08" && stageIndex == 2)
                    veiculoResgate = carroSalvo;
                if (!failed && !complete && savedExecution?.guards.Length > 0)
                {
                    SpawnGuards(default, savedExecution.guards.Length, false, player, savedExecution.guards);
                    if (guards.Count > 0) ultimaApresentacaoDeCombate = stageIndex;
                }
                if (node.act != observedAct && CostaCampaign.TryPoint(node.anchor, out Vector3 focus)
                    && (player - focus).sqrMagnitude < 80f * 80f)
                    Showcase?.Invoke(focus);
                observedAct = node.act;
            }
            else if (decisions != decisionCount)
            {
                // Objetivo opcional no mesmo nó não obriga a repetir o combate.
                decisionCount = decisions;
                if (!complete) { nodeId = null; return false; }
            }

            if (nodeId == CostaCampaignDefinition.InicioLiberdade && !failed)
                ApresentarFimDaCorrida(player);
            if (failed || complete || node.ending != 0)
                return false;
            CostaCampaign.Stage[] stages = node.stages;
            if (stages == null || stages.Length == 0)
            {
                complete = true;
                ClearScene();
                return false;
            }
            stageIndex = Mathf.Clamp(stageIndex, 0, stages.Length);
            if (stageIndex >= stages.Length)
            {
                complete = true;
                ClearScene();
                return false;
            }
            if (!CostaCampaign.TryPoint(node.anchor, out Vector3 anchor))
            {
                Fail(L("Invalid mission marker", "Marco de missão inválido"));
                return false;
            }

            CostaCampaign.Stage stage = stages[stageIndex];
            if (stage == null || !CostaCampaignExecution.Habilitada(node, stage, prog))
            {
                CompleteStage();
                return false;
            }
            if (trecho.Aguardando && node.id == CostaCampaignDefinition.OndaCurta)
            {
                var frotaDaEtapa = Vehicles?.Invoke();
                int id = stage.vehicleId;
                if (frotaDaEtapa == null || (uint)id >= (uint)frotaDaEtapa.Length || frotaDaEtapa[id] == null || frotaDaEtapa[id].Wrecked)
                {
                    Fail(L("The marked car is out of service. Retry to recover it.",
                        "O carro marcado saiu de serviço. Reinicie a etapa para recuperá-lo."));
                    return false;
                }
                if (CurrentVehicle?.Invoke() != id) return false;
            }
            if (trecho.AguardarLargada(player, driving)) return false;
            if (node.id == "cl2_03" && stage.timeLimit > 0f && elapsed == 0f &&
                CostaCampaign.StagePoint(node, stage, out var galpao) && !CostaJobs.Near(player, galpao, 68f))
                return false;
            if (float.IsFinite(delta) && delta > 0f)
                elapsed += delta;
            if (stage.timeLimit > 0f && elapsed > stage.timeLimit)
            {
                Fail(trecho.Partida.HasValue
                    ? L("Time's up. Retry from the last gate.", "Tempo esgotado. Repita a partir do último portão.")
                    : null);
                return false;
            }
            if (CostaCampaign.TryPoint(stage.anchor, out Vector3 authored))
                anchor = authored;
            if (node.id == CostaCampaignDefinition.MareDeTinta)
                MostrarPistas(stage, anchor, player);
            bool mare = CostaMareDeVirada.Pertence(node.id);
            if (mare) anchor = PontoDeUsoMare(anchor);
            bool near = CostaJobs.Near(player, anchor, 4.5f) && (!mare || Mathf.Abs(player.y - anchor.y) <= 1.5f);
            if (node.id == "cl2_10" && stageIndex <= 1)
            {
                var trafego = CostaTraffic.Current;
                if (stageIndex == 1 || driving && CurrentVehicle?.Invoke() == stage.vehicleId)
                    trafego?.AcompanharComboio(stageIndex == 1);
                var comboio = trafego?.Incident;
                near = comboio?.interceptado == true;
                if (near)
                {
                    // O host já usa o ponto real da escolta. A altura para
                    // validar a coleta solo precisa usar o mesmo alvo do GPS.
                    anchor = comboio.escolta;
                    near = CostaJobs.Near(player, anchor, stageIndex == 0 ? 9f : 4.5f);
                }
            }
            if (stage.anchor == "cais_calado")
            {
                anchor = ApresentarMensageiro(player);
                near = CostaJobs.Near(player, anchor, 2.6f);
            }
            if (node.id == "cl2_07" && CostaCampaign.TryPoint(stage.transfer, out var saida))
                near |= CostaJobs.Near(player, saida, 4.5f);
            bool liberdade = node.id.StartsWith("cl2_", StringComparison.Ordinal);
            if (liberdade) near &= Mathf.Abs(player.y - anchor.y) <= 1.5f;
            if (stage.anchor == "fundos_hotel") near &= player.z > CostaCity.Hotel.z + 14.1f;
            if (node.id == "cl2_11" && stage.anchor == "lista_hotel")
            {
                var acao = CostaCampaignExecution.EntradaDiscreta(player, anchor, !driving, agachado, wanted, true, false, 2.2f);
                near = acao == CostaCampaignExecution.EstadoFurtivo.Pronto;
                if (use && !near && acao != CostaCampaignExecution.EstadoFurtivo.Longe)
                {
                    notice?.Invoke(DicaDoPatamar(acao, ""));
                    return true;
                }
            }
            if (mare && ResolverEtapaMare(stage, player, anchor, near, driving, speed, use, wanted, delta) is bool usou)
                return usou;
            if (stage.escoltarTestemunha && CostaCampaign.TryPoint("enfermaria_hospital", out Vector3 enfermaria))
            {
                Vector3 antes = testemunha?.Root.position ?? enfermaria;
                Vector3 destino = CostaCampaignExecution.PassoDaTestemunha(antes, player, delta,
                    moverTestemunha ??= (caminhoDaTestemunha ??= new CostaCaminhoDaTestemunha()).Mover);
                ApresentarTestemunha(destino);
                if (!driving && near && (destino - anchor).sqrMagnitude <= 4f * 4f) CompleteStage();
                return false;
            }
            if ((stage.type == CostaCampaign.StageType.WorldContact || !string.IsNullOrEmpty(stage.protegido)) && stage.type != CostaCampaign.StageType.KeyChoice &&
                (player - anchor).sqrMagnitude <= 68f * 68f)
                ApresentarContato(stage, anchor, player);
            if (node.id == "cl2_14" && stageIndex >= 5) ApresentarAliadosNoMirante(player);
            else if (node.id == "cl2_15" && stageIndex == 2) ApresentarApoioNoPier(player);
            AtualizarFalasEmTransito(node, stage, player, delta);
            switch (stage.type)
            {
                case CostaCampaign.StageType.ReachLocation:
                    if (near && (!liberdade || !driving))
                    {
                        CompleteStage();
                        if (node.id == CostaCampaignDefinition.MareBaixa && stageIndex == 1)
                            ChegouNaMareBaixa?.Invoke();
                    }
                    break;
                case CostaCampaign.StageType.CombatEliminate:
                    int targetCount = CostaCampaignConsequences.GuardCount(node, stage, prog);
                    bool decisive = node.act is >= 2 and <= 4 && IsLastCombat(stages, stageIndex);
                    float distanciaDaArea = (player - anchor).sqrMagnitude;
                    tempoLongeDoCombate = guards.Count > 0 && kills < guards.Count && distanciaDaArea > 85f * 85f
                        ? tempoLongeDoCombate + delta : 0f;
                    if (tempoLongeDoCombate >= 5f)
                    {
                        Fail(L("You left the fight.", "Você abandonou a área de combate."));
                        break;
                    }
                    if (!vidaSolo.HasValue && guards.Count == 0 && tentativasDeAparicao >= LimiteDeTentativasDeAparicao &&
                        distanciaDaArea >= 72f * 72f)
                    {
                        tentativasDeAparicao = 0;
                        proximaTentativaDeAparicao = elapsed;
                    }
                    if (guards.Count == 0 && distanciaDaArea < 68f * 68f && elapsed >= proximaTentativaDeAparicao &&
                        tentativasDeAparicao < LimiteDeTentativasDeAparicao)
                    {
                        if (SpawnGuards(anchor, targetCount, decisive, player))
                        {
                            EntradaDoCombate = player;
                            if (decisive && ultimaApresentacaoDeCombate != stageIndex)
                            {
                                ultimaApresentacaoDeCombate = stageIndex;
                                Showcase?.Invoke(guards[0].Character.Root.position);
                            }
                        }
                        else
                        {
                            proximaTentativaDeAparicao = elapsed + .35f;
                            if (++tentativasDeAparicao >= LimiteDeTentativasDeAparicao)
                            {
                                if (vidaSolo.HasValue)
                                    Fail(L("No safe space for the targets. Retry the stage.",
                                        "Sem espaço seguro para os alvos. Reinicie a etapa."));
                                else
                                    notice?.Invoke(L("The area is blocked. Move away and return to retry.",
                                        "A área está bloqueada. Afaste-se e volte para tentar de novo."));
                            }
                        }
                    }
                    if (CostaCampaignExecution.PatamarDiscreto(node, stage, out var saidaFurtiva))
                    {
                        MostrarSegundoPortao(anchor, saidaFurtiva);
                        if (use && CostaCampaignExecution.EntradaDiscreta(player, saidaFurtiva, true, true, 0, true, false) ==
                            CostaCampaignExecution.EstadoFurtivo.Pronto)
                        {
                            var condicao = EstadoDoPatamar(player, saidaFurtiva, !driving, agachado, wanted);
                            if (!failed && condicao == CostaCampaignExecution.EstadoFurtivo.Pronto)
                            {
                                CompleteStage();
                                notice?.Invoke(L("Quiet route cleared", "Rota discreta concluída"));
                            }
                            else if (!failed) notice?.Invoke(DicaDoPatamar(condicao, ""));
                            return true;
                        }
                    }
                    TickGuards(player, invulnerable, delta, vidaSolo);
                    if (!failed && vidaSolo.HasValue && node.id == CostaCampaignDefinition.MareBaixa &&
                        near && inCover && use && wanted == 0 && kills == 0 && guards.Count > 0 &&
                        Time.time >= lembrarAlvoAte && CoberturaOcultaDosCapangas(player))
                    {
                        PassagemSilenciosa = true;
                        CompleteStage();
                        notice?.Invoke(L("Quiet approach · collect the manifest before the patrol returns",
                            "Acesso furtivo · pegue o manifesto antes de atrair atenção"));
                        return true;
                    }
                    if (!failed && kills >= guards.Count && guards.Count > 0)
                        CompleteStage();
                    break;
                case CostaCampaign.StageType.VehicleDelivery:
                    if (CostaCampaignExecution.EtapaDeResgate(node.id, stageIndex) && resgatado == 0)
                    {
                        ApresentarEscolhaDoResgate(player);
                        int pessoa = use && !driving ? CostaCampaignExecution.PessoaAoAlcance(player) : 0;
                        if (pessoa == 0) break;
                        resgatado = pessoa;
                        elapsed = 0f;
                        ApresentarEscolhaDoResgate(player);
                        notice?.Invoke(pessoa == 1 ? L("Lia is coming with you", "Lia vai com você") :
                            L("Rui is coming with you", "Rui vai com você"));
                        return true;
                    }
                    var fleet = Vehicles?.Invoke();
                    bool exists = stage.vehicleId >= 0 && fleet != null && stage.vehicleId < fleet.Length && fleet[stage.vehicleId] != null;
                    if (!exists || fleet[stage.vehicleId].Wrecked)
                    {
                        Fail(L("The marked vehicle is unavailable. Restart the stage.", "O veículo marcado está indisponível. Reinicie a etapa."));
                        break;
                    }
                    if (!escapeStarted && stage.wantedStars > 0 && driving && CurrentVehicle?.Invoke() == stage.vehicleId)
                    {
                        escapeStarted = true;
                        escalate?.Invoke(CostaCampaignConsequences.Wanted(node, stage, prog));
                    }
                    if (CostaCampaignExecution.EmbarqueDaHistoria(node.id, stageIndex, resgatado, out var partida))
                    {
                        if (!driving || CurrentVehicle?.Invoke() != stage.vehicleId || ServicoAtivo?.Invoke() == true)
                        {
                            escoltaSolo?.Cancel();
                            if (CostaCampaignExecution.EtapaDeResgate(node.id, stageIndex))
                                ApresentarEscolhaDoResgate(player);
                            break;
                        }
                        if (CostaCampaignExecution.EtapaDeResgate(node.id, stageIndex))
                            RetirarEscolhaDoResgate();
                        escoltaSolo ??= new CostaSideJobs(art, root, replica: true) { Efeitos = effects };
                        if (escoltaSolo.Escoltar(partida, anchor, fleet[stage.vehicleId], player, speed, delta, resgatado))
                            CompleteStage();
                        else if (escoltaSolo.TempoEsgotado)
                            Fail(L("Ride timed out. Pick up the passenger again.", "O tempo da corrida acabou. Busque o passageiro novamente."));
                        else
                        {
                            escoltaSolo.Present();
                            var passageiro = escoltaSolo.PassageiroDaHistoria;
                            if (passageiro != null &&
                                (caixaDoPassageiro == null || caixaDoPassageiro.transform != passageiro.Root))
                            {
                                if (caixaDoPassageiro != null)
                                {
                                    caixaDoPassageiro.enabled = false;
                                    UnityEngine.Object.Destroy(caixaDoPassageiro);
                                }
                                caixaDoPassageiro = CaixaProtegida(passageiro);
                            }
                            if (caixaDoPassageiro != null) caixaDoPassageiro.enabled = passageiro != null;
                        }
                        break;
                    }
                    if (driving && CurrentVehicle?.Invoke() == stage.vehicleId && speed <= .8f && near)
                        CompleteStage();
                    break;
                case CostaCampaign.StageType.LootCollect:
                    if (!stage.terminal && near && use && (!driving || !mare && !node.id.StartsWith("cl2_", StringComparison.Ordinal)))
                    {
                        if (CostaCampaignExecution.PericiaDaPraia(node, stage))
                        {
                            int faixas = CostaCampaignExecution.FaixasAoAlcance(player, anchor);
                            if (faixas == 0) return false;
                            if (faixas == 2)
                            {
                                Fail(L("You broke the original seal. Try the other crate.",
                                    "Você rompeu o lacre original. Tente a outra caixa."));
                                return true;
                            }
                        }
                        CompleteStage();
                        return true;
                    }
                    break;
                case CostaCampaign.StageType.EscapePolice:
                    if (CostaCampaignExecution.ConclusaoLimpaDaFuga(node, stage))
                    {
                        if (CostaCampaignExecution.ChegouLimpoAoFechamento(node, stage, player, !driving, wanted))
                            CompleteStage();
                        break;
                    }
                    if (!escapeStarted)
                    {
                        escapeStarted = true;
                        escalate?.Invoke(CostaCampaignConsequences.Wanted(node, stage, prog));
                    }
                    if (wanted > 0)
                        sawWanted = true;
                    if (sawWanted && wanted == 0)
                        CompleteStage();
                    break;
                case CostaCampaign.StageType.WorldContact:
                    if (stage.terminal) break;
                    if (near && !driving && use)
                    {
                        string resposta = UsaContatoAlternativo(stage)
                            ? L(stage.alternateEn, stage.alternatePt) : L(stage.responseEn, stage.responsePt);
                        CompleteStage();
                        if (!string.IsNullOrEmpty(resposta))
                            notice?.Invoke(resposta);
                        return true;
                    }
                    break;
                case CostaCampaign.StageType.PortSwitch:
                    if (near && !driving && use)
                    {
                        if (TrocarFrente?.Invoke(node.id, stage, stageIndex + 1) == true)
                            CompleteStage();
                        return true;
                    }
                    break;
                case CostaCampaign.StageType.CampaignActivity:
                    // O show e a conversa com Lia dividem o mesmo marco. Não repassar
                    // a mesma interação ao palco livre ou à etapa que acabamos de abrir.
                    bool usarAtividade = use && near && !driving;
                    if (AtividadeMare?.Invoke(stage.transfer, usarAtividade) == true)
                    {
                        CompleteStage();
                        return usarAtividade;
                    }
                    // O embarque da Kombi é atendido por UsarUltimoFrete.
                    return usarAtividade && stage.transfer != CostaMareDeVirada.Frete;
                case CostaCampaign.StageType.DriveGate:
                    var frota = stage.vehicleId >= 0 ? Vehicles?.Invoke() : null;
                    if (stage.vehicleId >= 0 && (frota == null || stage.vehicleId >= frota.Length ||
                        frota[stage.vehicleId] == null || frota[stage.vehicleId].Wrecked))
                    {
                        Fail(L("The marked car is out of service. Retry to recover it.",
                            "O carro marcado saiu de serviço. Reinicie a etapa para recuperá-lo."));
                        break;
                    }
                    int idAtual = CurrentVehicle?.Invoke() ?? -1;
                    if (liberdade)
                    {
                        if (driving && idAtual == stage.vehicleId && stage.wantedStars > 0 && !escapeStarted)
                        {
                            escapeStarted = true;
                            escalate?.Invoke(CostaCampaignConsequences.Wanted(node, stage, prog));
                        }
                        if (DesvioLiberado(stage) is Vector3 outroPortao) MostrarSegundoPortao(anchor, outroPortao);
                        bool estavaArmado = portaoArmado;
                        if (CostaCampaignExecution.CruzouPortao(ref passagemDeCarro, ref portaoArmado,
                            stage, player, driving ? idAtual : -1, speed, anchor, escalate))
                            CompleteStage(node.id == CostaCampaignDefinition.OndaCurta ? player : (Vector3?)null);
                        else if (estavaArmado && !portaoArmado && driving && idAtual == stage.vehicleId &&
                            stage.limiteDeLeituraKmh > 0 && speed > stage.limiteDeLeituraKmh / 3.6f)
                        {
                            portaoAvisado = true;
                            notice?.Invoke(node.id == "cl2_08"
                                ? L("Too fast for the dark lane. Cross west below 45 km/h or take east.",
                                    "Rápido demais na via apagada. Cruze a oeste abaixo de 45 km/h ou use a leste.")
                                : L($"Signal lost. Cross again below {stage.limiteDeLeituraKmh} km/h.",
                                    $"Sinal perdido. Cruze outra vez abaixo de {stage.limiteDeLeituraKmh} km/h."));
                        }
                        else if (!portaoArmado && near && !portaoAvisado && driving)
                        {
                            portaoAvisado = true;
                            notice?.Invoke(L("Leave the marker and cross again in motion.", "Saia da marca e cruze novamente em movimento."));
                        }
                        break;
                    }
                    if (!driving || stage.vehicleId >= 0 && idAtual != stage.vehicleId)
                    {
                        segundoPortaoMare?.Set(null);
                        portaoArmado = portaoAvisado = false;
                        passagemDeCarro = default;
                        break;
                    }
                    Vector3? alternativa = DesvioLiberado(stage);
                    if (mare && alternativa is Vector3 outro)
                        MostrarSegundoPortao(anchor, outro);
                    // Para rearmar, importa já estar fora, não o segmento de saída.
                    if (!portaoArmado && stage.vehicleId >= 0)
                        passagemDeCarro = default;
                    if (!passagemDeCarro.Observar(player, idAtual, anchor, alternativa))
                        portaoArmado = true;
                    else if (nodeId == "mare_10" && portaoArmado && (!float.IsFinite(speed) || speed * 3.6f < 10f))
                    {
                        portaoArmado = false;
                        portaoAvisado = true;
                        notice?.Invoke(L("Too slow. Exit and cross again at 10 km/h or more.",
                            "Devagar demais. Saia e cruze de novo a 10 km/h ou mais."));
                    }
                    else if (stage.vehicleId < 0 || portaoArmado)
                        CompleteStage(player);
                    else if (!portaoAvisado)
                    {
                        portaoAvisado = true;
                        notice?.Invoke(L("Exit the marker and drive through again.", "Saia da marca e cruze de novo de carro."));
                    }
                    break;
                case CostaCampaign.StageType.Photograph:
                    if (near && use && !driving && CostaCampaign.TryPoint(stage.transfer, out Vector3 alvo))
                    {
                        if (FotografarMare?.Invoke(alvo) == true)
                            CompleteStage();
                        return true;
                    }
                    break;
                case CostaCampaign.StageType.KeyChoice:
                    if (near && (!liberdade || !driving))
                        CompleteStage();
                    break;
            }
            return false;
        }

        // PhysX não retorna cápsulas que contêm a origem do raio ou que
        // já tocam a esfera inicial do golpe. Só trate os alvos da campanha.
        internal bool AtingirGuardaNaOrigem(Vector3 origem, Vector3 direcao, int dano, out bool baixa, float raio = 0f)
        {
            baixa = false;
            if (!Active || IsReplica || dano <= 0)
                return false;
            float raio2 = raio * raio;
            if (raio > 0f)
            {
                // Dois alvos podem tocar a esfera inicial. Não deixe a ordem
                // de criação decidir o atingido. Empate conserva a falha por ferir aliado.
                CapsuleCollider alvo = null;
                float menor = float.PositiveInfinity;
                Considerar(caixaDoContato, ref alvo, ref menor);
                Considerar(caixaDaTestemunha, ref alvo, ref menor);
                if (escoltaSolo?.APeNaHistoria == true)
                    Considerar(caixaDoPassageiro, ref alvo, ref menor);
                foreach (Guard guard in guards)
                    if (guard.Health > 0) Considerar(guard.Hitbox, ref alvo, ref menor);
                return alvo != null && TryHit(alvo, dano, out baixa);
            }
            if (NaOrigem(caixaDoContato, out _)) return TryHit(caixaDoContato, dano, out baixa);
            if (NaOrigem(caixaDaTestemunha, out _)) return TryHit(caixaDaTestemunha, dano, out baixa);
            if (NaOrigem(caixaDoPassageiro, out _)) return TryHit(caixaDoPassageiro, dano, out baixa);
            foreach (Guard guard in guards)
                if (guard.Health > 0 && NaOrigem(guard.Hitbox, out _))
                    return TryHit(guard.Hitbox, dano, out baixa);
            return false;

            void Considerar(CapsuleCollider caixa, ref CapsuleCollider alvo, ref float menor)
            {
                if (!NaOrigem(caixa, out float distancia2) || distancia2 >= menor) return;
                alvo = caixa;
                menor = distancia2;
            }

            bool NaOrigem(CapsuleCollider caixa, out float distancia2)
            {
                distancia2 = 0f;
                if (caixa == null || !caixa.enabled || !caixa.gameObject.activeInHierarchy)
                    return false;
                Bounds limites = caixa.bounds;
                if (raio > 0f ? limites.SqrDistance(origem) > raio2 : !limites.Contains(origem))
                    return false;
                distancia2 = (caixa.ClosestPoint(origem) - origem).sqrMagnitude;
                if (distancia2 > (raio > 0f ? raio2 : .000004f))
                    return false;
                Vector3 torax = caixa.transform.TransformPoint(caixa.center);
                torax.y = origem.y;
                Vector3 linha = torax - origem;
                return (linha.sqrMagnitude <= .001f || Vector3.Dot(direcao, linha.normalized) >= .18f) &&
                    !Physics.Linecast(origem, torax, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
        }

        internal bool TryHit(Collider hit, int damage) => TryHit(hit, damage, out _);

        internal bool TryHit(Collider hit, int damage, out bool kill)
        {
            kill = false;
            if (IsReplica || !Active || hit == null || damage <= 0)
                return false;
            if (Current?.id != nodeId) return false;
            bool feriuTestemunha = Acertou(caixaDaTestemunha);
            if (feriuTestemunha || Acertou(caixaDoContato) || (escoltaSolo?.APeNaHistoria == true && Acertou(caixaDoPassageiro)))
            {
                DamageSource = hit.transform.position;
                Fail(feriuTestemunha ? L("The witness was hit.", "A testemunha foi ferida.") :
                    L("A mission ally was hit.", "Um aliado da missão foi ferido."));
                return true;
            }
            bool Acertou(CapsuleCollider caixa) => caixa != null && caixa.enabled && caixa.gameObject.activeInHierarchy &&
                (hit == caixa || hit.transform.IsChildOf(caixa.transform));

            foreach (Guard guard in guards)
            {
                if (guard.Health <= 0 || guard.Hitbox == null ||
                    (guard.Hitbox != hit && !hit.transform.IsChildOf(guard.Hitbox.transform)))
                    continue;
                guard.Health -= damage;
                if (guard.Health > 0 && guard.Agent != null && damage >= 12)
                {
                    guard.BuscarAbrigoAte = Time.time + 2.6f;
                    guard.ReverFlanco = Mathf.Min(guard.ReverFlanco, .15f);
                }
                if (guard.Health <= 0)
                {
                    guard.Health = 0;
                    if (guard.Character?.Root != null)
                        guard.Character.Root.gameObject.SetActive(false);
                    kill = true;
                    kills = Mathf.Max(0, kills + 1);
                    health = Mathf.Clamp(health + 4, 0, 100);
                    if (guard.Boss && guard.Character?.Root != null)
                        Showcase?.Invoke(guard.Character.Root.position);
                    notice?.Invoke(L("Campaign target down", "Alvo da campanha eliminado"));
                }
                return true;
            }
            return false;
        }

        internal bool FalharAoMorrer(Vector3 jogador, bool freteAtivo)
        {
            if (!Active || IsReplica)
                return false;
            // O frete tem retomada própria. Um replay ou trecho com prazo
            // não deve enviar o jogador ao hospital nem cobrar da conta real.
            var etapas = Current?.stages;
            bool noPrazo = etapas != null && (uint)stageIndex < (uint)etapas.Length &&
                etapas[stageIndex].timeLimit > 0f && elapsed > 0f;
            bool comPassageiro = escoltaSolo?.Current is { historia: true, boarded: true };
            if (escapeStarted || !freteAtivo && (emReplay || trecho.Partida.HasValue || noPrazo || comPassageiro))
            {
                Fail();
                return true;
            }
            foreach (Guard guarda in guards)
            {
                if (guarda.Health <= 0 || guarda.Character?.Root == null ||
                    (jogador - guarda.Character.Root.position).sqrMagnitude > 48f * 48f)
                    continue;
                Fail();
                return true;
            }
            return false;
        }

        internal void Retry(bool avisar = true)
        {
            if (IsReplica) return;
            failed = false;
            complete = false;
            health = 100;
            kills = 0;
            EntradaDoCombate = null;
            elapsed = 0;
            falasDaEtapa = 0;
            tempoEmbarcadoHistoria = 0f;
            escapeStarted = false;
            sawWanted = false;
            protegidoNaCobertura = false;
            alturaEspiada = Vector3.zero;
            DamageTaken = 0;
            DamageSource = null;
            retomadaOperacao = null;
            trecho.Reiniciar();
            soloRun = Guid.NewGuid().ToString("N");
            ClearScene();
            if (avisar)
                notice?.Invoke(L("Mission restarted", "Missão reiniciada"));
        }

        internal void MostrarDuranteReplay(bool visivel)
        {
            if (root != null && root.gameObject.activeSelf != visivel)
                root.gameObject.SetActive(visivel);
        }

        internal void Dispose()
        {
            ClearScene();
            escoltaSolo?.Liberar();
            segundoPortaoMare?.Dispose();
            segundoPortaoMare = null;
            if (root != null)
                UnityEngine.Object.Destroy(root.gameObject);
            if (enemyShot != null)
                HarborArsenal.ReleaseShot(enemyShot);
        }

        private void CompleteStage(Vector3? passagem = null)
        {
            int etapaAnterior = stageIndex;
            stageIndex = Mathf.Max(0, stageIndex + 1);
            MarcarEntrada(posicaoDaEscolha);
            kills = 0;
            EntradaDoCombate = null;
            elapsed = 0;
            falasDaEtapa = 0;
            tempoEmbarcadoHistoria = 0f;
            escapeStarted = false;
            sawWanted = false;
            CostaCampaign.Node node = Current;
            ClearScene(manterContato: nodeId == CostaCampaignDefinition.InicioLiberdade &&
                stageIndex == node?.stages?.Length && worldContact?.Root != null);
            trecho = passagem.HasValue ? CostaTrechoDaMare.Em(node, stageIndex, progress?.Invoke()?.flags ?? 0,
                passagem.Value) : default;
            if (passagem.HasValue) RegistrarPortaoMare();
            CostaCampaign.Stage[] stages = node?.stages;
            int total = stages?.Length ?? 0;
            if (total == 0 || stageIndex >= total)
            {
                stageIndex = total;
                complete = true;
                if (!AvisarMarcoDaCampanha(node, etapaAnterior, null, progress?.Invoke()))
                    notice?.Invoke(node?.id == CostaCampaignDefinition.MareBaixa
                        ? L("At the quay · choose who gets the manifest", "No cais · escolha quem recebe o manifesto")
                        : L("Mission complete · return to the marker", "Missão concluída · volte ao marcador"));
            }
            else if (!AvisarMarcoDaCampanha(node, etapaAnterior, stages[stageIndex], progress?.Invoke()))
                notice?.Invoke(L("Objective complete", "Objetivo concluído"));
        }

        private void AtualizarFalasEmTransito(CostaCampaign.Node node, CostaCampaign.Stage stage, Vector3 player, float delta)
        {
            if (node == null || stage == null || failed || complete) return;
            if (node.id == "cl2_10" && stageIndex == 0 && CostaTraffic.Current?.Incident is { } fluxo && fluxo.escolta.z > 0)
            {
                if (fluxo.escolta.z > 330f && (falasDaEtapa & 1) == 0)
                {
                    falasDaEtapa |= 1;
                    notice?.Invoke(L("Duda: The lead van is empty — it's a decoy! Switch targets and intercept the escort sedan!",
                        "Duda: A van da frente está vazia — é isca! Mude o plano e intercepte o sedã da escolta!"));
                }
                else if (fluxo.interceptado && (falasDaEtapa & 2) == 0)
                {
                    falasDaEtapa |= 2;
                    notice?.Invoke(L("Duda: Escort stopped! Pull up beside it and grab the manifest.",
                        "Duda: Escolta parada! Encoste o carro e pegue o manifesto."));
                }
                return;
            }
            if (stage.type != CostaCampaign.StageType.VehicleDelivery ||
                node.id is not (CostaCampaignDefinition.InicioLiberdade or "cl2_03")) return;
            var viagem = IsReplica ? CorridaDaSala?.Invoke(stage.vehicleId) : escoltaSolo?.Current;
            if (viagem?.historia != true || !viagem.boarded) return;
            if (float.IsFinite(delta) && delta > 0f) tempoEmbarcadoHistoria += delta;
            bool perto = (player - viagem.target).sqrMagnitude < 45f * 45f;
            if (node.id == CostaCampaignDefinition.InicioLiberdade && stageIndex == 0)
            {
                if ((falasDaEtapa & 1) == 0)
                {
                    falasDaEtapa |= 1;
                    notice?.Invoke(L("Passenger: Don't check the mirror — that dark sedan's been on us since the docks. Drop me at the square.",
                        "Passageira: Não olha pro retrovisor — o sedã escuro está na nossa cola desde a doca. Me deixa na praça."));
                }
                else if ((falasDaEtapa & 2) == 0 && (tempoEmbarcadoHistoria >= 5.5f || perto))
                {
                    falasDaEtapa |= 2;
                    notice?.Invoke(L("Passenger: This port pass fell out of their glovebox. Give it to Rui — he'll recognize the seal.",
                        "Passageira: Esse crachá caiu do porta-luvas deles. Entrega pro Rui — ele reconhece o lacre na hora."));
                }
            }
            else if (node.id == "cl2_03" && stageIndex == 1)
            {
                if ((falasDaEtapa & 1) == 0)
                {
                    falasDaEtapa |= 1;
                    notice?.Invoke(L("Nando: I signed the receipts because Varela threatened my brother's warehouse. I never knew the names.",
                        "Nando: Assinei os recibos porque o Varela ameaçou o galpão do meu irmão. Eu não sabia dos nomes."));
                }
                else if ((falasDaEtapa & 2) == 0 && (tempoEmbarcadoHistoria >= 5.5f || perto))
                {
                    falasDaEtapa |= 2;
                    notice?.Invoke(L("Nando: Hide me and I'll testify when the crew meets at the lookout. Sell my route and I'm done.",
                        "Nando: Se me esconder, eu deponho quando a equipe se juntar no mirante. Se vender minha rota, acabou pra mim."));
                }
            }
        }

        // Indicações do HUD, não linhas faladas. Uma notificação por avanço
        // confirmado; abrir o save ou reconectar não deve repetir a sequência.
        private bool AvisarMarcoDaCampanha(CostaCampaign.Node node, int etapaAnterior, CostaCampaign.Stage proxima,
            CostaCampaign.Progress prog)
        {
            if (node == null) return false;
            string aviso = node.id switch
            {
                CostaCampaignDefinition.InicioLiberdade => (etapaAnterior, proxima?.type) switch
                {
                    (_, CostaCampaign.StageType.DriveGate) => L("Passenger dropped off · east exit watched, north exit clear",
                        "Passageira entregue · saída leste vigiada, norte livre"),
                    (4, _) => L("Duda: Vault open — hold off the reinforcements on the third floor!",
                        "Duda: Cofre aberto — segure os reforços no terceiro andar!"),
                    (5, _) => L("Duda: All clear! Get out of the building with the data.",
                        "Duda: Caminho livre! Saia do prédio com os dados."),
                    (_, CostaCampaign.StageType.EscapePolice) => L("Patrol on your tail · keep them away from Rui's garage",
                        "Patrulha na cola · não leve a polícia até a oficina do Rui"),
                    (_, CostaCampaign.StageType.KeyChoice) => L("All clear · walk to the alley behind the garage",
                        "Caminho livre · vá a pé ao beco atrás da oficina"),
                    (_, null) => L("Port pass · Rui spotted a container number under the seal",
                        "Crachá do porto · Rui achou o número de um contêiner sob o lacre"),
                    _ => proxima?.Title
                },
                "cl2_02" => (etapaAnterior, proxima) switch
                {
                    (0, _) => L("Rui: That seal has city hall names on it — hold tight, ambush on the dock!",
                        "Rui: O lacre tem nomes da prefeitura — segura firme, emboscada no cais!"),
                    (1, _) => L("Rui: Ambush cleared. Get out of the port before they lock it down.",
                        "Rui: Emboscada contida. Saia do porto antes que o cerco feche."),
                    (_, null) => L("Rui: The seal matches the pass. Head for Nando or trace the ink detour first.",
                        "Rui: O lacre bate com o crachá. Vá atrás de Nando ou investigue a tinta primeiro."),
                    _ => null
                },
                "cl2_03" => (etapaAnterior, proxima) switch
                {
                    (0, _) => L("Nando: Thanks for clearing the way! Get me out of here in the car.",
                        "Nando: Valeu por abrir caminho! Me tira daqui no carro."),
                    (1, _) => L("Duda: Nando's safe. At the safehouse, decide if he joins the alliance or we sell his route.",
                        "Duda: Nando está a salvo. No esconderijo, decida se ele fica para a aliança ou se vendemos a rota."),
                    _ => null
                },
                "cl2_04" => (etapaAnterior, proxima) switch
                {
                    (1, _) => L("Duda: Toll receipts inside the cash bag point straight to Calado. Grab the crew car.",
                        "Duda: Recibos de pedágio dentro do malote apontam direto para Calado. Pegue o carro da equipe."),
                    (3, _) => L("Duda: We're in Calado. With no patrols on us, step out and confirm the toll stamps.",
                        "Duda: Chegamos a Calado. Sem patrulhas na cola, desça e confirme os carimbos do pedágio."),
                    (4, _) => L("Duda: The receipts prove Varela's link to Calado. Meet the crew at the lookout.",
                        "Duda: Elo entre Varela e Calado confirmado pelos recibos. Reúna a equipe no mirante."),
                    _ => null
                },
                "cl2_06" => (etapaAnterior, proxima) switch
                {
                    (0, _) => L("Rui: The dashcam is still recording — bring the car in one piece to the drop.",
                        "Rui: A câmera do painel ainda grava — traga o carro inteiro até a entrega."),
                    (1, _) => L("Rui: Recording recovered! It points straight to the office tower in Vértice.",
                        "Rui: Gravação recuperada! Ela aponta direto para a torre de escritórios em Vértice."),
                    (4, _) => L("Rui: Floor 2 access key copied — head up to floor 5 to unlock the server.",
                        "Rui: Chave de acesso do 2º andar copiada — suba ao 5º andar para destravar o servidor."),
                    (5, _) => L("Rui: Varela's transfers downloaded! Get the documents out of the tower.",
                        "Rui: Transferências do Varela baixadas! Saia da torre com os documentos."),
                    _ => null
                },
                "cl2_07" => (etapaAnterior, proxima) switch
                {
                    (0, _) => L("Duda: Célia and the crew are pinned on the pier. We only have one boat — push through.",
                        "Duda: Célia e a tripulação ficaram presas no píer. Só temos um barco — abra caminho."),
                    (1, _) => L("Célia: Thanks for holding the line! Free the boat at the pier or grab the cargo keys at the yard.",
                        "Célia: Obrigado por segurar o cerco! Solte o barco no píer ou pegue as chaves da carga no estaleiro."),
                    (2, _) => L("Duda: At the yard, choose: evacuating brings the crew to the score; keeping the cargo pays more, but costs us Célia.",
                        "Duda: No estaleiro, decida: evacuar garante a tripulação no golpe; a carga paga mais, mas perdemos Célia."),
                    _ => null
                },
                "cl2_08" => (etapaAnterior, proxima) switch
                {
                    (0, _) => L("Rui: Relay's down. West lane under 45 km/h stays dark and quiet; east lane is fast, but watched.",
                        "Rui: Relé desligado. Via oeste abaixo de 45 km/h segue no escuro sem alerta; a leste é rápida, mas vigiada."),
                    (1, _) => alertaNaCampanha == 0
                        ? L("Rui: Too quiet in this blackout... only our crew knew this detour. Take the vault to Vértice.",
                            "Rui: Silêncio demais nesse apagão... só a nossa equipe sabia do desvio. Leve o cofre a Vértice.")
                        : L("Rui: They were waiting on the east lane! Someone leaked our detour — take the vault to Vértice.",
                            "Rui: Já estavam esperando na via leste! Alguém vazou o desvio — leve o cofre a Vértice."),
                    (2, _) => L("Rui: Vault's in Vértice. With no patrols nearby, step out to confirm the drop.",
                        "Rui: Cofre em Vértice. Sem patrulhas por perto, desça para confirmar a entrega."),
                    (3, _) => L("Rui: Vault is safe, but that leak wasn't luck. Meet the crew at the bridge.",
                        "Rui: Cofre seguro, mas esse vazamento não foi acaso. Encontre a equipe na ponte."),
                    _ => null
                },
                "cl2_09" => (etapaAnterior, proxima) switch
                {
                    (0, _) => L("Clue · Call log: a call went out to Varela 3 minutes after the blackout, from an internal port dispatch line.",
                        "Pista · Registro: uma ligação saiu para Varela 3 min após o apagão, de um ramal interno do despacho portuário."),
                    (1, _) => L("Clue · Recording: the quay radio hiss isn't from the garage — the voice came from the dispatch desk. Bring it to Lia.",
                        "Pista · Gravação: o chiado de rádio do cais no fundo não é da oficina — a voz veio do balcão de despacho. Leve à Lia."),
                    _ => null
                },
                "cl2_13" => (etapaAnterior, proxima) switch
                {
                    (4, _) => L("Witness found! Keep a steady pace near her until the hospital exit.",
                        "Testemunha localizada! Mantenha o ritmo perto dela até a saída do hospital."),
                    (5, _) => L("Witness is out! Grab the car and cross the district line to draw the patrols.",
                        "Testemunha fora do hospital! Pegue o carro e cruze a divisa para atrair as patrulhas."),
                    _ => null
                },
                "cl2_14" => etapaAnterior == 5 ? CostaCampaignConsequences.ResumoDoMirante(prog) : null,
                "cl2_15" => (etapaAnterior, proxima) switch
                {
                    (1, _) => CostaCampaignConsequences.ResumoApoioDoGolpe(prog),
                    (4, _) => L("Duda: Waterfront checkpoint cleared! Get the evidence to the marina.",
                        "Duda: Portão da orla rompido! Leve as provas até a marina."),
                    (5, _) => L("Duda: Full lockdown on the waterfront — this is the decisive chase! Lose every patrol with the evidence!",
                        "Duda: Cerco fechado na orla — esta é a fuga decisiva! Despiste todas as viaturas com as provas!"),
                    _ => null
                },
                _ => null
            };
            if (string.IsNullOrEmpty(aviso)) return false;
            notice?.Invoke(aviso);
            return true;
        }

        private void Fail(string motivo = null)
        {
            if (failed)
                return;
            failed = true;
            ClearScene();
            motivoDaFalha = motivo;
            notice?.Invoke(motivo ?? L("Mission failed", "Missão falhou"));
        }

        private static bool IsLastCombat(CostaCampaign.Stage[] stages, int current)
        {
            for (int i = current + 1; i < stages.Length; i++)
                if (stages[i]?.type == CostaCampaign.StageType.CombatEliminate)
                    return false;
            return true;
        }

        // A ordem gravada é estável na retomada de checkpoint e na réplica.
        private HarborCharacter ApresentarGuarda(string nome, Vector3 ponto, bool chefe, int ordem)
        {
            var corpo = art.Person(nome, scene.transform, ponto,
                chefe ? new Color(.16f,.22f,.31f) : new Color(.52f,.21f,.18f));
            bool faroleiro = (ordem & 1) != 0;
            if (nome != "Varela") art.VestirCena(corpo, chefe ? "Diretoria" : faroleiro ? "Faroleiro" : "Marujo",
                chefe ? new Color(.075f,.123f,.191f) : faroleiro ? new Color(.41f,.129f,.101f) : new Color(.24f,.114f,.129f));
            return corpo;
        }

        private bool SpawnGuards(Vector3 anchor, int count, bool bossEncounter, Vector3 player,
            CostaCampaignExecution.GuardState[] restored = null)
        {
            if (root == null)
                return false;
            int spawnCount = Mathf.Clamp(bossEncounter ? Mathf.Max(3, count) : count, 0, GuardOffsets.Length);
            if (spawnCount <= 0)
                return false;
            bool mareBaixa = nodeId == CostaCampaignDefinition.MareBaixa;
            bool verificarAparicao = restored == null && (mareBaixa || nodeId == "m12_cerco_vice");
            if (verificarAparicao)
            {
                for (int i = 0; i < spawnCount; i++)
                {
                    Vector3 recuo = mareBaixa && i < RecuosDaMareBaixa.Length ? RecuosDaMareBaixa[i] : GuardOffsets[i];
                    if (!PosicionarCapanga(anchor, recuo, player, i, bossEncounter && i == 0))
                        return false;
                }
            }
            if (scene == null)
            {
                scene = new GameObject("Campaign objective");
                scene.transform.SetParent(root, false);
            }
            for (int i = 0; i < spawnCount; i++)
            {
                var saved = restored?[i];
                Vector3 point = saved?.position ?? (verificarAparicao ? posicoesDosCapangas[i] : Walkable(anchor + GuardOffsets[i]));
                bool boss = saved?.boss ?? (bossEncounter && i == 0);
                bool varela = boss && nodeId == "cl2_16";
                HarborCharacter character = ApresentarGuarda(varela ? "Varela" :
                    boss ? "Armored campaign target" : "Campaign guard", point, boss, i);
                if (boss)
                    character.Root.localScale *= 1.15f;
                if (saved != null) character.Root.rotation = Quaternion.Euler(0f, saved.yaw, 0f);
                CapsuleCollider hitbox = character.Root.gameObject.AddComponent<CapsuleCollider>();
                hitbox.center = Vector3.up * 0.91f;
                hitbox.radius = 0.32f;
                hitbox.height = 1.82f;
                hitbox.isTrigger = true;
                Transform mount = new GameObject("Weapon mount").transform;
                mount.SetParent(character.Root, false);
                character.Animate(HarborCharacter.Motion.Idle);
                character.HoldWeapon(true, 0, true);
                mount.position = character.WeaponHand;
                Transform muzzle = HarborArsenal.BuildModel(art, mount, 0);
                GameObject flash = art.WeaponFlash(muzzle).gameObject;
                flash.SetActive(false);
                enemyShot ??= HarborArsenal.MakeShot("Campaign guard", 0);
                NavMeshAgent agent = null;
                if (nodeId?.StartsWith("porto_", StringComparison.Ordinal) == true && !boss && (i & 1) != 0)
                {
                    agent = character.Root.gameObject.AddComponent<NavMeshAgent>();
                    agent.speed = 3.3f;
                    agent.angularSpeed = 540f;
                    agent.stoppingDistance = 1.15f;
                    agent.updateRotation = false;
                    agent.radius = .32f;
                }
                guards.Add(new Guard
                {
                    Agent = agent, Flanco = (i & 2) == 0 ? 1 : -1,
                    Character = character, Hitbox = hitbox, Flash = flash, Adereco = mount,
                    Boss = boss, Health = saved?.health ?? (boss ? BossMaxHealth : 70),
                    AimInterval = 1.65f + .18f * i, Ordem = i,
                    ProximaVisao = Time.time + i * .036f
                });
                if (saved?.health == 0)
                {
                    kills++;
                    character.Root.gameObject.SetActive(false);
                }
            }
            if (verificarAparicao || restored != null)
                Physics.SyncTransforms();
            return true;
        }

        private bool PosicionarCapanga(Vector3 ancora, Vector3 recuo, Vector3 jogador, int indice, bool blindado)
        {
            if (TestarAparicao(ancora + recuo, jogador, indice, blindado))
                return true;
            // A geometria do cais e o tráfego podem ocupar um ponto. Procura no mesmo nível da rua.
            int quantidadeDeAneis = tentativasDeAparicao >= 2 ? 4 : 2;
            for (int anel = 0; anel < quantidadeDeAneis; anel++)
                for (int lado = 0; lado < GuardOffsets.Length; lado++)
                {
                    Vector3 alternativa = GuardOffsets[(indice + lado) % GuardOffsets.Length] * (anel switch { 0 => 1f, 1 => 1.5f, 2 => 2.2f, _ => 3.1f });
                    if (TestarAparicao(ancora + alternativa, jogador, indice, blindado))
                        return true;
                }
            return false;
        }

        private bool TestarAparicao(Vector3 ponto, Vector3 jogador, int indice, bool blindado)
        {
            if (NavMesh.SamplePosition(ponto, out NavMeshHit malha, .85f, NavMesh.AllAreas) &&
                Mathf.Abs(malha.position.y - ponto.y) < .45f)
                ponto = malha.position;
            if (!Physics.Raycast(ponto + Vector3.up * .50f, Vector3.down, out RaycastHit piso, 1.05f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || piso.normal.y < .7f)
                return false;
            ponto = piso.point;
            float raio = blindado ? .43f : .37f;
            float altura = blindado ? 2.15f : 1.84f;
            if ((ponto - jogador).sqrMagnitude < 1.15f * 1.15f ||
                Physics.CheckCapsule(ponto + Vector3.up * (raio + .035f), ponto + Vector3.up * (altura - raio),
                    raio, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            for (int i = 0; i < indice; i++)
                if ((ponto - posicoesDosCapangas[i]).sqrMagnitude < 1.12f * 1.12f)
                    return false;
            posicoesDosCapangas[indice] = ponto;
            return true;
        }

        private bool CoberturaOcultaDosCapangas(Vector3 jogador)
        {
            // Confirma no clique, sem confiar no cache de visão escalonado.
            foreach (Guard guarda in guards)
                if (guarda.Health > 0 && guarda.Character?.Root != null &&
                    (guarda.Character.Root.position - jogador).sqrMagnitude < 24f * 24f &&
                    LinhaDeTiroInimiga(guarda.Character.Root.position, jogador))
                    return false;
            return true;
        }

        private void TickGuards(Vector3 player, bool invulnerable, float delta, int? vidaSolo)
        {
            if (failed || guards.Count == 0)
                return;
            int restante = vidaSolo ?? health;
            if (restante <= 0)
            {
                Fail();
                return;
            }
            float agora = Time.time;
            bool taticaSolo = vidaSolo.HasValue && !IsReplica;
            int nivel = Mathf.Clamp((Current?.act ?? 1) - 1, 0, 2);
            foreach (Guard guard in guards)
            {
                if (guard.Health <= 0 || guard.Character == null)
                    continue;
                guard.FlashTime -= delta;
                bool flash = !CostaTvSettings.ReduzirClaroes && guard.FlashTime > 0f;
                if (guard.FlashAtivo != flash)
                {
                    guard.FlashAtivo = flash;
                    guard.Flash.SetActive(flash);
                }
                Transform enemy = guard.Character?.Root;
                if (enemy == null)
                    continue;
                Vector3 toward = player - enemy.position;
                toward.y = 0f;
                Vector3 alvo = player + alturaEspiada;
                float distancia2 = toward.sqrMagnitude;
                bool naFaixa = distancia2 < 24f * 24f;
                if (!naFaixa)
                    guard.ViuJogador = false;
                else if (!taticaSolo || agora >= guard.ProximaVisao)
                {
                    guard.ProximaVisao = agora + (Application.isMobilePlatform ? .18f : .095f) + guard.Ordem * .008f;
                    guard.ViuJogador = LinhaDeTiroInimiga(enemy.position, alvo);
                    if (taticaSolo && guard.ViuJogador)
                    {
                        ultimoAlvoDoGrupo = player;
                        lembrarAlvoAte = agora + 2.2f + .45f * nivel;
                    }
                }
                bool aiming = guard.ViuJogador;
                bool moving = false;
                if (guard.Agent != null && guard.Agent.isOnNavMesh)
                {
                    guard.ReverFlanco -= delta;
                    if (guard.ReverFlanco <= 0f && distancia2 is > 15f and < 28f * 28f)
                    {
                        guard.ReverFlanco = (Application.isMobilePlatform ? 1.3f : .94f) + guard.Ordem * .043f;
                        Vector3 centro = taticaSolo && !aiming ? ultimoAlvoDoGrupo : player;
                        if (taticaSolo && aiming && distancia2 > 18f && agora < guard.BuscarAbrigoAte &&
                            TentarAbrigoDoGuarda(guard, enemy.position, player, out Vector3 abrigo) &&
                            guard.Agent.SetDestination(abrigo))
                            guard.Abrigo = abrigo;
                        else if (!taticaSolo || aiming || agora < lembrarAlvoAte)
                        {
                            guard.Abrigo = null;
                            Vector3 direcao = Vector3.ProjectOnPlane(centro - enemy.position, Vector3.up).normalized;
                            Vector3 lateral = Vector3.Cross(Vector3.up, direcao) * (6f * guard.Flanco);
                            float recuo = !taticaSolo ? 5f : guard.Ordem % 3 == 0 ? 8f : 4.3f;
                            Vector3 destino = centro + lateral - direcao * recuo;
                            if (NavMesh.SamplePosition(destino, out NavMeshHit flank, taticaSolo ? 2.4f : 3.3f, NavMesh.AllAreas) &&
                                !guard.Agent.SetDestination(flank.position) && guard.Agent.hasPath)
                                guard.Agent.ResetPath();
                        }
                        else
                        {
                            guard.Abrigo = null;
                            if (guard.Agent.hasPath && !guard.Agent.pathPending)
                                guard.Agent.ResetPath();
                        }
                    }
                    Vector3 velocidadeDoAgente = guard.Agent.velocity;
                    moving = velocidadeDoAgente.sqrMagnitude > .4f;
                    if (moving && !aiming)
                        enemy.rotation = Quaternion.LookRotation(velocidadeDoAgente.normalized);
                }
                guard.Character.AnimarOponente(guard.Adereco, moving, aiming, distancia2);
                if (!aiming)
                {
                    guard.AimTime = 0f;
                    continue;
                }
                if (toward.sqrMagnitude > .001f)
                    enemy.rotation = Quaternion.LookRotation(toward);
                guard.AimTime += delta;
                float demora = guard.AimInterval * (taticaSolo ? 1.66f - .08f * nivel : 1f) *
                    CostaCampaignConsequences.FatorCadenciaGuardas(Current, progress?.Invoke());
                if (guard.AimTime < demora)
                    continue;
                guard.AimTime = 0f;
                if (taticaSolo && !LinhaDeTiroInimiga(enemy.position, alvo))
                {
                    guard.ViuJogador = false;
                    continue; // A mira em cache nunca autoriza dano através de uma parede.
                }
                guard.FlashTime = .07f;
                guard.Character.BatidaDaAcao(0);
                effects.PlayShot(enemyShot, guard.Flash.transform.position, .28f);
                float amostra = Mathf.Repeat(++guard.Disparos * .618034f + guard.Ordem * .193f, 1f);
                if (taticaSolo && amostra > Mathf.Lerp(.77f, .32f, Mathf.InverseLerp(5f, 24f, Mathf.Sqrt(distancia2))))
                    continue;
                int amount = Mathf.Min(taticaSolo ? 2 + nivel : 6, restante);
                if (invulnerable || amount <= 0)
                    continue;
                restante -= amount;
                if (!vidaSolo.HasValue)
                    health = restante;
                DamageTaken += amount;
                DamageSource = enemy.position + Vector3.up;
                if (restante <= 0)
                {
                    Fail();
                    return;
                }
            }
        }

        private bool TentarAbrigoDoGuarda(Guard guard, Vector3 origem, Vector3 jogador, out Vector3 abrigo)
        {
            abrigo = default;
            Vector3 longe = Vector3.ProjectOnPlane(origem - jogador, Vector3.up).normalized;
            if (longe.sqrMagnitude < .1f)
                return false;
            Vector3 lado = Vector3.Cross(Vector3.up, longe) * guard.Flanco;
            int tentativas = Application.isMobilePlatform ? 2 : 4;
            for (int i = 0; i < tentativas; i++)
            {
                Vector3 candidato = origem + lado * ((i & 1) == 0 ? 2.4f : -2.4f) + longe * (i < 2 ? 1.4f : 3.1f);
                if (!NavMesh.SamplePosition(candidato, out NavMeshHit ponto, 1.1f, NavMesh.AllAreas) ||
                    Vector3.Distance(ponto.position, origem) < .8f ||
                    NavMesh.Raycast(origem, ponto.position, out _, NavMesh.AllAreas) ||
                    Accessible(ponto.position, jogador))
                    continue;

                bool reservado = false;
                foreach (Guard outro in guards)
                    if (outro != guard && outro.Health > 0 && outro.Abrigo is Vector3 pos &&
                        (pos - ponto.position).sqrMagnitude < 1.7f * 1.7f)
                    {
                        reservado = true;
                        break;
                    }
                if (reservado)
                    continue;
                abrigo = ponto.position;
                return true;
            }
            return false;
        }

        private bool LinhaDeTiroInimiga(Vector3 posicao, Vector3 alvo) =>
            protegidoNaCobertura
                ? !Physics.Linecast(posicao + Vector3.up * 1.3f, alvo + Vector3.up * .9f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                : Accessible(posicao, alvo);

        private bool UsaContatoAlternativo(CostaCampaign.Stage etapa) => etapa.alternateFlag != 0 &&
            ((progress?.Invoke()?.flags ?? 0) & etapa.alternateFlag) == etapa.alternateFlag;
        private string ContatoDaEtapa(CostaCampaign.Stage etapa) =>
            UsaContatoAlternativo(etapa) ? etapa.alternateSpeaker : etapa.speaker;

        private Vector3 ApresentarMensageiro(Vector3 jogador)
        {
            var alvo = CostaCampaignExecution.Mensageiro(elapsed);
            if (!CostaJobs.Near(jogador, alvo, 65f)) return alvo;
            if (scene == null)
            {
                scene = new GameObject("Desfile · Calado");
                scene.transform.SetParent(root, false);
            }
            if (worldContact == null)
            {
                worldContact = art.Person("Mensageiro", scene.transform, alvo, HarborBlockout.Amber);
                if (worldContact?.Root == null) return alvo;
                art.VestirCena(worldContact, "Estafeta", HarborBlockout.Amber);
                // Pista de silhueta e contraste além da cor da roupa.
                art.Part(worldContact.Root, PrimitiveType.Cube, "Faixa branca da bolsa",
                    new Vector3(0f, 1.23f, -.19f), new Vector3(.31f, .065f, .065f), Color.white, false);
            }
            if (ultimoCarroAlegorico == null)
            {
                ultimoCarroAlegorico = new GameObject("Último carro alegórico").transform;
                ultimoCarroAlegorico.SetParent(scene.transform, false);
                art.Part(ultimoCarroAlegorico, PrimitiveType.Cube, "Plataforma",
                    new Vector3(0f, .48f, 0f), new Vector3(1.6f, .65f, 2.6f), HarborBlockout.Mint, false);
                art.Part(ultimoCarroAlegorico, PrimitiveType.Cylinder, "Lanterna",
                    new Vector3(0f, 1.26f, 0f), new Vector3(.6f, .47f, .6f), HarborBlockout.Amber, false);
            }
            ultimoCarroAlegorico.position = CostaCampaignExecution.CarroAlegoricoDoDesfile(elapsed);
            if (worldContact?.Root == null) return alvo;
            Vector3 avanco = CostaCampaignExecution.Mensageiro(elapsed + .12f) - alvo;
            bool correndo = avanco.sqrMagnitude > .0001f;
            if (!correndo) avanco = jogador - alvo;
            avanco.y = 0;
            worldContact.Root.position = alvo;
            if (avanco.sqrMagnitude > .0001f) worldContact.Root.rotation = Quaternion.LookRotation(avanco);
            worldContact.Animate(correndo ? HarborCharacter.Motion.Run : HarborCharacter.Motion.Idle);
            return alvo;
        }

        // A aproximação e a decisão compartilham a mesma figura. Não exigir
        // um spawn bem-sucedido para concluir a entrega se o beco estiver cheio.
        private void ApresentarFimDaCorrida(Vector3 jogador)
        {
            var etapas = Current?.stages;
            if (etapas == null || etapas.Length == 0 || stageIndex < etapas.Length - 1) return;
            var entrega = etapas[^1];
            if (entrega?.speaker != "Rui" || !CostaCampaign.TryPoint(entrega.anchor, out var ponto)) return;
            bool perto = IsReplica && Active || (jogador - ponto).sqrMagnitude < 30f * 30f;
            if (worldContact?.Root != null && worldContact.Root.gameObject.activeSelf != perto)
                worldContact.Root.gameObject.SetActive(perto);
            if (perto)
                ApresentarContato(entrega, ponto, jogador);
            else if (worldContact == null)
                tentarContatoEm = 0f;
        }

        // O prólogo seguinte pode começar antes do próximo Step, que por sua
        // vez desmonta a cena. Não deixar duas cópias de Rui no enquadramento.
        internal void RetirarRuiDaCorrida()
        {
            if (nodeId == CostaCampaignDefinition.InicioLiberdade && worldContact?.Root != null)
                worldContact.Root.gameObject.SetActive(false);
        }

        private static Vector3? PisoDoContato(Vector3 ponto)
        {
            if (!Physics.Raycast(ponto + Vector3.up * .5f, Vector3.down, out RaycastHit piso, 1.1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || piso.normal.y < .7f ||
                Physics.CheckCapsule(piso.point + Vector3.up * .4f, piso.point + Vector3.up * 1.5f, .37f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
            return piso.point;
        }

        private static CapsuleCollider CaixaProtegida(HarborCharacter pessoa)
        {
            var caixa = pessoa.Root.gameObject.AddComponent<CapsuleCollider>();
            caixa.center = Vector3.up * .91f;
            caixa.height = 1.82f;
            caixa.radius = .33f;
            caixa.isTrigger = true;
            return caixa;
        }

        private void ApresentarContato(CostaCampaign.Stage etapa, Vector3 marco, Vector3 jogador)
        {
            if (worldContact == null)
            {
                Vector3 ponto;
                if (IsReplica)
                {
                    // Só o anfitrião decide se há chão e espaço para o personagem.
                    ponto = ReplicaState?.Invoke()?.aliadoEmCena ?? Vector3.zero;
                    if (ponto == Vector3.zero) return;
                }
                else
                {
                    if (elapsed < tentarContatoEm) return;
                    tentarContatoEm = elapsed + .75f;
                    if (CostaCampaignExecution.PosicionarContato(etapa, marco, PisoDoContato) is not Vector3 livre)
                        return;
                    ponto = livre;
                }
                if (scene == null)
                {
                    scene = new GameObject("Campaign contact");
                    scene.transform.SetParent(root, false);
                }
                string nome = ContatoDaEtapa(etapa) ?? etapa.protegido;
                Color roupa = nodeId == CostaCampaignDefinition.OndaCurta && nome == "Tomé"
                    ? HarborBlockout.Amber : nome == "Lia" ? new Color(.23f, .51f, .54f) :
                    nome == "Duda" ? new Color(.62f, .36f, .21f) : new Color(.28f, .35f, .54f);
                worldContact = art.Person(nome, scene.transform, ponto, roupa);
                if (!string.IsNullOrEmpty(etapa.protegido) || nodeId == "mare_08")
                    caixaDoContato = CaixaProtegida(worldContact);
                if (nodeId == CostaCampaignDefinition.MareDeTinta)
                    art.VestirCena(worldContact, nome == "Íris" ? "Arquivo" : "Marujo", roupa);
                else if (nodeId == CostaCampaignDefinition.OndaCurta)
                    art.VestirCena(worldContact, nome == "Tomé" ? "Faroleiro" : "Estafeta", roupa);
                worldContact.Animate(HarborCharacter.Motion.Idle);
            }
            Vector3 olhar = jogador - worldContact.Root.position;
            olhar.y = 0f;
            if (olhar.sqrMagnitude > .04f)
                worldContact.Root.rotation = Quaternion.RotateTowards(worldContact.Root.rotation,
                    Quaternion.LookRotation(olhar), 160f * Time.deltaTime);
        }

        private void ClearScene(bool manterContato = false)
        {
            rotaEmExibicao = default;
            chavesDaRota = default;
            testemunha?.Release();
            testemunha = null;
            caixaDaTestemunha = null;
            tempoLongeDoCombate = 0f;
            falasDaEtapa = 0;
            tempoEmbarcadoHistoria = 0f;
            caminhoDaTestemunha?.Limpar();
            escoltaSolo?.Cancel();
            portaoArmado = portaoAvisado = false;
            passagemDeCarro = default;
            LimparTrechoMare();
            cachedStatus = null;
            if (manterContato && guards.Count == 0) return;
            lembrarAlvoAte = 0f;
            proximaTentativaDeAparicao = 0f;
            tentativasDeAparicao = 0;
            motivoDaFalha = null;
            tentarContatoEm = 0;
            caixaDoContato = null;
            pistasMontadas = false;
            worldContact?.Release();
            worldContact = null;
            ultimoCarroAlegorico = null;
            RetirarEscolhaDoResgate();
            LiberarAliadosEmCena();
            foreach (Guard guard in guards)
                if (guard.Character != null)
                    guard.Character.Release();
            guards.Clear();
            if (scene != null)
            {
                scene.SetActive(false);
                UnityEngine.Object.Destroy(scene);
                scene = null;
            }
        }

        private void ApresentarEscolhaDoResgate(Vector3 jogador)
        {
            if (!CostaCampaignExecution.PontoDeResgate(1, out var lia) ||
                !CostaCampaignExecution.PontoDeResgate(2, out var rui) || !CostaJobs.Near(jogador, lia, 55f)) return;
            if (resgatado != 2) liaAguardando ??= art.CriarPassageiroDoResgate(1, root, lia);
            else { liaAguardando?.Release(); liaAguardando = null; }
            if (resgatado != 1) ruiAguardando ??= art.CriarPassageiroDoResgate(2, root, rui);
            else { ruiAguardando?.Release(); ruiAguardando = null; }
        }

        private void RetirarEscolhaDoResgate()
        {
            liaAguardando?.Release();
            ruiAguardando?.Release();
            liaAguardando = ruiAguardando = null;
        }

        private void LiberarAliadosEmCena()
        {
            foreach (var aliado in aliadosEmCena)
                aliado?.Release();
            aliadosEmCena.Clear();
            mascaraAliadosEmCena = -1;
            cenaAliadosNo = null;
        }

        private static readonly Vector3[] ArcoDoMirante =
        {
            new(-2.4f, 0f, 1.4f), new(2.4f, 0f, 1.4f),
            new(-3.2f, 0f, -1.2f), new(3.2f, 0f, -1.2f)
        };

        private static readonly Vector3[] ApoioDoPier =
        {
            new(-2.6f, 0f, -2.2f), new(2.6f, 0f, -2.2f)
        };

        private static readonly (int Bit, string Nome)[] OrdemAliados =
        {
            (CostaCampaignConsequences.MiranteCelia, "Célia"),
            (CostaCampaignConsequences.MiranteLia, "Lia"),
            (CostaCampaignConsequences.MiranteNando, "Nando"),
            (CostaCampaignConsequences.MiranteRui, "Rui")
        };

        private void ApresentarAliadosNoMirante(Vector3 jogador)
        {
            if (!CostaCampaign.TryPoint("mirante", out var mirante) || !CostaJobs.Near(jogador, mirante, 68f)) return;
            int presentes = CostaCampaignConsequences.AliadosNoMirante(progress?.Invoke());
            if (cenaAliadosNo != "cl2_14" || mascaraAliadosEmCena != presentes)
            {
                LiberarAliadosEmCena();
                cenaAliadosNo = "cl2_14";
                mascaraAliadosEmCena = presentes;
                if (scene == null)
                {
                    scene = new GameObject("Mirante · Equipe");
                    scene.transform.SetParent(root, false);
                }
                int slot = 0;
                foreach (var (bit, nome) in OrdemAliados)
                {
                    if ((presentes & bit) == 0 || slot >= ArcoDoMirante.Length) continue;
                    Vector3 candidato = mirante + ArcoDoMirante[slot++];
                    Vector3 ponto = PisoDoContato(candidato) ?? Walkable(candidato);
                    var corpo = art.CriarAliadoDaCampanha(nome, scene.transform, ponto);
                    corpo?.Animate(HarborCharacter.Motion.Idle);
                    if (corpo != null) aliadosEmCena.Add(corpo);
                }
            }
            VirarAliadosPara(jogador);
        }

        private void ApresentarApoioNoPier(Vector3 jogador)
        {
            Vector3 baseApoio = CostaCampaign.EntradaPorto;
            if (!CostaJobs.Near(jogador, baseApoio, 80f)) return;
            int presentes = CostaCampaignConsequences.AliadosNoMirante(progress?.Invoke());
            if (cenaAliadosNo != "cl2_15" || mascaraAliadosEmCena != presentes)
            {
                LiberarAliadosEmCena();
                cenaAliadosNo = "cl2_15";
                mascaraAliadosEmCena = presentes;
                if (scene == null)
                {
                    scene = new GameObject("Píer · Apoio");
                    scene.transform.SetParent(root, false);
                }
                int slot = 0;
                foreach (var (bit, nome) in OrdemAliados)
                {
                    if ((presentes & bit) == 0 || slot >= ApoioDoPier.Length) continue;
                    Vector3 candidato = baseApoio + ApoioDoPier[slot++];
                    Vector3 ponto = PisoDoContato(candidato) ?? Walkable(candidato);
                    var corpo = art.CriarAliadoDaCampanha(nome, scene.transform, ponto);
                    corpo?.Animate(HarborCharacter.Motion.Idle);
                    if (corpo != null) aliadosEmCena.Add(corpo);
                }
            }
            VirarAliadosPara(jogador);
        }

        private void VirarAliadosPara(Vector3 jogador)
        {
            foreach (var aliado in aliadosEmCena)
            {
                if (aliado?.Root == null) continue;
                Vector3 olhar = jogador - aliado.Root.position;
                olhar.y = 0f;
                if (olhar.sqrMagnitude > .04f)
                    aliado.Root.rotation = Quaternion.RotateTowards(aliado.Root.rotation,
                        Quaternion.LookRotation(olhar), 140f * Time.deltaTime);
            }
        }

        private void ApresentarTestemunha(Vector3 destino)
        {
            if (testemunha == null)
            {
                if (scene == null)
                {
                    scene = new GameObject("Escolta da testemunha");
                    scene.transform.SetParent(root, false);
                }
                testemunha = art.Person("Testemunha do hospital", scene.transform, destino, new Color(.27f, .53f, .52f));
                caixaDaTestemunha = CaixaProtegida(testemunha);
            }
            Vector3 passo = destino - testemunha.Root.position;
            Vector3 rumo = Vector3.ProjectOnPlane(passo, Vector3.up);
            if (rumo.sqrMagnitude > .0001f) testemunha.Root.rotation = Quaternion.LookRotation(rumo);
            testemunha.Root.position = destino;
            testemunha.Animate(passo.sqrMagnitude > .0001f ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle);
        }

        private void ApplyReplica()
        {
            var no = Current;
            var state = ReplicaState?.Invoke();
            if (no == null || no.soloOnly || !CostaCampaignExecution.Valid(state, no))
            {
                ClearScene(); nodeId = null; complete = failed = false; replicaRun = null;
                return;
            }
            // Exibir a resposta somente após o host confirmar o contato. Também a
            // testemunha ouvida pelo parceiro precisa ser compreensível na réplica.
            if (no.id == CostaCampaignDefinition.MareDeTinta && nodeId == no.id && replicaRun == state.runId &&
                (uint)stageIndex < (uint)no.stages.Length && state.stage == stageIndex + 1 &&
                no.stages[stageIndex].type == CostaCampaign.StageType.WorldContact)
            {
                var contato = no.stages[stageIndex];
                notice?.Invoke(L(contato.responseEn, contato.responsePt));
            }
            bool falhou = state.outcome is CostaCampaignExecution.Outcome.Failed or CostaCampaignExecution.Outcome.Abandoned;
            if (falhou)
            {
                if (!failed || scene != null) ClearScene();
                nodeId = no.id; replicaRun = state.runId; stageIndex = state.stage;
                failed = true; complete = false;
                return;
            }
            if (nodeId != no.id || replicaRun != state.runId || stageIndex != state.stage || guards.Count != state.guards.Length)
            {
                bool mesmoCapitulo = nodeId == no.id && replicaRun == state.runId;
                bool corrida = no.id == CostaCampaignDefinition.InicioLiberdade && mesmoCapitulo;
                if (mesmoCapitulo && state.stage == stageIndex + 1 &&
                    state.outcome is CostaCampaignExecution.Outcome.Active or CostaCampaignExecution.Outcome.Ready)
                    AvisarMarcoDaCampanha(no, stageIndex,
                        state.stage >= no.stages.Length ? null : no.stages[state.stage], progress?.Invoke());
                if (stageIndex != state.stage || !mesmoCapitulo)
                {
                    falasDaEtapa = 0;
                    tempoEmbarcadoHistoria = 0f;
                }
                bool noBeco = corrida && state.outcome == CostaCampaignExecution.Outcome.Ready &&
                    worldContact?.Root != null;
                ClearScene(manterContato: noBeco);
                if (scene == null)
                {
                    scene = new GameObject("Campaign replicas · personal");
                    scene.transform.SetParent(root, false);
                }
                foreach (var guard in state.guards)
                {
                    bool varela = guard.boss && no.id == "cl2_16";
                    var body = ApresentarGuarda(varela ? "Varela" :
                        guard.boss ? "Campaign target replica" : "Campaign guard replica",
                        guard.position, guard.boss, guard.id);
                    var hitbox = body.Root.gameObject.AddComponent<CapsuleCollider>();
                    hitbox.center = Vector3.up * .91f; hitbox.radius = .32f; hitbox.height = 1.82f; hitbox.isTrigger = true;
                    guards.Add(new Guard { Character = body, Hitbox = hitbox, Boss = guard.boss });
                }
            }
            nodeId = no.id; replicaRun = state.runId; stageIndex = state.stage;
            elapsed = state.elapsed;
            resgatado = state.resgatado;
            if (state.temTestemunha)
                ApresentarTestemunha(testemunha == null ? state.testemunha :
                    Vector3.MoveTowards(testemunha.Root.position, state.testemunha, Time.deltaTime * 5f));
            else if (testemunha != null)
            {
                testemunha.Release();
                testemunha = null;
                caixaDaTestemunha = null;
            }
            complete = state.outcome == CostaCampaignExecution.Outcome.Ready;
            failed = state.outcome is CostaCampaignExecution.Outcome.Failed or CostaCampaignExecution.Outcome.Abandoned;
            kills = 0;
            for (int i = 0; i < guards.Count; i++)
            {
                var guard = guards[i]; var received = state.guards[i];
                guard.Health = received.health;
                Vector3 antes = guard.Character.Root.position;
                Vector3 destino = (received.position - antes).sqrMagnitude > 1.4f * 1.4f ? received.position :
                    Vector3.MoveTowards(antes, received.position, Time.deltaTime * 4.4f);
                guard.Character.Root.SetPositionAndRotation(destino, Quaternion.Euler(0f, received.yaw, 0f));
                guard.Character.Root.gameObject.SetActive(received.health > 0);
                if (received.health > 0)
                {
                    guard.Character.Animate((destino - antes).sqrMagnitude > .000025f
                        ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle);
                    guard.Character.HoldWeapon(true, 0, true);
                }
                else if (received.health == 0) kills++;
            }
            cachedStatus = null;
        }

        private static bool Accessible(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from + Vector3.up, to + Vector3.up, out RaycastHit hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private static Vector3 Walkable(Vector3 position) =>
            NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas) ? hit.position : position;
    }
}
