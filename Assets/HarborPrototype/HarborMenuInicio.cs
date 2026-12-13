using System;
using UnityEngine;
using static CostaLivre.CostaText;
using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed partial class HarborMenu
    {
        private static readonly Color MarfimDaCapa = new(.96f, .93f, .88f);
        private static readonly Color VerdeDaCapa = new(.57f, .85f, .76f);
        private GUIStyle tituloDaCapa, linhaDaCapa;
        private Texture2D horizonteDaCapa;
        private bool reduzirMovimentoMenu = PlayerPrefs.GetInt("CostaReduzirMovimentoMenu", 0) != 0;
        private bool AnimarMenu => !reduzirMovimentoMenu && !CostaTvSettings.ReduzirClaroes &&
            !CostaTvSettings.ContrasteNaTv && !HarborGraphics.PerfilLeveDoLauncher;
        private readonly Texture2D[] previasDosSlots = new Texture2D[CostaSlots.Quantidade];
        private readonly string[] resumosDosSlots = new string[CostaSlots.Quantidade];
        private readonly CostaCheckpoint[] pontosDosSlots = new CostaCheckpoint[CostaSlots.Quantidade];
        private readonly float[] brilhosDaCapa = new float[6];
        private readonly bool[] slotsDisponiveis = new bool[CostaSlots.Quantidade];
        private Func<int, bool> trocarSlot;
        private Func<bool> podeTrocarSlot;
        private Action abrirCampanha, abrirLivre, continuarSlot;
        private CostaCampaign campanhaDosSlots;
        private string avisoDosSlots = "";
        private int slotNaCapa = -1;
        private int horarioDaCapa = Mathf.Clamp(PlayerPrefs.GetInt("CostaHorarioCapa", 1), 0, 2);
        internal float HoraDaGaragem => horarioDaCapa switch { 0 => 8f, 1 => 18.6f, _ => 22f };
        internal bool GaragemNaCapa => DeployPage && LiveTitle && !CostaTvSettings.ContrasteNaTv &&
            PlayerPrefs.GetInt("CostaGaragemCapa", 1) == 1;
        internal string ModeloDaCapa { get; set; }
        internal int VeiculoExibido { get; set; } = -1;
        internal int FavoritoDaCapa { get; private set; } = PlayerPrefs.GetInt(CostaSlots.ChaveProgresso("CostaFavoritoCapa"), -1);

        private void ProximoFavorito(CostaLedger.Account conta)
        {
            int atual = VeiculoExibido;
            int inicio = Array.FindIndex(CostaDealership.Catalog, item => item.VehicleIndex == atual);
            for (int i = 1; i <= CostaDealership.Catalog.Length; i++)
            {
                int indice = CostaDealership.Catalog[(inicio + i) % CostaDealership.Catalog.Length].VehicleIndex;
                if ((conta.ownedVehicles & (1 << indice)) == 0) continue;
                FavoritoDaCapa = indice;
                PlayerPrefs.SetInt(CostaSlots.ChaveProgresso("CostaFavoritoCapa"), indice);
                return;
            }
        }

        internal void ConfigurarInicio(Func<int, bool> selecionar, Action campanha, Action livre, Action continuar, Func<bool> disponivel)
        {
            trocarSlot = selecionar;
            abrirCampanha = campanha;
            abrirLivre = livre;
            continuarSlot = continuar;
            podeTrocarSlot = disponivel;
            pageChanged = Time.unscaledTime;
        }

        internal void AvisarNoInicio(string mensagem) => avisoDosSlots = mensagem ?? "";

        private void RetomarSlotExibido(CostaJobs jobs, int slot, CostaSlots.Retomada modo)
        {
            // O clique retoma o mesmo slot anunciado na interface, nunca outro save.
            if (CostaSlots.Atual != slot || !jobs.Ledger.Disponivel || podeTrocarSlot?.Invoke() != true ||
                CostaSlots.Continuacao(jobs.Account).Modo != modo)
            {
                AvisarNoInicio(L("The active save changed. Review the slot and try again.",
                    "A partida ativa mudou. Confira o espaço e tente novamente."));
                return;
            }

            if (modo == CostaSlots.Retomada.Nenhuma)
                abrirCampanha?.Invoke();
            else
                continuarSlot?.Invoke();
        }

        private float ProgressoDaCapa(float atraso, float duracao)
        {
            if (!AnimarMenu)
                return 1f;
            float restante = 1f - Mathf.Clamp01((Time.unscaledTime - pageChanged - atraso) / duracao);
            return 1f - restante * restante * restante;
        }

        private void DesenharHorizonte(bool mostrarCena)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            if (CostaTvSettings.ContrasteNaTv)
            {
                Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);
                return;
            }

            if (horizonteDaCapa == null)
            {
                const int w = 192, h = 96;
                horizonteDaCapa = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    name = "Costa Livre — horizonte do menu",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                var pixels = new Color32[w * h];
                for (int iy = 0; iy < h; iy++)
                {
                    float y = 1f - iy / (h - 1f);
                    float distancia = Mathf.Abs(y - .462f);
                    for (int ix = 0; ix < w; ix++)
                    {
                        float x = ix / (w - 1f);
                        float abertura = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(x - .5f) * 2f);
                        float luz = Mathf.Exp(-distancia * 24f) * (.17f + abertura * .65f);
                        float fio = Mathf.Exp(-distancia * 310f) * (.10f + abertura * .36f);
                        float reflexo = y > .467f ? Mathf.Pow(Mathf.Max(0f,
                            Mathf.Sin(y * (460f + Mathf.Sin(x * 12f) * 16f))), 9f) * luz * .3f : 0f;
                        pixels[iy * w + ix] = Color.Lerp(new Color(.014f, .039f, .071f),
                            new Color(.36f, .58f, .68f), Mathf.Clamp01(luz * .42f + fio + reflexo));
                    }
                }
                horizonteDaCapa.SetPixels32(pixels);
                horizonteDaCapa.Apply(false, true);
            }

            Color antes = GUI.color;
            GUI.color = new Color(antes.r, antes.g, antes.b, antes.a * (mostrarCena ? GaragemNaCapa && ModeloDaCapa != null ? .24f : .87f : 1f));
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), horizonteDaCapa);
            GUI.color = antes;
            // Um reflexo de chegada, sem loop nem efeitos sobre a cena.
            float luzEntrada = ProgressoDaCapa(.04f, .90f);
            if (luzEntrada is > 0f and < 1f)
            {
                float centro = Screen.width * .5f;
                float largura = Screen.width * luzEntrada * .64f;
                Fill(new Rect(centro - largura * .5f, Screen.height * .462f, largura, 1f),
                    new Color(.65f, .85f, .91f, Mathf.Sin(luzEntrada * Mathf.PI) * .34f));
            }
        }

        internal static float InicioDaLista(float largura, float lista, bool garagem, bool seletor)
        {
            if (garagem) return 24f;
            float centro = (largura - lista) * .5f;
            return seletor ? Mathf.Min(centro, largura - 254f - lista) : centro;
        }

        private void DesenharInicio(MenuFrame frame, float altura, CostaJobs jobs, Action futebol, Action sair, CostaOnlinePanel online)
        {
            int slotAtivo = CostaSlots.Atual;
            if (slotAtivo != slotNaCapa)
            {
                FavoritoDaCapa = PlayerPrefs.GetInt(CostaSlots.ChaveProgresso("CostaFavoritoCapa"), -1);
                if (slotNaCapa >= 0)
                    avisoDosSlots = "";
                slotNaCapa = slotAtivo;
            }

            tituloDaCapa ??= new GUIStyle(hero) { alignment = TextAnchor.MiddleCenter };
            linhaDaCapa ??= new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            bool contraste = CostaTvSettings.ContrasteNaTv;
            float centro = frame.Width * .5f;
            float larguraTitulo = Mathf.Min(frame.Width - 36f, 720f);
            bool garagem = GaragemNaCapa && ModeloDaCapa != null;
            float yTitulo = altura * (garagem ? .115f : .21f) - 38f;
            float revelacao = ProgressoDaCapa(0f, .72f);
            Color antes = GUI.color;
            GUI.color = new Color(antes.r, antes.g, antes.b, antes.a * revelacao);
            tituloDaCapa.fontSize = MenuXbox ? 67 : 62;
            const string selo = "C O S T A   L I V R E";
            MeasureContent.text = selo + "  2";
            float natural = tituloDaCapa.CalcSize(MeasureContent).x;
            if (natural > larguraTitulo)
                tituloDaCapa.fontSize = Mathf.Max(21, Mathf.FloorToInt(tituloDaCapa.fontSize * larguraTitulo / natural));
            MeasureContent.text = selo;
            float texto = tituloDaCapa.CalcSize(MeasureContent).x;
            MeasureContent.text = "2";
            float dois = tituloDaCapa.CalcSize(MeasureContent).x;
            float gap = tituloDaCapa.fontSize * .30f;
            float inicio = centro - (texto + gap + dois) * .5f;
            float baselogo = yTitulo + (1f - revelacao) * 15f;
            Text(new Rect(inicio - 2, baselogo, texto + 4, 76), selo, tituloDaCapa,
                contraste ? Color.white : MarfimDaCapa);
            Text(new Rect(inicio + texto + gap - 2, baselogo, dois + 4, 76), "2", tituloDaCapa,
                contraste ? Color.white : new Color(.95f, .72f, .52f));
            GUI.color = antes;

            bool campanha = page == ScreenPage.Campaign;
            var retomada = CostaSlots.Continuacao(jobs.Account);
            bool temRetomada = retomada.Modo != CostaSlots.Retomada.Nenhuma;
            bool seletor = !campanha && LiveTitle && !contraste;
            int linhas = campanha ? futebol != null ? 5 : 4 : temRetomada || !jobs.Ledger.Disponivel ? 5 : 4;
            var (x, y, w, passo) = CostaControlesHud.Capa(frame.Width, altura, MenuAndroid, MenuXbox,
                campanha, garagem, seletor, linhas);
            if (garagem && !MenuAndroid)
                Cartao(new Rect(x, y - 6, w, linhas * passo + 12), new Color(.015f, .04f, .07f, .76f));
            string continuar = L("Continue", "Continuar");
            if (retomada.Modo == CostaSlots.Retomada.Campanha && retomada.Ponto?.execution is { } etapa)
                continuar = etapa.outcome == CostaCampaignExecution.Outcome.Ready
                    ? L("Continue · Decision", "Continuar · Decisão")
                    : L($"Continue · Stage {etapa.stage + 1}", $"Continuar · Etapa {etapa.stage + 1}");
            else if (retomada.Modo == CostaSlots.Retomada.Livre)
                continuar = L("Continue · Free roam", "Continuar · Livre");
            bool podeJogar = podeTrocarSlot?.Invoke() == true;
            bool disponivel = podeJogar && jobs.Ledger.Disponivel;
            bool entrada = GUI.enabled;
            if (campanha)
            {
                GUI.enabled = entrada && disponivel;
                // A capa retoma o último modo. Aqui o jogador pediu a campanha, mesmo
                // quando a localização mais recente for uma partida livre.
                bool emLivre = retomada.Modo == CostaSlots.Retomada.Livre;
                string rotulo = emLivre ? (CostaSlots.TemCampanha(jobs.Account)
                    ? L("Resume campaign", "Retomar campanha") : L("Start campaign", "Iniciar campanha"))
                    : temRetomada ? continuar : L("Start campaign", "Iniciar campanha");
                if (LinhaDeMenu(new Rect(x, y, w, passo), rotulo, 2450, 0, true))
                {
                    if (emLivre && CostaSlots.Atual == slotAtivo) abrirCampanha?.Invoke();
                    else RetomarSlotExibido(jobs, slotAtivo, retomada.Modo);
                }
                if (LinhaDeMenu(new Rect(x, y + passo, w, passo), L("Free roam", "Modo livre"), 2431, 1))
                    OpenPage(ScreenPage.MapaInicial);
                GUI.enabled = entrada && podeJogar;
                if (LinhaDeMenu(new Rect(x, y + passo * 2, w, passo), L("Saved games", "Partidas salvas"), 2433, 2))
                    AbrirSlots(jobs);
                if (futebol != null && LinhaDeMenu(new Rect(x, y + passo * 3, w, passo), L("Beach football", "Futebol de areia"), 2432, 3))
                    futebol();
                GUI.enabled = entrada;
                if (LinhaDeMenu(new Rect(x, y + passo * (futebol != null ? 4 : 3), w, passo), L("Back", "Voltar"), 2451, 4))
                    ShowDeploy();
            }
            else
            {
                if (temRetomada || !jobs.Ledger.Disponivel)
                {
                    GUI.enabled = entrada && disponivel;
                    if (LinhaDeMenu(new Rect(x, y, w, passo), continuar, 2430, 0, true))
                        RetomarSlotExibido(jobs, slotAtivo, retomada.Modo);
                    GUI.enabled = entrada;
                    y += passo;
                }
                if (LinhaDeMenu(new Rect(x, y, w, passo), L("Campaign", "Campanha"), 2452, 1, !temRetomada))
                    OpenPage(ScreenPage.Campaign);
                if (LinhaDeMenu(new Rect(x, y + passo, w, passo), L("Online", "Online"), 2434, 2))
                    ShowOnline();
                if (LinhaDeMenu(new Rect(x, y + passo * 2, w, passo), L("Friends playing now", "Amigos jogando agora"), 2454, 3))
                {
                    online.AbrirAmigosOnline();
                    ShowOnline();
                }
                if (LinhaDeMenu(new Rect(x, y + passo * 3, w, passo), L("Options", "Opções"), 2453, 4))
                    OpenPage(ScreenPage.Options);
            }

            if (seletor)
            {
                float direita = frame.Width - 242;
                float alvo = MenuAndroid ? 48 : MenuXbox ? 41 : 33;
                float baseSeletor = altura - (MenuAndroid ? 64 : 40) - alvo;
                if (MenuButton(new Rect(direita, baseSeletor - alvo - 5, 218, alvo),
                        GaragemNaCapa ? L("View city", "Ver cidade") : L("View garage", "Ver garagem"), false, foco: 7862))
                    PlayerPrefs.SetInt("CostaGaragemCapa", GaragemNaCapa ? 0 : 1);
                if (garagem)
                {
                    int adquiridos = jobs.Account.ownedVehicles;
                    if ((adquiridos & (adquiridos - 1)) != 0 && MenuButton(new Rect(direita, baseSeletor - 2 * (alvo + 5), 218, alvo),
                            L("Change favorite", "Trocar favorito"), false))
                        ProximoFavorito(jobs.Account);
                    string hora = horarioDaCapa switch { 0 => "08:00", 1 => "18:36", _ => "22:00" };
                    if (MenuButton(new Rect(direita, baseSeletor, 218, alvo), ModeloDaCapa + " · " + hora, false, foco: 7863))
                    {
                        horarioDaCapa = (horarioDaCapa + 1) % 3;
                        PlayerPrefs.SetInt("CostaHorarioCapa", horarioDaCapa);
                    }
                }
            }
            string dica = (MenuAndroid && !CostaUi.DicasDeControle ? CostaUi.Origem.Toque : CostaUi.Entrada) switch
            {
                CostaUi.Origem.Toque => L("Tap to select", "Toque para escolher"),
                CostaUi.Origem.Controle => L("Select", "Escolher"),
                _ => campanha ? L("Click to select     [Esc]  Back", "Clique para escolher     [Esc]  Voltar")
                    : L("Click to select     [Enter]  Play", "Clique para escolher     [Enter]  Jogar")
            };
            Color corDica = contraste ? Color.white : Grey;
            if (CostaUi.DicasDeControle)
            {
                CostaPadBindings.DesenharIcone(new Rect(18, altura - 30, 24, 24), "A", centeredButton);
                Text(new Rect(48, altura - 34, 110, 32), dica, label, corDica);
                if (campanha)
                {
                    CostaPadBindings.DesenharIcone(new Rect(164, altura - 30, 24, 24), "B", centeredButton);
                    Text(new Rect(194, altura - 34, 110, 32), L("Back", "Voltar"), label, corDica);
                }
            }
            else
            {
                if (CostaUi.DicasDeToque || MenuAndroid)
                {
                    // Anel de toque, não uma silhueta de mouse no celular.
                    Cartao(new Rect(17, altura - 28, 19, 19), corDica, 10);
                    Cartao(new Rect(19, altura - 26, 15, 15), Carbon, 8);
                    Cartao(new Rect(23, altura - 22, 7, 7), VerdeDaCapa, 4);
                }
                else
                {
                    Fill(new Rect(18, altura - 29, 15, 21), corDica);
                    Fill(new Rect(20, altura - 27, 11, 17), Carbon);
                    Fill(new Rect(20, altura - 27, 5, 7), corDica);
                }
                Text(new Rect(42, altura - 34f, frame.Width - 164f, 32f), dica, label, corDica);
            }
            string aviso = avisoDosSlots.Length > 0 ? avisoDosSlots : !jobs.Ledger.Disponivel
                ? L("Choose another save in Campaign", "Escolha outro save em Campanha") : "";
            if (aviso.Length > 0)
            {
                float larguraAviso = frame.Width - (seletor ? 290f : MenuAndroid && !campanha ? 174f : 72f);
                Text(new Rect(36f, altura - 62f, larguraAviso, 26f),
                    AjustarLinha(aviso, linhaDaCapa, larguraAviso - 4f), linhaDaCapa, contraste ? Color.white : Coral);
            }
            if (!campanha && LinhaDeMenu(new Rect(frame.Width - 122f, altura - (MenuAndroid ? 56f : 34f), 108f, MenuAndroid ? 48f : 32f),
                    L("Quit", "Sair"), 2429, 5, discreta: true))
                sair?.Invoke();
        }

        internal int BairroInicial { get; private set; } = -1;

        private void DesenharMapaInicial(MenuFrame frame, CostaJobs jobs)
        {
            float x = frame.Width * .5f - 300f, y = frame.Height * .5f - 199f;
            Fill(new Rect(x, y, 600, 398), Carbon);
            Text(new Rect(x + 22, y + 12, 550, 45), L("Free roam", "Modo livre"), headline, Paper);
            Text(new Rect(x + 22, y + 62, 555, 27), L("Choose a starting point", "Escolha onde começar"), label, Grey);
            bool habilitado = GUI.enabled;
            GUI.enabled = habilitado && podeTrocarSlot?.Invoke() == true && jobs.Ledger.Disponivel;
            int escolhido = CostaMap.DesenharCostaInicial(new Rect(x + 16, y + 90, 112, 239));
            if (escolhido >= 0)
                EntrarPeloMapa(escolhido);
            for (int linha = 0; linha < 4; linha++)
            {
                int bairro = 3 - linha;
                float topo = y + 93 + linha * 59;
                Color cor = bairro == 0 ? Copper : CostaCity.Districts[bairro - 1].Accent;
                Fill(new Rect(x + 135, topo, 3, 44), cor);
                string nome = bairro == 0 ? "Santa Luz" : CostaCity.Districts[bairro - 1].Name;
                string perto = bairro switch
                {
                    3 => L("Lookout club · Apartments", "Clube do Mirante · Apartamentos"),
                    2 => L("Tech center · Dealership", "Centro tecnológico · Concessionária"),
                    1 => L("Quay market · Garage", "Mercado do Cais · Garagem"),
                    _ => L("Workshop · Market", "Oficina · Empório")
                };
                if (MenuButton(new Rect(x + 139, topo, 147, 44), nome, false))
                    EntrarPeloMapa(bairro);
                Text(new Rect(x + 296, topo, 292, 44), AjustarLinha(perto, label, 288), label, cor);
            }
            if (MenuButton(new Rect(x + 60, y + 337, 280, 42), jobs.Account.retomadaLivre == null ?
                    L("Default start", "Início padrão") : L("Resume free roam", "Retomar modo livre"), false))
                EntrarPeloMapa(-1);
            GUI.enabled = habilitado;
            if (MenuButton(new Rect(x + 396, y + 337, 178, 42), L("Back", "Voltar"), false))
                VoltarDoMapaInicial();
        }

        private void EntrarPeloMapa(int bairro)
        {
            BairroInicial = bairro;
            abrirLivre?.Invoke();
        }

        internal bool VoltarDoMapaInicial()
        {
            if (page != ScreenPage.MapaInicial)
                return false;
            OpenPage(ScreenPage.Campaign);
            return true;
        }

        private bool LinhaDeMenu(Rect area, string texto, int id, int ordem, bool principal = false, bool discreta = false)
        {
            float t = ProgressoDaCapa(.13f + ordem * .062f, .43f);
            var antes = GUI.color;
            var conteudo = GUI.contentColor;
            bool habilitado = GUI.enabled;
            bool hover = habilitado && PonteiroDoMenu(area);
            Color textoCor = CostaTvSettings.ContrasteNaTv ? Color.white : MarfimDaCapa;
            if (hover && !CostaTvSettings.ContrasteNaTv)
                textoCor = VerdeDaCapa;
            if (Event.current.type == EventType.Repaint)
            {
                float alvo = hover ? 1f : 0f;
                float brilho = AnimarMenu ? Mathf.MoveTowards(brilhosDaCapa[ordem], alvo,
                    Time.unscaledDeltaTime * 8f) : alvo;
                brilhosDaCapa[ordem] = brilho;
                if (!discreta && MenuAndroid)
                {
                    Color baseToque = principal ? new Color(.045f, .215f, .225f, .94f) :
                        new Color(.012f, .054f, .09f, .86f);
                    var fundo = Color.Lerp(baseToque, new Color(.08f, .34f, .37f), brilho);
                    fundo.a *= t;
                    Cartao(new Rect(area.x, area.y + 3, area.width, area.height - 6), fundo, 12f);
                    if (principal || hover)
                        Fill(new Rect(area.x + 9, area.center.y - 10, 3, 20), textoCor);
                }
                else if (!discreta && MenuXbox && brilho > 0f)
                {
                    Cartao(new Rect(area.x, area.y + 2, area.width, area.height - 4),
                        new Color(.03f, .14f, .18f, .94f * brilho * t));
                    Fill(new Rect(area.x + 14, area.center.y - 11, 4, 22), textoCor);
                }
                if (!MenuAndroid && (principal || brilho > 0f))
                {
                    float largura = Mathf.Lerp(principal ? 94f : 0f, 119f, brilho) * t;
                    Color cor = CostaTvSettings.ContrasteNaTv ? Color.white : VerdeDaCapa;
                    cor.a = (habilitado ? t * .94f : t * .28f) * (principal ? 1f : brilho);
                    Fill(new Rect(area.center.x - largura * .5f, area.yMax - 4f, largura, 2f), cor);
                }
            }
            GUI.color = new Color(antes.r, antes.g, antes.b, antes.a * t);
            GUI.contentColor = textoCor;
            int original = centeredButton.fontSize;
            Vector2 posicao = centeredButton.contentOffset;
            centeredButton.contentOffset = new Vector2(0f, (1f - t) * 9f);
            centeredButton.fontSize = discreta ? (MenuSimplificado ? 17 : 14) :
                principal ? (MenuXbox ? 28 : 24) : (MenuXbox ? 23 : MenuAndroid ? 21 : 19);
            MeasureContent.text = texto;
            float requerido = centeredButton.CalcSize(MeasureContent).x;
            float util = area.width - (MenuSimplificado && !discreta ? 48 : 10);
            if (requerido > util)
                centeredButton.fontSize = Mathf.Max(13, Mathf.FloorToInt(centeredButton.fontSize * util / requerido));
            bool clicou = CostaUi.Button(area, texto, centeredButton, focusId: id, animarEscala: false);
            centeredButton.fontSize = original;
            centeredButton.contentOffset = posicao;
            GUI.contentColor = conteudo;
            GUI.color = antes;
            return clicou;
        }

        internal void NotificarPreviaPublicada(int slot, CostaCheckpoint ponto)
        {
            if (page != ScreenPage.Saves || slot < 0 || slot >= previasDosSlots.Length ||
                ponto == null || !ReferenceEquals(ponto, pontosDosSlots[slot]))
                return;
            Texture2D atualizada = CostaSlots.LerPrevia(slot, ponto);
            if (atualizada == null)
                return;
            if (previasDosSlots[slot] != null)
                UnityEngine.Object.Destroy(previasDosSlots[slot]);
            previasDosSlots[slot] = atualizada;
        }

        private void AbrirSlots(CostaJobs jobs)
        {
            if (podeTrocarSlot?.Invoke() != true)
                return;
            campanhaDosSlots ??= CostaCampaign.Load(mareDeVirada: true);
            for (int i = 0; i < CostaSlots.Quantidade; i++)
            {
                var banco = i == CostaSlots.Atual ? jobs.Ledger : new CostaLedger(CostaSlots.ArquivoDoSaldo(i));
                var conta = banco.ContaSoloExistente;
                slotsDisponiveis[i] = banco.Disponivel;
                resumosDosSlots[i] = banco.Disponivel ? CostaSlots.Resumir(conta, campanhaDosSlots)
                    : L("Could not read this save", "Não foi possível ler esta partida");
                var ponto = conta != null && banco.Disponivel ? CostaSlots.Continuacao(conta).Ponto : null;
                // Reaproveita a prévia quando o checkpoint é o mesmo; relê só na troca.
                if (!ReferenceEquals(ponto, pontosDosSlots[i]) || previasDosSlots[i] == null)
                {
                    if (previasDosSlots[i] != null)
                        UnityEngine.Object.Destroy(previasDosSlots[i]);
                    previasDosSlots[i] = ponto != null ? CostaSlots.LerPrevia(i, ponto) : null;
                }
                pontosDosSlots[i] = ponto;
            }
            avisoDosSlots = "";
            OpenPage(ScreenPage.Saves);
        }

        private void DesenharSlots(float x, float top, float altura)
        {
            float width = Mathf.Min(MenuFrame.Current.Width - x - 24, 650);
            top = Mathf.Min(top, altura - 360);
            Text(new Rect(x, top, width, 62), L("Saved games", "Partidas salvas"), headline, Paper);
            for (int i = 0; i < CostaSlots.Quantidade; i++)
            {
                float y = top + 69 + i * 76;
                bool atual = CostaSlots.Atual == i;
                Rect cartao = new(x, y, width, 67);
                Fill(cartao, Carbon);
                Fill(new Rect(x, y, 3, 67), atual ? Copper : Line);
                float textoX = x + 16;
                if (previasDosSlots[i] != null)
                {
                    GUI.DrawTexture(new Rect(x + 8, y + 5, 103, 57), previasDosSlots[i], ScaleMode.ScaleToFit);
                    textoX = x + 122;
                }
                string titulo = atual ? L($"Slot {i + 1:00} · Active", $"Espaço {i + 1:00} · Ativo") : L($"Slot {i + 1:00}", $"Espaço {i + 1:00}");
                Text(new Rect(textoX, y + 6, width - (textoX - x) - 154, 28), titulo, subhead, Paper);
                float disponivel = width - (textoX - x) - 154;
                Text(new Rect(textoX, y + 33, disponivel, 27),
                    AjustarLinha(resumosDosSlots[i], label, disponivel), label, Grey);
                if (!slotsDisponiveis[i])
                    continue;
                bool habilitado = GUI.enabled;
                GUI.enabled &= podeTrocarSlot?.Invoke() == true;
                bool escolhido = MenuButton(new Rect(x + width - 143, y + 12, 132, 43),
                    atual ? L("Return", "Voltar") : L("Select", "Selecionar"), atual, true, foco: 2440 + i);
                if (!escolhido && MenuAndroid && CostaUi.TouchPointer)
                    escolhido = CostaUi.Pick(cartao);
                GUI.enabled = habilitado;
                if (escolhido)
                {
                    if (trocarSlot(i))
                        ShowDeploy();
                    else
                        avisoDosSlots = L("Could not switch saves. Try again.", "Não foi possível trocar de partida. Tente de novo.");
                }
            }
            if (MenuButton(new Rect(x, top + 303, 126, 40), L("Back", "Voltar"), false, foco: 2449))
                ShowDeploy();
            Text(new Rect(x + 140, top + 303, width - 140, 40), avisoDosSlots, label, Coral);
        }

        private void LiberarPrevias()
        {
            if (horizonteDaCapa != null)
                UnityEngine.Object.Destroy(horizonteDaCapa);
            horizonteDaCapa = null;
            foreach (Texture2D previa in previasDosSlots)
                if (previa != null)
                    UnityEngine.Object.Destroy(previa);
        }
    }
}
