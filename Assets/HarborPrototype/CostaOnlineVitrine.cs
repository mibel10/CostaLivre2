using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaOnlinePanel
    {
        private CostaSalaVitrine vitrine;
        private bool verVitrine;
        private int paginaDaSala;
        internal bool VitrineVisivel => verVitrine || socialOpen || showSquad;
        private int pingExibido = int.MinValue;
        private bool pingEmPortugues;
        private string textoDoPing;
        private (string ping, int kib, int entidades) ultimaRede;
        private string textoDaRede;
        private GUIStyle rotuloDaVitrine;

        internal void PrepararVitrine(HarborBlockout arte, Transform dono) =>
            vitrine = new CostaSalaVitrine(arte, dono);

        internal bool VoltarVitrine()
        {
            if (!verVitrine)
                return false;
            verVitrine = false;
            return true;
        }

        internal void AtualizarVitrine(bool paginaMultiplayer)
        {
            if (vitrine == null)
                return;
            if (!paginaMultiplayer || !verVitrine || session?.Online != true || TextEntryOpen)
            {
                vitrine.Ocultar();
                return;
            }
            vitrine.Atualizar(session, paginaDaSala);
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
                0 => L("RTT · <1 ms", "Ida e volta · <1 ms"),
                _ => L($"RTT · {exibido} ms", $"Ida e volta · {exibido} ms")
            };
            return textoDoPing;
        }

        private string StatusDaRede()
        {
            string ping = StatusDaLatencia();
            if (session.Hosting || session.NetworkBytesPerSecond <= 0)
                return ping;
            int kib = Mathf.RoundToInt(session.NetworkBytesPerSecond / 102.4f);
            var rede = (ping, kib, session.NetworkEntities);
            if (rede != ultimaRede)
            {
                ultimaRede = rede;
                textoDaRede = $"{ping}  ·  {kib / 10f:0.0} KiB/s  ·  {session.NetworkEntities} {L("entities", "entidades")}";
            }
            return textoDaRede;
        }

        private void DesenharVitrine(float x, float y, float altura)
        {
            if (vitrine == null)
                return;

            bool preparada = vitrine.Pagina >= 0;
            string total = preparada
                ? L($"Players in room · {vitrine.Total}", $"Jogadores na sala · {vitrine.Total}")
                : L("Loading participants…", "Carregando participantes…");
            Label(new Rect(x + 8, y, 244, 30), total, labels, Gold);
            Label(new Rect(x + 247, y, 151, 30), StatusDaLatencia(), labels, Muted);

            Rect area = new(x + 8, y + 34, 390, Mathf.Clamp(altura - 153f, 78f, 172f));
            Fill(area, RowBg);
            rotuloDaVitrine ??= Style(13, TextAnchor.MiddleCenter);
            if (preparada && vitrine.Total == 0)
                Label(area, L("No participants in this room", "Nenhum participante nesta sala"), rotuloDaVitrine, Muted);
            else if (preparada && !vitrine.TemAlgumVisual)
                Label(area, L("No character appearance received", "Nenhum visual de personagem recebido"), rotuloDaVitrine, Muted);
            else if (preparada && vitrine.Quadro != null)
                GUI.DrawTexture(area, vitrine.Quadro, ScaleMode.StretchToFill);
            else if (preparada)
                Label(area, L("3D preview unavailable on this device", "Prévia 3D indisponível neste aparelho"), rotuloDaVitrine, Muted);

            float coluna = area.width / CostaSalaVitrine.PorPagina;
            int local = session.Local.id;
            for (int i = 0; preparada && i < CostaSalaVitrine.PorPagina; i++)
            {
                var pessoa = vitrine.Pessoa(i);
                if (pessoa == null)
                    continue;
                float esquerda = area.x + coluna * i;
                if (vitrine.TemAlgumVisual && vitrine.Quadro != null && !vitrine.TemVisual(i))
                    Label(new Rect(esquerda, area.center.y - 13f, coluna, 26f), L("No appearance", "Visual pendente"),
                        rotuloDaVitrine, Muted);

                string nome = string.IsNullOrWhiteSpace(pessoa.name) ? L("Name unavailable", "Nome indisponível") : pessoa.name;
                string estado = pessoa.id == local ? L("You", "Você")
                    : pessoa.id == session.IdAnfitriao ? L("Host", "Anfitrião")
                    : pessoa.playing ? L("Playing", "Em jogo") : L("In lobby", "Na sala");
                if (Button(new Rect(esquerda + 3, area.yMax + 2, coluna - 6, 24),
                        vitrine.Focado(i) ? "◉ " + nome : nome, vitrine.TemVisual(i) && vitrine.Quadro != null))
                    vitrine.AlternarFoco(i);
                Label(new Rect(esquerda + 3, area.yMax + 24, coluna - 6, 22), estado, rotuloDaVitrine, Muted);
            }

            if (!preparada || vitrine.Paginas <= 1)
                return;
            float linha = area.yMax + 52;
            if (Button(new Rect(x + 8, linha, 112, 31), L("Previous", "Anterior"), paginaDaSala > 0))
                paginaDaSala--;
            Label(new Rect(x + 159, linha, 88, 31), $"{vitrine.Pagina + 1} / {vitrine.Paginas}", rotuloDaVitrine, Muted);
            if (Button(new Rect(x + 286, linha, 112, 31), L("Next", "Próxima"), paginaDaSala + 1 < vitrine.Paginas))
                paginaDaSala++;
        }
    }
}
