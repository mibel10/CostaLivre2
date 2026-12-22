using System;

namespace CostaLivre
{
    internal sealed partial class CostaOnlinePanel
    {
        // O painel e os parsers são os do jogo. Os substitutos a seguir existem
        // só neste executável: relógio, argumentos e sincronização externa de nome.
        private static class DateTimeOffset
        {
            internal static System.DateTimeOffset UtcNow;
        }

        private static class Environment
        {
            internal static string[] Argumentos;
            internal static string[] GetCommandLineArgs() => Argumentos;
        }

        private static class CostaMpsRooms
        {
            internal const string Service = global::CostaLivre.CostaMpsRooms.Service;
            internal const string InvitePrefix = global::CostaLivre.CostaMpsRooms.InvitePrefix;
            internal static bool TryCode(string texto, out string codigo) =>
                global::CostaLivre.CostaMpsRooms.TryCode(texto, out codigo);
            internal static void BeginSyncPlayerName(string nome) { }
        }

        internal static void TestarCentralOnline()
        {
            const long agora = 1_800_000_000_000;
            int protocolo = CostaSession.Protocol;
            void Check(bool ok, string motivo)
            {
                if (!ok) throw new InvalidOperationException(motivo);
            }
            Check(CostaFriends.FreshFriendsRoom("a", "a", protocolo, 3, 16, agora, agora), "presença válida");
            Check(!CostaFriends.FreshFriendsRoom("a", "b", protocolo, 3, 16, agora, agora), "não troca o anfitrião");
            Check(!CostaFriends.FreshFriendsRoom("a", "a", protocolo, 3, 16, agora - 45000, agora), "anúncio antigo expira");
            Check(!CostaFriends.FreshFriendsRoom("a", "a", protocolo, 3, 16, agora + 30001, agora), "data futura exagerada é recusada");
            Check(!CostaFriends.FreshFriendsRoom("a", "a", protocolo, 17, 16, agora, agora), "lotação fora dos limites");
            var lotada = new CostaFriends.VisibleRoom("CL2M-BR4567", "Sala", 16, 16, protocolo, agora + 45000, true);
            Check(lotada.Full && lotada.Locked && lotada.Compatible, "lotação, senha e versão são sinais separados");
            var antiga = new CostaFriends.VisibleRoom("CL2M-BR4567", "Sala", 1, 16, protocolo - 1, agora + 45000, false);
            Check(!antiga.Compatible && !antiga.Full, "versão diferente não é sala lotada");

            var convite = new CostaFriends.RoomInvite { ExpiresUtcMs = agora + 10 };
            Check(convite.ActiveAt(agora) && !convite.ActiveAt(agora + 10), "prazo exato do convite");
            convite.WithdrawnUtcMs = agora;
            Check(!convite.ActiveAt(agora), "retirada não deixa entrar antes do prazo");
            var ledger = new CostaInviteLedger();
            ledger.Record("a", "evento-a", agora, "CL2M-AAAA");
            ledger.Record("b", "evento-b", agora, "CL2M-BBBB");
            var dest = new System.Collections.Generic.List<(string Friend, string Event)>();
            ledger.CopyForRoom("CL2M-AAAA", agora, dest);
            Check(dest.Count == 1 && dest[0] == ("a", "evento-a"), "fechar sala não retira convite de outra");
            ledger.Cancel("a", "evento-a");
            ledger.CopyForRoom("CL2M-AAAA", agora, dest);
            Check(dest.Count == 0, "convite retirado não volta");
            ledger.CopyForRoom("CL2M-BBBB", agora + CostaInviteLedger.LifetimeMs, dest);
            Check(dest.Count == 0, "não retira convite já expirado");

            string alvo = null, transporte = null, senha = null;
            var painel = new CostaOnlinePanel((_, endereco, _, _, relay, _, _, pwd, _, _) =>
            { alvo = endereco; transporte = relay; senha = pwd; }) { name = "Visitante", hasChosenName = true };
            try
            {
                painel.DefinirVisibilidade(false, false);
                Check(!painel.CompartilharSalaAoHospedar, "por convite não divulga para a lista de amigos");
                painel.DefinirVisibilidade(false, true);
                Check(painel.CompartilharSalaAoHospedar && !painel.publicRoom, "visível a amigos continua fora da lista pública");
                painel.DefinirVisibilidade(true, false);
                Check(painel.CompartilharSalaAoHospedar && painel.publicRoom, "pública mantém descoberta");
                painel.tab = LobbyTab.Lan;
                painel.AbrirCriacao();
                Check(!painel.internet && !painel.CompartilharSalaAoHospedar, "criar da aba LAN usa LAN");
                painel.invite = "CL2M-BR4567";
                painel.buscarAte = 12f;
                painel.AbrirCodigo();
                Check(painel.internet && painel.invite == "CL2M-BR4567" && painel.buscarAte == 12f,
                    "mudar de aba não apaga código nem inicia a entrada");
                painel.ConectarComoVisitante(painel.invite, 0, CostaMpsRooms.Service, "Sala", false, "teste");
                Check(alvo == painel.invite && transporte == CostaMpsRooms.Service && senha == "teste" &&
                    painel.buscarAte == 0f && !painel.EncontroDoConvite, "entrada por amigo usa o fluxo comum e não teleporta");
            }
            finally { painel.Release(); }
        }

        internal static void TestarLinksDoLauncher()
        {
            for (int mascara = 0; mascara < 8; mascara++)
            {
                bool perfil = (mascara & 1) != 0, sala = (mascara & 2) != 0, menu = (mascara & 4) != 0;
                if (PodeAceitarConvite(perfil, sala, menu) != (mascara == 1))
                    throw new InvalidOperationException("Convite não pode substituir uma sala ou entrada em andamento.");
            }
            const long agora = 1800000000;
            const string codigo = "CL2M-BR4567";
            const string link = "costalivre2://join/" + codigo;
            const string tag = "v2.0-linux_1";
            int chamadas = 0;
            string alvo = null, servico = null;
            CostaOnlinePanel manual = null;
            bool comEncontro = false;
            manual = new CostaOnlinePanel((_, endereco, _, _, relay, _, _, _, _, _) =>
            {
                chamadas++;
                alvo = endereco;
                servico = relay;
                comEncontro = manual.EncontroDoConvite;
            }) { name = "Visitante", hasChosenName = true };

            void Verificar(bool ok, string motivo)
            {
                if (!ok) throw new InvalidOperationException(motivo);
            }

            DateTimeOffset.UtcNow = System.DateTimeOffset.FromUnixTimeSeconds(agora);
            try
            {
                void Colar(string convite, string esperado = null, string via = CostaMpsRooms.Service, bool encontro = false)
                {
                    int antes = chamadas;
                    manual.invite = convite;
                    manual.StartManualJoin();
                    Verificar(esperado == null
                        ? chamadas == antes && manual.inputError.Length > 0
                        : chamadas == antes + 1 && manual.inputError == "" && alvo == esperado && servico == via && comEncontro == encontro,
                        "validação de convite: " + convite);
                }
                Colar(codigo, codigo);
                Colar("CL2N-local_123", "CL2N-local_123", CostaNorayRoom.Service);
                Colar("https://cl2.example/join/ABCDEF0123", "ABCDEF0123", "https://cl2.example");
                Colar(link);
                Colar(link + "?tag=" + tag + "&until=" + agora);
                Colar(link + "?tag=" + tag + "&until=" + (agora + 3601));
                Colar(link + "?tag=" + tag + "&until=" + (agora + 1), codigo, encontro: true);
                Colar(link + "?until=" + (agora + 3600) + "&tag=" + tag, codigo, encontro: true);
                Colar(link + "?until=" + (agora + 5));
                Colar(link + "?tag=" + tag);
                Colar(link + "?tag=" + tag + "&until=" + (agora + 5) + "&until=0");
                Colar(link + "?tag=v 1&until=" + (agora + 5));
                Colar(link + "?tag=" + tag + "&until=ABC");
                Colar(link + "@?tag=" + tag + "&until=" + (agora + 5));
                Colar(link + "?tag=" + tag + "&until=" + (agora + 5) + "#trecho");
                Colar(link + "?tag=" + tag + "&until=" + (agora + 30), codigo, encontro: true);
                int antes = chamadas;
                DateTimeOffset.UtcNow = DateTimeOffset.UtcNow.AddSeconds(30);
                manual.joinPassword = "senha";
                manual.StartManualJoin();
                Verificar(antes == chamadas && manual.inputError.Length > 0, "nova tentativa perdeu a validade do link colado");
            }
            finally { manual.Release(); }
        }

        internal static void TestarArgumentosDoLauncher()
        {
            const string codigo = "CL2M-ABC123";
            const long agora = 1800000000;
            int chamadas = 0;
            CostaOnlinePanel painel = null;
            painel = new CostaOnlinePanel((_, endereco, _, _, relay, _, _, _, _, _) =>
            {
                if (endereco != codigo || relay != CostaMpsRooms.Service || !painel.EncontroDoConvite)
                    throw new InvalidOperationException("destino do launcher");
                chamadas++;
            }) { name = "Visitante", hasChosenName = true };
            try
            {
                DateTimeOffset.UtcNow = System.DateTimeOffset.FromUnixTimeSeconds(agora);
                bool Abrir(long ate)
                {
                    Environment.Argumentos = new[] { "Jogo", "--cl2-release-tag", "v2.0-beta", "--cl2-join-room",
                        codigo, ate.ToString(System.Globalization.CultureInfo.InvariantCulture) };
                    return painel.LerConviteDoLauncher();
                }
                if (Abrir(agora) || Abrir(agora + 3601) || !Abrir(agora + 30))
                    throw new InvalidOperationException("janela de convite do launcher");
                painel.TentarConviteDoLauncher();
                painel.TentarConviteDoLauncher();
                if (chamadas != 1 || painel.EncontroDoConvite) throw new InvalidOperationException("uma única entrada automática");
                DateTimeOffset.UtcNow = DateTimeOffset.UtcNow.AddSeconds(30);
                painel.joinPassword = "senha";
                painel.StartManualJoin();
                if (chamadas != 1 || painel.inputError.Length == 0)
                    throw new InvalidOperationException("nova tentativa perdeu a validade dos argumentos do launcher");
            }
            finally { painel.Release(); }
        }
    }
}
