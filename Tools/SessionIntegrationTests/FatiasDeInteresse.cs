using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // Duas turmas, uma em cada lado da margem de entrada/saída.
        // Usamos a frota contratada pela rede, não a sobrecarga de 112 carros.
        private static void TestarVaivemDaFatia(bool medir)
        {
            var modelos = Enumerable.Range(0, CostaVehicle.NetworkGarageSize).Select(_ => new CostaVehicle()).ToArray();
            using var sala = new CostaSession(modelos) { hostCars = modelos.Select(_ => new Vehicle()).ToArray() };
            int metade = MaxPlayers / 2;
            for (int i = 0; i < MaxPlayers; ++i)
            {
                var pose = new Avatar { id = i + 1, name = "Perfil " + i, visualSlot = i + 1, playing = true };
                var par = new Peer { Pose = pose, Ready = true, Wire = new CostaWire() };
                par.Snapshot.id = pose.id;
                sala.peers.Add(par);
                sala.active.Add(pose);
            }
            sala.world.humans = MaxPlayers;
            sala.world.barco = sala.barcoHost;

            void Mover(int distancia)
            {
                for (int i = 0; i < sala.active.Count; ++i)
                    sala.active[i].pos = new Vector3(i < metade ? 0 : distancia, 0, i % metade);
                for (int i = 0; i < sala.hostCars.Length; ++i)
                    sala.hostCars[i].pos = new Vector3(i < metade ? 0 : distancia, 0, i % metade);
                sala.IndexEntities();
            }
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            int total = 0, bytes = 0;
            foreach (var (distancia, entrou) in new[] { (144, true), (160, true), (170, false),
                (160, false), (152, true), (165, true), (173, false), (150, true) })
            {
                Mover(distancia);
                sala.UpdateRoster();
                var mundo = Encoding.UTF8.GetBytes(JsonUtility.ToJson(sala.world));
                foreach (var p in sala.peers)
                {
                    sala.EnviarFatia(p, mundo, mundo.Length);
                    Verificar(p.Wire.TakeOutgoing(out var pacote), "fatia disponível");
                    var f = Parse(Encoding.UTF8.GetString(pacote, 4, pacote.Length - 4));
                    Verificar(f.id == p.Pose.id && !sala.InvalidStateFrame(f), "fatia válida por perfil");
                    bool MesmoLado(int i) => entrou || (i < metade) == (p.Pose.id <= metade);
                    Verificar(f.players.Select(a => a.id).OrderBy(id => id).SequenceEqual(
                        sala.active.Where(a => MesmoLado(a.id - 1)).Select(a => a.id)), "jogadores da margem");
                    Verificar(f.vehicleIds.SequenceEqual(Enumerable.Range(0, modelos.Length).Where(MesmoLado)) &&
                        f.vehicles.Zip(f.vehicleIds).All(item => item.First.pos == sala.hostCars[item.Second].pos),
                        "veículos e índices da margem");
                    digest.AppendData(pacote);
                    ++total;
                    bytes += pacote.Length;
                }
            }
            Console.WriteLine($"  Fatias: {total} pacotes, {bytes} B, SHA-256 {Convert.ToHexString(digest.GetHashAndReset())}.");
            if (!medir) return;
            int t = 0;
            void Filtrar()
            {
                foreach (var p in sala.peers) sala.FilterSnapshot(p);
            }
            MedirCiclosDeVista("Margem estável", Filtrar);
            MedirCiclosDeVista("Travessia da margem", () =>
            {
                Mover(144 + Math.Abs(32 - (t++ & 63)));
                Filtrar();
            });
        }
    }
}
