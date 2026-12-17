using System;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarSaquesNaSala(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            var a = l.salas[1];
            var b = l.salas[2];
            // A origem física é da cena; o registro, o filtro e a coleta são do host.
            l.Host.FonteDeSaqueNoHost = (origem, geracao, posicao) => origem is >= 0 and <= 2 && geracao == 1;
            void Emitir(int origem, int dono)
            {
                var p = l.Par(dono);
                Verificar(l.Host.RegistrarSaqueAutorizado(origem, 1, p.ResumeKey, p.Pose.pos, 10 + origem),
                    "registro da fonte do jogador");
            }
            bool Recebeu(CostaSession s, params int[] origens) =>
                s.SaquesRecebidos.Select(t => t.origem).SequenceEqual(origens) &&
                s.SaquesRecebidos.All(t => t.geracao == 1 && t.token.Length > 0 &&
                    t.dono == null && t.valor == 0 && t.expira == 0);
            Emitir(0, 1);
            Emitir(1, 2);
            Emitir(2, 1);
            l.Esperar(() => Recebeu(a, 0, 2) && Recebeu(b, 1), "saques pessoais e na ordem original");
            string token = a.SaquesRecebidos[1].token;
            Verificar(a.TentarColetarSaqueAutorizado(a.Local.pos), "pedido de coleta");
            l.Esperar(() => Recebeu(a, 2) && Recebeu(b, 1), "remoção da primeira fonte");
            l.Cair(1);
            l.Voltar(1);
            l.Esperar(() => Recebeu(a, 2) && a.SaquesRecebidos[0].token == token &&
                Recebeu(b, 1), "retomada autenticada sem misturar destinatários");
            Verificar(Recebeu(l.Host), "observador sem saques de outros jogadores");
            l.Esperar(() => l.Host.saquesAutorizados.Count == 0 && Recebeu(a) && Recebeu(b),
                "expiração sem ressuscitar saques antigos", 560, .1f);
        }

        private static void TestarVistasDaSala(bool medir)
        {
            using var host = new CostaSession(Array.Empty<CostaVehicle>()) { hostCars = Array.Empty<Vehicle>() };
            Time.realtimeSinceStartup = 15;
            for (int i = 0; i < MaxPlayers; i++)
            {
                var pose = new Avatar { id = i + 1, name = "Pessoa nº " + i, playing = true,
                    pos = new Vector3(i * 23, 0, 0), visualSlot = i + 1, squad = i is 2 or 3 ? 3 : 0 };
                var p = new Peer { Ready = true, Pose = pose, Wire = new CostaWire(), ResumeKey = "perfil" + i };
                p.Snapshot.id = pose.id;
                host.peers.Add(p);
                host.active.Add(pose);
            }
            host.world.humans = MaxPlayers;
            host.world.barco = host.barcoHost;
            host.UpdateRoster();
            host.IndexEntities();
            var mundo = Encoding.UTF8.GetBytes(JsonUtility.ToJson(host.world));
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            int pacotes = 0, bytes = 0;
            void Preparar()
            {
                foreach (var p in host.peers)
                {
                    p.Snapshot.encontro = host.SnapshotEncontro(p, 15);
                    host.WriteParkourRace(p, p.Snapshot, 15);
                    p.Snapshot.cashTokens = host.SaquesPara(p);
                }
            }
            void Conferir()
            {
                Preparar();
                foreach (var p in host.peers)
                {
                    host.EnviarFatia(p, mundo, mundo.Length);
                    Verificar(p.Wire.TakeOutgoing(out var pacote), "fatia enviada");
                    var f = Parse(Encoding.UTF8.GetString(pacote, 4, pacote.Length - 4));
                    Verificar(!host.InvalidStateFrame(f) && f.id == p.Pose.id, "quadro válido do destinatário");
                    Verificar(f.cashTokens.Select(t => t.token).SequenceEqual(host.saquesAutorizados.Values
                        .Where(t => t.dono == p.ResumeKey).Select(t => t.token)), "lista exata por dono");
                    Verificar((f.encontro != null) == (host.encontroHost != null && p.Pose.squad == 3) &&
                        (f.parkourRace != null) == (host.parkourRaces[DueloOrla] != null && p.Pose.id <= 2),
                        "encontro e prova só para os perfis esperados");
                    digest.AppendData(pacote);
                    bytes += pacote.Length;
                    pacotes++;
                }
            }
            void Medir(string nome)
            {
                if (!medir) return;
                const int vezes = 1024;
                for (int i = 0; i < 100; i++) { host.TickParkourRaces(15); Preparar(); }
                var ms = new double[9];
                var memoria = new long[ms.Length];
                for (int j = 0; j < ms.Length; j++)
                {
                    long antes = GC.GetAllocatedBytesForCurrentThread();
                    long start = Stopwatch.GetTimestamp();
                    for (int i = 0; i < vezes; i++) { host.TickParkourRaces(15); Preparar(); }
                    ms[j] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    memoria[j] = GC.GetAllocatedBytesForCurrentThread() - antes;
                }
                Array.Sort(ms);
                Array.Sort(memoria);
                Console.WriteLine($"  {nome}, {vezes} ciclos × {MaxPlayers} perfis: {memoria[4]} B e {ms[4]:F3} ms.");
            }

            var a = host.peers[0];
            var b = host.peers[1];
            var c = host.peers[2];
            var d = host.peers[3];
            Conferir();
            Medir("Sem atividades");
            host.encontroHost = new Encontro { Id = 1, Grupo = 3, Prazo = 40 };
            host.encontroHost.Lista.Add(new Expositor { chave = c.ResumeKey, nome = c.Pose.name, id = c.Pose.id });
            Copy(host.encontroHost.Lista, ref host.encontroHost.Enviados);
            var prova = host.parkourRaces[DueloOrla] = new ParkourRace(0, 1)
                { Phase = ParkourRacePhase.Results, ResultsUntil = 30, Votos = 1 };
            prova.Racers.Add(new ParkourRacer(a) { Finish = 2, Votou = true });
            prova.Racers.Add(new ParkourRacer(b) { Finish = 2.1f });
            prova.Resultados = prova.Racers.Select(r => new ResultadoProva { nome = r.Peer.Pose.name, tempo = r.Finish }).ToArray();
            for (int i = 0; i < 8; ++i)
            {
                var t = new SaqueAutorizado { origem = i, geracao = 1, dono = host.peers[i % 4].ResumeKey,
                    token = "fonte" + i, ponto = host.peers[i % 4].Pose.pos, expira = 40 };
                host.saquesAutorizados.Add(t.token, t);
            }
            Conferir();
            Medir("Atividades");
            Verificar(a.Snapshot.parkourRace is { votou: true, tiedWinner: true, place: 1 } &&
                b.Snapshot.parkourRace is { votou: false, sharedPlace: true, place: 1 } &&
                a.Snapshot.encontro == null && c.Snapshot.encontro.inscrito && !d.Snapshot.encontro.inscrito,
                "empate e inscrição por perfil");
            // O número de fontes não muda, mas o conteúdo e a participação, sim.
            host.saquesAutorizados.Remove("fonte0");
            host.saquesAutorizados.Add("nova", new SaqueAutorizado { origem = 0, geracao = 2, dono = a.ResumeKey,
                token = "nova", ponto = a.Pose.pos, expira = 60 });
            host.encontroHost = null;
            var nova = host.parkourRaces[DueloOrla] = new ParkourRace(15, 2, revanche: true);
            nova.Racers.Add(new ParkourRacer(a));
            nova.Racers.Add(new ParkourRacer(b));
            Conferir();
            Verificar(c.Snapshot.encontro == null && a.Snapshot.parkourRace is { phase: ParkourRacePhase.Waiting,
                rodada: 2, finish: -1, sharedPlace: false, place: 0, winner: "", resultados: null,
                tiedWinner: false, votou: false, voltando: true, votos: 0 }, "revanche sem estado da prova anterior");
            // Agora só o último item desaparece e depois entra uma nova fonte.
            host.saquesAutorizados.Remove("fonte4");
            Conferir();
            host.saquesAutorizados.Add("extra", new SaqueAutorizado { origem = 4, geracao = 2, dono = a.ResumeKey,
                token = "extra", ponto = a.Pose.pos, expira = 60 });
            Conferir();
            host.parkourRaces[DueloOrla] = null;
            host.saquesAutorizados.Clear();
            Conferir();
            Verificar(a.Snapshot.parkourRace == null, "fim da prova");
            Console.WriteLine($"  {pacotes} quadros, {bytes} B com envelope: {Convert.ToHexString(digest.GetHashAndReset())}");
        }
    }
}
