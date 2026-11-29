using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaOnlinePanel
    {
        private enum LobbyTab { Matches, Create, Manual, Eos }

        internal delegate void ConnectHandler(string playerName, string address, int port, bool host,
            string relay, string roomName, bool publicRoom, string password, CostaChaosMode chaosMode);

        private CostaSession session;
#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
        private readonly CostaEosRooms eos = new();
        private CostaEosRooms.Room eosLockedRoom;
        private int eosPage;
        private const bool HasEos = true;
#else
        private const bool HasEos = false;
#endif
        private readonly ConnectHandler connect;
        private readonly CostaRoomBrowser browser = new();
        private readonly List<CostaRoomBrowser.RoomEntry> discovered = new();
        private LobbyTab tab = LobbyTab.Matches;
        private const string NameKey = "CostaMultiplayerName";
        private const string NameChosenKey = "CostaMultiplayerNameChosen";
        private string name;
        private bool hasChosenName;
        private string roomName = PlayerPrefs.GetString("CostaRoomName", "");
        private string roomPassword = "";
        private string joinPassword = "";
        private CostaRoomBrowser.RoomEntry pendingLockedRoom;
        private bool publicRoom = true;
        private CostaChaosMode chaosMode;
        private string ip = "127.0.0.1";
        private string port = "7777";
        private bool internet = true;
        private const string DefaultRelay = "https://costalivre2-mibel10-relay.onrender.com";
        private string relay = PlayerPrefs.GetString("CostaRelayAddress", DefaultRelay);
        private string ConfiguredRelay => string.IsNullOrWhiteSpace(relay) ? DefaultRelay : relay.Trim();
        private bool showServer;
        private string inputError = "";
        private string invite = "";
        private float copiedUntil;
        private int listPage;
        private const int RoomsPerPage = 4;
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
        private TouchScreenKeyboard keyboard;
        private int editing;

        internal int Outfit { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt("CostaOutfit", 0), 0, 242);
        internal CostaOnlinePanel(ConnectHandler connect)
        {
            this.connect = connect;
            string saved = PlayerPrefs.GetString(NameKey, "").Trim();
            hasChosenName = PlayerPrefs.GetInt(NameChosenKey, 0) != 0 && saved.Length > 0;
            name = hasChosenName ? saved : "";
        }

        internal void AttachSession(CostaSession readySession) => session = readySession;
        internal void Tick()
        {
#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
            eos.Tick(session);
#endif
        }

        internal void Release()
        {
            browser.Dispose();
#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
            eos.Dispose();
#endif
        }

        internal void Draw(float x, float y, float height, Action play)
        {
            ReadKeyboard();
            if (labels == null)
            {
                labels = Style(14, TextAnchor.MiddleLeft);
                title = Style(32, TextAnchor.MiddleLeft);
                buttons = Style(14, TextAnchor.MiddleCenter);
            }
            float panelHeight = Mathf.Min(height - y - 16, 412);
            Fill(new Rect(x - 9, y, 424, panelHeight), Board);
            Fill(new Rect(x - 9, y, 424, 3), Turquoise);
            Label(new Rect(x + 8, y + 4, 395, 42), "Multiplayer", title, Text);
            float row = y + 50;

            if (session?.Online != true)
            {
                bool connecting = session?.Connecting == true;
                if (!hasChosenName && !connecting)
                {
                    DrawNameSetup(x, row, y + panelHeight - 40);
                    return;
                }

                float tabWidth = HasEos ? 93 : 126;
                float tabSpace = tabWidth + 6;
                bool tabsEnabled = !connecting;
#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
                tabsEnabled &= !eos.Busy;
#endif
                if (TabButton(new Rect(x + 8, row, tabWidth, 30), L("Matches", "Partidas"), tab == LobbyTab.Matches, tabsEnabled))
                {
                    tab = LobbyTab.Matches;
                    inputError = "";
                    browser.Poll(ConfiguredRelay, force: true);
                }
                if (TabButton(new Rect(x + 8 + tabSpace, row, tabWidth, 30), L("Create room", "Criar sala"), tab == LobbyTab.Create, tabsEnabled))
                {
                    tab = LobbyTab.Create;
                    inputError = "";
                }
                if (TabButton(new Rect(x + 8 + 2 * tabSpace, row, tabWidth, 30), L("Code / IP", "Código / IP"), tab == LobbyTab.Manual, tabsEnabled))
                {
                    tab = LobbyTab.Manual;
                    inputError = "";
                }

#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
                if (TabButton(new Rect(x + 8 + 3 * tabSpace, row, tabWidth, 30), "EOS", tab == LobbyTab.Eos, tabsEnabled)
                    && tab != LobbyTab.Eos)
                {
                    tab = LobbyTab.Eos;
                    inputError = "";
                    eosLockedRoom = null;
                    eos.Search(name);
                }
#endif
                float bodyY = row + 38;
                switch (tab)
                {
                    case LobbyTab.Matches:
                        DrawMatchesBrowser(x, bodyY, connecting);
                        break;
                    case LobbyTab.Create:
                        DrawCreateRoom(x, bodyY, connecting);
                        break;
                    case LobbyTab.Manual:
                        DrawManualConnect(x, bodyY, connecting);
                        break;
#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
                    case LobbyTab.Eos:
                        DrawEos(x, bodyY, connecting);
                        break;
#endif
                }

                float footerY = y + panelHeight - 40;
                if (connecting && Button(new Rect(x + 278, footerY, 120, 30), L("Cancel", "Cancelar"), true))
                {
                    session.Dispose();
#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
                    eos.End();
#endif
                }
                string feedback = inputError.Length > 0 ? inputError : session?.Status ?? "";
#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
                if (tab == LobbyTab.Eos && inputError.Length == 0 && !connecting && eos.Status.Length > 0)
                    feedback = eos.Status;
#endif
                Label(new Rect(x + 8, footerY, connecting ? 262 : 390, 30), feedback, labels, Gold);
                return;
            }

            // Connected lobby UI
            bool police = session.Local.police;
            string role = police ? L("Police", "Policial") : L("Criminal", "Criminoso");
            Label(new Rect(x + 8, row - 2, 388, 30),
                $"{role}   ·   {L("Police", "Policiais")} {session.PoliceCount}/{session.PoliceLimit}   ·   {session.HumanCount} {L("players", "jogadores")}",
                labels, Gold);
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
#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
                eos.End();
#endif
                return;
            }
            if (session.NetworkRoundTrip > 0 && session.Chaos == null)
                Label(new Rect(x + 8, row + 134, 386, 21),
                    $"RTT {session.NetworkRoundTrip:0} ms · {session.NetworkBytesPerSecond / 1024f:0.0} KiB/s · "
                    + $"{session.NetworkEntities} {L("entities", "entidades")}", labels, Gold);
            if (session.RoomCode.Length > 0)
            {
                Label(new Rect(x + 8, row + 70, 224, 25), L("ROOM ", "SALA ") + session.RoomCode, labels, Gold);
                if (Button(new Rect(x + 242, row + 69, 156, 28),
                    Time.unscaledTime < copiedUntil ? L("Copied", "Copiado") : L("Copy invite", "Copiar convite"), true))
                {
                    GUIUtility.systemCopyBuffer = session.RoomInvite;
                    copiedUntil = Time.unscaledTime + 2f;
                }
            }
            else if (session.Chaos == null)
                Label(new Rect(x + 8, row + 70, 388, 25), L("WARDROBE", "VESTUÁRIO"), labels, Muted);
            if (session.Chaos != null)
                DrawChaosVoting(x, row + 101f, session.Chaos);
            else for (int i = 0; i < Powers.Length; i++)
            {
                int index = Outfit / Powers[i] % 3;
                float yy = row + 101 + i * 32;
                Label(new Rect(x + 8, yy, 260, 26), OutfitLabel(i, index), labels, Text);
                if (Button(new Rect(x + 280, yy, 54, 30), "‹", !police))
                    Change(i, index, -1);
                if (Button(new Rect(x + 344, yy, 54, 30), "›", !police))
                    Change(i, index, 1);
            }
            if (Button(new Rect(x + 8, row + 272, 184, 40), L("Play", "Jogar"), true))
                play();
            string notice = session.CurrentNotice;
#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
            if (notice.Length == 0 && tab == LobbyTab.Eos)
                notice = eos.Status;
#endif
            Label(new Rect(x + 200, row + 270, 198, 40), notice, labels, Gold);
        }

        private void DrawChaosVoting(float x, float y, CostaSession.ChaosView state)
        {
            if (state.mode == CostaChaosMode.Rounds)
            {
                string title = L("QUICK ROUNDS · ", "RODADAS RÁPIDAS · ") + CostaSession.ChaosChallengeName(state.challenge);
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
                    browser.Poll(ConfiguredRelay, force: true);
                }
            }
            Label(new Rect(x + 8, footerY, 390, 30), inputError, labels, Gold);
        }

#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
        private void DrawEos(float x, float y, bool connecting)
        {
            bool available = !eos.Busy && !connecting;
            if (eosLockedRoom != null)
            {
                Label(new Rect(x + 8, y, 390, 26), eosLockedRoom.Name, labels, Gold);
                joinPassword = Input(new Rect(x + 8, y + 32, 390, 34), joinPassword, 16, 7, TouchScreenKeyboardType.Default);
                if (Button(new Rect(x + 8, y + 74, 190, 32), L("Join with password", "Entrar com senha"), available))
                {
                    var selected = eosLockedRoom;
                    eosLockedRoom = null;
                    JoinEos(selected, joinPassword);
                }
                if (Button(new Rect(x + 208, y + 74, 190, 32), L("Back", "Voltar"), true))
                    eosLockedRoom = null;
                return;
            }

            Label(new Rect(x + 8, y, 190, 22), L("Room name", "Nome da sala"), labels, Muted);
            Label(new Rect(x + 208, y, 190, 22), L("Optional password", "Senha opcional"), labels, Muted);
            roomName = Input(new Rect(x + 8, y + 24, 190, 28), roomName, 32, 6, TouchScreenKeyboardType.Default);
            roomPassword = Input(new Rect(x + 208, y + 24, 190, 28), roomPassword, 16, 8, TouchScreenKeyboardType.Default);
            if (Button(new Rect(x + 8, y + 58, 230, 30), L("Create public EOS room", "Criar sala pública EOS"), available))
            {
                string title = roomName.Trim();
                if (title.Length < 2)
                    inputError = L("Choose a room name.", "Escolha um nome para a sala.");
                else
                {
                    inputError = "";
                    SavePlayerPrefs();
                    string password = roomPassword.Trim();
                    eos.Host(name, title, password.Length > 0,
                        () => connect(name, "", 7777, true, DefaultRelay, title, true, password, CostaChaosMode.Normal));
                }
            }
            if (Button(new Rect(x + 248, y + 58, 150, 30), L("Refresh EOS", "Atualizar EOS"), available))
            {
                inputError = "";
                eos.Search(name);
            }

            const int perPage = 3;
            int pages = Mathf.Max(1, (eos.Rooms.Count + perPage - 1) / perPage);
            eosPage = Mathf.Clamp(eosPage, 0, pages - 1);
            for (int i = 0; i < perPage && eosPage * perPage + i < eos.Rooms.Count; i++)
            {
                var room = eos.Rooms[eosPage * perPage + i];
                float row = y + 94 + i * 38;
                Fill(new Rect(x + 8, row, 390, 34), RowBg);
                Label(new Rect(x + 14, row, 270, 34), room.Name, labels, Text);
                if (!Button(new Rect(x + 290, row + 2, 106, 30),
                    room.Locked ? L("Password", "Com senha") : L("Join", "Entrar"), available))
                    continue;
                if (room.Locked)
                {
                    eosLockedRoom = room;
                    joinPassword = "";
                }
                else
                    JoinEos(room, "");
            }
            if (pages > 1)
            {
                if (Button(new Rect(x + 8, y + 210, 92, 26), "‹", eosPage > 0))
                    eosPage--;
                Label(new Rect(x + 170, y + 210, 74, 26), $"{eosPage + 1} / {pages}", labels, Muted);
                if (Button(new Rect(x + 306, y + 210, 92, 26), "›", eosPage + 1 < pages))
                    eosPage++;
            }
        }

        private void JoinEos(CostaEosRooms.Room room, string password)
        {
            inputError = "";
            SavePlayerPrefs();
            eos.Join(name, room, () =>
                connect(name, room.Code, 0, false, DefaultRelay, room.Name, true, password, CostaChaosMode.Normal));
        }
#endif

        private void DrawMatchesBrowser(float x, float y, bool connecting)
        {
            browser.Poll(ConfiguredRelay);
            browser.GetRooms(discovered);

            Label(new Rect(x + 8, y, 120, 22), L("PLAYER NAME", "SEU NOME"), labels, Muted);
            name = Input(new Rect(x + 118, y - 2, 174, 28), name, 20, 1, TouchScreenKeyboardType.Default);
            if (Button(new Rect(x + 298, y - 2, 100, 28),
                browser.RefreshingInternet ? L("Searching...", "Buscando...") : L("Refresh", "Atualizar"), !connecting))
            {
                browser.Poll(ConfiguredRelay, force: true);
            }

            float listY = y + 36;
            if (pendingLockedRoom != null)
            {
                Fill(new Rect(x + 8, listY, 390, 152), RowBg);
                Label(new Rect(x + 18, listY + 12, 370, 24),
                    L("Password required: ", "Senha necessária: ") + pendingLockedRoom.Name, labels, Gold);
                joinPassword = Input(new Rect(x + 18, listY + 46, 370, 34), joinPassword, 16, 7, TouchScreenKeyboardType.Default);
                if (Button(new Rect(x + 18, listY + 96, 178, 34), L("Join room", "Entrar na sala"), !connecting))
                {
                    var target = pendingLockedRoom;
                    pendingLockedRoom = null;
                    JoinDiscoveredRoom(target, joinPassword);
                }
                if (Button(new Rect(x + 210, listY + 96, 178, 34), L("Back", "Voltar"), true))
                {
                    pendingLockedRoom = null;
                    joinPassword = "";
                }
                return;
            }
            if (discovered.Count == 0)
            {
                Fill(new Rect(x + 8, listY, 390, 168), RowBg);
                Label(new Rect(x + 18, listY + 34, 370, 26),
                    L("No active matches found yet.", "Nenhuma partida ativa encontrada."), labels, Text);
                Label(new Rect(x + 18, listY + 66, 370, 24),
                    L("Scanning Wi-Fi/LAN automatically...", "Procurando salas na rede Wi-Fi/LAN..."), labels, Muted);
                string serverHint = ConfiguredRelay.Length == 0
                    ? L("Tip: Set a Relay Server in Code/IP to browse Internet rooms.", "Dica: Configure um Servidor em Código/IP para salas online.")
                    : browser.InternetStatus == "offline"
                        ? L("Internet lobby server offline. Showing LAN only.", "Servidor online indisponível. Exibindo apenas LAN.")
                        : L("Or create a Public Room so friends can join!", "Ou crie uma Sala Pública para outros entrarem!");
                Label(new Rect(x + 18, listY + 98, 370, 24), serverHint, labels, Gold);
                if (Button(new Rect(x + 18, listY + 128, 172, 30), L("Create public room", "Criar sala pública"), !connecting))
                {
                    tab = LobbyTab.Create;
                    publicRoom = true;
                }
                return;
            }

            int pages = Mathf.Max(1, (discovered.Count + RoomsPerPage - 1) / RoomsPerPage);
            listPage = Mathf.Clamp(listPage, 0, pages - 1);
            int start = listPage * RoomsPerPage;
            int end = Mathf.Min(discovered.Count, start + RoomsPerPage);

            for (int i = start; i < end; i++)
            {
                var room = discovered[i];
                float ry = listY + (i - start) * 48;
                Fill(new Rect(x + 8, ry, 390, 42), RowBg);
                Fill(new Rect(x + 8, ry, 4, 42), room.IsLan ? Turquoise : Gold);
                Label(new Rect(x + 18, ry + 2, 210, 20), (room.Locked ? "[🔒] " : "") + room.Name, labels, Text);
                Label(new Rect(x + 18, ry + 21, 210, 18),
                    $"{room.HostName}  ·  {(room.IsLan ? "LAN" : "NET")}{(room.Locked ? " · " + L("Locked", "Com senha") : "")}", labels, Muted);
                Label(new Rect(x + 236, ry + 10, 62, 22), $"{room.Players}/{room.MaxPlayers}", labels, Gold);
                if (Button(new Rect(x + 306, ry + 6, 84, 30), L("Join", "Entrar"), !connecting))
                {
                    if (room.Locked)
                    {
                        pendingLockedRoom = room;
                        joinPassword = "";
                    }
                    else
                        JoinDiscoveredRoom(room, "");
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
            if (TabButton(new Rect(x + 8, y + 141, 190, 27), L("Public (listed)", "Pública (na lista)"), publicRoom, !connecting))
                publicRoom = true;
            if (TabButton(new Rect(x + 208, y + 141, 190, 27), L("Private (code)", "Privada (código)"), !publicRoom, !connecting))
                publicRoom = false;

            if (TabButton(new Rect(x + 8, y + 172, 190, 27), L("Local Wi-Fi (LAN)", "Rede Local (LAN)"), !internet, !connecting))
                internet = false;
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
                        string clipboard = (GUIUtility.systemCopyBuffer ?? "").Trim();
                        if (clipboard.Length <= 270)
                            invite = clipboard;
                        inputError = "";
                    }
                }
                if (Button(new Rect(x + 8, y + 114, 390, 36),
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
                if (Button(new Rect(x + 8, y + 110, 390, 36), L("Join by IP", "Entrar por IP"), !connecting))
                    StartManualJoin();
            }
        }

        private void JoinDiscoveredRoom(CostaRoomBrowser.RoomEntry room, string pwd)
        {
            inputError = "";
            SavePlayerPrefs();
            if (room.IsLan)
                connect(name, room.Address, room.Port, false, null, room.Name, true, pwd, CostaChaosMode.Normal);
            else
                connect(name, room.Address, 0, false, room.RelayEndpoint, room.Name, true, pwd, CostaChaosMode.Normal);
        }

        private void StartHost()
        {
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
            connect(name, "", number, true, endpoint, roomName, publicRoom, roomPassword, chaosMode);
        }

        private void StartManualJoin()
        {
            inputError = "";
            int.TryParse(port, out int number);
            string address = ip;
            string endpoint = null;
            if (internet)
            {
                if (CostaNorayRoom.TryCode(invite.Trim(), out _))
                {
                    endpoint = CostaNorayRoom.Service;
                    address = invite.Trim();
                }
                else if (!CostaInternetRoom.TryInvite(invite, ConfiguredRelay, out endpoint, out address))
                {
                    inputError = L("Paste a valid room invitation.", "Cole um convite de sala válido.");
                    return;
                }
            }
            SavePlayerPrefs();
            connect(name, address, number, false, endpoint, "", false, joinPassword, CostaChaosMode.Normal);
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
            }
            PlayerPrefs.SetString("CostaRoomName", (roomName ?? "").Trim());
            PlayerPrefs.Save();
        }

        private string Input(Rect rect, string value, int limit, int field, TouchScreenKeyboardType type)
        {
            if (!TouchScreenKeyboard.isSupported)
                return GUI.TextField(rect, value, limit);
            if (CostaUi.Button(rect, value, GUI.skin.textField))
            {
                keyboard = TouchScreenKeyboard.Open(value, type, false, false, false, false, "", limit);
                editing = field;
            }
            return value;
        }

        private void ReadKeyboard()
        {
            if (keyboard == null || keyboard.status == TouchScreenKeyboard.Status.Visible)
                return;
            if (keyboard.status == TouchScreenKeyboard.Status.Done)
            {
                switch (editing)
                {
                    case 1: name = keyboard.text; break;
                    case 2: ip = keyboard.text; break;
                    case 3: port = keyboard.text; break;
                    case 4: relay = keyboard.text; break;
                    case 5: invite = keyboard.text; break;
                    case 6: roomName = keyboard.text; break;
                    case 7: joinPassword = keyboard.text; break;
                    case 8: roomPassword = keyboard.text; break;
                }
            }
            keyboard = null;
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

        private bool Button(Rect area, string value, bool active)
        {
            Fill(area, active ? new Color(0.18f, 0.30f, 0.34f) : new Color(0.10f, 0.15f, 0.18f));
            bool old = GUI.enabled;
            GUI.enabled = old && active;
            buttons.normal.textColor = active ? Text : Muted;
            bool result = CostaUi.Button(area, value, buttons);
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
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
