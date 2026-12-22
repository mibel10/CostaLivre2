using System;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarRelevancia(RedeKcp rede = null)
        {
            // Até o jogador mais distante continua no roster; cruzar a margem
            // em dois sentidos não é sair nem voltar para a sala.
            using (var l = new Laboratorio(2, rede: rede))
            {
                int localId = rede == null ? 0 : 1, outro = 1 - localId;
                var observador = l.salas[localId];
                l.Posicionar(localId, new Vector3(35f, 0, 2));
                foreach (var (distancia, visivel) in new[] { (170, false), (160, false), (155, true),
                    (168, true), (169, false), (167, false), (154, true) })
                {
                    l.Posicionar(outro, new Vector3(35f - distancia, 0, 2));
                    l.Esperar(() => observador.SquadRoster.Any(a => a.id == l.Id(outro) && a.position.x == 35f - distancia) &&
                        observador.Players.Any(a => a.id == l.Id(outro)) == visivel, "visibilidade a " + distancia);
                    Verificar(observador.HumanCount == 2 && !observador.TryDequeueSaidaDaSala(out _), "presença intacta");
                }
            }

            if (rede != null) return;

            // Sobrecarga sintética: força hash espacial, índices > 32 e o
            // tamanho máximo do transporte sem assumir esta frota no mapa.
            var frota = Enumerable.Range(0, 112).Select(_ => new CostaVehicle()).ToArray();
            using var sala = new CostaSession(frota);
            using var saida = new CostaWire();
            using var canal = new CostaWire();
            var local = new Avatar { id = 1, pos = Vector3.zero, doorCar = 110, name = "João" };
            var piloto = new Avatar { id = 2, pos = Vector3.right * 220f, vehicle = 111, name = "Érica" };
            var par = new Peer { Pose = local, Ready = true, Wire = saida };
            par.Snapshot.id = local.id;
            par.Snapshot.provaCriada = new CostaProvas.Vista { pilotoEmProva = piloto.id };
            sala.active.Add(local);
            sala.active.Add(piloto);
            for (int i = 3; i <= MaxPlayers; i++)
                sala.active.Add(new Avatar { id = i, pos = Vector3.right * (i * 9f), name = "Convidado nº " + i });
            sala.hostCars = frota.Select((_, i) => new Vehicle { pos = Vector3.right * (i + 1f) }).ToArray();
            sala.hostCars[110].pos = Vector3.left * 210f;
            sala.hostCars[111].pos = piloto.pos;
            sala.hostCars[111].driver = piloto.id;
            sala.world.roster = sala.active.Select(a => new RosterEntry { id = a.id, name = a.name, position = a.pos }).ToArray();
            sala.world.vagas = "PONMLKJIHGFEDCBA";
            sala.world.humans = MaxPlayers;
            sala.world.barco = sala.barcoHost;
            var mundo = Encoding.UTF8.GetBytes(JsonUtility.ToJson(sala.world));
            sala.IndexEntities();
            sala.FilterSnapshot(par);
            int semCorte = mundo.Length - 1 + Encoding.UTF8.GetByteCount(JsonUtility.ToJson(par.Snapshot));
            Verificar(semCorte > CostaWire.Limit, "cenário não pressionou o limite");
            sala.EnviarFatia(par, mundo, mundo.Length);
            Verificar(!saida.Closed && saida.TakeOutgoing(out _), "primeira fatia coube");
            sala.EnviarFatia(par, mundo, mundo.Length);
            Verificar(saida.TakeOutgoing(out var pacote) && pacote.Length <= CostaWire.Limit + 4 &&
                canal.ReceiveDatagram(pacote, pacote.Length), "segunda fatia íntegra");
            Verificar(canal.Receive(out string texto), "recebeu o quadro reduzido");
            var quadro = Parse(texto);
            Verificar(!sala.InvalidStateFrame(quadro), "mesmas validações do receptor");
            Verificar(sala.ValidarDadosDaSala(null) == FalhaDeEntrada.Formato, "formato tem motivo próprio");
            var elenco = quadro.roster;
            quadro.roster = null;
            Verificar(sala.ValidarDadosDaSala(quadro) == FalhaDeEntrada.Jogadores, "lista de jogadores tem motivo próprio");
            quadro.roster = elenco;
            var barcoCompleto = quadro.barco;
            quadro.barco = null;
            Verificar(sala.ValidarDadosDaSala(quadro) == FalhaDeEntrada.Embarcacao, "lancha tem motivo próprio");
            quadro.barco = barcoCompleto;
            int[] veiculosCompletos = quadro.vehicleIds;
            quadro.vehicleIds = Array.Empty<int>();
            Verificar(sala.ValidarDadosDaSala(quadro) == FalhaDeEntrada.Veiculos, "frota tem motivo próprio");
            quadro.vehicleIds = veiculosCompletos;
            Verificar(!sala.InvalidStateFrame(quadro), "a classificação não altera os quadros válidos");
            var codigos = Enum.GetValues<FalhaDeEntrada>().Where(f => f != FalhaDeEntrada.Nenhuma).ToArray();
            Verificar(codigos.All(f => MensagemDeEntrada(f).Contains($"[CL2-{(int)f:00}]")),
                "cada motivo tem seu próprio código visível");
            Verificar(quadro.players.Any(a => a.id == 1) && quadro.players.Any(a => a.id == 2) &&
                quadro.players.Any(a => a.id == 3) && quadro.vehicleIds.Contains(0) &&
                quadro.vehicleIds.Contains(110) && quadro.vehicleIds.Contains(111), "local, próximos, piloto e carros obrigatórios");
            Verificar(!quadro.players.Any(a => a.id == MaxPlayers) && !quadro.vehicleIds.Contains(109) &&
                quadro.roster.Length == MaxPlayers, "corte espacial preserva lista completa");
            Verificar(quadro.vagas == sala.world.vagas, "mesmas vagas após o corte espacial");
            VincularVagasVisuais(quadro.roster, quadro.vagas);
            Verificar(quadro.roster.Single(p => p.id == MaxPlayers).visualSlot == 1,
                "jogador fora da fatia ainda tem a vaga do anfitrião");
            Console.WriteLine($"  Fatia sintética com {frota.Length} carros: {semCorte} → {pacote.Length - 4} B, sem framing.");

            // Remover a pressão recupera o carro; a margem de saída vale
            // também no hash. Nenhum delta depende de um frame descartado.
            for (int i = 0; i < 110; i++) sala.hostCars[i].pos = Vector3.left * 300;
            foreach (var (d, ver) in new[] { (154, true), (163, true), (172, false), (160, false), (155, true) })
            {
                sala.hostCars[109].pos = Vector3.left * d;
                sala.IndexEntities();
                sala.EnviarFatia(par, mundo, mundo.Length);
                Verificar(par.Snapshot.vehicleIds.Contains(109) == ver, "margem do hash para o veículo 109");
            }
            Verificar(saida.TakeOutgoing(out var recente) && canal.ReceiveDatagram(recente, recente.Length) &&
                canal.Receive(out var quadroFinal) && Parse(quadroFinal).vehicleIds.Contains(109) &&
                !saida.TakeOutgoing(out _), "apenas o último quadro recuperou o carro");
        }
    }
}
