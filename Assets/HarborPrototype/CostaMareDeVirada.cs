using System;
using UnityEngine;
using static CostaLivre.CostaCampaign;
using static CostaLivre.CostaCampaign.StageType;

namespace CostaLivre
{
    internal static class CostaPlanoDoCais
    {
        internal const float Duracao = 8.4f;
        internal static bool PodePular(float tempo) => tempo > .65f;

        // O relógio da câmera não depende do timeScale da simulação. O
        // chamador só avança a cena em foco e fora dos menus.
        internal static bool Encerrar(float tempo, bool pular) =>
            !float.IsFinite(tempo) || tempo >= Duracao || pular && PodePular(tempo);

        internal static float Avanco(float t, float inicio, float fim)
        {
            float x = Math.Clamp((t - inicio) / (fim - inicio), 0f, 1f);
            return x * x * (3f - 2f * x);
        }

        // O cruzamento da rota é um segmento curto, não um disco amostrado
        // somente no fim do quadro. Não aceite saltos de posição como condução.
        internal static bool Cruzou(float x0, float z0, float x1, float z1, float x, float z)
        {
            float dx = x1 - x0, dz = z1 - z0;
            float d2 = dx * dx + dz * dz;
            float u = d2 < .0001f || d2 > 18f * 18f ? 1f :
                Math.Clamp(((x - x0) * dx + (z - z0) * dz) / d2, 0f, 1f);
            float a = x0 + u * dx - x, b = z0 + u * dz - z;
            return a * a + b * b <= 64f;
        }

        internal static int Fala(float t) => t < 2.9f ? 0 : t < 5.6f ? 1 : 2;
    }

    // Só a Maré tem trechos cronometrados entre portões. Uma nova tentativa
    // parte da passagem já conquistada, nunca do destino que ainda falta.
    internal struct CostaTrechoDaMare
    {
        internal Vector3? Partida { get; private set; }
        internal bool Aguardando { get; private set; }

        internal static CostaTrechoDaMare Em(Node no, int etapa, int flags, Vector3 passagem)
        {
            var etapas = no?.stages;
            if (!CostaMareDeVirada.Pertence(no?.id) || etapas == null || etapa <= 0 || etapa >= etapas.Length ||
                etapas[etapa]?.type != DriveGate || !(etapas[etapa].timeLimit > 0f) ||
                etapas[etapa - 1]?.type != DriveGate) return default;

            var anterior = etapas[etapa - 1];
            if (!CostaCampaign.TryPoint(anterior.anchor, out Vector3 inicio)) return default;
            if ((anterior.alternateFlag == 0 || (flags & anterior.alternateFlag) != 0) &&
                CostaCampaign.TryPoint(anterior.transfer, out Vector3 atalho) && CostaJobs.Near(passagem, atalho, 24f))
                inicio = atalho;
            return new CostaTrechoDaMare { Partida = inicio };
        }

        internal void Reiniciar() => Aguardando = Partida.HasValue;

        internal bool AguardarLargada(Vector3 jogador, bool dirigindo)
        {
            if (!Aguardando) return false;
            if (dirigindo && Math.Abs(jogador.y - Partida.Value.y) <= 1.5f && CostaJobs.Near(jogador, Partida.Value, 8f))
                Aguardando = false;
            // O delta deste quadro é anterior à largada.
            return true;
        }
    }

    // Portões do circuito e da rodovia são discos no pavimento, não colunas
    // infinitas. Só unimos posições consecutivas do mesmo veículo na mesma etapa.
    internal struct CostaPassagemDeCarro
    {
        private Vector3 anterior;
        private bool continua;
        private int veiculo;

        internal bool Observar(Vector3 atual, int id, Vector3 marco, Vector3? desvio)
        {
            if (!CostaCampaignExecution.Point(atual))
            {
                this = default;
                return false;
            }
            Vector3 de = continua && veiculo == id ? anterior : atual;
            anterior = atual;
            veiculo = id;
            continua = true;
            return Cruzou(de, atual, marco) || desvio is Vector3 outro && Cruzou(de, atual, outro);
        }

        private static bool Cruzou(Vector3 de, Vector3 ate, Vector3 marco)
        {
            if (Math.Abs(ate.y - marco.y) > 1.5f) return false;
            if (Math.Abs(de.y - marco.y) > 1.5f) de = ate;
            return CostaPlanoDoCais.Cruzou(de.x, de.z, ate.x, ate.z, marco.x, marco.z);
        }
    }

    // Um resultado vale somente para a execução e a etapa que abriram
    // o palco. Repetir, sair ou carregar outro save não transfere a vitória.
    internal struct CostaEntradaDePalco
    {
        private string execucao, atividade;
        private int etapa;
        private bool completa;

        internal void Abrir(string id, int indice, string token)
        {
            this = default;
            if (string.IsNullOrEmpty(id) || indice < 0 ||
                token != CostaMareDeVirada.Duelo && token != CostaMareDeVirada.Show) return;
            execucao = id;
            etapa = indice;
            atividade = token;
        }

        private bool Coincide(string id, int indice, string token) =>
            execucao != null && execucao == id && indice == etapa && atividade == token;

        internal void Fechar(string id, int indice, string token, bool resultado, bool venceu)
        {
            // O refrão permite continuar a história com qualquer nota; o duelo
            // exige vitória. Nenhum caminho aqui concede prêmio ou pontuação.
            if (resultado && Coincide(id, indice, token) && (token == CostaMareDeVirada.Show || venceu))
                completa = true;
            else
                this = default;
        }

        internal bool Consumir(string id, int indice, string token)
        {
            if (!completa) return false;
            bool valida = Coincide(id, indice, token);
            this = default;
            return valida;
        }
    }

    internal static class CostaMareDeVirada
    {
        internal const string Primeiro = "mare_01";
        internal const string Frete = "ultimo_frete", Show = "gnarly", Duelo = "dio";
        private const int Amigo = 1 << 11, Manifesto = 1 << 12, Abrigo = 1 << 13, Depoimento = 1 << 14, Caminho = 1 << 15;
        internal static bool Pertence(string id) => id?.StartsWith("mare_", StringComparison.Ordinal) == true;
        internal static bool Enquadrada(Vector3 tela) => tela.z is >= .1f and <= 55f &&
            tela.x is >= .19f and <= .81f && tela.y is >= .15f and <= .85f;

        private static string Id(int n) => n < 17 ? $"mare_{n:00}" : "mare_final";
        private static Stage At(StageType type, string anchor, string en, string pt) => new() { type = type, anchor = anchor, en = en, pt = pt };
        private static Stage Falar(string anchor, string nome, string en, string pt, string msgEn, string msgPt)
        {
            var s = At(WorldContact, anchor, en, pt);
            s.speaker = nome; s.responseEn = msgEn; s.responsePt = msgPt;
            return s;
        }
        private static Stage Evento(string anchor, string token, string en, string pt)
        {
            var s = At(CampaignActivity, anchor, en, pt);
            s.transfer = token; return s;
        }
        private static Stage Rota(string anchor, string alternative, string en, string pt, int vehicle = -1, int flag = 0)
        {
            var s = At(DriveGate, anchor, en, pt);
            s.transfer = alternative; s.vehicleId = vehicle; s.alternateFlag = flag; return s;
        }
        private static Stage Foto(string anchor, string subject, string en, string pt)
        {
            var s = At(Photograph, anchor, en, pt);
            s.transfer = subject; return s;
        }
        private static Stage Escolta(string anchor, string en, string pt, int vehicle = -1, float tempo = 0)
        {
            var s = At(DriveGate, anchor, en, pt); s.vehicleId = vehicle; s.timeLimit = tempo; return s;
        }
        private static Choice Escolha(int n, string sufixo, string en, string pt, int earns = 0, int contact = 0, int trust = 0)
        {
            return new Choice { id = Id(n) + "_" + sufixo, en = en, pt = pt, next = Id(n + 1), earns = earns, contact = contact,
                pay = n is 1 or 2 or 7 or 16 ? 0 : 400 + 125 * n,
                journalist = contact == 0 ? trust : 0, mechanic = contact == 1 ? trust : 0, inspector = contact == 2 ? trust : 0 };
        }
        private static Node Cap(int n, string anchor, string en, string pt, string speaker, Stage[] stages, Choice[] choices = null) =>
            new() { id = Id(n), anchor = anchor, en = en, pt = pt, speaker = speaker, act = 1 + (n - 1) / 4,
                stages = stages, etapasPorMarco = true,
                choices = choices ?? new[] { Escolha(n, "seguir", "Continue", "Continuar") } };

        internal static Node[] Build() => new[]
        {
            Cap(1, "mare_lanchonete", "Last Delivery of the Night", "O Último Frete da Noite", "Rui · Orla", new[]
            {
                Evento("mare_lanchonete", Frete, "Take Rui's van and deliver the mixing desk", "Leve a mesa de som na Kombi do Rui"),
                Falar("mare_orla", "Lia", "Meet Lia when the pier lights return", "Encontre Lia quando o píer acender",
                    "Lia: There! The whole shore goes dark except the ferry. Find the breaker behind the stage.", "Lia: Olha! Apagou a orla toda, menos a barca. O disjuntor fica atrás do palco.")
            }),
            Cap(2, "mare_show", "Gnarly: Emergency Lights", "Gnarly: Luz de Emergência", "Manon e Daniela · Palco", new[]
            {
                At(LootCollect, "mare_quadro", "Reconnect the emergency lighting", "Religue o quadro de iluminação"),
                Evento("mare_show", Show, "Play Gnarly with Manon and Daniela", "Jogue Gnarly com Manon e Daniela"),
                Falar("mare_show", "Lia", "Talk to Lia backstage", "Fale com Lia nos bastidores",
                    "Lia: They told me the ferry stopped running. I just saw its lights.", "Lia: Disseram que a barca não saía mais. Acabei de ver as luzes dela.")
            }),
            Cap(3, "marina", "The 00:17 Ferry", "A Barca das 00:17", "Lia · Marina", new[]
            {
                At(ReachLocation, "marina", "Reach the shoreline lookout", "Chegue ao ponto de observação da marina"),
                Foto("mare_foto_pier", "mare_alvo_pier", "From the pier gate, frame the orange crate and use the camera", "No portão do píer, enquadre a caixa laranja e use a câmera"),
                Falar("estaleiro", "Lia", "Show Lia the port equipment", "Mostre as fotos do equipamento a Lia",
                    "Lia: Those inventory tags belong to the city. Why move the generators now?", "Lia: Esses lacres são da prefeitura. Por que tirar os geradores justo agora?")
            }),
            Cap(4, "oficina", "Workshop Key", "Chave da Oficina", "Rui · Oficina", new[]
            {
                Falar("oficina", "Rui", "Get the practice route", "Pegue o trajeto do circuito",
                    "Rui: Follow the gates in a car. The truck route cuts through the market.", "Rui: Passa pelos pontos de carro. Os caminhões cruzam o mercado."),
                Escolta("mare_circuito_a", "Drive through the market gate", "Passe de carro pelo ponto do mercado"),
                Escolta("mare_circuito_b", "Reach the waterfront gate within 40 seconds", "Cruze o ponto da beira-mar em até 40 segundos", tempo: 40f),
                Escolta("mare_circuito_c", "Cross the final gate within 40 seconds", "Cruze o último ponto em até 40 segundos", tempo: 40f),
                Falar("oficina", "Duda", "Return to the workshop", "Volte à oficina",
                    "Duda: Let me know if I should call that driver, or keep following the trucks.", "Duda: Quer que eu procure o piloto ou que continue seguindo os caminhões?")
            }, new[] { Escolha(4, "piloto", "Call the stranded driver", "Pedir que Duda ajude o piloto", Amigo, 1, 1),
                Escolha(4, "pista", "Keep the trucks in sight", "Priorizar a pista dos caminhões") }),
            Cap(5, "favela", "The Street That Vanished", "A Rua que Não Existe", "Moradores · Morro", new[]
            {
                Falar("favela", "Moradora", "Hear the relocation notice", "Leia o aviso de remoção com a moradora",
                    "Resident: I still get a water bill. On their map, my house is gone.", "Moradora: A conta d'água ainda chega. No mapa deles minha casa sumiu."),
                Falar("mare_drenagem", "Técnico", "Check the old drainage access", "Encontre o acesso antigo da drenagem",
                    "Technician: The alarm was cut. Read the yellow gauge by the avenue. Stay until it settles.", "Técnico: Cortaram o alarme. Vai até a régua amarela da avenida e espera a leitura estabilizar."),
                At(LootCollect, "mare_regua", "Read the yellow flood gauge", "Meça a água na régua amarela")
            }),
            Cap(6, "galpao", "Night Shift", "Turno da Madrugada", "Trabalhadores · Galpão", new[]
            {
                Falar("beco", "Estivador", "Ask the dockworker about the side access", "Fale com o estivador sobre a entrada lateral",
                    "Dockworker: Two of us are still inside. Wait for the inspector to turn before opening the exit.", "Estivador: Tem dois colegas lá dentro. Espera o fiscal virar de costas pra abrir a saída."),
                new Stage { type = LootCollect, anchor = "mare_saida", speaker = "Fiscal", en = "Open the yard exit unseen", pt = "Abra a saída sem ser visto" },
                Falar("galpao", "Funcionária", "Meet the crew and collect their statement", "Encontre a equipe e ouça o relato",
                    "Worker: The full manifest is here. We can also hand you a copy with our names removed.", "Funcionária: O manifesto completo tá aqui. Dá pra levar uma cópia sem nossos nomes.")
            }, new[] { Escolha(6, "completo", "Keep the full manifest", "Levar o manifesto completo", Manifesto),
                Escolha(6, "proteger", "Protect the crew's names", "Levar a cópia sem os nomes") }),
            Cap(7, "mare_dio", "DIO: The Stolen Minute", "DIO: O Minuto Roubado", "DIO · Desafio convidado", new[]
            {
                Evento("mare_dio", Duelo, "Read DIO's tells and win the three-phase duel", "Leia os sinais do DIO e vença o duelo de três fases")
            }),
            Cap(8, "estaleiro", "Low Tide Flood", "Enchente em Maré Baixa", "Duda · Defesa Civil", new[]
            {
                Falar("estaleiro", "Duda", "Get the shelter coordinates", "Pegue as coordenadas do abrigo",
                    "Duda: They closed the waterfront road. Pick up a resident and supplies on Avenue 67, by the marina.", "Duda: Fecharam a orla. Busca um morador e os mantimentos na Avenida 67, perto da marina."),
                new Stage { type = DriveGate, anchor = "mare_embarque", speaker = "Morador",
                    en = "Stop a car by the marina to board the resident", pt = "Pare de carro perto da marina para o embarque" },
                Rota("mare_abrigo", null, "Stop at the shelter in the same car", "Pare no abrigo com o mesmo carro"),
                Falar("mare_abrigo", "Morador", "Check in with the shelter crew", "Apresente-se à equipe do abrigo",
                    "Resident: We're dry up here. Decide where the next trip should go.", "Morador: Aqui estamos secos. Decide pra onde vai a próxima viagem.")
            }, new[] { Escolha(8, "orla", "Prioritize the waterfront residents", "Priorizar moradores da orla", Abrigo),
                Escolha(8, "morro", "Prioritize the hill community", "Priorizar a comunidade do morro") }),
            Cap(9, "oficina", "The Name on the Last Page", "O Nome na Última Página", "Rui · Oficina", new[]
            {
                Foto("mare_documento", "mare_laudo", "Frame the signed report on the workshop wall", "Enquadre a vistoria assinada na parede da oficina"),
                Falar("oficina", "Rui", "Confront Rui about the inspection", "Confronte Rui sobre a vistoria",
                    "Rui: That's my name. I signed it. I can tell Lia why, if she'll hear it.", "Rui: É meu nome. Eu assinei. Posso contar pra Lia por quê, se ela quiser ouvir.")
            }, new[] { Escolha(9, "depor", "Give Rui a chance to testify", "Dar ao Rui a chance de depor", Depoimento, 1, 1),
                Escolha(9, "entregar", "Give Lia the document now", "Entregar logo o documento à Lia", 0, 0, 1) }),
            Cap(10, "mare_vento", "Headwind", "Vento Contra", "Lia · Vice City", new[]
            {
                Falar("mare_vento", "Lia", "Meet Lia by the green Vento", "Encontre Lia perto do Vento verde",
                    "Lia: Take the Vento. Go by the highway or cut through the market. Don't stop until you've crossed the two districts.", "Lia: Vai de Vento. Pega a via expressa ou corta pelo mercado. Só para depois de cruzar os dois bairros."),
                Rota("vice", "mare_desvio_vice", "Drive through either gate in the Vento · 10 km/h+", "Cruze um dos portões no Vento · 10 km/h ou mais", CostaVehicle.VentoIndex),
                Rota("antutu", "mare_desvio_antutu", "Cross either Antutu gate in the Vento · 10 km/h+", "Cruze um portão de Antutu no Vento · 10 km/h ou mais", CostaVehicle.VentoIndex),
                Falar("press", "Lia", "Hand over the records at the press office", "Entregue os registros na imprensa",
                    "Lia: The copies are off the road. Give me time to set up a broadcast.", "Lia: As cópias saíram da estrada. Me dá um tempo pra preparar a transmissão.")
            }),
            Cap(11, "mare_bloqueio", "Block Closed", "Quarteirão Fechado", "Célia · Acessos", new[]
            {
                Falar("mare_bloqueio", "Célia", "Get the two barrier release points", "Descubra onde reabrir as duas passagens",
                    "Célia: Rescue vehicles need a corridor. This job is about opening it, not clearing a body count.", "Célia: O resgate precisa de passagem. É pra liberar caminho, não pra contar corpo."),
                At(LootCollect, "mare_saida", "Raise the warehouse barrier", "Erga a cancela do galpão"),
                At(LootCollect, "mare_outro_acesso", "Raise the barrier at the south intersection", "Erga a cancela do cruzamento sul"),
                Falar("station", "Célia", "Report the open corridor", "Avise que o corredor está liberado",
                    "Célia: I'll route the rescue crew through.", "Célia: Vou orientar a equipe de resgate por ali.")
            }, new[] { Escolha(11, "corredor", "Confirm the corridor", "Confirmar corredor", Caminho) }),
            Cap(12, "mare_show", "Live From the Shore", "Ao Vivo da Orla", "Lia · Palco", new[]
            {
                At(LootCollect, "mare_quadro", "Collect the backup cable", "Pegue o cabo reserva"),
                Testemunha("mare_show", "Lia", Depoimento, "Rui", "Meet the witness at the stage", "Encontre a testemunha no palco",
                    "Lia: We'll read the document on air.", "Lia: A gente lê o documento ao vivo.",
                    "Rui: Turn it on. This time they'll hear it from me.", "Rui: Liga. Dessa vez vão ouvir de mim."),
                At(LootCollect, "mare_show", "Go live on green at the mixing desk", "Entre no ar quando a mesa acender em verde")
            }),
            Cap(13, "porto_radio", "Gate Four", "Portão 4", "Estivadores · Porto", new[]
            {
                Testemunha("porto_radio", "Estivador", Amigo, "Piloto", "Talk to the crew at the port entrance", "Fale com a equipe na entrada do porto",
                    "Dockworker: Wait for the inspector to turn around. Then open the gate and start the generators.", "Estivador: Espera o fiscal virar, abre o portão e liga os geradores.",
                    "Driver: Duda sent me. I can keep the access open while you're inside.", "Piloto: A Duda me mandou. Seguro a passagem enquanto você entra."),
                new Stage { type = LootCollect, anchor = "porto_grade", speaker = "Fiscal", en = "Open the pier access", pt = "Abra o acesso ao píer" },
                At(LootCollect, "porto_gerador", "Start the backup generator", "Ligue o gerador reserva"),
                Falar("porto", "Estivador", "Return to the crew", "Volte à equipe do cais",
                    "Dockworker: The equipment stays. The pier will have power tomorrow.", "Estivador: O equipamento fica. Amanhã vai ter energia no cais.")
            }),
            Cap(14, "ponte", "Bridge of Three Lights", "A Ponte das Três Luzes", "Célia · Ponte", new[]
            {
                At(ReachLocation, "ponte", "Reach the bridge entrance", "Chegue à entrada da ponte"),
                At(LootCollect, "mare_quadro_ponte", "Turn on the next bridge light", "Acenda a próxima luz da ponte"),
                Rota("calado", null, "Drive out through the lower approach", "Saia de carro pelo acesso baixo"),
                Falar("mare_bloqueio", "Célia", "Meet the evacuation crew", "Encontre a equipe de evacuação",
                    "Célia: The bridge stays closed. Use the road by the market.", "Célia: A ponte continua interditada. Usa a estrada que passa no mercado.")
            }),
            Cap(15, "rodovia", "Turning Tide", "Maré de Virada", "Lia · Litoral", new[]
            {
                Rota("mare_circuito_a", "ponte", "Drive to the interception point", "Dirija até o ponto de interceptação", flag: Amigo),
                Escolta("mare_circuito_b", "Follow the yellow compact within 14 m for 1.3 s", "Siga o compacto amarelo a até 14 m por 1,3 s", tempo: 55f),
                At(LootCollect, "marina", "Secure the records before meeting the witnesses", "Proteja os registros antes de encontrar as testemunhas"),
                Testemunha("estaleiro", "Célia", Manifesto, "Lia", "Deliver the evidence", "Entregue as provas",
                    "Célia: The witnesses fill the gap in the manifest. We can proceed.", "Célia: As testemunhas completam o que faltou no manifesto. Dá pra seguir.",
                    "Lia: Names, routes and signatures. It's all here. I'll stay with the witnesses.", "Lia: Nomes, rotas e assinaturas. Tá tudo aqui. Fico com as testemunhas.")
            }),
            Cap(16, "mare_lanchonete", "When the Shore Lights Up", "Quando a Orla Acende", "Rui e Lia · Orla", new[]
            {
                Testemunha("mare_lanchonete", "Duda", Depoimento, "Rui", "Pick up the last load at the snack bar", "Recolha a última carga na lanchonete",
                    "Duda: Rui left the keys. Let's do the last run.", "Duda: O Rui deixou as chaves. Bora fazer a última viagem.",
                    "Rui: This time the paperwork is right. See you at the dock.", "Rui: Dessa vez o papel tá certo. Te vejo no cais."),
                Escolta("mare_estacionar", "Park a car in the first delivery bay", "Estacione um carro na vaga do primeiro frete"),
                Testemunha("mare_orla", "Duda", Abrigo, "Lia", "Watch the pier come back to life", "Veja o píer voltar à vida",
                    "Duda: The hill folks are here. Leave the workshop keys with me.", "Duda: O pessoal do morro chegou. Deixa as chaves da oficina comigo.",
                    "Lia: The marina families are here. The lights are theirs again.", "Lia: As famílias da marina chegaram. As luzes são delas de novo.")
            }),
            new Node { id = Id(17), anchor = "mare_orla", en = "Turning Tide · Complete", pt = "Maré de Virada · Concluída",
                speaker = "Santa Luz", act = 4, ending = 5, choices = Array.Empty<Choice>() }
        };

        private static Stage Testemunha(string anchor, string nome, int flag, string outro, string en, string pt,
            string msgEn, string msgPt, string altEn, string altPt)
        {
            var s = Falar(anchor, nome, en, pt, msgEn, msgPt);
            s.alternateFlag = flag; s.alternateSpeaker = outro; s.alternateEn = altEn; s.alternatePt = altPt;
            return s;
        }

        internal static Vector3 PosteDaPonte(int indice) =>
            new(CostaCity.HighwayX - 8f, 0f, CostaCity.Districts[0].Center + 54f - 16f * Math.Clamp(indice, 0, 2));

        internal static bool TryPoint(string anchor, out Vector3 point)
        {
            point = anchor switch
            {
                "mare_lanchonete" => CostaComercio.Pontos[0],
                "mare_orla" => new(32f, .06f, 10f),
                "mare_show" => HarborRun.PalcoDoDesafio,
                "mare_dio" => HarborRun.PracaDoDesafio,
                "mare_quadro" => HarborRun.PalcoDoDesafio + new Vector3(-4f, 0f, -3f),
                // A mureta de 2,30 m em z=22 corta a antiga visada desde o estaleiro.
                // Aponte pela passagem aberta no frete (x=24,7; z=10..14).
                "mare_foto_pier" => new(22f, 0f, 12f),
                "mare_alvo_pier" => new(33.1f, 1.05f, 12f),
                "mare_circuito_a" => new(-30f, 0f, 76f),
                "mare_circuito_b" => new(18f, 0f, 76f),
                "mare_circuito_c" => new(18f, 0f, 29f),
                "mare_drenagem" => new(CostaCity.HighwayX - 18f, 0f, CostaCity.Districts[1].Center + 18f),
                "mare_regua" => new(-53f, 0f, CostaCity.Districts[1].Center + 7.4f),
                "mare_embarque" => new(67f, 0f, 46f),
                "mare_saida" => new(-25f, 0f, 151f),
                "mare_abrigo" => new(CostaCity.HighwayX - 12f, 0f, CostaCity.Districts[1].Center + 24f),
                "mare_documento" => CostaBuildTuning.CityWorkshop + new Vector3(-2f, 0f, -8.5f),
                "mare_laudo" => CostaBuildTuning.CityWorkshop + new Vector3(-2f, 1.5f, -4.74f),
                "mare_vento" => new(-53.5f, 0f, CostaCity.Districts[2].Center - 6.5f),
                "mare_desvio_vice" => new(-71f, 0f, CostaCity.Districts[2].Center - 3f),
                "mare_desvio_antutu" => new(-45f, 0f, CostaCity.Districts[1].Center - 3f),
                "mare_bloqueio" => new(CostaCity.HighwayX - 6f, 0f, CostaCity.Districts[0].Center + 46f),
                "mare_outro_acesso" => new(-30f, 0f, 123f),
                "mare_quadro_ponte" => PosteDaPonte(0),
                "mare_estacionar" => new(18f, .04f, 12f),
                _ => default
            };
            return point.sqrMagnitude > 0f;
        }
    }
}
