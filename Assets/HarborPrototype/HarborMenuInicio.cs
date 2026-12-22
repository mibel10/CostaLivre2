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
        private GUIStyle tituloDaCapa, linhaDaCapa, acaoDaCapa, acaoDuplaDaCapa;
        private Texture2D horizonteDaCapa, orlaDaCapa;
        private long dataDoBilhete, minutosDoBilhete;
        private bool portuguesDoBilhete;
        private string horarioDoBilhete, continuarEtapa;
        private int etapaExibida = -1;
        private bool etapaEmPortugues;
        private static readonly string[] EspacosPt = { "ESPAÇO 01", "ESPAÇO 02", "ESPAÇO 03" };
        private static readonly string[] EspacosEn = { "SLOT 01", "SLOT 02", "SLOT 03" };
        private bool reduzirMovimentoMenu = PlayerPrefs.GetInt("CostaReduzirMovimentoMenu", 0) != 0;
        private bool AnimarMenu => !ReduzirMovimento && !CostaTvSettings.ReduzirClaroes &&
            !CostaTvSettings.ContrasteNaTv && !HarborGraphics.PerfilLeveDoLauncher;
        private static readonly string[] SelecaoProvisoriaPt =
        {
            "Espaço 01 provisório · Releia em Partidas salvas",
            "Espaço 02 provisório · Releia em Partidas salvas",
            "Espaço 03 provisório · Releia em Partidas salvas"
        };
        private static readonly string[] SelecaoProvisoriaEn =
        {
            "Slot 01 provisional · Recheck in Saved Games",
            "Slot 02 provisional · Recheck in Saved Games",
            "Slot 03 provisional · Recheck in Saved Games"
        };
        private readonly Texture2D[] previasDosSlots = new Texture2D[CostaSlots.Quantidade];
        private readonly string[] resumosDosSlots = new string[CostaSlots.Quantidade];
        private readonly CostaCheckpoint[] pontosDosSlots = new CostaCheckpoint[CostaSlots.Quantidade];
        private readonly (CostaSlots.Retomada Modo, long Utc)[] retomadasDosSlots =
            new (CostaSlots.Retomada Modo, long Utc)[CostaSlots.Quantidade];
        private readonly string[] etiquetasDosSlots = new string[CostaSlots.Quantidade];
        private long minutoDasEtiquetasDosSlots = -1;
        private bool idiomaDasEtiquetasDosSlots;
        private GUIStyle detalheDosSlots;
        private readonly float[] brilhosDaCapa = new float[7];
        private readonly bool[] slotsDisponiveis = new bool[CostaSlots.Quantidade];
        private Func<int, bool> trocarSlot;
        private Func<bool> podeTrocarSlot;
        private Action abrirCampanha, abrirLivre, continuarSlot, abrirTutorial;
        private CostaCampaign campanhaDosSlots;
        private ScreenPage origemDoMapa, origemDosSlots;
        private string avisoDosSlots = "";
        private int slotNaCapa = -1;
        private int horarioDaCapa = Mathf.Clamp(PlayerPrefs.GetInt("CostaHorarioCapa", 1), 0, 2);
        internal float HoraDaGaragem => horarioDaCapa switch { 0 => 8f, 1 => 18.6f, _ => 22f };
        internal bool GaragemNaCapa => DeployPage && LiveTitle && !CostaTvSettings.ContrasteNaTv &&
            PlayerPrefs.GetInt("CostaGaragemCapa", 1) == 1;
        internal string ModeloDaCapa { get; set; }
        internal int VeiculoExibido { get; set; } = -1;
        private int slotDoFavorito = -1, favoritoDaCapa = -1;
        internal int FavoritoDaCapa
        {
            get
            {
                if (slotDoFavorito != CostaSlots.Atual)
                {
                    slotDoFavorito = CostaSlots.Atual;
                    favoritoDaCapa = PlayerPrefs.GetInt(CostaSlots.ChaveProgresso("CostaFavoritoCapa"), -1);
                }
                return favoritoDaCapa;
            }
        }

        internal bool MarcarFavoritoDaCapa(CostaLedger.Account conta, int indice)
        {
            if (conta == null || !CostaProntidaoDaGaragem.FavoritoValido(conta.ownedVehicles, indice,
                CostaVehicle.GarageSize) || !CostaDealership.FindListing(indice, out _))
                return false;
            // Carrega o slot atual mesmo se a capa ainda não foi desenhada.
            if (FavoritoDaCapa == indice) return true;
            favoritoDaCapa = indice;
            PlayerPrefs.SetInt(CostaSlots.ChaveProgresso("CostaFavoritoCapa"), indice);
            return true;
        }

        private void ProximoFavorito(CostaLedger.Account conta)
        {
            int atual = VeiculoExibido;
            int inicio = Array.FindIndex(CostaDealership.Catalog, item => item.VehicleIndex == atual);
            for (int i = 1; i <= CostaDealership.Catalog.Length; i++)
            {
                int indice = CostaDealership.Catalog[(inicio + i) % CostaDealership.Catalog.Length].VehicleIndex;
                if ((conta.ownedVehicles & (1 << indice)) == 0) continue;
                if (MarcarFavoritoDaCapa(conta, indice)) return;
            }
        }

        internal void ConfigurarInicio(Func<int, bool> selecionar, Action campanha, Action livre, Action continuar, Func<bool> disponivel, Action tutorial)
        {
            trocarSlot = selecionar;
            abrirCampanha = campanha;
            abrirLivre = livre;
            abrirTutorial = tutorial;
            continuarSlot = continuar;
            podeTrocarSlot = disponivel;
            pageChanged = Time.unscaledTime;
        }

        internal void AvisarNoInicio(string mensagem) => avisoDosSlots = mensagem ?? "";

        private void RetomarSlotExibido(CostaJobs jobs, int slot, CostaSlots.Retomada modo)
        {
            // O clique retoma o mesmo slot anunciado na interface, nunca outro save.
            if (CostaSlots.Atual != slot || !jobs.PodeAbrirSlot || podeTrocarSlot?.Invoke() != true ||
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

        // Arte própria para o modo leve: cais, farol e reflexos no mesmo mapa
        // de pixels. Só é produzido uma vez e não exige câmera ou cena adicional.
        private static readonly byte[] LinhaDoCais =
        {
            0, 0, 1, 2, 4, 2, 6, 4, 3, 7, 2, 1, 3, 6, 6, 2,
            5, 8, 2, 1, 3, 10, 13, 7, 4, 9, 6, 3, 2, 4, 2, 1,
            1, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 2, 3, 4, 3, 1
        };

        private static Color SilhuetaDoCais(Color fundo, int coluna, int linha)
        {
            // O quadro de 288 x 144 é lido de cima para baixo, com maré na linha 67.
            int mar = linha - 67;
            int deslocamento = mar > 0 ? ((mar * 13) % 7) - 3 : 0;
            int x = Mathf.Clamp(coluna + deslocamento, 0, 287);
            int y = Mathf.Abs(mar);
            int d = x - 185;
            float reflexo = mar <= 0 ? 1f : (.18f + .06f * (mar % 4)) * Mathf.Clamp01(1f - mar / 48f);
            Color sol = new(.99f, .55f, .32f);
            Color cais = new(.023f, .091f, .14f);
            Color cor = Color.Lerp(fundo, sol, .33f * Mathf.Clamp01(1f - (d * d + y * y) / 3400f));
            if (d * d + (y - 11) * (y - 11) <= 13 * 13 && (y >= 12 || y % 3 != 0))
                cor = Color.Lerp(sol, MarfimDaCapa, y / 42f);
            if (y <= LinhaDoCais[x / 6] && x % 6 != 5)
                cor = y > 1 && x % 3 == 1 && y % 3 == 0 ? Color.Lerp(cais, sol, .7f) : cais;
            int torre = Mathf.Abs(x - 247);
            if (torre <= 3 && y <= 19)
                cor = y is 15 or 16 ? MarfimDaCapa : y is 6 or 7 ? sol : cais;
            if (y == 14 && torre <= 5 || y == 0) cor = cais;
            return Color.Lerp(fundo, cor, reflexo);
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

            Texture2D imagem = mostrarCena ? horizonteDaCapa : orlaDaCapa;
            if (imagem == null)
            {
                int w = mostrarCena ? 192 : 288, h = w / 2;
                imagem = new Texture2D(w, h, TextureFormat.RGBA32, false)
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
                        Color fundo = Color.Lerp(new Color(.014f, .039f, .071f),
                            new Color(.36f, .58f, .68f), Mathf.Clamp01(luz * .42f + fio + reflexo));
                        pixels[iy * w + ix] = mostrarCena ? fundo : SilhuetaDoCais(fundo, ix, h - 1 - iy);
                    }
                }
                imagem.SetPixels32(pixels);
                imagem.Apply(false, true);
                if (mostrarCena) horizonteDaCapa = imagem;
                else orlaDaCapa = imagem;
            }

            Color antes = GUI.color;
            GUI.color = new Color(antes.r, antes.g, antes.b, antes.a * (mostrarCena ? GaragemNaCapa && ModeloDaCapa != null ? .24f : .54f : 1f));
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), imagem);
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

        private void MarcaDaOrla(CostaPainelDaOrla.Capa capa, bool campanha)
        {
            float x = capa.X, y = capa.TopoMarca, w = capa.Largura;
            float t = ProgressoDaCapa(0f, .46f);
            Color antes = GUI.color;
            GUI.color = new Color(antes.r, antes.g, antes.b, antes.a * t);
            Color ouro = CostaTvSettings.ContrasteNaTv ? Color.white : Copper;
            Color gelo = CostaTvSettings.ContrasteNaTv ? Color.white : VerdeDaCapa;
            tituloDaCapa ??= new GUIStyle(hero) { alignment = TextAnchor.MiddleLeft };
            tituloDaCapa.fontSize = 60;
            MeasureContent.text = "COSTA LIVRE 2";
            float natural = tituloDaCapa.CalcSize(MeasureContent).x;
            if (natural > w - 6)
                tituloDaCapa.fontSize = Mathf.Max(21, Mathf.FloorToInt(60 * (w - 6) / natural));
            MeasureContent.text = "COSTA LIVRE ";
            float prefixo = tituloDaCapa.CalcSize(MeasureContent).x;
            Text(new Rect(x, y + (1 - t) * 7, w, 59), "COSTA LIVRE", tituloDaCapa, Paper);
            Text(new Rect(x + prefixo, y + (1 - t) * 7, w - prefixo, 59), "2", tituloDaCapa, ouro);
            Fill(new Rect(x + 1, y + 62, w - 2, 1), Line);
            Fill(new Rect(x + 1, y + 62, (w - 2) * t * .26f, 2), ouro);
            Text(new Rect(x + 3, y + 65, w - 6, 27), campanha ? L("CAMPAIGN", "CAMPANHA") :
                L("PLAY", "JOGAR"), label, gelo);
            GUI.color = antes;
        }

        private string QuandoSalvou(long gravado)
        {
            long agora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long minutos = gravado > agora || gravado <= 0 ? -1 : (agora - gravado) / 60;
            if (horarioDoBilhete == null || gravado != dataDoBilhete || minutos != minutosDoBilhete ||
                portuguesDoBilhete != Portuguese)
            {
                dataDoBilhete = gravado;
                minutosDoBilhete = minutos;
                portuguesDoBilhete = Portuguese;
                horarioDoBilhete = CostaSlots.TempoDesdeGravacao(gravado, agora);
            }
            return horarioDoBilhete;
        }

        // O bilhete é só leitura: posição e data vêm da mesma escolha de Continuar.
        // Não abrir um segundo livro nem carregar miniaturas durante OnGUI.
        private void BilheteDaOrla(CostaPainelDaOrla.Capa capa, CostaJobs jobs, int slot,
            (CostaSlots.Retomada Modo, CostaCheckpoint Ponto, long Utc) retomada, bool campanha, bool podeJogar)
        {
            float x = capa.XBilhete, y = capa.YBilhete, w = capa.LarguraBilhete;
            string espaco = (Portuguese ? EspacosPt : EspacosEn)[slot];
            string local = !jobs.PodeAbrirSlot ? L("Unavailable", "Indisponível") :
                retomada.Ponto != null ? CostaCity.RegionName(retomada.Ponto.position) :
                retomada.Modo == CostaSlots.Retomada.Frete ? L("Last delivery", "Último frete") :
                retomada.Modo == CostaSlots.Retomada.Campanha ? L("Campaign", "Campanha") :
                L("New game", "Nova partida");
            bool gravado = jobs.PodeAbrirSlot && retomada.Modo != CostaSlots.Retomada.Nenhuma;
            Color destaque = CostaTvSettings.ContrasteNaTv ? Color.white : VerdeDaCapa;
            Cartao(new Rect(x, y, w, campanha ? 101f : 153f), Carbon, 10);
            Fill(new Rect(x, y + 11, 3, 21), destaque);
            Text(new Rect(x + 13, y + 6, w - 26, 28), espaco, label, destaque);
            Text(new Rect(x + 13, y + 35, w - 26, 30), AjustarLinha(local, subhead, w - 26), subhead, Paper);
            string data = gravado ? QuandoSalvou(retomada.Utc) :
                jobs.PodeAbrirSlot ? L("No checkpoint", "Sem checkpoint") : L("Read error", "Falha na leitura");
            Text(new Rect(x + 13, y + 65, w - 26, 26), AjustarLinha(data, label, w - 26), label, Grey);
            if (campanha) return; // A mesma ação já faz parte da lista de campanha.
            bool entrada = GUI.enabled;
            GUI.enabled = entrada && podeJogar;
            if (MenuButton(new Rect(x + 8, y + 96, w - 16, 49), L("Change save", "Trocar partida"),
                    false, true, 7864))
                AbrirSlots(jobs);
            GUI.enabled = entrada;
        }

        private void DesenharInicio(MenuFrame frame, float altura, CostaJobs jobs, Action futebol, Action sair, CostaOnlinePanel online)
        {
            int slotAtivo = CostaSlots.Atual;
            if (slotAtivo != slotNaCapa)
            {
                if (slotNaCapa >= 0)
                    avisoDosSlots = "";
                slotNaCapa = slotAtivo;
            }

            linhaDaCapa ??= new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            bool contraste = CostaTvSettings.ContrasteNaTv;
            bool garagem = GaragemNaCapa && ModeloDaCapa != null;
            bool campanha = page == ScreenPage.Campaign;
            var retomada = CostaSlots.Continuacao(jobs.Account);
            bool temRetomada = retomada.Modo != CostaSlots.Retomada.Nenhuma;
            bool seletor = !campanha && LiveTitle && !contraste;
            int linhas = campanha ? futebol != null ? 5 : 4 : temRetomada || !jobs.PodeAbrirSlot ? 5 : 4;
            var capa = new CostaPainelDaOrla.Capa(frame.Width, altura, MenuAndroid, MenuXbox,
                campanha, garagem, seletor, linhas);
            float x = capa.X, y = capa.Y, w = capa.Largura, passo = capa.Passo;
            Cartao(new Rect(x - 12, capa.TopoMarca - 8, w + 24, linhas * passo + 118),
                new Color(.015f, .04f, .07f, .82f), 12);
            MarcaDaOrla(capa, campanha);
            string continuar = L("Continue", "Continuar");
            if (retomada.Modo == CostaSlots.Retomada.Campanha && retomada.Ponto?.execution is { } etapa)
            {
                if (etapa.outcome == CostaCampaignExecution.Outcome.Ready)
                    continuar = L("Continue · Decision", "Continuar · Decisão");
                else
                {
                    if (continuarEtapa == null || etapaExibida != etapa.stage || etapaEmPortugues != Portuguese)
                    {
                        etapaExibida = etapa.stage;
                        etapaEmPortugues = Portuguese;
                        continuarEtapa = Portuguese ? $"Continuar · Etapa {etapa.stage + 1}" : $"Continue · Stage {etapa.stage + 1}";
                    }
                    continuar = continuarEtapa;
                }
            }
            else if (retomada.Modo == CostaSlots.Retomada.Livre)
                continuar = L("Continue · Free roam", "Continuar · Livre");
            else if (retomada.Modo == CostaSlots.Retomada.Frete)
                continuar = L("Continue · Last delivery", "Continuar · Último frete");
            bool podeJogar = podeTrocarSlot?.Invoke() == true;
            bool disponivel = podeJogar && jobs.PodeAbrirSlot;
            bool entrada = GUI.enabled;
            if (campanha)
            {
                GUI.enabled = entrada && disponivel;
                // A capa retoma o último modo. Aqui o jogador pediu a campanha, mesmo
                // quando a localização mais recente for uma partida livre.
                bool emOutroModo = temRetomada && retomada.Modo != CostaSlots.Retomada.Campanha;
                string rotulo = emOutroModo ? (CostaSlots.TemCampanha(jobs.Account)
                    ? L("Resume campaign", "Retomar campanha") : L("Start campaign", "Iniciar campanha"))
                    : temRetomada ? continuar : L("Start campaign", "Iniciar campanha");
                if (LinhaDeMenu(new Rect(x, y, w, passo), rotulo, 2450, 0, true))
                {
                    if (emOutroModo && CostaSlots.Atual == slotAtivo) abrirCampanha?.Invoke();
                    else RetomarSlotExibido(jobs, slotAtivo, retomada.Modo);
                }
                if (LinhaDeMenu(new Rect(x, y + passo, w, passo), L("Free roam", "Modo livre"), 2431, 1))
                    AbrirMapaInicial();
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
                if (temRetomada || !jobs.PodeAbrirSlot)
                {
                    GUI.enabled = entrada && disponivel;
                    if (LinhaDeMenu(new Rect(x, y, w, passo), continuar, 2430, 0, true))
                        RetomarSlotExibido(jobs, slotAtivo, retomada.Modo);
                    GUI.enabled = entrada;
                    y += passo;
                }
                var rota = CostaPainelDaOrla.ModoDaCapa(x, w, false);
                var livre = CostaPainelDaOrla.ModoDaCapa(x, w, true);
                if (LinhaDeMenu(new Rect(rota.X, y, rota.Largura, passo), L("Campaign", "Campanha"),
                    2452, 1, !temRetomada && disponivel, dupla: true))
                    OpenPage(ScreenPage.Campaign);
                GUI.enabled = entrada && disponivel;
                if (LinhaDeMenu(new Rect(livre.X, y, livre.Largura, passo), L("Free roam", "Modo livre"),
                    2455, 6, dupla: true))
                    AbrirMapaInicial();
                GUI.enabled = entrada;
                if (LinhaDeMenu(new Rect(x, y + passo, w, passo), L("Multiplayer", "Multijogador"), 2434, 2))
                    ShowOnline();
                if (LinhaDeMenu(new Rect(x, y + passo * 2, w, passo), L("Friends playing now", "Amigos jogando agora"), 2454, 3))
                {
                    online.AbrirAmigosOnline();
                    ShowOnline();
                }
                if (LinhaDeMenu(new Rect(x, y + passo * 3, w, passo), L("Options", "Opções"), 2453, 4))
                    OpenPage(ScreenPage.Options);
            }

            // Registrar a ação principal antes do atalho de troca no foco direcional.
            BilheteDaOrla(capa, jobs, slotAtivo, retomada, campanha, podeJogar);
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
                if (MenuXbox)
                    DicaDePercursoXbox(campanha ? 312 : 164, altura - 34);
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
            string aviso = avisoDosSlots.Length > 0 ? avisoDosSlots : CostaSlots.SelecaoCorrompida
                ? L("Selection lost. Choose a slot in Saved Games.", "Seleção perdida. Escolha um espaço em Partidas salvas.")
                : CostaSlots.SelecaoInsegura
                ? (Portuguese ? SelecaoProvisoriaPt : SelecaoProvisoriaEn)[slotAtivo]
                : !jobs.PodeAbrirSlot
                    ? L("Reopen it in Saved Games or select another slot", "Reabra em Partidas salvas ou escolha outro espaço") : "";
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

        private void AbrirMapaInicial()
        {
            origemDoMapa = page;
            OpenPage(ScreenPage.MapaInicial);
        }

        private void DesenharMapaInicial(MenuFrame frame, CostaJobs jobs)
        {
            float x = frame.Width * .5f - 300f, y = frame.Height * .5f - 199f;
            Cartao(new Rect(x, y, 600, 398), Enseada, 14);
            Fill(new Rect(x + 22, y, 48, 3), VerdeDaCapa);
            Text(new Rect(x + 22, y + 12, 550, 45), L("Free roam", "Modo livre"), headline, Paper);
            bool selecaoIncerta = CostaSlots.SelecaoInsegura;
            bool podeJogar = podeTrocarSlot?.Invoke() == true && jobs.PodeAbrirSlot && !selecaoIncerta;
            Text(new Rect(x + 22, y + 62, 555, 27), podeJogar ?
                L("Choose a district · No campaign required", "Escolha um bairro · Sem missão obrigatória") :
                selecaoIncerta ? L("Confirm a slot in Saved Games before playing", "Confirme um espaço em Partidas salvas antes de jogar") :
                L("Save unavailable · Return and choose another", "Partida indisponível · Volte e escolha outra"),
                label, podeJogar ? Grey : Coral);
            bool habilitado = GUI.enabled;
            GUI.enabled = habilitado && podeJogar;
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
                if (MenuButton(new Rect(x + 139, topo, 147, 44), nome, false, foco: 2460 + bairro))
                    EntrarPeloMapa(bairro);
                Text(new Rect(x + 296, topo, 292, 44), AjustarLinha(perto, label, 288), label, cor);
            }
            if (MenuButton(new Rect(x + 22, y + 337, 184, 42), jobs.Account.retomadaLivre == null ?
                    L("Default start", "Início padrão") : L("Resume free roam", "Retomar modo livre"), false, foco: 2464))
                EntrarPeloMapa(-1);
            if (abrirTutorial != null && MenuButton(new Rect(x + 216, y + 337, 202, 42),
                    L("Learn to play", "Aprender a jogar"), false, foco: 2483))
                abrirTutorial();
            GUI.enabled = habilitado;
            if (MenuButton(new Rect(x + 429, y + 337, 149, 42), L("Back", "Voltar"), false, foco: 2465))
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
            OpenPage(origemDoMapa == ScreenPage.Campaign ? ScreenPage.Campaign : ScreenPage.Deploy);
            return true;
        }

        internal bool VoltarDasPartidasSalvas()
        {
            if (page != ScreenPage.Saves)
                return false;
            OpenPage(origemDosSlots == ScreenPage.Campaign ? ScreenPage.Campaign : ScreenPage.Deploy);
            return true;
        }

        private bool LinhaDeMenu(Rect area, string texto, int id, int ordem, bool principal = false, bool discreta = false, bool dupla = false)
        {
            float t = ProgressoDaCapa(.13f + (dupla ? 1 : ordem) * .062f, .43f);
            var antes = GUI.color;
            var conteudo = GUI.contentColor;
            bool habilitado = GUI.enabled;
            bool hover = habilitado && PonteiroDoMenu(area);
            bool contraste = CostaTvSettings.ContrasteNaTv;
            bool destacar = !discreta && principal && habilitado;
            Color textoCor = destacar ? Color.black : contraste ? Color.white : !habilitado ? Grey :
                hover ? VerdeDaCapa : MarfimDaCapa;
            if (Event.current.type == EventType.Repaint && !discreta)
            {
                float alvo = hover ? 1f : 0f;
                float brilho = AnimarMenu ? Mathf.MoveTowards(brilhosDaCapa[ordem], alvo,
                    Time.unscaledDeltaTime * 8f) : alvo;
                brilhosDaCapa[ordem] = brilho;
                Rect faixa = new(area.x, area.y + 3, area.width, area.height - 6);
                if (contraste)
                {
                    Fill(faixa, destacar ? Color.white : Color.black);
                    if (hover) Fill(new Rect(faixa.x, faixa.y, 4, faixa.height), textoCor);
                }
                else
                {
                    Color fundo = destacar ? Color.Lerp(VerdeDaCapa, Espuma, brilho) :
                        Color.Lerp(new Color(.04f, .11f, .15f, MenuAndroid ? .94f : .63f), Hover, brilho);
                    fundo.a *= t;
                    Cartao(faixa, fundo, MenuAndroid ? 10 : 5);
                }
                if (destacar || hover)
                {
                    // Seta desenhada sem depender de um glifo na fonte do dispositivo.
                    float ponta = faixa.xMax - 16 + brilho * 3;
                    Color cor = textoCor;
                    cor.a *= t;
                    Fill(new Rect(ponta - 19, faixa.center.y - 1, 15, 2), cor);
                    for (int i = 0; i < 4; i++)
                        Fill(new Rect(ponta - i * 2, faixa.center.y - i * 2 - 1, 2, 2 + 4 * i), cor);
                }
            }
            GUI.color = new Color(antes.r, antes.g, antes.b, antes.a * t);
            GUI.contentColor = textoCor;
            acaoDaCapa ??= new GUIStyle(button) { padding = new RectOffset(16, 40, 0, 0) };
            acaoDuplaDaCapa ??= new GUIStyle(acaoDaCapa) { padding = new RectOffset(12, 32, 0, 0) };
            var estilo = discreta ? centeredButton : dupla ? acaoDuplaDaCapa : acaoDaCapa;
            int original = estilo.fontSize;
            Vector2 posicao = estilo.contentOffset;
            estilo.contentOffset = new Vector2((1f - t) * -6f, 0f);
            estilo.fontSize = discreta ? (MenuSimplificado ? 17 : 14) :
                dupla ? (MenuXbox ? 21 : 19) :
                principal ? (MenuXbox ? 28 : 24) : (MenuXbox ? 23 : MenuAndroid ? 21 : 19);
            MeasureContent.text = texto;
            float requerido = estilo.CalcSize(MeasureContent).x - estilo.padding.horizontal;
            float util = area.width - estilo.padding.horizontal - 9;
            if (requerido > util)
                estilo.fontSize = Mathf.Max(13, Mathf.FloorToInt(estilo.fontSize * util / requerido));
            // CalcSize inclui padding. Limite o texto ao espaço que sobra antes da seta.
            string visivel = requerido > util ? AjustarLinha(texto, estilo, area.width - 9f) : texto;
            bool clicou = CostaUi.Button(area, visivel, estilo, focusId: id, animarEscala: false);
            estilo.fontSize = original;
            estilo.contentOffset = posicao;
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
                bool disponivel = i == CostaSlots.Atual ? jobs.PodeAbrirSlot : banco.Disponivel;
                slotsDisponiveis[i] = disponivel;
                bool incerto = i == CostaSlots.Atual ? jobs.SlotRequerReleitura : banco.LeituraInsegura;
                resumosDosSlots[i] = disponivel ? CostaSlots.Resumir(conta, campanhaDosSlots)
                    : incerto ? L("Read interrupted · save kept", "Leitura interrompida · save preservado")
                    : L("Could not read this save", "Não foi possível ler esta partida");
                var retomada = conta != null && disponivel ? CostaSlots.Continuacao(conta) : default;
                var ponto = retomada.Ponto;
                retomadasDosSlots[i] = (retomada.Modo, retomada.Utc);
                // Reaproveita a prévia quando o checkpoint é o mesmo; relê só na troca.
                if (!ReferenceEquals(ponto, pontosDosSlots[i]) || previasDosSlots[i] == null)
                {
                    if (previasDosSlots[i] != null)
                        UnityEngine.Object.Destroy(previasDosSlots[i]);
                    previasDosSlots[i] = ponto != null ? CostaSlots.LerPrevia(i, ponto) : null;
                }
                pontosDosSlots[i] = ponto;
            }
            minutoDasEtiquetasDosSlots = -1;
            avisoDosSlots = "";
            origemDosSlots = page;
            OpenPage(ScreenPage.Saves);
        }

        private void AtualizarEtiquetasDasPartidas()
        {
            long agora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (minutoDasEtiquetasDosSlots == agora / 60 && idiomaDasEtiquetasDosSlots == Portuguese) return;
            minutoDasEtiquetasDosSlots = agora / 60;
            idiomaDasEtiquetasDosSlots = Portuguese;
            for (int i = 0; i < etiquetasDosSlots.Length; i++)
            {
                var (modo, gravado) = retomadasDosSlots[i];
                string nome = modo switch
                {
                    CostaSlots.Retomada.Campanha => L("Campaign", "Campanha"),
                    CostaSlots.Retomada.Livre => L("Free roam", "Modo livre"),
                    CostaSlots.Retomada.Frete => L("Last delivery", "Último frete"),
                    _ => "",
                };
                etiquetasDosSlots[i] = nome.Length != 0 && gravado > 0 && gravado <= agora
                    ? nome + " · " + CostaSlots.TempoDesdeGravacao(gravado, agora) : nome;
            }
        }

        private void DesenharSlots(float x, float top, float altura)
        {
            float width = Mathf.Min(MenuFrame.Current.Width - x - 24, 650);
            top = Mathf.Min(top, altura - 360);
            Text(new Rect(x, top, width, 62), L("Saved games", "Partidas salvas"), headline, Paper);
            bool selecaoIncerta = CostaSlots.SelecaoInsegura;
            bool recuperarSelecao = CostaSlots.SelecaoCorrompida;
            AtualizarEtiquetasDasPartidas();
            for (int i = 0; i < CostaSlots.Quantidade; i++)
            {
                float y = top + 69 + i * 76;
                bool atual = !recuperarSelecao && CostaSlots.Atual == i;
                Rect cartao = new(x, y, width, 67);
                Fill(cartao, Carbon);
                Fill(new Rect(x, y, 3, 67), atual ? Copper : Line);
                float textoX = x + 16;
                if (previasDosSlots[i] != null)
                {
                    GUI.DrawTexture(new Rect(x + 8, y + 5, 103, 57), previasDosSlots[i], ScaleMode.ScaleToFit);
                    textoX = x + 122;
                }
                bool reler = atual && selecaoIncerta;
                string titulo = reler ? L($"Slot {i + 1:00} · Provisional", $"Espaço {i + 1:00} · Provisório")
                    : atual ? L($"Slot {i + 1:00} · Active", $"Espaço {i + 1:00} · Ativo")
                    : L($"Slot {i + 1:00}", $"Espaço {i + 1:00}");
                float disponivel = width - (textoX - x) - 154;
                bool temEtiqueta = !reler && disponivel >= 155f && !string.IsNullOrEmpty(etiquetasDosSlots[i]);
                Text(new Rect(textoX, y + (temEtiqueta ? 3f : 6f), disponivel, temEtiqueta ? 25f : 28f), titulo, subhead, Paper);
                Text(new Rect(textoX, y + (temEtiqueta ? 28f : 33f), disponivel, temEtiqueta ? 19f : 27f),
                    AjustarLinha(resumosDosSlots[i], label, disponivel), label, Grey);
                if (temEtiqueta)
                {
                    detalheDosSlots ??= Style(MenuXbox ? 15 : 13, FontStyle.Normal);
                    Text(new Rect(textoX, y + 47, disponivel, 17),
                        AjustarLinha(etiquetasDosSlots[i], detalheDosSlots, disponivel), detalheDosSlots,
                        CostaTvSettings.ContrasteNaTv ? Color.white : VerdeDaCapa);
                }
                if (!slotsDisponiveis[i] && !atual)
                    continue;
                bool reabrir = atual && !slotsDisponiveis[i];
                bool habilitado = GUI.enabled;
                GUI.enabled &= podeTrocarSlot?.Invoke() == true && (!selecaoIncerta || atual || recuperarSelecao);
                bool escolhido = MenuButton(new Rect(x + width - 143, y + 12, 132, 43),
                    reler ? L("Recheck", "Reler") : reabrir ? L("Reopen", "Reabrir") : atual ? L("Return", "Voltar") : L("Select", "Selecionar"),
                    atual, true, foco: 2440 + i);
                if (!escolhido && GUI.enabled && MenuAndroid && CostaUi.TouchPointer)
                    escolhido = CostaUi.Pick(cartao);
                GUI.enabled = habilitado;
                if (escolhido)
                {
                    avisoDosSlots = "";
                    if (trocarSlot(i))
                        ShowDeploy();
                    else if (string.IsNullOrEmpty(avisoDosSlots))
                        avisoDosSlots = reler || reabrir ? L("Could not reopen. Restart the game.", "Não foi possível reabrir. Reinicie o jogo.")
                            : L("Could not switch saves. Try again.", "Não foi possível trocar de partida. Tente de novo.");
                }
            }
            if (MenuButton(new Rect(x, top + 303, 126, 40), L("Back", "Voltar"), false, foco: 2449))
                VoltarDasPartidasSalvas();
            string aviso = avisoDosSlots.Length > 0 ? avisoDosSlots : recuperarSelecao
                ? L("Selection lost. Choose a slot to continue.", "Seleção perdida. Escolha um espaço para continuar.")
                : selecaoIncerta ? L("Read interrupted. Recheck before switching.", "Leitura interrompida. Releia antes de trocar.") : "";
            Text(new Rect(x + 140, top + 303, width - 140, 40),
                AjustarLinha(aviso, label, width - 140), label, Coral);
        }

        private void LiberarPrevias()
        {
            if (horizonteDaCapa != null)
                UnityEngine.Object.Destroy(horizonteDaCapa);
            horizonteDaCapa = null;
            if (orlaDaCapa != null)
                UnityEngine.Object.Destroy(orlaDaCapa);
            orlaDaCapa = null;
            foreach (Texture2D previa in previasDosSlots)
                if (previa != null)
                    UnityEngine.Object.Destroy(previa);
        }
    }
}
