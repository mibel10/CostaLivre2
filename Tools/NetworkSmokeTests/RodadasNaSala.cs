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

            foreach (var prova in new[] { CostaChaosChallenge.Arena, CostaChaosChallenge.Flag })
            {
                var sala = NovaRodada(prova, 1);
                sala.TickChaos(10f, .05f);
                sala.TickChaos(29.99f, .05f);
                verificar(sala.hostChaos.phase == CostaChaosPhase.Waiting);
                sala.TickChaos(30f, .05f);
                verificar(sala.hostChaos.phase == CostaChaosPhase.Countdown && !sala.NeedsRival);
                sala.TickChaos(34f, .05f);
                verificar(sala.hostChaos.phase == CostaChaosPhase.Playing && sala.CountChaosCars() == 1);
                sala = NovaRodada(prova, 2);
                sala.TickChaos(1f, .05f);
                sala.LeaveChaosRound(sala.peers[1], 2f);
                sala.peers.RemoveAt(1);
                sala.TickChaos(5f, .05f);
                verificar(sala.hostChaos.phase == CostaChaosPhase.Waiting && sala.CountChaosCars() == 0);
                sala.TickChaos(25f, .05f);
                verificar(sala.hostChaos.phase == CostaChaosPhase.Countdown && !sala.NeedsRival);
            }

            for (int modo = 0; modo < 3; ++modo)
            {
                for (int falha = 0; falha < 3; ++falha)
                {
                    var sala = NovaRodada(CostaChaosChallenge.Race, 1, modo: modo);
                    sala.TickChaos(10, .05f);
                    sala.TickChaos(14, .05f);
                    Peer piloto = sala.peers[0];
                    Vehicle carro = sala.hostCars[piloto.ChaosCar];
                    Vector3 local = carro.pos;
                    if (falha == 0) carro.wrecked = true;
                    if (falha == 1) carro.driver = 0;
                    if (falha == 2) carro.driver = 230;
                    sala.TickChaos(14.1f, .05f);
                    verificar(sala.hostChaos.phase == CostaChaosPhase.Results && sala.hostChaos.winner == null);
                    verificar(piloto.ChaosCar == -1 && piloto.Pose.vehicle == -1 && piloto.ChaosScore.eliminated);
                    verificar(falha != 2 || carro.driver == 230 && carro.pos == local);
                }
                VerificarChegadaSemConexao(modo, verificar);
                var rodada = NovaRodada(CostaChaosChallenge.Race, 2, modo: modo);
                rodada.TickChaos(10, .05f);
                rodada.TickChaos(14, .05f);
                Peer unico = rodada.peers[0];
                rodada.LeaveChaosRound(rodada.peers[1], 14.1f);
                rodada.peers.RemoveAt(1);
                float t = 15;
                for (int volta = 0; volta < CostaModosDeCorrida.Voltas(modo); ++volta)
                {
                    foreach (Vector3 alvo in CostaChaosCourse.Checkpoints)
                    {
                        rodada.sceneVehicles[unico.ChaosCar].Root.position = alvo;
                        rodada.TickChaos(t++, .05f);
                    }
                }
                verificar(rodada.hostChaos.phase == CostaChaosPhase.Results && unico.ChaosScore.place == 1);
                verificar(rodada.hostChaos.winner == unico.Pose.name && unico.ChaosScore.tempoMs > 0);
                rodada.TickChaos(t + 10f, .05f);
                verificar(rodada.hostChaos.phase == CostaChaosPhase.Voting && rodada.CountChaosCars() == 0);
            }
        }

        private static void VerificarChegadaSemConexao(int modo, Action<bool> verificar)
        {
            var sala = NovaRodada(CostaChaosChallenge.Race, 2, modo: modo);
            sala.TickChaos(10, .05f);
            sala.TickChaos(14, .05f);
            Peer primeiro = sala.peers[0], segundo = sala.peers[1];
            float agora = 14f;
            void Completar(Peer piloto, float intervalo)
            {
                for (int volta = 0; volta < CostaModosDeCorrida.Voltas(modo); ++volta)
                    foreach (Vector3 alvo in CostaChaosCourse.Checkpoints)
                    {
                        sala.sceneVehicles[piloto.ChaosCar].Root.position = alvo;
                        sala.TickChaos(agora += intervalo, .05f);
                    }
            }
            Completar(primeiro, .2f);
            int tempo = primeiro.ChaosScore.tempoMs;
            verificar(tempo > 0 && primeiro.ChaosScore.place == 1);
            sala.LeaveChaosRound(primeiro, agora);
            sala.peers.Remove(primeiro);
            verificar(primeiro.ChaosCar == -1 && !primeiro.ChaosCompeting);
            Completar(segundo, .4f);
            var placar = sala.hostChaos.scores;
            verificar(sala.hostChaos.phase == CostaChaosPhase.Results && placar.Length == 2);
            var chegada = Array.Find(placar, s => s.id == primeiro.Pose.id);
            verificar(chegada != null && chegada.place == 1 && chegada.tempoMs == tempo);
            verificar(sala.hostChaos.winner == primeiro.Pose.name && segundo.ChaosScore.place == 2);
            sala.TickChaos(agora + 10, .05f);
            verificar(sala.hostChaos.scores.Length == 0);
        }
    }
}
