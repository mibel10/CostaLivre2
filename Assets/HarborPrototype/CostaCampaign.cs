using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed class CostaCampaign
    {
        public enum StageType { ReachLocation, CombatEliminate, VehicleDelivery, LootCollect, EscapePolice, KeyChoice, PortSwitch, WorldContact, CampaignActivity, DriveGate, Photograph }

        [Serializable] public sealed class Stage
        {
            public StageType type = StageType.ReachLocation;
            public string anchor, transfer;
            [NonSerialized] public bool inserida;
            public bool terminal, escoltarTestemunha;
            // Papel explícito do ator da etapa, não inferido do narrador, roupa ou nome de um pedestre.
            [NonSerialized] internal string protegido;
            public string en, pt;
            public string speaker, responseEn, responsePt, alternateSpeaker, alternateEn, alternatePt;
            public int alternateFlag, requiresAnyFlag;
            public int targetCount = 1;
            public int wantedStars;
            // Alerta adicional apenas quando o motorista cruza a saída vigiada.
            [NonSerialized] public int alertaPortaoPrincipal;
            // Alerta adicional quando o motorista escolhe a saída alternativa rápida/vigiada.
            [NonSerialized] public int alertaPortaoAlternativo;
            public float timeLimit;
            // Zero preserva a travessia livre dos demais portões.
            public int limiteDeLeituraKmh;
            // Índice estável da frota jogável, não o carro escolhido pelo cliente.
            public int vehicleId = -1;
            public string Title => L(en, pt);
        }

        [Serializable] internal sealed class Progress
        {
            public string node;
            public int flags;
            public int journalist, mechanic, inspector;
            public int stage;
            public string[] decisions = Array.Empty<string>();
            public int consequenceVersion;
            public CostaCampaignConsequences.Receipt[] consequences = Array.Empty<CostaCampaignConsequences.Receipt>();
            public CostaCampaignExecution.State execution;
            public long nextSupportUtc;

            internal Progress Copy() => (Progress)MemberwiseClone();
        }

        // Não é um DTO de rede. Só o executor solo ou a autoridade da sessão o produz.
        internal sealed class CompletionProof
        {
            private readonly Progress source;
            private readonly string node;
            private readonly int resgatado;
            internal CompletionProof(Progress source, string node, int resgatado = 0)
            { this.source = source; this.node = node; this.resgatado = resgatado; }
            internal bool Permite(int indice) => ResgatePermite(node, resgatado, indice);
            internal bool Matches(Progress current, string expected) => ReferenceEquals(source, current) && node == expected;
        }

        internal static bool ResgatePermite(string node, int resgatado, int indice) =>
            node != "cl2_12" || resgatado == 0 || indice == resgatado - 1;

        internal static Progress CopyProgress(Progress progress) => progress?.Copy();

        [Serializable] public sealed class Choice
        {
            public string id, en, pt, next, cinematic;
            public int needs, earns, journalist, mechanic, inspector, pay;
            public int needTrust, contact, excludes, bonusFlags, bonusPay;
            [Tooltip("Completa um objetivo no mesmo local. Exige uma flag exclusiva de recompensa.")]
            public bool optional;
            [Tooltip("Este percurso exige o executor local da campanha.")]
            public bool somenteLocal;
            public string Caption => L(en,pt);
        }

        [Serializable] public sealed class Node
        {
            public string id, anchor, en, pt, speaker, objective;
            public string cinematic;
            [Tooltip("Exige que o veículo chegue parado.")]
            public bool stoppedVehicle, soloOnly, etapasPorMarco, avancoAutomatico;
            public int edicaoEtapas;
            public ConditionalDialogue[] dialogue;
            public Stage[] stages;
            public int act, loot = -1, ending;
            public string Title => L(en,pt);
            public Choice[] choices;
        }

        [Serializable] public sealed class ConditionalDialogue
        {
            public int flags;
            [TextArea] public string en, pt;
        }

        private readonly Dictionary<string,Node> nodes = new(StringComparer.Ordinal);
        private readonly Dictionary<string,string> captions = new(StringComparer.Ordinal);
        private readonly Dictionary<string,Choice> escolhas = new(StringComparer.Ordinal);
        private readonly Dictionary<string,Node> donos = new(StringComparer.Ordinal);
        private readonly int flagsConhecidas, tetoJournalist, tetoMechanic, tetoInspector;
        private readonly string first;
        // Desvios de um capítulo que voltam à mesma rota. Não alteram a
        // numeração da campanha nem exigem migrar os saves de 16 capítulos.
        private readonly List<(Node Entrada, Choice Acesso, Node Missao)> desvios = new();
        internal IReadOnlyList<(Node Entrada, Choice Acesso, Node Missao)> Desvios => desvios;
        private bool Desvio(Node no)
        {
            foreach (var rota in desvios)
                if (rota.Missao == no) return true;
            return false;
        }
        internal const string InicioPorto = "porto_turno";
        internal const int RotaCooperativa = 1 << 20;
        internal const int RotaOficina = 1 << 21;
        internal const string InicioEpilogo = "calado_epilogo_cais";
        internal const int EpilogoRei = 1 << 24;
        internal const int EpilogoCostaLimpa = 1 << 25;
        internal const int EpilogoFantasma = 1 << 26;
        internal const int EpilogoConcluido = 1 << 27;
        internal static readonly Vector3 EntradaPorto = HarborBlockout.Cargo + new Vector3(-1f, 0f, -4f);

        internal CostaCampaign(string start, Node[] objectives)
        {
            if (string.IsNullOrWhiteSpace(start) || objectives == null || objectives.Length == 0)
                throw new ArgumentException("A campanha precisa de um nó inicial e objetivos.");
            first = start;
            foreach (Node node in objectives)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.id) || !nodes.TryAdd(node.id, node))
                    throw new ArgumentException("Nó de campanha inválido ou duplicado.");
                Stage[] stages = node.stages ?? Array.Empty<Stage>();
                for (int i = 0; i < stages.Length; i++)
                {
                    Stage stage = stages[i];
                    if (stage == null)
                        throw new ArgumentException("Etapa de campanha inválida em " + node.id + ".");
                    if (stage.limiteDeLeituraKmh != 0 &&
                        (stage.type != StageType.DriveGate || stage.limiteDeLeituraKmh < 3))
                        throw new ArgumentException("Limite de passagem inválido em " + node.id + ".");
                    if (stage.targetCount < 0 || stage.wantedStars < 0 || !float.IsFinite(stage.timeLimit) || stage.timeLimit < 0f)
                        throw new ArgumentException("Valores inválidos na etapa de campanha em " + node.id + ".");
                }
                if (node.ending != 0 && stages.Length > 0)
                    throw new ArgumentException("Nó final não pode ter etapas: " + node.id + ".");
                foreach (Choice choice in node.choices ?? Array.Empty<Choice>())
                {
                    if (choice == null || string.IsNullOrWhiteSpace(choice.id) || !captions.TryAdd(choice.id, choice.Caption))
                        throw new ArgumentException("Escolha de campanha inválida ou duplicada.");
                    escolhas.Add(choice.id, choice);
                    donos.Add(choice.id, node);
                }
            }
            foreach (Node node in objectives)
            {
                foreach (Stage stage in node.stages ?? Array.Empty<Stage>())
                    flagsConhecidas |= stage.requiresAnyFlag | stage.alternateFlag;
                foreach (ConditionalDialogue dialogo in node.dialogue ?? Array.Empty<ConditionalDialogue>())
                    if (dialogo != null)
                        flagsConhecidas |= dialogo.flags;
                foreach (Choice choice in node.choices ?? Array.Empty<Choice>())
                {
                    flagsConhecidas |= choice.earns | choice.needs | choice.excludes | choice.bonusFlags;
                    tetoJournalist += Math.Max(0, choice.journalist);
                    tetoMechanic += Math.Max(0, choice.mechanic);
                    tetoInspector += Math.Max(0, choice.inspector);
                }
            }
            // Flags sintéticas de IniciarEpilogo/IniciarPorto, mesmo fora do conteúdo autorado.
            flagsConhecidas |= EpilogoRei | EpilogoCostaLimpa | EpilogoFantasma | EpilogoConcluido |
                RotaCooperativa | RotaOficina;
            if (!nodes.ContainsKey(first))
                throw new ArgumentException("Nó inicial da campanha não existe.");
            foreach (Node node in objectives)
                foreach (Choice choice in node.choices ?? Array.Empty<Choice>())
                    if (string.IsNullOrWhiteSpace(choice.next) || !nodes.ContainsKey(choice.next))
                        throw new ArgumentException("Destino de campanha inexistente: " + choice.next);

            if (first == CostaCampaignDefinition.InicioLiberdade)
                foreach (var entrada in objectives)
                {
                    if (entrada.id.Length != 6 || !entrada.id.StartsWith("cl2_", StringComparison.Ordinal) ||
                        entrada.choices == null || entrada.choices.Length < 2) continue;
                    foreach (var acesso in entrada.choices)
                    {
                        Node destino = nodes[acesso.next];
                        // Finais e ramificações irreversíveis não são atividades extras.
                        if (acesso.optional || destino.ending != 0 || destino.stages?.Length is not > 0 ||
                            destino.id.Length <= 6 || !destino.id.StartsWith("cl2_", StringComparison.Ordinal) ||
                            destino.choices == null || Desvio(destino)) continue;
                        if (Array.Exists(destino.choices, volta => !volta.optional &&
                            Array.Exists(entrada.choices, direta => !direta.optional && direta.next == volta.next)))
                            desvios.Add((entrada, acesso, destino));
                    }
                }

            // Validação estrutural reversa: escolhas opcionais não podem fingir que uma
            // região sem saída tem conclusão. Rotas condicionais ainda são checadas em jogo.
            var comFinal = new HashSet<string>(StringComparer.Ordinal);
            foreach (Node node in objectives)
                if (node.ending != 0) comFinal.Add(node.id);
            for (bool mudou = true; mudou;)
            {
                mudou = false;
                foreach (Node node in objectives)
                    if (!comFinal.Contains(node.id) && Array.Exists(node.choices ?? Array.Empty<Choice>(),
                        choice => !choice.optional && comFinal.Contains(choice.next)))
                        mudou |= comFinal.Add(node.id);
            }
            foreach (Node node in objectives)
                if (!comFinal.Contains(node.id))
                    throw new ArgumentException("Não há caminho para um final a partir de: " + node.id);
        }

        // Diagnóstico de autoria e smoke test; não é executado ao abrir o jogo.
        internal (int estados, int finais, string bloqueio) AuditarEscolhas(int maximo = 100_000)
        {
            var ids = new Dictionary<(string, int, int, int, int), int>();
            var estados = new List<Progress>();
            var predecessores = new List<List<int>>();
            var finais = new List<int>();
            int Identificar(Progress p)
            {
                var chave = (p.node, p.flags, p.journalist, p.mechanic, p.inspector);
                if (ids.TryGetValue(chave, out int id)) return id;
                id = estados.Count;
                estados.Add(p);
                predecessores.Add(new List<int>());
                ids.Add(chave, id);
                return id;
            }
            Identificar(new Progress { node = first });
            for (int i = 0; i < estados.Count; i++)
            {
                if (estados.Count > maximo)
                    return (estados.Count, finais.Count, "Limite da auditoria; verifique ciclos de confiança ou flags.");
                Progress p = estados[i];
                Node no = nodes[p.node];
                if (no.ending != 0) { finais.Add(i); continue; }
                foreach (Choice escolha in no.choices ?? Array.Empty<Choice>())
                {
                    if (!Available(escolha, p)) continue;
                    Progress seguinte = Branch(p, escolha);
                    if (escolha.optional && seguinte.flags == p.flags && seguinte.node == p.node)
                        continue;
                    int destino = Identificar(seguinte);
                    if (destino != i) predecessores[destino].Add(i);
                }
            }
            var fila = new Queue<int>(finais);
            var chegaAoFinal = new bool[estados.Count];
            foreach (int fim in finais) chegaAoFinal[fim] = true;
            while (fila.Count > 0)
                foreach (int anterior in predecessores[fila.Dequeue()])
                    if (!chegaAoFinal[anterior])
                    {
                        chegaAoFinal[anterior] = true;
                        fila.Enqueue(anterior);
                    }
            for (int i = 0; i < estados.Count; i++)
                if (!chegaAoFinal[i])
                {
                    Progress p = estados[i];
                    return (estados.Count, finais.Count, $"{p.node}: flags={p.flags}, confiança={p.journalist}/{p.mechanic}/{p.inspector}");
                }
            return (estados.Count, finais.Count, null);
        }

        internal System.Collections.Generic.IEnumerable<Node> CompletedMissions(Progress progress, bool incluirOpcionais = true)
        {
            var completed = new HashSet<string>();
            foreach (string decision in progress?.decisions ?? Array.Empty<string>())
                if (decision != null && donos.TryGetValue(decision, out var node) &&
                    node.stages?.Length > 0 && (incluirOpcionais || !escolhas[decision].optional) && completed.Add(node.id))
                    yield return node;
        }

        // Quem já passou pela bifurcação antes do update pode jogar a rota
        // omitida sem reescrever o histórico, avançar a campanha ou receber prêmio.
        private int CorteDoDesvio(Progress origem, Node desvio)
        {
            if (origem?.decisions == null || string.IsNullOrEmpty(origem.node) || !nodes.ContainsKey(origem.node) ||
                Current(origem) == desvio || origem.consequenceVersion > CostaCampaignConsequences.Version)
                return -1;
            foreach (var rota in desvios)
            {
                if (rota.Missao != desvio || Current(origem) == rota.Entrada) continue;
                int corte = -1;
                for (int i = 0; i < origem.decisions.Length; i++)
                {
                    string id = origem.decisions[i];
                    if (id == null || !donos.TryGetValue(id, out var dono)) continue;
                    if (dono == desvio || id == rota.Acesso.id) return -1;
                    if (dono == rota.Entrada && !escolhas[id].optional) corte = i;
                }
                return corte;
            }
            return -1;
        }

        internal bool DecisaoDeHistoria(string id, out string texto)
        {
            texto = null;
            if (string.IsNullOrEmpty(id) || !donos.TryGetValue(id, out var dono) ||
                dono.choices.Length < 2 || escolhas[id].optional) return false;
            texto = escolhas[id].Caption;
            return true;
        }

        internal bool DesvioOmitido(Progress origem, Node desvio) => CorteDoDesvio(origem, desvio) >= 0;

        internal IEnumerable<(Node Missao, bool Extra)> ParaRepetir(Progress origem)
        {
            foreach (var rota in desvios)
                if (DesvioOmitido(origem, rota.Missao))
                    yield return (rota.Missao, true);
            foreach (var no in CompletedMissions(origem, incluirOpcionais: false))
                yield return (no, false);
        }

        // O replay precisa das pré-condições do capítulo, não das decisões
        // tomadas nele, dos recibos nem da execução atual do slot.
        internal Progress ParaReplay(Progress origem, string id)
        {
            if (origem?.decisions == null || id == null || !nodes.ContainsKey(id))
                return null;
            int corte = 0;
            foreach (string decisao in origem.decisions)
            {
                if (decisao != null && donos.TryGetValue(decisao, out var dono) && dono.id == id)
                {
                    string[] anteriores = new string[corte];
                    Array.Copy(origem.decisions, anteriores, corte);
                    Progress temporario = Validar(new Progress { node = id, decisions = anteriores });
                    return temporario.node == id ? temporario : null;
                }
                corte++;
            }

            // Reconstrua o passado até a bifurcação e substitua somente a
            // decisão de acesso em uma cópia. Um replay nunca ganha recibo.
            var missao = nodes[id];
            int indice = CorteDoDesvio(origem, missao);
            if (indice >= 0)
                foreach (var rota in desvios)
                    if (rota.Missao == missao)
                    {
                        var trilha = new string[indice + 1];
                        Array.Copy(origem.decisions, trilha, indice);
                        trilha[indice] = rota.Acesso.id;
                        var antes = ParaReplay(origem, rota.Entrada.id);
                        if (antes == null || !Available(rota.Acesso, antes)) return null;
                        return Validar(new Progress { node = id, decisions = trilha });
                    }
            return null;
        }

        internal string ResumoDoCapitulo(Progress progress)
        {
            Node atual = Current(progress);
            string ultima = null;
            // A ordem vem do save, não da lista de capítulos futuros.
            foreach (Node missao in CompletedMissions(progress, incluirOpcionais: false))
                ultima = missao.Title;
            string passado = ultima == null
                ? L("No mission completed yet.", "Nenhuma missão concluída ainda.")
                : L($"Last completed: {ultima}", $"Última concluída: {ultima}");
            string local = NomeDoMarco(atual.anchor);
            string objetivo = atual.ending != 0 ? atual.Title : L($"Next: {atual.Title}", $"Agora: {atual.Title}");
            string situacao = string.IsNullOrEmpty(local) ? atual.speaker :
                L($"Meet at {local} · {atual.speaker}", $"Encontro: {local} · {atual.speaker}");
            return $"{passado}\n{situacao}\n{objetivo}";
        }

        private static string NomeDoMarco(string marco) => marco switch
        {
            "cais" or "porto" or "porto_radio" or "porto_grade" or "porto_gerador" or "porto_patio" or "porto_estiva" =>
                L("Santa Luz quay", "Cais de Santa Luz"),
            "plaza" or "praca" => L("Santa Luz plaza", "Praça de Santa Luz"),
            "oficina" or "workshop" => L("workshop", "oficina"),
            "mirante" => L("the lookout", "mirante"),
            "hotel" or "lobby" => "Grand Hotel",
            "museum" or "museu" => L("the museum", "museu"),
            "ponte" => L("the bridge", "ponte"),
            "press" => L("the press office", "imprensa"),
            "safehouse" => L("the safehouse", "esconderijo"),
            "beco" => L("the alley", "beco"),
            "vice" => "Costa Rosa",
            "marina" => L("the marina", "marina"),
            "favela" => L("the hill", "morro"),
            "rodovia" => L("the highway", "rodovia"),
            _ => ""
        };

        internal int PorcentagemPrincipal(Progress progress)
        {
            Node atual = Current(progress);
            if (atual.ending != 0 || atual.soloOnly)
                return 100;

            var concluidas = new HashSet<string>(StringComparer.Ordinal);
            foreach (string escolha in progress?.decisions ?? Array.Empty<string>())
                foreach (Node node in nodes.Values)
                    if (node != atual && !node.soloOnly && !Desvio(node) && node.stages?.Length > 0 && node.choices != null &&
                        Array.Exists(node.choices, opcao => opcao.id == escolha && !opcao.optional))
                        concluidas.Add(node.id);

            int restantes = MissoesAteOFinal(atual, new HashSet<string>(StringComparer.Ordinal), new Dictionary<string, int>(StringComparer.Ordinal));
            return Mathf.FloorToInt(100f * concluidas.Count / Math.Max(1, concluidas.Count + restantes));
        }

        private int MissoesAteOFinal(Node node, HashSet<string> visitados, Dictionary<string, int> contagens)
        {
            if (contagens.TryGetValue(node.id, out int salvo))
                return salvo;
            if (node.ending != 0 || node.soloOnly || !visitados.Add(node.id))
                return 0;
            int restantes = 0;
            foreach (Choice escolha in node.choices ?? Array.Empty<Choice>())
                if (!escolha.optional)
                    restantes = Math.Max(restantes, MissoesAteOFinal(nodes[escolha.next], visitados, contagens));
            visitados.Remove(node.id);
            return contagens[node.id] = (node.stages?.Length > 0 && !Desvio(node) ? 1 : 0) + restantes;
        }

        // Save corrompido ou legado é corrigido no lugar, nunca rejeitado por campo fora do
        // intervalo: nó desconhecido sem execução válida volta ao início com tudo zerado.
        internal Progress Validar(Progress progress)
        {
            if (progress == null)
                return null;
            bool recuperado = false;
            if (progress.node == null || !nodes.TryGetValue(progress.node, out Node node))
            {
                // Sem checkpoint aqui: a execução salva ainda aponta o nó em curso.
                if (progress.execution?.node != null && nodes.TryGetValue(progress.execution.node, out node))
                {
                    progress.node = node.id;
                    recuperado = true;
                }
                else
                {
                    Reiniciar(progress);
                    return progress;
                }
            }

            string[] decisoes = progress.decisions ?? Array.Empty<string>();
            bool filtrarDecisoes = progress.decisions == null;
            for (int i = 0; i < decisoes.Length; i++)
            {
                string id = decisoes[i];
                if (id == null || !escolhas.TryGetValue(id, out Choice escolha) ||
                    Array.IndexOf(decisoes, id, 0, i) >= 0 ||
                    recuperado && !escolha.optional && donos[id] == node)
                    filtrarDecisoes = true;
            }
            if (filtrarDecisoes)
            {
                var mantidas = new List<string>(decisoes.Length);
                foreach (string id in decisoes)
                {
                    if (id == null || !escolhas.TryGetValue(id, out Choice escolha) || mantidas.Contains(id) ||
                        recuperado && !escolha.optional && donos[id] == node)
                        continue;
                    mantidas.Add(id);
                }
                decisoes = mantidas.ToArray();
                progress.decisions = decisoes;
            }

            // Flags e confiança derivam do histórico (Branch é o único escritor): recompor
            // apaga bits desconhecidos e repara campo perdido sem mudar save válido.
            int flags = first == CostaCampaignDefinition.InicioLiberdade ? 0 : progress.flags & flagsConhecidas;
            int journalist = 0, mechanic = 0, inspector = 0;
            foreach (string id in decisoes)
            {
                Choice escolha = escolhas[id];
                flags |= escolha.earns;
                journalist += escolha.journalist;
                mechanic += escolha.mechanic;
                inspector += escolha.inspector;
            }
            int flagsAnteriores = progress.flags;
            progress.flags = flags;
            progress.journalist = Math.Clamp(journalist, 0, tetoJournalist);
            progress.mechanic = Math.Clamp(mechanic, 0, tetoMechanic);
            progress.inspector = Math.Clamp(inspector, 0, tetoInspector);

            if (node.id.StartsWith("calado_epilogo_", StringComparison.Ordinal))
            {
                string final = CostaCampaignConsequences.FinalConfirmado(progress, legado: flagsAnteriores);
                int desfecho = final switch
                {
                    "cl2_imperio" => EpilogoRei,
                    "cl2_liberdade" => EpilogoCostaLimpa,
                    "cl2_queda" => EpilogoFantasma,
                    _ => 0
                };
                if (desfecho == 0)
                {
                    // Catálogos legados ainda podem usar outros IDs de final.
                    foreach (string id in decisoes)
                        if (nodes.TryGetValue(escolhas[id].next, out Node destino) && destino.ending is >= 1 and <= 3)
                        {
                            desfecho = destino.ending switch { 1 => EpilogoRei, 2 => EpilogoCostaLimpa, _ => EpilogoFantasma };
                            break;
                        }
                }
                if (desfecho == 0)
                {
                    Reiniciar(progress);
                    return progress;
                }
                progress.flags = flags & ~(EpilogoRei | EpilogoCostaLimpa | EpilogoFantasma) | desfecho;
            }

            var adaptada = CostaCampaignExecution.AtualizarEtapas(progress.execution, node);
            if (adaptada != progress.execution)
            {
                progress.execution = adaptada;
                progress.stage = adaptada?.stage ?? 0;
            }
            progress.stage = Math.Clamp(progress.stage, 0, node.stages?.Length ?? 0);
            if (progress.nextSupportUtc < 0)
                progress.nextSupportUtc = 0;
            if (progress.consequenceVersion < 0)
                progress.consequenceVersion = 0;
            if (progress.execution != null && !CostaCampaignExecution.Valid(progress.execution, node))
                progress.execution = null;

            var recibos = progress.consequences ?? Array.Empty<CostaCampaignConsequences.Receipt>();
            bool filtrarRecibos = progress.consequences == null || filtrarDecisoes;
            for (int i = 0; !filtrarRecibos && i < recibos.Length; i++)
            {
                var recibo = recibos[i];
                if (recibo?.id == null || recibo.choice == null || recibo.reward < 0 ||
                    Array.IndexOf(decisoes, recibo.choice) < 0 ||
                    Array.Exists(recibos, outro => outro != null && outro != recibo && outro.id == recibo.id))
                    filtrarRecibos = true;
            }
            if (filtrarRecibos)
            {
                var mantidos = new List<CostaCampaignConsequences.Receipt>(recibos.Length);
                foreach (var recibo in recibos)
                {
                    if (recibo?.id == null || recibo.choice == null || recibo.reward < 0 ||
                        Array.IndexOf(decisoes, recibo.choice) < 0 ||
                        mantidos.Exists(outro => outro.id == recibo.id))
                        continue;
                    mantidos.Add(recibo);
                }
                progress.consequences = mantidos.ToArray();
            }
            return progress;
        }

        private void Reiniciar(Progress progress)
        {
            progress.node = first;
            progress.flags = 0;
            progress.journalist = progress.mechanic = progress.inspector = 0;
            progress.stage = 0;
            progress.decisions = Array.Empty<string>();
            progress.consequenceVersion = 0;
            progress.consequences = Array.Empty<CostaCampaignConsequences.Receipt>();
            progress.execution = null;
            progress.nextSupportUtc = 0;
        }

        // Executar na entrada do slot ou do pacote, nunca durante desenho do HUD/GPS.
        // A normalização só troca referências na cópia. Não reescrever capítulos de outra
        // versão usando o primeiro nó ou um catálogo que não os conhece.
        internal Progress PrepararProgresso(Progress original)
        {
            if (original == null || original.consequenceVersion > CostaCampaignConsequences.Version ||
                !string.IsNullOrEmpty(original.node) && !nodes.ContainsKey(original.node))
                return original;
            var copia = original.Copy();
            Validar(copia);
            if (!string.IsNullOrEmpty(original.node) && copia.node != original.node)
                return original;
            return copia;
        }

        internal Node Current(Progress progress)
        {
            return progress?.node != null && nodes.TryGetValue(progress.node, out Node node) ? node : nodes[first];
        }

        internal Node DesfechoRegistrado(Progress progress)
        {
            string id = CostaCampaignConsequences.FinalConfirmado(progress);
            return id != null && nodes.TryGetValue(id, out Node final) && final.ending != 0 ? final : null;
        }

        internal bool PodeIniciarPorto(Progress progress)
        {
            Node node = Current(progress);
            return nodes.ContainsKey(InicioPorto) && node.ending != 0 && !node.soloOnly &&
                !CostaMareDeVirada.Pertence(node.id);
        }

        internal bool IniciarPorto(CostaLedger ledger, CostaLedger.Account account, CostaCheckpoint snapshot)
        {
            Progress old = account.campaign;
            if (!PodeIniciarPorto(old) || snapshot == null || !snapshot.Valid(old.node) ||
                !CostaJobs.Near(snapshot.position, EntradaPorto, 4.2f) || snapshot.vehicle >= 0)
                return false;
            var next = Branch(old, new Choice { next = InicioPorto });
            snapshot.node = InicioPorto;
            snapshot.atObjective = false;
            snapshot.execution = null;
            return ledger.SaveCampaign(account, old.node, 0, next, 0, snapshot);
        }

        internal bool PodeIniciarEpilogo(Progress progress)
        {
            Node atual = Current(progress);
            return progress != null && atual.ending is >= 1 and <= 3 && !atual.soloOnly &&
                (progress.flags & EpilogoConcluido) == 0 && nodes.ContainsKey(InicioEpilogo);
        }

        internal bool IniciarEpilogo(CostaLedger ledger, CostaLedger.Account conta, CostaCheckpoint snapshot)
        {
            Progress anterior = conta.campaign;
            if (!PodeIniciarEpilogo(anterior) || snapshot == null || !snapshot.Valid(anterior.node))
                return false;
            int desfecho = Current(anterior).ending switch
            {
                1 => EpilogoRei,
                2 => EpilogoCostaLimpa,
                _ => EpilogoFantasma
            };
            var proximo = Branch(anterior, new Choice { next = InicioEpilogo, earns = desfecho });
            snapshot.node = InicioEpilogo;
            snapshot.atObjective = false;
            snapshot.execution = null;
            return ledger.SaveCampaign(conta, anterior.node, 0, proximo, 0, snapshot);
        }

        private static Progress Branch(Progress old, Choice choice) => new()
        {
            node = choice?.next,
            flags = (old?.flags ?? 0) | (choice?.earns ?? 0),
            journalist = (old?.journalist ?? 0) + (choice?.journalist ?? 0),
            mechanic = (old?.mechanic ?? 0) + (choice?.mechanic ?? 0),
            inspector = (old?.inspector ?? 0) + (choice?.inspector ?? 0),
            stage = 0,
            decisions = old?.decisions ?? Array.Empty<string>(),
            consequenceVersion = old?.consequenceVersion ?? 0,
            consequences = old?.consequences ?? Array.Empty<CostaCampaignConsequences.Receipt>(),
            nextSupportUtc = old?.nextSupportUtc ?? 0
        };

        internal static CostaCampaign Load(bool mareDeVirada = false) =>
            CostaCampaignDefinition.PrecoDaLiberdade();

        internal string Caption(string id) => id != null && captions.TryGetValue(id,out string caption) ? caption : id;

        internal static bool Available(Choice choice,Progress progress, bool online = false)
        {
            if (choice == null || online && choice.somenteLocal)
                return false;
            if (CostaCampaignConsequences.Desfecho(choice.id, progress) is bool liberado)
                return liberado;
            int flags = progress?.flags ?? 0;
            int trust = choice.contact switch
            {
                0 => progress?.journalist ?? 0,
                1 => progress?.mechanic ?? 0,
                _ => progress?.inspector ?? 0
            };
            return (flags & choice.needs) == choice.needs && (flags & choice.excludes) == 0 &&
                (!choice.optional || (flags & choice.earns) == 0) && trust >= choice.needTrust;
        }

        internal static string Dialogue(Node node, Progress progress)
        {
            if (node?.dialogue != null)
            {
                int flags = progress?.flags ?? 0;
                foreach (ConditionalDialogue dialogue in node.dialogue)
                    if (dialogue != null && (flags & dialogue.flags) == dialogue.flags)
                        return L(dialogue.en, dialogue.pt);
            }
            return node?.Title ?? "";
        }

        internal static bool ChoicePoint(Node node, out Vector3 point)
        {
            string anchor = node?.anchor;
            // A última âncora autorada também é o lugar da decisão após a fuga.
            if (node?.stages != null)
                for (int i = node.stages.Length - 1; i >= 0; i--)
                    if (TryPoint(node.stages[i]?.anchor, out point))
                        return true;
            return TryPoint(anchor, out point);
        }

        internal static bool StagePoint(Node node, Stage stage, out Vector3 point) =>
            TryPoint(stage?.anchor, out point) || TryPoint(node?.anchor, out point);

        internal bool Checkpoint(Progress progress,Vector3 position,bool driving,CostaBag bag,float vehicleSpeed = 0)
        {
            Node node = Current(progress);
            if (node == null || node.ending != 0 || !ChoicePoint(node, out Vector3 point)
                || !float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z)
                || !float.IsFinite(vehicleSpeed) || vehicleSpeed < 0f)
                return false;
            if (Mathf.Abs(position.y - point.y) > 1.2f || (position - point).sqrMagnitude > 4.2f * 4.2f)
                return false;
            if (node.objective == "vehicle" && (!driving || node.stoppedVehicle && vehicleSpeed > .8f)
                || node.objective != "vehicle" && driving)
                return false;
            if (node.objective != "loot")
                return true;
            if (bag == null || bag.Count <= 0 || bag.Amounts == null)
                return false;
            return node.loot < 0 || node.loot < bag.Amounts.Length && bag.Amounts[node.loot] > 0;
        }

        internal bool TryAdvance(CostaLedger ledger,CostaLedger.Account account, int index, string checkpoint, int serial,
            Vector3 position,bool driving,CostaBag bag,float vehicleSpeed = 0, CostaCheckpoint snapshot = null,
            CompletionProof proof = null, bool automatico = false)
        {
            if (ledger == null || account == null || string.IsNullOrEmpty(checkpoint) || serial < 0)
                return false;
            Progress source = account.campaign;
            if (source != null && (source.consequenceVersion > CostaCampaignConsequences.Version ||
                !string.IsNullOrEmpty(source.node) && !nodes.ContainsKey(source.node)))
                return false;
            Progress old = PrepararProgresso(source) ?? new Progress();
            Node node = Current(old);
            Choice[] choices = node?.choices;
            if (node == null || node.ending != 0 || choices == null || index < 0 || index >= choices.Length
                || !string.Equals(checkpoint, node.id, StringComparison.Ordinal))
                return false;
            if (node.soloOnly && snapshot == null)
                return false;
            if (node.stages?.Length > 0 && (proof == null || !proof.Matches(account.campaign, node.id) || !proof.Permite(index)))
                return false;
            if (old.consequenceVersion > CostaCampaignConsequences.Version)
                return false; // Não regravar silenciosamente decisões de uma versão futura.
            Choice choice = choices[index];
            if (choice == null || string.IsNullOrWhiteSpace(choice.next) || !nodes.ContainsKey(choice.next))
                return false;
            // O histórico é permanente: retry/replay nunca aplica outra vez a mesma decisão.
            if (Array.IndexOf(old.decisions ?? Array.Empty<string>(), choice.id) >= 0 ||
                first == CostaCampaignDefinition.InicioLiberdade &&
                Array.Exists(old.decisions ?? Array.Empty<string>(), id => donos.TryGetValue(id, out var dono) && dono == node))
                return false;
            if (automatico)
            {
                if (!node.avancoAutomatico || index != 0 || proof == null || !proof.Matches(account.campaign, node.id))
                    return false;
            }
            else if (!Checkpoint(old, position, driving, bag, vehicleSpeed) || !Available(choice, old, online: snapshot == null))
                return false;
            if (snapshot != null && !snapshot.Valid(old.node ?? node.id))
                return false;
            string[] prior = old.decisions ?? Array.Empty<string>();
            string[] trail = new string[prior.Length + 1];
            Array.Copy(prior, 0, trail, 0, prior.Length);
            trail[prior.Length] = choice.id;
            Progress progress = Branch(old, choice);
            progress.decisions = trail;
            if (choice.optional)
            {
                progress.stage = old.stage;
                progress.execution = old.execution;
            }
            if (progress.node == null || !nodes.ContainsKey(progress.node))
                return false;
            if (snapshot != null)
            {
                snapshot = snapshot.CopiarParaGravacao();
                snapshot.node = progress.node;
                snapshot.atObjective = choice.optional;
                snapshot.operacaoSalva = false;
                snapshot.segundaFrente = false;
                snapshot.execution = choice.optional ? snapshot.execution : null;
            }
            int bonus = choice.bonusFlags != 0 && (old.flags & choice.bonusFlags) == choice.bonusFlags
                ? Math.Max(0, choice.bonusPay) : 0;
            long totalReward = (long)Math.Max(0, choice.pay) + bonus;
            if (totalReward > int.MaxValue) return false;
            int reward = (int)totalReward;
            CostaCampaignConsequences.Record(progress, node.id, choice, reward);
            return ledger.SaveCampaign(account, account.campaign?.node, serial, progress, reward, snapshot);
        }


        internal static bool EmbarqueDaHistoria(string id, out Vector3 ponto)
        {
            ponto = id switch
            {
                "cl2_01" => new Vector3(20.8f, 0, 44),
                "cl2_03" => new Vector3(-27, 0, 153),
                "cl2_12" => new Vector3(-3, 0, 5.5f),
                _ => default
            };
            return ponto.sqrMagnitude > 0f;
        }

        internal static bool TryPoint(string anchor,out Vector3 point)
        {
            if (anchor != null && anchor.StartsWith("mare_", StringComparison.Ordinal))
                return CostaMareDeVirada.TryPoint(anchor, out point);

            point = anchor switch
            {
                "curva_taxi" => new(18,0,76),
                "curva_oficina" => new(-30,0,123),
                "curva_pier" => new(18,0,29),
                "saida_santa_luz" => new(CostaCity.HighwayX,0,187),
                "divisa_vice" => new(CostaCity.HighwayX,0,CostaCity.Districts[2].Center - 54f),
                "orla_calado" => new(45f,.08f,273f),
                "cais_calado" => CostaCampaignExecution.FimDoPercursoDoMensageiro,
                "desvio_oeste" => new(CostaCity.HighwayX - 16f,0,265f),
                "desvio_leste" => new(CostaCity.HighwayX + 16f,0,265f),
                "terminal_hotel" => CostaCity.Hotel + new Vector3(.9f, 19.835f, 7.76f),
                "corredor_hotel" => CostaCity.Hotel + new Vector3(0f, 13.235f, 3.8f),
                // Laje contínua além do vão da escada, antes dos móveis dos quartos.
                "patamar_hotel_2" => CostaCity.Hotel + new Vector3(-8.15f, 3.335f, 8.05f),
                "patamar_hotel_6" => CostaCity.Hotel + new Vector3(-8.15f, 16.535f, 8.05f),
                "entrada_hotel" => CostaCity.Hotel + Vector3.back * 4f,
                "terminal_escritorio_2" => new(-72.1f, 3.335f, CostaCity.Districts[1].Center + 17.37f),
                "terminal_escritorio_5" => new(-72.1f, 13.235f, CostaCity.Districts[1].Center + 17.37f),
                "entrada_escritorio" => new(-73f, 0f, CostaCity.Districts[1].Center + 5f),
                "terminal_eletronicos" => new(-9.1f, 6.635f, 105.76f),
                "entrada_eletronicos" => new(-10f, 0f, 94f),
                "terminal_hospital" => new(37.9f, 6.635f, 60.37f),
                "enfermaria_hospital" => new(35.4f, 3.335f, 56.29f),
                "entrada_hospital" => new(37f, 0f, 48f),
                "lista_hotel" => CostaCity.Hotel + new Vector3(0f,0f,4.5f),
                "fundos_hotel" => CostaCity.Hotel + new Vector3(0f,0f,17f),
                "press" => new(-48,0,43),
                "workshop" => CostaBuildTuning.CityWorkshop + new Vector3(.9f,0,-5.4f),
                "museum" => CostaCity.Museum + new Vector3(3.2f,0,-4.5f),
                "lobby" => CostaCity.Hotel + new Vector3(-4.2f,0,-3.6f),
                "station" => CostaCity.Station + new Vector3(2.5f,0,-5.8f),
                "exchange" => CostaCity.Vendors[1] + new Vector3(3.4f,0,-1.6f),
                "delivery" => new(-30,0,153),
                "plaza" => new(-31,0,76),
                "regional" => new(-31,0,CostaCity.Districts[1].Center),
                "cais" => HarborBlockout.Cargo,
                "calado" => new(CostaCity.HighwayX,0,CostaCity.Districts[0].Center),
                "vertice" or "antutu" => new(CostaCity.HighwayX,0,CostaCity.Districts[1].Center),
                "costa_rosa" or "vice" => new(CostaCity.HighwayX,0,CostaCity.Districts[2].Center),
                "hotel" => CostaCity.Hotel + new Vector3(-4.2f,0,-3.6f),
                "museu" => CostaCity.Museum + new Vector3(3.2f,0,-4.5f),
                "oficina" => CostaBuildTuning.CityWorkshop + new Vector3(.9f,0,-5.4f),
                "praca" => new(-31,0,76),
                "favela" => new(CostaCity.HighwayX - 18f,0,CostaCity.Districts[1].Center + 24f),
                "praia" => new(42f,0,18f),
                "porto" => HarborBlockout.Cargo + new Vector3(8f,0,-6f),
                "porto_radio" => EntradaPorto,
                "porto_grade" => new(19f, 0f, 14f),
                "porto_gerador" => new(2f, 0f, 0.4f),
                "porto_patio" => new(-1f, 0f, 5.5f),
                "porto_estiva" => new(19f, 0f, -13f),
                "ponte" => new(CostaCity.HighwayX - 6f,0,CostaCity.Districts[0].Center + 55f),
                "galpao" => new(-30f,0,153f),
                "mirante" => new(-86f,0,168f),
                "beco" => new(-18f,0,62f),
                "cemiterio" => new(-112f,0,142f),
                "estaleiro" => new(34f,0,34f),
                "marina" => new(54f,0,44f),
                "rodovia" => new(CostaCity.HighwayX,0,CostaCity.Districts[1].Center - 30f),
                "safehouse" => HarborBlockout.Safehouse,
                _ => default
            };
            return point.sqrMagnitude > 0;
        }
    }
}
