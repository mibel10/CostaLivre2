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
        private int referenciaDaVitrine = -1;
        private bool compararVitrine, compararMeusAjustes;
        private (CostaVehicle Referencia,CostaVehicle Atual,long Antes,long Depois,bool Pt) chaveCompararVitrine;
        private readonly string[] linhasCompararVitrine = new string[4];
        private CostaProntidaoDaGaragem.TextoDeVelocidade textoVelocidadePrateleira;
        private CostaProntidaoDaGaragem.TextoDaFicha textoDaFichaVeicular;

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
        private float ultimoGiroDaVitrine = float.NaN;
        private int vistaDaVitrine;
        private bool arrastaVitrine,arrastaVitrineMouse;
        private int carroDoGiroVitrine=-1,quadroDoInicioGiroVitrine=-1;
        private Vector2 inicioDoGiroVitrine;
        private float anguloInicialVitrine;

        private int quadroDaVitrine = -2;
        private Vector3 enquadramentoDaVitrine = new(.78f, 1.48f, 5.25f);

        private long CurrentOwnedVehicles => session.Online ? (long)(uint)session.OwnedVehicles : jobs.Account.OwnedVehiclesMask;

        private static int AvailableListings => CostaDealership.Catalog.Length;
        private readonly int[] indicesDaColecao = new int[AvailableListings];
        private readonly int[] indicesDaVenda=new int[AvailableListings];
        private int filtroDaVenda,chaveFiltroDaVenda,totalDaVenda;
        private long chaveMascaraDaVenda;
        private bool vendaProjetada;

        private void ProjetarVenda(long possuidos)
        {
            if(vendaProjetada&&chaveMascaraDaVenda==possuidos&&chaveFiltroDaVenda==filtroDaVenda)return;
            vendaProjetada=true;chaveMascaraDaVenda=possuidos;chaveFiltroDaVenda=filtroDaVenda;
            totalDaVenda=0;
            for(int i=0;i<AvailableListings;i++)
            {
                int vIdx = CostaDealership.Catalog[i].VehicleIndex;
                // Slots locais (> NetworkGarageSize - 1) ficam disponíveis apenas no modo solo.
                if (session.Online && vIdx >= CostaVehicle.NetworkGarageSize) continue;
                if (CostaProntidaoDaGaragem.NoFiltroDoCatalogo(possuidos, vIdx, filtroDaVenda))
                    indicesDaVenda[totalDaVenda++] = i;
            }
        }

        private int OrdinalDaVenda()
        {
            return CostaProntidaoDaGaragem.OrdemDaSelecao(indicesDaVenda,totalDaVenda,dealerSelection);
        }

        private bool AjustarVenda(long possuidos,bool abrir)
        {
            ProjetarVenda(possuidos);
            if(totalDaVenda==0)
            {
                dealerFirst=0;
                CancelarConfirmacaoCompra();
                compararVitrine=false;
                arrastaVitrine=arrastaVitrineMouse=false;
                if(workshopCamera!=null&&workshopCamera.enabled)workshopCamera.enabled=false;
                return false;
            }
            int ordinal=OrdinalDaVenda();
            if(ordinal<0)
            {
                CancelarConfirmacaoCompra();
                dealerSelection=indicesDaVenda[0];ordinal=0;
                dealerMessage="";
                compararVitrine=false;
                SetupVehiclePreview(CostaDealership.Catalog[dealerSelection].VehicleIndex);
            }
            else if(abrir||!compararVitrine&&previewVehicleIndex!=CostaDealership.Catalog[dealerSelection].VehicleIndex)
                SetupVehiclePreview(CostaDealership.Catalog[dealerSelection].VehicleIndex);
            dealerFirst=FirstVisibleVehicle(ordinal,totalDaVenda,dealerFirst);
            return true;
        }

        private int totalDaColecao;
        private long chaveDaColecao, mascaraListada;
        private bool colecaoProjetada;

        private void ProjetarColecao(long possuidos)
        {
            if (colecaoProjetada && chaveDaColecao == possuidos) return;
            colecaoProjetada = true;
            chaveDaColecao = possuidos;
            totalDaColecao = 0;
            mascaraListada = 0;
            for (int i = 0; i < AvailableListings; i++)
            {
                int vIdx = CostaDealership.Catalog[i].VehicleIndex;
                if (session.Online && vIdx >= CostaVehicle.NetworkGarageSize) continue;
                long bit = 1L << vIdx;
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
            int selecionado = CostaDealership.Catalog[index].VehicleIndex;
            if (compararVitrine && selecionado == referenciaDaVitrine) compararVitrine = false;
            if (!compararVitrine) SetupVehiclePreview(selecionado);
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
            PrepareVehicleShelf(myCars: true, preferido: session.Online ? -1 : menu.FavoritoDaCapa);
            OpenOverlay(FieldOverlay.Garage);
        }

        private void PrepareVehicleShelf(bool myCars, int preferido = -1)
        {
            CancelarConfirmacaoCompra();
            dealerMessage = "";
            vehicleListSwipeFrame = -1;
            compararVitrine = compararMeusAjustes = false;
            referenciaDaVitrine = -1;
            if (!myCars)
            {
                AjustarVenda(CurrentOwnedVehicles,abrir:true);
                return;
            }
            long possuidos = CurrentOwnedVehicles;
            if (PossuiNaColecao(possuidos, preferido) && CostaDealership.FindListing(preferido, out _)) garageSelection = preferido;
            else if (!PossuiNaColecao(possuidos, garageSelection) || !CostaDealership.FindListing(garageSelection, out _))
                garageSelection = FindFirstOwnedVehicle();
            var (ordinal, count) = PosicaoNaColecao(CostaDealership.Catalog, possuidos, garageSelection);
            garageFirst = FirstVisibleVehicle(ordinal, count, garageFirst);
            SetupVehiclePreview(garageSelection);
        }

        private static bool PossuiNaColecao(long possuidos, int veiculo) =>
            (uint)veiculo < 64u && (possuidos & (1L << veiculo)) != 0;

        private static (int Ordinal, int Total) PosicaoNaColecao(
            CostaDealership.Listing[] catalogo, long possuidos, int selecionado)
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
            long mask = CurrentOwnedVehicles;
            int ativo = session.Online ? -1 : jobs.Account.activeGarageVehicle;
            if (!session.Online && PossuiNaColecao(mask, ativo) && CostaDealership.FindListing(ativo, out _))
                return ativo;
            for (int i = 0; i < AvailableListings; i++)
            {
                int idx = CostaDealership.Catalog[i].VehicleIndex;
                if (session.Online && idx >= CostaVehicle.NetworkGarageSize) continue;
                if ((mask & (1L << idx)) != 0)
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
            CostaVehicle source=cars[vehicleIndex];
            long build=CostaProntidaoDaGaragem.PreparoDaPrevia(session.Online,
                session.Online?0L:jobs?.Account?.OwnedVehiclesMask??0L,vehicleIndex,
                session.Online?null:jobs?.Account?.mods,preparoConfirmado);
            arrastaVitrine=arrastaVitrineMouse=false;
            bool prateleira=!preparoConfirmado.HasValue&&overlay is FieldOverlay.Dealership or FieldOverlay.Garage;
            bool temModelo=workshopCamera!=null&&workshopImage!=null&&workshopModel?.Root!=null;
            if(temModelo&&CostaProntidaoDaGaragem.ReusarModeloDaVitrine(prateleira,temModelo,
                previewVehicleIndex==vehicleIndex,workshopModel.Build==build,
                workshopModel.VisualStyle==source.VisualStyle,workshopModel.OriginalPaint.Equals(source.OriginalPaint),
                workshopModel.TemAcabamentoDaOrla==source.TemAcabamentoDaOrla))
            {
                quadroDaVitrine=Time.frameCount;
                UpdateShowroomCamera(animar:false);
                return;
            }
            // O palco continua igual; só o carro muda entre itens da vitrine.
            if(workshopCamera!=null)workshopCamera.enabled=false;
            if(workshopModel!=null)harbor.LiberarVeiculoDePrevia(workshopModel);
            previewVehicleIndex=vehicleIndex;
            workshopModel=new CostaVehicle(harbor,transform,PreviewSite,0,source.OriginalPaint,style:source.VisualStyle,
                preview:true,entregaOrla:source.TemAcabamentoDaOrla);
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
            Color corDaPrevia=source.CorDaPrevia(build);
            var fundo=CostaProntidaoDaGaragem.FundoDaVitrine(corDaPrevia.r,corDaPrevia.g,corDaPrevia.b,source.IsBike);
            workshopCamera.backgroundColor=new Color(fundo.R,fundo.G,fundo.B);
            workshopCamera.nearClipPlane = 0.08f;
            workshopCamera.farClipPlane = 16f;
            workshopCamera.fieldOfView = 42f;
            workshopCamera.allowHDR = false;
            workshopCamera.allowMSAA = false;
            // Motos ocupam a vitrine sem recortar guidão ou rodas; carros preservam a lente.
            enquadramentoDaVitrine = source.IsBike ? new(.72f, .96f, 4.36f) : new(.78f, 1.48f, 5.25f);
            if(vistaDaVitrine!=4||!float.IsFinite(previewSpin))previewSpin=34f;
            ultimoGiroDaVitrine = float.NaN;
            UpdateShowroomCamera(animar: !preparoConfirmado.HasValue);
        }

        private void UpdateShowroomCamera(bool animar = true)
        {
            if (workshopCamera == null || workshopModel == null)
                return;
            bool naVitrine = overlay is FieldOverlay.Dealership or FieldOverlay.Garage;
            if (overlay == FieldOverlay.Dealership && (compararVitrine||vendaProjetada&&totalDaVenda==0))
            {
                if(workshopCamera.enabled)workshopCamera.enabled=false;
                return;
            }
            if (animar)
            {
                if (naVitrine && (vistaDaVitrine is >=1 and <=3 or 5))
                    previewSpin = AnguloDaVitrine(vistaDaVitrine);
                else if ((!naVitrine || vistaDaVitrine==0)&&(!naVitrine || !menu.ReduzirMovimento)&&
                    !arrastaVitrine&&!arrastaVitrineMouse)
                    previewSpin = Mathf.Repeat(previewSpin + Time.unscaledDeltaTime * 22f, 360f);
            }
            if (naVitrine && workshopImage != null && !workshopImage.IsCreated())
            {
                float agora = Time.unscaledTime;
                if (!Application.isFocused || agora < proximaRecuperacaoDaOficina)
                {
                    if(workshopCamera.enabled)workshopCamera.enabled=false;
                    return;
                }
                if (!workshopImage.Create())
                {
                    proximaRecuperacaoDaOficina = agora + .5f;
                    if(workshopCamera.enabled)workshopCamera.enabled=false;
                    return;
                }
                proximaRecuperacaoDaOficina = 0f;
                quadroDaVitrine = Time.frameCount;
            }
            float fovDaVitrine=CostaProntidaoDaGaragem.FovDaVitrine(naVitrine?vistaDaVitrine:0);
            if(workshopCamera.fieldOfView!=fovDaVitrine)
            {
                workshopCamera.fieldOfView=fovDaVitrine;
                quadroDaVitrine=Time.frameCount;
            }
            if (ultimoGiroDaVitrine != previewSpin)
            {
                quadroDaVitrine = Time.frameCount;
                Vector3 focus = PreviewSite + new Vector3(0, enquadramentoDaVitrine.x, 0);
                Vector3 eye = focus + Quaternion.Euler(0, previewSpin, 0) * new Vector3(0, enquadramentoDaVitrine.y, enquadramentoDaVitrine.z);
                workshopCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye, Vector3.up));
                ultimoGiroDaVitrine = previewSpin;
            }
            // A troca pode vir do OnGUI, depois de renderizar o quadro atual.
            // Mantenha também o quadro seguinte, sem perder a primeira imagem.
            bool deveRenderizar=!naVitrine||Time.frameCount<=quadroDaVitrine+1;
            if(workshopCamera.enabled!=deveRenderizar)workshopCamera.enabled=deveRenderizar;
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

                long ownedMask = CurrentOwnedVehicles;
                if(myCars)ProjetarColecao(ownedMask);
                else
                {
                    bool mudou=!vendaProjetada||chaveMascaraDaVenda!=ownedMask||chaveFiltroDaVenda!=filtroDaVenda;
                    ProjetarVenda(ownedMask);
                    if(!busy&&(mudou||OrdinalDaVenda()<0&&totalDaVenda>0))AjustarVenda(ownedMask,abrir:false);
                }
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
                int listCount = myCars ? count : totalDaVenda;
                ref int firstRow = ref (myCars ? ref garageFirst : ref dealerFirst);
                int lastFirst = Mathf.Max(0, listCount - VisibleGarageRows);
                firstRow = Mathf.Clamp(firstRow, 0, lastFirst);
                var list = new Rect(14, 137, 198, 210);
                menu.GaragemCartao(new Rect(14, 103, 198, 287));
                menu.GaragemCartao(new Rect(222, 103, 380, 287), painelPrincipal: true);
                bool zeravel = myCars && PodeZerarViagem(garageSelection);
                if(myCars)
                    menu.GaragemTexto(new Rect(22,103,zeravel?83:184,31),zeravel?$"{count}/{AvailableListings}":
                        L($"OWNED  {count}/{AvailableListings}",$"COLEÇÃO  {count}/{AvailableListings}"));
                else
                {
                    string filtro=filtroDaVenda switch
                    {
                        1=>L($"Missing · {listCount} ▾",$"Faltam · {listCount} ▾"),
                        2=>L($"Owned · {listCount} ▾",$"Já tenho · {listCount} ▾"),
                        _=>L($"All · {listCount} ▾",$"Todos · {listCount} ▾")
                    };
                    GUI.enabled=enabled&&!busy;
                    if(menu.GaragemBotao(new Rect(20,104,184,31),filtro,0x3D0406,filtroDaVenda!=0,centralizar:true))
                    {
                        filtroDaVenda=(filtroDaVenda+1)%3;dealerFirst=0;
                        CancelarConfirmacaoCompra();compararVitrine=false;
                        AjustarVenda(ownedMask,abrir:true);
                        GUI.enabled=enabled;return;
                    }
                    GUI.enabled=enabled;
                }
                if (zeravel)
                {
                    GUI.enabled = enabled && !busy;
                    if (menu.GaragemBotao(new Rect(106, 104, 100, 31), L("Reset trip", "Zerar viagem"),
                        0x3D0405, centralizar: true)) ZerarViagemSelecionada(garageSelection);
                    GUI.enabled = enabled;
                }

                GUI.enabled = enabled && !busy;
                if (GUI.enabled) ScrollVehicleShelf(list, ref firstRow, lastFirst);
                GUI.enabled = enabled && !busy && vehicleListSwipeFrame != Time.frameCount;
                int fimVisivel = Mathf.Min(listCount, firstRow + VisibleGarageRows);
                for (int ordinal = firstRow; ordinal < fimVisivel; ordinal++)
                {
                    int i = myCars ? indicesDaColecao[ordinal] : indicesDaVenda[ordinal];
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

                if(!myCars&&listCount>0&&(busy||OrdinalDaVenda()>=0))
                    DrawVehicleForSale(enabled,busy);
                else if(!myCars)
                {
                    menu.GaragemTexto(new Rect(236,151,346,38),L("No vehicles in this filter.","Nenhum carro neste filtro."),destaque:true);
                    menu.GaragemTexto(new Rect(236,191,346,32),L("Select the catalog filter to change it.","Use o filtro do catálogo para mudar."));
                }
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
                    ? session.ResultadoDaOficina(pendingWorkshopVehicle, pendingWorkshopTransaction) == 1
                        ? L("Delivery confirmed · waiting for vehicle…", "Entrega confirmada · sincronizando veículo…")
                        : L("Waiting for confirmation from the host…", "Aguardando confirmação do anfitrião…")
                    : session.Online && string.IsNullOrEmpty(dealerMessage) ? session.CurrentNotice : dealerMessage;
                if(!myCars&&!busy&&string.IsNullOrEmpty(status)&&listCount==0)
                    status=L("Filters never change ownership.","O filtro não altera sua coleção.");
                if (!myCars && !busy && string.IsNullOrEmpty(status))
                    status = referenciaDaVitrine < 0 ? L("Pin a model to compare.", "Fixe um modelo para comparar.") :
                        referenciaDaVitrine == CostaDealership.Catalog[dealerSelection].VehicleIndex ?
                            L("Now select another model.", "Agora escolha outro modelo.") :
                            compararVitrine ? compararMeusAjustes&&IsSinglePlayer?
                                L("Saved tuning on owned cars; stock otherwise.", "Ajustes salvos nos próprios; demais originais."):
                                L("Reference → selected model · stock", "Referência → modelo selecionado · original") :
                            L("Compare the pinned and selected models.", "Compare o modelo fixado e o selecionado.");
                if (myCars && !busy && string.IsNullOrEmpty(status))
                    status = session.Online&&listCount>0?
                        L("Stock preview · Host applies your tuning on collection.",
                          "Prévia original · Seus ajustes são aplicados na retirada.") : DicaDaMetaEco(garageSelection);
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
            bool own = (CurrentOwnedVehicles & (1L << item.VehicleIndex)) != 0;
            bool aqui = CanOpenDealership();
            bool canBuy = !own && aqui;
            int preco = session.Online ? item.Price : CotarNaCidade(item.Price, 2);
            bool podeComparar = cars != null && CostaProntidaoDaGaragem.ComparacaoValida(referenciaDaVitrine,
                item.VehicleIndex, cars.Length) && cars[referenciaDaVitrine] != null && cars[item.VehicleIndex] != null;
            if (compararVitrine && !podeComparar)
            {
                compararVitrine = false;
                if (previewVehicleIndex != item.VehicleIndex) SetupVehiclePreview(item.VehicleIndex);
            }
            DrawVehicleShelfDetail(item, own ? L("In your garage", "Na sua garagem") : $"${preco:N0}",
                mostrarVitrine: !compararVitrine);
            if (compararVitrine) DesenharComparacaoVitrine(item.VehicleIndex,enabled&&!busy);
            GUI.enabled = enabled && !busy;
            if (menu.GaragemBotao(new Rect(388, 112, 71, 36),
                referenciaDaVitrine == item.VehicleIndex ? L("Ref. ✓", "Ref. ✓") : L("Pin", "Fixar"),
                0x3D1110, referenciaDaVitrine == item.VehicleIndex, centralizar: true))
            {
                referenciaDaVitrine = item.VehicleIndex;
                if (compararVitrine)
                {
                    compararVitrine = false;
                    if (previewVehicleIndex != item.VehicleIndex) SetupVehiclePreview(item.VehicleIndex);
                    else { quadroDaVitrine = Time.frameCount; UpdateShowroomCamera(animar: false); }
                }
                dealerMessage = L("Reference set. Select another vehicle.", "Referência fixada. Escolha outro veículo.");
            }
            GUI.enabled = enabled && !busy && podeComparar && referenciaDaVitrine != item.VehicleIndex;
            if (menu.GaragemBotao(new Rect(462, 112, 127, 36),
                compararVitrine ? L("Show car", "Ver carro") : L("Compare", "Comparar"),
                0x3D1111, compararVitrine, centralizar: true))
            {
                compararVitrine = !compararVitrine;
                if (compararVitrine) { if (workshopCamera != null) workshopCamera.enabled = false; }
                else if (previewVehicleIndex != item.VehicleIndex) SetupVehiclePreview(item.VehicleIndex);
                else { quadroDaVitrine = Time.frameCount; UpdateShowroomCamera(animar: false); }
            }
            GUI.enabled = enabled;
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

        private void DesenharComparacaoVitrine(int selecionado,bool habilitado)
        {
            if (!CostaDealership.FindListing(referenciaDaVitrine, out var modelo)) return;
            var referencia = cars[referenciaDaVitrine];
            var atual = cars[selecionado];
            bool solo=IsSinglePlayer&&jobs?.Account?.mods!=null&&!trocandoSlot;
            long possuidos=solo?jobs.Account.OwnedVehiclesMask:0L;
            bool podeAjustar=solo&&(PossuiNaColecao(possuidos,referenciaDaVitrine)||PossuiNaColecao(possuidos,selecionado));
            if(!podeAjustar)compararMeusAjustes=false;
            if(podeAjustar)
            {
                bool enabled=GUI.enabled;GUI.enabled=enabled&&habilitado;
                if(menu.GaragemBotao(new Rect(234,112,151,36),compararMeusAjustes?
                    L("My tuning","Meus ajustes"):L("Stock stats","De fábrica"),0x3D1113,compararMeusAjustes,centralizar:true))
                    compararMeusAjustes=!compararMeusAjustes;
                GUI.enabled=enabled;
            }
            else menu.GaragemTexto(new Rect(234,112,151,36),L("BASE STATS","DADOS DE FÁBRICA"),destaque:true);
            long[] mods=solo?jobs.Account.mods:null;
            long buildAntes=CostaProntidaoDaGaragem.PreparoComparado(compararMeusAjustes,possuidos,referenciaDaVitrine,mods);
            long buildDepois=CostaProntidaoDaGaragem.PreparoComparado(compararMeusAjustes,possuidos,selecionado,mods);
            var chave=(referencia,atual,buildAntes,buildDepois,Portuguese);
            if (chaveCompararVitrine != chave)
            {
                chaveCompararVitrine = chave;
                var antes=referencia.WorkshopPerformance(buildAntes);
                var depois=atual.WorkshopPerformance(buildDepois);
                Linha(0, L("Speed", "Velocidade"), antes.Kmh, depois.Kmh, "km/h", true);
                Linha(1, L("Launch", "Arranque"), antes.Accel, depois.Accel, "m/s²", false);
                Linha(2, L("Brake", "Freio"), antes.Brake, depois.Brake, "m/s²", false);
                Linha(3, L("Corner", "Curva"), antes.Corner, depois.Corner, "m/s²", false);
            }
            string refInfo=L("Ref.: ","Ref.: ")+modelo.Name;
            if(compararMeusAjustes)
                refInfo+=PossuiNaColecao(possuidos,referenciaDaVitrine)?L(" · Saved"," · Salvo"):L(" · Stock"," · Original");
            menu.GaragemTexto(new Rect(234,151,354,20),refInfo);
            for (int i = 0; i < linhasCompararVitrine.Length; i++)
                menu.GaragemTexto(new Rect(234, CostaProntidaoDaGaragem.ComparacaoY(i), 354,
                    CostaProntidaoDaGaragem.ComparacaoLinha), linhasCompararVitrine[i]);
            menu.GaragemTexto(new Rect(234,CostaProntidaoDaGaragem.ComparacaoRodape,354,20),compararMeusAjustes?
                L("Saved tuning only · dry road, no nitro","Ajustes próprios · piso seco, sem nitro"):
                L("Dry road · no damage, tuning or nitro","Piso seco · sem dano, tuning ou nitro"));

            void Linha(int i, string nome, float a, float b, string unidade, bool inteiro)
            {
                var valor = CompararMedidaOficina(a, b, inteiro);
                string Formatar(int v) => inteiro ? v.ToString() : (v/10f).ToString("0.0");
                string sinal = valor.Sentido > 0 ? " ↑" : valor.Sentido < 0 ? " ↓" : " =";
                linhasCompararVitrine[i] = $"{nome}    {Formatar(valor.Antes)} → {Formatar(valor.Depois)} {unidade}{sinal}";
            }
        }

        private void DrawOwnedVehicle(bool enabled, bool busy)
        {
            if (!CostaDealership.FindListing(garageSelection, out var item)) return;
            bool achado = !session.Online && CostaAchadosVeiculares24.DescobertaAssociada(jobs.Account.segredos24, garageSelection);
            string descricao = achado ? L("Special discovery", "Achado especial") : L("Owned", "Veículo próprio");
            var estadoFisico=(uint)item.VehicleIndex<(uint)cars.Length?cars[item.VehicleIndex]:null;
            bool destroco=estadoFisico?.Wrecked==true,emChamas=estadoFisico?.FuelBurning==true;
            if (!achado && ContextoDasViagens && PossuiNaColecao(jobs.Account.OwnedVehiclesMask, item.VehicleIndex))
            {
                double metros = CostaLedger.EstadoDaFrota(jobs.Account, item.VehicleIndex).odometroMetros;
                int marco = CostaCondicaoVeicular.MarcoDaRodagem(metros);
                int proximo = CostaCondicaoVeicular.ProximoMarcoDaRodagem(metros);
                descricao = proximo == 0 ? L("100 km club", "Clube 100 km") :
                    marco == 0 ? L($"Next goal {proximo} km", $"Meta {proximo} km") :
                    L($"Club {marco} km · Next {proximo}", $"Clube {marco} km · Meta {proximo}");
            }
            if(emChamas)descricao=L("On fire · Wait","Em chamas · Aguarde");
            else if(destroco)descricao=L("Total loss · Garage recovery","Perda total · Recupere na garagem");
            else if(session.Online)descricao=L("Owned · stock","Próprio · Original");
            DrawVehicleShelfDetail(item, descricao,
                ResumoDaViagemDaGaragem(item.VehicleIndex),ResumoDaAutonomiaDaGaragem(item.VehicleIndex),
                alertaDaFicha:destroco||emChamas);
            int selo=ProgressoDoSelo(item.VehicleIndex);
            if(selo>0)
            {
                // Texto compacto no canto baixo da prévia do carro (não é
                // controle, não disputa foco nem cobre Retirar/Oficina).
                menu.GaragemTexto(new Rect(241,230,186,18),selo==2?
                    L("Precision ✓ · Session","Precisão ✓ · Sessão"):
                    L("Precision practice 1/2","Treino de precisão 1/2"),destaque:true);
            }
            // O carro escolhido aparece na capa e já vem selecionado ao
            // abrir uma garagem. Preferência local do slot, não compra nem entrega.
            if (!session.Online && IsSinglePlayer && !trocandoSlot && jobs?.Account != null &&
                CostaProntidaoDaGaragem.FavoritoValido(jobs.Account.OwnedVehiclesMask, item.VehicleIndex, CostaVehicle.GarageSize))
            {
                bool favorito = menu.FavoritoDaCapa == item.VehicleIndex;
                GUI.enabled = enabled && !busy;
                if (menu.GaragemBotao(new Rect(388, 112, 71, 36), favorito ? L("Cover ✓", "Capa ✓") :
                    L("Cover", "Capa"), 0x3D0210, favorito, centralizar: true) &&
                    menu.MarcarFavoritoDaCapa(jobs.Account, item.VehicleIndex))
                    dealerMessage = L("Selected for cover and garage.", "Selecionado para a capa e garagem.");
                GUI.enabled = enabled;
            }
            bool podeGps = CarroDaColecaoNoMapa(garageSelection, out _);
            if (!CanOpenGarage())
            {
                bool gpsGuiche=!podeGps&&ContextoGpsDaGaragem;
                menu.GaragemTexto(new Rect(234,342,podeGps||gpsGuiche?228:355,37),
                    L("Collect at a garage or a pickup point.","Retire numa garagem ou ponto de entrega."));
                if(podeGps||gpsGuiche)
                {
                    GUI.enabled=enabled&&!busy;
                    if(podeGps&&menu.GaragemBotao(new Rect(472,342,118,43),L("Car GPS","GPS carro"),
                        0x3D0209,centralizar:true))MarcarCarroDaColecao(garageSelection);
                    else if(gpsGuiche&&menu.GaragemBotao(new Rect(472,342,118,43),L("Garage GPS","GPS garagem"),
                        0x3D0211,centralizar:true))MarcarGaragemProxima();
                    GUI.enabled=enabled;
                }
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
            bool terceiro = temChave || podeGps;
            GUI.enabled=enabled&&!busy&&!emChamas;
            string retirada=emChamas?L("Wait","Aguarde"):destroco?L("Recover","Recuperar"):
                terceiro?L("Collect","Retirar"):L("Collect","Retirar veículo");
            if(menu.GaragemBotao(new Rect(233,342,terceiro?116:183,43),retirada,0x3D0203,destaque:true,centralizar:true))
                SummonOwnedVehicle(garageSelection);
            GUI.enabled=enabled&&!busy&&!destroco&&!emChamas;
            if(menu.GaragemBotao(new Rect(terceiro?357:424,342,terceiro?107:166,43),
                terceiro?L("Workshop","Oficina"):L("Workshop","Abrir oficina"),0x3D0204,centralizar:true))
                SummonOwnedVehicle(garageSelection,enterAfter:true);
            GUI.enabled=enabled&&!busy;
            if (temChave && menu.GaragemBotao(new Rect(472,342,118,43), L("Locate car", "Sinalizar"),
                0x3D0206, centralizar: true)) SinalizarCarroDaChave(garageSelection);
            else if (!temChave && podeGps && menu.GaragemBotao(new Rect(472,342,118,43),
                L("Car GPS", "GPS carro"), 0x3D0209, centralizar: true)) MarcarCarroDaColecao(garageSelection);
            GUI.enabled = enabled;
        }

        // Localizar não entrega nem conserta o veículo. Serve até na aba da
        // concessionária, mas não concede acesso a uma garagem fora do local.
        private bool CarroDaColecaoNoMapa(int indice, out Vector3 pos)
        {
            pos = default;
            if (overlay != FieldOverlay.Garage || !ContextoDaChaveLocalizadora() ||
                (!CanOpenGarage() && !CanOpenDealership()) || cityMap == null || cars == null ||
                (uint)indice >= (uint)cars.Length || !PossuiNaColecao(jobs.Account.OwnedVehiclesMask,indice) ||
                !CostaDealership.FindListing(indice,out _)) return false;
            var v = cars[indice];
            if (v?.Root == null || !v.Root.gameObject.activeInHierarchy || v.Wrecked || v.FuelBurning ||
                v.AcrobaciaPendente || v == RebocadoGuinchoRealSolo || VeiculoOcupadoPelaDupla(v)) return false;
            pos = v.Root.position;
            Vector3 d = pos - player.transform.position;
            return CostaProntidaoDaGaragem.Marcavel(d.x,d.y,d.z,v.SignedSpeed,pos.y);
        }

        private bool ContextoGpsDaGaragem=>worldReady&&enteredRun&&player!=null&&cityMap!=null&&
            overlay==FieldOverlay.Garage&&!trocandoSlot&&!worldLoading&&!worldLoadFailed&&!blockingWorldLoad&&
            !aplicativoSuspenso&&!pausedForFocus&&!deathScreen.BlocksGameplay&&!TransicaoDaSala;

        private void MarcarGaragemProxima()
        {
            if(!ContextoGpsDaGaragem)return;
            var rota=RotaVisualDaPartida(null);
            if(!CostaConversaDaRua.PodeMarcarDica(true,cityMap.Waypoint.HasValue,
                rota.Obrigatorio.HasValue,rota.Missao.HasValue))
            {dealerMessage=L("Current route kept. Clear the marker first.","Rota mantida. Limpe o marcador antes.");return;}
            Vector3 pos=player.transform.position;
            // Não oferecer uma rota terrestre atravessando o canal ou a
            // ilha: mantenha o mapa atual e explique como voltar à marina.
            if(EstouNaLancha||Mergulhando||CostaArquipelago.Ilha.Contains(new Vector2(pos.x,pos.z))||
                CostaArquipelago.Passarela.Contains(new Vector2(pos.x,pos.z)))
            {
                dealerMessage=L("Return to Santa Luz marina before marking a garage.",
                    "Volte à marina de Santa Luz antes de marcar uma garagem.");
                return;
            }
            Span<(float X,float Z)> guiches=stackalloc (float,float)[CostaEnderecos.Postos.Length+1];
            Vector3 original=CostaInteriorPlan.Garage.Entrance;
            guiches[0]=(original.x,original.z);
            for(int i=0;i<CostaEnderecos.Postos.Length;i++)
            {var p=CostaEnderecos.Guiche(i);guiches[i+1]=(p.x,p.z);}
            int escolhido=CostaProntidaoDaGaragem.GuicheMaisProximo(pos.x,pos.z,guiches);
            if(escolhido<0){dealerMessage=L("No garage route available.","Rota da garagem indisponível.");return;}
            Vector3 destino=escolhido==0?original:CostaEnderecos.Guiche(escolhido-1);
            string regiao=escolhido==0?"Santa Luz":CostaCity.Districts[escolhido-1].Name;
            if(!cityMap.Marcar(destino,L("Garage · ","Garagem · ")+regiao))
            {
                dealerMessage=L("Map cannot mark this garage yet.","O mapa ainda não pode marcar esta garagem.");
                return;
            }
            CloseOverlay();
            float direto=Vector2.Distance(new Vector2(pos.x,pos.z),new Vector2(destino.x,destino.z));
            string distancia=!float.IsFinite(direto)?"":direto>=1000f?$" · {direto/1000f:0.0} km":$" · {direto:0} m";
            ShowWorldNotice(L("Garage marked · ","Garagem marcada · ")+regiao+
                (distancia.Length>0?distancia+L(" straight line"," em linha reta"):""));
        }

        private void MarcarCarroDaColecao(int indice)
        {
            if (!CarroDaColecaoNoMapa(indice, out Vector3 pos) || !CostaDealership.FindListing(indice,out var modelo))
                return;
            var rota = RotaVisualDaPartida(null);
            if (!CostaConversaDaRua.PodeMarcarDica(true,cityMap.Waypoint.HasValue,
                rota.Obrigatorio.HasValue,rota.Missao.HasValue))
            {
                dealerMessage = L("Current route kept. Clear the marker first.", "Rota mantida. Limpe o marcador antes.");
                return;
            }
            if(!cityMap.Marcar(pos,L($"My vehicle: {modelo.Name}",$"Meu veículo: {modelo.Name}")))
            {
                dealerMessage=L("Map cannot mark this vehicle yet.","O mapa ainda não pode marcar este veículo.");
                return;
            }
            CloseOverlay();
            ShowWorldNotice(L("Parked vehicle marked on the map.", "Veículo estacionado marcado no mapa."));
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
                if ((uint)i >= (uint)cars.Length || !PossuiNaColecao(jobs.Account.OwnedVehiclesMask,i)) continue;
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

        private void ArrastarVitrine(Rect zona)
        {
            if(!GUI.enabled||pendingWorkshopVehicle>=0||!Application.isFocused)
            {arrastaVitrine=arrastaVitrineMouse=false;return;}
            var evento=Event.current;
            if(evento.type==EventType.Repaint)
            {
                if(CostaUi.IniciouArrasto&&quadroDoInicioGiroVitrine!=Time.frameCount&&zona.Contains(CostaUi.InicioDoArrasto))
                {
                    inicioDoGiroVitrine=CostaUi.InicioDoArrasto;anguloInicialVitrine=previewSpin;
                    arrastaVitrine=true;arrastaVitrineMouse=false;
                    carroDoGiroVitrine=previewVehicleIndex;quadroDoInicioGiroVitrine=Time.frameCount;
                }
                if(arrastaVitrine)
                {
                    // Uma troca de dedo/layout ou modelo não herda o arrasto anterior.
                    if(carroDoGiroVitrine!=previewVehicleIndex||!CostaUi.InicioDoArrasto.Equals(inicioDoGiroVitrine))
                    {arrastaVitrine=false;return;}
                    if(CostaUi.TouchPointer&&(CostaUi.PointerHeld||CostaUi.ConcluiuArrasto))
                        AplicarGiroDoDedo(CostaUi.Position);
                    if(!CostaUi.TouchPointer||CostaUi.ConcluiuArrasto||!CostaUi.PointerHeld)arrastaVitrine=false;
                }
                return;
            }
            if(CostaUi.TouchPointer||CostaTouch.Available)return;
            if(arrastaVitrineMouse&&carroDoGiroVitrine!=previewVehicleIndex)arrastaVitrineMouse=false;
            if(evento.type==EventType.MouseDown&&evento.button==0&&zona.Contains(evento.mousePosition))
            {
                inicioDoGiroVitrine=evento.mousePosition;anguloInicialVitrine=previewSpin;
                carroDoGiroVitrine=previewVehicleIndex;
                arrastaVitrineMouse=true;arrastaVitrine=false;evento.Use();
            }
            else if(arrastaVitrineMouse&&evento.type==EventType.MouseDrag)
            {AplicarGiroDoDedo(evento.mousePosition);evento.Use();}
            else if(arrastaVitrineMouse&&evento.type==EventType.MouseUp&&evento.button==0)
            {AplicarGiroDoDedo(evento.mousePosition);arrastaVitrineMouse=false;evento.Use();}
        }

        private void AplicarGiroDoDedo(Vector2 posicao)
        {
            Vector2 d=posicao-inicioDoGiroVitrine;
            if(!CostaProntidaoDaGaragem.GiroManual(anguloInicialVitrine,d.x,d.y,out float giro))return;
            bool mudouModo=vistaDaVitrine!=4;
            vistaDaVitrine=4;
            if(giro==previewSpin&&!mudouModo)return;
            previewSpin=giro;UpdateShowroomCamera(animar:false);
        }

        private static float AnguloDaVitrine(int vista) => vista switch { 1 => 0f, 2 => 90f, 3 => 180f, _ => 34f };
        private static int ProximaVistaDaVitrine(int vista)=>CostaProntidaoDaGaragem.ProximaVista(vista);
        private void DrawVehicleShelfDetail(CostaDealership.Listing item, string subtitle, string viagem=null,
            string autonomia=null,bool mostrarVitrine=true,bool alertaDaFicha=false)
        {
            if (mostrarVitrine && workshopImage != null && workshopImage.IsCreated() && previewVehicleIndex == item.VehicleIndex)
            {
                float alturaDaImagem=autonomia==null?157:137;
                GUI.DrawTexture(new Rect(231,111,361,alturaDaImagem),workshopImage,ScaleMode.ScaleToFit);
                ArrastarVitrine(new Rect(231,151,361,alturaDaImagem-40));
                bool habilitado = GUI.enabled;
                GUI.enabled = habilitado && pendingWorkshopVehicle < 0;
                string vista = vistaDaVitrine switch
                {
                    1 => L("View: Front", "Vista: Frente"),
                    2 => L("View: Side", "Vista: Lado"),
                    3 => L("View: Rear", "Vista: Trás"),
                    5 => CostaUi.NavigatingWithPad?L("View: Detail","Vista: Detalhe"):
                        L("Detail · Drag","Detalhe · Arraste"),
                    4 => CostaUi.NavigatingWithPad?L("View: Manual","Vista: Manual"):
                        L("Manual · Drag","Manual · Arraste"),
                    _ => !CostaUi.NavigatingWithPad?menu.ReduzirMovimento?L("Still · Drag","Parada · Arraste"):
                        L("Spin · Drag","Giro · Arraste"):
                        menu.ReduzirMovimento?L("View: Still","Vista: Parada"):L("View: Spin","Vista: Giro")
                };
                if (menu.GaragemBotao(new Rect(234, 112, 151, 36), vista, 0x3D0208, centralizar: true))
                {
                    arrastaVitrine=arrastaVitrineMouse=false;
                    vistaDaVitrine = ProximaVistaDaVitrine(vistaDaVitrine);
                    if (vistaDaVitrine != 0) previewSpin = AnguloDaVitrine(vistaDaVitrine);
                    UpdateShowroomCamera(animar: false);
                }
                GUI.enabled = habilitado;
            }
            else if (mostrarVitrine) menu.GaragemTexto(new Rect(234, 151, 354, 46), L("Preview unavailable", "Prévia indisponível"));
            float topo = autonomia == null ? 270 : 250;
            menu.GaragemTexto(new Rect(233, topo, 357, viagem==null ? 29 : 24), item.Name, destaque: true);
            string speed="";
            if((uint)item.VehicleIndex<(uint)cars.Length&&cars[item.VehicleIndex]!=null)
            {
                // A ficha acompanha exatamente a preparação exibida, não o
                // carro físico emprestado por outra pessoa da sala.
                bool solo=IsSinglePlayer&&jobs?.Account?.mods!=null;
                long possuidos=solo?jobs.Account.OwnedVehiclesMask:0L;
                long[] mods=solo?jobs.Account.mods:null;
                long build=mostrarVitrine?CostaProntidaoDaGaragem.PreparoDaPrevia(!solo,possuidos,item.VehicleIndex,mods,null):
                    CostaProntidaoDaGaragem.PreparoComparado(solo&&compararMeusAjustes,possuidos,item.VehicleIndex,mods);
                speed=textoVelocidadePrateleira.Ler(cars[item.VehicleIndex].VelocidadeDaPrevia(build));
            }
            menu.GaragemTexto(new Rect(234,topo+(viagem==null?28:24),354,viagem==null?27:22),
                textoDaFichaVeicular.Ler(subtitle,speed),alerta:alertaDaFicha);
            if (viagem!=null)
                menu.GaragemTexto(new Rect(234, topo + 46, 354, 23), viagem);
            if (autonomia!=null)
                menu.GaragemTexto(new Rect(234, 318, 354, 22), autonomia);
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
                !CostaDealership.FindListing(vehicleIndex, out _) || (CurrentOwnedVehicles & (1L << vehicleIndex)) == 0)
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
            if (vehicle?.Root == null)
            {
                dealerMessage = L("Vehicle not available yet.", "Veículo ainda indisponível.");
                return;
            }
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
                nextGarageSummonAt=Time.unscaledTime+4f;
                bool recuperado=CostaProntidaoDaGaragem.RecuperarPerdaTotal(vehicle.Wrecked,vehicle.FuelBurning,
                    true,enterAfter);
                if(recuperado)
                {
                    vehicle.ResetCombat();
                    vehicle.SetDamage(Vector2.zero);
                }
                vehicle.ApplyBuild(jobs.Account.mods[vehicleIndex]);
                vehicle.ApplyNetwork(spot,heading,0f,true);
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
                    dealerMessage=recuperado?L("Wreck recovered at your garage.","Veículo destruído recuperado na garagem."):
                        L("Personal vehicle delivered nearby!","Seu veículo da garagem foi entregue por perto!");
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
            bool valido = cars != null && session.Cars != null && (uint)index < (uint)cars.Length &&
                (uint)index < (uint)session.Cars.Length;
            bool pronto = session.Online && valido && resultado == 1 && session.Local?.vehicle == index &&
                session.Local.seatIndex == 0 && session.CarRelevant(index) && session.Cars[index] != null &&
                session.Cars[index].driver == session.Local.id && car == cars[index] && CanOpenWorkshop();
            var estado = CostaProntidaoDaGaragem.EstadoDaOficina(session.Online, valido, resultado, pronto,
                Time.unscaledTime >= pendingWorkshopUntil);
            if (estado is CostaProntidaoDaGaragem.Oficina.EsperarHost or CostaProntidaoDaGaragem.Oficina.EsperarVeiculo) return;
            if (estado != CostaProntidaoDaGaragem.Oficina.Abrir)
            {
                pendingWorkshopVehicle = -1;
                dealerMessage = estado switch
                {
                    CostaProntidaoDaGaragem.Oficina.Recusada =>
                        L("Delivery denied: check the vehicle and the available bays.", "Entrega recusada: confira o veículo e as vagas disponíveis."),
                    CostaProntidaoDaGaragem.Oficina.SemSincronia =>
                        L("Delivery confirmed. Open the workshop manually when the vehicle arrives.",
                          "Entrega confirmada. Abra a oficina manualmente quando o veículo chegar."),
                    CostaProntidaoDaGaragem.Oficina.SemSala =>
                        L("Room or vehicle unavailable.", "Sala ou veículo indisponível."),
                    _ => L("The host did not confirm the delivery.", "O anfitrião não confirmou a entrega.")
                };
                return;
            }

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
