using System;
using System.Linq;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarHostComPacotePendente()
        {
            using var lab=new Laboratorio(2);
            var par=lab.Par(1);
            var cliente=lab.salas[1];
            // O relógio do host avança durante a pausa, mas o socket pode
            // já ter recebido um quadro válido. A bancada acelera só o prazo.
            System.Threading.Thread.Sleep(25);
            while(par.Wire.Receive(out _)){}
            cliente.Request("ping",18271);
            Verificar(System.Threading.SpinWait.SpinUntil(()=>par.Wire.TemEntradaCompleta,2000),"ping recebido pelo TCP sem tick do host");
            par.LastPacket=lab.Agora-10.1f;
            lab.Passo();
            Verificar(lab.Host.peers.Contains(par)&&par.Wire!=null&&!par.Wire.Closed&&par.LastPacket>=lab.Agora-.1f,
                "host expirou participante com quadro completo aguardando leitura");
            lab.Esperar(()=>par.Snapshot.pong==18271,"ping pendente validado");
            System.Threading.Thread.Sleep(25);
            while(par.Wire.Receive(out _)){}
            par.LastPacket=lab.Agora-10.1f;
            cliente.connection.Send("{\"protocol\":-1,\"type\":\"ping\"}");
            Verificar(System.Threading.SpinWait.SpinUntil(()=>par.Wire.TemEntradaCompleta,2000),"quadro inválido recebido pelo TCP");
            lab.Passo();
            Verificar(!lab.Host.peers.Contains(par),"quadro inválido não permite manter vaga");
        }

        private enum ChegadaTcp { Normal, Senha, Cancela, ExpiraCliente, Retoma, ExpiramDesafios }

        private sealed class ChegadasTcp : IDisposable
        {
            private const string Senha = "laboratorio";
            private readonly Laboratorio l = new(1, senha: Senha);
            private readonly CostaSession[] clientes = new CostaSession[MaxPendingPeers + 1];
            internal CostaSession Host => l.Host;
            internal CostaSession Ultimo => clientes[^1];
            internal int SemAutenticacao => Host.peers.Count(p => !p.Ready);

            internal void Abrir(int indice, string senha = Senha)
            {
                var convidado = clientes[indice] = new CostaSession(new[]
                {
                    new CostaVehicle { Home = new Vector3(-35f, 0f, 39f) }
                });
                PlayerPrefs.jogador = indice + 1;
                convidado.Start("Convidado " + indice, "127.0.0.1", Host.hostedTcpPort,
                    false, publicRoom: false, password: senha);
            }

            internal void PassoDoCliente(int i)
            {
                PlayerPrefs.jogador = i + 1;
                CostaSession s = clientes[i];
                var pose = s.Local is { } a ? new Avatar { revision = a.revision, playing = true,
                    pos = a.pos, yaw = a.yaw, standing = true } : null;
                s.Tick(pose);
            }

            internal void Enfileirar(bool voltar = false, bool errada = false)
            {
                for (int i = 0; i < MaxPendingPeers; ++i) Abrir(i);
                // São sessões normais. Só atrasamos o tick dos clientes, sem
                // forjar respostas nem aumentar o limite do jogo.
                l.Esperar(() => SemAutenticacao == MaxPendingPeers, "oito desafios normais pendentes");
                if (voltar)
                    PassoDoCliente(MaxPendingPeers);
                else
                    Abrir(MaxPendingPeers, errada ? "incorreta" : Senha);
                l.Esperar(() => Host.listener.Pending(), "último TCP na fila do SO");
                l.Passo();
                PassoDoCliente(MaxPendingPeers);
                for (int i = 0; i < 40 && Ultimo.Connecting && Ultimo.connection == null; i++)
                {
                    l.Passo();
                    PassoDoCliente(MaxPendingPeers);
                }
                Verificar(Ultimo.Connecting && Ultimo.connection is { Closed: false } &&
                    !Ultimo.identitySent && Ultimo.Local == null && Host.listener.Pending() &&
                    SemAutenticacao == MaxPendingPeers, "o TCP aguarda sem 'sala cheia' ou outro desafio");
            }

            internal void Esperar(Func<bool> pronto, string mensagem, bool pausarConvidados = false,
                bool pausarUltimo = false)
            {
                for (int i = 0; i < 180; ++i)
                {
                    if (pronto()) return;
                    l.Passo();
                    Verificar(SemAutenticacao <= MaxPendingPeers, "teto de desafios mantido");
                    if (!pausarConvidados)
                        for (int j = 0; j < MaxPendingPeers; ++j)
                            if (clientes[j] != null) PassoDoCliente(j);
                    if (!pausarUltimo && Ultimo != null) PassoDoCliente(MaxPendingPeers);
                }
                throw new InvalidOperationException(mensagem + ": " + Ultimo.Status);
            }

            internal void ExpirarRelogioDoCliente()
            {
                // Relógios independentes em duas máquinas. A pausa local
                // não deve também expirar os clientes já atendidos no host.
                float relogioDoHost = Time.realtimeSinceStartup;
                try
                {
                    Time.realtimeSinceStartup = Ultimo.nextWatchdog + .01f;
                    PassoDoCliente(MaxPendingPeers);
                }
                finally { Time.realtimeSinceStartup = relogioDoHost; }
            }

            public void Dispose()
            {
                foreach (var cliente in clientes) cliente?.Dispose();
                l.Dispose();
            }
        }

        private static void TestarEntradaTcpEmEspera(ChegadaTcp modo)
        {
            using var t = new ChegadasTcp();
            int idAntes = 0;
            string instancia = t.Host.idInstancia;
            if (modo == ChegadaTcp.Retoma)
            {
                t.Abrir(MaxPendingPeers);
                t.Esperar(() => t.Ultimo.Online && t.Ultimo.Local.playing, "primeira entrada");
                idAntes = t.Ultimo.Local.id;
                t.Ultimo.connection.Dispose();
                t.Esperar(() => t.Host.disconnected.Values.Any(x => x.State.Pose.id == idAntes), "vaga reservada", pausarUltimo: true);
            }

            t.Enfileirar(voltar: modo == ChegadaTcp.Retoma, errada: modo == ChegadaTcp.Senha);
            int ultimoId = t.Host.nextIdentity;
            int novasContas = t.Host.criacoesContaSala.Count;
            if (modo == ChegadaTcp.Cancela)
                t.Ultimo.Leave();
            if (modo == ChegadaTcp.ExpiraCliente)
            {
                t.ExpirarRelogioDoCliente();
                Verificar(!t.Ultimo.Connecting && t.Ultimo.connection == null && !t.Ultimo.EmRetomada,
                    "o socket ainda aguardando expira no prazo original");
            }

            if (modo is ChegadaTcp.Normal or ChegadaTcp.Retoma)
            {
                var original = t.Ultimo.connection;
                t.Esperar(() => t.Ultimo.Online && t.Ultimo.Local.playing && t.Host.CountPlayers() == MaxPendingPeers + 2,
                    "jogadores autenticados quando abrem os desafios");
                Verificar(t.Ultimo.connection == original && t.Ultimo.idInstancia == instancia &&
                    (modo == ChegadaTcp.Normal ? t.Ultimo.Local.id > 0 : t.Ultimo.Local.id == idAntes &&
                    !t.Host.disconnected.Values.Any(x => x.State.Pose.id == idAntes)),
                    "mesma conexão puxada da fila, mesma sala e mesma identidade na retomada");
                Verificar(t.Host.peers.Where(p => p.Ready).Select(p => p.ResumeKey).Distinct().Count() == MaxPendingPeers + 2,
                    "nenhuma identidade duplicada");
            }
            else if (modo == ChegadaTcp.ExpiramDesafios)
            {
                t.Esperar(() => t.Ultimo.Online && t.Host.CountPlayers() == 2 && t.SemAutenticacao == 0,
                    "os desafios sem resposta expiram e liberam o próximo", pausarConvidados: true);
                Verificar(t.Ultimo.idInstancia == instancia && t.Host.nextIdentity == ultimoId + 1 &&
                    t.Host.criacoesContaSala.Count == novasContas + 1, "só chegou quem concluiu o desafio no prazo");
            }
            else if (modo == ChegadaTcp.Senha)
            {
                t.Esperar(() => t.Ultimo.PasswordRejected && t.Host.CountPlayers() == MaxPendingPeers + 1,
                    "senha errada recusada normalmente");
                Verificar(!t.Ultimo.Connecting && !t.Ultimo.Online && t.Host.nextIdentity == ultimoId + MaxPendingPeers &&
                    t.Host.criacoesContaSala.Count == novasContas + MaxPendingPeers &&
                    t.Host.falhasSenhaSala.Count == 1, "uma checagem de senha, nenhuma conta do recusado");
            }
            else
            {
                t.Esperar(() => t.Host.CountPlayers() == MaxPendingPeers + 1 && !t.Host.listener.Pending() &&
                    t.SemAutenticacao == 0, "clientes normais depois do fechamento");
                Verificar(!t.Ultimo.Connecting && !t.Ultimo.Online && !t.Ultimo.EmRetomada &&
                    t.Host.nextIdentity == ultimoId + MaxPendingPeers &&
                    t.Host.criacoesContaSala.Count == novasContas + MaxPendingPeers,
                    "sem entrada ou conta fantasma depois do fechamento");
            }
        }

        private static void TestarSalaTcpRealmenteCheia()
        {
            using var l = new Laboratorio(MaxPlayers, entradaEmLotes: true);
            using var extra = new CostaSession(new[] { new CostaVehicle { Home = new Vector3(-35f, 0, 39f) } });
            PlayerPrefs.jogador = MaxPlayers;
            extra.Start("Convidado extra", "127.0.0.1", l.Host.hostedTcpPort, false, publicRoom: false);
            for (int i = 0; i < 180 && (extra.connecting != null || extra.connection != null); ++i)
            {
                l.Passo();
                PlayerPrefs.jogador = MaxPlayers;
                extra.Tick(null);
            }
            Verificar(!extra.Online && !extra.Connecting && !extra.identitySent &&
                extra.Status.Contains("[CL2-28]") && l.Host.CountPlayers() == MaxPlayers &&
                l.Host.peers.All(p => p.Ready) && l.Host.nextIdentity == MaxPlayers, "a lotação verdadeira não admite outro jogador");
        }
    }
}
