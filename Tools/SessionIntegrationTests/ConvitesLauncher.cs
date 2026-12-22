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
            for(int campo=0;campo<=10;campo++)
            for(int tamanho=0;tamanho<=24;tamanho++)
            {
                string exemplo=new string('x',tamanho);
                bool campoProtegido=campo is 7 or 8;
                Check(CampoDeSenha(campo)==campoProtegido,"só os campos 7 e 8 são senhas");
                Check(RotuloDeCampo(exemplo,campo)==(campoProtegido?new string('•',Math.Min(16,tamanho)):exemplo),
                    "rótulo não expõe senha e mantém demais campos");
            }
            Check(RotuloDeCampo(null,7)=="","senha vazia");
            Check(CostaFriends.FreshFriendsRoom("a", "a", protocolo, 3, 16, agora, agora), "presença válida");
            Check(!CostaFriends.FreshFriendsRoom("a", "b", protocolo, 3, 16, agora, agora), "não troca o anfitrião");
            Check(!CostaFriends.FreshFriendsRoom("a", "a", protocolo, 3, 16, agora - 45000, agora), "anúncio antigo expira");
            Check(!CostaFriends.FreshFriendsRoom("a", "a", protocolo, 3, 16, agora + 30001, agora), "data futura exagerada é recusada");
            Check(!CostaFriends.FreshFriendsRoom("a", "a", protocolo, 17, 16, agora, agora), "lotação fora dos limites");
            for (int mask = 0; mask < 8; mask++)
            {
                bool ocupado = (mask & 1) != 0, indisponivel = (mask & 2) != 0, temVagas = (mask & 4) != 0;
                Check(CostaFriends.EmPartidaComPresenca(ocupado, 1, temVagas ? 0 : -1, "Em partida", indisponivel)
                    == (ocupado && temVagas && !indisponivel), "sala expirada não aparece em Amigos em partida");
                Check(CostaFriends.EmPartidaComPresenca(ocupado, 0, -1, temVagas ? "Explorando" : "Busy", indisponivel)
                    == (ocupado && temVagas && !indisponivel), "presença legada, sem confundir ocupado com partida");
            }
            var pausa = CostaFriends.PresencaSemSala(true);
            var retorno = CostaFriends.PresencaSemSala(false);
            Check(pausa.Disponibilidade == Unity.Services.Friends.Models.Availability.Away &&
                pausa.Atividade == "" && pausa.Vagas == -1, "suspensão não anuncia partida");
            Check(retorno.Disponibilidade == Unity.Services.Friends.Models.Availability.Online &&
                retorno.Atividade == "Menu" && retorno.Vagas == -1, "retorno ao menu sem vagas fantasmas");
            for(int vagas=-1;vagas<=18;vagas++)
            for(int jogadores=-1;jogadores<=18;jogadores++)
            for(int flags=0;flags<8;flags++)
            {
                bool comp=(flags&1)!=0,fresco=(flags&2)!=0,comSenha=(flags&4)!=0;
                var salaTeste=new CostaFriends.VisibleRoom("CL2M-BR4567","Sala",jogadores,vagas,
                    comp?protocolo:protocolo+1,fresco?agora+1:agora,comSenha);
                Check(salaTeste.TemVagas(agora)==(comp&&fresco&&vagas>=2&&vagas<=CostaSession.MaxPlayers&&jogadores>0&&jogadores<vagas),
                    "filtro vagas não esconde sala com senha nem oferece sala sem vaga/versão vencida");
            }
            var lotada = new CostaFriends.VisibleRoom("CL2M-BR4567", "Sala", 16, 16, protocolo, agora + 45000, true);
            Check(lotada.Full && lotada.Locked && lotada.Compatible, "lotação, senha e versão são sinais separados");
            var antiga = new CostaFriends.VisibleRoom("CL2M-BR4567", "Sala", 1, 16, protocolo - 1, agora + 45000, false);
            Check(!antiga.Compatible && !antiga.Full, "versão diferente não é sala lotada");

            Check(PreviaAmigo(lotada.Code, default) == EstadoPreviaAmigo.Fechada, "amigo não anuncia mais");
            Check(PreviaAmigo("CL2M-OUTRA", lotada) == EstadoPreviaAmigo.Mudou, "não entra noutra sala sem escolher");
            Check(PreviaAmigo(lotada.Code, lotada) == EstadoPreviaAmigo.Cheia, "lotação atual");
            Check(PreviaAmigo(antiga.Code, antiga) == EstadoPreviaAmigo.Versao, "protocolo atual");
            var livre = new CostaFriends.VisibleRoom(lotada.Code, "Sala", 1, 16, protocolo, agora + 45000, true);
            Check(PreviaAmigo(livre.Code, livre) == EstadoPreviaAmigo.Liberada, "senha não equivale à incompatibilidade");
            foreach(var estado in Enum.GetValues<EstadoPreviaAmigo>())
            {
                string texto = MotivoPreviaAmigo(estado, true);
                Check(!string.IsNullOrWhiteSpace(texto), "motivo localizado");
            }

            Check(LerConviteDaArea(() => " CL2M-BR4567 ", out string colado) == ColagemConvite.Aceita &&
                colado=="CL2M-BR4567", "colagem normal");
            Check(LerConviteDaArea(() => " ", out colado) == ColagemConvite.Vazia && colado=="", "área vazia preserva entrada");
            Check(LerConviteDaArea(() => new string('x',271), out colado) == ColagemConvite.Longa, "texto excedente não substitui código");
            Check(LerConviteDaArea(() => throw new NotSupportedException(), out _) == ColagemConvite.Indisponivel, "plataforma sem área");
            string area = "";
            Check(CopiarParaArea("CL2M-BR4567", v => area=v, () => area), "confirma cópia");
            Check(!CopiarParaArea("novo", _ => { }, () => area), "não confirma cópia ignorada");
            Check(!CopiarParaArea("novo", _ => throw new NotSupportedException(), () => area), "falha não quebra menu");
            Check(!CopiarParaArea("", _ => throw new Exception("não escreve vazio"), () => area), "não apaga conteúdo da área");
            Check(CopiarParaArea("CL2-03\nProtocolo", v => area=v.Replace("\n","\r\n"), () => area), "aceita apenas normalização de quebras do SO");
            Check(!CopiarParaArea("CL2-03\nProtocolo", v => area=v.Replace("03","04"), () => area), "copiar outro diagnóstico falha");
            Check(CopiarParaArea(@"C:\Benchmarks\saida.json",v=>area=v,()=>area), "caminho do benchmark é copiável");
            Check(!CopiarParaArea(@"C:\Benchmarks\novo.json",_=>{},()=>area), "arquivo novo não herda cópia anterior");
            Check(!CopiarParaArea("relatório de voz",_=>throw new NotSupportedException(),()=>area), "clipboard indisponível não quebra denúncia local");


            var favoritos = new CostaFavoritosAmigos();
            for(int i=0;i<CostaFavoritosAmigos.Limite;i++)
                Check(favoritos.Alternar("amigo_"+i), "favorito local válido");
            Check(!favoritos.Alternar("excedente") && !favoritos.Alternar("surpresa;id"), "cap e separador protegidos");
            string guardado = favoritos.Serializar();
            favoritos.Carregar("");
            Check(!favoritos.Tem("amigo_0"), "perfil vazio não herda favoritos");
            favoritos.Carregar(guardado);
            Check(favoritos.Tem("amigo_0") && favoritos.Tem("amigo_31") && favoritos.Serializar()==guardado, "reabre lista");
            Check(favoritos.Alternar("amigo_0")&&!favoritos.Tem("amigo_0")&&favoritos.Alternar("excedente"),"remove só favorito");
            Check(CostaFavoritosAmigos.Chave("perfil-a")!=CostaFavoritosAmigos.Chave("perfil-b") &&
                CostaFavoritosAmigos.Chave("perfil-a")==CostaFavoritosAmigos.Chave("perfil-a") &&
                !CostaFavoritosAmigos.Chave("perfil-a").Contains("perfil-a") && CostaFavoritosAmigos.Chave("")==null,
                "isola chave por conta");
            Check(CostaFavoritosAmigos.TrocaDePerfil("perfil-a","perfil-b") &&
                CostaFavoritosAmigos.TrocaDePerfil("perfil-a","") &&
                !CostaFavoritosAmigos.TrocaDePerfil("perfil-a","perfil-a") &&
                !CostaFavoritosAmigos.TrocaDePerfil(null,"perfil-a"), "limpa somente dados de um perfil anterior");
            Check(CostaFavoritosAmigos.Mensagem(true,true,true).Contains("sessão") &&
                CostaFavoritosAmigos.Mensagem(true,true,false).Contains("session") &&
                !CostaFavoritosAmigos.Mensagem(false,true,true).Contains("sessão"), "não promete persistência bloqueada");
            Check(CostaFavoritosAmigos.MostrarMensagem(2f,4.5f) &&
                CostaFavoritosAmigos.MostrarMensagem(4.49f,4.5f) &&
                !CostaFavoritosAmigos.MostrarMensagem(4.5f,4.5f) &&
                !CostaFavoritosAmigos.MostrarMensagem(1.99f,4.5f) &&
                !CostaFavoritosAmigos.MostrarMensagem(float.NaN,4.5f), "aviso expira e não sobrevive relógio reiniciado");
            favoritos.Carregar(new string('a',5000));
            Check(favoritos.Serializar()=="", "entrada inválida limitada");
            var convite = new CostaFriends.RoomInvite { ExpiresUtcMs = agora + 10 };
            Check(convite.ActiveAt(agora) && !convite.ActiveAt(agora + 10), "prazo exato do convite");
            convite.WithdrawnUtcMs = agora;
            Check(!convite.ActiveAt(agora), "retirada não deixa entrar antes do prazo");
            var ledger = new CostaInviteLedger();
            ledger.IniciarEnvio("atrasado","CL2M-AAAA");
            ledger.MarcarSalaFechada("CL2M-BBBB");
            Check(ledger.ConcluirEnvio("atrasado",out bool fechada)&&!fechada,"fechar outra sala não cancela envio pendente");
            ledger.IniciarEnvio("atrasado2","CL2M-AAAA");
            ledger.MarcarSalaFechada("CL2M-AAAA");
            Check(!ledger.ConcluirEnvio("evento-antigo",out _),"resultado antigo não consome envio atual");
            Check(ledger.ConcluirEnvio("atrasado2",out fechada)&&fechada,"convite confirmou depois da sala fechada");
            ledger.IniciarEnvio("conta-anterior","CL2M-AAAA");ledger.Clear();
            Check(!ledger.ConcluirEnvio("conta-anterior",out _),"trocar conta invalida envio pendente");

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
