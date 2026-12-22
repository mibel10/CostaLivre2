using System;
using System.Linq;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarVagasVisuais() => TestarVagasVisuais(false);

        private static void TestarVagasVisuais(bool emLotes)
        {
            using var l = new Laboratorio(16, entradaEmLotes: emLotes);
            var vagas = l.salas.Select(s => s.Local.visualSlot).OrderBy(x => x).ToArray();
            Verificar(vagas.SequenceEqual(Enumerable.Range(1, 16)), "16 perfis exclusivos no estado recebido");
            var figurinos = vagas.Select(v => (CostaVagasVisuais.Traje(v - 1), CostaVagasVisuais.Corte(v - 1))).ToArray();
            Verificar(figurinos.Distinct().Count() == 16 && figurinos.All(x => x.Item1 != null && x.Item2 != null),
                "as 16 vagas têm pares distintos de corte e traje");
            Verificar(!figurinos.Any(x => x.Item1 == CostaVagasVisuais.Traje(CostaVagasVisuais.ParceiroLocal)) &&
                CostaVagasVisuais.Corte(-1) == null && CostaVagasVisuais.Traje(99) == null,
                "o traje local é exclusivo e vagas inválidas não acessam o catálogo");
            void ConferirVitrine()
            {
                l.Esperar(() => l.salas.All(s => s.SquadRoster.Length == 16), "lista completa na vitrine");
                foreach (var sala in l.salas)
                    foreach (var entrada in sala.SquadRoster)
                    {
                        var real = l.salas.Single(s => s.Local.id == entrada.id).Local;
                        Verificar(CostaSalaVitrine.BuscarVisual(entrada, Array.Empty<Avatar>(), out var visual)
                            && visual == (real.id, real.outfit, real.police, real.fashion, real.visualSlot),
                            "vitrine de um jogador distante corresponde à sua vaga de jogo");
                    }
            }
            ConferirVitrine();
            var ultimo = l.salas[15];
            int antiga = ultimo.Local.visualSlot, id = ultimo.Local.id;
            ultimo.SuspenderConexao(true);
            ultimo.connection.Dispose();
            ultimo.SuspenderConexao(false);
            l.Esperar(() => l.retornos[15] == 1 && ultimo.Online && ultimo.Local.playing,
                "reconectar o último jogador");
            Verificar(ultimo.Local.visualSlot == antiga && ultimo.Local.id == id &&
                l.Host.peers.Where(p => p.Ready).Select(p => p.Pose.visualSlot).Distinct().Count() == 16,
                "o anfitrião reserva o perfil visual após queda");

            ConferirVitrine();

            // Anfitrião 51 anterior: só avatares próximos têm vaga; um ID reciclado não é uma vaga.
            var antigaLista = new RosterEntry { id = 75, visualRecebido = true, outfit = 0 };
            var vizinho = new Avatar { id = 75, visualSlot = 12 };
            var longe = Array.Empty<Avatar>();
            Verificar(CostaSalaVitrine.BuscarVisual(antigaLista, new[] { vizinho }, out var perto)
                && perto.vaga == 12 && CostaSalaVitrine.BuscarVisual(antigaLista, longe, out var distante)
                && distante.vaga == 0, "usa a vaga próxima sem inventar uma distante");
            var dupla = new[] { antigaLista, new RosterEntry { id = 78 } };
            VincularVagasVisuais(dupla, "PE");
            Verificar(dupla[0].visualSlot == 16 && dupla[1].visualSlot == 5, "ordem original antes da paginação");
            VincularVagasVisuais(dupla, null);
            Verificar(dupla.All(p => p.visualSlot == 0), "lista antiga não herda vagas de uma sala anterior");
            antigaLista.visualRecebido = false;
            vizinho.police = true;
            vizinho.outfit = 52;
            Verificar(CostaSalaVitrine.BuscarVisual(antigaLista, new[] { vizinho }, out var farda)
                && farda == (75, 52, true, 0L, 12) && !CostaSalaVitrine.BuscarVisual(antigaLista, longe, out _),
                "sem visual na lista antiga, depende do avatar próximo");

            var conta = l.Par(0).Account;
            int saldo = conta.cash;
            l.gravacoesRestantes = 0;
            Verificar(!l.Host.ledger.ConcluirUltimoDeposito(conta, 7, out _) &&
                conta.ultimoDepositoPremios == 0 && conta.cash == saldo, "erro de disco não deixa prêmio na memória");
            l.gravacoesRestantes = int.MaxValue;
            Verificar(l.Host.ledger.ConcluirUltimoDeposito(conta, 7, out int premio) && premio == 2700 &&
                conta.cash == saldo + premio && l.Host.ledger.ConcluirUltimoDeposito(conta, 7, out int deNovo) &&
                deNovo == 0, "recibo do assalto impede prêmio dobrado");
            Verificar(l.Host.ledger.ConcluirUltimoDeposito(conta, 8, out int contato) && contato == 650 &&
                l.Host.ledger.ConcluirUltimoDeposito(conta, 8, out int contatoDeNovo) && contatoDeNovo == 0,
                "entrega do livro paga só uma vez");
        }

        private static void TestarRetomadaDaSala()
        {
            Verificar(ProximaTentativa(1, 20, 2) == 3 && ProximaTentativa(1, 20, 3) == 5 &&
                ProximaTentativa(1, 20, 4) == 7 && ProximaTentativa(10, 15, 4) == 12 &&
                ProximaTentativa(14, 15, 4) == 14, "recuo crescente reserva tempo para o handshake");

            Verificar(PermiteRetomadaAutomatica(null) && PermiteRetomadaAutomatica(CostaNorayRoom.Service) &&
                PermiteRetomadaAutomatica(CostaMpsRooms.Service) && !PermiteRetomadaAutomatica("https://relay.local"),
                "rota MPS preserva o host original e eleição fica no relay legado");
            Verificar(!InstanciaDaRetomadaValida(null, 1) &&
                !InstanciaDaRetomadaValida(Guid.Empty.ToString("N"), 1) &&
                !InstanciaDaRetomadaValida(Guid.NewGuid().ToString("N"), 0),
                "retomar exige perfil e identidade de instância, nunca entrada nova");
            using (var l = new Laboratorio(2))
            {
                var s = l.salas[1];
                s.SuspenderConexao(true);
                s.SuspenderConexao(false);
                float limite = s.janelaRetomada;
                Time.realtimeSinceStartup += .4f;
                s.SuspenderConexao(true);
                s.SuspenderConexao(false);
                Verificar(s.janelaRetomada == limite, "perder foco novamente não alonga uma janela aberta");
                s.GuardarAvisoVisual(0);
                for (int i = 1; i <= MaxAvisosLevesPendentes + 5; i++)
                    s.GuardarAvisoVisual(1500 + i);
                s.GuardarAvisoVisual(SideJobPaidNotice);
                Verificar(s.noticeEvents.Count == MaxAvisosLevesPendentes + 1 &&
                    s.avisosLevesPendentes == MaxAvisosLevesPendentes,
                    "limite dos efeitos visuais sem descartar confirmação de pagamento");
                for (int i = 1; i <= MaxAvisosLevesPendentes; i++)
                    Verificar(s.NoticeEvent == 1500 + i, "preserva a ordem dos efeitos aceitos");
                Verificar(s.NoticeEvent == SideJobPaidNotice && s.NoticeEvent == 0 &&
                    s.avisosLevesPendentes == 0, "a confirmação chega e a fila volta ao repouso");
            }

            using (var l = new Laboratorio(2))
            {
                var s = l.salas[1];
                string original = s.idInstancia;
                var rota = s.destinoRetomada.Value;
                // Exercita a seleção MPS sem fazer login ou solicitar sessão no serviço real.
                rota.Relay = CostaMpsRooms.Service;
                s.destinoRetomada = rota;
                s.idInstancia = "";
                s.PrepararRetomadaDeConexao(l.Agora);
                Verificar(s.janelaRetomada == 0f, "sem identidade, não planeja nova entrada MPS");
                s.idInstancia = original;
                s.PrepararRetomadaDeConexao(l.Agora);
                Verificar(s.janelaRetomada == l.Agora + JanelaDeRetomada(internet: true) && !s.EmRetomada,
                    "MPS reserva a janela de internet para a mesma instância");
            }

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
                    s.PodeVoltarMesmaSala && s.ultimoPerfil == 0,
                    "reserva expirada não cria novo personagem automaticamente");
                var painel = new CostaOnlinePanel((_, _, _, _, _, _, _, _, _, _) =>
                    throw new InvalidOperationException("Voltar não deve abrir uma sala escolhida por código"));
                painel.AttachSession(s);
                Verificar(painel.TentarVoltarMesmaSala(), "pedido voluntário volta à mesma instância após expirar a reserva");
                l.AceitarNovaVaga(1);
                l.Esperar(() => s.Online, "nova vaga na sala original", 410);
                Verificar(s.Local.id >= proximo && l.retornos[1] == 0 && s.idInstancia == l.Host.idInstancia,
                    "vaga nova só ao escolher voltar, sem fingir retomada de estado");
                painel.Release();
            }

            using (var l = new Laboratorio(2))
            {
                var s = l.salas[1];
                Interromper(l);
                l.Esperar(() => l.Host.disconnected.Values.Any(d => d.State.Pose.id == l.Id(1)),
                    "anfitrião vivo reservou a vaga do convidado");
                // Só o prazo do convidado expira. Saltar 25 s no relógio comum
                // também derruba a conexão local do anfitrião por inatividade.
                s.janelaRetomada = l.Agora + .10f;
                l.Passo(.15f);
                Verificar(l.Host.Hosting && l.Host.Online, "a sala continua aberta durante a queda do convidado");
                Verificar(!s.EmRetomada && s.destinoRetomada == null && !s.Connecting && !s.Online &&
                    s.PodeVoltarMesmaSala, "timeout encerra o automático e conserva o destino manual");
                int perfil = l.Id(1);
                var salvo = l.Host.disconnected.Values.Single().State;
                int saldo = salvo.Account.cash;
                Verificar(l.Host.ledger.ConcluirUltimoDeposito(salvo.Account, 7, out int pago) && pago > 0,
                    "grava prêmio no anfitrião durante a ausência");
                Verificar(s.VoltarMesmaSala(), "voltar após timeout antes da reserva expirar");
                l.Esperar(() => l.retornos[1] == 1 && s.Online && s.Local.playing, "mesma vaga manual", 410);
                Verificar(s.Local.id == perfil && s.Cash == saldo + pago &&
                    l.Host.ledger.ConcluirUltimoDeposito(l.Par(1).Account, 7, out int repetido) && repetido == 0,
                    "mesmo perfil e saldo, sem pagar de novo ao reconectar");
            }
        }
    }
}
