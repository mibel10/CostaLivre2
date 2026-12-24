using System;
using System.IO;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal static readonly Vector3[] Terminals =
        {
            CostaCity.Station + new Vector3(-3,0,-5),
            CostaCity.Hotel + new Vector3(4,0,-5),
            CostaCity.Electronics + new Vector3(4,0,-5),
            new(14,0,CostaCity.Districts[0].Center + 10),
            new(14,0,CostaCity.Districts[1].Center + 10),
            new(14,0,CostaCity.Districts[2].Center + 10),
            CostaInteriorPlan.Bancos[0].BalcaoBanco,
            CostaInteriorPlan.Bancos[1].BalcaoBanco
        };

        internal static bool AtBank(Vector3 point)
        {
            foreach (Vector3 terminal in Terminals)
                if (Near(point,terminal,2.1f)) return true;
            return false;
        }

        [Serializable]
        private sealed class AccountUpdate
        {
            public string type = "account";
            public int protocol = Protocol;
            public CostaLedger.Entry[] bankHistory;
            public CostaCampaign.Progress campaign;
            public string roomLabel, voiceSession;
            public bool roomPublic;
        }

        internal int StaminaRefill { get; private set; }

        private CostaLedger ledger;
        private int nextTransaction;
        private readonly System.Collections.Generic.Dictionary<int, float> nextGarageSummon = new();
        internal int BankPersonal { get; private set; }
        internal int BankBusiness { get; private set; }
        internal int OwnedVehicles { get; private set; }
        internal int TerritoryVault { get; private set; }
        internal CostaLedger.Entry[] BankHistory { get; private set; }
        internal void BankRequest(CostaLedger.Operation op, int amount, int recipient)
        {
            Send(new Frame { type = "bank", index = (int)op, amount = amount, id = recipient,
                transaction = NextTransaction() });
        }

        internal bool TryBankRecipient(int index,out RosterEntry result,out int count)
        {
            result = null;
            count = 0;
            foreach (RosterEntry a in bankRoster)
            {
                if (a.id <= 0 || a.id == Local.id) continue;
                if (count == index || result == null) result = a;
                count++;
            }
            return count > 0;
        }

        private void ReceiveBank(Peer peer, Frame msg)
        {
            if (peer.Account == null || peer.Pose == null
                || msg.index < 0 || msg.index > (int)CostaLedger.Operation.Transfer || msg.transaction <= 0
                || peer.Pose.vehicle >= 0 || !AtBank(peer.Pose.pos))
                return;
            Peer recipient = msg.index == (int)CostaLedger.Operation.Transfer
                ? peers.Find(other => other.Ready && other.Pose != null && other.Pose.id == msg.id) : null;
            if (recipient != null && recipient.Account == null)
                recipient = null;
            bool accepted = ledger.BeginBank(peer.Account,(CostaLedger.Operation)msg.index,msg.amount,msg.transaction,
                recipient?.Account, success =>
                {
                    SetNotice(peer,success ? 36 : 37);
                    if (success && recipient != null)
                        SetNotice(recipient,38);
                });
            if (!accepted)
                SetNotice(peer,ledger.BankWritePending ? 41 : 37);
        }

        internal CostaCampaign Campaign { get; set; }
        internal CostaCampaign.Progress Narrative { get; private set; }

        internal void CampaignRequest(string checkpoint,int choice) =>
            Send(new Frame { type = "campaign", name = checkpoint, index = choice, transaction = NextTransaction() });

        private void ReceiveCampaign(Peer peer,Frame msg)
        {
            if (peer.Account == null || peer.Pose == null || Campaign == null || msg.transaction <= 0 || string.IsNullOrEmpty(msg.name)) return;
            int vehicle = peer.Pose.vehicle;
            bool driving = vehicle >= 0;
            if (driving && (vehicle >= hostCars.Length || hostCars[vehicle].driver != peer.Pose.id))
            {
                SetNotice(peer, 37);
                return;
            }
            bool success = Campaign.TryAdvance(ledger,peer.Account,msg.index,msg.name,msg.transaction,
                peer.Pose.pos,driving,peer.Bag,driving ? Mathf.Abs(hostCars[vehicle].speed) : 0);
            SetNotice(peer,success ? 39 : 37);
        }

        internal const int PrecoReparoFluxo = 120;
        internal void PedirReparoFluxo() =>
            Send(new Frame { type = "reparar_fluxo", id = Local.vehicle, transaction = NextTransaction() });

        private void RepararCarroDoFluxo(Peer peer, Frame msg)
        {
            int i = msg.id;
            if (peer?.Account == null || ledger == null || peer.Pose == null || !CostaVehicle.IndiceDeTransito(i) ||
                i >= hostCars.Length || i != peer.Pose.vehicle || msg.transaction <= 0 || EmCirculacao(i)) return;
            Vehicle carro = hostCars[i];
            if (carro.driver != peer.Pose.id || carro.wrecked || carro.fuelBurning ||
                Mathf.Abs(carro.speed) > .52f || !CostaBuildTuning.AtWorkshop(carro.pos) ||
                !CostaBuildTuning.AtWorkshop(peer.Pose.pos) ||
                carro.glassMask == 0 && carro.tireMask == 0 && carro.frontDamage == 0 && carro.rearDamage == 0 ||
                !ledger.Apply(peer.Account, CostaLedger.Operation.Purchase, PrecoReparoFluxo, msg.transaction))
            {
                SetNotice(peer, 37);
                return;
            }
            carro.glassMask = carro.tireMask = 0;
            carro.frontDamage = carro.rearDamage = 0f;
            sceneVehicles[i].ResetCombat();
            sceneVehicles[i].SetDamage(Vector2.zero);
            SetNotice(peer, 36);
        }

        internal void WorkshopRequest(int vehicle,CostaBuildTuning.Part part,int value,bool bank) =>
            Send(new Frame { type = "workshop", id = vehicle, index = (int)part, option = value, amount = bank ? 1 : 0,
                transaction = NextTransaction() });

        private void ReceiveWorkshop(Peer peer,Frame msg)
        {
            if (peer?.Account == null || peer.Pose == null || ledger == null) return;
            int i = msg.id;
            var part = (CostaBuildTuning.Part)msg.index;
            if (sceneVehicles == null || hostCars == null || i < 0 || i >= CostaVehicle.NetworkGarageSize || i >= sceneVehicles.Length || i >= hostCars.Length
                || i != peer.Pose.vehicle || msg.transaction <= 0 || sceneVehicles[i] == null || hostCars[i] == null
                || hostCars[i].driver != peer.Pose.id || hostCars[i].wrecked ||
                !CostaBuildTuning.AtWorkshop(hostCars[i].pos) || (msg.amount != 0 && msg.amount != 1)
                || msg.option < 0 || msg.option > 0xffffff || !sceneVehicles[i].Customizable
                || !CostaBuildTuning.AtWorkshop(peer.Pose.pos) || Mathf.Abs(hostCars[i].speed) > .52f
                || !CostaBuildTuning.Allowed(part,(int)msg.option,sceneVehicles[i].IsBike))
                return;
            long previous = hostCars[i].tune;
            int next = (int)msg.option;
            long changed = CostaBuildTuning.Change(previous,part,next);
            if (!CanTune(previous,part,next,peer.Account) || changed == previous ||
                !ledger.Apply(peer.Account,CostaLedger.Operation.Workshop,CostaBuildTuning.Price(part,next),msg.transaction,
                    vehicle:i,build:changed,fromBank:msg.amount == 1))
            {
                SetNotice(peer,37);
                return;
            }
            hostCars[i].tune = changed;
            hostCars[i].TuneChosen = true;
            sceneVehicles[i].ApplyBuild(changed);
            SetNotice(peer,36);
        }

        internal static bool CanTune(long current,CostaBuildTuning.Part part,int next,CostaLedger.Account account) =>
            part < CostaBuildTuning.Part.Engine || part > CostaBuildTuning.Part.Grip
            || next <= CostaBuildTuning.Option(current,part)+1
            || ((account?.campaign?.flags ?? 0) & 128) != 0;

        private void TickPayroll(float now)
        {
            if (ledger.BankWritePending) return;
            foreach (Peer peer in peers)
            {
                if(!peer.Ready || !peer.Pose.playing || !peer.Pose.police || peer.NextPayroll<=0 || now<peer.NextPayroll)
                    continue;
                if(ledger.Apply(peer.Account,CostaLedger.Operation.Payroll,250))
                {
                    peer.NextPayroll=now+300;
                    SetNotice(peer,40);
                }
                else
                    peer.NextPayroll=now+5;
            }
        }

        private bool Reward(Peer peer, int amount) =>
            amount > 0 && peer?.Account != null && ledger != null && ledger.Apply(peer.Account, CostaLedger.Operation.Reward, amount);

        private void StartSideJob(Peer peer, float agora)
        {
            if (peer?.Account == null || ledger == null || !PodeTrabalharNoTransporte(peer, agora) ||
                peer.Carga21 is { Ativo: true } or { Pendente: true } || peer.Servico21?.Ocupado == true ||
                peer.Racha?.Ativa == true || temporadaHost.Estado(peer.ResumeKey).ativo || criadorHost.EmProva(peer.Pose.id))
                return;
            if (ledger.TemPagamentoServico(peer.Account))
            {
                SendSideJobNotice(peer, CostaSideJobs.Notice.SaveFailed, 0);
                return;
            }
            var (point, inCar, taxiDriver, dirigindo, speed) = SideJobPosition(peer);
            if (CostaSideJobs.AtStand(point) == CostaSideJobs.JobType.None || !inCar && !Supported(point))
                return;
            peer.SideJob ??= new CostaSideJobs();
            SendSideJobNotice(peer, peer.SideJob.TryStart(point, taxiDriver, inCar, speed,
                motoristaDaEntrega: dirigindo), 0);
        }

        private void TickSideJobs(float elapsed, float agora = -1f)
        {
            if (agora < 0f) agora = Time.realtimeSinceStartup;
            foreach (var carro in hostCars) carro.corrida = null;
            foreach (Peer peer in peers)
            {
                if (peer?.Account == null || peer.SideJob?.Active != true) continue;
                if (!PodeTrabalharNoTransporte(peer, agora))
                {
                    peer.SideJob.Cancel();
                    continue;
                }
                var (point, inCar, taxiDriver, dirigindo, speed) = SideJobPosition(peer);
                var (notice, pay) = peer.SideJob.Update(elapsed, point, inCar, taxiDriver, speed, ledger, peer.Account,
                    taxiDriver ? sceneVehicles[peer.Pose.vehicle] : null,
                    podeEntregar: dirigindo || !inCar && Supported(point));
                if (taxiDriver && peer.SideJob.PassageiroAtivo)
                    hostCars[peer.Pose.vehicle].corrida = peer.SideJob.Current;
                SendSideJobNotice(peer, notice, pay);
            }
        }

        private bool PodeTrabalharNoTransporte(Peer peer, float agora) =>
            !HostUsesChaosRounds && peer?.Ready == true && peer.Wire != null && peer.Football == null &&
            peer.Pose is {seat: < 0, lift: < 0, ejetado: false, mergulhando: false} avatar &&
            PodeCompetir(peer, agora) && !barcoHost.ABordo(avatar.id);

        private (Vector3 point, bool inCar, bool taxiDriver, bool dirigindo, float speed) SideJobPosition(Peer peer)
        {
            Avatar avatar = peer.Pose;
            if (avatar.vehicle < 0)
                return (avatar.pos, false, false, false, 0f);
            if (hostCars == null || (uint)avatar.vehicle >= hostCars.Length || hostCars[avatar.vehicle] is not { } vehicle)
                return (avatar.pos, true, false, false, float.PositiveInfinity);
            bool dirigindo = vehicle.driver == avatar.id && avatar.seatIndex == 0 && !vehicle.wrecked && !vehicle.fuelBurning;
            bool taxiDriver = dirigindo && !sceneVehicles[avatar.vehicle].IsBike &&
                (peer.SideJob?.PassageiroAtivo == true || !SeatOccupied(avatar.vehicle, 1));
            return (vehicle.pos, true, taxiDriver, dirigindo, Mathf.Abs(vehicle.speed));
        }

        private static void SendSideJobNotice(Peer peer, CostaSideJobs.Notice notice, int pay)
        {
            if (notice != CostaSideJobs.Notice.None && peer?.Wire != null)
            {
                peer.Wire.Send(JsonUtility.ToJson(new Frame
                {
                    type = "side_job_notice", protocol = Protocol, index = (int)notice,
                    amount = pay, notice = peer.SideJob?.Current.streak ?? 0
                }));
            }
        }
        private bool Purchase(Peer peer,int amount,int weapon) =>
            amount > 0 && peer?.Account != null && ledger != null
            && ledger.Apply(peer.Account,CostaLedger.Operation.Purchase,amount,weapon:weapon);

        internal void DealerRequest(int vehicleIndex, bool bank) =>
            Send(new Frame { type = "dealer", id = vehicleIndex, amount = bank ? 1 : 0, transaction = NextTransaction() });

        private int pedidoOficina, veiculoDoPedidoOficina, resultadoOficina;

        internal int GarageSummonRequest(int vehicleIndex, bool oficina = false)
        {
            int transacao = NextTransaction();
            pedidoOficina = oficina ? transacao : 0;
            veiculoDoPedidoOficina = vehicleIndex;
            resultadoOficina = 0;
            Send(new Frame { type = "garage", id = vehicleIndex, amount = oficina ? 1 : 0, transaction = transacao });
            return transacao;
        }

        internal int ResultadoDaOficina(int veiculo, int transacao) =>
            transacao > 0 && transacao == pedidoOficina && veiculo == veiculoDoPedidoOficina ? resultadoOficina : 0;

        private void ReceberResultadoDaOficina(Frame frame)
        {
            if (frame.transaction > 0 && frame.transaction == pedidoOficina && frame.id == veiculoDoPedidoOficina)
                resultadoOficina = frame.amount == 1 ? 1 : -1;
        }

        private static void ResponderGaragem(Peer peer, Frame msg, bool entregue)
        {
            if (msg.amount != 1)
            {
                SetNotice(peer, entregue ? 36 : 37);
                return;
            }
            peer.Wire?.Send(JsonUtility.ToJson(new Frame { type = "garage_workshop", protocol = Protocol,
                id = msg.id, transaction = msg.transaction, amount = entregue ? 1 : 0 }));
        }

        internal void CollectVaultRequest() =>
            Send(new Frame { type = "vault", transaction = NextTransaction() });

        private void ReceiveDealer(Peer peer, Frame msg)
        {
            if (peer.Account == null || peer.Pose == null) return;
            int idx = msg.id;
            if (peer.Pose.vehicle >= 0 || msg.transaction <= 0 || msg.amount is not (0 or 1)
                || hostCars == null || (uint)idx >= CostaVehicle.NetworkGarageSize || (uint)idx >= (uint)hostCars.Length
                || !CostaDealership.AtDealership(peer.Pose.pos)
                || !CostaDealership.FindListing(idx, out var listing))
                return;
            bool ok = ledger.BuyVehicle(peer.Account, idx, listing.Price, msg.transaction, msg.amount == 1);
            SetNotice(peer, ok ? VehiclePurchasedNotice : 37);
        }

        // Chamado na aposentadoria do peer em CostaSession.cs; a poda em ReceiveGarageSummon já limita a tabela.
        private void ForgetGarageSummon(Peer peer)
        {
            if (peer?.Pose != null)
                nextGarageSummon.Remove(peer.Pose.id);
        }

        internal void LimparConvocacoesDaGaragem()
        {
            nextGarageSummon.Clear();
            pedidoOficina = resultadoOficina = 0;
        }

        private static bool VagaOcupadaNaSessao(Vector3 centro, Vector3 tamanho, float rumo) =>
            Physics.CheckBox(centro, tamanho, Quaternion.Euler(0, rumo, 0), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private void ReceiveGarageSummon(Peer peer, Frame msg, float relogioDaSessao)
        {
            if (peer?.Account == null || peer.Pose == null) return;
            int idx = msg.id;
            var piloto = peer.Pose;
            bool oficina = msg.amount == 1;
            if (msg.transaction <= 0 || (msg.amount != 0 && !oficina) || piloto.vehicle >= 0 || hostCars == null ||
                idx < 0 || idx >= CostaVehicle.NetworkGarageSize || idx >= hostCars.Length || EstaRebocado21(idx)
                || peer.Account.mods == null || idx >= peer.Account.mods.Length
                || (peer.Account.ownedVehicles & (1 << idx)) == 0
                || hostCars[idx] == null || hostCars[idx].driver != 0 || sceneVehicles == null || idx >= sceneVehicles.Length
                || sceneVehicles[idx] == null)
            {
                ResponderGaragem(peer, msg, false);
                return;
            }
            if(hostCars[idx].fuelBurning)
            {
                if(oficina)ResponderGaragem(peer,msg,false);
                else SetNotice(peer,1090);
                return;
            }
            bool noGuiche=CostaDealership.AtGarage(piloto.pos,null,true);
            // A retirada comum tem os mesmos cuidados de segurança da
            // oficina: nada de levar um incêndio a outra pessoa nem deslocar
            // um carro durante a abertura/fechamento da porta.
            if((!noGuiche&&(oficina||!AtBank(piloto.pos)||hostCars[idx].wrecked))||
                hostCars[idx].fuelBurning||OcupadoPorPessoa(idx)||relogioDaSessao<doorBusyUntil[idx]||
                piloto.health<=0||piloto.mergulhando||barcoHost.ABordo(piloto.id)||
                oficina&&(!sceneVehicles[idx].Customizable||hostCars[idx].wrecked||piloto.sliding||
                    piloto.crouched||piloto.rollPose>=0||piloto.parkour!=CostaParkour.Move.None||!Supported(piloto.pos)))
            {
                ResponderGaragem(peer, msg, false);
                return;
            }
            // Sem motorista não significa vazio: uma carona pode continuar no banco.
            foreach (Peer rider in peers)
                if (rider?.Pose != null && rider.Pose.vehicle == idx)
                {
                    ResponderGaragem(peer, msg, false);
                    return;
                }
            float now = Time.time;
            int summonKey = peer.Pose?.id ?? 0;
            // Limpa convocações vencidas, inclusive de quem já saiu, para a tabela não crescer sem limite.
            if (nextGarageSummon.Count > 0)
            {
                System.Collections.Generic.List<int> vencidas = null;
                foreach (var entrada in nextGarageSummon)
                    if (now >= entrada.Value) (vencidas ??= new System.Collections.Generic.List<int>()).Add(entrada.Key);
                if (vencidas != null)
                    foreach (int chave in vencidas) nextGarageSummon.Remove(chave);
            }
            if (summonKey != 0 && nextGarageSummon.TryGetValue(summonKey, out float next) && now < next)
            {
                ResponderGaragem(peer, msg, false);
                return;
            }
            var veiculoDaGaragem = sceneVehicles[idx];
            if (!CostaDealership.TryFindDeliverySpot(piloto.pos, piloto.yaw, out Vector3 spot, out float heading,
                VagaOcupadaNaSessao, oficina, (destino, rumo) =>
                    (!oficina || CostaBuildTuning.AtWorkshop(destino)) &&
                    veiculoDaGaragem.PodeRestaurarEm(destino, Quaternion.Euler(0, rumo, 0), null)))
            {
                ResponderGaragem(peer, msg, false);
                return;
            }
            var estado=hostCars[idx];
            bool recuperado=CostaProntidaoDaGaragem.RecuperarPerdaTotal(estado.wrecked,estado.fuelBurning,
                noGuiche,oficina);
            if(recuperado)
            {
                estado.wrecked=estado.fuelBurning=false;
                estado.frontDamage=estado.rearDamage=0f;
                estado.tireMask=estado.glassMask=0;
                estado.sujeira=estado.brilhoDiscoFreio=estado.pulsoBackfire=0f;
                estado.intensidadeFaroisIgnicao=1f;
                sceneVehicles[idx].ResetCombat();
                sceneVehicles[idx].SetDamage(Vector2.zero);
            }
            hostCars[idx].GeracaoDeUso++;
            hostCars[idx].pos=spot;
            hostCars[idx].yaw = heading;
            hostCars[idx].speed = 0f;
            hostCars[idx].tune = peer.Account.mods[idx];
            hostCars[idx].TuneChosen = true;
            sceneVehicles[idx].ApplyBuild(hostCars[idx].tune);
            if (sceneVehicles[idx].SetAuthoritativePose(spot, heading))
                Physics.SyncTransforms();
            if (summonKey != 0)
                nextGarageSummon[summonKey] = now + 8f;
            if (oficina)
            {
                // Retirada direta da própria garagem: posição e banco mudam juntos no host.
                // O cliente só abre o painel depois do recibo e do snapshot de motorista.
                ResetMotion(peer);
                peer.LastPose = relogioDaSessao;
                hostCars[idx].driver = piloto.id;
                piloto.vehicle = idx;
                piloto.seatIndex = 0;
                piloto.pos = spot;
                piloto.yaw = heading;
                piloto.standing = false;
                piloto.revision++;
            }
            if(recuperado)SetNotice(peer,1091);
            else ResponderGaragem(peer,msg,true);
        }

        private void ReceiveCollectVault(Peer peer, Frame msg)
        {
            if (peer?.Account == null || peer.Pose == null) return;
            if (peer.Pose.vehicle >= 0 || msg.transaction <= 0
                || (!AtBank(peer.Pose.pos) && !CostaDealership.AtGarage(peer.Pose.pos, null, true)))
                return;
            bool ok = ledger.CollectTerritoryVault(peer.Account, msg.transaction, out _);
            SetNotice(peer, ok ? 36 : 37);
        }

        private int NextTransaction()
        {
            if (nextTransaction >= int.MaxValue)
                nextTransaction = 0;
            return ++nextTransaction;
        }
    }
}
