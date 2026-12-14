using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static CostaSession NovaRodada(CostaChaosChallenge prova, int pilotos, int rodada = 1,
            int modo = CostaModosDeCorrida.Sprint)
        {
            var sala = new CostaSession();
            sala.StartChaos(CostaChaosMode.Rounds, CostaChaosRule.None);
            sala.hostChaos.rule = CostaChaosRule.LowGravity;
            sala.hostChaos.phase = CostaChaosPhase.Waiting;
            sala.hostChaos.challenge = prova;
            sala.hostChaos.modoCorrida = modo;
            sala.hostChaos.round = rodada;
            for (int i = 0; i < pilotos; ++i)
                sala.peers.Add(new Peer { Pose = new Avatar { id = 10 + i, name = "Piloto " + i } });
            return sala;
        }

        internal static void TestarRodadas(Action<bool> verificar)
        {
            foreach (var prova in new[] { CostaChaosChallenge.Race, CostaChaosChallenge.Arena, CostaChaosChallenge.Flag })
            for (int rodada = 1; rodada <= 17; ++rodada)
            {
                var sala = NovaRodada(prova, MaxPlayers, rodada);
                void ConferirVagas()
                {
                    verificar(sala.CountChaosCars() == MaxPlayers);
                    for (int i = 0; i < MaxPlayers; ++i)
                    {
                        Peer p = sala.peers[i];
                        verificar(p.ChaosCar >= 0 && p.Pose.vehicle == p.ChaosCar);
                        verificar(sala.hostCars[p.ChaosCar].driver == p.Pose.id);
                        Vector3 pos = p.Pose.pos - CostaChaosCourse.Origin;
                        verificar(Mathf.Abs(pos.z) <= CostaChaosCourse.HalfLength - 3 && Mathf.Abs(pos.x) <= CostaChaosCourse.HalfWidth - 3);
                        for (int j = 0; j < i; ++j)
                        {
                            Peer outro = sala.peers[j];
                            verificar(p.ChaosCar != outro.ChaosCar);
                            verificar((p.Pose.pos - outro.Pose.pos).sqrMagnitude > 4f * 4f);
                        }
                    }
                }
                sala.TickChaos(10, .05f);
                verificar(sala.hostChaos.phase == CostaChaosPhase.Countdown);
                ConferirVagas();
                int trocado = (rodada - 1) % MaxPlayers;
                sala.LeaveChaosRound(sala.peers[trocado], 11f);
                sala.peers.RemoveAt(trocado);
                sala.peers.Add(new Peer { Pose = new Avatar { id = 99, name = "Substituto" } });
                sala.TickChaos(11.1f, .05f);
                ConferirVagas();
                sala.TickChaos(14f, .05f);
                verificar(sala.hostChaos.phase == CostaChaosPhase.Playing);
            }
        }
    }
}
