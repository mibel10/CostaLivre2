using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal int DirtyCash { get; private set; }
        internal CostaEmpireSave EmpireState { get; private set; }
        internal CostaCrewSave CrewRosterState { get; private set; }

        private float empireHostTickAt = CostaEmpireSystem.CycleSeconds;

        internal void PayNSprayRequest(int vehicle, int nextExtras, long nextBuild, int price, bool bank) =>
            Send(new Frame
            {
                type = "pay_n_spray",
                id = vehicle,
                index = nextExtras,
                option = nextBuild,
                amount = bank ? 1 : 0,
                transaction = NextTransaction()
            });

        internal void WorkshopExtraRequest(int vehicle, int nextExtras, int price, bool bank) =>
            Send(new Frame
            {
                type = "workshop_extra",
                id = vehicle,
                index = nextExtras,
                amount = bank ? 1 : 0,
                transaction = NextTransaction()
            });

        internal void ChopDeliverRequest(int vehicle) =>
            Send(new Frame
            {
                type = "chop_deliver",
                id = vehicle,
                transaction = NextTransaction()
            });

        internal void EmpireActionRequest(int action, int scheme, int arg) =>
            Send(new Frame
            {
                type = "empire_action",
                id = action,
                index = scheme,
                amount = arg,
                transaction = NextTransaction()
            });

        internal void PhoneServiceRequest(int service, int arg = 0) =>
            Send(new Frame
            {
                type = "phone_service",
                id = service,
                index = arg,
                transaction = NextTransaction()
            });

        private void ReceivePayNSpray(Peer peer, Frame msg)
        {
            if (peer?.Account == null || peer.Pose == null || ledger == null || sceneVehicles == null || hostCars == null)
                return;
            int i = msg.id;
            if (i < 0 || i >= CostaVehicle.NetworkGarageSize || i >= sceneVehicles.Length || i >= hostCars.Length ||
                i != peer.Pose.vehicle || msg.transaction <= 0 || hostCars[i] == null ||
                hostCars[i].driver != peer.Pose.id || hostCars[i].wrecked || Mathf.Abs(hostCars[i].speed) > .52f ||
                !CostaBuildTuning.AtWorkshop(hostCars[i].pos) || !CostaBuildTuning.AtWorkshop(peer.Pose.pos))
            {
                SetNotice(peer, 37);
                return;
            }
            int currentExtras = hostCars[i].extrasMask;
            int heat = CostaBuildExtras.GetPlateHeat(currentExtras);
            bool damaged = hostCars[i].frontDamage > 0f || hostCars[i].rearDamage > 0f ||
                           hostCars[i].tireMask != 0 || hostCars[i].glassMask != 0;
            bool hacker = CostaCrewSystem.HasActiveRole(peer.Account.crew, CostaCrewSystem.RoleHacker);
            int price = CostaBuildExtras.PricePayNSpray(heat, damaged, hacker);
            int nextExtras = CostaBuildExtras.ResprayAndSwapPlate(currentExtras, msg.index >> 6);
            int color = (int)((msg.option >> 34) & 0xffffff);
            long nextBuild = CostaBuildTuning.Change(hostCars[i].tune, CostaBuildTuning.Part.Color, color);

            if (!ledger.ApplyExtraWorkshop(peer.Account, i, nextExtras, price, msg.amount == 1, msg.transaction, nextBuild))
            {
                SetNotice(peer, 37);
                return;
            }
            hostCars[i].extrasMask = nextExtras;
            hostCars[i].tune = nextBuild;
            hostCars[i].frontDamage = hostCars[i].rearDamage = 0f;
            hostCars[i].tireMask = hostCars[i].glassMask = 0;
            hostCars[i].sujeira = hostCars[i].brilhoDiscoFreio = hostCars[i].pulsoBackfire = 0f;
            hostCars[i].intensidadeFaroisIgnicao = 1f;
            sceneVehicles[i].ApplyExtras(nextExtras);
            sceneVehicles[i].ApplyBuild(nextBuild);
            sceneVehicles[i].ResetCombat();
            sceneVehicles[i].SetDamage(Vector2.zero);
            if (peer.Pose.wantedLevel > 0)
            {
                peer.Pose.wantedLevel = Mathf.Max(0, peer.Pose.wantedLevel - 2);
                if (peer.Pose.wantedLevel == 0)
                    peer.Rastro = default;
            }
            SetNotice(peer, 36);
        }

        private void ReceiveWorkshopExtra(Peer peer, Frame msg)
        {
            if (peer?.Account == null || peer.Pose == null || ledger == null || sceneVehicles == null || hostCars == null)
                return;
            int i = msg.id;
            if (i < 0 || i >= CostaVehicle.NetworkGarageSize || i >= sceneVehicles.Length || i >= hostCars.Length ||
                i != peer.Pose.vehicle || msg.transaction <= 0 || hostCars[i] == null ||
                hostCars[i].driver != peer.Pose.id || hostCars[i].wrecked || Mathf.Abs(hostCars[i].speed) > .52f ||
                !CostaBuildTuning.AtWorkshop(hostCars[i].pos) || !CostaBuildTuning.AtWorkshop(peer.Pose.pos))
            {
                SetNotice(peer, 37);
                return;
            }
            int currentExtras = hostCars[i].extrasMask;
            int reqExtras = msg.index;
            int curArmor = CostaBuildExtras.GetArmor(currentExtras);
            int reqArmor = CostaBuildExtras.GetArmor(reqExtras);
            bool curBp = CostaBuildExtras.HasBulletproofTires(currentExtras);
            bool reqBp = CostaBuildExtras.HasBulletproofTires(reqExtras);
            var curSetup = CostaBuildExtras.GetSetup(currentExtras);
            var reqSetup = CostaBuildExtras.GetSetup(reqExtras);

            int cost = 0;
            int nextExtras = currentExtras;
            if (reqArmor == curArmor + 1 && reqArmor <= CostaBuildExtras.MaxArmor && reqBp == curBp && reqSetup == curSetup)
            {
                cost = CostaBuildExtras.PriceArmor(reqArmor);
                nextExtras = CostaBuildExtras.SetArmor(currentExtras, reqArmor);
            }
            else if (!curBp && reqBp && reqArmor == curArmor && reqSetup == curSetup)
            {
                cost = CostaBuildExtras.BulletproofTiresPrice;
                nextExtras = CostaBuildExtras.SetBulletproofTires(currentExtras, true);
            }
            else if (reqArmor == curArmor && reqBp == curBp && reqSetup != curSetup)
            {
                if (!CostaBuildExtras.SetupAllowed(reqSetup, sceneVehicles[i].IsBike))
                {
                    SetNotice(peer, 37);
                    return;
                }
                cost = CostaBuildExtras.PriceSetup(curSetup, reqSetup);
                nextExtras = CostaBuildExtras.SetSetup(currentExtras, reqSetup);
            }
            else
            {
                SetNotice(peer, 37);
                return;
            }

            if (!ledger.ApplyExtraWorkshop(peer.Account, i, nextExtras, cost, msg.amount == 1, msg.transaction))
            {
                SetNotice(peer, 37);
                return;
            }
            hostCars[i].extrasMask = nextExtras;
            sceneVehicles[i].ApplyExtras(nextExtras);
            SetNotice(peer, 36);
        }

        private void ReceiveChopDeliver(Peer peer, Frame msg)
        {
            if (peer?.Account == null || peer.Pose == null || ledger == null || traffic == null)
                return;
            int i = msg.id;
            if (!CostaVehicle.IndiceDeTransito(i) || i >= hostCars.Length || i != peer.Pose.vehicle ||
                msg.transaction <= 0 || EmCirculacao(i) || hostCars[i].driver != peer.Pose.id ||
                hostCars[i].wrecked || Mathf.Abs(hostCars[i].speed) > 1.5f ||
                !CostaChopShop.IsAtBay(hostCars[i].pos))
            {
                SetNotice(peer, 37);
                return;
            }
            int day = CostaChopShop.CurrentDay();
            int mask = peer.Account.chopShopDay == day ? peer.Account.chopShopMask : 0;
            int orderSlot = CostaChopShop.FindOrderSlot(day, mask, sceneVehicles[i].VisualStyle);
            if (orderSlot < 0)
            {
                SetNotice(peer, 37);
                return;
            }
            var orders = new CostaChopShop.Order[3];
            CostaChopShop.GetDailyOrders(day, orders);
            bool hasChopEmpire = (peer.Account.empire?.ownedMask & 1) != 0;
            int payout = CostaChopShop.EvaluatePayout(orders[orderSlot].BasePayout,
                new Vector2(hostCars[i].frontDamage, hostCars[i].rearDamage), hasChopEmpire);
            if (!ledger.ApplyDirty(peer.Account, payout, CostaLedger.Operation.DirtyGain,
                msg.transaction, day, mask | (1 << orderSlot)))
            {
                SetNotice(peer, 37);
                return;
            }
            // Ejetar motorista na baia e devolver veículo de tráfego.
            hostCars[i].driver = 0;
            hostCars[i].speed = 0f;
            peer.Pose.vehicle = -1;
            peer.Pose.seatIndex = 0;
            peer.Pose.pos = CostaChopShop.BayPosition + new Vector3(4f, 0f, 0f);
            sceneVehicles[i].Root.gameObject.SetActive(false);
            SetNotice(peer, 36);
        }

        private void ReceiveEmpireAction(Peer peer, Frame msg)
        {
            if (peer?.Account == null || ledger == null || msg.transaction <= 0)
                return;
            var empire = CostaEmpireSave.Validar(peer.Account.empire?.Copiar());
            int action = msg.id;
            int scheme = msg.index;
            int arg = msg.amount;

            if (action == 0)
            {
                if (!CostaEmpireSystem.TryBuyScheme(empire, scheme, peer.Account.cash, out int cost) ||
                    !ledger.ApplyEmpire(peer.Account, empire, -cost, 0, CostaLedger.Operation.EnterpriseBuy, toBank: false, msg.transaction))
                {
                    SetNotice(peer, 37);
                    return;
                }
                SetNotice(peer, 36);
            }
            else if (action == 1)
            {
                if (!CostaEmpireSystem.TryUpgradeScheme(empire, scheme, arg, peer.Account.cash, out int cost) ||
                    !ledger.ApplyEmpire(peer.Account, empire, -cost, 0, CostaLedger.Operation.EnterpriseUpgrade, toBank: false, msg.transaction))
                {
                    SetNotice(peer, 37);
                    return;
                }
                SetNotice(peer, 36);
            }
            else if (action == 2)
            {
                int moved = CostaEmpireSystem.DepositDirtyToScheme(empire, scheme, arg, peer.Account.dirtyCash);
                if (moved <= 0 ||
                    !ledger.ApplyEmpire(peer.Account, empire, 0, -moved, CostaLedger.Operation.Launder, toBank: false, msg.transaction))
                {
                    SetNotice(peer, 37);
                    return;
                }
                SetNotice(peer, 36);
            }
        }

        private void ReceivePhoneService(Peer peer, Frame msg, float now)
        {
            if (peer?.Account == null || peer.Pose == null || ledger == null || msg.transaction <= 0)
                return;
            int service = msg.id;
            int arg = msg.index;

            if (service == 0) // Entregar carro da garagem
            {
                if (peer.Pose.vehicle >= 0 || arg < 0 || arg >= CostaVehicle.NetworkGarageSize ||
                    (peer.Account.ownedVehicles & (1 << arg)) == 0 && arg != 0)
                {
                    SetNotice(peer, 37);
                    return;
                }
                if (nextGarageSummon.TryGetValue(peer.Pose.id, out float readyAt) && now < readyAt)
                {
                    SetNotice(peer, 37);
                    return;
                }
                if (hostCars[arg].driver != 0 || OcupadoPorPessoa(arg) || EstaRebocado21(arg))
                {
                    SetNotice(peer, 37);
                    return;
                }
                bool hasDriver = CostaCrewSystem.HasActiveRole(peer.Account.crew, CostaCrewSystem.RoleDriver);
                nextGarageSummon[peer.Pose.id] = now + (hasDriver ? 27f : 45f);
                Vector3 drop = peer.Pose.pos + Quaternion.Euler(0f, peer.Pose.yaw, 0f) * new Vector3(3.5f, 0f, 3.5f);
                hostCars[arg].pos = drop;
                hostCars[arg].yaw = peer.Pose.yaw;
                hostCars[arg].speed = 0f;
                sceneVehicles[arg].SetAuthoritativePose(drop, peer.Pose.yaw);
                SetNotice(peer, 36);
            }
            else if (service == 1) // Suborno policial
            {
                if (peer.Pose.wantedLevel <= 0)
                {
                    SetNotice(peer, 37);
                    return;
                }
                bool hacker = CostaCrewSystem.HasActiveRole(peer.Account.crew, CostaCrewSystem.RoleHacker);
                int cost = peer.Pose.wantedLevel * (hacker ? 450 : 600);
                if (!ledger.ApplyPhoneService(peer.Account, cost, serial: msg.transaction))
                {
                    SetNotice(peer, 37);
                    return;
                }
                peer.Pose.wantedLevel = 0;
                peer.Rastro = default;
                SetNotice(peer, 36);
            }
            else if (service == 2) // Limpar placa do veículo atual
            {
                int vIdx = peer.Pose.vehicle;
                if (vIdx < 0 || vIdx >= CostaVehicle.NetworkGarageSize || hostCars[vIdx] == null)
                {
                    SetNotice(peer, 37);
                    return;
                }
                bool hacker = CostaCrewSystem.HasActiveRole(peer.Account.crew, CostaCrewSystem.RoleHacker);
                int cost = hacker ? 340 : 450;
                int nextExtras = CostaBuildExtras.ResprayAndSwapPlate(hostCars[vIdx].extrasMask, (int)(now * 100f));
                if (!ledger.ApplyPhoneService(peer.Account, cost, vIdx, nextExtras, updateExtras: true, serial: msg.transaction))
                {
                    SetNotice(peer, 37);
                    return;
                }
                hostCars[vIdx].extrasMask = nextExtras;
                sceneVehicles[vIdx].ApplyExtras(nextExtras);
                SetNotice(peer, 36);
            }
            else if (service == 3) // Contratar comparsa
            {
                var crew = CostaCrewSave.Validar(peer.Account.crew?.Copiar());
                if (!CostaCrewSystem.TryHire(crew, arg, peer.Account.cash, out int cost) ||
                    !ledger.ApplyCrew(peer.Account, crew, -cost, CostaLedger.Operation.CrewAction, msg.transaction))
                {
                    SetNotice(peer, 37);
                    return;
                }
                SetNotice(peer, 36);
            }
            else if (service == 4) // Alternar comparsa ativo
            {
                var crew = CostaCrewSave.Validar(peer.Account.crew?.Copiar());
                if (!CostaCrewSystem.ToggleActive(crew, arg) ||
                    !ledger.ApplyCrew(peer.Account, crew, 0, CostaLedger.Operation.CrewAction, msg.transaction))
                {
                    SetNotice(peer, 37);
                    return;
                }
                SetNotice(peer, 36);
            }
        }

        private void TickEmpireHost(float delta)
        {
            empireHostTickAt -= delta;
            if (empireHostTickAt > 0f) return;
            empireHostTickAt = CostaEmpireSystem.CycleSeconds;
            if (ledger == null) return;
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || peer.Account?.empire == null || peer.Account.empire.ownedMask == 0)
                    continue;
                var empire = peer.Account.empire.Copiar();
                bool hasHacker = CostaCrewSystem.HasActiveRole(peer.Account.crew, CostaCrewSystem.RoleHacker);
                CostaEmpireSystem.TickCycle(empire, hasHacker, out int cleanGain, out int raidScheme);
                if (raidScheme >= 0)
                    CostaEmpireSystem.ResolveRaid(empire, raidScheme, defended: false, out _);
                if (cleanGain > 0 || raidScheme >= 0)
                    ledger.ApplyEmpire(peer.Account, empire, cleanGain, 0, CostaLedger.Operation.Launder, toBank: true);
            }
        }
    }
}
