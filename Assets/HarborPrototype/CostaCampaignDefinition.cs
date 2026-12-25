using System;
using UnityEngine;

namespace CostaLivre
{
    [CreateAssetMenu(menuName = "Costa Livre/Campanha ramificada")]
    public sealed class CostaCampaignDefinition : ScriptableObject
    {
        internal const string MareBaixa = "m1_mare_baixa";
        internal const string Apagao = "calado_apagao";
        private const string FestaOuAmizade = "calado_festa_amizade";
        private const int FlagFesta = 1 << 22;
        private const int FlagAmizade = 1 << 23;
        [SerializeField] private string start = MareBaixa;
        [SerializeField] private CostaCampaign.Node[] objectives;

        internal CostaCampaign Compile() => new(start, ComVeiculos(ComArcoPortuario(ComEpilogo(ComFesta(ComApagao(objectives))))));

        internal const string InicioLiberdade = "cl2_01";

        internal static CostaCampaign PrecoDaLiberdade()
        {
            CostaCampaign.Stage Levar(int carro, string destino, string en, string pt)
            {
                var etapa = Delivery(destino, en, pt);
                etapa.vehicleId = carro;
                etapa.wantedStars = destino switch
                {
                    "calado" or "delivery" => 2,
                    "vertice" or "antutu" or "ponte" => 3,
                    "regional" or "marina" => 4,
                    _ => 0
                };
                return etapa;
            }

            // A marca identifica as etapas inseridas para atualizar checkpoints da 1ª edição.
            CostaCampaign.Stage Inserida(CostaCampaign.Stage etapa)
            {
                etapa.inserida = true;
                return etapa;
            }
            CostaCampaign.Stage VigiaDoHotel(string marco, string rota, string en, string pt)
            {
                var etapa = Combat(marco, 3, en, pt);
                etapa.transfer = rota; // mesmo índice e fallback de combate para saves antigos
                return etapa;
            }

            CostaCampaign.Stage Via(int carro, string marco, int estrelas, string en, string pt, string desvio = null) =>
                Inserida(new CostaCampaign.Stage
                {
                    type = CostaCampaign.StageType.DriveGate, vehicleId = carro, anchor = marco,
                    transfer = desvio, wantedStars = estrelas, en = en, pt = pt
                });
            CostaCampaign.Stage Reunir(string marco, string pessoa, string en, string pt, int precisa = 0)
            {
                var etapa = Inserida(Contato(marco, pessoa, en, pt, "", ""));
                etapa.requiresAnyFlag = precisa;
                return etapa;
            }
            CostaCampaign.Stage RadioDoGolpe()
            {
                var etapa = Reunir("porto_radio", "Duda", "Tune Duda's radio for the team",
                    "Sintonize o rádio de Duda para a equipe");
                etapa.terminal = true; // Mesmo estágio, posição e contato dos checkpoints existentes.
                return etapa;
            }
            CostaCampaign.Stage EntradaDaMarina() => Inserida(new CostaCampaign.Stage
            {
                type = CostaCampaign.StageType.ReachLocation, anchor = "porto_grade", transfer = "praia",
                en = "Approach the marina on foot from the quay or beach",
                pt = "Aproxime-se da marina a pé pelo cais ou pela praia"
            });

            CostaCampaign.Stage SaidaDaMarina() => new()
            {
                type = CostaCampaign.StageType.LootCollect, anchor = "marina", transfer = "estaleiro",
                en = "Free the boat at the pier or take the shipyard keys",
                pt = "Solte o barco no píer ou pegue as chaves no estaleiro"
            };

            CostaCampaign.Stage Desfile()
            {
                var etapa = Loot("cais_calado", "Find the amber jacket with a white stripe before the last float",
                    "Ache a jaqueta âmbar com faixa branca antes do último carro alegórico");
                etapa.timeLimit = CostaCampaignExecution.DuracaoDoDesfile; // começa depois de falar com Lia
                return etapa;
            }

            CostaCampaign.Stage Resgate()
            {
                var etapa = Proteger(Combat("galpao", 3, "Clear a path for Nando", "Abra caminho para Nando"), "Nando");
                etapa.timeLimit = 180f;
                return etapa;
            }

            CostaCampaign.Stage Terminal(string ancora, string en, string pt)
            {
                var etapa = Loot(ancora, en, pt);
                etapa.terminal = true;
                etapa.timeLimit = 180f;
                return Inserida(etapa);
            }

            CostaCampaign.Stage ExtrairTestemunha()
            {
                var etapa = Reach("entrada_hospital", "Escort the witness out of the hospital",
                    "Escolte a testemunha até a saída do hospital");
                etapa.escoltarTestemunha = true;
                etapa.timeLimit = 100f;
                return etapa;
            }

            CostaCampaign.Stage SaidaDaPraca()
            {
                // Mesmo portão e índice dos saves anteriores. A outra saída evita
                // o radar, não dispensa o táxi nem a fuga confirmada pelo anfitrião.
                var etapa = Via(2, "curva_taxi", 1,
                    "Cab · north: clear (1 star) / east: watched (2 stars)", "Táxi · norte: livre (1★) / leste: vigiada (2★)", "curva_oficina");
                etapa.alertaPortaoPrincipal = 2;
                return etapa;
            }

            CostaCampaign.Stage FecharCalado()
            {
                var etapa = Escape(2, "Confirm the toll receipt in Calado without patrols",
                    "Confirme o recibo do pedágio em Calado sem patrulhas");
                etapa.anchor = "calado";
                return etapa;
            }

            CostaCampaign.Stage ChegarEmCalado()
            {
                var etapa = Levar(9, "calado", "Cross the coastal highway", "Cruze a rodovia costeira");
                etapa.wantedStars = 0;
                return etapa;
            }

            CostaCampaign.Stage ViasDoApagao()
            {
                var etapa = Via(4, "desvio_oeste", 0,
                    "Blackout · west <45 km/h (quiet) / east (fast, 3 stars)",
                    "Apagão · oeste <45 km/h (discreta) / leste (rápida, 3★)", "desvio_leste");
                etapa.limiteDeLeituraKmh = 45;
                etapa.alertaPortaoAlternativo = 3;
                return etapa;
            }

            CostaCampaign.Stage ChegarEmVertice()
            {
                var etapa = Levar(4, "vertice", "Bring the vault to Vértice", "Leve o cofre a Vértice");
                etapa.wantedStars = 0;
                return etapa;
            }

            CostaCampaign.Stage FecharApagao()
            {
                var etapa = Escape(3, "Confirm the vault drop in Vértice without patrols",
                    "Confirme a entrega do cofre em Vértice sem patrulhas");
                etapa.anchor = "vertice";
                return etapa;
            }

            CostaCampaign.Stage Fuga(int nivel) => Escape(nivel, "Lose the pursuit", "Despiste a perseguição");
            CostaCampaign.Stage FecharHotel()
            {
                var etapa = Escape(2, "Reach the press safely without drawing attention",
                    "Chegue a salvo à redação sem chamar atenção");
                etapa.anchor = "press"; // índice idêntico à fuga nos checkpoints anteriores
                return etapa;
            }

            CostaCampaign.Node Capitulo(int n, string destino, string en, string pt, string voz,
                string falaEn, string falaPt, params CostaCampaign.Stage[] percurso)
            {
                string id = $"cl2_{n:00}";
                string proxima = $"cl2_{n+1:00}";
                int valor = 900 + 300 * n;
                CostaCampaign.Choice Ramo(bool aliado, string ingles, string portugues)
                {
                    var ramo = Choice(id + (aliado ? "_equipe" : "_negocio"), ingles, portugues, proxima,
                        valor + (aliado ? 0 : 750));
                    ramo.earns = CostaCampaignConsequences.MarcaDaEscolha(n, aliado);
                    if (aliado) ramo.journalist = 1;
                    else ramo.mechanic = 1;
                    return ramo;
                }
                CostaCampaign.Choice[] escolhas = n switch
                {
                    // A primeira escolha mantém ID, índice e destino dos saves anteriores.
                    2 => new[]
                    {
                        Choice(id + "_fim", "Go straight to Nando", "Ir direto atrás de Nando", proxima, valor),
                        Choice("cl2_02_tinta", "Investigate the seal · Ink Tide", "Investigar o lacre · Maré de Tinta", MareDeTinta, valor)
                    },
                    3 => new[] { Ramo(true, "Hide Nando", "Esconder Nando"), Ramo(false, "Sell his route", "Vender a rota dele") },
                    6 => new[]
                    {
                        Choice(id + "_fim", "Go to the shipyard", "Seguir ao estaleiro", proxima, valor),
                        new CostaCampaign.Choice
                        {
                            id = "cl2_06_onda_curta", next = OndaCurta, pay = valor, somenteLocal = true,
                            en = "Take Tomé's call · Shortwave (solo)", pt = "Atender Tomé · Onda Curta (solo)"
                        }
                    },
                    7 => new[] { Ramo(true, "Evacuate the crew", "Evacuar a tripulação"), Ramo(false, "Keep the cargo", "Ficar com a carga") },
                    9 => new[] { Ramo(true, "Show Lia the wiretap", "Mostrar a escuta para Lia"), Ramo(false, "Blackmail the mole", "Chantagear o infiltrado") },
                    12 => new[] { Ramo(true, "Save Lia", "Salvar Lia"), Ramo(false, "Save Rui", "Salvar Rui") },
                    14 => new[] { Ramo(true, "Back the witnesses", "Apoiar as testemunhas"), Ramo(false, "Hire the dock bosses", "Contratar os chefes do porto") },
                    16 => new[]
                    {
                        new CostaCampaign.Choice { id = "cl2_publicar", en = "Publish the files", pt = "Publicar os arquivos", next = "cl2_liberdade", needTrust = 3, contact = 0, pay = 8000 },
                        new CostaCampaign.Choice { id = "cl2_assumir", en = "Take over the docks", pt = "Assumir o porto", next = "cl2_imperio", contact = 1, needTrust = 2, pay = 12000 },
                        new CostaCampaign.Choice { id = "cl2_perder", en = "Surrender the ledger", pt = "Entregar o livro", next = "cl2_queda", contact = 1 }
                    },
                    _ => new[] { Choice(id + "_fim", "Close the job", "Concluir serviço", proxima, valor) }
                };
                var etapas = new CostaCampaign.Stage[percurso.Length + 1];
                Array.Copy(percurso, etapas, percurso.Length);
                if (n == 1)
                {
                    // Manter KeyChoice, ID, pagamento e destino dos saves antigos.
                    escolhas[0].en = "Give Rui the port pass";
                    escolhas[0].pt = "Entregar o crachá do porto a Rui";
                    var entrega = Decision(destino, "Walk into the alley to meet Rui, the mechanic",
                        "Encontre Rui, o mecânico, a pé no beco");
                    entrega.protegido = entrega.speaker = "Rui";
                    etapas[percurso.Length] = entrega;
                }
                else
                    etapas[percurso.Length] = Decision(destino, "Meet the crew on foot", "Encontre a equipe a pé");
                var capitulo = Mission(id, destino, 1 + (n - 1) / 4, en, pt, voz, falaEn, falaPt, etapas, escolhas);
                capitulo.avancoAutomatico = escolhas.Length == 1;
                capitulo.edicaoEtapas = 3;
                return capitulo;
            }

            return new CostaCampaign(InicioLiberdade, ComEpilogo(new[]
            {
                Capitulo(1, "beco", "Last Fare", "Última Corrida", "Duda",
                    "Rafa, take one last fare as cover. I'll watch the sedan. Rui knows whose pass that is.",
                    "Rafa, pega uma última corrida de disfarce. Eu vigio o sedã. O Rui sabe de quem é o crachá.",
                    Levar(2, "plaza", "Pick up the passenger and take her to the square", "Busque a passageira e leve-a à praça"),
                    SaidaDaPraca(),
                    Reach("entrada_eletronicos", "Reach the electronics center", "Chegue ao Centro de Eletrônicos"),
                    Combat("entrada_eletronicos", 2, "Clear the entrance guards", "Passe pelos seguranças da entrada"),
                    Terminal("terminal_eletronicos", "Hack the data vault on floor 3", "Hackeie o cofre de dados no terceiro andar"),
                    Inserida(Combat("terminal_eletronicos", 3, "Hold off the reinforcements around the vault",
                        "Contenha os reforços ao redor do cofre")),
                    Reach("entrada_eletronicos", "Get out with the data", "Saia do prédio com os dados"),
                    Fuga(1)),
                Capitulo(2, "cais", "Wrong Cargo", "Carga Errada", "Rui",
                    "The seal is ours. The names inside belong to city hall.", "O lacre é nosso. Os nomes lá dentro são da prefeitura.",
                    Loot("porto", "Check the missing crate", "Confira a caixa desaparecida"),
                    Combat("porto", 3, "Survive the ambush", "Sobreviva à emboscada"), Fuga(1)),
                CasoMareDeTinta(),
                Capitulo(3, "safehouse", "No Witnesses", "Sem Testemunhas", "Nando",
                    "I signed every receipt. Give me a place to disappear.", "Assinei cada recibo. Me arruma um lugar pra sumir.",
                    Resgate(),
                    Levar(4, "plaza", "Take Nando to the square", "Leve Nando à praça")),
                Capitulo(4, "mirante", "Dirty Money", "Dinheiro Sujo", "Duda",
                    "Follow the cash van. The toll receipts link Varela to Calado.", "Siga o malote. Os pedágios ligam Varela a Calado.",
                    Reunir("workshop", "Duda", "Meet Duda, your lookout", "Combine a rota com Duda, sua olheira"),
                    Loot("exchange", "Collect the cash bag", "Recolha o malote"),
                    Via(9, "saida_santa_luz", 2, "Enter the coastal highway in the crew car", "Entre na rodovia costeira com o carro da equipe"),
                    ChegarEmCalado(), FecharCalado()),
                Capitulo(5, "calado", "Welcome to Calado", "Bem-vindo a Calado", "Lia",
                    "The parade is cover. Find the courier before the last float passes.", "O desfile é fachada. Ache o mensageiro antes do último carro alegórico.",
                    Reach("calado", "Enter Calado City", "Entre em Calado City"),
                    Reunir("orla_calado", "Lia", "Find Lia at the waterfront parade", "Encontre Lia no desfile da orla"),
                    Desfile(), Fuga(2)),
                Capitulo(6, "workshop", "Broken Glass", "Vidro Quebrado", "Rui",
                    "Bring the car back intact. Its recorder caught the handoff.", "Traz o carro inteiro. A câmera gravou a entrega.",
                    Via(13, "curva_oficina", 2, "Recover the marked car and cross the avenue", "Recupere o carro marcado e cruze a avenida"),
                    Levar(13, "delivery", "Deliver the car with its recording", "Entregue o carro com a gravação"), Fuga(2),
                    Reach("entrada_escritorio", "Infiltrate the office tower", "Infiltre-se na torre de escritórios"),
                    Terminal("terminal_escritorio_2", "Extract the server access key on floor 2", "Extraia a chave de acesso do servidor no 2º andar"),
                    Terminal("terminal_escritorio_5", "Download Varela's transfer ledger on floor 5", "Baixe o registro de transferências de Varela no 5º andar"),
                    Reach("entrada_escritorio", "Bring the documents out", "Retire os documentos da torre")),
                MissaoOndaCurta(),
                Capitulo(7, "estaleiro", "Red Tide", "Maré Vermelha", "Duda",
                    "The crew is trapped on the jetty. We have one boat left.", "A tripulação ficou presa no píer. Sobrou um barco.",
                    EntradaDaMarina(),
                    Proteger(Combat("marina", 4, "Reach the stranded crew", "Abra caminho até a tripulação"), "Célia"),
                    Proteger(SaidaDaMarina(), "Célia")),
                Capitulo(8, "ponte", "Blackout Night", "A Noite do Apagão", "Rui",
                    "When the lights go out, use the service road.", "Quando as luzes apagarem, pega a via de serviço.",
                    Loot("calado", "Cut power at the relay", "Desligue o relé"),
                    ViasDoApagao(),
                    ChegarEmVertice(), FecharApagao()),
                Capitulo(9, "press", "Friend or Foe", "Amigo ou Inimigo", "Lia",
                    "Only our crew knew the detour. Find out who called Varela.", "Só a equipe sabia do desvio. Descubra quem ligou pro Varela.",
                    Loot("station", "Collect the call log", "Recolha o registro de chamadas"),
                    Loot("workshop", "Compare the recordings", "Compare as gravações"),
                    Inserida(Contato("press", "Lia", "Take the call log and recording to Lia",
                        "Leve o registro de chamadas e a gravação à Lia",
                        CostaElencoDaCampanha.LigacaoEn, CostaElencoDaCampanha.LigacaoPt))),
                Capitulo(10, "regional", "Ghost Convoy", "Comboio Fantasma", "Duda",
                    "The lead truck is empty. Check the escort.", "O primeiro caminhão está vazio. Confira a escolta.",
                    Levar(13, "ponte", "Follow the convoy to the bridge", "Siga o comboio até a ponte"),
                    Loot("ponte", "Take the escort manifest", "Pegue o manifesto da escolta"), Fuga(3)),
                Capitulo(11, "beco", "Atlantic Hotel", "Hotel Atlântico", "Lia",
                    "Your name is on the guest list. Leave through the kitchen.", "Seu nome está na lista. Saia pela cozinha.",
                    Reach("entrada_hotel", "Enter the Atlantic Hotel", "Entre no Hotel Atlântico"),
                    Loot("lista_hotel", "Crouch inside the hotel and copy the list unnoticed", "Agache dentro do hotel e copie a lista sem chamar a polícia"),
                    VigiaDoHotel("entrada_hotel", "patamar_hotel_2", "Get past the lobby guards", "Passe pelos seguranças do saguão"),
                    Inserida(VigiaDoHotel("corredor_hotel", "patamar_hotel_6", "Get past the guards on floor 5", "Passe pelos seguranças do quinto andar")),
                    Terminal("terminal_hotel", "Hack the VIP terminal on floor 7", "Hackeie o terminal da suíte VIP no sétimo andar"),
                    Inserida(Reach("fundos_hotel", "Leave through the service door", "Saia pela porta de serviço do hotel")),
                    Reach("press", "Slip out to the press office", "Saia pelos fundos até a redação"),
                    FecharHotel()),
                Capitulo(12, "safehouse", "Everything Falls Apart", "Tudo Desmorona", "Duda",
                    "Two calls for help. One car. Who gets the ride?", "Dois pedidos de socorro. Um carro. Quem vai com você?",
                    Proteger(Combat("porto_patio", 5, "Break the blockade", "Rompa o bloqueio"), "Testemunha"),
                    Levar(4, "plaza", "Get your chosen passenger to the square", "Leve a pessoa escolhida até a praça"), Fuga(3)),
                Capitulo(13, "vice", "Hunted", "Caçado", "Duda",
                    "Every patrol has your plate. Cross the district line.", "Todas as viaturas têm sua placa. Atravesse a divisa.",
                    Reach("entrada_hospital", "Reach the hospital", "Chegue ao hospital"),
                    Combat("entrada_hospital", 4, "Secure the hospital entrance", "Garanta o acesso ao hospital"),
                    Terminal("terminal_hospital", "Unlock the witness records on floor 3", "Libere a ficha da testemunha no terceiro andar"),
                    Inserida(Proteger(Combat("enfermaria_hospital", 3, "Clear the ward before moving the witness",
                        "Libere a enfermaria antes de retirar a testemunha"), "Testemunha")),
                    Proteger(Loot("enfermaria_hospital", "Find the witness on floor 2", "Encontre a testemunha na enfermaria do segundo andar"), "Testemunha"),
                    ExtrairTestemunha(),
                    Via(9, "saida_santa_luz", 4, "The team split up. Leave Santa Luz", "A equipe se dividiu. Saia de Santa Luz"),
                    Levar(9, "regional", "Cross the Vértice checkpoint", "Passe pela barreira de Vértice"),
                    Via(9, "divisa_vice", 4, "Lead the patrols towards Costa Rosa", "Atraia as patrulhas para Costa Rosa"), Fuga(4)),
                Capitulo(14, "mirante", "Last Alliance", "Última Aliança", "Duda",
                    "The survivors are waiting. Decide who gets a seat.", "Quem sobrou está esperando. Escolha quem senta à mesa.",
                    Loot("exchange", "Recover the contact book", "Recupere a agenda"),
                    Reunir("station", "Nando", "Invite Nando to testify", "Convide Nando para depor", CostaCampaignConsequences.Nando),
                    Reunir("estaleiro", "Célia", "Call in the rescued crew", "Reúna a tripulação resgatada", CostaCampaignConsequences.Tripulacao),
                    Reunir("workshop", "Rui", "Recruit Rui to drive", "Convide Rui para pilotar", CostaCampaignConsequences.Rui),
                    Reunir("press", "Lia", "Invite Lia to handle the files", "Entregue a documentação a Lia", CostaCampaignConsequences.Lia | CostaCampaignConsequences.Escuta),
                    Contato("mirante", "Duda", "Confirm the remaining crew", "Confirme quem sobrou na equipe", "", "")),
                Capitulo(15, "praia", "The Big Score", "O Grande Golpe", "Duda",
                    "Get the keys. Our driver takes the evidence while I draw the patrols.", "Pegue as chaves. O motorista leva as provas enquanto distraio a polícia.",
                    Loot("workshop", "Get the spare keys", "Pegue as chaves reserva"),
                    RadioDoGolpe(),
                    Combat("porto", 6, "Secure the pier", "Proteja o píer"),
                    Loot("cais", "Retrieve the ledger", "Recupere o livro-caixa"),
                    Via(4, "curva_pier", 4, "Drive the evidence through the waterfront checkpoint", "Passe com as provas pelo portão da orla"),
                    Levar(4, "marina", "Take the evidence to the marina", "Leve as provas à marina"), Fuga(4)),
                Capitulo(16, "press", "Costa Livre", "Costa Livre", "Duda",
                    "The city is listening. What do we do with the truth?", "A cidade está ouvindo. O que a gente faz com a verdade?",
                    Combat("galpao", 5, "Confront Varela", "Confronte Varela"), Loot("galpao", "Recover the originals", "Recupere os originais")),
                Ending("cl2_liberdade", 2, "Freedom", "Liberdade", "Duda", "The files went public. Your last fare is paid.", "Os arquivos vieram a público. Sua última corrida está paga."),
                Ending("cl2_imperio", 1, "Empire", "Império", "Duda", "The harbor answers to you now.", "Agora é você quem manda no porto."),
                Ending("cl2_queda", 3, "Downfall", "Queda", "Duda", "Nobody answered the last call. The crew is gone.", "Ninguém atendeu à última chamada. A equipe acabou.")
            }));
        }

        internal const string MareDeTinta = "cl2_mare_de_tinta";
        private static CostaCampaign.Node CasoMareDeTinta()
        {
            // Um desvio real, não Choice.optional: essa marca conserva a execução do nó
            // anterior. Os dois desfechos daqui devolvem a equipe ao resgate do capítulo 3.
            return Mission(MareDeTinta, "press", 1, "Ink Tide", "Maré de Tinta", "Nélio",
                "Two crates washed up with Nando’s seal. I only loaded one. Ask Íris about the ink.",
                "Duas caixas deram na praia com o lacre de Nando. Só embarquei uma. Pergunte a Íris sobre a tinta.",
                new[]
                {
                    Contato("museum", "Íris", "Find Íris, the museum restorer", "Procure Íris, restauradora do museu",
                        "Íris: I print the seals. Check the carbon copy by the quay radio.",
                        "Íris: Eu imprimo os lacres. Veja o carbono no rádio do cais."),
                    Loot("porto_radio", "Read the carbon copy by the quay radio", "Confira o carbono no rádio do cais"),
                    Contato("estaleiro", "Nélio", "Two stripes on the copy. Find Nélio at the yard",
                        "Duas faixas no carbono. Ache Nélio no estaleiro",
                        "Nélio: Open only the fake. Break the original seal and we lose our proof.",
                        "Nélio: Abra só a falsa. Se romper o lacre original, perdemos a prova."),
                    Loot("praia", "Open the fake on the beach. Originals have two stripes",
                        "Abra a falsa na praia. A original tem duas faixas"),
                    Contato("plaza", "Íris", "Bring the duplicate stamp to Íris at the plaza",
                        "Leve o carimbo clonado a Íris na praça",
                        "Íris: It’s a forgery. The paper pays more if we name Nélio.",
                        "Íris: É falso. O jornal paga mais se revelar o nome de Nélio."),
                    Decision("press", "At the newsroom, decide whether to name your source", "Na redação, decida se vai identificar a fonte")
                },
                new[]
                {
                    Choice("cl2_tinta_sigilo", "Publish without naming Nélio", "Publicar sem identificar Nélio", "cl2_03", 1250),
                    Choice("cl2_tinta_assinar", "Sell the signed statement", "Vender o depoimento assinado", "cl2_03", 1750)
                });
        }

        internal static CostaCampaign CreateDefaultCampaign()
        {
            const int FlagLiaManifest = 1 << 0;
            const int FlagRuiManifest = 1 << 1;
            const int FlagNandoAlive = 1 << 2;
            const int FlagVarelaExposed = 1 << 3;
            const int FlagPortAlliance = 1 << 4;
            const int FlagWarPath = 1 << 5;
            const int FlagCleanPath = 1 << 6;
            const int FlagGhostPath = 1 << 7;
            const int FlagMarinaSecured = 1 << 8;
            const int FlagHotelTaken = 1 << 9;

            CostaCampaign.Node[] nodes =
            {
                Mission(MareBaixa, "cais", 1, "Low Tide", "Maré Baixa", "Rafa · Cais",
                    "Duda called in an old debt: grab the locked manifest at the quay before Varela's men wipe the place clean. Whatever is inside is bigger than a smuggling run.",
                    "Duda cobrou uma dívida antiga: pegue o manifesto trancado no cais antes que os homens do Varela limpem o lugar. O que estiver dentro é maior que um contrabando comum.",
                    new[]
                    {
                        Reach("cais", "Follow the marker to Santa Luz quay", "Siga o marcador até o cais de Santa Luz"),
                        Combat("cais", 4, "Defeat Varela's guards outside the warehouse", "Derrote os capangas do Varela fora do galpão"),
                        Loot("cais", "Use the marker to pick up the manifest", "Recolha o manifesto no marcador do cais"),
                        Escape(1, "Lose the police before returning", "Despiste a polícia antes de voltar ao cais"),
                        Decision("cais", "Return to the quay and choose who gets the manifest", "Volte ao cais e escolha quem recebe o manifesto")
                    },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "c1_lia_manifest", en = "Give the manifest to Lia Navarro (+$2,500)", pt = "Entregar o manifesto para Lia Navarro (+$2.500)", next = "m2_divida_sangue", pay = 2500, earns = FlagLiaManifest, journalist = 1, contact = 0 },
                        new CostaCampaign.Choice { id = "c1_rui_manifest", en = "Sell the manifest to Rui 'Chave' (+$2,500)", pt = "Vender o manifesto para Rui \"Chave\" (+$2.500)", next = "m2_divida_sangue", pay = 2500, earns = FlagRuiManifest, mechanic = 1, contact = 1 }
                    }),

                Mission("m2_divida_sangue", "porto", 1, "Bay Rescue", "Resgate na Baia", "Rafa · Porto",
                    "The debt became a kidnapping: Duda was dragged to a port warehouse. Storm the place, get her out, and bring the marked car back before the net closes.",
                    "A cobrança virou sequestro: Duda foi levada para um galpão no porto. Invada o lugar, tire ela de lá e traga o carro marcado de volta antes que o cerco feche.",
                    new[]
                    {
                        Reach("porto", "Reach the port warehouse", "Chegue ao galpão do porto"),
                        Proteger(Combat("porto", 5, "Eliminate the kidnapping crew", "Elimine os capangas do sequestro"), "Duda"),
                        Proteger(Loot("porto", "Grab the marked car key", "Pegue a chave do carro marcado"), "Duda"),
                        Delivery("oficina", "Bring the marked car back to the workshop", "Leve o carro marcado de volta à oficina"),
                        Decision("oficina", "Choose Duda's future", "Escolha o futuro de Duda")
                    },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "c2_reconstruir_oficina", en = "Rebuild the workshop with Duda (+$3,000)", pt = "Reconstruir a oficina com Duda (+$3.000)", next = "m3_correio_noturno", pay = 3000, earns = FlagNandoAlive, mechanic = 1, contact = 1 },
                        new CostaCampaign.Choice { id = "c2_tomar_divida", en = "Take the workshop and use the debt against Varela (+$4,000)", pt = "Tomar a oficina e usar a dívida contra Varela (+$4.000)", next = "m3_correio_noturno", pay = 4000, inspector = 1, contact = 2 }
                    }),

                Mission("m3_correio_noturno", "beco", 1, "Night Courier", "Correio Noturno", "Lia · Beco",
                    "A courier carries a drive with Varela's bribe routes. Intercept him in the alley, grab the drive, and vanish before the patrol closes in.",
                    "Um mensageiro carrega um drive com as rotas de propina do Varela. Intercepte-o no beco, pegue o drive e suma antes que a patrulha feche o cerco.",
                    new[]
                    {
                        Reach("beco", "Reach the alley drop point", "Chegue ao ponto de entrega no beco"),
                        Combat("beco", 4, "Eliminate the escort", "Elimine a escolta"),
                        Loot("beco", "Grab the data drive", "Pegue o drive de dados"),
                        Escape(1, "Lose the patrol", "Despiste a patrulha")
                    },
                    new[]
                    {
                        Choice("c3_entregar_drive", "Deliver the drive (+$3,200)", "Entregar o drive (+$3.200)", "m4_comboio_fantasma", 3200)
                    }),

                Mission("m4_comboio_fantasma", "rodovia", 1, "Ghost Convoy", "Comboio Fantasma", "Rui · Rodovia",
                    "Varela is moving dirty cash through the coastal highway. Intercept the convoy, survive the escort, and escape the roadblock.",
                    "Varela está movendo dinheiro sujo pela rodovia costeira. Intercepte o comboio, sobreviva à escolta e fuja do bloqueio.",
                    new[]
                    {
                        Reach("rodovia", "Reach the coastal highway", "Chegue à rodovia costeira"),
                        Combat("rodovia", 6, "Break the convoy escort", "Quebre a escolta do comboio"),
                        Delivery("rodovia", "Steal and deliver the convoy car", "Roube e entregue o carro do comboio"),
                        Escape(2, "Escape the roadblock", "Fuja do bloqueio")
                    },
                    new[]
                    {
                        Choice("c4_comboio", "Secure the convoy cash (+$4,200)", "Garantir o dinheiro do comboio (+$4.200)", "m5_gaiola_vidro", 4200)
                    }),

                Mission("m5_gaiola_vidro", "museu", 2, "Glass Cage", "Gaiola de Vidro", "Lia · Museu",
                    "The harbor inspector keeps a ledger inside the Santa Luz Museum gala. Infiltrate, take the ledger, and get out before the alarm locks the city down.",
                    "O inspetor do porto guarda um livro-caixa dentro da gala do Museu de Santa Luz. Infiltre-se, pegue o livro e saia antes que o alarme tranque a cidade.",
                    new[]
                    {
                        Reach("museu", "Reach the museum gala", "Chegue à gala do museu"),
                        Combat("museu", 5, "Neutralize the private security", "Neutralize a segurança privada"),
                        Loot("museu", "Steal the inspector's ledger", "Roube o livro-caixa do inspetor"),
                        Escape(2, "Lose the police response", "Despiste a resposta policial")
                    },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "c5_expor", en = "Leak the ledger through Lia (+$4,800)", pt = "Vazar o livro pela Lia (+$4.800)", next = "m6_cerco_favela", pay = 4800, earns = FlagVarelaExposed, journalist = 1, contact = 0 },
                        new CostaCampaign.Choice { id = "c5_chantagear", en = "Blackmail Varela's network (+$5,400)", pt = "Chantagear a rede do Varela (+$5.400)", next = "m6_cerco_favela", pay = 5400, mechanic = 1, contact = 1 }
                    }),

                Mission("m6_cerco_favela", "favela", 2, "Hill Siege", "Cerco na Favela", "Nando · Morro",
                    "Varela's militia climbed the hill to burn the community that sheltered you. Hold the line, protect the locals, and push them back.",
                    "A milícia do Varela subiu o morro para queimar a comunidade que te abrigou. Segure a linha, proteja os moradores e empurre eles de volta.",
                    new[]
                    {
                        Reach("favela", "Reach the hill community", "Chegue à comunidade do morro"),
                        Combat("favela", 7, "Repel the first wave", "Repila a primeira onda"),
                        Combat("favela", 5, "Break the militia captain's guard", "Quebre a guarda do capitão da milícia"),
                        Decision("favela", "Choose how to end the siege", "Escolha como terminar o cerco")
                    },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "c6_proteger", en = "Secure the hill and protect the locals (+$5,200)", pt = "Proteger o morro e os moradores (+$5.200)", next = "m7_ponte_chamas", pay = 5200, earns = FlagPortAlliance, journalist = 1, contact = 0 },
                        new CostaCampaign.Choice { id = "c6_saquear", en = "Loot the militia stash and leave (+$6,000)", pt = "Saquear o estoque da milícia e ir embora (+$6.000)", next = "m7_ponte_chamas", pay = 6000, inspector = 1, contact = 2 }
                    }),

                Mission("m7_ponte_chamas", "ponte", 2, "Bridge on Fire", "Ponte em Chamas", "Rafa · Ponte",
                    "A convoy carrying evidence is crossing the coastal bridge. Ambush it, take the evidence, and survive the firestorm.",
                    "Um comboio com evidências está cruzando a ponte costeira. Faça a emboscada, pegue as evidências e sobreviva à tempestade de fogo.",
                    new[]
                    {
                        Reach("ponte", "Reach the coastal bridge", "Chegue à ponte costeira"),
                        Combat("ponte", 6, "Ambush the convoy guards", "Embosque os guardas do comboio"),
                        Loot("ponte", "Recover the evidence crate", "Recupere a caixa de evidências"),
                        Escape(2, "Escape the burning bridge", "Fuja da ponte em chamas")
                    },
                    new[]
                    {
                        Choice("c7_ponte", "Secure the evidence (+$5,800)", "Garantir as evidências (+$5.800)", "m8_hotel_sombras", 5800)
                    }),

                Mission("m8_hotel_sombras", "hotel", 2, "Hotel of Shadows", "Hotel das Sombras", "Lia · Hotel",
                    "Varela's accountant is hiding in the Grand Hotel. Break in, crack the safe, and choose what to do with the names inside.",
                    "O contador do Varela está escondido no Grand Hotel. Invada, arrombe o cofre e escolha o que fazer com os nomes lá dentro.",
                    new[]
                    {
                        Reach("hotel", "Reach the Grand Hotel", "Chegue ao Grand Hotel"),
                        Combat("hotel", 6, "Clear the hotel security", "Limpe a segurança do hotel"),
                        Loot("hotel", "Crack the accountant's safe", "Arrombe o cofre do contador"),
                        Escape(3, "Escape the hotel lockdown", "Fuja do bloqueio do hotel")
                    },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "c8_entregar", en = "Give the names to Inspector Célia (+$6,500)", pt = "Entregar os nomes à Inspetora Célia (+$6.500)", next = "m9_porto_fantasma", pay = 6500, earns = FlagHotelTaken, inspector = 1, contact = 2 },
                        new CostaCampaign.Choice { id = "c8_vender", en = "Sell the names to the highest bidder (+$7,200)", pt = "Vender os nomes para o maior lance (+$7.200)", next = "m9_porto_fantasma", pay = 7200, mechanic = 1, contact = 1 }
                    }),

                Mission("m9_porto_fantasma", "porto", 3, "Ghost Port", "Porto Fantasma", "Rui · Porto",
                    "Take back the smuggling pier. Hit the guards and deliver the marked cargo car.",
                    "Retome o píer de contrabando. Acerte os guardas e entregue o carro de carga marcado.",
                    new[]
                    {
                        Reach("porto", "Reach the smuggling pier", "Chegue ao píer de contrabando"),
                        Combat("porto", 7, "Clear the pier guards", "Limpe os guardas do píer"),
                        Delivery("porto", "Deliver marked cargo car #4", "Entregue o carro de carga marcado #4"),
                        Escape(2, "Escape the port pursuit", "Fuja da perseguição no porto")
                    },
                    new[]
                    {
                        Choice("c9_porto", "Claim the pier (+$7,500)", "Tomar o píer (+$7.500)", "m10_tempestade_mirante", 7500)
                    }),

                Mission("m10_tempestade_mirante", "mirante", 3, "Storm at the Lookout", "Tempestade no Mirante", "Célia · Mirante",
                    "Varela's spotters control the lookout above the city. Climb up, silence them, and recover the radio codes.",
                    "Os olheiros do Varela controlam o mirante acima da cidade. Suba, silencie eles e recupere os códigos de rádio.",
                    new[]
                    {
                        Reach("mirante", "Reach the lookout", "Chegue ao mirante"),
                        Combat("mirante", 6, "Silence the spotters", "Silencie os olheiros"),
                        Loot("mirante", "Recover the radio codes", "Recupere os códigos de rádio"),
                        Decision("mirante", "Choose your next move", "Escolha seu próximo passo")
                    },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "c10_guerra", en = "Call for open war (+$7,800)", pt = "Chamar guerra aberta (+$7.800)", next = "m11_livro_varela", pay = 7800, earns = FlagWarPath, inspector = 1, contact = 2 },
                        new CostaCampaign.Choice { id = "c10_furtivo", en = "Plan a silent strike (+$7,200)", pt = "Planejar um ataque silencioso (+$7.200)", next = "m11_livro_varela", pay = 7200, journalist = 1, contact = 0 }
                    }),

                Mission("m11_livro_varela", "press", 3, "Varela's Book", "O Livro de Varela", "Lia · Imprensa",
                    "The final proof is in the press office: a black book with every bribe in Santa Luz. Get in, take it, and survive the cleanup crew.",
                    "A prova final está no escritório da imprensa: um livro preto com cada propina em Santa Luz. Entre, pegue-o e sobreviva à equipe de limpeza.",
                    new[]
                    {
                        Reach("press", "Reach the press office", "Chegue ao escritório da imprensa"),
                        Combat("press", 6, "Fight through the cleanup crew", "Lute contra a equipe de limpeza"),
                        Loot("press", "Take Varela's black book", "Pegue o livro preto do Varela"),
                        Escape(2, "Escape with the book", "Fuja com o livro")
                    },
                    new[]
                    {
                        Choice("c11_livro", "Secure the black book (+$8,500)", "Garantir o livro preto (+$8.500)", "m12_cerco_vice", 8500)
                    }),

                Mission("m12_cerco_vice", "vice", 3, "Siege of Costa Rosa", "Cerco a Costa Rosa", "Rafa · Costa Rosa",
                    "Varela retreated to Costa Rosa with his last loyalists. Hit hard, break his escort, and force him into the open.",
                    "Varela recuou para Costa Rosa com seus últimos leais. Ataque forte, quebre a escolta dele e force-o a sair do esconderijo.",
                    new[]
                    {
                        Reach("vice", "Reach Costa Rosa", "Chegue a Costa Rosa"),
                        Combat("vice", 8, "Break Varela's outer guard", "Quebre a guarda externa do Varela"),
                        Combat("vice", 6, "Crush the inner escort", "Destrua a escolta interna"),
                        Decision("vice", "Decide Varela's fate", "Decida o destino do Varela")
                    },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "c12_capturar", en = "Capture Varela alive (+$9,000)", pt = "Capturar Varela vivo (+$9.000)", next = "m13_sangue_marina", pay = 9000, earns = FlagCleanPath, inspector = 1, contact = 2 },
                        new CostaCampaign.Choice { id = "c12_exec", en = "End Varela's reign now (+$9,800)", pt = "Acabar com o reinado do Varela agora (+$9.800)", next = "m13_sangue_marina", pay = 9800, earns = FlagWarPath, mechanic = 1, contact = 1 }
                    }),

                Mission("m13_sangue_marina", "marina", 4, "Blood at the Marina", "Sangue na Marina", "Rafa · Marina",
                    "With Varela gone, the vacuum turns bloody. A rival crew is stealing your boats at the marina. Take them down and secure the docks.",
                    "Com Varela fora, o vácuo vira sangue. Uma crew rival está roubando seus barcos na marina. Derrube eles e garanta as docas.",
                    new[]
                    {
                        Reach("marina", "Reach the marina", "Chegue à marina"),
                        Combat("marina", 7, "Defeat the rival crew", "Derrote a crew rival"),
                        Loot("marina", "Recover the stolen cargo", "Recupere a carga roubada"),
                        Escape(2, "Escape the marina shootout", "Fuja do tiroteio na marina")
                    },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "c13_marina", en = "Secure the marina (+$10,000)", pt = "Garantir a marina (+$10.000)", next = "m14_ultima_travessia", pay = 10000, earns = FlagMarinaSecured }
                    }),

                Mission("m14_ultima_travessia", "safehouse", 4, "The Last Crossing", "A Última Travessia", "Duda · Safehouse",
                    "The final run is set. Pick up the cash, deliver the marked executive car and survive one last police sweep.",
                    "A corrida final está pronta. Pegue o dinheiro, entregue o executivo marcado e sobreviva a uma última varredura policial.",
                    new[]
                    {
                        Reach("safehouse", "Reach the safehouse", "Chegue ao esconderijo"),
                        Loot("safehouse", "Collect the emergency cash", "Recolha o dinheiro de emergência"),
                        Delivery("delivery", "Deliver marked executive car #9", "Entregue o executivo marcado #9"),
                        Escape(3, "Survive the final police sweep", "Sobreviva à varredura policial final")
                    },
                    new[]
                    {
                        Choice("c14_travessia", "Prepare for the final move (+$11,000)", "Preparar o movimento final (+$11.000)", "m15_juizo_santa_luz", 11000)
                    }),

                Mission("m15_juizo_santa_luz", "praca", 4, "Judgment in Santa Luz", "Juízo em Santa Luz", "Rafa · Praça",
                    "Every faction wants the black book. Meet them in the plaza, survive the crossfire, and decide what Santa Luz becomes.",
                    "Toda facção quer o livro preto. Encontre-os na praça, sobreviva ao fogo cruzado e decida no que Santa Luz vai se tornar.",
                    new[]
                    {
                        Reach("praca", "Reach Santa Luz plaza", "Chegue à praça de Santa Luz"),
                        Combat("praca", 8, "Survive the crossfire", "Sobreviva ao fogo cruzado"),
                        Combat("praca", 6, "Defeat the last enforcers", "Derrote os últimos capangas"),
                        Decision("praca", "Choose the future of Santa Luz", "Escolha o futuro de Santa Luz")
                    },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "c15_rei", en = "Take the crown of the coast", pt = "Tomar a coroa da costa", next = "m16_mare_alta", pay = 12000, earns = FlagWarPath },
                        new CostaCampaign.Choice { id = "c15_limpa", en = "Hand the book to justice", pt = "Entregar o livro à justiça", next = "m16_mare_alta", pay = 12000, earns = FlagCleanPath, inspector = 1, contact = 2 },
                        new CostaCampaign.Choice { id = "c15_fantasma", en = "Disappear with the proof", pt = "Desaparecer com a prova", next = "m16_mare_alta", pay = 12000, earns = FlagGhostPath }
                    }),

                Mission("m16_mare_alta", "cais", 4, "High Tide", "Maré Alta", "Rafa · Cais",
                    "One last job decides everything. Reach the quay, break the final blockade, and escape Santa Luz's destiny.",
                    "Um último trabalho decide tudo. Chegue ao cais, quebre o bloqueio final e escape do destino de Santa Luz.",
                    new[]
                    {
                        Reach("cais", "Reach the final quay", "Chegue ao cais final"),
                        Combat("cais", 8, "Break the final blockade", "Quebre o bloqueio final"),
                        Escape(3, "Escape the final pursuit", "Fuja da perseguição final"),
                        Decision("cais", "Choose your ending", "Escolha seu final")
                    },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "c16_rei", en = "Rule Santa Luz", pt = "Dominar Santa Luz", next = "end_rei", pay = 15000, needs = FlagWarPath },
                        new CostaCampaign.Choice { id = "c16_limpa", en = "Clean the coast", pt = "Limpar a costa", next = "end_limpa", pay = 15000, needs = FlagCleanPath },
                        new CostaCampaign.Choice { id = "c16_fantasma", en = "Vanish into the horizon", pt = "Sumir no horizonte", next = "end_fuga", pay = 15000, needs = FlagGhostPath },
                        new CostaCampaign.Choice { id = "c16_rei_fallback", en = "Claim what's left", pt = "Ficar com o que sobrou", next = "end_rei", pay = 12000, excludes = FlagWarPath | FlagCleanPath | FlagGhostPath }
                    }),

                Ending("end_rei", 1, "King of the Coast", "Rei do Litoral", "Campanha concluída",
                    "Santa Luz kneels. The docks, the hotels, and the highway answer to your name.",
                    "Santa Luz se curva. Os cais, os hotéis e a rodovia respondem ao seu nome."),
                Ending("end_limpa", 2, "Clean Coast", "Costa Limpa", "Campanha concluída",
                    "The black book burns the old empire. Santa Luz gets a chance to breathe again.",
                    "O livro preto queima o velho império. Santa Luz ganha a chance de respirar de novo."),
                Ending("end_fuga", 3, "Ghost Tide", "Maré Fantasma", "Campanha concluída",
                    "You disappear with the proof, the cash, and the last laugh. Santa Luz never sees you coming again.",
                    "Você some com a prova, o dinheiro e a última risada. Santa Luz nunca mais te vê chegando.")
            };
            var resgate = Array.Find(nodes, no => no.id == "m2_divida_sangue");
            var anterior = resgate.dialogue[0];
            resgate.dialogue = new[]
            {
                new CostaCampaign.ConditionalDialogue
                {
                    flags = FlagLiaManifest,
                    en = "Lia: I got the manifest to the newsroom. Duda disappeared near the port warehouse. Stay behind the loading concrete until you spot the marked car.",
                    pt = "Lia: O manifesto chegou à redação. Duda sumiu perto do galpão do porto. Fica atrás do concreto da doca até avistar o carro marcado."
                },
                new CostaCampaign.ConditionalDialogue
                {
                    flags = FlagRuiManifest,
                    en = "Rui: That manifest bought us a lead. They dragged Duda into the port warehouse. Get the key and bring the marked car to my workshop.",
                    pt = "Rui: O manifesto comprou uma pista. Arrastaram a Duda pro galpão do porto. Pega a chave e traz o carro marcado pra minha oficina."
                },
                anterior
            };
            return new CostaCampaign(MareBaixa, ComVeiculos(ComArcoPortuario(ComEpilogo(ComFesta(ComApagao(nodes))))));
        }

        private static CostaCampaign.Node[] ComVeiculos(CostaCampaign.Node[] nodes)
        {
            if (nodes == null) return null;
            foreach (var node in nodes)
                foreach (var stage in node?.stages ?? Array.Empty<CostaCampaign.Stage>())
                    if (stage?.type == CostaCampaign.StageType.VehicleDelivery && stage.vehicleId < 0)
                        stage.vehicleId = node.id switch
                        {
                            "m2_divida_sangue" => 2,
                            "m4_comboio_fantasma" => 13,
                            "m9_porto_fantasma" => 4,
                            "m14_ultima_travessia" => 9,
                            _ => -1
                        };
            return nodes;
        }

        private static CostaCampaign.Node[] ComApagao(CostaCampaign.Node[] original)
        {
            if (original == null || Array.Exists(original, no => no?.id == Apagao))
                return original;
            var anterior = Array.Find(original, no => no?.id == "m2_divida_sangue");
            if (anterior?.choices == null || !Array.Exists(original, no => no?.id == "m3_correio_noturno"))
                return original;
            bool liga = false;
            foreach (var escolha in anterior.choices)
                if (escolha != null && !escolha.optional && escolha.next == "m3_correio_noturno")
                {
                    escolha.next = Apagao;
                    liga = true;
                }
            if (!liga)
                liga = Array.Exists(anterior.choices, escolha => escolha?.next == Apagao);
            if (!liga)
                return original;
            var missao = Mission(Apagao, "praca", 1, "A Night Without Lights", "Uma Noite Sem Luz", "Lia · Praça",
                "The power fails across Calado. Duda has a spare battery at the workshop, but Rui won't ask her for help. Put them on the same radio channel and bring the plaza back to life.",
                "Um apagão atinge Calado. Duda guardou uma bateria na oficina, mas Rui não quer pedir a ajuda dela. Coloque os dois na mesma frequência e devolva a luz à praça.",
                new[] {
                    Contato("praca", "Lia", "Find Lia beside the plaza kiosk", "Encontre Lia junto ao quiosque da praça",
                        "Lia: The square's gone dark. Duda has a spare battery at the workshop.",
                        "Lia: A praça apagou. A Duda tem uma bateria reserva na oficina."),
                    Contato("oficina", "Duda", "Pick up Duda's spare battery", "Busque a bateria reserva de Duda",
                        "Duda: Tell Rui I kept his old radio tuned. I'll be listening.",
                        "Duda: Diz pro Rui que deixei o rádio velho na frequência dele. Vou escutar."),
                    Contato("praca", "Rui", "Meet Rui at the plaza and restore the lights", "Encontre Rui na praça e devolva a luz",
                        "Rui: Duda? I hear you. There. The first lantern's back.",
                        "Rui: Duda? Tô te ouvindo. Pronto, a primeira luz voltou.")
                },
                new[] { Choice("calado_apagao_fechar", "Bring the plaza back to life", "Confirmar que a praça voltou",
                    "m3_correio_noturno", 0) });
            missao.etapasPorMarco = true;
            var resultado = new CostaCampaign.Node[original.Length + 1];
            Array.Copy(original, resultado, original.Length);
            resultado[original.Length] = missao;
            return resultado;
        }

        private static CostaCampaign.Node[] ComFesta(CostaCampaign.Node[] original)
        {
            if (original == null || Array.Exists(original, no => no?.id == FestaOuAmizade))
                return original;
            var correio = Array.Find(original, no => no?.id == "m3_correio_noturno");
            var comboio = Array.Find(original, no => no?.id == "m4_comboio_fantasma");
            if (correio?.choices == null || comboio?.stages == null)
                return original;
            bool liga = false;
            foreach (var escolha in correio.choices)
                if (escolha != null && !escolha.optional && escolha.next == comboio.id)
                {
                    escolha.next = FestaOuAmizade;
                    liga = true;
                }
            if (!liga)
                liga = Array.Exists(correio.choices, escolha => escolha?.next == FestaOuAmizade);
            if (!liga)
                return original;
            var contato = Contato("oficina", "Lia",
                "Meet the contact you stood by", "Encontre quem você apoiou",
                "Lia: The square was packed. They passed the hat to thank you. Rui is waiting further up the highway.",
                "Lia: A praça lotou. Passaram o chapéu pra te agradecer. O Rui te espera mais acima na rodovia.");
            contato.requiresAnyFlag = FlagFesta | FlagAmizade;
            contato.alternateFlag = FlagAmizade;
            contato.alternateSpeaker = "Duda";
            contato.alternateEn = "Duda: Thanks for staying. I fixed the radio and put in a good word with the workshop.";
            contato.alternatePt = "Duda: Valeu por ficar. Consertei o rádio e falei bem de ti na oficina.";
            if (!Array.Exists(comboio.stages, etapa => etapa?.requiresAnyFlag == contato.requiresAnyFlag))
            {
                var etapas = new CostaCampaign.Stage[comboio.stages.Length + 1];
                etapas[0] = contato;
                Array.Copy(comboio.stages, 0, etapas, 1, comboio.stages.Length);
                comboio.stages = etapas;
                comboio.etapasPorMarco = true;
                if (comboio.choices != null)
                    foreach (var escolha in comboio.choices)
                        if (escolha?.id == "c4_comboio" && escolha.bonusFlags == 0)
                        {
                            escolha.bonusFlags = FlagFesta;
                            escolha.bonusPay = 350;
                        }
            }
            var novo = Mission(FestaOuAmizade, "praca", 1, "One Night, Two Promises", "Uma Noite, Duas Promessas", "Lia e Duda · Praça",
                "The reopened square needs someone to run the soundcheck, but Duda wants you there when she reopens the workshop. Tonight the two promises overlap.",
                "A praça recém-reaberta precisa de alguém na passagem de som, mas Duda quer você junto na reabertura da oficina. Hoje os dois horários batem.",
                new[] { Decision("praca", "Meet Lia and decide where to spend the evening",
                    "Encontre Lia e decida onde passar a noite") },
                new[]
                {
                    new CostaCampaign.Choice { id = "calado_escolha_festa", en = "Keep the show on in the plaza", pt = "Garantir o show na praça",
                        next = comboio.id, earns = FlagFesta, journalist = 1 },
                    new CostaCampaign.Choice { id = "calado_escolha_amizade", en = "Stand by Duda at the workshop", pt = "Ficar com Duda na oficina",
                        next = comboio.id, earns = FlagAmizade, mechanic = 1 }
                });
            var resultado = new CostaCampaign.Node[original.Length + 1];
            Array.Copy(original, resultado, original.Length);
            resultado[original.Length] = novo;
            return resultado;
        }

        private static CostaCampaign.Node[] ComEpilogo(CostaCampaign.Node[] original)
        {
            if (original == null || Array.Exists(original, no => no?.id == CostaCampaign.InicioEpilogo))
                return original;
            string rei = Array.Find(original, no => no?.ending == 1 && !no.soloOnly)?.id;
            string limpo = Array.Find(original, no => no?.ending == 2 && !no.soloOnly)?.id;
            string fuga = Array.Find(original, no => no?.ending == 3 && !no.soloOnly)?.id;
            if (rei == null || limpo == null || fuga == null)
                return original;
            var cais = Contato("cais", "Rui", "Hear what changed at the quay", "Ouça o que mudou no cais",
                "Rui: They put up a new sign. The pier's taking shifts again, but people are still getting used to the deal.",
                "Rui: Botaram placa nova. Os turnos voltaram, mas o pessoal ainda tá se acostumando com o acordo.");
            cais.alternateFlag = CostaCampaign.EpilogoCostaLimpa;
            cais.alternateSpeaker = "Lia";
            cais.alternateEn = "Lia: First shift with the books open. It feels different here today.";
            cais.alternatePt = "Lia: Primeiro turno com as contas abertas. O cais tá diferente hoje.";
            var praca = Contato("praca", "Duda", "Return to the plaza and hear Duda", "Volte à praça e ouça Duda",
                "Duda: Listen. People are talking about music again, not who owns the street.",
                "Duda: Escuta. O assunto voltou a ser música, não quem manda na rua.");
            praca.alternateFlag = FlagFesta;
            praca.alternateSpeaker = "Lia";
            praca.alternateEn = "Lia: They're keeping the stage. That night convinced them the plaza was worth looking after.";
            praca.alternatePt = "Lia: Vão manter o palco. Aquela noite mostrou que valia cuidar da praça.";
            var mirante = Contato("mirante", "Lia", "Take one last look from the lookout", "Olhe a cidade mais uma vez do mirante",
                "Lia: Some mornings the city looks exactly the same. That doesn't mean nothing changed.",
                "Lia: Tem manhã em que a cidade parece a mesma. Não quer dizer que nada mudou.");
            mirante.alternateFlag = CostaCampaign.EpilogoFantasma;
            mirante.alternateSpeaker = "Duda";
            mirante.alternateEn = "Duda: No one's expecting you down there. Stay a minute, then go where you want.";
            mirante.alternatePt = "Duda: Ninguém tá te esperando lá embaixo. Fica mais um minuto e depois vai pra onde quiser.";
            if (rei == "cl2_imperio")
            {
                // O jogador pode ter chegado sem Rui ou Lia. Só atribuir
                // falas a contatos que o desfecho não contradiz.
                cais.speaker = "Estivador";
                cais.responseEn = "Dockworker: The shifts are back. Who keeps the books now?";
                cais.responsePt = "Estivador: Os turnos voltaram. Mas quem fica com os livros agora?";
                cais.alternateSpeaker = "Estivador";
                cais.alternateEn = "Dockworker: First shift with the books open. Anyone can read them now.";
                cais.alternatePt = "Estivador: Primeiro turno com as contas abertas. Agora qualquer um pode ler.";
                mirante.speaker = "Duda";
                mirante.responseEn = "Duda: Look at those lights. Tomorrow, someone has to answer for what's happening down there.";
                mirante.responsePt = "Duda: Olha essas luzes. Amanhã alguém vai ter que responder pelo que acontece lá embaixo.";
            }
            const string segunda = "calado_epilogo_praca", ultima = "calado_epilogo_mirante";
            var epilogo = new[]
            {
                Epilogo(CostaCampaign.InicioEpilogo, "cais", "The First Shift", "O Primeiro Turno", "Cais",
                    "Visit the quay before heading back across the city.", "Visite o cais antes de cruzar a cidade outra vez.",
                    cais, new[] { Choice("calado_epilogo_ouvir_cais", "Head to the plaza", "Seguir até a praça", segunda, 0) }),
                Epilogo(segunda, "praca", "The Square Again", "A Praça de Novo", "Praça",
                    "See what people made of the square after that night.", "Veja como ficou a praça depois daquela noite.",
                    praca, new[] { Choice("calado_epilogo_ouvir_praca", "Drive up to the lookout", "Subir até o mirante", ultima, 0) }),
                Epilogo(ultima, "mirante", "Above It All", "Acima de Tudo", "Mirante",
                    "Look back at Santa Luz one last time.", "Veja Santa Luz do alto uma última vez.",
                    mirante, new[] { FechoEpilogo("rei", rei, CostaCampaign.EpilogoRei),
                        FechoEpilogo("limpa", limpo, CostaCampaign.EpilogoCostaLimpa),
                        FechoEpilogo("fantasma", fuga, CostaCampaign.EpilogoFantasma) })
            };
            var resultado = new CostaCampaign.Node[original.Length + epilogo.Length];
            Array.Copy(original, resultado, original.Length);
            Array.Copy(epilogo, 0, resultado, original.Length, epilogo.Length);
            return resultado;
        }

        private static CostaCampaign.Node Epilogo(string id, string marco, string en, string pt, string pessoa,
            string prosaEn, string prosaPt, CostaCampaign.Stage etapa, CostaCampaign.Choice[] escolhas)
        {
            var no = Mission(id, marco, 4, en, pt, pessoa, prosaEn, prosaPt, new[] { etapa }, escolhas);
            no.soloOnly = true;
            return no;
        }

        private static CostaCampaign.Choice FechoEpilogo(string id, string final, int requer) => new()
        {
            id = "calado_epilogo_concluir_" + id, en = "Close the chapter", pt = "Fechar o capítulo",
            next = final, needs = requer, earns = CostaCampaign.EpilogoConcluido
        };

        private static CostaCampaign.Stage Proteger(CostaCampaign.Stage etapa, string pessoa)
        {
            etapa.protegido = pessoa;
            return etapa;
        }

        private static CostaCampaign.Stage Contato(string marco, string pessoa, string en, string pt,
            string respostaEn, string respostaPt) => new()
        {
            type = CostaCampaign.StageType.WorldContact, anchor = marco, speaker = pessoa, protegido = pessoa,
            en = en, pt = pt, responseEn = respostaEn, responsePt = respostaPt
        };

        private static CostaCampaign.Node[] ComArcoPortuario(CostaCampaign.Node[] baseNodes)
        {
            if (baseNodes == null)
                return null;
            var arco = new[]
            {
                Solo(Mission(CostaCampaign.InicioPorto, "porto_radio", 5, "Dock Shift", "Turno do Cais", "Lia · Porto",
                    "The dock crews are locked out. Get the shift records from the radio shed and decide who will run the pier.",
                    "As equipes foram barradas no cais. Pegue os registros no posto de rádio e decida quem vai operar o píer.",
                    new[] { Reach("porto_radio", "Reach the radio shed", "Chegue ao posto de rádio"),
                        Loot("porto_radio", "Recover the shift records", "Recupere os registros do turno") },
                    new[]
                    {
                        new CostaCampaign.Choice { id = "porto_escolha_coop", en = "Back the dockworker cooperative", pt = "Apoiar a cooperativa dos estivadores",
                            next = "porto_fase_coop", earns = CostaCampaign.RotaCooperativa },
                        new CostaCampaign.Choice { id = "porto_escolha_oficina", en = "Back the independent mechanics", pt = "Apoiar os mecânicos independentes",
                            next = "porto_fase_oficina", earns = CostaCampaign.RotaOficina }
                    })),
                MissaoOperacao(true),
                MissaoOperacao(false),
                MissaoParceria(true, false), MissaoParceria(false, false),
                MissaoParceria(true, true), MissaoParceria(false, true),
                MissaoAbertura(true),
                MissaoAbertura(false),
                Solo(Ending("porto_final_coop", 4, "The Open Pier", "O Píer Aberto", "Lia · Cooperativa",
                    "The pier is open again. Lia will keep a first-aid post at the harbor.",
                    "O píer voltou a abrir. Lia manterá um posto de primeiros socorros no porto.")),
                Solo(Ending("porto_final_oficina", 5, "Independent Harbor", "Porto Independente", "Rui · Oficina",
                    "Rui kept the gate open. His crew will supply ammunition at the harbor.",
                    "Rui manteve o portão aberto. A equipe dele fornecerá munição no porto."))
            };
            var all = new CostaCampaign.Node[baseNodes.Length + arco.Length];
            Array.Copy(baseNodes, all, baseNodes.Length);
            Array.Copy(arco, 0, all, baseNodes.Length, arco.Length);
            return all;
        }

        private static CostaCampaign.Node MissaoOperacao(bool cooperativa)
        {
            string id = cooperativa ? "porto_fase_coop" : "porto_fase_oficina";
            string acesso = cooperativa ? "porto_grade" : "porto_gerador";
            string frente = cooperativa ? "porto_patio" : "porto_estiva";
            return Solo(Mission(id, acesso, 5, "Two Stations", "Duas Frentes", cooperativa ? "Lia e Rafa" : "Rui e Rafa",
                "Rafa opens the approach. Switch to your ally to release the loading bay. Meet Rafa at the open gate.",
                "Rafa abre o acesso. Assuma o aliado para liberar o pátio de carga e retome Rafa junto ao portão aberto.",
                new[]
                {
                    Frente(acesso, frente, 1, "Authorize entry and switch to the ally", "Autorize a entrada e assuma o aliado"),
                    Loot(frente, "Release the loading bay", "Libere o pátio de carga"),
                    Frente(frente, acesso, 2, "Switch back to Rafa", "Retome Rafa no portão"),
                    Decision(acesso, "Confirm the gate is clear", "Confirme o portão liberado")
                },
                new[] { Choice("porto_operacao_" + id, "Proceed to the pier", "Prossiga ao píer",
                    cooperativa ? "porto_parceria_coop" : "porto_parceria_oficina", 900) }));
        }

        internal static bool FrenteDaCooperativa(string id) =>
            id is "porto_fase_coop" or "porto_parceria_coop" or "porto_entrega_coop";

        private static CostaCampaign.Node MissaoParceria(bool cooperativa, bool entrega)
        {
            string rota = cooperativa ? "coop" : "oficina";
            string id = (entrega ? "porto_entrega_" : "porto_parceria_") + rota;
            string retorno = entrega ? "porto_grade" : "porto_radio";
            string alvo = cooperativa ? (entrega ? "porto_estiva" : "porto_patio") :
                (entrega ? "porto_patio" : "porto_gerador");
            string nome = cooperativa ? "Lia" : "Rui";
            CostaCampaign.Stage tarefa = cooperativa
                ? entrega
                    ? Contato(alvo, "Joana", "Lia · Confirm the handover with Joana", "Lia · Confirme a passagem com Joana",
                        "Joana: With the crew clear, Rafa can cross the main gate.", "Joana: Com a equipe fora do pátio, o Rafa pode cruzar o portão.")
                    : Contato(alvo, "Beto", "Lia · Meet the dockworkers", "Lia · Encontre os estivadores",
                        "Beto: Here is the shift list. Joana will clear the loading lane.", "Beto: Aqui está a lista do turno. A Joana libera a faixa de carga.")
                : entrega
                    ? Contato(alvo, "Téo", "Rui · Check the gate circuit with Téo", "Rui · Confira o circuito do portão com Téo",
                        "Téo: The gate can stay open. Have Rafa retrieve the permit.", "Téo: O portão já pode ficar aberto. Pede pro Rafa buscar a autorização.")
                    : Loot(alvo, "Rui · Collect the workshop test kit", "Rui · Pegue o estojo de teste da oficina");
            return Solo(Mission(id, retorno, 5, entrega ? "The Last Shift" : "Across the Pier",
                entrega ? "Último Turno" : "Do Outro Lado do Píer", "Rafa e " + nome,
                entrega ? "Confirm the handover from both sides before Rafa secures the permit." :
                    "Rafa holds the approach while your partner works with their own crew.",
                entrega ? "Confirme a passagem dos dois lados antes de Rafa buscar a autorização." :
                    "Rafa segura o acesso enquanto seu parceiro resolve a situação com a própria equipe.",
                new[] {
                    Frente(retorno, alvo, 1, "Switch from Rafa to " + nome, "Troque de Rafa para " + nome),
                    tarefa,
                    Frente(alvo, retorno, 2, "Report back and switch to Rafa", "Passe o recado e retome Rafa"),
                    Decision(retorno, "Rafa · Check the handover board", "Rafa · Confira o quadro de passagem")
                },
                new[] { Choice(id + "_fechar", "Continue with both crews", "Prosseguir com as duas equipes",
                    (entrega ? "porto_abertura_" : "porto_entrega_") + rota, entrega ? 320 : 280) }));
        }

        private static CostaCampaign.Node MissaoAbertura(bool cooperativa)
        {
            string local = cooperativa ? "porto_patio" : "porto_estiva";
            string rota = cooperativa ? "coop" : "oficina";
            return Solo(Mission("porto_abertura_" + rota, local, 5, "Opening the Gate", "Portão Aberto", "Rafa · Porto",
                "Secure the site, recover the opening permit and hand the port back to the crew you chose.",
                "Proteja o local, recupere a autorização e devolva o porto à equipe que você escolheu.",
                new[]
                {
                    Combat(local, cooperativa ? 3 : 4, "Secure the pier", "Proteja o píer"),
                    Loot(local, "Recover the opening permit", "Recupere a autorização de abertura"),
                    Decision(local, "Hand over the keys", "Entregue as chaves")
                },
                new[] { Choice("porto_fim_" + rota, "Open the gate", "Abra o portão", "porto_final_" + rota, 1700) }));
        }

        private static CostaCampaign.Stage Frente(string anchor, string transfer, int character, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.PortSwitch, anchor = anchor, transfer = transfer, targetCount = character, en = en, pt = pt
        };

        private static CostaCampaign.Node Solo(CostaCampaign.Node node)
        {
            node.soloOnly = true;
            node.act = 5;
            return node;
        }

        private static CostaCampaign.Node Mission(string id, string anchor, int act, string en, string pt,
            string speaker, string dialogueEn, string dialoguePt, CostaCampaign.Stage[] stages,
            CostaCampaign.Choice[] choices) => new()
        {
            id = id, anchor = anchor, act = act, objective = "action", en = en, pt = pt, speaker = speaker,
            dialogue = new[]
            {
                new CostaCampaign.ConditionalDialogue { en = dialogueEn, pt = dialoguePt }
            },
            stages = stages, choices = choices
        };

        private static CostaCampaign.Node Ending(string id, int ending, string en, string pt, string speaker,
            string dialogueEn, string dialoguePt) => new()
        {
            id = id, ending = ending, act = 4, en = en, pt = pt, speaker = speaker,
            dialogue = new[]
            {
                new CostaCampaign.ConditionalDialogue { en = dialogueEn, pt = dialoguePt }
            },
            choices = Array.Empty<CostaCampaign.Choice>()
        };

        private static CostaCampaign.Choice Choice(string id, string en, string pt, string next, int pay) => new()
        {
            id = id, en = en, pt = pt, next = next, pay = pay
        };

        private static CostaCampaign.Stage Reach(string anchor, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.ReachLocation, anchor = anchor, en = en, pt = pt, targetCount = 1
        };

        private static CostaCampaign.Stage Combat(string anchor, int count, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.CombatEliminate, anchor = anchor, en = en, pt = pt, targetCount = count
        };

        private static CostaCampaign.Stage Delivery(string anchor, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.VehicleDelivery, anchor = anchor, en = en, pt = pt, targetCount = 1
        };

        private static CostaCampaign.Stage Loot(string anchor, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.LootCollect, anchor = anchor, en = en, pt = pt, targetCount = 1
        };

        private static CostaCampaign.Stage Escape(int wanted, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.EscapePolice, en = en, pt = pt, targetCount = 1, wantedStars = wanted
        };

        private static CostaCampaign.Stage Decision(string anchor, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.KeyChoice, anchor = anchor, en = en, pt = pt, targetCount = 1
        };

        internal const string OndaCurta = "cl2_onda_curta";

        // Desvio depois de Vidro Quebrado. O carro da gravação é o mesmo do
        // capítulo 6; só o primeiro cruzamento na rodovia liga o relógio.
        private static CostaCampaign.Node MissaoOndaCurta()
        {
            const int carro = 13;
            return Mission(OndaCurta, "press", 2, "Shortwave", "Onda Curta", "Tomé",
                "There’s a distress call under the engine noise. Gaspar can tune in from that car.",
                "Tem um pedido de socorro por baixo do ronco do motor. Gaspar consegue sintonizar no carro.",
                new[]
                {
                    Contato("delivery", "Gaspar", "Get the receiver from Gaspar at the warehouse",
                        "Busque o receptor com Gaspar no galpão",
                        "Gaspar: Same car. Once you pass the highway sign, the backup battery kicks in.",
                        "Gaspar: Use o mesmo carro. Passou da placa da rodovia, começa a contar a bateria."),
                    new CostaCampaign.Stage
                    {
                        type = CostaCampaign.StageType.DriveGate, vehicleId = carro, anchor = "saida_santa_luz",
                        en = "Drive the marked car past the Santa Luz exit",
                        pt = "Cruze a saída de Santa Luz no carro marcado"
                    },
                    new CostaCampaign.Stage
                    {
                        type = CostaCampaign.StageType.DriveGate, vehicleId = carro, anchor = "desvio_oeste",
                        transfer = "desvio_leste", timeLimit = 55f, limiteDeLeituraKmh = 40,
                        en = "Pick up the signal · either side road, up to 40 km/h",
                        pt = "Capte o sinal · qualquer via lateral, até 40 km/h"
                    },
                    new CostaCampaign.Stage
                    {
                        type = CostaCampaign.StageType.VehicleDelivery, vehicleId = carro, anchor = "plaza", timeLimit = 90f,
                        en = "Signal locked! Stop at the square before the battery dies",
                        pt = "Sinal captado! Pare na praça antes que a bateria acabe"
                    },
                    Contato("press", "Tomé", "Take the recording to Tomé at the press office",
                        "Leve a gravação ao Tomé na redação",
                        "Tomé: That bell… They’re stuck on the pier! Get Duda on the line.",
                        "Tomé: Esse sino… Estão presos no píer! Chama a Duda."),
                    Decision("press", "Call Duda on foot outside the press office",
                        "Ligue para Duda na porta da redação")
                },
                new[] { Choice("cl2_onda_curta_fim", "Send the pier location to Duda",
                    "Passar a localização do píer para Duda", "cl2_07", 1800) });
        }

        [ContextMenu("Validar campanha")]
        private void ValidateCampaign()
        {
            try
            {
                var auditoria = Compile().AuditarEscolhas();
                if (auditoria.bloqueio != null)
                {
                    Debug.LogError("Fluxo de escolhas bloqueado: " + auditoria.bloqueio, this);
                    return;
                }
                Debug.Log($"Campanha: {auditoria.estados} estados de decisão e {auditoria.finais} chegadas a final verificadas.", this);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError(exception.Message, this);
            }
        }
    }
}
