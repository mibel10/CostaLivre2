using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        [Serializable]
        internal sealed class RosterEntry
        {
            public int id;
            public string name;
            public int squad;
            public int liderEsquadrao;
            public bool esquadraoPrivado;
            public Vector3 position;
            public bool playing;
            public bool visualRecebido;
            [NonSerialized] internal int visualSlot;
            public int outfit;
            public bool police;
            public long fashion;
            public int veiculoEmUsoMaisUm;
            public long ajusteEmUso;
        }

        private readonly List<RosterEntry> roster = new(MaxPlayers);
        private RosterEntry[] bankRoster = Array.Empty<RosterEntry>();

        private readonly CostaSaidasDaSala saidasDaSala = new(MaxPlayers);

        internal bool TryDequeueSaidaDaSala(out string nome)
        {
            if (!saidasDaSala.TryNext(out string recebido))
            {
                nome = null;
                return false;
            }
            nome = string.IsNullOrWhiteSpace(recebido)
                ? CostaText.L("A player", "Um jogador") : SafeName(recebido);
            return true;
        }

        private void ObservarSaidasDaSala(Frame frame)
        {
            // This is the full roster from the host. The avatar slice omits
            // distant players and cannot be used to detect departures.
            if (frame.roster == null || frame.roster.Length != frame.humans)
                return;
            saidasDaSala.Begin();
            foreach (RosterEntry entry in frame.roster)
                if (entry == null || !saidasDaSala.Add(entry.id, entry.name))
                    return; // A malformed list can't prove anyone left.
            saidasDaSala.Commit(frame.id, frame.humans);
        }

        private readonly char[] vagasDaSala = new char[MaxPlayers];

        private void UpdateRoster()
        {
            roster.Clear();
            foreach(Peer peer in peers)
                if(peer.Ready)
                {
                    peer.Roster.id=peer.Pose.id;
                    peer.Roster.name=peer.Pose.name;
                    peer.Roster.squad = peer.Pose.squad;
                    peer.Roster.liderEsquadrao = LiderDoEsquadrao(peer.Pose.squad);
                    peer.Roster.esquadraoPrivado = politicasEsquadrao.TryGetValue(peer.Pose.squad, out var politica) && politica.Privado;
                    peer.Roster.position = peer.Pose.pos;
                    peer.Roster.playing = peer.Pose.playing;
                    peer.Roster.visualRecebido = true;
                    vagasDaSala[roster.Count] = (char)('A' + peer.Pose.visualSlot - 1);
                    peer.Roster.outfit = peer.Pose.outfit;
                    peer.Roster.police = peer.Pose.police;
                    peer.Roster.fashion = peer.Pose.fashion;
                    int veiculo = peer.Pose.vehicle;
                    bool dirigindo = veiculo >= 0 && veiculo < hostCars.Length && hostCars[veiculo].driver == peer.Pose.id;
                    peer.Roster.veiculoEmUsoMaisUm = dirigindo ? veiculo + 1 : 0;
                    peer.Roster.ajusteEmUso = dirigindo ? hostCars[veiculo].tune : 0;
                    roster.Add(peer.Roster);
                }
            Copy(roster,ref world.roster);
            // Protocolo 51: extensão opcional, A–P na ordem da lista, antes da
            // paginação. Até 16 caracteres, sem criar outra string a cada quadro.
            if (world.vagas == null || world.vagas.Length != roster.Count ||
                !world.vagas.AsSpan().SequenceEqual(vagasDaSala.AsSpan(0, roster.Count)))
                world.vagas = new string(vagasDaSala, 0, roster.Count);
        }

        private static void VincularVagasVisuais(RosterEntry[] lista, string vagas)
        {
            // Um quadro antigo ou incompleto nunca desloca o traje dos demais.
            bool completo = vagas != null && vagas.Length == lista.Length && vagas.Length <= MaxPlayers;
            int usadas = 0;
            for (int i = 0; completo && i < vagas.Length; i++)
            {
                int indice = vagas[i] - 'A';
                completo = (uint)indice < MaxPlayers && (usadas & (1 << indice)) == 0;
                if (completo) usadas |= 1 << indice;
            }
            for (int i = 0; i < lista.Length; i++)
                lista[i].visualSlot = completo ? vagas[i] - 'A' + 1 : 0;
        }

        internal CostaVehicle ModeloDaGaragem(int indice) =>
            indice >= 0 && indice < sceneVehicles.Length ? sceneVehicles[indice] : null;

        // A vitrine usa os bancos realmente presentes no snapshot, sem
        // prometer reserva: o host continua autorizando a entrada.
        internal bool BancosDaCarona(RosterEntry motorista,out int ocupados,out int capacidade)
        {
            ocupados=capacidade=0;
            if(motorista==null||Cars==null)return false;
            int indice=motorista.veiculoEmUsoMaisUm-1;
            if(!CarRelevant(indice)||indice>=Cars.Length||Cars[indice] is not { } veiculo||
                veiculo.driver!=motorista.id||ModeloDaGaragem(indice) is not { } modelo)return false;
            capacidade=modelo.SeatCount;
            Span<bool> usados=stackalloc bool[4];
            usados.Clear();
            usados[0]=true; // o motorista é confirmado pelo próprio veículo
            foreach(Avatar pose in Players)
                if(pose!=null&&pose.vehicle==indice&&(uint)pose.seatIndex<(uint)capacidade)
                    usados[pose.seatIndex]=true;
            // Táxi da história ou passageiro de profissão apresentado reserva
            // o banco 1, mesmo se o NPC não aparecer na lista de jogadores.
            if(capacidade>1&&veiculo.corrida is { } corrida&&(corrida.historia||CostaSideJobs.IsPassengerJob(corrida.job)))
                usados[1]=true;
            for(int i=0;i<capacidade;i++)if(usados[i])ocupados++;
            return true;
        }

        internal enum EstadoDaCarona { Disponivel,PrepareSe,Distante,EmMovimento,Incendio,Avariado,Lotado,SemMotorista }

        internal EstadoDaCarona SituacaoDaCarona(RosterEntry motorista,out int ocupados,out int capacidade)
        {
            ocupados=capacidade=0;
            if(Local==null||!Local.playing||Local.vehicle>=0||Local.crouched||Local.rollPose>=0||
                Local.health<=0||Local.mergulhando)return EstadoDaCarona.PrepareSe;
            if(motorista==null||motorista.id==Local.id||motorista.veiculoEmUsoMaisUm<=0)
                return EstadoDaCarona.SemMotorista;
            int indice=motorista.veiculoEmUsoMaisUm-1;
            if(!BancosDaCarona(motorista,out ocupados,out capacidade))
                return EstadoDaCarona.Distante;
            Vehicle veiculo=Cars[indice];
            if(veiculo.wrecked)return EstadoDaCarona.Avariado;
            if(veiculo.fuelBurning)return EstadoDaCarona.Incendio;
            if(ocupados>=capacidade)return EstadoDaCarona.Lotado;
            if(!float.IsFinite(veiculo.speed)||Mathf.Abs(veiculo.speed)>=3f||veiculo.corrida?.transicao is > 0f)
                return EstadoDaCarona.EmMovimento;
            if(!( (Local.pos-veiculo.pos).sqrMagnitude <16f))return EstadoDaCarona.Distante;
            return EstadoDaCarona.Disponivel;
        }

        internal bool PodePedirCarona(RosterEntry motorista)=>
            SituacaoDaCarona(motorista,out _,out _)==EstadoDaCarona.Disponivel;

        internal void PedirCarona(RosterEntry motorista)
        {
            if (PodePedirCarona(motorista))
                Send(new Frame { type = "garagem_carona", index = motorista.veiculoEmUsoMaisUm - 1, amount = motorista.id });
        }

        private readonly CostaInterest interest = new();
        private readonly List<(int indice, bool entrou)> nearby = new(32);
        private readonly List<Avatar> relevantPlayers = new(MaxPlayers+1);
        private readonly List<Vehicle> relevantCars = new(16);
        private readonly List<int> relevantIds = new(16);
        private Vehicle[] vehicleCache;
        private CostaCurvaDaFrota[] curvasDaFrota;

        internal bool PoseRemotaDoCarro(int i, out CostaCurvaDaFrota.Amostra pose, out bool cortar)
        {
            pose = default;
            cortar = false;
            if (Hosting || curvasDaFrota == null || !CarRelevant(i) || Cars[i].wrecked)
                return false;
            return curvasDaFrota[i].Apresentar(Time.unscaledTimeAsDouble, AtrasoVisualRemoto, out pose, out cortar);
        }
        private bool[] carPresent;
        private bool[] veiculosVisiveis, idsRecebidos;
        private readonly List<int> marcadosDaFrota = new(64);
        private float lastTrafficSample;
        private int trafficBytes;
        private float nextTrafficReport;
        internal int NetworkEntities { get; private set; }
        internal int NetworkBytesPerSecond { get; private set; }
        private readonly CostaLatenciaSala latencia = new();
        internal float? NetworkRoundTrip => Online && !Hosting ? latencia.Amostra(Time.realtimeSinceStartup) : null;
        internal float? VariacaoDeChegada => Online && !Hosting && quadrosRecebidos.TemDados
            ? quadrosRecebidos.VariacaoMs : null;
        internal float AtrasoVisualRemoto => Hosting ? .12f : quadrosRecebidos.AtrasoVisual;
        internal int IdAnfitriao => Online ? sessionHostId : 0;

        private static void Copy<T>(List<T> source, ref T[] destination)
        {
            if (destination?.Length != source.Count)
                destination = new T[source.Count];
            source.CopyTo(destination);
        }

        // Custos de corpos JSON só são medidos se um destinatário estourar
        // o orçamento. Os demais reutilizam a mesma medida neste tick.
        private readonly int[] custoAvatares = new int[MaxPlayers + 1];
        private int[] custoFrota;

        private void IndexEntities()
        {
            Array.Clear(custoAvatares, 0, custoAvatares.Length);
            if (custoFrota != null) Array.Clear(custoFrota, 0, custoFrota.Length);
            interest.Begin(active.Count+hostCars.Length);
            foreach (Avatar avatar in active) interest.Add(avatar.pos);
            foreach (Vehicle vehicle in hostCars) interest.Add(vehicle.pos);
        }

        private void FilterSnapshot(Peer peer)
        {
            interest.Query(peer.Pose.pos,nearby);
            relevantPlayers.Clear(); relevantCars.Clear(); relevantIds.Clear();
            if (veiculosVisiveis?.Length != hostCars.Length)
            {
                veiculosVisiveis = new bool[hostCars.Length];
                marcadosDaFrota.Clear();
            }
            LimparMarcasDaFrota();
            foreach (var (index, entrou) in nearby)
            {
                if (index < active.Count)
                {
                    Avatar jogador = active[index];
                    if (entrou ||
                        peer.Snapshot.players != null && Array.IndexOf(peer.Snapshot.players, jogador) >= 0)
                        relevantPlayers.Add(jogador);
                }
                else
                {
                    int id = index - active.Count;
                    if (entrou ||
                        peer.Snapshot.vehicleIds != null && Array.BinarySearch(peer.Snapshot.vehicleIds, id) >= 0)
                        IncluirVeiculo(id);
                }
            }
            int piloto = peer.Snapshot.provaCriada?.pilotoEmProva ?? 0;
            if (piloto > 0)
                foreach (Avatar avatar in active)
                    if (avatar.id == piloto && !relevantPlayers.Contains(avatar))
                    {
                        relevantPlayers.Add(avatar);
                        break;
                    }
            IncluirVeiculo(peer.Pose.vehicle);
            IncluirVeiculo(peer.Pose.doorCar);
            foreach (Avatar avatar in relevantPlayers)
            {
                IncluirVeiculo(avatar.vehicle);
                IncluirVeiculo(avatar.doorCar);
            }
            // Cada snapshot substituível contém toda a fatia em ordem de ID.
            // Ordene apenas os candidatos reunidos, não percorra toda a frota por peer.
            marcadosDaFrota.Sort();
            foreach (int id in marcadosDaFrota)
            {
                if (EmCirculacao(id))
                    continue;
                relevantIds.Add(id);
                relevantCars.Add(hostCars[id]);
            }
            CopiarFatia(peer);
        }

        private void CopiarFatia(Peer peer)
        {
            var destino = peer.Snapshot;
            peer.ReservaFatia.jogadores.Copiar(relevantPlayers, ref destino.players);
            peer.ReservaFatia.carros.Copiar(relevantCars, ref destino.vehicles);
            peer.ReservaFatia.ids.Copiar(relevantIds, ref destino.vehicleIds);
        }

        // A entrada/saída de um grupo costuma alternar três comprimentos:
        // todos, alguns na margem e ninguém do grupo. A fila já recebeu bytes,
        // não o vetor. Retemos no máximo dois vetores vazios por campo/peer.
        private struct ReservaDeVetor<T>
        {
            private T[] recente, antiga;

            internal void Copiar(List<T> origem, ref T[] destino)
            {
                if (destino == null || destino.Length != origem.Count)
                    Redimensionar(origem.Count, ref destino);
                origem.CopyTo(destino);
            }

            private void Redimensionar(int tamanho, ref T[] destino)
            {
                var anterior = destino;
                if (recente?.Length == tamanho)
                    destino = recente;
                else
                {
                    destino = antiga?.Length == tamanho ? antiga :
                        tamanho == 0 ? Array.Empty<T>() : new T[tamanho];
                    antiga = recente;
                }
                if (anterior != null) Array.Clear(anterior, 0, anterior.Length);
                recente = anterior;
            }
        }

        private void EnviarFatia(Peer peer, byte[] mundo, int tamanhoComum)
        {
            FilterSnapshot(peer);
            int excesso = peer.Wire.EnviarOuMedirExcesso(mundo, tamanhoComum, JsonUtility.ToJson(peer.Snapshot));
            if (excesso <= 0) return;

            // Não mudar o envelope, fracionar estados nem depender de uma
            // entrega anterior: a fila pode substituir qualquer snapshot.
            while (excesso > 0)
            {
                int poupado = RetirarMaisDistante(peer);
                if (poupado <= 0) break;
                excesso -= poupado;
            }
            CopiarFatia(peer);
            // Caso o núcleo obrigatório sozinho não caiba, preservar a proteção
            // do transporte. Nenhuma mensagem é truncada ou enviada parcialmente.
            peer.Wire.SendState(mundo, tamanhoComum, JsonUtility.ToJson(peer.Snapshot));
        }

        private int RetirarMaisDistante(Peer peer)
        {
            Avatar local = peer.Pose;
            int piloto = peer.Snapshot.provaCriada?.pilotoEmProva ?? 0;
            int pessoa = -1, carro = -1;
            float maior = -1;
            LimparMarcasDaFrota();
            for (int i = 0; i < relevantPlayers.Count; i++)
            {
                Avatar alvo = relevantPlayers[i];
                IncluirVeiculo(alvo.vehicle);
                IncluirVeiculo(alvo.doorCar);
                if (alvo == local || alvo.id == piloto ||
                    local.vehicle >= 0 && alvo.vehicle == local.vehicle) continue;
                float distancia = (alvo.pos - local.pos).sqrMagnitude;
                if (distancia > maior) { maior = distancia; pessoa = i; }
            }
            for (int i = 0; i < relevantIds.Count; i++)
            {
                if (veiculosVisiveis[relevantIds[i]]) continue;
                float distancia = (relevantCars[i].pos - local.pos).sqrMagnitude;
                if (distancia >= maior) { maior = distancia; carro = i; }
            }

            if (carro >= 0)
            {
                int id = relevantIds[carro];
                if (custoFrota?.Length != hostCars.Length) custoFrota = new int[hostCars.Length];
                if (custoFrota[id] == 0)
                    custoFrota[id] = Encoding.UTF8.GetByteCount(JsonUtility.ToJson(relevantCars[carro]));
                relevantCars.RemoveAt(carro);
                relevantIds.RemoveAt(carro);
                int digitos = 1;
                for (int n = id; n >= 10; n /= 10) digitos++;
                return custoFrota[id] + digitos + (relevantIds.Count == 0 ? 0 : 2);
            }
            if (pessoa < 0) return 0;
            int indice = active.IndexOf(relevantPlayers[pessoa]);
            if (custoAvatares[indice] == 0)
                custoAvatares[indice] = Encoding.UTF8.GetByteCount(JsonUtility.ToJson(relevantPlayers[pessoa]));
            relevantPlayers.RemoveAt(pessoa);
            return custoAvatares[indice] + 1; // inclui a vírgula; o avatar local permanece.
        }

        private void LimparMarcasDaFrota()
        {
            foreach (int id in marcadosDaFrota)
                veiculosVisiveis[id] = false;
            marcadosDaFrota.Clear();
        }

        private void IncluirVeiculo(int id)
        {
            if ((uint)id >= (uint)veiculosVisiveis.Length || veiculosVisiveis[id])
                return;
            veiculosVisiveis[id] = true;
            marcadosDaFrota.Add(id);
        }

        private bool ValidVehicleSlice(Frame frame)
        {
            if (frame.vehicles == null || frame.vehicleIds?.Length != frame.vehicles.Length
                || frame.vehicles.Length > sceneVehicles.Length || frame.humans is < 1 or > MaxPlayers
                || frame.policeCount < 0 || frame.policeCount > AllowedPolice(frame.humans))
                return false;
            if (idsRecebidos?.Length != sceneVehicles.Length)
                idsRecebidos = new bool[sceneVehicles.Length];
            Array.Clear(idsRecebidos, 0, idsRecebidos.Length);
            foreach (int i in frame.vehicleIds)
            {
                if (i < 0 || i >= sceneVehicles.Length || idsRecebidos[i])
                    return false;
                idsRecebidos[i] = true;
            }
            return true;
        }

        private void ReceiveVehicleSlice(Frame frame)
        {
            vehicleCache ??= new Vehicle[sceneVehicles.Length];
            carPresent ??= new bool[sceneVehicles.Length];
            // Todos os pacotes drenados no mesmo Update compartilham o relógio
            // da apresentação. Não criar uma curva de poucos microssegundos.
            double agora = Time.unscaledTimeAsDouble;
            if (!Hosting)
            {
                curvasDaFrota ??= new CostaCurvaDaFrota[sceneVehicles.Length];
                for (int i = 0; i < carPresent.Length; ++i)
                    if (!carPresent[i]) curvasDaFrota[i] = default;
            }
            Array.Clear(carPresent,0,carPresent.Length);
            for (int j = 0; j < frame.vehicleIds.Length; j++)
            {
                int index = frame.vehicleIds[j];
                carPresent[index] = true;
                Vehicle v = vehicleCache[index] = frame.vehicles[j];
                if (Hosting) continue;
                if (v.wrecked || v.driver == frame.id)
                    curvasDaFrota[index] = default;
                else
                    curvasDaFrota[index].Receber(new CostaCurvaDaFrota.Amostra(agora, v.driver,
                        v.pos.x, v.pos.y, v.pos.z, v.yaw, v.speed, v.lean));
            }
            Cars=vehicleCache;
            NetworkEntities=frame.players.Length+frame.vehicleIds.Length;
            networkHumans=frame.humans;
            networkPolice=frame.policeCount;
            ObservarSaidasDaSala(frame);
            VincularVagasVisuais(frame.roster, frame.vagas);
            bankRoster=frame.roster;
        }

        internal bool CarRelevant(int i) => i >= 0 && CostaQuadrosDaSessao.VeiculoNaFatia(carPresent, i) &&
            vehicleCache != null && i < vehicleCache.Length && vehicleCache[i] != null;
        private int networkHumans, networkPolice;

        private void TrackNetwork(int bytes,float now)
        {
            trafficBytes += bytes;
            if(now>=nextTrafficReport)
            {
                if(lastTrafficSample>0)
                    NetworkBytesPerSecond=Mathf.RoundToInt(trafficBytes/Mathf.Max(.1f,now-lastTrafficSample));
                trafficBytes=0;
                lastTrafficSample=now;
                nextTrafficReport=now+1;
            }
        }

        private void ResetInterest()
        {
            vehicleCache=null; carPresent=null; curvasDaFrota=null;
            veiculosVisiveis = idsRecebidos = null;
            marcadosDaFrota.Clear();
            bankRoster=Array.Empty<RosterEntry>();
            saidasDaSala.Reset();
            latencia.Limpar();
            networkHumans=networkPolice=NetworkEntities=NetworkBytesPerSecond=0;
            lastTrafficSample=nextTrafficReport=0;
            trafficBytes=0;
        }
    }

    /// <summary>Detects membership changes in complete, local-inclusive snapshots only.</summary>
    internal sealed class CostaSaidasDaSala
    {
        private readonly int maximo;
        private Dictionary<int,string> anterior, atual;
        private readonly Queue<string> notificacoes;
        private int idLocalAnterior;

        internal CostaSaidasDaSala(int limite)
        {
            maximo = limite;
            anterior = new Dictionary<int,string>(limite);
            atual = new Dictionary<int,string>(limite);
            notificacoes = new Queue<string>(limite);
        }

        internal void Begin() => atual.Clear();
        internal bool Add(int id, string nome) => id > 0 && atual.Count < maximo && atual.TryAdd(id, nome);

        internal void Commit(int idLocal, int esperado)
        {
            if (idLocal <= 0 || atual.Count != esperado || !atual.ContainsKey(idLocal))
                return;
            if (idLocal != idLocalAnterior)
                notificacoes.Clear(); // First snapshot in a room is a baseline.
            else
                foreach (var entry in anterior)
                    if (entry.Key != idLocal && !atual.ContainsKey(entry.Key))
                    {
                        if (notificacoes.Count == maximo) notificacoes.Dequeue();
                        notificacoes.Enqueue(entry.Value);
                    }
            idLocalAnterior = idLocal;
            (anterior, atual) = (atual, anterior);
        }

        internal bool TryNext(out string nome) => notificacoes.TryDequeue(out nome);

        internal void Reset()
        {
            anterior.Clear();
            atual.Clear();
            notificacoes.Clear();
            idLocalAnterior = 0;
        }
    }

}
