using System;
using System.Linq;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarRetomadaDaSala()
        {
            Verificar(ProximaTentativa(1, 20, 2) == 3 && ProximaTentativa(1, 20, 3) == 5 &&
                ProximaTentativa(1, 20, 4) == 7 && ProximaTentativa(10, 15, 4) == 12 &&
                ProximaTentativa(14, 15, 4) == 14, "recuo crescente reserva tempo para o handshake");

            static void Interromper(Laboratorio l)
            {
                var s = l.salas[1];
                s.SuspenderConexao(true);
                s.connection.Dispose();
                s.SuspenderConexao(false);
                l.Passo();
                Verificar(s.EmRetomada && s.tentativasRetomada == 1 && s.connecting != null,
                    "primeira tentativa após suspensão");
                // A conexão TCP se abre, mas perde o transporte antes do desafio.
                s.connecting.WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult().Dispose();
                l.Passo();
                Verificar(s.EmRetomada && !s.Connecting && s.proximaRetomada > l.Agora &&
                    s.perfilRetomada == l.Id(1), "sem segundo socket durante o recuo");
            }
            using (var l = new Laboratorio(2))
            {
                var s = l.salas[1];
                Verificar(Guid.TryParseExact(s.idInstancia, "N", out var id) && id != Guid.Empty &&
                    s.idInstancia == l.Host.idInstancia && s.idInstancia != s.VoiceSession, "partida independente da voz");
                s.AlternarSilencioChat(l.Id(0));
                int saldo = s.Cash;
                Interromper(l);
                var prazo = s.proximaRetomada;
                l.Esperar(() => l.retornos[1] == 1 && s.Online && s.Local.playing, "nova tentativa", 410);
                Verificar(l.Agora >= prazo && !s.EmRetomada && s.Cash == saldo && s.ChatSilenciado(l.Id(0)) &&
                    l.Host.peers.Count(p => p.Ready && p.Pose.id == l.Id(1)) == 1 && !l.Host.disconnected.Any(),
                    "mesma vaga, saldo, silêncio e um só perfil");
                Interromper(l);
                s.Leave();
                for (int i = 0; i < 50; i++) l.Passo(.5f);
                Verificar(!s.EmRetomada && !s.Connecting && !s.Online && !s.ChatSilenciado(l.Id(0)) &&
                    l.retornos[1] == 1 && s.destinoRetomada == null && l.Host.peers.Count(p => p.Ready) == 1,
                    "cancelar não reabre o socket");
            }

            using (var l = new Laboratorio(2))
            {
                var s = l.salas[1];
                Interromper(l);
                l.Host.idInstancia = Guid.NewGuid().ToString("N");
                l.Esperar(() => !s.EmRetomada, "troca de instância", 410);
                Verificar(!s.Online && !s.Connecting && l.retornos[1] == 0 &&
                    s.Status == CostaText.L("Room changed. Select a room again.", "A sala mudou. Escolha uma sala novamente.") &&
                    l.Host.peers.Count(p => p.Ready) == 1, "mesmo endereço agora hospeda outra sala");
            }

            using (var l = new Laboratorio(2))
            {
                var s = l.salas[1];
                int proximo = l.Host.nextIdentity;
                Interromper(l);
                l.Esperar(() => l.Host.disconnected.Count == 1, "reserva do anfitrião");
                string chave = l.Host.disconnected.Keys.Single();
                l.Host.disconnected[chave] = (l.Host.disconnected[chave].State, l.Agora);
                l.Esperar(() => !s.EmRetomada, "reserva expirada", 410);
                Verificar(!s.Online && !s.Connecting && l.retornos[1] == 0 && l.Host.nextIdentity == proximo &&
                    s.Status == CostaText.L("Your seat expired. Join the room again.", "Sua vaga expirou. Entre na sala de novo."),
                    "reserva expirada não cria novo personagem");
            }

            using (var l = new Laboratorio(2))
            {
                var s = l.salas[1];
                Interromper(l);
                l.Passo(25f);
                Verificar(!s.EmRetomada && s.destinoRetomada == null && !s.Connecting && !s.Online,
                    "timeout com relógio avançando durante a espera");
            }
        }
    }
}
