using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using static CostaLivre.CostaText;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int dealerSelection;
        private const int DealerPageSize = 7;
        private int garageSelection = -1;
        private int garagePage;
        private const int GaragePageSize = 6;
        private bool dealerBank = true;
        private string dealerMessage = "";
        private float nextGarageSummonAt;
        private int pendingWorkshopVehicle = -1;
        private int pendingWorkshopTransaction;
        private float pendingWorkshopUntil;
        private int previewVehicleIndex = -1;
        private float previewSpin;

        private int CurrentOwnedVehicles => session.Online ? session.OwnedVehicles : jobs.Account.ownedVehicles;

        private static int AvailableListings => CostaDealership.Catalog.Length;

        private void SelectDealerListing(int index)
        {
            if (index == dealerSelection) return;
            CancelarConfirmacaoCompra();
            dealerSelection = index;
            dealerMessage = "";
            SetupVehiclePreview(CostaDealership.Catalog[index].VehicleIndex);
        }

        private bool CanOpenDealership() => car == null && CostaDealership.AtDealership(player.transform.position);
        private bool CanOpenGarage() => car == null && CostaDealership.AtGarage(player.transform.position, jobs, session.Online);

        private void OpenDealership()
        {
            dealerMessage = "";
            dealerSelection = Mathf.Clamp(dealerSelection, 0, AvailableListings - 1);
            SetupVehiclePreview(CostaDealership.Catalog[dealerSelection].VehicleIndex);
            OpenOverlay(FieldOverlay.Dealership);
        }

        private void OpenGarage()
        {
            dealerMessage = "";
            garagePage = 0;
            garageSelection = -1;
            int firstOwned = FindFirstOwnedVehicle();
            if (firstOwned >= 0)
            {
                garageSelection = firstOwned;
                int ordinal = 0;
                for (int i = 0; i < AvailableListings && CostaDealership.Catalog[i].VehicleIndex != firstOwned; i++)
                    if ((CurrentOwnedVehicles & (1 << CostaDealership.Catalog[i].VehicleIndex)) != 0) ordinal++;
                garagePage = ordinal / GaragePageSize;
                SetupVehiclePreview(firstOwned);
            }
            OpenOverlay(FieldOverlay.Garage);
        }

        private int FindFirstOwnedVehicle()
        {
            int mask = CurrentOwnedVehicles;
            if (!session.Online && jobs.Account.activeGarageVehicle >= 0
                && (mask & (1 << jobs.Account.activeGarageVehicle)) != 0)
                return jobs.Account.activeGarageVehicle;
            for (int i = 0; i < AvailableListings; i++)
            {
                int idx = CostaDealership.Catalog[i].VehicleIndex;
                if ((mask & (1 << idx)) != 0)
                    return idx;
            }
            return -1;
        }

        private void SetupVehiclePreview(int vehicleIndex, long? preparoConfirmado = null)
        {
            ReleaseWorkshop();
            if (cars == null || (uint)vehicleIndex >= (uint)cars.Length || cars[vehicleIndex] == null)
                return;
            previewVehicleIndex = vehicleIndex;
            CostaVehicle source = cars[vehicleIndex];
            workshopModel = new CostaVehicle(harbor, transform, PreviewSite, 0, source.OriginalPaint, style: source.VisualStyle, preview: true, entregaOrla: source.TemAcabamentoDaOrla);
            long build = preparoConfirmado ?? (session.Online ? source.Build : (vehicleIndex < jobs.Account.mods.Length ? jobs.Account.mods[vehicleIndex] : 0));
            workshopModel.ApplyBuild(build);
            if (preparoConfirmado.HasValue) workshopModel.SetRunningLights(.65f);
            SetWorkshopLayer(workshopModel.Root);

            workshopImage = new RenderTexture(496, 280, 16) { antiAliasing = 1 };
            workshopCamera = new GameObject("Showroom preview camera").AddComponent<Camera>();
            workshopCamera.transform.SetParent(transform, false);
            workshopCamera.targetTexture = workshopImage;
            workshopCamera.cullingMask = CostaItemPreview.Mask;
            workshopCamera.useOcclusionCulling = false;
            var cameraData = workshopCamera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;
            cameraData.volumeLayerMask = 0;
            cameraData.renderShadows = false;
            workshopCamera.clearFlags = CameraClearFlags.SolidColor;
            workshopCamera.backgroundColor = new Color(0.065f, 0.105f, 0.135f);
            workshopCamera.nearClipPlane = 0.08f;
            workshopCamera.farClipPlane = 16f;
            workshopCamera.fieldOfView = 42f;
            workshopCamera.allowHDR = false;
            workshopCamera.allowMSAA = false;
            previewSpin = 34f;
            UpdateShowroomCamera(animar: !preparoConfirmado.HasValue);
        }

        private void UpdateShowroomCamera(bool animar = true)
        {
            if (workshopCamera == null || workshopModel == null)
                return;
            if (animar) previewSpin = Mathf.Repeat(previewSpin + Time.unscaledDeltaTime * 22f, 360f);
            Vector3 focus = PreviewSite + new Vector3(0, 0.78f, 0);
            Vector3 eye = focus + Quaternion.Euler(0, previewSpin, 0) * new Vector3(0, 1.48f, 5.25f);
            workshopCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye, Vector3.up));
            workshopCamera.enabled = true;
        }

        private void DrawDealership()
        {
            DrawServiceFrame(L("COSTA MOTORS · DEALERSHIP", "COSTA MOTORS · CONCESSIONÁRIA"), 468);
            if (overlay != FieldOverlay.Dealership) { EndServiceFrame(); return; }

            int disponiveis = AvailableListings;
            if (disponiveis <= 0 || cars == null) { EndServiceFrame(); return; }
            dealerSelection = Mathf.Clamp(dealerSelection, 0, disponiveis - 1);
            int ownedMask = CurrentOwnedVehicles;
            int pagina = dealerSelection / DealerPageSize;
            int inicio = pagina * DealerPageSize;
            int paginas = (disponiveis + DealerPageSize - 1) / DealerPageSize;
            for (int i = inicio; i < Mathf.Min(inicio + DealerPageSize, disponiveis); i++)
            {
                var item = CostaDealership.Catalog[i];
                string selo = i == dealerSelection ? "› " : "";
                if ((ownedMask & (1 << item.VehicleIndex)) != 0) selo += "✓ ";
                if (CostaUi.Button(new Rect(14, 52 + 39 * (i - inicio), 190, 36), selo + item.Name,
                    serviceButton, focusId: 0x3D1000 + item.VehicleIndex))
                    SelectDealerListing(i);
            }

            if (paginas > 1)
            {
                bool habilitado = GUI.enabled;
                GUI.enabled = habilitado && pagina > 0;
                if (CostaUi.Button(new Rect(14, 329, 60, 36), "‹", serviceButton, focusId: 0x3D1101))
                    SelectDealerListing(inicio - DealerPageSize);
                GUI.enabled = habilitado && pagina + 1 < paginas;
                if (CostaUi.Button(new Rect(144, 329, 60, 36), "›", serviceButton, focusId: 0x3D1102))
                    SelectDealerListing(inicio + DealerPageSize);
                GUI.enabled = habilitado;
                GUI.Label(new Rect(78, 329, 62, 36), $"{pagina + 1}/{paginas}", serviceButton);
            }

            var listing = CostaDealership.Catalog[dealerSelection];
            if ((uint)listing.VehicleIndex >= (uint)cars.Length ||
                cars[listing.VehicleIndex] == null) { EndServiceFrame(); return; }
            CostaVehicle vehicle = cars[listing.VehicleIndex];
            bool owned = (ownedMask & (1 << listing.VehicleIndex)) != 0;
            if (workshopImage != null)
                GUI.DrawTexture(new Rect(218, 52, 384, 218), workshopImage, ScaleMode.ScaleToFit);

            // O host cobra o preço do catálogo; só a compra local usa a cotação regional.
            int cotacao = session.Online ? listing.Price : CotarNaCidade(listing.Price, 2);
            GUI.Label(new Rect(220, 276, 380, 26), $"{listing.Name}  ·  ${cotacao:N0}");
            GUI.Label(new Rect(220, 304, 380, 22),
                $"{L("Top speed", "Vel. Máx")}: {vehicle.TopSpeed * 3.6f:0} km/h     " +
                $"{L("Class", "Classe")}: {vehicle.VisualStyle}");
            GUI.Label(new Rect(220, 328, 380, 22),
                owned
                    ? bindings.AtalhoFixoDisponivel(Key.G)
                        ? L("Owned · Available in your Garage (press G to summon)", "Comprado · Disponível na sua Garagem (tecla G)")
                        : L("Owned · Summon it from your Garage", "Comprado · Chame pela Garagem")
                    : L("Saved permanently to your Garage with tuning", "Salvo permanentemente na sua Garagem com tunagem"));

            if (CostaUi.Button(new Rect(14, 386, 155, 34), dealerBank ? L("Bank account", "Conta bancária") : L("Cash", "Dinheiro"), serviceButton, focusId: 0x3D1103))
            {
                dealerBank = !dealerBank;
                CancelarConfirmacaoCompra();
            }

            bool confirmar = CompraAguardando(CompraImportante.Veiculo, listing.VehicleIndex, 0, dealerBank, cotacao);
            GUI.enabled = !owned;
            if (CostaUi.Button(new Rect(178, 386, 200, 34),
                owned ? L("Already owned", "Já adquirido") : (confirmar ? L("Confirm", "Confirmar") : L("Buy vehicle", "Comprar"))
                    + $"  ${cotacao:N0}", serviceButton, focusId: 0x3D1104)
                && ConfirmarCompraImportante(CompraImportante.Veiculo, listing.VehicleIndex, 0, dealerBank, cotacao))
                BuyDealershipVehicle(listing, cotacao);
            GUI.enabled = true;

            if (owned && CostaUi.Button(new Rect(386, 386, 214, 34), L("Deliver outside", "Entregar na rua"), serviceButton, focusId: 0x3D1105))
            {
                SummonOwnedVehicle(listing.VehicleIndex);
                CloseOverlay();
            }

            GUI.Label(new Rect(16, 428, 584, 24), session.Online ? session.CurrentNotice : dealerMessage);
            EndServiceFrame();
        }

        private void BuyDealershipVehicle(CostaDealership.Listing listing, int cotacao)
        {
            if (session.Online)
            {
                session.DealerRequest(listing.VehicleIndex, dealerBank);
                return;
            }
            if (jobs.Ledger.BuyVehicle(jobs.Account, listing.VehicleIndex, cotacao, 0, dealerBank))
            {
                RegistrarCompraDaCidade(2);
                achievements.OnCarPurchase();
                effects.Play(Cue.Purchase);
                dealerMessage = L($"{listing.Name} delivered to your Garage!", $"{listing.Name} entregue na sua Garagem!");
            }
            else
                dealerMessage = L("Insufficient funds.", "Saldo insuficiente.");
        }

        private void DrawGarage()
        {
            DrawServiceFrame(L("PERSONAL GARAGE", "GARAGEM PRÓPRIA"), 468, rodape: true, temaPausa: true);
            if (overlay != FieldOverlay.Garage) { EndServiceFrame(); return; }

            int ownedMask = CurrentOwnedVehicles;
            int count = 0;
            bool selectedStillOwned = false;
            for (int i = 0; i < AvailableListings; i++)
            {
                int idx = CostaDealership.Catalog[i].VehicleIndex;
                if ((ownedMask & (1 << idx)) == 0) continue;
                count++;
                selectedStillOwned |= garageSelection == idx;
            }
            if (!selectedStillOwned && pendingWorkshopVehicle < 0)
            {
                int atual = FindFirstOwnedVehicle();
                if (atual != garageSelection)
                {
                    garageSelection = atual;
                    SetupVehiclePreview(atual);
                }
            }
            int lastPage = Mathf.Max(0, (count - 1) / GaragePageSize);
            garagePage = Mathf.Clamp(garagePage, 0, lastPage);
            int page = garagePage;
            menu.GaragemCartao(new Rect(12, 51, 194, 313));
            menu.GaragemCartao(new Rect(214, 51, 390, 313), painelPrincipal: true);
            menu.GaragemTexto(new Rect(24, 54, 172, 28), L($"COLLECTION  {count}/{AvailableListings}", $"COLEÇÃO  {count}/{AvailableListings}"));
            int ordinal = 0;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && pendingWorkshopVehicle < 0;
            for (int i = 0; i < AvailableListings; i++)
            {
                var item = CostaDealership.Catalog[i];
                if ((ownedMask & (1 << item.VehicleIndex)) == 0) continue;
                int slot = ordinal++ - page * GaragePageSize;
                if (slot < 0 || slot >= GaragePageSize) continue;
                bool selecionado = item.VehicleIndex == garageSelection;
                if (menu.GaragemBotao(new Rect(18, 83 + 40 * slot, 182, 37), item.Name,
                    0x3D0100 + item.VehicleIndex, selecionado) && !selecionado)
                {
                    garageSelection = item.VehicleIndex;
                    dealerMessage = "";
                    if (!session.Online)
                        jobs.Ledger.SetGarageVehicle(jobs.Account, garageSelection);
                    SetupVehiclePreview(garageSelection);
                }
            }
            if (lastPage > 0)
            {
                GUI.enabled = enabled && pendingWorkshopVehicle < 0 && page > 0;
                if (menu.GaragemBotao(new Rect(18, 326, 64, 34), "‹", 0x3D0201, centralizar: true))
                    garagePage--;
                GUI.enabled = enabled && pendingWorkshopVehicle < 0 && page < lastPage;
                if (menu.GaragemBotao(new Rect(136, 326, 64, 34), "›", 0x3D0202, centralizar: true))
                    garagePage++;
                GUI.Label(new Rect(82, 326, 54, 34), $"{page + 1}/{lastPage + 1}", serviceButton);
            }
            GUI.enabled = enabled;

            if (count == 0)
            {
                menu.GaragemTexto(new Rect(230, 122, 350, 40),
                    L("Your garage is empty.", "Sua garagem está vazia."), destaque: true);
                menu.GaragemTexto(new Rect(230, 165, 350, 28),
                    L("Buy vehicles at Costa Motors.", "Compre veículos na Costa Motors."));
                menu.GaragemTexto(new Rect(230, 195, 350, 28), L("Santa Luz or Antutu", "Santa Luz ou Antutu"));
            }
            else
            {
                if (workshopImage != null)
                    GUI.DrawTexture(new Rect(220, 58, 378, 209), workshopImage, ScaleMode.ScaleToFit);
                string name = CostaDealership.FindListing(garageSelection, out var found) ? found.Name : L("Vehicle", "Veículo");
                menu.GaragemTexto(new Rect(225, 270, 367, 30), name, destaque: true);
                // Discoveries are local account state, never infer provenance
                // from ownership alone or display another player's private data.
                bool temAchado = !session.Online && jobs?.Account != null &&
                    CostaAchadosVeiculares24.DescobertaAssociada(jobs.Account.segredos24, garageSelection);
                menu.GaragemTexto(new Rect(225, 299, 367, 23), temAchado
                    ? L("Owned · Special discovery found", "Próprio · Achado especial descoberto")
                    : L("Owned vehicle", "Veículo próprio"));

                GUI.enabled = enabled && pendingWorkshopVehicle < 0 && garageSelection >= 0;
                if (menu.GaragemBotao(new Rect(220, 325, 185, 35), L("Collect vehicle", "Retirar veículo"), 0x3D0203, destaque: true, centralizar: true))
                {
                    SummonOwnedVehicle(garageSelection);
                }
                if (menu.GaragemBotao(new Rect(414, 325, 185, 35), L("Open Workshop", "Abrir Oficina"), 0x3D0204, centralizar: true))
                    SummonOwnedVehicle(garageSelection, enterAfter: true);
                GUI.enabled = enabled;
            }

            int vault = session.Online ? session.TerritoryVault : jobs.Account.territoryVault;
            if (vault > 0)
            {
                if (menu.GaragemBotao(new Rect(14, 380, 586, 38),
                    L($"Collect Territory Vault (+${vault:N0})", $"Coletar Cofre dos Territórios (+${vault:N0})"), 0x3D0205))
                    CollectTerritoryVault();
            }

            menu.GaragemTexto(new Rect(16, 426, 584, 26), pendingWorkshopVehicle >= 0
                ? L("Waiting for the host to confirm delivery…", "Aguardando o anfitrião confirmar a entrega…")
                : session.Online && string.IsNullOrEmpty(dealerMessage) ? session.CurrentNotice : dealerMessage);
            EndServiceFrame();
        }

        private void SummonOwnedVehicle(int vehicleIndex, bool enterAfter = false)
        {
            if (vehicleIndex < 0 || vehicleIndex >= cars.Length || !CanOpenGarage() ||
                !CostaDealership.FindListing(vehicleIndex, out _) || (CurrentOwnedVehicles & (1 << vehicleIndex)) == 0)
            {
                ShowWorldNotice(L("Buy a vehicle at Costa Motors first!", "Compre um veículo na Concessionária primeiro!"));
                return;
            }
            if (session.Online)
            {
                dealerMessage = "";
                int transacao = session.GarageSummonRequest(vehicleIndex, enterAfter);
                if (enterAfter)
                {
                    pendingWorkshopVehicle = vehicleIndex;
                    pendingWorkshopTransaction = transacao;
                    pendingWorkshopUntil = Time.unscaledTime + 8f;
                }
                return;
            }
            if (Time.unscaledTime < nextGarageSummonAt)
            {
                ShowWorldNotice(L("Garage delivery cooling down...", "Aguarde para chamar o veículo novamente..."));
                return;
            }
            nextGarageSummonAt = Time.unscaledTime + 4f;
            CostaVehicle vehicle = cars[vehicleIndex];
            if (vehicle == RebocadoGuinchoRealSolo)
            {
                dealerMessage = L("Release the tow before recalling this vehicle.", "Solte o engate antes de chamar este carro.");
                return;
            }
            if (VeiculoOcupadoPelaDupla(vehicle))
            {
                dealerMessage = L("Player 2 is driving this vehicle.", "O jogador 2 está dirigindo este veículo.");
                return;
            }
            if (enterAfter && (!vehicle.Customizable || vehicle.Wrecked))
            {
                dealerMessage = L("This vehicle cannot enter the workshop.", "Este veículo não pode entrar na oficina.");
                return;
            }
            if (CostaDealership.TryFindDeliverySpot(player.transform.position, yaw, out Vector3 spot, out float heading,
                oficina: enterAfter, cabeVeiculo: (destino, rumo) =>
                    (!enterAfter || CostaBuildTuning.AtWorkshop(destino)) &&
                    vehicle.PodeRestaurarEm(destino, Quaternion.Euler(0, rumo, 0), null)))
            {
                vehicle.ApplyBuild(jobs.Account.mods[vehicleIndex]);
                vehicle.ApplyNetwork(spot, heading, 0f, true);
                Physics.SyncTransforms();
                jobs.Ledger.SetGarageVehicle(jobs.Account, vehicleIndex);
                effects.Play(Cue.Mount, 0.35f);
                if (enterAfter)
                {
                    CloseOverlay();
                    EnterVehicle(vehicle);
                    OpenWorkshop();
                }
                else
                {
                    dealerMessage = L("Personal vehicle delivered nearby!", "Seu veículo da garagem foi entregue por perto!");
                    ShowWorldNotice(dealerMessage);
                }
            }
            else
            {
                dealerMessage = L("No clear pickup bay nearby.", "Não há uma vaga de retirada livre por perto.");
                ShowWorldNotice(dealerMessage);
            }
        }

        private void CompletePendingWorkshopEntry()
        {
            if (pendingWorkshopVehicle < 0 || overlay != FieldOverlay.Garage) return;
            int index = pendingWorkshopVehicle;
            int resultado = session.ResultadoDaOficina(index, pendingWorkshopTransaction);
            if (!session.Online || resultado < 0 || Time.unscaledTime >= pendingWorkshopUntil || index >= cars.Length)
            {
                pendingWorkshopVehicle = -1;
                dealerMessage = resultado < 0
                    ? L("Delivery denied: check the vehicle and the available bays.", "Entrega recusada: confira o veículo e as vagas disponíveis.")
                    : L("The host did not confirm the delivery.", "O anfitrião não confirmou a entrega.");
                return;
            }

            if (resultado != 1 || session.Local?.vehicle != index || session.Local?.seatIndex != 0 ||
                !session.CarRelevant(index) || session.Cars[index].driver != session.Local.id || car != cars[index] ||
                !CanOpenWorkshop()) return;

            CloseOverlay();
            OpenWorkshop();
        }

        private void CollectTerritoryVault()
        {
            if (session.Online)
            {
                session.CollectVaultRequest();
                return;
            }
            if (jobs.Ledger.CollectTerritoryVault(jobs.Account, 0, out int collected))
            {
                effects.Play(Cue.Sale);
                bankingMessage = dealerMessage = L($"Collected ${collected:N0} from territories!", $"Coletado ${collected:N0} dos territórios!");
                ShowWorldNotice(bankingMessage);
            }
        }
    }
}
