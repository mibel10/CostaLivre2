using System;
using UnityEngine;

namespace CostaLivre
{
    // Domínio de execução: só recebe observações do dono da simulação, nunca resultados do cliente.
    internal sealed class CostaCampaignExecution
    {
        internal const int Version = 1;
        internal enum Outcome { Active, Ready, Failed, Abandoned }

        [Serializable] internal sealed class GuardState
        {
            public int id, health;
            public Vector3 position;
            public float yaw;
            public bool boss;
            internal GuardState Copy() => (GuardState)MemberwiseClone();
        }

        [Serializable] internal sealed class State
        {
            public int version = Version;
            // Ausente nos saves anteriores à expansão da rota. Nunca inferir pelo número de etapas.
            public int edicao;
            public string node, runId;
            public int revision = 1, stage, targetVehicle = -1;
            public Outcome outcome;
            public float elapsed;
            public long deadlineUtc;
            public bool escapeStarted, sawWanted;
            public bool savePending;
            public int resgatado; // 0: escolha pendente/legado; 1: Lia; 2: Rui
            public bool temTestemunha;
            public Vector3 testemunha;
            // Só no snapshot do host. Zero indica ausência; nunca é uma posição enviada pelo jogador.
            public Vector3 aliadoEmCena;
            public float tempoLongeDoCombate;
            public GuardState[] guards = Array.Empty<GuardState>();
            internal State Copy()
            {
                var copy = (State)MemberwiseClone();
                var origem = copy.guards;
                if (origem == null || origem.Length == 0)
                {
                    copy.guards = Array.Empty<GuardState>();
                    return copy;
                }
                copy.guards = new GuardState[origem.Length];
                for (int i = 0; i < origem.Length; i++) copy.guards[i] = origem[i]?.Copy();
                return copy;
            }
        }

        internal readonly struct Observation
        {
            internal readonly Vector3 Position;
            internal readonly int Vehicle, Health, Wanted;
            internal readonly float Speed;
            internal readonly bool CanAct, TargetWrecked, Agachado;
            internal Observation(Vector3 position, int vehicle, float speed, int health, int wanted, bool canAct, bool targetWrecked, bool agachado = false)
            {
                Position = position; Vehicle = vehicle; Speed = speed; Health = health;
                Wanted = wanted; CanAct = canAct; TargetWrecked = targetWrecked; Agachado = agachado;
            }
        }

        internal static readonly Vector3[] Offsets =
        {
            new(-3.4f, 0f, -1.6f), new(3.5f, 0f, -1.3f), new(-2.4f, 0f, 3.2f), new(3.1f, 0f, 3f),
            new(0f, 0f, -4f), new(-5.1f, 0f, 1.2f), new(5f, 0f, 1.4f), new(0f, 0f, 4.6f)
        };
        private readonly CostaCampaign.Node node;
        private float[] aim = new float[8];
        private float nextSpawn;
        private CostaPassagemDeCarro passagem;
        private bool armado;
        private int spawnAttempts;
        internal State Data { get; private set; }
        internal bool Dirty { get; private set; }
        internal int DamageTaken { get; private set; }
        internal Vector3 DamageSource { get; private set; }
        internal bool Ready => Data.outcome == Outcome.Ready;

        internal CostaCampaignExecution(CostaCampaign.Node node, State saved = null)
        {
            this.node = node;
            var original = saved;
            saved = AtualizarEtapas(saved, node);
            Data = Valid(saved, node) ? saved.Copy() : new State
            {
                node = node.id, edicao = Edicao(node), runId = Guid.NewGuid().ToString("N"),
                targetVehicle = RequiredVehicle(node),
                outcome = (node.stages?.Length ?? 0) == 0 ? Outcome.Ready : Outcome.Active
            };
            Dirty = !ReferenceEquals(original, saved) || !Valid(saved, node);
            if (Data.outcome == Outcome.Active && Data.escapeStarted)
            {
                // Procurado não atravessa reinício de sala. Retomar exige perseguição real novamente.
                Data.escapeStarted = Data.sawWanted = false;
                Changed();
            }
        }

        // Ação que precisa ser persistida antes de entrar no estado autoritativo.
        internal CostaCampaignExecution CopyForIntent()
        {
            var copy = (CostaCampaignExecution)MemberwiseClone();
            copy.Data = Data.Copy();
            copy.aim = (float[])aim.Clone();
            return copy;
        }

        // O contrato salvo vale para o capítulo inteiro. Para recuperar um
        // veículo destruído, consulte somente a etapa que realmente falhou.
        internal static int VeiculoDaEtapa(CostaCampaign.Node node, int indice)
        {
            var etapas = node?.stages;
            if (etapas == null || (uint)indice >= (uint)etapas.Length)
                return -1;
            var etapa = etapas[indice];
            return etapa?.type is CostaCampaign.StageType.VehicleDelivery or CostaCampaign.StageType.DriveGate
                && etapa.vehicleId >= 0 ? etapa.vehicleId : -1;
        }

        internal static int RequiredVehicle(CostaCampaign.Node node)
        {
            foreach (var stage in node?.stages ?? Array.Empty<CostaCampaign.Stage>())
                if (stage?.type == CostaCampaign.StageType.VehicleDelivery ||
                    stage?.type == CostaCampaign.StageType.DriveGate && stage.vehicleId >= 0)
                    return stage.vehicleId;
            return -1;
        }

        // Preserva a etapa antiga e sua tentativa, sem avançar um save parcial para a decisão.
        // O adaptador solo usa a mesma conversão que o livro do anfitrião, sem editar a origem.
        internal static int Edicao(CostaCampaign.Node node) =>
            node.edicaoEtapas > 0 ? node.edicaoEtapas : 1;

        internal static State AtualizarEtapas(State state, CostaCampaign.Node node)
        {
            // Um snapshot reaproveitado como checkpoint não fixa um ator sobre
            // uma vaga já ocupada. O solo/host revalida o piso na nova cena.
            if (state != null && state.aliadoEmCena.sqrMagnitude != 0f && state.guards is { Length: <= 8 })
            {
                state = state.Copy();
                state.aliadoEmCena = default;
            }
            if (state != null && node?.edicaoEtapas == 3 && state.node == node.id &&
                state.version == Version && state.edicao is >= 0 and <= 2 && state.stage >= 0 &&
                state.guards != null && state.guards.Length <= 8)
            {
                // Índices das duas edições antigas. Mantenha o objetivo exato quando
                // ele ainda existe. Uma fuga antiga pode já ter o relógio e o alerta.
                int etapa = state.stage;
                int[] mapa = (state.node, state.edicao) switch
                {
                    ("cl2_01", 1) => new[] { 0, 1, 7, 8 },
                    ("cl2_01", 2) => new[] { 0, 2, 3, 4, 5, 6, 7 },
                    ("cl2_06", 1) => new[] { 0, 1, 2, 7 },
                    ("cl2_06", 2) => new[] { 3, 4, 5, 6 },
                    ("cl2_11", 1) => new[] { 1, 5, 6, 7, 8 },
                    ("cl2_11", 2) => new[] { 0, 2, 3, 4, 5, 6 },
                    ("cl2_13", 1) => new[] { 6, 7, 8, 9, 10 },
                    ("cl2_13", 2) => new[] { 0, 1, 2, 3, 4, 5, 9 },
                    _ => null
                };
                int total = node.stages.Length;
                bool reiniciar = false;
                if (state.outcome == Outcome.Ready)
                    etapa = total;
                else if (mapa != null)
                {
                    if (etapa >= mapa.Length) return null;
                    etapa = mapa[etapa];
                }
                else if (state.edicao == 0)
                {
                    reiniciar = node.id is "cl2_01" or "cl2_06" or "cl2_11" or "cl2_13";
                    if (reiniciar) etapa = 0;
                    else
                    {
                        int antigas = etapa;
                        etapa = 0;
                        while (antigas > 0 && etapa < total)
                            if (!node.stages[etapa++].inserida) antigas--;
                        if (antigas != 0) return null;
                        if (state.stage > 0 || state.elapsed > 0f || state.guards.Length > 0)
                            while (etapa < total && node.stages[etapa].inserida) etapa++;
                    }
                }
                if (etapa > total || etapa == total && state.outcome != Outcome.Ready) return null;
                var atualizada = state.Copy();
                atualizada.edicao = node.edicaoEtapas;
                atualizada.targetVehicle = RequiredVehicle(node);
                atualizada.stage = etapa;
                if (reiniciar || state.outcome == Outcome.Ready)
                {
                    atualizada.elapsed = 0f;
                    atualizada.deadlineUtc = 0;
                    atualizada.guards = Array.Empty<GuardState>();
                    atualizada.escapeStarted = atualizada.sawWanted = atualizada.temTestemunha = false;
                    atualizada.tempoLongeDoCombate = 0f;
                }
                return atualizada;
            }
            if (state == null || state.version != Version || state.edicao != 0 || state.node != node?.id ||
                node?.id?.StartsWith("cl2_", StringComparison.Ordinal) != true || state.stage < 0 ||
                state.guards == null || state.guards.Length > 8) return state;
            int antiga = state.stage;
            var copia = state.Copy();
            if (node.id == "cl2_12" && copia.targetVehicle == -1)
            {
                copia.targetVehicle = RequiredVehicle(node);
                if (antiga >= 2 && antiga < int.MaxValue) antiga++;
            }
            int indice = 0;
            var etapas = node.stages ?? Array.Empty<CostaCampaign.Stage>();
            while (antiga > 0 && indice < etapas.Length)
                if (!etapas[indice++].inserida) antiga--;
            if (antiga != 0) return null;
            // A etapa em andamento pode conter inimigos/tempo já registrados.
            if (state.stage > 0 || state.elapsed > 0f || state.guards.Length > 0 ||
                state.outcome == Outcome.Ready)
                while (indice < etapas.Length && etapas[indice].inserida) indice++;
            copia.stage = indice;
            copia.edicao = Edicao(node);
            return copia;
        }

        private static readonly Vector3[] RecuosDoContato =
        {
            new(1.5f, 0f, .5f), new(-1.5f, 0f, .5f), new(1.5f, 0f, -1.2f), new(-1.55f, 0f, -1.5f)
        };

        internal static Vector3? PosicionarContato(CostaCampaign.Stage etapa, Vector3 marco,
            Func<Vector3, Vector3?> pisoLivre)
        {
            if (etapa == null) return null;
            // O resgate deve começar no mesmo local em que a testemunha foi vista.
            if (etapa.anchor == "enfermaria_hospital" && pisoLivre(marco) is Vector3 origem)
                return origem;
            foreach (var recuo in RecuosDoContato)
                if (pisoLivre(marco + recuo) is Vector3 ponto && Math.Abs(ponto.y - marco.y) < .6f)
                    return ponto;
            return null;
        }

        internal static bool TerminalAoAlcance(CostaCampaign.Node no, int indice, Vector3 posicao,
            bool abrindo = false)
        {
            if (no?.stages == null || (uint)indice >= (uint)no.stages.Length || !Point(posicao)) return false;
            var etapa = no.stages[indice];
            float raio = abrindo ? 1.25f : 1.3f;
            return etapa?.terminal == true && CostaCampaign.TryPoint(etapa.anchor, out var terminal) &&
                (posicao - terminal).sqrMagnitude <= raio * raio;
        }

        internal static bool RadioDoGrandeGolpe(string no, int etapa) => no == "cl2_15" && etapa == 1;

        internal static int SequenciaDoRadio(string execucao)
        {
            if (string.IsNullOrEmpty(execucao)) return 0;
            uint semente = 2166136261u;
            foreach (char c in execucao)
                semente = unchecked((semente ^ c) * 16777619u);
            return 1111 + (int)(semente & 3) * 1000 + (int)((semente >> 7) & 3) * 100 +
                (int)((semente >> 14) & 3) * 10 + (int)((semente >> 21) & 3);
        }

        // Sequência de símbolos fictícia. Uma observação por si só não
        // conclui o rádio; ambas as versões passam pela confirmação explícita.
        internal bool ConfirmarRadio(Observation ator, int codigo)
        {
            if (Data.outcome != Outcome.Active || !RadioDoGrandeGolpe(node.id, Data.stage) ||
                !ator.CanAct || ator.Health <= 0 || ator.Vehicle >= 0 || codigo == 0 ||
                codigo != SequenciaDoRadio(Data.runId) || !TerminalAoAlcance(node, Data.stage, ator.Position))
                return false;
            FinishStage();
            return true;
        }

        internal static bool Habilitada(CostaCampaign.Node node, CostaCampaign.Stage etapa, CostaCampaign.Progress p)
        {
            int precisa = etapa.requiresAnyFlag;
            if (precisa == 0) return true;
            int tem = (p?.flags ?? 0) & precisa;
            return node.id == "cl2_14" ? tem == precisa : tem != 0;
        }

        internal enum EstadoFurtivo { Longe, SemCobertura, PrecisaAgachar, EmAlerta, Avistado, Pronto }

        internal static bool PatamarDiscreto(CostaCampaign.Node no, CostaCampaign.Stage etapa, out Vector3 ponto)
        {
            ponto = default;
            return no?.id == "cl2_11" && etapa?.type == CostaCampaign.StageType.CombatEliminate &&
                etapa.transfer is ("patamar_hotel_2" or "patamar_hotel_6") && CostaCampaign.TryPoint(etapa.transfer, out ponto);
        }

        internal static EstadoFurtivo EntradaDiscreta(Vector3 ator, Vector3 ponto, bool aPe, bool agachado,
            int procurado, bool capangasAtivos, bool avistado, float alcance = 1.40f)
        {
            if (!Point(ator) || !Point(ponto) || !CostaJobs.Near(ator, ponto, alcance) || Math.Abs(ator.y - ponto.y) > .65f)
                return EstadoFurtivo.Longe;
            if (!aPe || !agachado) return EstadoFurtivo.PrecisaAgachar;
            if (procurado != 0) return EstadoFurtivo.EmAlerta;
            if (!capangasAtivos) return EstadoFurtivo.SemCobertura;
            return avistado ? EstadoFurtivo.Avistado : EstadoFurtivo.Pronto;
        }

        internal static bool GuardaVePassagem(Vector3 guarda, Vector3 jogador, Func<Vector3, Vector3, bool> visao)
        {
            if (!Point(guarda) || !Point(jogador)) return true;
            return (guarda - jogador).sqrMagnitude < 24f * 24f &&
                (visao == null || visao(guarda + Vector3.up * 1.3f, jogador + Vector3.up * .75f));
        }

        internal static bool PodeCopiarLista(Vector3 ator, Vector3 ponto, bool aPe, bool agachado, int procurado) =>
            EntradaDiscreta(ator, ponto, aPe, agachado, procurado, true, false, 2.2f) == EstadoFurtivo.Pronto;

        internal static bool EtapaDeResgate(string id, int etapa) => id == "cl2_12" && etapa == 1;

        internal static bool PontoDeResgate(int pessoa, out Vector3 ponto)
        {
            ponto = default;
            if (pessoa is < 1 or > 2 || !CostaCampaign.TryPoint("porto_patio", out var patio)) return false;
            ponto = patio + new Vector3(pessoa == 1 ? -4f : 4f, 0f, 0f);
            return true;
        }

        internal static int PessoaAoAlcance(Vector3 posicao)
        {
            if (!Point(posicao)) return 0;
            for (int pessoa = 1; pessoa <= 2; ++pessoa)
                if (PontoDeResgate(pessoa, out var ponto) && Math.Abs(ponto.y - posicao.y) <= 1.5f &&
                    CostaJobs.Near(posicao, ponto, 2.25f)) return pessoa;
            return 0;
        }

        internal static bool EmbarqueDaHistoria(string id, int etapa, int resgatado, out Vector3 ponto) =>
            EtapaDeResgate(id, etapa) ? PontoDeResgate(resgatado, out ponto) :
            CostaCampaign.EmbarqueDaHistoria(id, out ponto);

        internal static bool SaidaDiscretaDoHotel(CostaCampaign.Node no, CostaCampaign.Stage etapa) =>
            no?.id == "cl2_11" && etapa?.type == CostaCampaign.StageType.EscapePolice;

        internal static bool ConclusaoLimpaDaFuga(CostaCampaign.Node no, CostaCampaign.Stage etapa) =>
            etapa?.type == CostaCampaign.StageType.EscapePolice &&
            (SaidaDiscretaDoHotel(no, etapa) || no?.id is "cl2_04" or "cl2_08");

        internal static bool ChegouLimpoAoFechamento(CostaCampaign.Node no, CostaCampaign.Stage etapa,
            Vector3 posicao, bool aPe, int alerta) =>
            aPe && alerta == 0 && Point(posicao) && CostaCampaign.StagePoint(no, etapa, out var destino) &&
            CostaJobs.Near(posicao, destino, 4.5f) && Math.Abs(posicao.y - destino.y) <= 1.5f;

        internal static bool ChegouDiscretoARedacao(Vector3 posicao, bool aPe, int alerta) =>
            aPe && alerta == 0 && Point(posicao) && CostaCampaign.TryPoint("press", out var redacao) &&
            CostaJobs.Near(posicao, redacao, 4.5f) && Math.Abs(posicao.y - redacao.y) <= 1.5f;

        internal static bool PericiaDaPraia(CostaCampaign.Node no, CostaCampaign.Stage etapa) =>
            no?.id == CostaCampaignDefinition.MareDeTinta && etapa?.anchor == "praia" &&
            etapa.type == CostaCampaign.StageType.LootCollect;

        // As duas caixas ficam na primeira faixa de areia caminhável. O cliente só
        // pede "usar": contagem de faixas e veredito são derivados da pose do host.
        internal static Vector3 CaixaDaPraia(Vector3 centro, int faixas) =>
            centro + new Vector3(.65f, 0f, faixas == 1 ? -2.1f : 2.1f);

        internal static int FaixasAoAlcance(Vector3 jogador, Vector3 centro)
        {
            if (!Point(jogador) || Math.Abs(jogador.y - centro.y) > 1.5f) return 0;
            for (int faixas = 1; faixas <= 2; ++faixas)
                if (CostaJobs.Near(jogador, CaixaDaPraia(centro, faixas), 1.65f)) return faixas;
            return 0; // Um único marcador de GPS, duas zonas de uso que não se sobrepõem.
        }

        // Mesma trajetória no relógio da etapa do host, na réplica e no solo.
        // O cais antigo fica do outro lado do paredão: procure no passeio.
        internal static readonly Vector3 AreaDeBuscaDoDesfile = new(45.5f, .08f, 286f);
        internal const float DuracaoDoDesfile = 55f;

        internal static Vector3 CarroAlegoricoDoDesfile(float tempo) =>
            new(42f, .08f, 272f + 26f * Math.Min(1f, Math.Max(0f, tempo) / DuracaoDoDesfile));

        internal static readonly Vector3 FimDoPercursoDoMensageiro = new(45.5f, .08f, 295f);

        internal static Vector3 Mensageiro(float tempo)
        {
            var fim = FimDoPercursoDoMensageiro;
            fim.z = Math.Min(fim.z, 278f + Math.Max(0f, tempo) * 3f);
            return fim;
        }

        // O portão é um trecho de condução, não uma posição de chegada. A primeira
        // observação já dentro da marca (reconexão, retomada etc.) não comprova passagem.
        internal static bool CruzouPortao(ref CostaPassagemDeCarro leitura, ref bool fora,
            CostaCampaign.Stage etapa, Vector3 ponto, int carro, float velocidade, Vector3 alvo,
            Action<int> escalar = null) =>
            CruzouPortao(ref leitura, ref fora, etapa, ponto, carro, velocidade, alvo, escalar == null ? null : Avisar, escalar);

        private static readonly Action<Action<int>, int> Avisar = (acao, estrelas) => acao?.Invoke(estrelas);

        private static bool CruzouPortao<T>(ref CostaPassagemDeCarro leitura, ref bool fora,
            CostaCampaign.Stage etapa, Vector3 ponto, int carro, float velocidade, Vector3 alvo,
            Action<T, int> escalar, T contexto)
        {
            if (carro < 0 || carro != etapa.vehicleId || !float.IsFinite(velocidade) || velocidade < 0f ||
                !Point(ponto) || Math.Abs(ponto.y - alvo.y) > 1.5f)
            {
                leitura = default;
                fora = false;
                return false;
            }
            Vector3? outra = CostaCampaign.TryPoint(etapa.transfer, out var alternativa) ? alternativa : null;
            if (!fora)
            {
                leitura = default;
                fora = !leitura.Observar(ponto, carro, alvo, outra);
                return false;
            }
            if (!leitura.Observar(ponto, carro, alvo, outra)) return false;
            fora = false;
            // A leitura é feita ao cruzar: não vale entrar rápido e só frear
            // dentro da marca. É preciso sair e fazer outra passagem.
            bool exigirLimite = etapa.limiteDeLeituraKmh > 0 &&
                (etapa.alertaPortaoAlternativo == 0 || leitura.CruzouPrincipal);
            if (velocidade < .8f || (exigirLimite && velocidade > etapa.limiteDeLeituraKmh / 3.6f))
                return false;
            if (leitura.CruzouPrincipal && etapa.alertaPortaoPrincipal > 0)
                escalar?.Invoke(contexto, etapa.alertaPortaoPrincipal);
            else if (!leitura.CruzouPrincipal && etapa.alertaPortaoAlternativo > 0)
                escalar?.Invoke(contexto, etapa.alertaPortaoAlternativo);
            return true;
        }

        internal static bool Valid(State state, CostaCampaign.Node node)
        {
            int total = node?.stages?.Length ?? 0;
            if (state == null || node == null || state.version != Version || state.edicao is < 0 or > 3 || state.node != node.id ||
                !Guid.TryParseExact(state.runId, "N", out _) || state.revision <= 0 || state.stage < 0 || state.stage > total ||
                state.targetVehicle != RequiredVehicle(node) || !float.IsFinite(state.elapsed) || state.elapsed < 0f || state.deadlineUtc < 0 ||
                (int)state.outcome < (int)Outcome.Active || (int)state.outcome > (int)Outcome.Abandoned ||
                (state.outcome == Outcome.Ready) != (state.stage == total) || state.guards == null || state.guards.Length > 8 ||
                state.guards.Length > 0 && (state.stage >= total || node.stages[state.stage].type != CostaCampaign.StageType.CombatEliminate)
                || state.temTestemunha && (state.stage >= total || !node.stages[state.stage].escoltarTestemunha || !Point(state.testemunha))
                || state.aliadoEmCena.sqrMagnitude != 0f && (state.stage >= total || !Point(state.aliadoEmCena) ||
                    string.IsNullOrEmpty(node.stages[state.stage].protegido) ||
                    !CostaCampaign.StagePoint(node, node.stages[state.stage], out var marco) ||
                    (state.aliadoEmCena - marco).sqrMagnitude > 3f * 3f)
                || state.resgatado is < 0 or > 2 || state.resgatado != 0 && (node.id != "cl2_12" || state.stage < 1)
                || !float.IsFinite(state.tempoLongeDoCombate) || state.tempoLongeDoCombate < 0f)
                return false;
            for (int i = 0; i < state.guards.Length; i++)
            {
                var guard = state.guards[i];
                if (guard == null || guard.id != i || guard.health < 0 || guard.health > (guard.boss ? 245 : 70) ||
                    !Point(guard.position) || !float.IsFinite(guard.yaw)) return false;
            }
            return true;
        }

        // Slots legados podem desserializar a execução ausente como um objeto vazio.
        private static bool MarcoSemExecucao(State execucao) =>
            execucao == null || string.IsNullOrEmpty(execucao.node) && string.IsNullOrEmpty(execucao.runId) &&
                execucao.version <= Version && execucao.edicao <= 1 && execucao.stage == 0 &&
                execucao.outcome == Outcome.Active && (execucao.guards?.Length ?? 0) == 0;

        internal static int EtapaDoMarco(CostaCampaign.Node node, State estado)
        {
            if (node == null) return -1;
            if (MarcoSemExecucao(estado)) return 0;
            var salvo = AtualizarEtapas(estado, node);
            return Valid(salvo, node) ? salvo.stage : -1;
        }

        // Não importa o prazo do host nem reproduz uma tela de falha ao abrir um
        // slot. Recomece só a etapa interrompida, sem alterar o registro original.
        internal static State RetomadaSolo(CostaCampaign.Node node, State gravado)
        {
            var salvo = AtualizarEtapas(gravado, node);
            if (!Valid(salvo, node)) return null;
            if (salvo.outcome == Outcome.Ready) return salvo;
            var etapa = node.stages[salvo.stage];
            if (salvo.outcome == Outcome.Active && !salvo.savePending && salvo.deadlineUtc == 0 &&
                (etapa.timeLimit <= 0f || salvo.elapsed < etapa.timeLimit))
                return salvo;
            return new State
            {
                node = node.id, runId = Guid.NewGuid().ToString("N"), edicao = Edicao(node),
                stage = salvo.stage, targetVehicle = RequiredVehicle(node), outcome = Outcome.Active,
                resgatado = salvo.resgatado
            };
        }

        // Só a transição no próprio quadro pode guardar o início de uma fuga:
        // ao restaurar, a perseguição ainda precisa nascer e ser despistada.
        internal static bool PodeAutossalvarEtapa(CostaCampaign.Node node, State state, State anterior,
            bool fronteira = false)
        {
            if (state == null || state.stage <= 0 || state.outcome != Outcome.Active ||
                state.guards == null || state.guards.Length != 0 || state.elapsed > 4f || state.savePending ||
                state.escapeStarted || state.sawWanted || state.deadlineUtc != 0 || !Valid(state, node))
                return false;
            if (anterior != null && anterior.node == node.id)
            {
                if (anterior.version > Version || anterior.edicao > Edicao(node)) return false;
                var anteriorAtual = AtualizarEtapas(anterior, node);
                if (Valid(anteriorAtual, node) && (anteriorAtual.outcome == Outcome.Ready ||
                    anteriorAtual.outcome == Outcome.Active && (anteriorAtual.stage > state.stage ||
                        anteriorAtual.stage == state.stage && !(EtapaDeResgate(state.node, state.stage) &&
                            anteriorAtual.resgatado == 0 && state.resgatado > 0))))
                    return false;
            }
            var etapa = node.stages[state.stage];
            if (etapa.type == CostaCampaign.StageType.EscapePolice)
                return fronteira && state.elapsed == 0f && node.id.StartsWith("cl2_", StringComparison.Ordinal);
            return etapa.type != CostaCampaign.StageType.PortSwitch;
        }

        internal static bool Point(Vector3 point) => float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z) &&
            point.x is > -700f and < 700f && point.y is > -3f and < 140f && point.z is > -300f and < 1060f;

        internal bool Matches(string runId, int revision, int stage) =>
            Data.runId == runId && Data.revision == revision && Data.stage == stage;
        internal void Saved() => Dirty = false;
        private void Changed() { Data.revision++; Dirty = true; }

        // Invalida comandos já em trânsito ao mudar de escopo pessoal ↔ esquadrão.
        // Não reinicia prazo, inimigos, perseguição ou progresso.
        internal void MudarEscopo()
        {
            Data.runId = Guid.NewGuid().ToString("N");
            passagem = default;
            armado = false;
            Changed();
        }

        internal void FinishStage()
        {
            if (Data.outcome != Outcome.Active) return;
            Data.stage++;
            Data.elapsed = 0f;
            Data.deadlineUtc = 0;
            nextSpawn = 0f; spawnAttempts = 0;
            passagem = default; armado = false;
            Data.escapeStarted = Data.sawWanted = false;
            Data.temTestemunha = false;
            Data.testemunha = default;
            Data.tempoLongeDoCombate = 0f;
            Data.guards = Array.Empty<GuardState>();
            Array.Clear(aim, 0, aim.Length);
            if (Data.stage >= (node.stages?.Length ?? 0)) Data.outcome = Outcome.Ready;
            Changed();
        }

        internal void Fail(bool abandon = false)
        {
            if (Data.outcome != Outcome.Active) return;
            Data.outcome = abandon ? Outcome.Abandoned : Outcome.Failed;
            Changed();
        }

        internal bool Retry()
        {
            if (Data.outcome is not (Outcome.Failed or Outcome.Abandoned)) return false;
            Data.runId = Guid.NewGuid().ToString("N");
            Data.outcome = Outcome.Active;
            Data.elapsed = 0f;
            Data.deadlineUtc = 0;
            nextSpawn = 0f; spawnAttempts = 0;
            passagem = default; armado = false;
            Data.escapeStarted = Data.sawWanted = false;
            Data.temTestemunha = false;
            Data.testemunha = default;
            Data.tempoLongeDoCombate = 0f;
            Data.guards = Array.Empty<GuardState>();
            Array.Clear(aim, 0, aim.Length);
            Changed();
            return true;
        }

        internal void Step(Observation actor, CostaCampaign.Progress progress, float dt, bool use,
            Func<Vector3, Vector3?> spawn, Func<Vector3, Vector3, bool> visible, Action<int> escalate,
            bool escoltaConcluida = false, Vector3? comboio = null, Func<Vector3, Vector3, float, Vector3> moverTestemunha = null) =>
            StepComContexto(actor, progress, dt, use, spawn, visible, escalate == null ? null : Avisar, escalate,
                escoltaConcluida, comboio, moverTestemunha);

        // O ator da equipe pode mudar a cada passo. Passá-lo por valor mantém o
        // alerta síncrono na etapa de origem sem capturar nem reter uma conexão.
        internal void StepComContexto<T>(Observation actor, CostaCampaign.Progress progress, float dt, bool use,
            Func<Vector3, Vector3?> spawn, Func<Vector3, Vector3, bool> visible, Action<T, int> escalate, T contexto,
            bool escoltaConcluida, Vector3? comboio, Func<Vector3, Vector3, float, Vector3> moverTestemunha)
        {
            DamageTaken = 0;
            if (Data.outcome != Outcome.Active || !float.IsFinite(dt) || dt < 0f || !Point(actor.Position)) return;
            if (actor.Health <= 0) { Fail(); return; }
            if (!actor.CanAct) return; // Pausa por desconexão/menu; não renova execução ou objetivos.
            var stages = node.stages ?? Array.Empty<CostaCampaign.Stage>();
            if (Data.stage >= stages.Length) return;
            var stage = stages[Data.stage];
            if (!Habilitada(node, stage, progress)) { FinishStage(); return; }
            if (!CostaCampaign.StagePoint(node, stage, out Vector3 anchor)) { Fail(); return; }
            // O resgate começa ao chegar ao galpão, não enquanto a conta explora a sala.
            if (node.id == "cl2_03" && stage.timeLimit > 0f && Data.deadlineUtc == 0 &&
                Data.elapsed == 0f && !CostaJobs.Near(actor.Position, anchor, 68f)) return;
            Data.elapsed += dt;
            if (stage.timeLimit > 0f)
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (Data.deadlineUtc == 0)
                {
                    Data.deadlineUtc = now + (long)Math.Ceiling(Math.Max(0f, stage.timeLimit - Data.elapsed));
                    Changed();
                }
                if (Data.elapsed > stage.timeLimit || now >= Data.deadlineUtc) { Fail(); return; }
            }
            bool interceptar = node.id == "cl2_10" && Data.stage <= 1;
            if (interceptar && comboio.HasValue) anchor = comboio.Value;
            bool mensageiro = stage.anchor == "cais_calado";
            if (mensageiro) anchor = Mensageiro(Data.elapsed);
            bool near = (!interceptar || comboio.HasValue) &&
                CostaJobs.Near(actor.Position, anchor, mensageiro ? 2.6f : interceptar && Data.stage == 0 ? 9f : 4.5f);
            if (node.id == "cl2_07" && CostaCampaign.TryPoint(stage.transfer, out var alternativa))
                near |= CostaJobs.Near(actor.Position, alternativa, 4.5f);
            if (node.id.StartsWith("cl2_", StringComparison.Ordinal))
            {
                near &= Math.Abs(actor.Position.y - anchor.y) <= 1.5f;
                if (node.id == "cl2_11" && stage.anchor == "lista_hotel")
                    near = PodeCopiarLista(actor.Position, anchor, actor.Vehicle < 0, actor.Agachado, actor.Wanted);
                if (stage.anchor == "fundos_hotel") near &= actor.Position.z > CostaCity.Hotel.z + 14.1f;
            }
            if (stage.escoltarTestemunha)
            {
                if (!Data.temTestemunha && CostaCampaign.TryPoint("enfermaria_hospital", out var inicio))
                {
                    Data.temTestemunha = true;
                    Data.testemunha = inicio;
                    Changed();
                }
                if (!Data.temTestemunha) return;
                Data.testemunha = PassoDaTestemunha(Data.testemunha, actor.Position, dt, moverTestemunha);
                if (near && actor.Vehicle < 0 && (Data.testemunha - anchor).sqrMagnitude <= 4f * 4f)
                    FinishStage();
                return;
            }

            switch (stage.type)
            {
                case CostaCampaign.StageType.ReachLocation:
                case CostaCampaign.StageType.KeyChoice:
                    if (near && actor.Vehicle < 0) FinishStage();
                    break;
                case CostaCampaign.StageType.LootCollect:
                case CostaCampaign.StageType.WorldContact:
                    if (RadioDoGrandeGolpe(node.id, Data.stage)) break;
                    if (near && actor.Vehicle < 0 && use)
                    {
                        if (PericiaDaPraia(node, stage))
                        {
                            int faixas = FaixasAoAlcance(actor.Position, anchor);
                            if (faixas == 0) break;
                            if (faixas == 2) { Fail(); break; }
                        }
                        FinishStage();
                    }
                    break;
                case CostaCampaign.StageType.DriveGate:
                    if (actor.TargetWrecked || Data.targetVehicle < 0) { Fail(); break; }
                    if (actor.Vehicle == stage.vehicleId && stage.wantedStars > 0 && !Data.escapeStarted)
                    {
                        Data.escapeStarted = true;
                        escalate?.Invoke(contexto, CostaCampaignConsequences.Wanted(node, stage, progress));
                        Changed();
                    }
                    if (CruzouPortao(ref passagem, ref armado, stage, actor.Position, actor.Vehicle, actor.Speed, anchor, escalate, contexto))
                        FinishStage();
                    break;
                case CostaCampaign.StageType.VehicleDelivery:
                    if (EtapaDeResgate(node.id, Data.stage) && Data.resgatado == 0)
                    {
                        int pessoa = use && actor.Vehicle < 0 ? PessoaAoAlcance(actor.Position) : 0;
                        if (pessoa != 0) { Data.resgatado = pessoa; Data.elapsed = 0f; Changed(); }
                        break;
                    }
                    if (Data.targetVehicle < 0 || actor.TargetWrecked) { Fail(); break; }
                    if (actor.Vehicle == Data.targetVehicle && stage.wantedStars > 0 && !Data.escapeStarted)
                    {
                        Data.escapeStarted = true;
                        escalate?.Invoke(contexto, CostaCampaignConsequences.Wanted(node, stage, progress));
                        Changed();
                    }
                    if (actor.Vehicle == Data.targetVehicle && actor.Speed is >= 0f and <= .8f && near &&
                        (escoltaConcluida || !EmbarqueDaHistoria(node.id, Data.stage, Data.resgatado, out _))) FinishStage();
                    break;
                case CostaCampaign.StageType.EscapePolice:
                    if (ConclusaoLimpaDaFuga(node, stage))
                    {
                        // Não dê estrelas só porque a etapa se chama fuga. Uma
                        // patrulha já ativa ainda precisa ser despistada.
                        if (ChegouLimpoAoFechamento(node, stage, actor.Position, actor.Vehicle < 0, actor.Wanted))
                            FinishStage();
                        break;
                    }
                    if (!Data.escapeStarted)
                    {
                        Data.escapeStarted = true;
                        escalate?.Invoke(contexto, CostaCampaignConsequences.Wanted(node, stage, progress));
                        Changed();
                    }
                    if (!Data.sawWanted && actor.Wanted > 0) { Data.sawWanted = true; Changed(); }
                    if (Data.sawWanted && actor.Wanted == 0) FinishStage();
                    break;
                case CostaCampaign.StageType.CombatEliminate:
                    if (Data.guards.Length == 0 && (actor.Position - anchor).sqrMagnitude < 68f * 68f && Data.elapsed >= nextSpawn)
                    {
                        Spawn(stage, anchor, progress, spawn, actor.Position);
                        if (Data.guards.Length == 0)
                        {
                            nextSpawn = Data.elapsed + .35f;
                            if (++spawnAttempts >= 8) { Fail(); break; }
                        }
                    }
                    if (Data.guards.Length > 0)
                    {
                        Data.tempoLongeDoCombate = (actor.Position - anchor).sqrMagnitude > 85f * 85f
                            ? Data.tempoLongeDoCombate + dt : 0f;
                        if (Data.tempoLongeDoCombate >= 5f && !Array.TrueForAll(Data.guards, guard => guard.health == 0))
                        { Fail(); break; }
                    }
                    if (use && PatamarDiscreto(node, stage, out Vector3 patamar) &&
                        EntradaDiscreta(actor.Position, patamar, actor.Vehicle < 0, actor.Agachado, actor.Wanted,
                            Data.guards.Length > 0, false) == EstadoFurtivo.Pronto)
                    {
                        bool avistado = false;
                        foreach (var guarda in Data.guards)
                            if (guarda.health > 0 && GuardaVePassagem(guarda.position, actor.Position, visible))
                            { avistado = true; break; }
                        if (!avistado) FinishStage();
                        break;
                    }
                    TickGuards(actor, dt, visible, progress);
                    if (Data.guards.Length > 0 && Array.TrueForAll(Data.guards, guard => guard.health == 0)) FinishStage();
                    break;
                case CostaCampaign.StageType.PortSwitch:
                    // Exclusivamente solo. Uma intenção remota nunca troca personagens por teleporte.
                    Fail();
                    break;
            }
        }

        internal static Vector3 PassoDaTestemunha(Vector3 atual, Vector3 jogador, float dt,
            Func<Vector3, Vector3, float, Vector3> mover)
        {
            Vector3 rumo = jogador - atual;
            if (dt <= 0f || rumo.sqrMagnitude <= 1.45f * 1.45f || rumo.sqrMagnitude > 32f * 32f)
                return atual;
            if (mover != null) return mover(atual, jogador, dt);
            float distancia = rumo.magnitude;
            return atual + rumo / distancia * Math.Min(distancia, dt * 4.4f);
        }

        private void Spawn(CostaCampaign.Stage stage, Vector3 anchor, CostaCampaign.Progress progress, Func<Vector3, Vector3?> spawn, Vector3 actor)
        {
            int count = CostaCampaignConsequences.GuardCount(node, stage, progress);
            bool boss = node.act is >= 2 and <= 4;
            for (int i = Data.stage + 1; i < node.stages.Length; i++)
                if (node.stages[i].type == CostaCampaign.StageType.CombatEliminate) boss = false;
            if (boss) count = Math.Max(3, count);
            var guards = new GuardState[count];
            for (int i = 0; i < count; i++)
            {
                Vector3? point = null;
                for (int attempt = 0; attempt < Offsets.Length * 2; attempt++)
                {
                    Vector3 candidate = anchor + Offsets[(i + attempt) % Offsets.Length] * (attempt >= Offsets.Length ? 1.5f : 1f);
                    var safe = spawn?.Invoke(candidate);
                    if (!safe.HasValue || !Point(safe.Value) || (safe.Value - actor).sqrMagnitude < 1.15f * 1.15f) continue;
                    bool separate = true;
                    for (int previous = 0; previous < i; previous++)
                        if ((safe.Value - guards[previous].position).sqrMagnitude < 1.12f * 1.12f) separate = false;
                    if (separate) { point = safe; break; }
                }
                if (!point.HasValue) return; // Não aceitar inimigo dentro de parede como prova.
                guards[i] = new GuardState { id = i, position = point.Value, boss = boss && i == 0, health = boss && i == 0 ? 245 : 70 };
            }
            Data.guards = guards;
            Changed();
        }

        private void TickGuards(Observation actor, float dt, Func<Vector3, Vector3, bool> visible, CostaCampaign.Progress progress)
        {
            float cadencia = CostaCampaignConsequences.FatorCadenciaGuardas(node, progress);
            for (int i = 0; i < Data.guards.Length; i++)
            {
                var guard = Data.guards[i];
                if (guard.health <= 0) continue;
                Vector3 delta = actor.Position - guard.position;
                guard.yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                if (delta.sqrMagnitude > 24f * 24f || visible?.Invoke(guard.position + Vector3.up * 1.3f,
                    actor.Position + Vector3.up * 1.1f) != true) { aim[i] = 0f; continue; }
                aim[i] += dt;
                if (aim[i] < (1.65f + .18f * i) * cadencia) continue;
                aim[i] = 0f;
                DamageTaken += 6;
                DamageSource = guard.position + Vector3.up;
            }
        }

        internal bool Hit(int guardId, int damage, out bool killed)
        {
            killed = false;
            if (Data.outcome != Outcome.Active || guardId < 0 || guardId >= Data.guards.Length || damage <= 0) return false;
            var guard = Data.guards[guardId];
            if (guard.health <= 0) return false;
            guard.health = Math.Max(0, guard.health - damage);
            killed = guard.health == 0;
            Changed();
            return true;
        }

        internal CostaCampaign.CompletionProof Proof(CostaCampaign.Progress progress) =>
            Ready && !Dirty && progress?.node == node.id ? new CostaCampaign.CompletionProof(progress, node.id, Data.resgatado) : null;
    }
}
