using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal enum CostaMareAltaModo { OnFoot, Road, Boat, Tool }
    internal enum CostaMareAltaAdereco { Marco, Radio, Caixa, Quadro, Boia, Amarra, Farol }

    // Dados sem dependência da cena ou da rede; coordenadas no mapa existente.
    internal sealed class CostaMareAltaEtapa
    {
        internal CostaMareAltaModo Modo { get; }
        internal CostaMareAltaAdereco Adereco { get; }
        internal float X { get; }
        internal float Y { get; }
        internal float Z { get; }
        internal float Raio { get; }
        internal float Limite { get; }
        internal float NavegadorX { get; }
        internal float NavegadorY { get; }
        internal float NavegadorZ { get; }
        internal float NavegadorRaio { get; }
        internal float VelocidadeMaxima { get; }
        internal int Padrao { get; }
        internal bool Temporal { get; }
        // O destino só é revelado ao piloto quando o outro posto transmitir.
        internal bool DescobrirRota => Modo is CostaMareAltaModo.Boat or CostaMareAltaModo.Road;
        internal string Objetivo => objetivo.Texto;
        internal string DicaNavegador => dica.Texto;
        internal string FalaPiloto => falaPiloto.Texto;
        internal string FalaNavegador => falaNavegador.Texto;
        private readonly CostaMareAltaMissoes.TextoLocal objetivo, dica, falaPiloto, falaNavegador;

        internal CostaMareAltaEtapa(CostaMareAltaModo modo, CostaMareAltaAdereco adereco,
            CostaMareAltaMissoes.Ponto p, CostaMareAltaMissoes.Ponto n, float segundos, int sinal,
            CostaMareAltaMissoes.TextoLocal objetivo, CostaMareAltaMissoes.TextoLocal dica,
            CostaMareAltaMissoes.TextoLocal falaPiloto, CostaMareAltaMissoes.TextoLocal falaNavegador,
            bool temporal, float velocidadeMaxima)
        {
            Modo = modo;
            Adereco = adereco;
            (X, Y, Z, Raio) = (p.X, p.Y, p.Z, p.Raio);
            (NavegadorX, NavegadorY, NavegadorZ, NavegadorRaio) = (n.X, n.Y, n.Z, n.Raio);
            Limite = segundos;
            Padrao = sinal;
            Temporal = temporal;
            VelocidadeMaxima = velocidadeMaxima;
            this.objetivo = objetivo;
            this.dica = dica;
            this.falaPiloto = falaPiloto;
            this.falaNavegador = falaNavegador;
        }
    }

    internal sealed class CostaMareAltaMissao
    {
        internal string Id { get; }
        internal string Titulo => titulo.Texto;
        internal string Sinopse => sinopse.Texto;
        internal string Conclusao => conclusao.Texto;
        internal bool PermiteSolo { get; }
        internal int Count => etapas.Length;
        internal CostaMareAltaEtapa Get(int i) => (uint)i < (uint)Count ? etapas[i] : null;

        private readonly CostaMareAltaMissoes.TextoLocal titulo, sinopse, conclusao;
        private readonly CostaMareAltaEtapa[] etapas;

        internal CostaMareAltaMissao(string id, CostaMareAltaMissoes.TextoLocal titulo,
            CostaMareAltaMissoes.TextoLocal sinopse, CostaMareAltaMissoes.TextoLocal conclusao,
            bool permiteSolo, params CostaMareAltaEtapa[] etapas)
        {
            Id = id;
            this.titulo = titulo;
            this.sinopse = sinopse;
            this.conclusao = conclusao;
            PermiteSolo = permiteSolo;
            this.etapas = (CostaMareAltaEtapa[])etapas.Clone();
        }
    }

    internal static class CostaMareAltaMissoes
    {
        internal readonly struct Ponto
        {
            internal readonly float X, Y, Z, Raio;
            internal Ponto(float x, float y, float z, float raio) => (X, Y, Z, Raio) = (x, y, z, raio);
        }

        internal readonly struct TextoLocal
        {
            private readonly string pt, en;
            internal TextoLocal(string pt, string en) => (this.pt, this.en) = (pt, en);
            internal string Texto => L(en, pt);
        }

        internal static string Nome => L("High Tide · Heron Frequency", "Maré Alta · Frequência das Garças");
        // Margem para o guarda-corpo de 0,2 m. A entrada não cobre jet ski nem embarque.
        internal static readonly Ponto Entrada = new(77.85f, .08f, 58f, 1.5f);
        private static readonly Ponto RadioMarina = new(80.25f, .08f, 59.35f, 2.3f);
        private static readonly Ponto RadioPatio = new(75.6f, 0f, 51.4f, 2.35f);
        private static readonly Ponto RadioNorte = new(70.8f, 0f, 71f, 2.6f);
        private static readonly Ponto RadioParque = new(43f, 0f, 82f, 3f);
        private static readonly Ponto AmarraIlha = new(132.1f, -.25f, 62f, 2.15f);
        private static readonly Ponto AmarraMarina = new(89.6f, -.25f, 58f, 2.15f);

        internal static string GetSinal(int padrao) => padrao switch
        {
            0 => L("1 · Sun", "1 · Sol"),
            1 => L("2 · Wave", "2 · Onda"),
            2 => L("3 · Star", "3 · Estrela"),
            3 => L("4 · Port", "4 · Porto"),
            _ => ""
        };

        internal static int Count => Missoes.Length;
        internal static CostaMareAltaMissao Get(int i) => (uint)i < (uint)Count ? Missoes[i] : null;

        private static TextoLocal T(string pt, string en) => new(pt, en);

        private static CostaMareAltaEtapa E(CostaMareAltaModo modo, CostaMareAltaAdereco adereco,
            Ponto pilotar, Ponto navegar, float s, int sinal, TextoLocal objetivo, TextoLocal dica,
            TextoLocal falaPiloto, TextoLocal falaNavegador, bool temporal = false,
            float velocidade = float.PositiveInfinity) =>
            new(modo, adereco, pilotar, navegar, s, sinal, objetivo, dica, falaPiloto, falaNavegador, temporal, velocidade);

        private static readonly CostaMareAltaMissao[] Missoes =
        {
            new("radio-em-silencio", T("Rádio em silêncio", "Radio Silence"),
                T("Duda perdeu contato com a Ilha das Garças. A dupla reativa a rede sem sair da marina.",
                  "Duda lost contact with Heron Island. The crew brings the network back from the marina."),
                T("O canal abriu. A ilha pediu baterias antes que a tempestade feche a baía.",
                  "The channel is open. The island asked for batteries before the storm closes the bay."), true,
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Radio, new(80.05f,.08f,56.9f,1.75f), RadioPatio, 180, 0,
                    T("Teste o rádio de campo na marina.", "Test the field radio at the marina."),
                    T("A folha de turno mostra o símbolo de amanhecer.", "The watch sheet shows the sunrise symbol."),
                    T("Duda: chama o apoio antes de mexer no rádio. Tem alguém ouvindo do outro lado.", "Duda: call your spotter before touching the radio. Someone is listening on the other end."),
                    T("Apoio: na caixa do pátio eu leio a folha de turno.", "Spotter: the yard box has the watch sheet.")),
                E(CostaMareAltaModo.OnFoot, CostaMareAltaAdereco.Marco, new(82.5f,.08f,57.7f,1.6f), RadioMarina, 75, 2,
                    T("Leve a antena até a marca branca no cais.", "Carry the aerial to the white mark on the pier."),
                    T("O canal de teste da antena tem uma estrela de cinco pontas.", "The aerial test channel uses a five-pointed star."),
                    T("Duda: pisa na faixa. O cabo tá curto, mas chega.", "Duda: step onto the line. The cable just reaches."),
                    T("Apoio: o medidor só responde quando a antena estiver no lugar.", "Spotter: the meter only responds with the aerial in place.")),
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Quadro, new(83.65f,.08f,58.05f,1.55f), RadioMarina, 75, 3,
                    T("Ligue o quadro da antena.", "Switch on the aerial panel."),
                    T("A chamada veio do selo com a palavra Porto.", "The call came from the seal marked Port."),
                    T("Ilha: Marina, aqui é a Lia. Se me escutar, responde.", "Island: Marina, this is Lia. If you can hear me, answer."),
                    T("Apoio: não é interferência. Eu consigo ler a chamada.", "Spotter: it isn't static. I can read the call."))),

            new("canal-cego", T("Canal cego", "Blind Channel"),
                T("Leve baterias para a ilha no temporal. Só o posto de rádio enxerga a sequência das boias.",
                  "Take batteries to the island in the storm. Only the radio station has the buoy sequence."),
                T("A ilha voltou a falar. Na volta, Lia contou que a estrada perdeu seus repetidores.",
                  "The island is back on the air. On the way home, Lia reported the highway's dead repeaters."), true,
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Caixa, new(82.4f,.08f,57.45f,1.6f), RadioMarina, 150, 1,
                    T("Libere a caixa de baterias e prepare a lancha.", "Release the battery crate and prepare the launch."),
                    T("A etiqueta das baterias usa duas ondas.", "The battery label uses two waves."),
                    T("Duda: eu preciso da caixa inteira. Sem inventar atalho pelas pedras.", "Duda: I need the whole crate. No shortcuts across the rocks."),
                    T("Apoio: eu fico no rádio da marina até tua volta.", "Spotter: I'll hold the marina radio until you're back."), true),
                E(CostaMareAltaModo.Boat, CostaMareAltaAdereco.Boia, new(102f,-.25f,49.4f,3.3f), RadioMarina, 105, 1,
                    T("Embarque como piloto e alcance a boia sul.", "Board as pilot and reach the south buoy."),
                    T("Carta sul: o símbolo entre duas linhas curvas é a referência.", "South chart: the symbol between two curved lines is the reference."),
                    T("Duda: some tudo quando a onda passa na frente. Me dá a rota pelo rádio.", "Duda: everything vanishes when a wave crosses. Give me the route on the radio."),
                    T("Apoio: lê-se margem sul, longe da passarela.", "Spotter: it reads south bank, away from the boardwalk."), true),
                E(CostaMareAltaModo.Boat, CostaMareAltaAdereco.Boia, new(119.5f,-.25f,54.5f,3.45f), RadioMarina, 65, 2,
                    T("Cruze a segunda boia sem cortar pelo cais.", "Clear the second buoy without cutting through the pier."),
                    T("A segunda boia na carta usa uma estrela.", "The second buoy on the chart uses a star."),
                    T("Duda: tô com a proa livre. Puxa mais um rumo.", "Duda: the bow's clear. Send one more bearing."),
                    T("Apoio: depois da primeira, procura a marca de estrela.", "Spotter: after the first one, look for the star mark."), true),
                E(CostaMareAltaModo.Boat, CostaMareAltaAdereco.Amarra, AmarraIlha, RadioMarina, 70, 3,
                    T("Desacelere e atraque na Ilha das Garças.", "Slow down and moor at Heron Island."),
                    T("O atracadouro usa o símbolo Porto.", "The berth uses the Port symbol."),
                    T("Lia: vem devagar. Tem madeira solta no atracadouro.", "Lia: come in slowly. There's loose wood on the berth."),
                    T("Apoio: a entrada segura é a marca Porto.", "Spotter: the safe approach is the Port mark."), true, 1.15f),
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Quadro, new(155f,.03f,62f,2.1f), RadioMarina, 100, 0,
                    T("Desembarque e conecte as baterias no quadro da vila.", "Disembark and connect the batteries to the village panel."),
                    T("Siga o circuito de emergência marcado com Sol.", "Use the emergency circuit marked Sun."),
                    T("Lia: a mesa tá no meio da vila. Quando acender, todo mundo vai saber.", "Lia: the table is in the middle of the village. When it lights up, everyone will know."),
                    T("Apoio: a alimentação reserva puxa do circuito solar.", "Spotter: the backup supply is on the solar circuit."), true),
                E(CostaMareAltaModo.Boat, CostaMareAltaAdereco.Amarra, AmarraMarina, RadioMarina, 135, 3,
                    T("Volte à lancha, cruze a baía e atraque na marina.", "Board, cross the bay and moor back at the marina."),
                    T("Volta liberada na amarra com o símbolo Porto.", "Return is cleared at the berth marked Port."),
                    T("Lia: a luz ficou. A gente segue no rádio.", "Lia: the lights are staying on. Keep us on the radio."),
                    T("Apoio: aproxima devagar; eu acendi o posto da marina.", "Spotter: come in slowly; I've lit the marina station."), true, 1.15f)),

            new("linha-de-emergencia", T("Linha de emergência", "Emergency Line"),
                T("O rádio voltou; falta religar os repetidores de rua. O apoio abre os trechos enquanto o piloto faz a volta.",
                  "Radio is back, but the street repeaters are dead. The spotter clears each leg while the driver makes the run."),
                T("Os repetidores voltaram e a praça recebeu a chamada. O farol ainda segue apagado.",
                  "The repeaters are back and the square got the call. The lighthouse is still dark."), true,
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Caixa, new(70.8f,0f,71f,1.8f), RadioPatio, 150, 2,
                    T("Recolha o repetidor reserva na calçada norte.", "Collect the spare repeater on the north sidewalk."),
                    T("A caixa de comunicações tem uma estrela no lacre.", "The communications crate has a star on its seal."),
                    T("Duda: chega de recado cortado. A caixa vai no primeiro carro que couber.", "Duda: enough broken messages. Put the box in the first car it'll fit."),
                    T("Apoio: vou ficar no controle do pátio. Mando um trecho por vez.", "Spotter: I'll stay on the yard controls. One leg at a time.")),
                E(CostaMareAltaModo.Road, CostaMareAltaAdereco.Marco, new(67f,0f,123f,6.2f), RadioPatio, 135, 0,
                    T("De carro, passe pelo cruzamento norte da Avenida 67.", "Drive through the north intersection of Avenue 67."),
                    T("O despacho da avenida norte traz um sol aberto.", "The north-avenue dispatch bears an open sun."),
                    T("Duda: mantém o carro inteiro; não é corrida.", "Duda: keep the car in one piece; this isn't a race."),
                    T("Apoio: luz da manhã na placa, sigo com o teu sinal.", "Spotter: morning light on the sign; I have your signal.")),
                E(CostaMareAltaModo.Road, CostaMareAltaAdereco.Marco, new(18f,0f,76f,6.2f), RadioPatio, 90, 1,
                    T("Cruze a Avenida 18 pela rua do mercado.", "Cross Avenue 18 at the market street."),
                    T("A via do mercado está destacada no desenho de onda.", "The market street is highlighted with the wave drawing."),
                    T("Duda: o rádio voltou a chiar. Não para agora.", "Duda: the radio's hissing again. Don't stop now."),
                    T("Apoio: liberando a rua do mercado. Sem desvio pela praia.", "Spotter: clearing Market Street. No detour along the beach.")),
                E(CostaMareAltaModo.Road, CostaMareAltaAdereco.Amarra, new(67f,0f,57.8f,5f), RadioPatio, 100, 3,
                    T("Estacione junto à baia da marina.", "Park alongside the marina bay."),
                    T("O despacho de chegada usa a palavra Porto.", "The arrival dispatch uses the word Port."),
                    T("Duda: tá chegando. Freia antes da faixa.", "Duda: nearly there. Brake before the line."),
                    T("Apoio: vou te receber na baia quando parar.", "Spotter: I'll meet you at the bay when you stop."), velocidade: 1.6f),
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Radio, new(73.5f,0f,62f,1.8f), RadioNorte, 105, 2,
                    T("Desça, acople a caixa ao repetidor e confirme a resposta.", "Get out, fit the crate to the repeater and confirm the reply."),
                    T("Confirmação recebida pela frequência Estrela.", "Reply received on the Star frequency."),
                    T("Duda: praça pra marina. Agora a voz chega inteira.", "Duda: square to marina. Your voice is finally clear."),
                    T("Apoio: deixa apertado só o necessário. Eu testo do posto norte.", "Spotter: only tighten it as needed. I'll test from the north station."))),

            new("dois-postos", T("Dois postos", "Two Stations"),
                T("Enquanto a oficina recarrega o farol, a dupla sai a pé para montar a reserva no parque e na praia.",
                  "While the workshop recharges the lighthouse, the crew sets up the reserve on foot at the park and beach."),
                T("O parque respondeu. O próximo cabo sai da Ilha das Garças.",
                  "The park answered. The next cable runs from Heron Island."), true,
                E(CostaMareAltaModo.OnFoot, CostaMareAltaAdereco.Marco, new(46f,0f,93f,2.5f), RadioParque, 180, 0,
                    T("Suba a pé até a entrada interna do parque.", "Walk to the park's inner entrance."),
                    T("A placa do parque diz Sol.", "The park sign reads Sun."),
                    T("Duda: a pé agora. Não dá pra levar o carro por esse caminho.", "Duda: on foot now. We can't take the car down this path."),
                    T("Apoio: fico no portão; avisa quando teu sinal subir.", "Spotter: I'm at the gate; tell me when your signal comes up.")),
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Quadro, new(54f,0f,102f,2.5f), new(40f,0f,104f,2.8f), 110, 2,
                    T("Ative o quadro do lado leste do parque.", "Switch on the panel on the park's east side."),
                    T("No lado oeste, o quadro correspondente leva uma estrela.", "The matching panel on the west side has a star."),
                    T("Duda: leste pronto. Diz qual é o teu circuito antes que eu ligue.", "Duda: east is ready. Call your circuit before I switch on."),
                    T("Apoio: vou pro oeste. Daqui eu confirmo sem cruzar teu caminho.", "Spotter: heading west. I can confirm without crossing your path.")),
                E(CostaMareAltaModo.OnFoot, CostaMareAltaAdereco.Marco, new(67f,.054f,16f,2.5f), RadioNorte, 185, 1,
                    T("Siga a pé para a passadeira da Praia das Velas.", "Walk to the boardwalk at Sail Beach."),
                    T("O retorno da praia vem no canal Onda.", "The beach return comes in on the Wave channel."),
                    T("Duda: vê a faixa de madeira? Pega pelo meio da praia.", "Duda: see the wooden strip? Take the middle of the beach."),
                    T("Apoio: dá tempo de voltar pelo passeio da avenida, não pela pista.", "Spotter: there's time to take the avenue sidewalk back, not the road.")),
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Caixa, new(60f,.054f,11.1f,2.4f), RadioPatio, 120, 3,
                    T("Prenda a reserva no estrado da praia.", "Secure the reserve supply on the beach platform."),
                    T("A autorização é a do selo Porto.", "The authorization is under the Port seal."),
                    T("Duda: ouve? Do parque à praia sem cair uma palavra.", "Duda: hear that? Park to beach without dropping a word."),
                    T("Apoio: aqui é o pátio. Tô ouvindo vocês dois limpo.", "Spotter: yard here. Both of you are coming in clear."))),

            new("farol-de-cobre", T("Farol de Cobre", "Copper Light"),
                T("Lia localizou o painel do alto da ilha. Cartografe a enseada pelo norte e acenda o farol antes da volta.",
                  "Lia found the island's ridge panel. Chart the cove from the north and light the lighthouse before turning back."),
                T("A torre respondeu na primeira. Agora a luz pode ser entregue à cidade toda.",
                  "The tower answered on the first try. Now its light can be shared with the whole city."), true,
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Radio, new(82.2f,.08f,57.55f,1.6f), RadioMarina, 185, 2,
                    T("Receba a carta da enseada no terminal azul.", "Receive the cove chart at the blue terminal."),
                    T("A carta noturna vem assinada com Estrela.", "The night chart is signed with a Star."),
                    T("Lia: o farol tem nome por causa da cor quando acende. Tu vai ver.", "Lia: the lighthouse is named for the color it makes. You'll see."),
                    T("Apoio: esta carta é diferente da sul. Confirma pelo símbolo, não pelo costume.", "Spotter: this chart is different from the south one. Check its symbol, don't rely on habit.")),
                E(CostaMareAltaModo.Boat, CostaMareAltaAdereco.Boia, new(98.5f,-.25f,67.5f,3.3f), RadioMarina, 100, 2,
                    T("Embarque e passe pela sonda noroeste.", "Board and pass the northwest sounder."),
                    T("O primeiro ponto da enseada tem uma estrela.", "The first point in the cove has a star."),
                    T("Lia: passa ao norte. Deixa a marina nas costas.", "Lia: pass to the north. Leave the marina behind you."),
                    T("Apoio: sonda de estrela na carta; segue a curva pra cima.", "Spotter: star sounder on the chart; follow the bend north.")),
                E(CostaMareAltaModo.Boat, CostaMareAltaAdereco.Boia, new(115.9f,-.25f,72.25f,3.3f), RadioMarina, 65, 0,
                    T("Registre a sonda mais ao norte antes de virar.", "Log the northern sounder before turning."),
                    T("No extremo do traço, o papel mostra Sol.", "At the end of the trace, the chart shows Sun."),
                    T("Lia: ainda não vira. Falta a marca que mede o fundo.", "Lia: don't turn yet. We still need the depth mark."),
                    T("Apoio: dá um arco ao norte até a marca do sol.", "Spotter: arc north until you reach the sun mark.")),
                E(CostaMareAltaModo.Boat, CostaMareAltaAdereco.Amarra, AmarraIlha, RadioMarina, 80, 3,
                    T("Aproxime e atraque sem acelerar na passarela.", "Approach and moor without accelerating by the boardwalk."),
                    T("Para sair da enseada, o símbolo final é Porto.", "To leave the cove, the final symbol is Port."),
                    T("Lia: deixa a lancha pronta pra volta. A torre fica no fim da trilha.", "Lia: leave the launch ready for the return. The tower's at the end of the trail."),
                    T("Apoio: costa direita livre até o atracadouro.", "Spotter: starboard shore is clear to the berth."), velocidade: 1.15f),
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Farol, new(174.6f,.054f,68f,2f), RadioMarina, 135, 1,
                    T("A pé, siga o caminho da vila e acione o Farol de Cobre.", "On foot, take the village path and switch on Copper Light."),
                    T("O mapa liga a torre ao circuito Onda.", "The chart connects the tower to the Wave circuit."),
                    T("Lia: de frente pra porta, olha pra cima. É daqui que Santa Luz vê a gente.", "Lia: face the door and look up. This is how Santa Luz sees us."),
                    T("Apoio: se eu enxergar teu farol daqui, respondo sem código.", "Spotter: if I can see your light from here, I'll answer without a code.")),
                E(CostaMareAltaModo.Boat, CostaMareAltaAdereco.Amarra, AmarraMarina, RadioMarina, 160, 3,
                    T("Retorne à lancha e atraque em Santa Luz.", "Return to the launch and moor at Santa Luz."),
                    T("A marina solicitou a entrada pelo sinal Porto.", "The marina requested arrival on the Port signal."),
                    T("Lia: eu fico de vigia. Tu leva essa história pra costa.", "Lia: I'll stay on watch. Take this story back to the coast."),
                    T("Apoio: eu vejo o cobre na água daqui. Volta pra casa.", "Spotter: I can see copper on the water from here. Come home."), velocidade: 1.15f)),

            new("primeira-luz", T("Primeira luz", "First Light"),
                T("A orla volta ao ar. Faça uma última travessia pela cidade, devolva a caixa e sintonize com a ilha.",
                  "The waterfront is back on the air. Make one final city run, return the crate and tune in to the island."),
                T("Santa Luz e a Ilha das Garças fizeram a primeira chamada aberta. Maré Alta concluída.",
                  "Santa Luz and Heron Island made their first open call. High Tide complete."), true,
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Caixa, new(82.4f,.08f,57.45f,1.6f), RadioMarina, 155, 0,
                    T("Desembarque, pegue a caixa vazia e leve-a pra rua.", "Disembark, collect the empty crate and take it to the street."),
                    T("A caixa de retorno carrega a marca Sol.", "The return crate bears the Sun mark."),
                    T("Duda: depois dessa eu aposento a caixa. O rádio fica.", "Duda: after this, the crate retires. The radio stays."),
                    T("Apoio: eu vou pro pátio depois da coleta; te passo a volta final de lá.", "Spotter: I'll head to the yard after pickup and call the last leg from there.")),
                E(CostaMareAltaModo.Road, CostaMareAltaAdereco.Marco, new(18f,0f,29f,6.2f), RadioPatio, 150, 1,
                    T("Passe de carro pelo portal da avenida da orla.", "Drive through the waterfront avenue gateway."),
                    T("O portal tem a indicação de onda na folha de chegada.", "The arrival sheet shows a wave for the gateway."),
                    T("Duda: só dessa vez deixa o vidro baixar. A orla voltou.", "Duda: roll down the window just this once. The waterfront is back."),
                    T("Apoio: recebi resposta do mercado. Continua pela orla.", "Spotter: I got a reply from the market. Keep to the waterfront.")),
                E(CostaMareAltaModo.Road, CostaMareAltaAdereco.Amarra, new(67f,0f,57.8f,5f), RadioPatio, 95, 3,
                    T("Pare na baia da marina para devolver a caixa.", "Park in the marina bay to return the crate."),
                    T("A baia final usa o símbolo Porto.", "The final bay uses the Port symbol."),
                    T("Duda: devagar. A última entrega também merece cuidado.", "Duda: slowly. The last delivery deserves care, too."),
                    T("Apoio: baia livre. Eu já vejo teu carro.", "Spotter: bay is clear. I can see your car."), velocidade: 1.6f),
                E(CostaMareAltaModo.OnFoot, CostaMareAltaAdereco.Marco, new(77.85f,.08f,58f,1.7f), RadioMarina, 95, 2,
                    T("Veja o farol da Ilha das Garças do portal da marina.", "Look out toward the Heron Island lighthouse from the marina gateway."),
                    T("A chamada aberta usa Estrela, o sinal que começou a noite.", "The open call uses Star, the signal that started the night."),
                    T("Lia: ilha pra costa, costa pra ilha. Quem mais tá ouvindo?", "Lia: island to coast, coast to island. Who else is listening?"),
                    T("Apoio: a gente tá. Pode fechar a chamada no cais.", "Spotter: we're here. Close the call at the pier.")),
                E(CostaMareAltaModo.Tool, CostaMareAltaAdereco.Radio, new(84.95f,.08f,58f,1.6f), RadioMarina, 80, 0,
                    T("Transmita a última chamada no cais.", "Make the final call at the pier."),
                    T("Confirme a abertura do dia no canal Sol.", "Confirm daylight on the Sun channel."),
                    T("Duda: aqui é Santa Luz. Tá todo mundo em casa.", "Duda: Santa Luz here. Everyone made it home."),
                    T("Apoio: chamada recebida. Descansem, dupla.", "Spotter: call received. Get some rest, crew.")))
        };
    }
}
