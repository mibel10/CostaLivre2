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
        private int dealerFirst, garageFirst;
        private const int VisibleGarageRows = 5;
        private int vehicleListSwipeFrame = -1;
        private int garageSelection = -1;
        private bool dealerBank = true;
        private string dealerMessage = "";
        private float nextGarageSummonAt;
        private int pendingWorkshopVehicle = -1;
        private int pendingWorkshopTransaction;
        private float pendingWorkshopUntil;
        private int previewVehicleIndex = -1;
        private float previewSpin;
        private Vector3 enquadramentoDaVitrine = new(.78f, 1.48f, 5.25f);

        private int CurrentOwnedVehicles => session.Online ? session.OwnedVehicles : jobs.Account.ownedVehicles;

        private static int AvailableListings => CostaDealership.Catalog.Length;
        private readonly int[] indicesDaColecao = new int[AvailableListings];
        private int chaveDaColecao, mascaraListada, totalDaColecao;
        private bool colecaoProjetada;

        private void ProjetarColecao(int possuidos)
        {
            if (colecaoProjetada && chaveDaColecao == possuidos) return;
            colecaoProjetada = true;
            chaveDaColecao = possuidos;
            totalDaColecao = mascaraListada = 0;
            for (int i = 0; i < AvailableListings; i++)
            {
                int bit = 1 << CostaDealership.Catalog[i].VehicleIndex;
                if ((possuidos & bit) == 0) continue;
                mascaraListada |= bit;
                indicesDaColecao[totalDaColecao++] = i;
            }
        }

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
            if (AvailableListings == 0) return;
            PrepareVehicleShelf(myCars: false);
            OpenOverlay(FieldOverlay.Dealership);
        }

        private void OpenGarage()
        {
            PrepareVehicleShelf(myCars: true);
            OpenOverlay(FieldOverlay.Garage);
        }

        private void PrepareVehicleShelf(bool myCars, int preferido = -1)
        {
            CancelarConfirmacaoCompra();
            dealerMessage = "";
            vehicleListSwipeFrame = -1;
            if (!myCars)
            {
                dealerSelection = Mathf.Clamp(dealerSelection, 0, AvailableListings - 1);
                dealerFirst = FirstVisibleVehicle(dealerSelection, AvailableListings, dealerFirst);
                SetupVehiclePreview(CostaDealership.Catalog[dealerSelection].VehicleIndex);
                return;
            }
            int possuidos = CurrentOwnedVehicles;
            if (PossuiNaColecao(possuidos, preferido)) garageSelection = preferido;
            else if (!PossuiNaColecao(possuidos, garageSelection)) garageSelection = FindFirstOwnedVehicle();
            var (ordinal, count) = PosicaoNaColecao(CostaDealership.Catalog, possuidos, garageSelection);
            garageFirst = FirstVisibleVehicle(ordinal, count, garageFirst);
            SetupVehiclePreview(garageSelection);
        }

        private static bool PossuiNaColecao(int possuidos, int veiculo) =>
            (uint)veiculo < 32u && (possuidos & (1 << veiculo)) != 0;

        private static (int Ordinal, int Total) PosicaoNaColecao(
            CostaDealership.Listing[] catalogo, int possuidos, int selecionado)
        {
            int ordinal = -1, total = 0;
            foreach (var item in catalogo)
            {
                if (!PossuiNaColecao(possuidos, item.VehicleIndex)) continue;
                if (item.VehicleIndex == selecionado) ordinal = total;
                total++;
            }
            return (ordinal, total);
        }

        private static int FirstVisibleVehicle(int selected, int count, int first)
        {
            if (selected < 0 || count <= VisibleGarageRows) return 0;
            selected = Math.Min(selected, count - 1);
            // Só deslize o necessário para revelar o carro; não perca o lugar
            // do jogador nem empurre o item selecionado ao topo da lista.
            first = Math.Clamp(first, 0, count - VisibleGarageRows);
            return Math.Clamp(first, Math.Max(0, selected - VisibleGarageRows + 1),
                Math.Min(selected, count - VisibleGarageRows));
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
            if (cars == null || (uint)vehicleIndex >= (uint)cars.Length || cars[vehicleIndex] == null)
            {
                ReleaseWorkshop();
                return;
            }
            // O palco continua igual; só o carro muda entre itens da vitrine.
            if (workshopCamera != null) workshopCamera.enabled = false;
            if (workshopModel != null) harbor.LiberarVeiculoDePrevia(workshopModel);
            previewVehicleIndex = vehicleIndex;
            CostaVehicle source = cars[vehicleIndex];
            workshopModel = new CostaVehicle(harbor, transform, PreviewSite, 0, source.OriginalPaint, style: source.VisualStyle, preview: true, entregaOrla: source.TemAcabamentoDaOrla);
            long build = preparoConfirmado ?? (session.Online ? source.Build : (vehicleIndex < jobs.Account.mods.Length ? jobs.Account.mods[vehicleIndex] : 0));
            workshopModel.ApplyBuild(build);
            if (preparoConfirmado.HasValue) workshopModel.SetRunningLights(.65f);
            SetWorkshopLayer(workshopModel.Root);

            PrepararImagemDaOficina();
            if (workshopCamera == null)
            {
                workshopCamera = new GameObject("Showroom preview camera").AddComponent<Camera>();
                workshopCamera.transform.SetParent(transform, false);
            }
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
            // Motos ocupam a vitrine sem recortar guidão ou rodas; carros preservam a lente.
            enquadramentoDaVitrine = source.IsBike ? new(.72f, .96f, 4.36f) : new(.78f, 1.48f, 5.25f);
            previewSpin = 34f;
            UpdateShowroomCamera(animar: !preparoConfirmado.HasValue);
        }

        private void UpdateShowroomCamera(bool animar = true)
        {
            if (workshopCamera == null || workshopModel == null)
                return;
            if (animar) previewSpin = Mathf.Repeat(previewSpin + Time.unscaledDeltaTime * 22f, 360f);
            Vector3 focus = PreviewSite + new Vector3(0, enquadramentoDaVitrine.x, 0);
            Vector3 eye = focus + Quaternion.Euler(0, previewSpin, 0) * new Vector3(0, enquadramentoDaVitrine.y, enquadramentoDaVitrine.z);
            workshopCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye, Vector3.up));
            workshopCamera.enabled = true;
        }

        private void DrawDealership() => DrawVehicleShelf(myCars: false);

        private void DrawGarage() => DrawVehicleShelf(myCars: true);

        private void DrawVehicleShelf(bool myCars)
        {
            DrawServiceFrame(L("COSTA MOTORS · VEHICLES", "COSTA MOTORS · VEÍCULOS"), 430, temaPausa: true);
            try
            {
                if (overlay != (myCars ? FieldOverlay.Garage : FieldOverlay.Dealership) ||
                    AvailableListings == 0 || cars == null) return;
                bool enabled = GUI.enabled;
                bool busy = pendingWorkshopVehicle >= 0;
                GUI.enabled = enabled && !busy;
                bool buyTab = menu.GaragemBotao(new Rect(14, 51, 286, 43),
                    L("Buy", "Comprar"), 0x3D0401, !myCars, centralizar: true);
                bool garageTab = menu.GaragemBotao(new Rect(308, 51, 294, 43),
                    L("My vehicles", "Meus carros"), 0x3D0402, myCars, centralizar: true);
                GUI.enabled = enabled;
                if (myCars && buyTab || !myCars && garageTab)
                {
                    // As abas compartilham a vitrine, não as permissões dos guichês.
                    bool nextMyCars = !myCars;
                    PrepareVehicleShelf(nextMyCars);
                    overlay = nextMyCars ? FieldOverlay.Garage : FieldOverlay.Dealership;
                    return;
                }

                int ownedMask = CurrentOwnedVehicles;
                if (myCars) ProjetarColecao(ownedMask);
                int count = myCars ? totalDaColecao : 0;
                bool stillOwned = myCars && PossuiNaColecao(mascaraListada, garageSelection);
                if (myCars && !stillOwned && !busy)
                {
                    int first = FindFirstOwnedVehicle();
                    if (first != garageSelection)
                    {
                        garageSelection = first;
                        var (ordem, total) = PosicaoNaColecao(CostaDealership.Catalog, ownedMask, first);
                        garageFirst = FirstVisibleVehicle(ordem, total, garageFirst);
                        SetupVehiclePreview(first);
                    }
                }
                int listCount = myCars ? count : AvailableListings;
                ref int firstRow = ref (myCars ? ref garageFirst : ref dealerFirst);
                int lastFirst = Mathf.Max(0, listCount - VisibleGarageRows);
                firstRow = Mathf.Clamp(firstRow, 0, lastFirst);
                var list = new Rect(14, 137, 198, 210);
                menu.GaragemCartao(new Rect(14, 103, 198, 287));
                menu.GaragemCartao(new Rect(222, 103, 380, 287), painelPrincipal: true);
                menu.GaragemTexto(new Rect(22, 103, 184, 31), myCars
                    ? L($"OWNED  {count}/{AvailableListings}", $"COLEÇÃO  {count}/{AvailableListings}")
                    : L($"CATALOG  ·  {AvailableListings}", $"CATÁLOGO  ·  {AvailableListings}"));

                GUI.enabled = enabled && !busy;
                if (GUI.enabled) ScrollVehicleShelf(list, ref firstRow, lastFirst);
                GUI.enabled = enabled && !busy && vehicleListSwipeFrame != Time.frameCount;
                int fimVisivel = Mathf.Min(listCount, firstRow + VisibleGarageRows);
                for (int ordinal = firstRow; ordinal < fimVisivel; ordinal++)
                {
                    int i = myCars ? indicesDaColecao[ordinal] : ordinal;
                    var item = CostaDealership.Catalog[i];
                    int row = ordinal - firstRow;
                    bool selected = myCars ? item.VehicleIndex == garageSelection : i == dealerSelection;
                    if (!menu.GaragemBotao(new Rect(20, list.y + row * 42f, 184, 39),
                        item.Name, 0x3D0500 + item.VehicleIndex, selected) || selected) continue;
                    if (myCars)
                    {
                        garageSelection = item.VehicleIndex;
                        dealerMessage = "";
                        SetupVehiclePreview(garageSelection);
                    }
                    else SelectDealerListing(i);
                }

                GUI.enabled = enabled && !busy && firstRow > 0;
                if (menu.GaragemBotao(new Rect(20, 349, 46, 39), "‹", 0x3D0403, centralizar: true))
                    firstRow--;
                GUI.enabled = enabled && !busy && firstRow < lastFirst;
                if (menu.GaragemBotao(new Rect(158, 349, 46, 39), "›", 0x3D0404, centralizar: true))
                    firstRow++;
                GUI.enabled = enabled;
                if (listCount > 0)
                    menu.GaragemTexto(new Rect(72, 349, 80, 39),
                        $"{firstRow + 1}–{Mathf.Min(listCount, firstRow + VisibleGarageRows)}/{listCount}");

                if (!myCars)
                    DrawVehicleForSale(enabled, busy);
                else if (listCount == 0)
                {
                    menu.GaragemTexto(new Rect(236, 151, 346, 38),
                        L("Your garage is empty.", "Sua garagem está vazia."), destaque: true);
                    menu.GaragemTexto(new Rect(236, 192, 346, 34),
                        L("Browse vehicles in the Buy tab.", "Confira os veículos na aba Comprar."));
                }
                else
                    DrawOwnedVehicle(enabled, busy);

                GUI.enabled = enabled;
                if (overlay != (myCars ? FieldOverlay.Garage : FieldOverlay.Dealership)) return;
                string status = busy
                    ? L("Waiting for confirmation from the host…", "Aguardando confirmação do anfitrião…")
                    : session.Online && string.IsNullOrEmpty(dealerMessage) ? session.CurrentNotice : dealerMessage;
                int vault = myCars ? (session.Online ? session.TerritoryVault : jobs.Account.territoryVault) : 0;
                if (vault > 0)
                {
                    GUI.enabled = enabled && !busy;
                    if (menu.GaragemBotao(new Rect(14, 391, 198, 35), L($"Vault  +${vault:N0}", $"Cofre  +${vault:N0}"), 0x3D0205))
                        CollectTerritoryVault();
                    GUI.enabled = enabled;
                }
                menu.GaragemTexto(new Rect(vault > 0 ? 223 : 16, 393, vault > 0 ? 377 : 584, 32), status ?? "");
            }
            finally { EndServiceFrame(); }
        }

        private void ScrollVehicleShelf(Rect bounds, ref int first, int last)
        {
            var evento = Event.current;
            if (evento.type == EventType.ScrollWheel && bounds.Contains(evento.mousePosition) && evento.delta.y != 0)
            {
                first = Mathf.Clamp(first + (evento.delta.y > 0f ? 1 : -1), 0, last);
                evento.Use();
            }
            if (evento.type != EventType.Repaint) return;
            if (vehicleListSwipeFrame != Time.frameCount &&
                CostaUi.ConcluiuArrasto && bounds.Contains(CostaUi.InicioDoArrasto))
            {
                Vector2 delta = CostaUi.Position - CostaUi.InicioDoArrasto;
                if (Mathf.Abs(delta.y) >= 24f && Mathf.Abs(delta.y) > Mathf.Abs(delta.x))
                {
                    first = Mathf.Clamp(first - (int)Mathf.Sign(delta.y) *
                        Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(delta.y) / 42f), 1, VisibleGarageRows), 0, last);
                    vehicleListSwipeFrame = Time.frameCount;
                }
            }
        }

        private void DrawVehicleForSale(bool enabled, bool busy)
        {
            var item = CostaDealership.Catalog[dealerSelection];
            bool own = (CurrentOwnedVehicles & (1 << item.VehicleIndex)) != 0;
            bool aqui = CanOpenDealership();
            bool canBuy = !own && aqui;
            int preco = session.Online ? item.Price : CotarNaCidade(item.Price, 2);
            DrawVehicleShelfDetail(item, own ? L("In your garage", "Na sua garagem") : $"${preco:N0}");
            if (own)
            {
                GUI.enabled = enabled && !busy;
                if (menu.GaragemBotao(new Rect(233, 342, 357, 43), L("View in My vehicles", "Ver em Meus carros"),
                    0x3D1105, destaque: true, centralizar: true))
                {
                    PrepareVehicleShelf(myCars: true, preferido: item.VehicleIndex);
                    overlay = FieldOverlay.Garage;
                }
                GUI.enabled = enabled;
            }
            else if (!aqui)
                menu.GaragemTexto(new Rect(234, 342, 355, 37), L("Buy at a Costa Motors dealership.", "Compre numa concessionária Costa Motors."));
            else if (canBuy)
            {
                GUI.enabled = enabled && !busy;
                if (menu.GaragemBotao(new Rect(233, 342, 134, 43), dealerBank ? L("Bank", "Banco") : L("Cash", "Dinheiro"), 0x3D1103, centralizar: true))
                {
                    dealerBank = !dealerBank;
                    CancelarConfirmacaoCompra();
                }
                bool confirm = CompraAguardando(CompraImportante.Veiculo, item.VehicleIndex, 0, dealerBank, preco);
                if (menu.GaragemBotao(new Rect(375, 342, 215, 43),
                    (confirm ? L("Confirm", "Confirmar") : L("Buy", "Comprar")) + $"  ${preco:N0}", 0x3D1104, destaque: true, centralizar: true)
                    && ConfirmarCompraImportante(CompraImportante.Veiculo, item.VehicleIndex, 0, dealerBank, preco))
                    BuyDealershipVehicle(item, preco);
                GUI.enabled = enabled;
            }
        }

        private void DrawOwnedVehicle(bool enabled, bool busy)
        {
            if (!CostaDealership.FindListing(garageSelection, out var item)) return;
            bool achado = !session.Online && CostaAchadosVeiculares24.DescobertaAssociada(jobs.Account.segredos24, garageSelection);
            DrawVehicleShelfDetail(item, achado ? L("Special discovery", "Achado especial") : L("Owned", "Veículo próprio"));
            if (!CanOpenGarage())
            {
                menu.GaragemTexto(new Rect(234, 342, 355, 37), L("Collect at a garage or a pickup point.", "Retire numa garagem ou ponto de entrega."));
                return;
            }
            GUI.enabled = enabled && !busy;
            if (ContextoDaChaveLocalizadora() && menu.GaragemBotao(new Rect(462, 112, 127, 36),
                L("Ready to drive", "Pronto pra sair"), 0x3D0207, centralizar: true))
            {
                SugerirCarroPronto();
                GUI.enabled = enabled;
                return;
            }
            bool temChave = BuscarCarroParaChave(garageSelection, out _);
            if (menu.GaragemBotao(new Rect(233, 342, temChave ? 116 : 183, 43),
                temChave ? L("Collect", "Retirar") : L("Collect", "Retirar veículo"), 0x3D0203, destaque: true, centralizar: true))
                SummonOwnedVehicle(garageSelection);
            if (menu.GaragemBotao(new Rect(temChave ? 357 : 424, 342, temChave ? 107 : 166, 43),
                temChave ? L("Workshop", "Oficina") : L("Workshop", "Abrir oficina"), 0x3D0204, centralizar: true))
                SummonOwnedVehicle(garageSelection, enterAfter: true);
            if (temChave && menu.GaragemBotao(new Rect(472,342,118,43), L("Locate car", "Sinalizar"),
                0x3D0206, centralizar: true)) SinalizarCarroDaChave(garageSelection);
            GUI.enabled = enabled;
        }

        private void SugerirCarroPronto()
        {
            if (!ContextoDaChaveLocalizadora() || overlay != FieldOverlay.Garage || !CanOpenGarage())
                return;
            int melhorNota = -1, melhorIndice = -1;
            CostaDealership.Listing indicado = default;
            var estadoIndicado = default(CostaCondicaoVeicular.Estado);
            foreach (var modelo in CostaDealership.Catalog)
            {
                int i = modelo.VehicleIndex;
                if ((uint)i >= (uint)cars.Length || !PossuiNaColecao(jobs.Account.ownedVehicles,i)) continue;
                var carro = cars[i];
                if (carro?.Root == null || !carro.Root.gameObject.activeInHierarchy || carro.Wrecked ||
                    carro.FuelBurning || carro.AcrobaciaPendente || carro == RebocadoGuinchoRealSolo ||
                    VeiculoOcupadoPelaDupla(carro))
                    continue;
                var estado = CostaLedger.EstadoDaFrota(jobs.Account,i);
                Vector3 d = carro.Root.position-player.transform.position;
                float distancia2 = d.sqrMagnitude;
                // Outro piso não conta como carro à mão, mesmo que o GPS esteja em cima.
                if (Mathf.Abs(d.y) > 1.25f) distancia2 += 625f;
                int nota = CostaProntidaoDaGaragem.Nota(estado.Combustivel,estado.desgaste,
                    Mathf.Max(carro.Damage.x,carro.Damage.y),carro.SignedSpeed,distancia2,carro.TireMask == 0);
                if (nota <= melhorNota) continue;
                melhorNota = nota; melhorIndice = i; indicado = modelo; estadoIndicado = estado;
            }
            if (melhorIndice < 0)
            {
                dealerMessage = L("No parked vehicle in good condition.", "Nenhum veículo parado em boas condições.");
                return;
            }
            int tanque = Mathf.RoundToInt(estadoIndicado.Combustivel * 100f);
            int desgaste = Mathf.RoundToInt(estadoIndicado.desgaste * 100f);
            PrepareVehicleShelf(true, melhorIndice);
            dealerMessage = L($"Suggested: {indicado.Name} · Fuel {tanque}% · Wear {desgaste}%",
                $"Sugestão: {indicado.Name} · Tanque {tanque}% · Desgaste {desgaste}%");
        }

        private void DrawVehicleShelfDetail(CostaDealership.Listing item, string subtitle)
        {
            if (workshopImage != null && previewVehicleIndex == item.VehicleIndex)
                GUI.DrawTexture(new Rect(231, 111, 361, 157), workshopImage, ScaleMode.ScaleToFit);
            menu.GaragemTexto(new Rect(233, 270, 357, 29), item.Name, destaque: true);
            string speed = (uint)item.VehicleIndex < (uint)cars.Length && cars[item.VehicleIndex] != null
                ? $"  ·  {cars[item.VehicleIndex].TopSpeed * 3.6f:0} km/h" : "";
            menu.GaragemTexto(new Rect(234, 298, 354, 27), subtitle + speed);
        }

        private void BuyDealershipVehicle(CostaDealership.Listing listing, int cotacao)
        {
            if (session.Online)
            {
                session.DealerRequest(listing.VehicleIndex, dealerBank);
                return;
            }
            if (jobs.Ledger.GravacaoOcupada)
            {
                dealerMessage = L("Saving progress. Try again in a moment.", "Salvando o progresso. Tente de novo em instantes.");
                return;
            }
            if ((dealerBank ? jobs.Account.personal : jobs.Account.cash) < cotacao)
            {
                dealerMessage = L("Insufficient funds.", "Saldo insuficiente.");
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
                dealerMessage = L("Could not save the purchase. Try again.", "Não foi possível salvar a compra. Tente de novo.");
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
            float agora = Time.unscaledTime;
            if (agora < nextGarageSummonAt)
            {
                int segundos = Mathf.Max(1, Mathf.CeilToInt(nextGarageSummonAt - agora));
                dealerMessage = L($"Try garage delivery again in {segundos}s.", $"Tente retirar o carro novamente em {segundos}s.");
                ShowWorldNotice(dealerMessage);
                return;
            }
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
            if (vehicle.FuelBurning || enterAfter && (!vehicle.Customizable || vehicle.Wrecked))
            {
                dealerMessage = vehicle.FuelBurning
                    ? (enterAfter
                        ? L("This vehicle is on fire. It cannot enter the workshop.", "O veículo está em chamas. Não pode entrar na oficina.")
                        : L("This vehicle is on fire. You cannot collect it now.", "O veículo está em chamas. Não pode ser retirado agora."))
                    : L("This vehicle cannot enter the workshop.", "Este veículo não pode entrar na oficina.");
                return;
            }
            if (CostaDealership.TryFindDeliverySpot(player.transform.position, yaw, out Vector3 spot, out float heading,
                oficina: enterAfter, cabeVeiculo: (destino, rumo) =>
                    (!enterAfter || CostaBuildTuning.AtWorkshop(destino)) &&
                    vehicle.PodeRestaurarEm(destino, Quaternion.Euler(0, rumo, 0), null)))
            {
                if (!jobs.Ledger.SetGarageVehicle(jobs.Account, vehicleIndex))
                {
                    dealerMessage = L("Could not save the selected vehicle. Try again.", "Não foi possível salvar o veículo selecionado. Tente de novo.");
                    ShowWorldNotice(dealerMessage);
                    return;
                }
                nextGarageSummonAt = Time.unscaledTime + 4f;
                vehicle.ApplyBuild(jobs.Account.mods[vehicleIndex]);
                vehicle.ApplyNetwork(spot, heading, 0f, true);
                Physics.SyncTransforms();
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
                dealerMessage = enterAfter
                    ? L("Workshop bay blocked. Clear the entrance.", "Vaga da oficina bloqueada. Libere a entrada.")
                    : L("No clear pickup bay. Try a more open spot.", "Sem vaga livre. Tente num local mais aberto.");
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
