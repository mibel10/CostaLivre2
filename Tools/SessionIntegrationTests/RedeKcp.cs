using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using kcp2k;
using UnityEngine;
using Transporte = CostaLivre.CostaNorayRoom;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarProtocolo()
        {
            var pose = new Avatar
            {
                id = 7, revision = 12, playing = true, moving = true, crouched = true,
                yaw = 75.5f, pos = new Vector3(-71.25f, 1f, 28.5f), name = "Perfil local"
            };
            string antigo = JsonUtility.ToJson(new Frame { protocol = Protocol, type = "pose", pose = pose });
            string novo = JsonUtility.ToJson(new QuadroDePose { pose = pose });
            foreach (var json in new[] { antigo, novo })
            {
                var mensagem = Parse(json);
                Verificar(mensagem is { protocol: Protocol, type: "pose" } &&
                    JsonUtility.ToJson(mensagem.pose) == JsonUtility.ToJson(pose), "leitura de pose pelo mesmo protocolo");
            }
            var utf8 = System.Text.Encoding.UTF8;
            Verificar(utf8.GetByteCount(novo) < utf8.GetByteCount(antigo), "pose compacta");
            Console.WriteLine($"  Exemplo em System.Text.Json: {utf8.GetByteCount(antigo)} → {utf8.GetByteCount(novo)} B por pose.");
            var canal = Transporte.CriarCanal((_, _) => { });
            foreach (var (janela, limite) in new[] { (0u, 8), (1u, 8), (8u, 16), (32u, 64), (64u, 64) })
            {
                canal.cwnd = janela;
                Verificar(Transporte.LimiteDaFila(canal) == limite, "pressão da fila KCP");
            }

            // Uma pose no envelope anterior passa pela conexão e pelo mesmo
            // receptor do host. A pose compacta seguinte também chega aos demais.
            using var l = new Laboratorio(3);
            var convidado = l.salas[1];
            convidado.nextPose = l.Agora + 5f;
            for (int i = 0; i < 4; i++) l.Passo();
            convidado.Send(new Frame
            {
                type = "pose",
                pose = new Avatar { revision = convidado.Local.revision, pos = convidado.Local.pos,
                    yaw = convidado.Local.yaw, playing = true, crouched = true, standing = false }
            });
            bool TodosReceberam(bool agachado) => l.salas.All(s =>
                s.Players.Any(p => p.id == l.Id(1) && p.crouched == agachado));
            l.Esperar(() => TodosReceberam(true), "pose no envelope antigo");
            convidado.nextPose = 0;
            l.Esperar(() => TodosReceberam(false), "pose no envelope compacto");

            // A cena plana não reproduz o controlador ou uma aterrissagem.
            // Exercita o voo no envelope real; host, emissor e observador
            // precisam concordar com a altura e a fase, não só com o JSON.
            convidado.nextPose = l.Agora + 12f;
            for (int i = 0; i < 5; i++) l.Passo();
            var origem = convidado.Local.pos;
            float fase = CostaTravessia.Voo(4.4f);
            var salto = new Avatar
            {
                revision = convidado.Local.revision, pos = origem + Vector3.up * .35f,
                yaw = convidado.Local.yaw, playing = true, standing = false, jumpPose = fase
            };
            convidado.connection.EnviarPose(JsonUtility.ToJson(new QuadroDePose { pose = salto }));
            l.Esperar(() => l.salas.All(s => s.Players.Any(p => p.id == l.Id(1) &&
                Math.Abs(p.jumpPose - fase) < .0001f && Math.Abs(p.pos.y - salto.pos.y) < .0001f &&
                !p.standing && p.rollPose < 0f)), "fase compacta do salto recebida nas três pontas");
            Verificar(l.Par(1).AirborneSince >= 0f, "voo reconhecido pelo anfitrião");
        }

        // No caminho KCP, a rede é simulada. Nem DNS, nem controle Noray:
        // a conexão do anfitrião usa loopback, e cada convidado ganha dois
        // CostaWire reais ligados por duas pontas KCP do repositório.
        private sealed class CostaNorayRoom : IDisposable
        {
            internal const string Service = "kcp-em-memoria";
            internal static RedeKcp Rede;
            internal bool Ended { get; private set; }
            internal string Code => "LOCAL";
            internal static bool TryCode(string convite, out string id) => (id = convite) == "LOCAL";
            internal bool TryAccept(out CostaWire wire) => Rede.fila.TryDequeue(out wire);
            internal Task<CostaWire> Connect(bool host, string sala, int porta, CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                if (host) return CostaWire.ConnectTcp(IPAddress.Loopback, porta, token);
                Verificar(sala == Code && Rede != null, "sala KCP de teste");
                return Task.FromResult(Rede.Conectar());
            }
            public void Dispose() => Ended = true;
        }

        private sealed class RedeKcp : IDisposable
        {
            private sealed class Ponta
            {
                internal Kcp canal;
                internal Func<byte[], int, int, int> enviar;
                internal readonly CostaWire wire = new();
                internal int ultimo;
            }

            internal readonly Queue<CostaWire> fila = new();
            private readonly List<Ponta> pontas = new();
            private readonly PriorityQueue<(Ponta destino, byte[] pacote), (int chegada, int ordem)> pendentes = new();
            private readonly byte[] payload = new byte[CostaWire.Limit + 4];
            private readonly System.Random sorteio;
            private readonly int rtt, perda, semente;
            private int agora, fim, enviados, descartados, filaMaxima, entregues;
            internal int maiorEspera;
            internal Func<bool> ReterDatagramas;
            internal int ConexoesCriadas => pontas.Count / 2;
            private long bytesEnviados;

            internal RedeKcp(int rtt, int perda, int semente)
            {
                (this.rtt, this.perda, this.semente) = (rtt, perda, semente);
                sorteio = new System.Random(semente);
            }

            internal CostaWire Conectar()
            {
                var local = new Ponta();
                var remoto = new Ponta();
                Ligar(local, remoto);
                Ligar(remoto, local);
                fila.Enqueue(local.wire);
                return remoto.wire;
            }

            private void Ligar(Ponta a, Ponta b)
            {
                a.ultimo = agora;
                a.canal = Transporte.CriarCanal((bytes, tam) =>
                {
                    Verificar(tam is >= 24 and <= 1200, "MTU KCP");
                    enviados++;
                    bytesEnviados += tam;
                    if (sorteio.Next(100) < perda) { descartados++; return; }
                    int chegada = agora + rtt / 2 + sorteio.Next(-rtt / 10, rtt / 10 + 1);
                    pendentes.Enqueue((b, bytes.AsSpan(0, tam).ToArray()), (chegada, enviados));
                });
                a.enviar = a.canal.Send;
                pontas.Add(a);
            }

            internal void Avancar(float delta)
            {
                bool reteve = ReterDatagramas?.Invoke() == true;
                fim += (int)Math.Round(delta * 1000);
                for (; agora < fim; agora += 12)
                {
                    while (!reteve && pendentes.TryPeek(out var item, out var quando) && quando.chegada <= agora)
                    {
                        pendentes.Dequeue();
                        var destino = item.destino;
                        if (destino.wire.Closed) continue;
                        Verificar(destino.canal.Input(item.pacote, 0, item.pacote.Length) == 0, "entrada KCP");
                        destino.ultimo = agora;
                    }
                    foreach (var p in pontas)
                    {
                        if (p.wire.Closed) continue;
                        var canal = p.canal;
                        if (canal.state < 0 || agora - p.ultimo > 12000 || canal.WaitSnd > 256)
                        {
                            p.wire.Dispose();
                            continue;
                        }
                        int limite = Transporte.LimiteDaFila(canal);
                        for (int i = 0; i < 8 && canal.WaitSnd < limite; i++)
                            if (!p.wire.EnviarDatagrama(p.enviar)) break;
                        Verificar(!p.wire.Closed, "envio KCP");
                        filaMaxima = Math.Max(filaMaxima, canal.WaitSnd);
                        canal.Update((uint)agora);
                        while (canal.PeekSize() > 0)
                        {
                            int n = canal.Receive(payload, payload.Length);
                            Verificar(n > 0 && p.wire.ReceiveDatagram(payload, n), "remontagem KCP");
                            entregues++;
                        }
                    }
                }
            }

            internal void Conferir() => Verificar((perda == 0 ? descartados == 0 : descartados > 0) && entregues > 0,
                "datagramas descartados e quadros entregues pelo KCP");

            public void Dispose()
            {
                Console.WriteLine($"  RTT nominal {rtt} ms, perda {perda}%, semente {semente}: {descartados}/{enviados} datagramas descartados, " +
                    $"{bytesEnviados} B emitidos, {entregues} quadros entregues, até {filaMaxima} segmentos pendentes." +
                    (maiorEspera == 0 ? "" : $" Maior espera de chat: {maiorEspera} ms."));
                foreach (var p in pontas) p.wire.Dispose();
                pontas.Clear();
                fila.Clear();
                pendentes.Clear();
            }
        }

        private static void TestarPrimeiroEstadoAtrasado(RedeKcp rede)
        {
            using var l = new Laboratorio(2, rede: rede);
            l.Cair(1);
            // Após a validação do perfil, uma interrupção temporária atrasa o
            // primeiro estado. O canal ainda está ativo e o servidor já tem a vaga.
            float liberar = 0f;
            rede.ReterDatagramas = () =>
            {
                if (liberar == 0f && l.Host.peers.Any(p => p.Ready && p.Pose.id == l.Id(1)))
                    liberar = l.Agora + 5.25f;
                return l.Agora < liberar;
            };
            l.Voltar(1);
            Verificar(liberar > 0f && l.Agora >= liberar && rede.ConexoesCriadas == 2 && l.retornos[1] == 1,
                "a espera pelo primeiro estado descartou um canal ativo e iniciou outra tentativa");
        }

        private static void TestarGrupo(RedeKcp rede)
        {
            using var l = new Laboratorio(3, rede: rede);
            l.Formar(1, 0, 2);
            var inicio = l.Agora;
            int passos = 0;
            for (int i = 0; i < 12; i++)
            {
                int origem = 1 + (i % 2);
                string mensagem = "Passo " + i;
                float saida = l.Agora;
                l.salas[origem].SendChat(mensagem);
                l.Esperar(() => l.salas.All(s => s.ChatMessages.Any(c => c.Text == mensagem && c.IdDaSala == l.Id(origem))),
                    "mensagem de grupo " + i);
                rede.maiorEspera = Math.Max(rede.maiorEspera, (int)Math.Round((l.Agora - saida) * 1000));
                l.Esperar(() => l.Agora >= inicio + (i + 1) * 6f, "intervalo entre mensagens");
                Verificar(l.salas.All(s => s.Online && s.HumanCount == 3 && s.Local.squad == l.Id(1)), "grupo estável");
                Verificar(l.retornos.Sum() == 0, "queda espontânea");
                passos++;
            }
            foreach (var s in l.salas)
            {
                var textos = s.ChatMessages.Where(c => c.Text.StartsWith("Passo ", StringComparison.Ordinal)).Select(c => c.Text);
                Verificar(textos.SequenceEqual(Enumerable.Range(0, passos).Select(i => "Passo " + i)), "ordem/deduplicação do chat");
            }
        }

        private static void TestarRede(int rtt, int perda, int semente, Action<RedeKcp> roteiro)
        {
            using var rede = new RedeKcp(rtt, perda, semente);
            roteiro(rede);
            rede.Conferir();
        }
    }
}
