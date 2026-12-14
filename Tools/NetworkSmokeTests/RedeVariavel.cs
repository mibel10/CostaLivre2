using System;
using System.Collections.Generic;
using System.Text.Json;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private sealed class QuadroDeCorrida
        {
            public int quadro { get; set; }
            public ChaosView chaos { get; set; }
        }

        // Relógio e trajeto injetados; transporte de datagramas, fila de
        // snapshots, comandos, filtros de ordem e decisões do host são reais.
        // Não mede o tempo de rede nem reproduz a física de uma partida Unity.
        internal static void TestarRedeVariavel(Action<bool> verificar)
        {
            int enviados = 0, descartados = 0, copias = 0, obsoletos = 0, corridas = 0;
            var json = new JsonSerializerOptions { IncludeFields = true };
            foreach (int ping in new[] { 30, 60, 100, 150, 250 })
            foreach (int perda in new[] { 1, 3, 5, 10 })
            {
                int modo = corridas++ % 3;
                var sorteio = new Random(17 * ping + perda);
                using var origem = new CostaWire();
                using var destino = new CostaWire();
                var host = NovaRodada(CostaChaosChallenge.Race, 2, modo: modo);
                var cliente = new CostaSession { saida = destino };
                Peer piloto = host.peers[0], rival = host.peers[1];
                host.TickChaos(0, .05f);
                host.TickChaos(4, .05f);
                verificar(host.hostChaos.phase == CostaChaosPhase.Playing);
                var caminho = new PriorityQueue<(bool estado, byte[] dados), float>();
                var ordem = new CostaQuadrosDaSessao();
                int ultimo = 0, comandos = 0, perdidos = 0;
                void Entregar(float ate)
                {
                    while (caminho.TryPeek(out _, out float chegada) && chegada <= ate)
                    {
                        var item = caminho.Dequeue();
                        var fio = item.estado ? destino : origem;
                        verificar(fio.ReceiveDatagram(item.dados, item.dados.Length));
                        verificar(fio.Receive(out string texto));
                        if (!item.estado)
                        {
                            var comando = JsonSerializer.Deserialize<Frame>(texto, json);
                            verificar(host.HandleChaos(piloto, comando, chegada));
                            if (host.hostChaos.phase == CostaChaosPhase.Playing)
                            {
                                verificar(piloto.ChaosDriveAt == chegada && piloto.ChaosDrive.y == 1);
                                comandos++;
                            }
                            continue;
                        }
                        var estado = JsonSerializer.Deserialize<QuadroDeCorrida>(texto, json);
                        bool aceito = ordem.Aceitar(estado.quadro, chegada);
                        verificar(aceito == (estado.quadro > ultimo));
                        if (!aceito)
                        {
                            obsoletos++;
                            continue;
                        }
                        ultimo = estado.quadro;
                        cliente.ReadChaos(estado.chaos);
                        verificar(cliente.Chaos != null && cliente.Chaos.modoCorrida == modo);
                        verificar(cliente.Chaos.scores.Length == (ultimo < 50 ? 2 : 1));
                        verificar(cliente.Chaos.scores[0].id == piloto.Pose.id);
                        verificar(ordem.AtrasoVisual is >= .12f and <= .24f);
                    }
                }

                float Atraso() => ping / 2000f + (float)sorteio.NextDouble() * .20f;
                for (int i = 1; i <= 200; ++i)
                {
                    float t = 4f + i * .083f;
                    Entregar(t);
                    if (i == 50)
                    {
                        host.LeaveChaosRound(rival, t);
                        host.peers.Remove(rival);
                    }
                    if (i == 75)
                    {
                        rival = new Peer { Pose = new Avatar { id = rival.Pose.id, name = rival.Pose.name } };
                        host.peers.Add(rival);
                    }
                    if (i >= 105 && (i - 105) % 7 == 0 && piloto.ChaosScore.place == 0)
                    {
                        Vector3 alvo = CostaChaosCourse.Checkpoints[piloto.ChaosScore.progress];
                        host.sceneVehicles[piloto.ChaosCar].Root.position = alvo;
                    }
                    host.TickChaos(t, .083f);
                    if (i >= 75) verificar(rival.ChaosCar == -1 && !rival.ChaosCompeting);
                    cliente.SendChaosDrive(new Vector2(.125f, 1f), false, false);
                    if (destino.TakeOutgoing(out byte[] comando) && sorteio.Next(100) >= perda)
                        caminho.Enqueue((false, comando), t + Atraso());

                    origem.SendState(JsonSerializer.SerializeToUtf8Bytes(new { quadro = i }),
                        JsonSerializer.Serialize(new { chaos = host.hostChaos }, json));
                    verificar(origem.TakeOutgoing(out byte[] dados));
                    enviados++;
                    // Uma permutação das 200 posições dá a perda exata anunciada.
                    if ((73 * i + ping + perda) % 200 < 2 * perda)
                    {
                        perdidos++;
                        continue;
                    }
                    caminho.Enqueue((true, dados), t + Atraso());
                    if (i % 32 == 0)
                    {
                        caminho.Enqueue((true, dados), t + Atraso());
                        copias++;
                    }
                }
                Entregar(float.PositiveInfinity);
                verificar(perdidos == perda * 2 && ultimo >= 195 && comandos > 60);
                verificar(host.hostChaos.phase == CostaChaosPhase.Results && cliente.Chaos.phase == CostaChaosPhase.Results);
                verificar(cliente.Chaos.scores[0].place == 1 && cliente.Chaos.scores[0].tempoMs > 0);
                verificar(cliente.Chaos.winner == piloto.Pose.name && ordem.TemDados);
                descartados += perdidos;
            }
            verificar(obsoletos > copias);
            Console.WriteLine($"{corridas} corridas: RTT nominal 30/60/100/150/250 ms e perdas 1/3/5/10% simuladas; " +
                $"{enviados} estados, {descartados} descartes induzidos, {copias} cópias, {obsoletos} obsoletos rejeitados.");
        }
    }
}
