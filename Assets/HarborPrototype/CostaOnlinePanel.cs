using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed partial class CostaOnlinePanel
    {
        internal void AbrirAmigosOnline()
        {
            LimparSelecaoDeSala();
            tab = LobbyTab.Friends;
            friendsTab = FriendsTab.Friends;
            filtroDeAmigos = FiltroDeAmigos.EmPartida;
            friendsListPage = 0;
            proximaLeituraAmigos = 0;
            joiningListedRoom = null;
            inputError = "";
            CostaFriends.BeginInitialize();
        }

        internal void LimparErroAnterior() { inputError = ""; feedbackAberto = null; }
        private enum LobbyTab { Matches, Lan, Create, Manual, Friends }
        private enum FriendsTab { Friends, Requests, Invites }
        private enum FiltroDeAmigos { Todos, Online, EmPartida, Favoritos, ComVagas }

        internal delegate void ConnectHandler(string playerName, string address, int port, bool host,
            string relay, string roomName, bool publicRoom, string password, CostaChaosMode chaosMode,
            (string Relay, string Code)? rotaMps = null);

        private CostaSession session;
        private CostaVivoxVoice vivox;
        private readonly ConnectHandler connect;
        private readonly CostaRoomBrowser browser = new();
        private readonly List<CostaRoomBrowser.RoomEntry> discovered = new();
        private readonly List<CostaRoomBrowser.RoomEntry> salasVisiveis = new();
        private CostaRoomBrowser.RoomEntry salaEmPrevia, salaAtualMemorizada;
        private int versaoDaPrevia = -2;
        private string chaveDaPrevia;
        private CostaFriends.Person amigoEmPrevia, tentativaComAmigo;
        private bool buscaLan;
        private int filtroDeVagas,filtroDeVagasMemorizado;
        private int modoMemorizadoDasSalas;
        private int totalDaRede;
        private bool amigosVeemSala;
        internal bool CompartilharSalaAoHospedar => internet && (publicRoom || amigosVeemSala);

        private bool AbaComSalas => tab is LobbyTab.Matches or LobbyTab.Lan;

        private void LimparSelecaoDeSala()
        {
            if (pendingLockedRoom != null || passwordRetryInvite != null || amigoEmPrevia != null)
                joinPassword = "";
            pendingLockedRoom = null;
            passwordRetryInvite = null;
            salaEmPrevia = null;
            amigoEmPrevia = null;
            senhaDaPreviaBloqueada = null;
            feedbackAberto = null;
        }
        private void MostrarAba(LobbyTab destino)
        {
            if (tab == destino) return;
            tab = destino;
            inputError = "";
            LimparSelecaoDeSala();
            listPage = 0;
            if(AbaComSalas){quadroDaLista=-1;browser.Poll(ConfiguredRelay);}
            else if (destino == LobbyTab.Friends) CostaFriends.BeginInitialize();
        }

        private void AbrirCriacao()
        {
            if (AbaComSalas) internet = tab != LobbyTab.Lan;
            if (!internet && amigosVeemSala) DefinirVisibilidade(false, false);
            MostrarAba(LobbyTab.Create);
        }
        private void AbrirCodigo(bool redeLocal = false)
        {
            MostrarAba(LobbyTab.Manual);
            internet = !redeLocal;
            showServer = false;
        }

        private void DefinirVisibilidade(bool publica, bool amigos)
        {
            publicRoom = publica;
            amigosVeemSala = !publica && amigos;
        }
        private LobbyTab tab = LobbyTab.Matches;
        private FriendsTab friendsTab = FriendsTab.Friends;
        private bool socialOpen;
#if COSTA_VIVOX
        private bool mixerIndividual;
        private int paginaDaVoz;
        private string idDaModeracao, nomeDaModeracao;
        private bool dadosDeModeracaoCopiados, falhouCopiarModeracao;
        private readonly List<CostaVivoxVoice.PessoaNaVoz> pessoasNaVoz = new();
#endif
        private string friendId = "";
        private int friendsListPage;
        private readonly List<CostaFriends.Person> socialFriends = new();
        private readonly List<CostaFriends.Person> amigosOnline = new();
        private readonly List<CostaFriends.Person> amigosEmPartida = new();
        private readonly List<CostaFriends.Person> amigosFavoritos = new();
        private readonly List<CostaFriends.Person> amigosComVagas=new();
        private readonly CostaFavoritosAmigos favoritosAmigos = new();
        private string chaveFavoritos;
        private string donoFavoritos;
        private bool favoritoMudou, favoritoMarcado, favoritoSomenteSessao;
        private float avisoFavoritoAte;

        private void LerFavoritos(string dono)
        {
            if (donoFavoritos == dono) return;
            if (CostaFavoritosAmigos.TrocaDePerfil(donoFavoritos, dono))
            {
                bool conviteAnterior = pendingRoomInvite != null || passwordRetryInvite != null ||
                    tentativaComAmigo != null || amigoEmPrevia != null;
                socialFriends.Clear();
                amigosOnline.Clear(); amigosEmPartida.Clear(); amigosFavoritos.Clear(); amigosComVagas.Clear();
                previaAmigoValida=false;
                incomingFriendRequests.Clear(); outgoingFriendRequests.Clear(); receivedRoomInvites.Clear();
                friendsListPage = 0;
                amigoEmPrevia = tentativaComAmigo = null;
                senhaDaPreviaBloqueada = null;
                pendingRoomInvite = passwordRetryInvite = null;
                if (conviteAnterior)
                {
                    joiningListedRoom = pendingLockedRoom = null;
                    joinPassword = "";
                }
                if (TextEntryOpen && (editing == 9 || conviteAnterior && editing == 7))
                    CancelControllerText();
                friendId = "";
                inputError = "";
                favoritoMudou = false;
                feedbackAberto = feedbackCopiadoTexto = null;
            }
            donoFavoritos = dono;
            chaveFavoritos = CostaFavoritosAmigos.Chave(dono);
            favoritosAmigos.Carregar(chaveFavoritos == null ? "" : CostaPreferencias.GetString(chaveFavoritos));
            proximaLeituraAmigos = 0;
        }

        private void AlternarFavorito(CostaFriends.Person pessoa, string dono)
        {
            if (chaveFavoritos == null || dono != donoFavoritos || dono != CostaFriends.PlayerId ||
                !CostaFriends.Ready || !socialFriends.Contains(pessoa)) return;
            if (!favoritosAmigos.Alternar(pessoa.Id))
            {
                inputError = L("Favorites are full (32) or ID invalid.", "Favoritos cheios (32) ou ID inválido.");
                return;
            }
            CostaPreferencias.SetString(chaveFavoritos, favoritosAmigos.Serializar());
            inputError = "";
            favoritoMudou = true;
            favoritoMarcado = favoritosAmigos.Tem(pessoa.Id);
            favoritoSomenteSessao = CostaPreferencias.SomenteNestaSessao;
            avisoFavoritoAte = Time.unscaledTime + 2.5f;
            proximaLeituraAmigos = 0;
        }

        private FiltroDeAmigos filtroDeAmigos;
        private bool amigosEmPortugues;
        private float proximaLeituraAmigos;
        private readonly List<CostaFriends.Person> incomingFriendRequests = new();
        private readonly List<CostaFriends.Person> outgoingFriendRequests = new();
        private readonly List<CostaFriends.RoomInvite> receivedRoomInvites = new();
        private CostaFriends.RoomInvite pendingRoomInvite;
        private CostaFriends.RoomInvite passwordRetryInvite;
        private int discoveredVersion = -1;
        private bool temFiltroDeSalas, filtroDeSalasLan;
        private int versaoDasSalasVisiveis;
        private readonly (CostaRoomBrowser.RoomEntry Sala, bool Pt, System.Globalization.CultureInfo Cultura,
            string Titulo, string Host, string Lotacao)[] textosDasSalas = new
            (CostaRoomBrowser.RoomEntry, bool, System.Globalization.CultureInfo, string, string, string)[RoomsPerPage];
        private const string NameKey = "CostaMultiplayerName";
        private const string NameChosenKey = "CostaMultiplayerNameChosen";
        private string name;
        private bool hasChosenName;
        private string roomName = PlayerPrefs.GetString("CostaRoomName", "");
        private string roomPassword = "";
        private string joinPassword = "";
        private bool? senhaDaPreviaBloqueada;
        private CostaRoomBrowser.RoomEntry pendingLockedRoom;
        private CostaRoomBrowser.RoomEntry joiningListedRoom;
        private bool passwordRejectionHandled;
        private bool publicRoom;
        private CostaChaosMode chaosMode;
        private string ip = "127.0.0.1";
        private string port = "7777";
        private bool internet = true;
        private const string DefaultRelay = "https://costalivre2-mibel10-relay.onrender.com";
        private string relay = PlayerPrefs.GetString("CostaRelayAddress", DefaultRelay);
        private string ConfiguredRelay => string.IsNullOrWhiteSpace(relay) ? DefaultRelay : relay.Trim();
        private bool showServer;
        private string inputError = "";
        private string feedbackAberto;
        private string feedbackCopiadoTexto;
        private bool feedbackCopiado;
        private float feedbackCopiadoAte;
        private GUIStyle feedbackWrap;
        private readonly GUIContent medidaDoFeedback = new();
        private string textoMedidoFeedback;
        private float larguraMedidaFeedback;
        private string invite = "";
        private bool codigoCopiado, linkCopiado;

        private enum ColagemConvite { Aceita, Vazia, Longa, Indisponivel }

        private static ColagemConvite LerConviteDaArea(Func<string> ler, out string texto)
        {
            texto = "";
            try
            {
                string valor = (ler() ?? "").Trim();
                if (valor.Length == 0) return ColagemConvite.Vazia;
                if (valor.Length > 270) return ColagemConvite.Longa;
                texto = valor;
                return ColagemConvite.Aceita;
            }
            catch (Exception) { return ColagemConvite.Indisponivel; }
        }

        private static bool CopiarParaArea(string texto, Action<string> escrever, Func<string> ler)
        {
            if (string.IsNullOrEmpty(texto)) return false;
            try
            {
                escrever(texto);
                string recebido = ler();
                return string.Equals(recebido, texto, StringComparison.Ordinal) ||
                    (recebido != null && texto.IndexOf('\n') >= 0 &&
                     string.Equals(recebido.Replace("\r\n", "\n"), texto.Replace("\r\n", "\n"), StringComparison.Ordinal));
            }
            catch (Exception) { return false; }
        }

        internal static bool CopiarTextoLocal(string texto) =>
            CopiarParaArea(texto, valor => GUIUtility.systemCopyBuffer = valor, () => GUIUtility.systemCopyBuffer);

        private float copiedUntil;
        private float linkCopiedUntil;
        private string versaoDoLauncher = "";
        private const string PrefixoLinkDoLauncher = "costalivre2://join/";
        private bool entrarPeloLauncher;
        private int listPage;
        private const int RoomsPerPage = 3;
        private int modoDaBusca;
        private float buscarAte;
        private int versaoDaBusca;
        private static readonly int[] Powers = { 1, 3, 9, 27, 81 };
        private static readonly Color Text = new(0.96f, 0.95f, 0.90f);
        private static readonly Color Muted = new(0.70f, 0.78f, 0.80f);
        private static readonly Color Gold = new(0.98f, 0.70f, 0.36f);
        private static readonly Color Turquoise = new(0.18f, 0.82f, 0.80f);
        private static readonly Color Board = new(0.045f, 0.072f, 0.105f, 0.94f);
        private static readonly Color RowBg = new(0.08f, 0.13f, 0.17f, 0.92f);
        private GUIStyle labels;
        private GUIStyle title;
        private GUIStyle buttons;
        private bool lobbyStatusPolice;
        private int lobbyStatusPoliceCount = -1;
        private int lobbyStatusPoliceLimit = -1;
        private int lobbyStatusHumanCount = -1;
        private bool lobbyStatusPortuguese;
        private string lobbyStatusText;
        private string mpsListingFailureText = "";
        private TouchScreenKeyboard keyboard;
        private int editing;
        private string controllerText;
        private int controllerTextLimit;
        private bool controllerUpperCase;

        internal bool NativeKeyboardOpen => keyboard?.status == TouchScreenKeyboard.Status.Visible;
        internal bool TextEntryOpen => controllerText != null || keyboard != null;

        internal void CancelControllerText()
        {
            controllerText = null;
            var teclado = keyboard;
            keyboard = null;
            editing=0;
            if(teclado!=null)teclado.active=false;
        }

        internal int Outfit { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt("CostaOutfit", 0), 0, 242);
        internal CostaOnlinePanel(ConnectHandler connect)
        {
            this.connect = connect;
            string saved = PlayerPrefs.GetString(NameKey, "").Trim();
            hasChosenName = PlayerPrefs.GetInt(NameChosenKey, 0) != 0 && saved.Length > 0;
            name = hasChosenName ? saved : "";
        }

        internal System.Action AoVoltarMesmaSala { get; set; }

        internal bool TentarVoltarMesmaSala()
        {
            if (session?.VoltarMesmaSala() != true) return false;
            inputError = "";
            joiningListedRoom = pendingLockedRoom = null;
            pendingRoomInvite = passwordRetryInvite = null;
            AoVoltarMesmaSala?.Invoke();
            return true;
        }

        internal void AttachSession(CostaSession readySession) => session = readySession;

        private static bool CodigoDeLauncherValido(string valor) =>
            valor != null && valor.StartsWith(CostaMpsRooms.InvitePrefix, StringComparison.Ordinal)
            && valor.Length >= 9 && valor.Length <= 37
            && CaracteresDeConvite(valor, 5, codigo: true);

        private static bool CaracteresDeConvite(string valor, int inicio, bool codigo)
        {
            for (int i = inicio; i < valor.Length; i++)
            {
                char c = valor[i];
                if (c is >= 'A' and <= 'Z' or >= '0' and <= '9') continue;
                if (!codigo && (c is >= 'a' and <= 'z' || i > 0 && c is '-' or '_' or '.')) continue;
                return false;
            }
            return true;
        }

        private static bool VersaoDeLauncherValida(string valor) =>
            valor is { Length: >= 1 and <= 64 } && CaracteresDeConvite(valor, 0, codigo: false);

        private static bool PrazoDeLauncherValido(string texto, long agora, out long validade) =>
            long.TryParse(texto, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture,
                out validade) && validade > agora && validade - agora <= 3600;

        private static string LinkDoLauncher(string codigo, string versao, long validade) =>
            $"{PrefixoLinkDoLauncher}{codigo}?tag={versao}&until={validade.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

        private static bool LerLinkDoLauncher(string link, out string codigo, out bool expirou)
        {
            codigo = "";
            expirou = false;
            int inicio = link.IndexOf('?');
            if (inicio <= PrefixoLinkDoLauncher.Length || link.Length > 270) return false;
            codigo = link.Substring(PrefixoLinkDoLauncher.Length, inicio - PrefixoLinkDoLauncher.Length).ToUpperInvariant();
            if (!CodigoDeLauncherValido(codigo)) return false;
            string versao = null, prazo = null;
            foreach (string campo in link.Substring(inicio + 1).Split('&'))
            {
                if (campo.StartsWith("tag=", StringComparison.Ordinal) && versao == null)
                    versao = campo.Substring(4);
                else if (campo.StartsWith("until=", StringComparison.Ordinal) && prazo == null)
                    prazo = campo.Substring(6);
                else return false;
            }
            if (!VersaoDeLauncherValida(versao)) return false;
            long agora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (PrazoDeLauncherValido(prazo, agora, out long validade)) return true;
            expirou = validade > 0 && validade <= agora;
            return false;
        }

        internal bool LerConviteDoLauncher()
        {
            var args = Environment.GetCommandLineArgs();
            int versao = Array.IndexOf(args, "--cl2-release-tag");
            if (versao >= 0 && versao + 1 < args.Length && VersaoDeLauncherValida(args[versao + 1]))
                versaoDoLauncher = args[versao + 1];
            int acao = Array.IndexOf(args, "--cl2-join-room");
            if (acao < 0 || acao + 2 >= args.Length || versaoDoLauncher.Length == 0 || !CodigoDeLauncherValido(args[acao + 1])
                || !PrazoDeLauncherValido(args[acao + 2], DateTimeOffset.UtcNow.ToUnixTimeSeconds(), out long validade))
                return false;
            // A segunda tentativa (por exemplo, após pedir senha) conserva o prazo original.
            invite = LinkDoLauncher(args[acao + 1], versaoDoLauncher, validade);
            internet = true;
            tab = LobbyTab.Manual;
            entrarPeloLauncher = true;
            return true;
        }

        internal bool EncontroDoConvite { get; private set; }

        internal void TentarConviteDoLauncher()
        {
            if (!entrarPeloLauncher || !hasChosenName || session?.Connecting == true || session?.EmRetomada == true || session?.Online == true)
                return;
            entrarPeloLauncher = false;
            StartManualJoin();
        }
        internal void AttachVivox(CostaVivoxVoice voice) => vivox = voice;
        internal void Release()
        {
            CancelControllerText();
            vitrine?.Liberar();
            browser.Dispose();
        }

        private bool showSquad;
        private int squadPage;

        private bool mostrarConvitesDeEquipe;
        private int paginaConvitesDeEquipe;

        private void DesenharConvitesDeEquipe(float x, float y)
        {
            if (Button(new Rect(x + 8, y, 104, 29), L("Back", "Voltar"), true))
            {
                mostrarConvitesDeEquipe = false;
                return;
            }
            if (session.ConviteDeEsquadrao is { } convite)
            {
                Label(new Rect(x + 8, y + 40, 387, 26),
                    $"{convite.nome} · #{convite.grupo} · {convite.segundos}s", labels, Gold);
                if (Button(new Rect(x + 8, y + 75, 177, 30), L("Accept invite", "Aceitar convite"), true))
                    session.ResponderConviteEsquadrao(true);
                if (Button(new Rect(x + 190, y + 75, 170, 30), L("Decline", "Recusar"), true))
                    session.ResponderConviteEsquadrao(false);
            }
            else if (session.Local.squad == 0)
                Label(new Rect(x + 8, y + 41, 387, 26), L("No squad invite", "Nenhum convite de esquadrão"), labels, Muted);
            else
            {
                CostaSession.RosterEntry local = Array.Find(session.SquadRoster, membro => membro?.id == session.Local.id);
                bool lider = local != null && local.liderEsquadrao == session.Local.id;
                if (lider && Button(new Rect(x + 128, y, 257, 29), local.esquadraoPrivado
                    ? L("Private · make public", "Privado · abrir")
                    : L("Public · make private", "Público · fechar"), true))
                    session.PedirPrivacidadeEsquadrao(!local.esquadraoPrivado);
                if (lider)
                {
                    int linha = 0;
                    foreach (var membro in session.SquadRoster)
                    {
                        if (membro == null || membro.id == local.id || membro.squad != local.squad)
                            continue;
                        float yy = y + 251 + linha++ * 25;
                        Label(new Rect(x + 8, yy, 191, 23), membro.name, labels, Gold);
                        if (Button(new Rect(x + 202, yy, 91, 23), L("Promote", "Liderar"), true))
                            session.PedirLiderEsquadrao(membro.id);
                        if (Button(new Rect(x + 297, yy, 98, 23), L("Remove", "Expulsar"), true))
                            session.RemoverDoEsquadrao(membro.id);
                    }
                }
                const int porPagina = 5;
                int totalCandidatos = 0;
                foreach (var outro in session.SquadRoster)
                    if (outro != null && outro.id != session.Local.id && !outro.police && outro.squad == 0)
                        totalCandidatos++;
                int paginasDeConvites = Mathf.Max(1, (totalCandidatos + porPagina - 1) / porPagina);
                paginaConvitesDeEquipe = Mathf.Clamp(paginaConvitesDeEquipe, 0, paginasDeConvites - 1);
                int candidatos = 0;
                foreach (var outro in session.SquadRoster)
                {
                    if (outro == null || outro.id == session.Local.id || outro.police || outro.squad != 0)
                        continue;
                    int indice = candidatos++ - paginaConvitesDeEquipe * porPagina;
                    if (indice >= 0 && indice < porPagina &&
                        Button(new Rect(x + 8, y + 40 + indice * 34, 387, 30),
                            L($"Invite {outro.name}", $"Convidar {outro.name}"), true))
                        session.ConvidarParaEsquadrao(outro.id);
                }
                if (candidatos == 0)
                    Label(new Rect(x + 8, y + 41, 387, 26), L("No available players", "Nenhum jogador disponível"), labels, Muted);
                if (paginaConvitesDeEquipe > 0 && Button(new Rect(x + 8, y + 215, 112, 28), L("Previous", "Anterior"), true))
                    paginaConvitesDeEquipe--;
                if (candidatos > (paginaConvitesDeEquipe + 1) * porPagina &&
                    Button(new Rect(x + 284, y + 215, 112, 28), L("Next", "Próxima"), true))
                    paginaConvitesDeEquipe++;
            }
        }

        private void DrawSquads(float x, float y)
        {
            if (mostrarConvitesDeEquipe && session.ConvitesDeEsquadraoDisponiveis)
            {
                DesenharConvitesDeEquipe(x, y);
                return;
            }
            int current = session.Local.squad;
            Label(new Rect(x + 8, y, 196, 28),
                current > 0 ? L($"Squad #{current}", $"Esquadrão #{current}") : L("Open squads", "Esquadrões abertos"),
                labels, Gold);
            if (!session.Local.police && Button(new Rect(x + 208, y, 188, 29),
                    current > 0 ? L("Leave squad", "Sair do esquadrão") : L("Create squad", "Criar esquadrão"), true))
                session.RequestSquad(current > 0 ? 0 : session.Local.id);

            if (current > 0 && !session.Local.police && session.AtividadesDisponiveis)
            {
                if (session.GolpeAtual is { } golpe)
                    Label(new Rect(x + 8, y + 221, 395, 43),
                        $"{CostaSession.NomeGolpe(golpe.id)} · {golpe.feitos}/{golpe.total} · {golpe.segundos}s", labels, Gold);
                else
                {
                    int membros = 0;
                    foreach (var member in session.SquadRoster)
                        if (member?.squad == current)
                            membros++;
                    bool podeComecar = membros is >= 2 and <= 4;
                    if (Button(new Rect(x + 8, y + 221, 192, 40), CostaSession.NomeGolpe(0), podeComecar))
                        session.PedirGolpe(0);
                    if (Button(new Rect(x + 205, y + 221, 196, 40), CostaSession.NomeGolpe(1), podeComecar))
                        session.PedirGolpe(1);
                    Label(new Rect(x + 8, y + 264, 395, 24), L("Heists require 2–4 squad members", "Golpes exigem 2–4 pessoas no esquadrão"), labels, Gold);
                }
            }
            string conviteLabel = session.ConviteDeEsquadrao != null ? L("New invite!", "Novo convite!") : L("Invites", "Convites");
            if (session.ConvitesDeEsquadraoDisponiveis && !session.Local.police && Button(new Rect(x + 127, y + 185, 145, 28), conviteLabel, true))
            {
                mostrarConvitesDeEquipe = true;
                paginaConvitesDeEquipe = 0;
            }
            const int pageSize = 4;
            int totalSquads = 0;
            var countedSquads = new System.Collections.Generic.HashSet<int>();
            foreach (var entry in session.SquadRoster)
                if (entry != null && entry.squad > 0 && countedSquads.Add(entry.squad))
                    totalSquads++;
            int squadPages = Mathf.Max(1, (totalSquads + pageSize - 1) / pageSize);
            squadPage = Mathf.Clamp(squadPage, 0, squadPages - 1);
            int seen = 0;
            var shown = new System.Collections.Generic.HashSet<int>();
            foreach (var entry in session.SquadRoster)
            {
                if (entry == null || entry.squad <= 0 || !shown.Add(entry.squad))
                    continue;
                int row = seen++ - squadPage * pageSize;
                if (row < 0 || row >= pageSize)
                    continue;
                int count = 0;
                foreach (var member in session.SquadRoster)
                    if (member?.squad == entry.squad)
                        count++;
                Rect rect = new(x + 8, y + 40 + row * 34, 387, 30);
                string caption = $"#{entry.squad}  ·  {entry.name}  ·  {count}/4";
                if (entry.esquadraoPrivado) caption += L(" · Private", " · Privado");
                if (entry.squad == current || count >= 4 || session.Local.police || entry.esquadraoPrivado)
                    Label(rect, caption, labels, Gold);
                else if (Button(rect, L($"Join {caption}", $"Entrar {caption}"), true))
                    session.RequestSquad(entry.squad);
            }
            if (squadPage > 0 && Button(new Rect(x + 8, y + 185, 110, 28), L("Previous", "Anterior"), true))
                squadPage--;
            if (seen > (squadPage + 1) * pageSize &&
                Button(new Rect(x + 285, y + 185, 110, 28), L("Next", "Próxima"), true))
                squadPage++;
            if (current > 0 && !session.Local.police)
                for (int i = 0; i < 3; i++)
                {
                    var tipo = (CostaSession.SinalDeEquipe)i;
                    if (Button(new Rect(x + 8 + i * 131, y + 290, 127, 28),
                        CostaSession.NomeDoSinal(tipo), session.Local.playing))
                        session.EnviarSinalDeEquipe(tipo);
                }
        }

        internal void Draw(float x, float y, float height, Action play)
        {
            LerFavoritos(CostaFriends.PlayerId);
            ReadKeyboard();
            if (labels == null)
            {
                labels = Style(14, TextAnchor.MiddleLeft);
                title = Style(32, TextAnchor.MiddleLeft);
                buttons = Style(14, TextAnchor.MiddleCenter);
            }
            if (controllerText != null)
            {
                DrawControllerKeyboard(x, y);
                return;
            }
            float panelHeight = Mathf.Min(height - y - 16, 412);
            Fill(new Rect(x - 9, y, 424, panelHeight), Board);
            Fill(new Rect(x - 9, y, 424, 3), Turquoise);
            if (session?.Online == true)
                Label(new Rect(x + 8, y + 4, 139, 42), L("Room", "Sala"), title, Text);
            else
                Label(new Rect(x + 8, y + 4, 159, 42), L("Online", "Online"), title, Text);
            if (NativeKeyboardOpen)
                return;
            if (session?.Online == true || session?.Connecting == true || session?.EmRetomada == true)
                feedbackAberto = null;
            if (feedbackAberto != null)
            {
                feedbackWrap ??= new GUIStyle(labels) { wordWrap = true, alignment = TextAnchor.UpperLeft };
                Label(new Rect(x + 8, y + 50, 390, 26), L("Connection message", "Mensagem de conexão"), labels, Muted);
                float altura = Mathf.Max(1f, panelHeight - 126f);
                Label(new Rect(x + 8, y + 81, 390, altura), feedbackAberto, feedbackWrap, Gold);
                bool voltou = Button(new Rect(x + 8, y + panelHeight - 40, 177, 30), L("Back", "Voltar"), true);
                bool mostrarCopia = feedbackCopiadoTexto == feedbackAberto && Time.unscaledTime < feedbackCopiadoAte;
                string textoCopia = mostrarCopia ? (feedbackCopiado ? L("Copied", "Copiada") :
                    L("Copy failed · retry", "Falhou · tentar copiar")) : L("Copy message", "Copiar mensagem");
                if (Button(new Rect(x + 213, y + panelHeight - 40, 185, 30), textoCopia, true))
                {
                    feedbackCopiado = CopiarTextoLocal(feedbackAberto);
                    feedbackCopiadoTexto = feedbackAberto;
                    feedbackCopiadoAte = Time.unscaledTime + 2f;
                }
                if (voltou) { feedbackAberto = null; feedbackCopiadoTexto = null; }
                return;
            }
            float row = y + 50;
            bool online = session?.Online == true;
            bool connecting = session?.Connecting == true || session?.EmRetomada == true;
            if (online)
            {
                joiningListedRoom = null;
                pendingLockedRoom = null;
                passwordRetryInvite = null;
                salaEmPrevia = null;
                amigoEmPrevia = tentativaComAmigo = null;
                if (session?.Status == L("Room is playable, but MPS listing is unavailable.", "A sala está jogável, mas não foi possível publicá-la no MPS."))
                    mpsListingFailureText = session.Status;
                if (pendingRoomInvite != null)
                {
                    if (CostaMpsRooms.TryCode(session.RoomInvite, out string joinedCode)
                        && string.Equals(joinedCode, pendingRoomInvite.Code, StringComparison.OrdinalIgnoreCase))
                        CostaFriends.RemoveRoomInvite(pendingRoomInvite.SenderId, pendingRoomInvite.EventId);
                    pendingRoomInvite = null;
                }
            }
            else
            {
                socialOpen = false;
                mpsListingFailureText = "";
                if (session?.PasswordRejected == true)
                {
                    // Latch só é limpo na próxima tentativa: consome uma vez por rejeição.
                    if (!passwordRejectionHandled)
                    {
                        passwordRejectionHandled = true;
                        if (tentativaComAmigo != null)
                        {
                            amigoEmPrevia = tentativaComAmigo;
                            tentativaComAmigo = null;
                            joinPassword = "";
                            tab = LobbyTab.Friends;
                            inputError = session.Status;
                        }
                        else if (joiningListedRoom != null)
                        {
                            pendingLockedRoom = joiningListedRoom;
                            passwordRetryInvite = pendingRoomInvite;
                            pendingRoomInvite = null;
                            joinPassword = "";
                            tab = pendingLockedRoom.IsLan ? LobbyTab.Lan : LobbyTab.Matches;
                            joiningListedRoom = null;
                        }
                        else if (pendingLockedRoom == null
                            && (tab != LobbyTab.Manual || inputError != (session?.Status ?? "")))
                        {
                            tab = LobbyTab.Manual;
                            inputError = session?.Status ?? inputError;
                        }
                    }
                }
                else
                {
                    passwordRejectionHandled = false;
                    if (!connecting) tentativaComAmigo = null;
                    if (!connecting && joiningListedRoom != null
                        && !string.IsNullOrEmpty(session?.Status)
                        && session.Status != L("Connecting…", "Conectando…"))
                    {
                        var salaTentada = joiningListedRoom;
                        joiningListedRoom = null;
                        if (session?.SalaDeEntradaFechada == true)
                        {
                            browser.MarcarSalaEncerrada(salaTentada.Address, salaTentada.LegacyRelay ?? salaTentada.RelayEndpoint);
                            CostaFriends.MarcarSalaDeConviteFechada(pendingRoomInvite);
                            proximaLeituraAmigos = 0;
                        }
                        pendingRoomInvite = null;
                    }
                }
            }

            if (!online)
            {
                if (!hasChosenName && !connecting)
                {
                    DrawNameSetup(x, row, y + panelHeight - 40);
                    return;
                }

                if (TabButton(new Rect(x + 167, y + 10, 107, 30), L("Create room", "Criar sala"),
                    tab == LobbyTab.Create, !connecting))
                    AbrirCriacao();
                if (TabButton(new Rect(x + 278, y + 10, 120, 30), L("Join by code", "Entrar por código"),
                    tab == LobbyTab.Manual && internet, !connecting))
                    AbrirCodigo();

                int socialBadge = CostaFriends.IncomingRequestCount + CostaFriends.IncomingInviteCount;
                string friendsTabLabel = socialBadge > 0
                    ? $"{L("Friends", "Amigos")} ({socialBadge})"
                    : L("Friends", "Amigos");
                if (TabButton(new Rect(x + 8, row, 126, 30), friendsTabLabel, tab == LobbyTab.Friends, !connecting))
                    MostrarAba(LobbyTab.Friends);
                if (TabButton(new Rect(x + 140, row, 126, 30), L("Public rooms", "Salas públicas"),
                    tab == LobbyTab.Matches, !connecting))
                    MostrarAba(LobbyTab.Matches);
                if (TabButton(new Rect(x + 272, row, 126, 30), "LAN", tab == LobbyTab.Lan, !connecting))
                    MostrarAba(LobbyTab.Lan);

                float bodyY = row + 38;
                switch (tab)
                {
                    case LobbyTab.Matches:
                    case LobbyTab.Lan:
                        DrawMatchesBrowser(x, bodyY, connecting);
                        break;
                    case LobbyTab.Create:
                        DrawCreateRoom(x, bodyY, connecting);
                        break;
                    case LobbyTab.Manual:
                        DrawManualConnect(x, bodyY, connecting);
                        break;
                    case LobbyTab.Friends:
                        DrawFriendsPanel(x, bodyY, connecting, false);
                        break;
                }

                float footerY = y + panelHeight - 40;
                bool podeVoltar = !connecting && session?.PodeVoltarMesmaSala == true;
                if (podeVoltar && Button(new Rect(x + 220, footerY, 178, 30),
                        L("Return to the same room", "Voltar pra mesma sala"), true))
                    TentarVoltarMesmaSala();
                if (connecting && Button(new Rect(x + 278, footerY, 120, 30), L("Cancel", "Cancelar"), true))
                {
                    joiningListedRoom = null;
                    pendingRoomInvite = null;
                    session.Leave();
                }
                bool retomando = session?.Migrating == true || session?.ReconectandoPorSuspensao == true;
                string feedback = retomando ? session.Status : inputError.Length > 0 ? inputError :
                    buscarAte > 0f ? L("Looking for an open room…", "Buscando sala com vaga…") : session?.Status;
                if (string.IsNullOrEmpty(feedback))
                    feedback = session?.Migrating == true ? L("Migrating room…", "Migrando a sala…")
                        : connecting ? L("Connecting…", "Conectando…") :
                            L("Offline · join a match or create a room", "Offline · entre numa partida ou crie uma sala");
                Rect areaFeedback = new(x + 8, footerY, podeVoltar ? 206 : connecting ? 262 : 390, 30);
                if (!connecting && textoMedidoFeedback != feedback)
                {
                    textoMedidoFeedback = medidaDoFeedback.text = feedback;
                    larguraMedidaFeedback = labels.CalcSize(medidaDoFeedback).x;
                }
                if (!connecting && !string.IsNullOrEmpty(feedback) && larguraMedidaFeedback > areaFeedback.width)
                {
                    if (Button(areaFeedback, L("Read full message", "Ver mensagem completa"), true))
                    {
                        feedbackAberto = feedback;
                        feedbackCopiadoTexto = null;
                    }
                }
                else Label(areaFeedback, feedback, labels, Gold);
                return;
            }

            // Connected lobby UI
            int connectedBadge = CostaFriends.IncomingRequestCount + CostaFriends.IncomingInviteCount;
            string connectedFriendsLabel = connectedBadge > 0
                ? $"{L("Friends", "Amigos")} ({connectedBadge})"
                : L("Friends", "Amigos");
            if (Button(new Rect(x + 151, y + 10, 80, 30),
                verVitrine ? L("Room", "Sala") : L("Players", "Jogadores"), true))
            {
                verVitrine = !verVitrine;
                showSquad = socialOpen = false;
                paginaDaSala = 0;
            }
            if (Button(new Rect(x + 234, y + 10, 74, 30), connectedFriendsLabel, true))
            {
                showSquad = verVitrine = false;
                socialOpen = true;
                friendsTab = FriendsTab.Friends;
                friendsListPage = 0;
                CostaFriends.BeginInitialize();
            }
            if (Button(new Rect(x + 311, y + 10, 92, 30),
                    showSquad ? L("Room", "Sala") : L("Squads", "Esquadrões"), true))
            {
                showSquad = !showSquad;
                socialOpen = verVitrine = false;
                squadPage = 0;
                mostrarConvitesDeEquipe = false;
            }
            if (verVitrine)
            {
                DesenharVitrine(x, row, y + panelHeight - row);
                return;
            }
            if (showSquad)
            {
                DrawSquads(x, row);
                return;
            }
            if (socialOpen)
            {
                DrawFriendsPanel(x, row, false, true);
                return;
            }
#if COSTA_VIVOX
            if (mixerIndividual && vivox?.IsInChannel == true)
            {
                DesenharVozIndividual(x, row);
                return;
            }
            mixerIndividual = false;
#endif
            bool police = session.Local.police;
            bool pt = Portuguese;
            if (police != lobbyStatusPolice || session.PoliceCount != lobbyStatusPoliceCount
                || session.PoliceLimit != lobbyStatusPoliceLimit || session.HumanCount != lobbyStatusHumanCount
                || pt != lobbyStatusPortuguese || lobbyStatusText == null)
            {
                lobbyStatusPolice = police;
                lobbyStatusPoliceCount = session.PoliceCount;
                lobbyStatusPoliceLimit = session.PoliceLimit;
                lobbyStatusHumanCount = session.HumanCount;
                lobbyStatusPortuguese = pt;
                string role = police ? L("Police", "Policial") : L("Criminal", "Criminoso");
                lobbyStatusText = $"{role}   ·   {L("Police", "Policiais")} {session.PoliceCount}/{session.PoliceLimit}   ·   {session.HumanCount} {L("players", "jogadores")}";
            }
            Label(new Rect(x + 8, row - 2, 388, 30), lobbyStatusText, labels, Gold);
            bool canJoinPolice = police || (session.PoliceCount < session.PoliceLimit
                && session.Local.wantedLevel <= 0 && session.Bag.Count <= 0);
            if (Button(new Rect(x + 8, row + 32, 224, 31),
                police ? L("Become criminal", "Virar criminoso") : L("Join police", "Virar policial"),
                canJoinPolice))
                session.Request("police");
            if (!police && !canJoinPolice)
            {
                string blockReason = session.Local.wantedLevel > 0
                    ? L("Clear your wanted level first", "Limpe o nível de procurado antes")
                    : session.Bag.Count > 0
                        ? L("Sell or drop your loot first", "Esvazie o loot da mochila antes")
                        : L("Police slots are full", "Todas as vagas policiais estão ocupadas");
                Label(new Rect(x + 8, row + 98, 390, 22), blockReason, labels, Gold);
            }
            if (Button(new Rect(x + 242, row + 32, 156, 31), L("Leave", "Sair da sessão"), true))
            {
                session.Leave();
                return;
            }
            if (session.RoomCode.Length > 0)
            {
                bool podeCopiarLink = versaoDoLauncher.Length > 0 && CodigoDeLauncherValido(session.RoomInvite);
                Label(new Rect(x + 8, row + 70, podeCopiarLink ? 140 : 224, 25), L("ROOM ", "SALA ") + (CostaMpsRooms.TryCode(session.RoomInvite, out _) ? session.RoomInvite : session.RoomCode), labels, Gold);
                if (podeCopiarLink && Button(new Rect(x + 152, row + 69, 98, 28),
                    Time.unscaledTime < linkCopiedUntil ? (linkCopiado ? L("Copied", "Copiado") : L("Failed", "Falhou")) : L("Copy link", "Copiar link"), true))
                {
                    long expira = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 30 * 60;
                    linkCopiado = CopiarTextoLocal(LinkDoLauncher(session.RoomInvite, versaoDoLauncher, expira));
                    linkCopiedUntil = Time.unscaledTime + 2f;
                }
                if (Button(new Rect(x + (podeCopiarLink ? 256 : 242), row + 69, podeCopiarLink ? 142 : 156, 28),
                    Time.unscaledTime < copiedUntil ? (codigoCopiado ? L("Copied", "Copiado") : L("Failed", "Falhou")) : L("Copy code", "Copiar código"), true))
                {
                    codigoCopiado = CopiarTextoLocal(session.RoomInvite);
                    copiedUntil = Time.unscaledTime + 2f;
                }
            }
            else if (session.Chaos == null)
                Label(new Rect(x + 8, row + 70, 388, 25), L("WARDROBE", "VESTUÁRIO"), labels, Muted);

            float sectionY = (!police && !canJoinPolice) ? row + 118 : row + 99;
            string sessionStatusText = "";
            if (!string.IsNullOrEmpty(mpsListingFailureText))
                sessionStatusText = mpsListingFailureText;
            else if (!string.IsNullOrEmpty(session.Status)
                && session.Status != L("Hosting", "Hospedando")
                && session.Status != L("Connected", "Conectado"))
                sessionStatusText = session.Status;
            if (sessionStatusText.Length > 0)
            {
                Label(new Rect(x + 8, sectionY, 386, 19), sessionStatusText, labels, Gold);
                sectionY += 20;
            }
            Label(new Rect(x + 8, sectionY, 386, 19), StatusDaRede(), labels, Gold);
            sectionY += 20;
            if (vivox != null && session.Chaos == null)
            {
#if COSTA_VIVOX
                string vStatus = vivox.IsInChannel
                    ? $"{vivox.Status} ({vivox.ParticipantCount})"
                    : vivox.Status;
                if (Button(new Rect(x + 8, sectionY, 150, 22), vStatus, vivox.IsInChannel))
                {
                    mixerIndividual = true;
                    paginaDaVoz = 0;
                    idDaModeracao = null;
                }
                if (Button(new Rect(x + 164, sectionY - 1, 46, 23), vivox.ProximityMode ? "3D" : L("Group", "Grupo"), true))
                    vivox.SetProximityMode(!vivox.ProximityMode);
                if (Button(new Rect(x + 214, sectionY - 1, 66, 23), vivox.PushToTalk ? "PTT" : L("Open", "Aberto"), true))
                    vivox.SetPushToTalk(!vivox.PushToTalk);
                if (Button(new Rect(x + 284, sectionY - 1, 55, 23), vivox.InputMuted ? L("Mic Off", "Mic ✕") : L("Mic", "Mic ✓"), true))
                    vivox.ToggleMicMute();
                if (Button(new Rect(x + 343, sectionY - 1, 55, 23), vivox.OutputMuted ? L("Out Off", "Som ✕") : L("Out", "Som ✓"), true))
                    vivox.ToggleOutputMute();
#else
                Label(new Rect(x + 8, sectionY, 386, 22), L("Voice unavailable in this build", "Voz sem suporte nesta versão"),
                    labels, Muted);
#endif
                sectionY += 26;
            }
            if (session.Chaos != null)
                DrawChaosVoting(x, sectionY, session.Chaos);
            else for (int i = 0; i < Powers.Length; i++)
            {
                int index = Outfit / Powers[i] % 3;
                float yy = sectionY + i * 24;
                Label(new Rect(x + 8, yy, 260, 22), OutfitLabel(i, index), labels, Text);
                if (Button(new Rect(x + 280, yy, 54, 22), "‹", !police))
                    Change(i, index, -1);
                if (Button(new Rect(x + 344, yy, 54, 22), "›", !police))
                    Change(i, index, 1);
            }
            bool aguardandoConvidado = session.Hosting && session.HumanCount <= 1 && session.Chaos == null;
            if (Button(new Rect(x + 8, row + 286, 184, 36),
                    aguardandoConvidado ? L("Play while waiting", "Jogar enquanto espera") : L("Play", "Jogar"), true))
                play();
            Label(new Rect(x + 200, row + 284, 198, 38), aguardandoConvidado
                ? L("Guests can join while you play.", "A dupla pode entrar enquanto você joga.")
                : session.CurrentNotice, labels, Gold);
        }

#if COSTA_VIVOX
        private void DesenharVozIndividual(float x, float y)
        {
            if (Button(new Rect(x + 8, y, 92, 28), L("Back", "Voltar"), true))
            {
                if (idDaModeracao != null)
                    idDaModeracao = null;
                else
                    mixerIndividual = false;
                return;
            }
            if (idDaModeracao != null)
            {
                DesenharModeracaoDaVoz(x, y);
                return;
            }
            Label(new Rect(x + 113, y, 285, 28), L("Individual voice", "Voz por jogador"), labels, Gold);
            if (vivox.PushToTalk && (CostaUi.DicasDeControle || CostaUi.MenuPad != null))
            {
                string acao = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ? "Menu" : "Start";
                string estado = vivox.PttNoControle ? L("On", "Ligado") : L("Off", "Desligado");
                if (Button(new Rect(x + 8, y + 263, 389, 32),
                    L($"Hold {acao} for voice chat · {estado}", $"Segurar {acao} para falar · {estado}"), true))
                    vivox.AlternarPttNoControle();
            }
            vivox.CopiarParticipantesDaVoz(pessoasNaVoz);
            const int porPagina = 4;
            int paginas = Mathf.Max(1, (pessoasNaVoz.Count + porPagina - 1) / porPagina);
            paginaDaVoz = Mathf.Clamp(paginaDaVoz, 0, paginas - 1);
            if (pessoasNaVoz.Count == 0)
                Label(new Rect(x + 8, y + 40, 385, 24), L("No other voices this channel", "Sem outras vozes no canal"), labels, Muted);
            for (int i = 0; i < porPagina && paginaDaVoz * porPagina + i < pessoasNaVoz.Count; i++)
            {
                var pessoa = pessoasNaVoz[paginaDaVoz * porPagina + i];
                float linha = y + 38 + i * 45;
                string nome = string.IsNullOrWhiteSpace(pessoa.Nome) ? L("Player", "Jogador") : pessoa.Nome;
                if (Button(new Rect(x + 8, linha, 165, 22), nome, true))
                {
                    idDaModeracao = pessoa.Id;
                    nomeDaModeracao = nome;
                    dadosDeModeracaoCopiados = falhouCopiarModeracao = false;
                }
                Label(new Rect(x + 8, linha + 20, 170, 18), pessoa.Mudo ? L("Muted", "Silenciado") :
                    pessoa.Falando ? L("Speaking", "Falando") : L("Quiet", "Em silêncio"), labels, Muted);
                if (Button(new Rect(x + 181, linha + 6, 86, 25),
                    pessoa.Mudo ? L("Unmute", "Reativar") : L("Mute", "Silenciar"), true))
                    vivox.ToggleParticipantLocalMute(pessoa.Id);
                if (Button(new Rect(x + 271, linha + 6, 32, 25), "−", pessoa.Volume > -50))
                    vivox.AjustarVolumeDaVoz(pessoa.Id, pessoa.Volume - 5);
                Label(new Rect(x + 310, linha + 6, 50, 25), $"{pessoa.Volume:+0;-0;0}", labels, Muted);
                if (Button(new Rect(x + 365, linha + 6, 32, 25), "+", pessoa.Volume < 20))
                    vivox.AjustarVolumeDaVoz(pessoa.Id, pessoa.Volume + 5);
            }
            if (paginas > 1)
            {
                if (Button(new Rect(x + 8, y + 224, 105, 28), L("Previous", "Anterior"), paginaDaVoz > 0))
                    paginaDaVoz--;
                Label(new Rect(x + 172, y + 224, 78, 28), $"{paginaDaVoz + 1}/{paginas}", labels, Muted);
                if (Button(new Rect(x + 292, y + 224, 105, 28), L("Next", "Próxima"), paginaDaVoz + 1 < paginas))
                    paginaDaVoz++;
            }
        }

        private void DesenharModeracaoDaVoz(float x, float y)
        {
            string id = idDaModeracao;
            bool bloqueado = vivox.BloqueadoNaVoz(id);
            Label(new Rect(x + 113, y, 285, 28), L("Voice moderation", "Moderação de voz"), labels, Gold);
            Label(new Rect(x + 8, y + 38, 390, 24), nomeDaModeracao, labels, Text);
            if (Button(new Rect(x + 8, y + 69, 184, 30), L("Toggle local mute", "Alternar silêncio"), !bloqueado))
                vivox.ToggleParticipantLocalMute(id);
            if (Button(new Rect(x + 201, y + 69, 196, 30), bloqueado
                    ? L("Unblock in Vivox", "Desbloquear no Vivox")
                    : L("Block in Vivox", "Bloquear no Vivox"), !vivox.BloqueioEmCurso))
                _ = vivox.AlterarBloqueioDaVoz(id, !bloqueado);
            Label(new Rect(x + 8, y + 104, 389, 24), vivox.FeedbackDoBloqueio, labels, Muted);
            Label(new Rect(x + 8, y + 138, 390, 24), L("Reports are not sent from this build.", "Esta versão não envia denúncias."), labels, Text);
            if (Button(new Rect(x + 8, y + 169, 224, 29), dadosDeModeracaoCopiados
                    ? L("Details copied", "Dados copiados")
                    : falhouCopiarModeracao ? L("Copy failed · retry", "Falha ao copiar · tentar de novo")
                    : L("Copy details for a report", "Copiar dados para denunciar"), true))
            {
                dadosDeModeracaoCopiados = CopiarTextoLocal($"Costa Livre 2\nVivox ID: {id}\nUTC: {DateTime.UtcNow:O}");
                falhouCopiarModeracao = !dadosDeModeracaoCopiados;
            }
        }
#endif

        private void DrawFriendsPanel(float x, float y, bool connecting, bool connected)
        {
            if (!connected && amigoEmPrevia != null)
            {
                DesenharPreviaDeAmigo(x, y + 8, connecting);
                return;
            }
            if (connected && Button(new Rect(x + 8, y, 92, 28), L("Back", "Voltar"), true))
            {
                socialOpen = false;
                return;
            }

            CostaFriends.BeginInitialize();
            float top = connected ? y + 34 : y;
            bool accountLinkUnavailable = CostaLauncherSocial.AvailableOnDevice && CostaFriends.Ready
                && !CostaLauncherSocial.Linked && !CostaLauncherSocial.AccountLinkConfigured;
            if (CostaLauncherSocial.AvailableOnDevice && CostaFriends.Ready && !CostaLauncherSocial.Linked && !accountLinkUnavailable)
            {
                if (Button(new Rect(x + 8, top - 2, 141, 26), L("Link account", "Vincular conta"),
                    !connecting && !CostaLauncherSocial.LinkPending))
                    CostaLauncherSocial.LinkUnityAccount();
            }
            else
                Label(new Rect(x + 8, top, 140, 22), L("FRIENDS & INVITES", "AMIGOS E CONVITES"), labels, Turquoise);
            string filtro = filtroDeAmigos switch
            {
                FiltroDeAmigos.EmPartida => L("In match", "Em partida"),
                FiltroDeAmigos.Online => L("Online only", "Só online"),
                FiltroDeAmigos.Favoritos => L("Favorites", "Favoritos"),
                FiltroDeAmigos.ComVagas => L("Open slots","Com vagas"),
                _ => L("All friends", "Todos os amigos")
            };
            if (friendsTab == FriendsTab.Friends && CostaFriends.Ready &&
                TabButton(new Rect(x + 153, top - 2, 115, 26), filtro, filtroDeAmigos != FiltroDeAmigos.Todos, true))
            {
                filtroDeAmigos = filtroDeAmigos switch
                {
                    FiltroDeAmigos.Todos => FiltroDeAmigos.Online,
                    FiltroDeAmigos.Online => FiltroDeAmigos.EmPartida,
                    FiltroDeAmigos.EmPartida => FiltroDeAmigos.ComVagas,
                    FiltroDeAmigos.ComVagas => FiltroDeAmigos.Favoritos,
                    _ => FiltroDeAmigos.Todos
                };
                friendsListPage = 0;
            }
            if (Button(new Rect(x + 278, top - 2, 120, 26), L("Refresh", "Atualizar"), !connecting && CostaFriends.Ready && !CostaFriends.Busy))
                CostaFriends.Refresh();

            string ownId = CostaFriends.PlayerId;
            LerFavoritos(ownId);
            string ownName = CostaFriends.PlayerName;
            if (!string.IsNullOrEmpty(ownName))
            {
                Label(new Rect(x + 8, top + 25, 196, 22), L("You: ", "Você: ") + ownName, labels, Text);
                if (Button(new Rect(x + 208, top + 24, 102, 25), L("Copy Name", "Copiar Nome"), true))
                {
                    inputError = CopiarTextoLocal(ownName) ? L("Name copied.", "Nome copiado.") :
                        L("Clipboard unavailable.", "Área de transferência indisponível.");
                }
                if (ownId.Length > 0 && Button(new Rect(x + 314, top + 24, 84, 25), L("Copy ID", "Copiar ID"), true))
                {
                    inputError = CopiarTextoLocal(ownId) ? L("ID copied.", "ID copiado.") :
                        L("Clipboard unavailable.", "Área de transferência indisponível.");
                }
            }
            else
            {
                Label(new Rect(x + 8, top + 25, 275, 22),
                    ownId.Length == 0 ? L("Player ID unavailable", "ID indisponível") : L("Your ID: ", "Seu ID: ") + ShortPlayerId(ownId),
                    labels, Muted);
                if (ownId.Length > 0 && Button(new Rect(x + 286, top + 24, 112, 25), L("Copy ID", "Copiar ID"), true))
                {
                    inputError = CopiarTextoLocal(ownId) ? L("ID copied.", "ID copiado.") :
                        L("Clipboard unavailable.", "Área de transferência indisponível.");
                }
            }

            friendId = Input(new Rect(x + 8, top + 54, 284, 30), friendId, 64, 9, TouchScreenKeyboardType.Default);
            if (Button(new Rect(x + 300, top + 54, 98, 30), L("Add", "Adicionar"), !connecting && CostaFriends.Ready && !CostaFriends.Busy))
            {
                string cleanId = (friendId ?? "").Trim();
                bool looksLikeName = cleanId.Contains("#") && cleanId.Length >= 3;
                if ((!looksLikeName && cleanId.Length < 8) || cleanId == ownId || string.Equals(cleanId, ownName, StringComparison.OrdinalIgnoreCase))
                    inputError = L("Enter Name#1234 or another player's ID.", "Informe Nome#1234 ou o ID de outro jogador.");
                else
                {
                    inputError = "";
                    CostaFriends.AddFriend(cleanId);
                    friendId = "";
                }
            }

            string mensagemFavorito = favoritoMudou && CostaFavoritosAmigos.MostrarMensagem(Time.unscaledTime, avisoFavoritoAte)
                ? CostaFavoritosAmigos.Mensagem(favoritoMarcado, favoritoSomenteSessao || CostaPreferencias.SomenteNestaSessao, Portuguese) : "";
            Label(new Rect(x + 8, top + 86, 390, 20),
                inputError.Length > 0 ? inputError : CostaFriends.RoomInviteStatus.Length > 0
                    ? CostaFriends.RoomInviteStatus : CostaLauncherSocial.LinkStatus.Length > 0
                    ? CostaLauncherSocial.LinkStatus : accountLinkUnavailable
                        ? L("Unity account linking is not configured in this build.", "Vínculo da conta Unity não configurado nesta versão.")
                        : !string.IsNullOrEmpty(CostaFriends.Status) ? CostaFriends.Status : mensagemFavorito,
                labels, inputError.Length > 0 ? Gold : Muted);

            float tabsY = top + 108;
            int reqCount = CostaFriends.IncomingRequestCount;
            int invCount = CostaFriends.IncomingInviteCount;
            string reqLabel = reqCount > 0 ? $"{L("Requests", "Pedidos")} ({reqCount})" : L("Requests", "Pedidos");
            string invLabel = invCount > 0 ? $"{L("Invites", "Convites")} ({invCount})" : L("Invites", "Convites");
            if (TabButton(new Rect(x + 8, tabsY, 126, 26), L("Friends", "Amigos"), friendsTab == FriendsTab.Friends, true))
            {
                friendsTab = FriendsTab.Friends;
                friendsListPage = 0;
            }
            if (TabButton(new Rect(x + 140, tabsY, 126, 26), reqLabel, friendsTab == FriendsTab.Requests, true))
            {
                friendsTab = FriendsTab.Requests;
                friendsListPage = 0;
            }
            if (TabButton(new Rect(x + 272, tabsY, 126, 26), invLabel, friendsTab == FriendsTab.Invites, true))
            {
                friendsTab = FriendsTab.Invites;
                friendsListPage = 0;
            }

            float listY = tabsY + 31;
            const int rowsPerPage = 3;

            if (!CostaFriends.Ready)
            {
                Label(new Rect(x + 8, listY + 10, 390, 34),
                    CostaFriends.Loading ? L("Connecting to Friends…", "Conectando ao Friends…")
                        : L("Friends unavailable in this session.", "Friends indisponível nesta sessão."),
                    labels, Gold);
                proximaLeituraAmigos = 0;
                if (!CostaFriends.Loading && Button(new Rect(x + 8, listY + 48, 180, 28), L("Retry", "Tentar novamente"), !connecting))
                    CostaFriends.RetryInitialize();
                return;
            }

            if (Time.unscaledTime >= proximaLeituraAmigos || amigosEmPortugues != Portuguese)
            {
                proximaLeituraAmigos = Time.unscaledTime + .6f;
                amigosEmPortugues = Portuguese;
                CostaFriends.CopyFriends(socialFriends, incomingFriendRequests, outgoingFriendRequests);
                CostaFriends.CopyRoomInvites(receivedRoomInvites, includeClosed: true);
                amigosOnline.Clear();
                amigosEmPartida.Clear();
                amigosFavoritos.Clear();amigosComVagas.Clear();
                long agoraDasVagas=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                foreach (var amigo in socialFriends)
                {
                    if (amigo.Online) amigosOnline.Add(amigo);
                    if (amigo.EmPartida) amigosEmPartida.Add(amigo);
                    if (favoritosAmigos.Tem(amigo.Id)) amigosFavoritos.Add(amigo);
                    if(amigo.FriendsRoom.TemVagas(agoraDasVagas))amigosComVagas.Add(amigo);
                }
            }
            if (friendsTab == FriendsTab.Friends)
            {
                var lista = filtroDeAmigos switch
                {
                    FiltroDeAmigos.EmPartida => amigosEmPartida,
                    FiltroDeAmigos.Online => amigosOnline,
                    FiltroDeAmigos.Favoritos => amigosFavoritos,
                    FiltroDeAmigos.ComVagas => amigosComVagas,
                    _ => socialFriends
                };
                int pages = Mathf.Max(1, (lista.Count + rowsPerPage - 1) / rowsPerPage);
                friendsListPage = Mathf.Clamp(friendsListPage, 0, pages - 1);
                int start = friendsListPage * rowsPerPage;
                int end = Mathf.Min(lista.Count, start + rowsPerPage);
                bool canInvite = connected && LauncherRoom(out _, out _);
                long agoraUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                for (int i = start; i < end; i++)
                {
                    CostaFriends.Person person = lista[i];
                    float yy = listY + (i - start) * 37;
                    Fill(new Rect(x + 8, yy, 390, 34), RowBg);
                    string enviado = CostaFriends.OutgoingId(person.Id, agoraUtc);
                    bool podeRetirar = enviado.Length > 0;
                    var salaVisivel = person.FriendsRoom;
                    bool exibirSala = !connected && !string.IsNullOrEmpty(salaVisivel.Code) && salaVisivel.ExpiresUtcMs > agoraUtc;
                    float largura = canInvite || podeRetirar || exibirSala ? 173 : 260;
                    bool favorito = favoritosAmigos.Tem(person.Id);
                    if (Button(new Rect(x + 13, yy + 3, 30, 28), favorito ? "★" : "☆",
                        chaveFavoritos != null && !connecting, HashCode.Combine(person.Id, "favorite")))
                    {
                        AlternarFavorito(person, ownId);
                        return;
                    }
                    Label(new Rect(x + 48, yy, largura, 17), person.Name, labels, Text);
                    string descricao = podeRetirar ? L("Invite pending","Convite pendente") : exibirSala
                        ? !salaVisivel.Compatible ? L("Version differs","Versão diferente")
                        : salaVisivel.Full ? L($"Room full · {salaVisivel.Players}/{salaVisivel.MaxPlayers}",$"Sala cheia · {salaVisivel.Players}/{salaVisivel.MaxPlayers}")
                        : salaVisivel.Locked ? L($"Password · {salaVisivel.Players}/{salaVisivel.MaxPlayers}",$"Senha · {salaVisivel.Players}/{salaVisivel.MaxPlayers}")
                        : $"{salaVisivel.Title} · {salaVisivel.Players}/{salaVisivel.MaxPlayers}"
                        : person.Availability;
                    Label(new Rect(x + 48, yy + 16, largura, 17), descricao, labels,
                        podeRetirar || person.Online ? Turquoise : Muted);
                    if (exibirSala && !podeRetirar && Button(new Rect(x + 226, yy + 3, 82, 28), L("Open", "Abrir"),
                        !connecting, HashCode.Combine(person.Id, "friend-room")))
                    {
                        amigoEmPrevia = person;
                        senhaDaPreviaBloqueada = null;
                        joinPassword = "";
                        inputError = "";
                        return;
                    }
                    if (podeRetirar && Button(new Rect(x + 226, yy + 3, 82, 28), L("Withdraw", "Retirar"),
                        !CostaFriends.Busy && !connecting, HashCode.Combine(person.Id, enviado, "withdraw")))
                    {
                        inputError = "";
                        CostaFriends.CancelRoomInvite(person.Id, enviado);
                    }
                    else if (!podeRetirar && canInvite &&
                        Button(new Rect(x + 226, yy + 3, 82, 28), L("Invite", "Convidar"),
                            !CostaFriends.Busy && CostaFriends.CanSendRoomInvite(person.Id, agoraUtc),
                            HashCode.Combine(person.Id, "invite")) &&
                        LauncherRoom(out string codigoAtual, out string tituloAtual))
                    {
                        inputError = "";
                        CostaFriends.SendRoomInvite(person.Id, codigoAtual, tituloAtual);
                    }
                    if (Button(new Rect(x + 314, yy + 3, 78, 28), L("Remove", "Remover"),
                        !CostaFriends.Busy, HashCode.Combine(person.Id, "remove")))
                        CostaFriends.RemoveFriend(person.Id);
                }
                if (lista.Count == 0)
                    Label(new Rect(x + 8, listY + 10, 390, 27),
                        filtroDeAmigos switch
                        {
                            FiltroDeAmigos.EmPartida => L("No friends in a match", "Nenhum amigo em partida"),
                            FiltroDeAmigos.Online => L("No friends online", "Nenhum amigo online"),
                            FiltroDeAmigos.Favoritos => L("No favorites. Star a friend first.", "Sem favoritos. Marque a estrela de um amigo."),
                            FiltroDeAmigos.ComVagas => L("No compatible friend room with slots.","Nenhuma sala compatível de amigo com vaga."),
                            _ => L("No friends yet. Add a player using their ID.", "Ainda sem amigos. Adicione alguém pelo ID.")
                        },
                        labels, Muted);
                DrawFriendsPageNav(x, listY + rowsPerPage * 37, lista.Count, rowsPerPage);
                if (connected && !canInvite)
                    Label(new Rect(x + 8, listY + rowsPerPage * 37 + 25, 390, 20),
                        session?.HumanCount >= CostaSession.MaxPlayers
                            ? L("This room is full.", "Essa sala está cheia.")
                            : L("Room invites require an available MPS room.", "Convites precisam de uma sala MPS disponível."),
                        labels, Muted);
            }
            else if (friendsTab == FriendsTab.Requests)
            {
                int pages = Mathf.Max(1, (incomingFriendRequests.Count + outgoingFriendRequests.Count + rowsPerPage - 1) / rowsPerPage);
                friendsListPage = Mathf.Clamp(friendsListPage, 0, pages - 1);
                int start = friendsListPage * rowsPerPage;
                int combinedCount = incomingFriendRequests.Count + outgoingFriendRequests.Count;
                int end = Mathf.Min(combinedCount, start + rowsPerPage);
                for (int i = start; i < end; i++)
                {
                    float yy = listY + (i - start) * 37;
                    if (i < incomingFriendRequests.Count)
                    {
                        CostaFriends.Person person = incomingFriendRequests[i];
                        Fill(new Rect(x + 8, yy, 390, 34), RowBg);
                        Label(new Rect(x + 16, yy + 2, 150, 29), person.Name, labels, Text);
                        if (Button(new Rect(x + 174, yy + 3, 98, 28), L("Accept", "Aceitar"), !CostaFriends.Busy,
                            HashCode.Combine(person.Id, "accept-request")))
                            CostaFriends.AcceptFriend(person.Id);
                        if (Button(new Rect(x + 278, yy + 3, 108, 28), L("Decline", "Recusar"), !CostaFriends.Busy,
                            HashCode.Combine(person.Id, "decline-request")))
                            CostaFriends.DeclineFriend(person.Id);
                    }
                    else
                    {
                        CostaFriends.Person person = outgoingFriendRequests[i - incomingFriendRequests.Count];
                        Fill(new Rect(x + 8, yy, 390, 34), RowBg);
                        Label(new Rect(x + 16, yy + 2, 270, 29), L("Sent to ", "Enviado para ") + person.Name, labels, Muted);
                        if (Button(new Rect(x + 292, yy + 3, 94, 28), L("Cancel", "Cancelar"), !CostaFriends.Busy))
                            CostaFriends.CancelFriendRequest(person.Id);
                    }
                }
                if (combinedCount == 0)
                    Label(new Rect(x + 8, listY + 10, 390, 27),
                        L("No pending friend requests.", "Nenhum pedido de amizade pendente."),
                        labels, Muted);
                DrawFriendsPageNav(x, listY + rowsPerPage * 37, combinedCount, rowsPerPage);
            }
            else
            {
                int pages = Mathf.Max(1, (receivedRoomInvites.Count + rowsPerPage - 1) / rowsPerPage);
                friendsListPage = Mathf.Clamp(friendsListPage, 0, pages - 1);
                int start = friendsListPage * rowsPerPage;
                int end = Mathf.Min(receivedRoomInvites.Count, start + rowsPerPage);
                for (int i = start; i < end; i++)
                {
                    CostaFriends.RoomInvite roomInvite = receivedRoomInvites[i];
                    float yy = listY + (i - start) * 37;
                    Fill(new Rect(x + 8, yy, 390, 34), RowBg);
                    long agora = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    bool ativo = roomInvite.ActiveAt(agora);
                    Label(new Rect(x + 16, yy, 169, 17), roomInvite.SenderName, labels, Text);
                    Label(new Rect(x + 16, yy + 16, 169, 17),
                        ativo ? roomInvite.RoomName : roomInvite.StatusAt(agora), labels, ativo ? Muted : Gold);
                    bool canJoin = ativo && !connected && !connecting && CanJoinFromLauncher;
                    if (Button(new Rect(x + 188, yy + 3, 62, 28), L("Join", "Entrar"), canJoin,
                        HashCode.Combine(roomInvite.SenderId, roomInvite.EventId, "join")))
                    {
                        JoinFriendRoom(roomInvite);
                        return;
                    }
                    if (Button(new Rect(x + 254, yy + 3, 62, 28), L("Copy", "Copiar"), ativo,
                        HashCode.Combine(roomInvite.SenderId, roomInvite.EventId, "copy")) &&
                        CostaFriends.TryCopyRoomInvite(roomInvite, out string codigo))
                    {
                        inputError = CopiarTextoLocal(codigo) ? L("Invite code copied.", "Código do convite copiado.") :
                            L("Clipboard unavailable.", "Área de transferência indisponível.");
                    }
                    if (Button(new Rect(x + 320, yy + 3, 72, 28), ativo ? L("Decline", "Recusar") : L("Clear", "Limpar"), true,
                        HashCode.Combine(roomInvite.SenderId, roomInvite.EventId, "dismiss")))
                    {
                        CostaFriends.RemoveRoomInvite(roomInvite.SenderId, roomInvite.EventId);
                        proximaLeituraAmigos = 0;
                        return;
                    }
                }
                if (receivedRoomInvites.Count == 0)
                    Label(new Rect(x + 8, listY + 10, 390, 27),
                        L("No room invites yet.", "Nenhum convite de sala ainda."),
                        labels, Muted);
                DrawFriendsPageNav(x, listY + rowsPerPage * 37, receivedRoomInvites.Count, rowsPerPage);
                if (connected)
                    Label(new Rect(x + 8, listY + rowsPerPage * 37 + 25, 390, 20),
                        L("Leave your current room before joining an invite.", "Saia da sala atual antes de aceitar um convite."),
                        labels, Muted);
            }
        }

        private enum EstadoPreviaAmigo { Liberada, Fechada, Mudou, Versao, Cheia }

        private static EstadoPreviaAmigo PreviaAmigo(string esperado, CostaFriends.VisibleRoom atual)
        {
            if (string.IsNullOrEmpty(atual.Code)) return EstadoPreviaAmigo.Fechada;
            if (!string.Equals(esperado, atual.Code, StringComparison.Ordinal)) return EstadoPreviaAmigo.Mudou;
            if (!atual.Compatible) return EstadoPreviaAmigo.Versao;
            if (atual.Full) return EstadoPreviaAmigo.Cheia;
            return EstadoPreviaAmigo.Liberada;
        }

        private static string MotivoPreviaAmigo(EstadoPreviaAmigo estado, bool senha) => estado switch
        {
            EstadoPreviaAmigo.Fechada => L("Your friend is no longer sharing this room.", "Seu amigo não está mais compartilhando essa sala."),
            EstadoPreviaAmigo.Mudou => L("Your friend opened another room. Go back to select it.", "Seu amigo abriu outra sala. Volte para selecioná-la."),
            EstadoPreviaAmigo.Versao => L("Different game version.", "Versão do jogo diferente."),
            EstadoPreviaAmigo.Cheia => L("The room is full.", "A sala está cheia."),
            _ => senha ? L("Compatible · Password required", "Compatível · Precisa de senha") :
                L("Compatible · Open slots", "Compatível · Tem vaga")
        };

        private (int Quadro,string Dono,string Amigo,string Codigo) chaveDaPreviaAmigo;
        private bool previaAmigoValida,previaAmigoPodeEntrar;
        private CostaFriends.VisibleRoom salaDaPrevia;
        private void DesenharPreviaDeAmigo(float x, float y, bool connecting)
        {
            var escolhido = amigoEmPrevia;
            var chave=(Time.frameCount,donoFavoritos,escolhido.Id,escolhido.FriendsRoom.Code);
            // Input/Layout/Repaint não repetem a leitura da presença. Entrar
            // continua fazendo a consulta fresca abaixo, nunca usa este cache.
            if(!previaAmigoValida||chaveDaPreviaAmigo!=chave)
            {
                previaAmigoPodeEntrar=CostaFriends.CurrentFriendsRoom(escolhido.Id,escolhido.FriendsRoom.Code,out salaDaPrevia);
                chaveDaPreviaAmigo=chave;previaAmigoValida=true;
            }
            bool atual=previaAmigoPodeEntrar;
            var sala=salaDaPrevia;
            var estado = PreviaAmigo(escolhido.FriendsRoom.Code, sala);
            if (estado is EstadoPreviaAmigo.Fechada or EstadoPreviaAmigo.Mudou)
                sala = escolhido.FriendsRoom;
            if (!atual || senhaDaPreviaBloqueada != sala.Locked)
            {
                joinPassword = "";
                senhaDaPreviaBloqueada = atual ? sala.Locked : null;
            }
            feedbackWrap ??= new GUIStyle(labels) { wordWrap = true, alignment = TextAnchor.UpperLeft };
            Fill(new Rect(x + 8, y, 390, 221), RowBg);
            Label(new Rect(x + 18, y + 9, 370, 26), sala.Title, labels, Text);
            Label(new Rect(x + 18, y + 40, 370, 22),
                $"{L("Host", "Anfitrião")}: {escolhido.Name}   ·   {sala.Players}/{sala.MaxPlayers}", labels, Muted);
            if(Event.current.type==EventType.Repaint&&estado is not (EstadoPreviaAmigo.Fechada or EstadoPreviaAmigo.Mudou)&&
                sala.MaxPlayers>0&&sala.Players>=0&&sala.Players<=sala.MaxPlayers)
            {
                // Barra de ocupação abaixo dos números, sem ampliar a ficha.
                var trilho=new Rect(x+18,y+62,370,4);
                Fill(trilho,new Color(.12f,.20f,.24f));
                trilho.width*=Mathf.Clamp01((float)sala.Players/sala.MaxPlayers);
                if(trilho.width>0)Fill(trilho,estado==EstadoPreviaAmigo.Cheia?Gold:
                    estado==EstadoPreviaAmigo.Versao?Muted:Turquoise);
            }
            Label(new Rect(x + 18, y + 68, 370, 36), MotivoPreviaAmigo(estado, sala.Locked), feedbackWrap, Gold);
            if (atual && sala.Locked)
                joinPassword = Input(new Rect(x + 18, y + 104, 370, 32), joinPassword, 16, 7, TouchScreenKeyboardType.Default);
            if (atual && inputError.Length > 0)
                Label(new Rect(x + 18, y + 140, 370, 32), inputError, feedbackWrap, Gold);
            if (Button(new Rect(x + 18, y + 174, 174, 32), L("Join room", "Entrar na sala"), atual && !connecting))
            {
                if (!CostaFriends.CurrentFriendsRoom(escolhido.Id, escolhido.FriendsRoom.Code, out var confirmada))
                {
                    joinPassword = "";
                    inputError = MotivoPreviaAmigo(PreviaAmigo(escolhido.FriendsRoom.Code, confirmada), confirmada.Locked);
                    return;
                }
                if (sala.Locked != confirmada.Locked)
                {
                    joinPassword = "";
                    inputError = L("Room password changed. Check it before joining.", "A senha da sala mudou. Confira antes de entrar.");
                    return;
                }
                tentativaComAmigo = escolhido;
                amigoEmPrevia = null;
                senhaDaPreviaBloqueada = null;
                inputError = "";
                ConectarComoVisitante(confirmada.Code, 0, CostaMpsRooms.Service, confirmada.Title, false,
                    confirmada.Locked ? joinPassword : "");
                return;
            }
            if (Button(new Rect(x + 213, y + 174, 175, 32), L("Back", "Voltar"), true))
            {
                amigoEmPrevia = null;
                senhaDaPreviaBloqueada = null;
                joinPassword = "";
                inputError = "";
            }
        }

        private void DrawFriendsPageNav(float x, float y, int count, int pageSize)
        {
            int pages = Mathf.Max(1, (count + pageSize - 1) / pageSize);
            if (pages <= 1)
                return;
            if (friendsListPage > 0 && Button(new Rect(x + 8, y, 96, 25), L("Prev", "Anterior"), true))
                friendsListPage--;
            Label(new Rect(x + 157, y, 84, 25), $"{friendsListPage + 1} / {pages}", labels, Muted);
            if (friendsListPage < pages - 1 && Button(new Rect(x + 294, y, 96, 25), L("Next", "Próxima"), true))
                friendsListPage++;
        }

        private static string ShortPlayerId(string id)
        {
            return id.Length <= 18 ? id : id.Substring(0, 8) + "…" + id.Substring(id.Length - 6);
        }

        private void DrawChaosVoting(float x, float y, CostaSession.ChaosView state)
        {
            if (state.mode == CostaChaosMode.Rounds)
            {
                string title = L("QUICK ROUNDS · ", "RODADAS RÁPIDAS · ") + CostaSession.ChaosChallengeName(state.challenge, state.modoCorrida);
                Label(new Rect(x + 8, y, 390, 25), title, labels, Gold);
                y += 26f;
            }
            string status = state.rule == CostaChaosRule.None
                ? L($"CHAOS · Vote for the rule ({state.voteSeconds}s)", $"CAOS · Vote na regra ({state.voteSeconds}s)")
                : L("CHAOS · ", "CAOS · ") + CostaSession.ChaosRuleName(state.rule);
            Label(new Rect(x + 8, y, 390, 28), status, labels, Gold);
            if (state.rule != CostaChaosRule.None)
                return;
            for (int i = 0; i < state.votes.Length; i++)
            {
                var rule = (CostaChaosRule)(i + 1);
                string label = $"{CostaSession.ChaosRuleName(rule)}  ·  {state.votes[i]}";
                if (Button(new Rect(x + 8, y + 34 + i * 36f, 390, 32), label, state.voteSeconds > 0))
                    session.Request("chaos_vote", (int)rule);
            }
        }

        private void DrawNameSetup(float x, float y, float footerY)
        {
            Fill(new Rect(x + 8, y + 8, 390, 224), RowBg);
            Label(new Rect(x + 22, y + 24, 362, 26),
                L("CHOOSE YOUR PLAYER NAME", "ESCOLHA SEU NOME NO MULTIPLAYER"), labels, Turquoise);
            Label(new Rect(x + 22, y + 54, 362, 24),
                L("Required before browsing or creating rooms.", "Obrigatório antes de entrar ou criar salas."), labels, Muted);

            name = Input(new Rect(x + 22, y + 92, 362, 36), name, 20, 1, TouchScreenKeyboardType.Default);

            bool enterPressed = Event.current.type == EventType.KeyDown
                && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (Button(new Rect(x + 22, y + 144, 362, 38), L("Save name and continue", "Salvar nome e continuar"), true) || enterPressed)
            {
                string trimmed = (name ?? "").Trim();
                if (trimmed.Length < 2)
                {
                    inputError = L("Enter at least 2 characters for your name.", "Digite pelo menos 2 caracteres para seu nome.");
                }
                else
                {
                    name = trimmed;
                    hasChosenName = true;
                    inputError = "";
                    PlayerPrefs.SetString(NameKey, name);
                    PlayerPrefs.SetInt(NameChosenKey, 1);
                    PlayerPrefs.Save();
                    CostaMpsRooms.BeginSyncPlayerName(name);
                    vivox?.SetDisplayName(name);
                    browser.Poll(ConfiguredRelay, force: true);
                }
            }
            Label(new Rect(x + 8, footerY, 390, 30), inputError, labels, Gold);
        }

        internal void AtualizarBusca(bool visivel)
        {
            if (buscarAte <= 0f) return;
            if (!visivel || session?.Online == true || session?.Connecting == true || session?.EmRetomada == true ||
                entrarPeloLauncher || joiningListedRoom != null)
            {
                buscarAte = 0;
                return;
            }
            if (Time.unscaledTime >= buscarAte)
            {
                buscarAte = 0;
                // O prazo da seleção automática não é o prazo de descoberta.
                // A consulta continua alimentando a lista, sem ingressar depois.
                inputError = browser.ConsultaEmAndamento
                    ? L("Quick search timed out. List is updating.", "Busca rápida expirou. Atualizando a lista.")
                    : browser.InternetStatus == "offline"
                        ? L("Room search incomplete. Relay offline.", "Busca parcial. Relay indisponível.")
                        : L("No compatible open room.", "Nenhuma sala livre compatível.");
                return;
            }
            browser.Poll(ConfiguredRelay);
            // Descoberta continua ao trocar de aba; não entrar enquanto a pessoa
            // está escrevendo um código, lendo amigos ou conferindo uma sala.
            if (!AbaComSalas || (tab == LobbyTab.Lan) != buscaLan || TextEntryOpen ||
                pendingLockedRoom != null || salaEmPrevia != null) return;
            browser.GetRooms(discovered, ref discoveredVersion);
            if (versaoDaBusca == discoveredVersion) return;
            versaoDaBusca = discoveredVersion;
            FiltrarSalas(buscaLan);
            var indicada = CostaRoomBrowser.EscolherPartida(salasVisiveis, modoDaBusca, ConfiguredRelay,
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            if (indicada == null) return;
            buscarAte = 0;
            JoinDiscoveredRoom(indicada, "");
        }

        private static string NomeDoModo(int modo) => modo switch
        {
            1 => L("Open world", "Mundo aberto"),
            2 => L("Chaos", "Caos livre"),
            3 => L("Rounds", "Rodadas"),
            _ => L("Any", "Qualquer")
        };

        private void FiltrarSalas(bool lan)
        {
            if(temFiltroDeSalas&&versaoDasSalasVisiveis==discoveredVersion&&filtroDeSalasLan==lan&&
                modoMemorizadoDasSalas==modoDaBusca&&filtroDeVagasMemorizado==filtroDeVagas)
                return;
            temFiltroDeSalas = true;
            versaoDasSalasVisiveis = discoveredVersion;
            filtroDeSalasLan=lan;
            modoMemorizadoDasSalas=modoDaBusca;filtroDeVagasMemorizado=filtroDeVagas;
            totalDaRede=0;
            salasVisiveis.Clear();
            for(int i=0;i<discovered.Count;i++)
            {
                var sala=discovered[i];
                if(sala==null||sala.IsLan!=lan)continue;
                totalDaRede++;
                if(CostaRoomBrowser.ExibirSala(sala,lan,modoDaBusca,filtroDeVagas>0,filtroDeVagas==2))salasVisiveis.Add(sala);
            }
        }

        private int quadroDaLista=-1;
        private void DrawMatchesBrowser(float x, float y, bool connecting)
        {
            bool lan=tab==LobbyTab.Lan;
            // Layout/Repaint e o clique usam uma amostra por quadro da lista.
            // Na entrada de fato JoinDiscoveredRoom continua lendo novamente.
            if(quadroDaLista!=Time.frameCount)
            {
                quadroDaLista=Time.frameCount;
                browser.Poll(ConfiguredRelay);
                browser.GetRooms(discovered,ref discoveredVersion);
            }
            FiltrarSalas(lan);

            Label(new Rect(x + 8, y, 120, 22), L("PLAYER NAME", "SEU NOME"), labels, Muted);
            name = Input(new Rect(x + 118, y - 2, lan ? 119 : 174, 28), name, 20, 1, TouchScreenKeyboardType.Default);
            if (lan && Button(new Rect(x + 241, y - 2, 51, 28), "IP", !connecting))
            {
                AbrirCodigo(redeLocal: true);
                return;
            }
            if (Button(new Rect(x + 298, y - 2, 100, 28),
                browser.RefreshingInternet ? L("Searching...", "Buscando...") : L("Refresh", "Atualizar"), !connecting))
            {
                browser.Poll(ConfiguredRelay, force: true);
            }

            float listY = y + 36;
            if (passwordRetryInvite != null && !CostaFriends.CurrentInvite(passwordRetryInvite))
            {
                pendingLockedRoom = null;
                passwordRetryInvite = null;
                joinPassword = "";
                inputError = L("This room invite expired or was withdrawn.", "O convite expirou ou foi retirado.");
            }
            if (salaEmPrevia != null)
            {
                DesenharPreviaDaSala(x, listY, connecting);
                return;
            }
            if (pendingLockedRoom != null)
            {
                Fill(new Rect(x + 8, listY, 390, 152), RowBg);
                Label(new Rect(x + 18, listY + 12, 370, 24),
                    L("Room password (if required): ", "Senha da sala (se exigida): ") + pendingLockedRoom.Name, labels, Gold);
                joinPassword = Input(new Rect(x + 18, listY + 46, 370, 34), joinPassword, 16, 7, TouchScreenKeyboardType.Default);
                if (Button(new Rect(x + 18, listY + 96, 178, 34), L("Join room", "Entrar na sala"), !connecting))
                {
                    var target = pendingLockedRoom;
                    pendingLockedRoom = null;
                    var retry = passwordRetryInvite;
                    passwordRetryInvite = null;
                    string senha = joinPassword;
                    joinPassword = "";
                    JoinDiscoveredRoom(target, senha, retry);
                }
                if (Button(new Rect(x + 210, listY + 96, 178, 34), L("Back", "Voltar"), true))
                {
                    pendingLockedRoom = null;
                    passwordRetryInvite = null;
                    joinPassword = "";
                }
                return;
            }
            if (Button(new Rect(x+8,listY,145,32),NomeDoModo(modoDaBusca),
                !connecting && buscarAte <= 0f))
            {
                modoDaBusca=(modoDaBusca+1)%4;
                listPage=0;
                FiltrarSalas(lan);
                inputError="";
            }
            string vagas=filtroDeVagas switch
            {1=>L("Spots ✓","Vagas ✓"),2=>L("No password","Sem senha"),_=>L("All rooms","Todas")};
            if(Button(new Rect(x+159,listY,99,32),vagas,!connecting&&buscarAte<=0f))
            {
                filtroDeVagas=(filtroDeVagas+1)%3;
                listPage=0;
                FiltrarSalas(lan);
                inputError="";
            }
            if (Button(new Rect(x+264,listY,134,32), buscarAte > 0f ?
                L("Cancel", "Cancelar") : L("Quick match", "Partida rápida"), !connecting))
            {
                inputError = "";
                if (buscarAte > 0f)
                    buscarAte = 0f;
                else
                {
                    buscarAte = Time.unscaledTime + 12f;
                    buscaLan = lan;
                    versaoDaBusca = -1;
                    browser.Poll(ConfiguredRelay, force: true);
                }
            }
            listY += 38;
            if (salasVisiveis.Count == 0)
            {
                Fill(new Rect(x + 8, listY, 390, 168), RowBg);
                if(totalDaRede>0&&(modoDaBusca!=0||filtroDeVagas!=0))
                {
                    Label(new Rect(x+18,listY+34,370,26),L("No rooms match these filters.","Nenhuma sala corresponde aos filtros."),labels,Text);
                    string dica=filtroDeVagas==2?L("No compatible open rooms without password.","Sem salas compatíveis livres e sem senha."):
                        L("Show all modes and room status.","Veja todos os modos e estados de sala.");
                    Label(new Rect(x+18,listY+66,370,24),dica,labels,Muted);
                    if(Button(new Rect(x+18,listY+128,370,30),L("Clear filters","Limpar filtros"),!connecting&&buscarAte<=0f))
                    {
                        modoDaBusca=0;filtroDeVagas=0;listPage=0;
                        FiltrarSalas(lan);
                    }
                    return;
                }
                Label(new Rect(x + 18, listY + 34, 370, 26),
                    lan ? L("No rooms on this network yet.", "Nenhuma sala nesta rede por enquanto.")
                        : L("No public rooms found yet.", "Nenhuma sala pública encontrada."), labels, Text);
                Label(new Rect(x + 18, listY + 66, 370, 24),
                    lan ? (browser.ProcurandoLan ? L("Scanning Wi-Fi/LAN…", "Procurando na rede Wi-Fi/LAN…")
                        : L("LAN discovery unavailable", "Busca de salas LAN indisponível"))
                        : L("Use a code for unlisted rooms.", "Para sala fora da lista, use o código."), labels, Muted);
                string serverHint = ConfiguredRelay.Length == 0
                    ? L("Tip: Set a Relay Server in Code/IP to browse Internet rooms.", "Dica: Configure um Servidor em Código/IP para salas online.")
                    : browser.InternetStatus == "offline"
                        ? L("Relay discovery unavailable.", "Busca de salas pelo relay indisponível.")
                        : L("Or create a Public Room so friends can join!", "Ou crie uma Sala Pública para outros entrarem!");
                Label(new Rect(x + 18, listY + 98, 370, 24), serverHint, labels, Gold);
                if (Button(new Rect(x + 18, listY + 128, 172, 30), L("Create public room", "Criar sala pública"), !connecting))
                {
                    AbrirCriacao();
                    DefinirVisibilidade(true, false);
                }
                if (lan && Button(new Rect(x + 209, listY + 128, 178, 30), L("Enter LAN IP", "Entrar por IP"), !connecting))
                    AbrirCodigo(redeLocal: true);
                return;
            }

            int pages = Mathf.Max(1, (salasVisiveis.Count + RoomsPerPage - 1) / RoomsPerPage);
            listPage = Mathf.Clamp(listPage, 0, pages - 1);
            int start = listPage * RoomsPerPage;
            int end = Mathf.Min(salasVisiveis.Count, start + RoomsPerPage);

            for (int i = start; i < end; i++)
            {
                var room = salasVisiveis[i];
                float ry = listY + (i - start) * 48;
                Fill(new Rect(x + 8, ry, 390, 42), RowBg);
                Fill(new Rect(x + 8, ry, 4, 42), !room.DadosValidos || room.Incompativel || room.Lotada ? Muted : room.IsLan ? Turquoise : Gold);
                ref var texto = ref textosDasSalas[i - start];
                var cultura = System.Globalization.CultureInfo.CurrentCulture;
                if (!ReferenceEquals(texto.Sala, room) || texto.Pt != Portuguese || !Equals(texto.Cultura, cultura))
                {
                    string modo = room.ModeId is >= 1 and <= 3 ? NomeDoModo(room.ModeId) + " · " : "";
                    texto = (room, Portuguese, cultura, (room.Locked ? L("[Locked] ", "[Senha] ") : "") + room.Name,
                        $"{(room.IsLan ? "LAN" : "NET")} · {modo}{room.HostName ?? L("Host not listed", "Sem nome")}",
                        room.Players >= 0 ? $"{room.Players}/{room.MaxPlayers}" : "—");
                }
                Label(new Rect(x + 18, ry + 2, 210, 20), texto.Titulo, labels, Text);
                Label(new Rect(x + 18, ry + 21, 210, 18), texto.Host, labels, Muted);
                Label(new Rect(x+236,ry+3,62,23),texto.Lotacao,labels,Gold);
                if(Event.current.type==EventType.Repaint&&room.DadosValidos)
                {
                    var barra=new Rect(x+239,ry+29,50,4);
                    Fill(barra,new Color(.12f,.20f,.24f));
                    barra.width*=Mathf.Clamp01((float)room.Players/room.MaxPlayers);
                    if(barra.width>0f)Fill(barra,room.Incompativel?Muted:room.Lotada?Gold:Turquoise);
                }
                string acao = !room.DadosValidos||room.Protocol<0 ? L("Details", "Dados") : room.Incompativel ? L("Version", "Versão") :
                    room.Lotada ? L("Full", "Lotada") : L("Open", "Abrir");
                if (Button(new Rect(x + 306, ry + 6, 84, 30), acao, !connecting, HashCode.Combine(room.Key, "preview")))
                {
                    salaEmPrevia = room;
                    inputError = "";
                    return;
                }
            }

            if (pages > 1)
            {
                float navY = listY + RoomsPerPage * 48 + 4;
                if (listPage > 0 && Button(new Rect(x + 8, navY, 92, 26), L("Prev", "Anterior"), true))
                    listPage--;
                Label(new Rect(x + 166, navY, 70, 26), $"{listPage + 1} / {pages}", labels, Muted);
                if (listPage < pages - 1 && Button(new Rect(x + 306, navY, 92, 26), L("Next", "Próxima"), true))
                    listPage++;
            }
        }

        private void DesenharPreviaDaSala(float x, float y, bool connecting)
        {
            var anterior = salaEmPrevia;
            if (versaoDaPrevia != discoveredVersion || chaveDaPrevia != anterior.Key)
            {
                versaoDaPrevia = discoveredVersion;
                chaveDaPrevia = anterior.Key;
                salaAtualMemorizada = null;
                foreach (var sala in discovered)
                    if (sala.Key == anterior.Key) { salaAtualMemorizada = sala; break; }
            }
            var atual = salaAtualMemorizada;
            bool mudou = atual == null || atual.Address != anterior.Address || atual.Port != anterior.Port ||
                atual.RelayEndpoint != anterior.RelayEndpoint || atual.LegacyCode != anterior.LegacyCode ||
                atual.LegacyRelay != anterior.LegacyRelay || !atual.ValidaEm(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            var exibida = mudou ? anterior : atual;
            Fill(new Rect(x + 8, y, 390, 163), RowBg);
            Label(new Rect(x + 18, y + 8, 370, 25), exibida.Name, labels, Text);
            string vagas = exibida.MaxPlayers > 0 && exibida.Players >= 0
                ? $"{exibida.Players}/{exibida.MaxPlayers}" : L("Player count unknown", "Jogadores: não informado");
            string rede = exibida.IsLan ? "LAN" : "Internet";
            string modo = exibida.ModeId is >= 1 and <= 3 ? NomeDoModo(exibida.ModeId) :
                L("Mode not listed", "Modo não informado");
            Label(new Rect(x + 18, y + 34, 370, 20), $"{rede} · {modo} · {vagas}", labels, Muted);
            Label(new Rect(x + 18, y + 54, 370, 20),
                $"{L("Host", "Anfitrião")}: {exibida.HostName ?? "?"}", labels, Muted);
            string estado = mudou ? L("Room no longer listed.", "A sala não está mais disponível.") :
                !exibida.DadosValidos ? L("Incomplete room details. Refresh the list.", "Dados da sala incompletos. Atualize a lista.") :
                exibida.Incompativel ? CostaRoomBrowser.DiagnosticoDeVersao(exibida.Protocol, Portuguese) :
                exibida.Lotada ? L("The room is full.", "A sala está cheia.") :
                exibida.Protocol == 0 ? exibida.Locked
                    ? L("Password required · version checked on entry", "Precisa de senha · versão conferida na entrada")
                    : L("Version will be checked on entry.", "A versão será conferida na entrada.") :
                exibida.Locked ? L("Compatible · Password required", "Compatível · Precisa de senha") :
                L("Compatible · Open slots", "Compatível · Tem vaga");
            Label(new Rect(x + 18, y + 78, 370, 22), estado, labels, Gold);
            bool livre = !connecting && !mudou && exibida.DadosValidos && !exibida.Lotada && !exibida.Incompativel;
            if (mudou || !exibida.DadosValidos || exibida.Incompativel)
            {
                if (Button(new Rect(x + 18, y + 110, 177, 33), L("Refresh list", "Atualizar lista"), !connecting))
                {
                    salaEmPrevia = null;
                    browser.Poll(ConfiguredRelay, force: true);
                    return;
                }
            }
            else if (Button(new Rect(x + 18, y + 110, 177, 33), L("Join room", "Entrar na sala"), livre))
            {
                salaEmPrevia = null;
                if (exibida.Locked)
                {
                    pendingLockedRoom = exibida;
                    passwordRetryInvite = null;
                    joinPassword = "";
                }
                else JoinDiscoveredRoom(exibida, "");
                return;
            }
            if (Button(new Rect(x + 211, y + 110, 177, 33), L("Back", "Voltar"), true))
                salaEmPrevia = null;
        }

        private void DrawCreateRoom(float x, float y, bool connecting)
        {
            Label(new Rect(x + 8, y, 185, 20), L("PLAYER NAME", "SEU NOME"), labels, Muted);
            Label(new Rect(x + 206, y, 192, 20), L("PASSWORD (OPTIONAL)", "SENHA (OPCIONAL)"), labels, Muted);
            name = Input(new Rect(x + 8, y + 22, 188, 32), name, 20, 1, TouchScreenKeyboardType.Default);
            roomPassword = Input(new Rect(x + 206, y + 22, 192, 32), roomPassword, 16, 8, TouchScreenKeyboardType.Default);

            Label(new Rect(x + 8, y + 60, 390, 20),
                publicRoom ? L("ROOM NAME (SHOWN IN SERVER LIST)", "NOME DA SALA (APARECE NA LISTA)")
                           : L("ROOM NAME", "NOME DA SALA"), labels, publicRoom ? Turquoise : Muted);
            roomName = Input(new Rect(x + 8, y + 82, 390, 32), roomName, 32, 6, TouchScreenKeyboardType.Default);

            Label(new Rect(x + 8, y + 120, 360, 20), L("VISIBILITY & NETWORK", "VISIBILIDADE E REDE"), labels, Muted);
            if (TabButton(new Rect(x + 8, y + 141, 126, 27), L("By invite", "Por convite"),
                !publicRoom && !amigosVeemSala, !connecting))
                DefinirVisibilidade(false, false);
            if (TabButton(new Rect(x + 140, y + 141, 126, 27), L("Friends see it", "Visível a amigos"),
                amigosVeemSala, !connecting && internet))
                DefinirVisibilidade(false, true);
            if (TabButton(new Rect(x + 272, y + 141, 126, 27), L("Public", "Pública"), publicRoom, !connecting))
                DefinirVisibilidade(true, false);

            if (TabButton(new Rect(x + 8, y + 172, 190, 27), L("Local Wi-Fi (LAN)", "Rede Local (LAN)"), !internet, !connecting))
            {
                internet = false;
                if (amigosVeemSala) DefinirVisibilidade(false, false);
            }
            if (TabButton(new Rect(x + 208, y + 172, 190, 27), L("Internet", "Internet"), internet, !connecting))
                internet = true;

            if (TabButton(new Rect(x + 8, y + 203, 126, 27), L("Open world", "Mundo aberto"),
                chaosMode == CostaChaosMode.Normal, !connecting))
                chaosMode = CostaChaosMode.Normal;
            if (TabButton(new Rect(x + 140, y + 203, 126, 27), L("Chaos free roam", "Caos livre"),
                chaosMode == CostaChaosMode.Free, !connecting))
                chaosMode = CostaChaosMode.Free;
            if (TabButton(new Rect(x + 272, y + 203, 126, 27), L("Quick rounds", "Rodadas rápidas"),
                chaosMode == CostaChaosMode.Rounds, !connecting))
                chaosMode = CostaChaosMode.Rounds;

            if (Button(new Rect(x + 8, y + 237, 390, 34),
                internet ? L("Create Internet room", "Criar sala na Internet") : L("Create LAN room", "Criar sala LAN"), !connecting))
                StartHost();
            if (amigosVeemSala)
                Label(new Rect(x + 8, y + 274, 390, 21),
                    L("Unlisted. Friends see the room; the code can be shared.",
                        "Fora da lista. Amigos veem a sala; o código pode ser compartilhado."), labels, Muted);
        }

        private void DrawManualConnect(float x, float y, bool connecting)
        {
            if (TabButton(new Rect(x + 8, y, 190, 28), L("Room code / Relay", "Código / Servidor"), internet, !connecting))
                internet = true;
            if (TabButton(new Rect(x + 208, y, 190, 28), L("Direct IP (LAN)", "IP Direto (LAN)"), !internet, !connecting))
                internet = false;

            if (internet)
            {
                Label(new Rect(x + 8, y + 38, 240, 22), showServer
                    ? L("RELAY SERVER URL", "URL DO SERVIDOR RELAY")
                    : L("ROOM CODE OR INVITE", "CÓDIGO OU CONVITE DA SALA"), labels, Muted);
                if (Button(new Rect(x + 268, y + 36, 130, 25), showServer
                    ? L("Back to code", "Voltar ao código") : L("Server", "Servidor"), !connecting))
                {
                    showServer = !showServer;
                    inputError = "";
                }
                if (showServer)
                    relay = Input(new Rect(x + 8, y + 66, 390, 34), relay, 240, 4, TouchScreenKeyboardType.URL);
                else
                {
                    invite = Input(new Rect(x + 8, y + 66, 300, 34), invite, 270, 5, TouchScreenKeyboardType.URL);
                    if (Button(new Rect(x + 316, y + 66, 82, 34), L("Paste", "Colar"), !connecting))
                    {
                        var colagem = LerConviteDaArea(() => GUIUtility.systemCopyBuffer, out string clipboard);
                        if (colagem == ColagemConvite.Aceita) invite = clipboard;
                        inputError = colagem switch
                        {
                            ColagemConvite.Vazia => L("Clipboard is empty. Existing code kept.", "Área vazia. Código anterior mantido."),
                            ColagemConvite.Longa => L("Clipboard exceeds code length. Existing code kept.", "Texto longo demais. Código anterior mantido."),
                            ColagemConvite.Indisponivel => L("Clipboard unavailable. Type the code.", "Área indisponível. Digite o código."),
                            _ => ""
                        };
                    }
                }
                Label(new Rect(x + 8, y + 106, 220, 20), L("PASSWORD (OPTIONAL)", "SENHA (OPCIONAL)"), labels, Muted);
                joinPassword = Input(new Rect(x + 8, y + 128, 390, 32), joinPassword, 16, 7, TouchScreenKeyboardType.Default);
                if (Button(new Rect(x + 8, y + 168, 390, 36),
                    showServer ? L("Save server", "Salvar servidor") : L("Join by code", "Entrar por código"), !connecting))
                {
                    if (showServer) SaveServer();
                    else StartManualJoin();
                }
            }
            else
            {
                Label(new Rect(x + 8, y + 38, 250, 20), L("HOST IPV4", "IPV4 DO ANFITRIÃO"), labels, Muted);
                Label(new Rect(x + 306, y + 38, 86, 20), L("PORT", "PORTA"), labels, Muted);
                ip = Input(new Rect(x + 8, y + 62, 286, 34), ip, 15, 2, TouchScreenKeyboardType.NumbersAndPunctuation);
                port = Input(new Rect(x + 306, y + 62, 92, 34), port, 5, 3, TouchScreenKeyboardType.NumberPad);
                Label(new Rect(x + 8, y + 102, 220, 20), L("PASSWORD (OPTIONAL)", "SENHA (OPCIONAL)"), labels, Muted);
                joinPassword = Input(new Rect(x + 8, y + 124, 390, 32), joinPassword, 16, 7, TouchScreenKeyboardType.Default);
                if (Button(new Rect(x + 8, y + 164, 390, 36), L("Join by IP", "Entrar por IP"), !connecting))
                    StartManualJoin();
            }
        }

        private static bool PodeAceitarConvite(bool perfil, bool salaOcupada, bool menuOcupado) =>
            perfil && !salaOcupada && !menuOcupado;

        internal bool CanJoinFromLauncher => session != null && PodeAceitarConvite(hasChosenName,
            session.Online || session.Connecting || session.EmRetomada,
            TextEntryOpen || entrarPeloLauncher || pendingLockedRoom != null || salaEmPrevia != null ||
            amigoEmPrevia != null || verVitrine || showSquad);

        internal bool LauncherRoom(out string code, out string title)
        {
            code = title = "";
            if (session == null || !session.Online || session.EmRetomada ||
                session.HumanCount >= CostaSession.MaxPlayers || !CodigoDeLauncherValido(session.RoomInvite))
                return false;
            title = session.RoomName;
            code = session.RoomInvite;
            return true;
        }

        internal bool JoinFriendRoom(CostaFriends.RoomInvite roomInvite)
        {
            LerFavoritos(CostaFriends.PlayerId);
            if (!CanJoinFromLauncher) return false;
            if (!CostaFriends.CurrentInvite(roomInvite))
            {
                inputError = L("This room invite expired or was withdrawn.", "O convite expirou ou foi retirado.");
                proximaLeituraAmigos = 0;
                return false;
            }
            var inviteEntry = new CostaRoomBrowser.RoomEntry
            {
                Key = "friend:" + roomInvite.SenderId,
                Name = roomInvite.RoomName,
                Players = -1,
                MaxPlayers = -1,
                IsLan = false,
                Locked = false,
                Address = CostaMpsRooms.InvitePrefix + roomInvite.Code,
                Port = 0,
                RelayEndpoint = CostaMpsRooms.Service
            };
            pendingLockedRoom = null;
            joinPassword = "";
            socialOpen = false;
            tab = LobbyTab.Matches;
            JoinDiscoveredRoom(inviteEntry, "", roomInvite);
            return pendingRoomInvite == roomInvite;
        }

        private void JoinDiscoveredRoom(CostaRoomBrowser.RoomEntry room, string pwd, CostaFriends.RoomInvite selectedInvite = null)
        {
            buscarAte = 0;
            pendingRoomInvite = null;
            inputError = "";
            string cleanPlayer = (name ?? "").Trim();
            if (cleanPlayer.Length < 2)
            {
                hasChosenName = false;
                inputError = L("Choose a player name first.", "Escolha seu nome de jogador primeiro.");
                return;
            }
            name = cleanPlayer;
            // Listas e senha vivem em telas diferentes. Revalidar a escolha depois
            // da digitação para não reutilizar uma sala expirada ou já cheia.
            if (selectedInvite == null)
            {
                browser.GetRooms(discovered, ref discoveredVersion);
                room = CostaRoomBrowser.Revalidar(discovered, room, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    out var falha);
                if (room == null)
                {
                    inputError = falha switch
                    {
                        CostaRoomBrowser.FalhaDaRevalidacao.Expirada => L("Room listing expired. Refresh the list.", "Anúncio expirado. Atualize a lista."),
                        CostaRoomBrowser.FalhaDaRevalidacao.Dados => L("Incomplete or conflicting room details. Refresh the list.", "Dados incompletos ou conflitantes. Atualize a lista."),
                        CostaRoomBrowser.FalhaDaRevalidacao.Rota => L("The room route changed. Pick again.", "A conexão da sala mudou. Escolha novamente."),
                        CostaRoomBrowser.FalhaDaRevalidacao.Versao => L("The room protocol changed. Check the host's build.", "O protocolo da sala mudou. Confira a build do host."),
                        CostaRoomBrowser.FalhaDaRevalidacao.Lotada => L("The room filled up before you joined.", "A sala lotou antes de você entrar."),
                        CostaRoomBrowser.FalhaDaRevalidacao.Modo => L("Room mode changed. Pick again.", "O modo da sala mudou. Escolha novamente."),
                        CostaRoomBrowser.FalhaDaRevalidacao.Senha => L("Room password status changed. Reopen it.", "A exigência de senha mudou. Reabra a sala."),
                        _ => L("Room is no longer listed. Refresh the list.", "Sala não está mais na lista. Atualize.")
                    };
                    return;
                }
            }
            if (room.Key?.StartsWith("net:", StringComparison.Ordinal) == true
                && (!CostaInternetRoom.TryEndpoint(ConfiguredRelay, out Uri configured)
                    || !CostaInternetRoom.TryEndpoint(room.RelayEndpoint, out Uri rowEndpoint)
                    || !configured.Equals(rowEndpoint)))
            {
                inputError = L("The relay changed. Refresh the room list.", "O relay mudou. Atualize a lista de salas.");
                browser.Poll(ConfiguredRelay, force: true);
                return;
            }
            // A tentativa com senha não pode ressuscitar um convite recusado, substituído ou cancelado.
            if (selectedInvite != null && !CostaFriends.CurrentInvite(selectedInvite))
            {
                inputError = L("This room invite expired.", "Este convite expirou.");
                return;
            }
            ConectarComoVisitante(room.Address, room.IsLan ? room.Port : 0, room.IsLan ? null : room.RelayEndpoint,
                room.Name, true, pwd, room.LegacyCode == null ? null : (room.LegacyRelay, room.LegacyCode),
                selectedInvite, room, selectedInvite != null && !room.IsLan && room.RelayEndpoint == CostaMpsRooms.Service);
        }

        private void ConectarComoVisitante(string address, int portNumber, string endpoint, string titulo,
            bool listada, string senha, (string Relay, string Code)? rota = null,
            CostaFriends.RoomInvite convite = null, CostaRoomBrowser.RoomEntry anuncio = null, bool encontro = false)
        {
            buscarAte = 0;
            pendingRoomInvite = convite;
            joiningListedRoom = anuncio;
            SavePlayerPrefs();
            passwordRejectionHandled = false;
            EncontroDoConvite = encontro;
            try { connect(name, address, portNumber, false, endpoint, titulo, listada, senha, CostaChaosMode.Normal, rota); }
            finally { EncontroDoConvite = false; }
        }

        private void StartHost()
        {
            pendingRoomInvite = null;
            passwordRetryInvite = null;
            pendingLockedRoom = null;
            joiningListedRoom = null;
            inputError = "";
            string cleanPlayer = (name ?? "").Trim();
            if (cleanPlayer.Length < 2)
            {
                hasChosenName = false;
                inputError = L("Choose a player name first.", "Escolha seu nome de jogador primeiro.");
                return;
            }
            name = cleanPlayer;
            string cleanRoom = (roomName ?? "").Trim();
            if (publicRoom && cleanRoom.Length < 2)
            {
                inputError = L("Choose a room name to appear in the list.", "Escolha um nome para a sala aparecer na lista.");
                return;
            }
            roomName = cleanRoom;
            int.TryParse(port, out int number);
            if (number <= 0) number = 7777;
            string endpoint = null;
            if (internet)
            {
                if (!SaveServer())
                    return;
                endpoint = ConfiguredRelay;
            }
            SavePlayerPrefs();
            passwordRejectionHandled = false;
            connect(name, "", number, true, endpoint, roomName, publicRoom, roomPassword, chaosMode);
        }

        private void StartManualJoin()
        {
            pendingRoomInvite = null;
            passwordRetryInvite = null;
            pendingLockedRoom = null;
            joiningListedRoom = null;
            inputError = "";
            string cleanPlayer = (name ?? "").Trim();
            if (cleanPlayer.Length < 2)
            {
                hasChosenName = false;
                inputError = L("Choose a player name first.", "Escolha seu nome de jogador primeiro.");
                return;
            }
            name = cleanPlayer;
            int.TryParse(port, out int number);
            string address = ip;
            string endpoint = null;
            bool conviteComPrazo = false;
            if (internet)
            {
                string pastedInvite = (invite ?? "").Trim();
                if (pastedInvite.StartsWith(PrefixoLinkDoLauncher, StringComparison.OrdinalIgnoreCase))
                {
                    if (!LerLinkDoLauncher(pastedInvite, out string codigo, out bool expirou))
                    {
                        inputError = expirou ? L("This invite expired.", "Este convite expirou.")
                            : L("Paste a valid room invitation.", "Cole um convite de sala válido.");
                        return;
                    }
                    // Não sobrescrever o link no campo: o prazo é revalidado a cada entrada.
                    pastedInvite = codigo;
                    conviteComPrazo = true;
                }
                if (CostaMpsRooms.TryCode(pastedInvite, out _))
                {
                    endpoint = CostaMpsRooms.Service;
                    address = pastedInvite;
                }
                else if (CostaNorayRoom.TryCode(pastedInvite, out _))
                {
                    endpoint = CostaNorayRoom.Service;
                    address = pastedInvite;
                }
                else if (!CostaInternetRoom.TryInvite(pastedInvite, ConfiguredRelay, out endpoint, out address))
                {
                    inputError = L("Paste a valid room invitation.", "Cole um convite de sala válido.");
                    return;
                }
            }
            ConectarComoVisitante(address, number, endpoint, "", false, joinPassword,
                encontro: conviteComPrazo && endpoint == CostaMpsRooms.Service);
        }

        private void SavePlayerPrefs()
        {
            string cleanName = (name ?? "").Trim();
            if (cleanName.Length >= 2)
            {
                name = cleanName;
                hasChosenName = true;
                PlayerPrefs.SetString(NameKey, name);
                PlayerPrefs.SetInt(NameChosenKey, 1);
                CostaMpsRooms.BeginSyncPlayerName(name);
                vivox?.SetDisplayName(name);
            }
            PlayerPrefs.SetString("CostaRoomName", (roomName ?? "").Trim());
            PlayerPrefs.Save();
        }

        // Senhas da sala nunca viram rótulo, clipboard ou texto público.
        // O controle já as ocultava; desktop e teclado nativo também devem.
        internal static bool CampoDeSenha(int campo)=>campo is 7 or 8;
        private static readonly string[] MascarasDeSenha=System.Array.ConvertAll(
            new int[]{0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16},n=>new string('•',n));
        internal static string RotuloDeCampo(string valor,int campo)
        {
            if(!CampoDeSenha(campo))return valor??"";
            return MascarasDeSenha[Math.Min(valor?.Length??0,MascarasDeSenha.Length-1)];
        }

        private string Input(Rect rect, string value, int limit, int field, TouchScreenKeyboardType type)
        {
            const int fieldFocus=0x5F000000;
            bool senha=CampoDeSenha(field);
            if(TouchScreenKeyboard.isSupported)
            {
                if(CostaUi.Button(rect,RotuloDeCampo(value,field),GUI.skin.textField,focusId:fieldFocus+field))
                {
                    keyboard=TouchScreenKeyboard.Open(value,type,false,false,senha,false,"",limit);
                    editing = field;
                    if (keyboard == null && CostaUi.NavigatingWithPad)
                        OpenControllerKeyboard(value, limit, field);
                }
                return value;
            }
            string result=senha?GUI.PasswordField(rect,value,'•',limit):GUI.TextField(rect,value,limit);
            if (CostaUi.FocusArea(rect, fieldFocus + field))
                OpenControllerKeyboard(result, limit, field);
            return result;
        }

        private void OpenControllerKeyboard(string value, int limit, int field)
        {
            controllerText = value;
            controllerTextLimit = limit;
            controllerUpperCase = false;
            editing = field;
        }

        private static readonly string[] ControllerKeys =
        {
            "1234567890", "qwertyuiop", "asdfghjkl", "zxcvbnm-_.", ":/@#?&=%+"
        };

        private void DrawControllerKeyboard(float x, float y)
        {
            Fill(new Rect(x - 9, y, 424, 310), Board);
            Label(new Rect(x+8,y+8,390,34),CampoDeSenha(editing)?
                L("Room password","Senha da sala"):L("Enter text","Digite o texto"),title,Text);
            Rect valueArea = new(x + 8, y + 50, 390, 33);
            Fill(valueArea, RowBg);
            string shown=RotuloDeCampo(controllerText,editing);
            Label(new Rect(valueArea.x + 8, valueArea.y, valueArea.width - 16, valueArea.height),
                shown.Length > 38 ? "…" + shown.Substring(shown.Length - 37) : shown, labels, Text);
            for (int row = 0; row < ControllerKeys.Length; row++)
                for (int column = 0; column < ControllerKeys[row].Length; column++)
                {
                    char key = ControllerKeys[row][column];
                    if (controllerUpperCase)
                        key = char.ToUpperInvariant(key);
                    Rect cell = new(x + 8 + column * 39f, y + 95 + row * 31f, 36, 28);
                    if (Button(cell, key.ToString(), true) && controllerText.Length < controllerTextLimit)
                        controllerText += key;
                }
            float footer = y + 256;
            if (TabButton(new Rect(x + 8, footer, 48, 36), "Aa", controllerUpperCase, true))
                controllerUpperCase = !controllerUpperCase;
            if (Button(new Rect(x + 61, footer, 77, 36), L("Space", "Espaço"), true) &&
                controllerText.Length < controllerTextLimit)
                controllerText += " ";
            if (Button(new Rect(x + 143, footer, 75, 36), L("Delete", "Apagar"), controllerText.Length > 0))
                controllerText = controllerText.Substring(0, controllerText.Length - 1);
            if (Button(new Rect(x + 223, footer, 82, 36), L("Cancel", "Cancelar"), true))
            {
                CancelControllerText();
                return;
            }
            if (Button(new Rect(x + 310, footer, 88, 36), L("Confirm", "Confirmar"), true))
            {
                ApplyText(controllerText);
                CancelControllerText();
            }
        }

        private void ReadKeyboard()
        {
            if (keyboard == null || keyboard.status == TouchScreenKeyboard.Status.Visible)
                return;
            if(keyboard.status==TouchScreenKeyboard.Status.Done)ApplyText(keyboard.text);
            keyboard=null;editing=0;
        }

        private void ApplyText(string text)
        {
            switch (editing)
            {
                case 1: name = text; break;
                case 2: ip = text; break;
                case 3: port = text; break;
                case 4: relay = text; break;
                case 5: invite = text; break;
                case 6: roomName = text; break;
                case 7: joinPassword = text; break;
                case 8: roomPassword = text; break;
                case 9: friendId = text; break;
            }
        }

        private bool SaveServer()
        {
            string address = ConfiguredRelay;
            if (address.Length > 0 && !CostaInternetRoom.TryEndpoint(address, out _))
            {
                inputError = L("Enter a valid HTTPS server address.", "Informe um endereço HTTPS válido.");
                return false;
            }
            relay = address;
            if (pendingLockedRoom?.Key?.StartsWith("net:", StringComparison.Ordinal) == true)
                pendingLockedRoom = null;
            PlayerPrefs.SetString("CostaRelayAddress", relay);
            PlayerPrefs.Save();
            inputError = "";
            showServer = false;
            browser.Poll(ConfiguredRelay, force: true);
            return true;
        }

        private void Change(int category, int option, int offset)
        {
            int next = (option + offset + 3) % 3;
            Outfit += (next - option) * Powers[category];
            PlayerPrefs.SetInt("CostaOutfit", Outfit);
            PlayerPrefs.Save();
            session.Request("outfit", Outfit);
        }

        private static string OutfitLabel(int category, int option)
        {
            switch (category)
            {
                case 0: return L("Top   ", "Roupa   ") + (option == 0 ? L("Gray", "Cinza") : option == 1 ? L("Olive", "Oliva") : L("Wine", "Vinho"));
                case 1: return L("Pants   ", "Calça   ") + (option == 0 ? "Jeans" : option == 1 ? L("Dark", "Escura") : L("Sand", "Areia"));
                case 2: return L("Sneakers   ", "Tênis   ") + (option == 0 ? L("White", "Branco") : option == 1 ? L("Black", "Preto") : L("Tan", "Caramelo"));
                case 3: return L("Hat   ", "Chapéu   ") + (option == 0 ? L("None", "Nenhum") : option == 1 ? L("Cap", "Boné") : L("Bucket", "Bucket"));
                default: return L("Accessory   ", "Acessório   ") + (option == 0 ? L("None", "Nenhum") : option == 1 ? L("Glasses", "Óculos") : L("Bag", "Bolsa"));
            }
        }

        private static GUIStyle Style(int size, TextAnchor anchor) => new(GUI.skin.label)
        {
            fontSize = size, fontStyle = FontStyle.Bold, clipping = TextClipping.Clip,
            alignment = anchor, wordWrap = false, padding = new RectOffset()
        };

        private bool TabButton(Rect area, string value, bool selected, bool active)
        {
            Fill(area, selected ? Turquoise : active ? new Color(0.16f, 0.24f, 0.28f) : new Color(0.09f, 0.14f, 0.17f));
            bool old = GUI.enabled;
            GUI.enabled = old && active;
            buttons.normal.textColor = selected ? new Color(0.04f, 0.07f, 0.10f) : active ? Text : Muted;
            bool result = CostaUi.Button(area, value, buttons);
            GUI.enabled = old;
            return result;
        }

        private bool Button(Rect area, string value, bool active, int? focusId = null)
        {
            Fill(area, active ? new Color(0.18f, 0.30f, 0.34f) : new Color(0.10f, 0.15f, 0.18f));
            bool old = GUI.enabled;
            GUI.enabled = old && active;
            buttons.normal.textColor = active ? Text : Muted;
            bool result = CostaUi.Button(area, value, buttons, focusId: focusId);
            GUI.enabled = old;
            return result;
        }

        private static void Label(Rect area, string value, GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            GUI.Label(area, value, style);
        }

        private static void Fill(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
