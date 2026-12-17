using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using static CostaLivre.CostaHeistPlan;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarVistasDoPlano(bool medir)
        {
            using var host = new CostaSession(new[] { new CostaVehicle(), new CostaVehicle() })
                { proximoCreditoDoGolpe = 100, hostCars = new Vehicle[2] };
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            for (int i = 0; i < MaxPlayers; ++i)
                host.peers.Add(new Peer { Ready = true, Wire = new CostaWire(), Account = new CostaLedger.Account(),
                    ResumeKey = "carteira-exclusiva-" + i,
                    Pose = new Avatar { id = i + 1, squad = i / 4 + 1, name = "Pessoa " + i, playing = true,
                        health = 100, seat = -1, lift = -1, vehicle = -1, pos = new Vector3(i * 5, 0, 20) } });

            void Observar()
            {
                host.AtualizarPlanosDeGolpe(15);
                foreach (var p in host.peers)
                    p.Snapshot.golpe = host.VistaGolpe(p, 15);
            }
            void Conferir()
            {
                Observar();
                foreach (var p in host.peers)
                {
                    var run = host.golpes[p.Pose.squad];
                    var vista = p.Snapshot.golpe;
                    var avulsa = VistaDoPlano(run, p.ResumeKey, 0, p.Account.heists);
                    Verificar(avulsa.plano == run && avulsa != vista, "vista local independente");
                    avulsa.plano = run.ParaParticipantes();
                    string json = JsonUtility.ToJson(vista);
                    Verificar(vista.membro == run.Indice(p.ResumeKey) && vista.plano.VistaValida(vista.membro, vista.equipe) &&
                        !json.Contains("carteira-exclusiva-") && json == JsonUtility.ToJson(avulsa),
                        "alias de equipe, sem chaves de carteira nem vista de outro perfil");
                    digest.AppendData(Encoding.UTF8.GetBytes(json));
                }
            }

            if (medir)
            {
                var pose = new Frame { type = "pose", protocol = Protocol };
                var roupa = new Frame { type = "outfit", protocol = Protocol, index = 1 };
                MedirCiclosDeVista("Filtro de PIT em pose", () =>
                {
                    foreach (var p in host.peers)
                    {
                        pose.pose = p.Pose;
                        Verificar(!host.ComandoDePit(p, pose, 15), "pose não é PIT");
                    }
                });
                MedirCiclosDeVista("Filtro de encontro em troca de roupa", () =>
                {
                    foreach (var p in host.peers)
                        Verificar(!host.ComandoEncontro(p, roupa, 15), "troca de roupa não é encontro");
                });
            }
            foreach (var grupo in host.peers.GroupBy(p => p.Pose.squad))
            {
                var run = CostaHeistRun.Criar("sala", false, grupo.Key - 1,
                    grupo.Select(p => p.ResumeKey).ToArray(), grupo.Select(p => p.Pose.name).ToArray());
                run.id = "plano-" + grupo.Key;
                host.golpes.Add(grupo.Key, run);
            }
            Conferir();
            if (medir) MedirCiclosDeVista("Observação e vistas de quatro equipes", Observar);
            foreach (var run in host.golpes.Values)
                Verificar(run.Agir(run.membros[1].chave, run.revisao, Acao.Pronto, 0, 15), "mudança de revisão");
            Conferir();
            host.golpes.Clear();
            Observar();
            Verificar(host.peers.All(p => p.Snapshot.golpe == null), "sem participantes, sem plano anterior");

            var viatura = host.peers[0];
            var alvo = host.peers[3];
            viatura.Pose.police = true;
            viatura.Pose.vehicle = 0;
            alvo.Pose.vehicle = 1;
            alvo.Pose.wantedLevel = 2;
            host.hostCars[0] = new Vehicle { speed = 15, driver = viatura.Pose.id, pos = alvo.Pose.pos + Vector3.right };
            host.hostCars[1] = new Vehicle { speed = 13, driver = alvo.Pose.id, pos = alvo.Pose.pos };
            viatura.Pose.pos = host.hostCars[0].pos;
            var pedido = new Frame { type = "pit_pedido", protocol = Protocol, id = alvo.Pose.id };
            host.Handle(viatura, pedido, 15);
            host.Handle(viatura, pedido, 16);
            foreach (var p in host.peers)
            {
                int impulsos = 0;
                while (p.Wire.TakeOutgoing(out var pacote))
                {
                    if (Parse(Encoding.UTF8.GetString(pacote, 4, pacote.Length - 4)).type == "pit") ++impulsos;
                    digest.AppendData(pacote);
                }
                Verificar(impulsos == (p == alvo ? 1 : 0), "destinatário e intervalo do impulso");
            }
            host.encontroHost = new Encontro { Id = 7, Prazo = 80 };
            var inscricao = new Frame { type = "meet_enter", protocol = Protocol, index = 7 };
            void Inscrever(Peer p, int carro)
            {
                p.Pose.pos = CostaBuildTuning.CityWorkshop;
                p.Pose.vehicle = carro;
                p.Account.ownedVehicles |= 1 << carro;
                host.hostCars[carro] = new Vehicle { pos = p.Pose.pos, driver = p.Pose.id };
                host.ComandoEncontro(p, inscricao, 30);
            }
            var a = host.peers[5];
            var b = host.peers[6];
            Inscrever(a, 0);
            Inscrever(a, 1);
            Inscrever(b, 0);
            Verificar(host.encontroHost.Lista.Count == 1 && host.SnapshotEncontro(a, 30).inscrito &&
                !host.SnapshotEncontro(b, 30).inscrito, "cada perfil e cada carro só entram uma vez");
            Inscrever(b, 1);
            Verificar(host.encontroHost.Lista.Count == 2 && host.SnapshotEncontro(b, 30).inscrito,
                "segundo perfil em outro carro");
            digest.AppendData(Encoding.UTF8.GetBytes(JsonUtility.ToJson(host.SnapshotEncontro(b, 30))));
            Console.WriteLine($"  Vistas de equipe, PIT e encontro: {Convert.ToHexString(digest.GetHashAndReset())}");
        }
    }
}
