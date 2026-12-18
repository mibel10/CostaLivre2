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
