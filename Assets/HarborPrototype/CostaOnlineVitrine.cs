using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaOnlinePanel
    {
        private CostaSalaVitrine vitrine;
        private bool verVitrine, verGaragem, verEncontro;
        private int paginaDaSala;
        internal bool VitrineVisivel => verVitrine || socialOpen || showSquad;
        private int pingExibido = int.MinValue;
        private bool pingEmPortugues;
        private string textoDoPing;
        private (string ping, int kib, int entidades, int variacao) ultimaRede;
        private string textoDaRede;
        private GUIStyle rotuloDaVitrine;
        private (CostaSession.EstadoDaCarona Estado,int Ocupados,int Capacidade,bool Pt) chaveDaCarona;
        private string textoDaCarona;

        internal void PrepararVitrine(HarborBlockout arte, Transform dono) =>
            vitrine = new CostaSalaVitrine(arte, dono);

        internal bool VoltarVitrine()
        {
            if (feedbackAberto != null) { feedbackAberto = null; return true; }
            if (!verVitrine)
                return false;
            verVitrine = false;
            return true;
        }

        internal void AtualizarVitrine(bool paginaMultiplayer, bool memoria = false, bool reduzirMovimento = false)
        {
            if (vitrine == null)
                return;
            if (!paginaMultiplayer || !verVitrine || verEncontro || session?.Online != true || TextEntryOpen)
            {
                vitrine.Ocultar(memoria);
                return;
            }
            vitrine.Atualizar(session, paginaDaSala, verGaragem, reduzirMovimento);
            paginaDaSala = vitrine.Pagina;
        }

        private string StatusDaLatencia()
        {
            int exibido = session.Hosting ? -2 : session.NetworkRoundTrip is float ms ? Mathf.RoundToInt(ms) : -1;
            bool emPortugues = Portuguese;
            if (pingExibido == exibido && pingEmPortugues == emPortugues)
                return textoDoPing;
            pingExibido = exibido;
            pingEmPortugues = emPortugues;
            textoDoPing = exibido switch
            {
                -2 => L("Local host", "Anfitrião local"),
                -1 => L("Measuring latency…", "Sem medição recente…"),
                0 => "Ping · <1 ms",
                _ => $"Ping · {exibido} ms"
            };
            return textoDoPing;
        }

        private string StatusDaRede()
        {
            string ping = StatusDaLatencia();
            if (session.Hosting || session.NetworkBytesPerSecond <= 0)
                return ping;
            int kib = Mathf.RoundToInt(session.NetworkBytesPerSecond / 102.4f);
            int variacao = session.VariacaoDeChegada is float ms ? Mathf.RoundToInt(ms) : -1;
            var rede = (ping, kib, session.NetworkEntities, variacao);
            if (rede != ultimaRede)
            {
                ultimaRede = rede;
                textoDaRede = $"{ping}  ·  {kib / 10f:0.0} KiB/s  ·  {session.NetworkEntities} {L("entities", "entidades")}";
                if (variacao >= 0)
                    textoDaRede += L($"  ·  Δ frames {variacao} ms", $"  ·  Δ quadros {variacao} ms");
            }
            return textoDaRede;
        }

        private void DesenharVitrine(float x, float y, float altura)
        {
            if (vitrine == null)
                return;

            if (verEncontro && session.EncontroDisponivel)
            {
                DesenharEncontro(x, y);
                return;
            }

            bool preparada = vitrine.Pagina >= 0;
            string total = preparada
                ? L($"Players in room · {vitrine.Total}", $"Jogadores na sala · {vitrine.Total}")
                : L("Loading participants…", "Carregando participantes…");
            if (verGaragem && session.EncontroDisponivel && !session.UsesChaosRounds)
            {
                Label(new Rect(x + 8, y, 136, 30), L("Social garage", "Garagem social"), labels, Gold);
                if (Button(new Rect(x + 140, y, 106, 28), L("Car meet", "Encontro"), true))
                {
                    verEncontro = true;
                    vitrine.Ocultar();
                }
            }
            else
                Label(new Rect(x + 8, y, 244, 30), total, labels, Gold);
            if (Button(new Rect(x + 251, y, 147, 28), verGaragem ? L("Players", "Jogadores") :
                    L("Social garage", "Garagem social"), true))
            {
                verGaragem = !verGaragem;
                vitrine.Ocultar();
                return;
            }

            bool moderarTexto = !verGaragem && session.PodeSilenciarChat;
            Rect area = new(x + 8, y + 34, 390, Mathf.Clamp(altura - (moderarTexto ? 180f : 153f), 70f, 172f));
            Fill(area, RowBg);
            rotuloDaVitrine ??= Style(13, TextAnchor.MiddleCenter);
            if (preparada && vitrine.Total == 0)
                Label(area, L("No participants in this room", "Nenhum participante nesta sala"), rotuloDaVitrine, Muted);
            else if (preparada && !vitrine.Suportada)
                Label(area, L("3D preview unavailable on this device", "Prévia 3D indisponível neste aparelho"), rotuloDaVitrine, Muted);
            else if (preparada && verGaragem && !vitrine.TemAlgumVisual)
                Label(area, L("Select a player who is driving", "Selecione quem estiver dirigindo"), rotuloDaVitrine, Muted);
            else if (preparada && !vitrine.TemAlgumVisual)
                Label(area, L("No character appearance received", "Nenhum visual de personagem recebido"), rotuloDaVitrine, Muted);
            else if (preparada && vitrine.Quadro != null)
                GUI.DrawTexture(area, vitrine.Quadro, ScaleMode.StretchToFill);
            else if (preparada)
                Label(area, L("3D preview unavailable on this device", "Prévia 3D indisponível neste aparelho"), rotuloDaVitrine, Muted);

            float coluna = area.width / CostaSalaVitrine.PorPagina;
            int local = session.Local.id;
            CostaSession.RosterEntry selecionado = null;
            for (int i = 0; preparada && i < CostaSalaVitrine.PorPagina; i++)
            {
                var pessoa = vitrine.Pessoa(i);
                if (pessoa == null)
                    continue;
                float esquerda = area.x + coluna * i;
                if (!verGaragem && vitrine.TemAlgumVisual && vitrine.Quadro != null && !vitrine.TemVisual(i))
                    Label(new Rect(esquerda, area.center.y - 13f, coluna, 26f), L("No appearance", "Visual pendente"),
                        rotuloDaVitrine, Muted);

                string nome = string.IsNullOrWhiteSpace(pessoa.name) ? L("Name unavailable", "Nome indisponível") : pessoa.name;
                string estado = pessoa.id == local ? L("You", "Você")
                    : pessoa.id == session.IdAnfitriao ? L("Host", "Anfitrião")
                    : pessoa.playing ? L("Playing", "Em jogo") : L("In lobby", "Na sala");
                if (Button(new Rect(esquerda + 3, area.yMax + 2, coluna - 6, 24),
                        vitrine.Focado(i) ? "◉ " + nome : nome, verGaragem ? pessoa.veiculoEmUsoMaisUm > 0 :
                            vitrine.TemVisual(i) && vitrine.Quadro != null))
                    vitrine.AlternarFoco(i);
                if (verGaragem)
                {
                    if (vitrine.Focado(i))
                        selecionado = pessoa;
                    estado = vitrine.Focado(i) && vitrine.CarroExibido != null ? vitrine.CarroExibido :
                        pessoa.veiculoEmUsoMaisUm > 0 ? L("Driving", "Dirigindo") : L("On foot", "Sem veículo");
                }
                Label(new Rect(esquerda + 3, area.yMax + 24, coluna - 6, 22), estado, rotuloDaVitrine, Muted);
                if (moderarTexto && pessoa.id != local && Button(new Rect(esquerda + 3, area.yMax + 48, coluna - 6, 24),
                    session.ChatSilenciado(pessoa.id) ? L("Unmute chat", "Reativar chat") : L("Mute chat", "Silenciar chat"), true))
                    session.AlternarSilencioChat(pessoa.id);
            }

            float linha = area.yMax + (moderarTexto ? 78f : 52f);
            if (verGaragem && selecionado != null && selecionado.id != local)
            {
                var situacao=session.SituacaoDaCarona(selecionado,out int ocupados,out int capacidade);
                bool perto=situacao==CostaSession.EstadoDaCarona.Disponivel;
                if(Button(new Rect(x+8,linha,145,28),L("Ride as passenger","Pegar carona"),perto))
                    session.PedirCarona(selecionado);
                var chave=(situacao,ocupados,capacidade,Portuguese);
                if(textoDaCarona==null||chaveDaCarona!=chave)
                {
                    chaveDaCarona=chave;
                    textoDaCarona=situacao switch
                    {
                    CostaSession.EstadoDaCarona.Disponivel=>L($"{ocupados}/{capacidade} seats · Host checks",
                        $"{ocupados}/{capacidade} bancos · Host confere"),
                    CostaSession.EstadoDaCarona.Incendio=>L("Car on fire · Stay clear","Carro em chamas · Afaste-se"),
                    CostaSession.EstadoDaCarona.Avariado=>L("Car destroyed","Carro destruído"),
                    CostaSession.EstadoDaCarona.Lotado=>L("All observed seats occupied","Bancos observados ocupados"),
                    CostaSession.EstadoDaCarona.EmMovimento=>L("Wait for the car to stop","Espere o carro parar"),
                    CostaSession.EstadoDaCarona.PrepareSe=>L("Stand outside a vehicle","Fique a pé e em pé"),
                    CostaSession.EstadoDaCarona.SemMotorista=>L("No driver selected","Sem motorista selecionado"),
                    _=>L("Approach the stopped car","Aproxime-se do carro parado")
                    };
                }
                Label(new Rect(x+161,linha,234,28),textoDaCarona,labels,
                    situacao is CostaSession.EstadoDaCarona.Incendio or CostaSession.EstadoDaCarona.Avariado?Gold:Muted);
                linha += 33f;
            }
            if (!preparada || vitrine.Paginas <= 1)
                return;
            if (Button(new Rect(x + 8, linha, 112, 31), L("Previous", "Anterior"), paginaDaSala > 0))
                paginaDaSala--;
            Label(new Rect(x + 159, linha, 88, 31), $"{vitrine.Pagina + 1} / {vitrine.Paginas}", rotuloDaVitrine, Muted);
            if (Button(new Rect(x + 286, linha, 112, 31), L("Next", "Próxima"), paginaDaSala + 1 < vitrine.Paginas))
                paginaDaSala++;
        }
        private void DesenharEncontro(float x, float y)
        {
            if (Button(new Rect(x + 8, y, 88, 28), L("Back", "Voltar"), true))
            {
                verEncontro = false;
                return;
            }
            if (Button(new Rect(x + 245, y, 152, 28), session.GuiaDoEncontro ?
                L("Clear marker", "Tirar marcação") : L("Mark yard", "Marcar pátio"), true))
                session.AlternarGuiaEncontro();
            Label(new Rect(x + 8, y + 34, 390, 27),
                L("Coastal Yard · Park your own vehicle", "Pátio Costeiro · Estacione seu veículo"), labels, Gold);
            bool perto = (session.Local.pos - CostaBuildTuning.CityWorkshop).sqrMagnitude < 100f && session.Local.playing;
            var evento = session.EncontroAtual;
            if (evento == null)
            {
                if (Button(new Rect(x + 8, y + 70, 187, 30), L("Open public meet", "Abrir encontro público"),
                    perto && session.Local.id == session.IdAnfitriao))
                    session.AbrirEncontro(false);
                if (Button(new Rect(x + 200, y + 70, 197, 30), L("Squad-only meet", "Só para o esquadrão"),
                    perto && System.Array.Exists(session.SquadRoster, p => p?.id == session.Local.id &&
                        p.liderEsquadrao == session.Local.id)))
                    session.AbrirEncontro(true);
                return;
            }
            string fase = evento.fase == 0 ? L("Registration", "Inscrições") : evento.fase == 1 ? L("Voting", "Votação") :
                L("Results", "Resultado");
            int maior = 0;
            foreach (var item in evento.expositores)
                if (item != null && item.votos > maior) maior = item.votos;
            Label(new Rect(x + 8, y + 68, 214, 29), $"{fase} · {evento.segundos}s", labels, Gold);
            if (evento.fase == 0 && Button(new Rect(x + 235, y + 67, 162, 28),
                evento.inscrito ? L("Registered", "Inscrito") : L("Register your car", "Inscrever meu carro"),
                perto && !evento.inscrito && session.Local.vehicle >= 0 && session.Local.seatIndex == 0))
                session.InscreverNoEncontro(evento.id);
            for (int i = 0; i < evento.expositores.Length; i++)
            {
                var item = evento.expositores[i];
                if (item == null || item.carro < 0 || item.carro >= CostaVehicle.GarageSize) continue;
                float top = y + 101 + i * 31;
                int cor = CostaBuildTuning.Option(item.preparo, CostaBuildTuning.Part.Paint);
                int rodas = CostaBuildTuning.Option(item.preparo, CostaBuildTuning.Part.Wheels);
                string medalha = evento.fase == 2 && maior > 0 && item.votos == maior ? "★ " : "";
                Label(new Rect(x + 8, top, 281, 28),
                    medalha + L($"{item.nome} · #{item.carro + 1} · paint {cor + 1} / wheels {rodas + 1}",
                    $"{item.nome} · #{item.carro + 1} · cor {cor + 1} / rodas {rodas + 1}"), labels, Gold);
                if (evento.fase == 1)
                {
                    if (Button(new Rect(x + 296, top, 99, 27), L("Vote", "Votar"),
                        perto && !evento.votou && item.id != session.Local.id))
                        session.VotarNoEncontro(evento.id, item.id);
                }
                else if (evento.fase == 2)
                    Label(new Rect(x + 296, top, 98, 27), L($"{item.votos} votes", $"{item.votos} votos"), labels, Muted);
            }
        }
    }
}
