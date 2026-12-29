using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static CostaLivre.CostaText;
using Part = CostaLivre.CostaBuildTuning.Part;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Camera workshopCamera;
        private CostaVehicle workshopModel;
        private RenderTexture workshopImage;
        private Transform palcoDaVitrineHd;
        private int workshopCar = -1;
        private Part selectedPart;
        private int selectedValue;
        private int workshopCategory;
        private static readonly Part[][] workshopParts =
        {
            new[] { Part.Color, Part.Paint, Part.Stripe, Part.Underglow, Part.Wheels, Part.WindowTint },
            new[] { Part.Engine, Part.Suspension, Part.Exhaust, Part.Tires, Part.Gearbox, Part.Brakes, Part.Grip, Part.Nitro },
            new[] { Part.Bumper, Part.Wing, Part.Hood, Part.Lights, Part.Mirrors,
                    Part.Seats, Part.CabinLight, Part.Volante, Part.Pingente }
        };
        // Zero continua sendo a pintura original; preto usa um tom real não nulo.
        private static readonly int[] workshopColors =
            { 0, 0xe8ebeb, 0x12151b, 0xda4538, 0xefb630, 0x167dd8, 0x159b82, 0x7e50ad };
        private bool workshopBank = true;
        private bool mostrarInstaladoNaOficina, zoomDaOficina, ultimoZoomDaOficina;
        private CostaBuildExtras.SetupProfile selectedSetup;
        private float workshopRevUntil, workshopRevCooldown;
        private int quadroDaOficina = -2;
        private float cameraOrbit;
        private float lastWorkshopHeading = float.NaN;
        private Part lastWorkshopPart;
        private long lastWorkshopBuild;
        private string workshopMessage;
        private static readonly Vector3 PreviewSite = new(290,-360,600);

        private bool PodeRepararFluxo() => session.Online && car?.RetiradoDoFluxo == true &&
            session.Local?.seatIndex == 0 && !car.Wrecked && !car.FuelBurning && car.Speed <= .52f &&
            (car.GlassMask != 0 || car.TireMask != 0 || car.Damage != Vector2.zero) &&
            CostaBuildTuning.AtWorkshop(car.Root.position);

        private bool CanOpenWorkshop() => car != null && car != prisao?.Carro && car.Customizable && !car.Wrecked && !car.FuelBurning && car.Speed < .52f
            && (!session.Online || session.Local?.seatIndex == 0) && CostaBuildTuning.AtWorkshop(car.Root.position);

        private int PrecoDaOficina(Part p, int valor)
        {
            int cheio = CostaBuildTuning.Price(p, valor);
            return session.Online ? cheio : CotarNaCidade(ShopPrice(cheio), 2);
        }

        private void OpenWorkshop()
        {
            if (!CanOpenWorkshop()) return;
            workshopCar = Array.IndexOf(cars, car);
            if (workshopCar < 0 || workshopCar >= (session.Online ? CostaVehicle.NetworkGarageSize : CostaVehicle.GarageSize))
            {
                workshopCar = -1;
                return;
            }
            workshopMessage = "";
            mostrarInstaladoNaOficina = false;
            zoomDaOficina = ultimoZoomDaOficina = false;
            quadroDaOficina = -2;
            workshopCategory = 0;
            selectedPart = Part.Color;
            selectedValue = CostaBuildTuning.Option(car.Build,selectedPart);
            selectedSetup = car.Setup;
            workshopRevUntil = workshopRevCooldown = 0f;
            workshopModel = new CostaVehicle(harbor, transform, PreviewSite, 0, car.OriginalPaint,
                style: car.VisualStyle, preview: true, entregaOrla: car.TemAcabamentoDaOrla);
            PrepararImagemDaOficina();
            workshopCamera = new GameObject("Workshop inspection camera").AddComponent<Camera>();
            workshopCamera.transform.SetParent(transform,false);
            workshopCamera.targetTexture = workshopImage;
            workshopCamera.cullingMask = CostaItemPreview.Mask;
            workshopCamera.useOcclusionCulling = false;
            var cameraData = workshopCamera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;
            cameraData.volumeLayerMask = 0;
            cameraData.renderShadows = false;
            lastWorkshopHeading = float.NaN;
            workshopCamera.clearFlags = CameraClearFlags.SolidColor;
            workshopCamera.backgroundColor = new(.075f,.09f,.105f);
            workshopCamera.nearClipPlane = .08f;
            workshopCamera.farClipPlane = 14;
            workshopCamera.fieldOfView = 42;
            workshopCamera.allowHDR = false;
            workshopCamera.allowMSAA = false;
            cameraOrbit = 0;
            UpdateWorkshopCamera();
            OpenOverlay(FieldOverlay.Workshop);
        }

        private float proximaRecuperacaoDaOficina;

        private void UpdateWorkshopCamera()
        {
            if (workshopCamera == null || workshopModel == null || workshopCar < 0 || workshopCar >= cars.Length || cars[workshopCar] == null) return;
            float heading = selectedPart switch
            {
                Part.Wheels or Part.Tires or Part.Mirrors or Part.Suspension => 85,
                Part.Underglow => 51,
                Part.Exhaust or Part.Wing => 155,
                Part.Seats or Part.CabinLight or Part.Pingente => 105,
                _ => 36
            };
            if (menu.ReduzirMovimento) cameraOrbit = heading;
            else if (cameraOrbit != heading)
            {
                cameraOrbit = Mathf.LerpAngle(cameraOrbit,heading,1-Mathf.Exp(-Time.unscaledDeltaTime*8));
                if (Mathf.Abs(Mathf.DeltaAngle(cameraOrbit,heading)) < .1f) cameraOrbit = heading;
            }
            long atual = cars[workshopCar].Build;
            long build = BuildVisualDaOficina(atual, CostaBuildTuning.Change(atual, selectedPart, selectedValue));
            // A textura da GPU pode sumir ao retornar ao aplicativo, mesmo
            // sem mudar o carro, a peça ou a posição da câmera.
            bool recuperarImagem = workshopImage != null && !workshopImage.IsCreated();
            if (recuperarImagem)
            {
                float agora = Time.unscaledTime;
                if (!Application.isFocused || agora < proximaRecuperacaoDaOficina)
                {
                    workshopCamera.enabled = false;
                    return;
                }
                if (!workshopImage.Create())
                {
                    proximaRecuperacaoDaOficina = agora + .5f;
                    workshopCamera.enabled = false;
                    return;
                }
                proximaRecuperacaoDaOficina = 0f;
            }
            bool revAtivo = Time.unscaledTime < workshopRevUntil && !menu.ReduzirMovimento;
            bool redraw = recuperarImagem || revAtivo || lastWorkshopHeading != cameraOrbit ||
                lastWorkshopPart != selectedPart || lastWorkshopBuild != build || ultimoZoomDaOficina != zoomDaOficina;
            if (redraw) quadroDaOficina = Time.frameCount;
            workshopCamera.enabled = redraw || Time.frameCount <= quadroDaOficina + 1;
            if (!redraw)
                return;
            if (workshopModel?.Root != null)
            {
                if (revAtivo)
                {
                    float restante = Mathf.Clamp01((workshopRevUntil - Time.unscaledTime) / 0.45f);
                    float pulso = Mathf.Sin(Time.unscaledTime * 52f) * 1.15f * restante;
                    float empinar = -1.6f * Mathf.Sin(restante * Mathf.PI);
                    workshopModel.Root.localRotation = Quaternion.Euler(empinar, 0f, pulso);
                }
                else
                    workshopModel.Root.localRotation = Quaternion.identity;
            }
            bool styleChanged = float.IsNaN(lastWorkshopHeading) || lastWorkshopBuild != build;
            lastWorkshopHeading = cameraOrbit;
            lastWorkshopPart = selectedPart;
            lastWorkshopBuild = build;
            ultimoZoomDaOficina = zoomDaOficina;
            Vector3 focus = PreviewSite + (selectedPart switch
            {
                Part.Exhaust or Part.Wing => new Vector3(0,.65f,-.86f),
                Part.Lights or Part.Bumper or Part.Hood => new Vector3(0,.62f,.92f),
                Part.Wheels or Part.Tires or Part.Suspension => new Vector3(0,.39f,.34f),
                Part.Underglow => new Vector3(0,.30f,0),
                _ => new Vector3(0,.75f,0)
            });
            float distance = selectedPart is Part.Hood or Part.Paint or Part.Color or Part.Stripe or >= Part.Engine and <= Part.Grip ? 5.4f : 4.05f;
            Vector3 eye = focus + Quaternion.Euler(0,cameraOrbit,0)*new Vector3(0,selectedPart == Part.Underglow ? .52f : 1.42f,distance);
            workshopCamera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye,Vector3.up));
            if (styleChanged)
            {
                if (workshopModel != null)
                {
                    workshopModel.ApplyBuild(build);
                    workshopModel.SetRunningLights(.65f);
                }
                if (workshopModel != null) SetWorkshopLayer(workshopModel.Root);
            }
            if (!workshopModel.IsBike && selectedPart is Part.Volante or Part.CabinLight or Part.Pingente or Part.Seats)
            {
                workshopModel.PosicionarNaCabine(workshopCamera);
                if (selectedPart == Part.Seats)
                {
                    workshopCamera.transform.position = PreviewSite + new Vector3(0, 1.12f, .57f);
                    workshopCamera.transform.rotation = Quaternion.Euler(18f, 180f, 0);
                }
            }
            else
                workshopCamera.fieldOfView = 42;
            if (zoomDaOficina) workshopCamera.fieldOfView = Mathf.Max(22f, workshopCamera.fieldOfView * .76f);
        }

        private static void SetWorkshopLayer(Transform node)
        {
            node.gameObject.layer = CostaItemPreview.Layer;
            for (int i = 0; i < node.childCount; i++)
            {
                Transform child = node.GetChild(i);
                SetWorkshopLayer(child);
                if (child.TryGetComponent(out Light light))
                    light.cullingMask = CostaItemPreview.Mask;
            }
        }

        private void PrepararImagemDaOficina()
        {
            if (workshopImage != null) return;
            ReflexoDaVitrineCosta(true);
            bool hd = harbor.PacoteHdAtivo;
            workshopImage = new RenderTexture(hd ? 896 : 496, hd ? 504 : 280, 16) { antiAliasing = 1 };
            proximaRecuperacaoDaOficina = 0f;
            palcoDaVitrineHd=new GameObject(hd?"Vitrine HD":"Vitrine leve").transform;
            palcoDaVitrineHd.SetParent(transform,false);
            palcoDaVitrineHd.position=PreviewSite;
            if(!hd)
            {
                // O modelo não fica flutuando na prévia mobile. Só uma
                // superfície fosca, sem luz/sombra/textura adicional.
                harbor.MontarPisoDaVitrineLeve(palcoDaVitrineHd);
                SetWorkshopLayer(palcoDaVitrineHd);
                return;
            }
            harbor.MontarPisoDaVitrineHd(palcoDaVitrineHd);
            MontarLuz("Luz suave da vitrine", new(-3f, 4.0f, 2.7f), new(1f, .87f, .70f), 5.7f);
            MontarLuz("Recorte frio da vitrine", new(3.1f, 2.2f, -2.7f), new(.63f, .81f, 1f), 4.7f);
            SetWorkshopLayer(palcoDaVitrineHd);

            void MontarLuz(string nome, Vector3 pos, Color cor, float intensidade)
            {
                var luz = new GameObject(nome).AddComponent<Light>();
                luz.transform.SetParent(palcoDaVitrineHd, false);
                luz.transform.localPosition = pos;
                luz.type = LightType.Point;
                luz.range = 10;
                luz.color = cor;
                luz.intensity = intensidade;
                luz.shadows = LightShadows.None;
                luz.cullingMask = CostaItemPreview.Mask;
            }
        }

        private void ReleaseWorkshop()
        {
            arrastaVitrine=arrastaVitrineMouse=false;
            ReflexoDaVitrineCosta(false);
            if (workshopCamera != null)
            {
                workshopCamera.enabled = false;
                Destroy(workshopCamera.gameObject);
            }
            if (workshopModel != null) harbor.LiberarVeiculoDePrevia(workshopModel);
            if (palcoDaVitrineHd != null)
            {
                palcoDaVitrineHd.gameObject.SetActive(false);
                Destroy(palcoDaVitrineHd.gameObject);
                palcoDaVitrineHd = null;
            }
            if (workshopImage != null) { workshopImage.Release(); Destroy(workshopImage); }
            workshopCamera = null; workshopModel = null; workshopImage = null; workshopCar = -1;
            mostrarInstaladoNaOficina = false;
        }

        private bool PodeCompararVisualDaOficina(long atual, long previa) =>
            atual != previa && overlay == FieldOverlay.Workshop && IsSinglePlayer &&
            CampanhaPrincipalPausada && secondPlayer == null && !trocandoSlot;

        private bool MostraInstaladoNaOficina(long atual, long previa) =>
            mostrarInstaladoNaOficina && PodeCompararVisualDaOficina(atual, previa);

        private long BuildVisualDaOficina(long atual, long previa) =>
            MostraInstaladoNaOficina(atual, previa) ? atual : previa;

        private void AlternarVisualDaOficina(long atual, long previa)
        {
            if (!PodeCompararVisualDaOficina(atual, previa)) return;
            mostrarInstaladoNaOficina = !mostrarInstaladoNaOficina;
            CancelarConfirmacaoCompra();
        }

        private void SelecionarPecaOficina(CostaVehicle vehicle, Part part)
        {
            CancelarConfirmacaoCompra();
            mostrarInstaladoNaOficina = false;
            selectedPart = part;
            selectedValue = CostaBuildTuning.Option(vehicle.Build, part);
        }

        private void SelecionarVarianteOficina(int option)
        {
            if (option == selectedValue) return;
            selectedValue = option;
            mostrarInstaladoNaOficina = false;
            CancelarConfirmacaoCompra();
        }

        private void DrawWorkshop()
        {
            if (workshopCar < 0 || workshopCar >= cars.Length || cars[workshopCar] == null) return;
            var vehicle = cars[workshopCar];
            DrawServiceFrame(L("COASTAL MOTOR WORKS", "OFICINA COSTEIRA"), CostaInterfaceNativa.AlturaDaOficina);
            if (overlay != FieldOverlay.Workshop) { EndServiceFrame(); return; }
            bool enabled = GUI.enabled;
            for (int i = 0; i < 4; i++)
            {
                string name = i == 0 ? L("Style", "Visual") : i == 1 ? L("Performance", "Mecânica")
                    : i == 2 ? L("Details", "Detalhes") : L("Service & Setup", "Revisão & Setup");
                if (CostaUi.Button(new Rect(14 + i * 148, 50, 142, 34),
                    (workshopCategory == i ? "● " : "") + name, serviceButton, focusId: 0x3D2000 + i)
                    && workshopCategory != i)
                {
                    workshopCategory = i;
                    CancelarConfirmacaoCompra();
                    if (i == 3)
                        selectedSetup = vehicle.Setup;
                    else
                    {
                        foreach (Part item in workshopParts[i])
                            if (CostaBuildTuning.Allowed(item, 0, vehicle.IsBike))
                            {
                                SelecionarPecaOficina(vehicle, item);
                                break;
                            }
                    }
                }
            }
            if (workshopImage != null)
            {
                if (workshopImage.IsCreated())
                    GUI.DrawTexture(new Rect(215, 89, 385, 188), workshopImage, ScaleMode.ScaleToFit);
                else GUI.Label(new Rect(223, 158, 355, 30), L("Restoring preview…", "Restaurando prévia…"));
                if (CostaUi.Button(new Rect(219, 93, 120, 31), zoomDaOficina ? L("Zoom out", "Afastar") :
                    L("Zoom in", "Aproximar"), serviceButton, focusId: 0x3D2204))
                {
                    zoomDaOficina = !zoomDaOficina;
                    UpdateWorkshopCamera();
                }
                if (CostaUi.Button(new Rect(476, 93, 120, 31), L("Rev engine", "Acelerar"),
                    serviceButton, focusId: 0x3D2205))
                    AcelerarPreviaOficina(vehicle);
                if (workshopCategory < 3)
                {
                    long atual = vehicle.Build;
                    long previa = CostaBuildTuning.Change(atual, selectedPart, selectedValue);
                    if (PodeCompararVisualDaOficina(atual, previa) &&
                        CostaUi.Button(new Rect(443, 242, 153, 31), MostraInstaladoNaOficina(atual, previa)
                            ? L("Show preview", "Ver prévia") : L("Show installed", "Ver instalado"),
                            serviceButton, focusId: 0x3D2203))
                        AlternarVisualDaOficina(atual, previa);
                }
            }
            if (workshopCategory == 3)
            {
                DrawWorkshopServiceTab(vehicle, enabled);
            }
            else
            {
                int linha = 0;
                foreach (Part part in workshopParts[workshopCategory])
                {
                    if (!CostaBuildTuning.Allowed(part, 0, vehicle.IsBike)) continue;
                    int instalada = CostaBuildTuning.Option(vehicle.Build, part);
                    string rotulo = (part == selectedPart ? "● " : "") + WorkshopLabel(part)
                        + (instalada > 0 ? "  ✓" : "");
                    if (CostaUi.Button(new Rect(14, 91 + linha++ * 31, 187, 29), rotulo, serviceButton,
                        focusId: 0x3D2100 + (int)part) && part != selectedPart)
                        SelecionarPecaOficina(vehicle, part);
                }
                bool imagemInstalada = workshopImage != null && MostraInstaladoNaOficina(vehicle.Build,
                    CostaBuildTuning.Change(vehicle.Build, selectedPart, selectedValue));
                GUI.Label(new Rect(215, 278, 385, 24), WorkshopLabel(selectedPart) + " · " +
                    (imagemInstalada ? L("Installed view", "Visual instalado") : VariantName()));
                if (selectedPart == Part.Color)
                    DrawWorkshopColors(vehicle.OriginalPaint);
                else
                {
                    int count = CostaBuildTuning.MaxOption(selectedPart) + 1;
                    if (CostaUi.Button(new Rect(215, 307, 68, 34), "‹", serviceButton, focusId: 0x3D2201))
                        SelecionarVarianteOficina((selectedValue + count - 1) % count);
                    if (CostaUi.Button(new Rect(532, 307, 68, 34), "›", serviceButton, focusId: 0x3D2202))
                        SelecionarVarianteOficina((selectedValue + 1) % count);
                    GUI.Label(new Rect(292, 307, 232, 34), WorkshopHint(selectedPart), serviceButton);
                }

                long old = vehicle.Build;
                long next = CostaBuildTuning.Change(old, selectedPart, selectedValue);
                if (selectedPart == Part.Color)
                    GUI.Label(new Rect(215, 379, 385, 23), L("Stock paint is always available.", "A pintura de fábrica sempre está disponível."));
                else
                    MostrarComparacaoOficina(vehicle, old, next, vehicle.Setup, vehicle.Setup, 345f);

                if (CostaUi.Button(new Rect(14, 409, 149, 34), workshopBank ? L("Bank account", "Conta bancária") :
                    L("Cash", "Dinheiro"), serviceButton, focusId: 0x3D2300))
                {
                    workshopBank = !workshopBank;
                    CancelarConfirmacaoCompra();
                }
                int preco = PrecoDaOficina(selectedPart, selectedValue);
                bool liberada = session.Online || CostaSession.CanTune(old, selectedPart, selectedValue, jobs.Account);
                bool verInstalado = MostraInstaladoNaOficina(old, next);
                bool confirmar = CompraAguardando(CompraImportante.Oficina, workshopCar, next, workshopBank, preco);
                GUI.enabled = enabled && old != next && liberada && !verInstalado;
                string acao = old == next ? L("Installed", "Instalado") : verInstalado ? L("Viewing installed", "Vendo instalado") : !liberada ? L("Previous tier first", "Instale o nível anterior") :
                    (confirmar ? L("Confirm", "Confirmar") : L("Buy", "Comprar")) + $"  ${preco:N0}";
                if (CostaUi.Button(new Rect(171, 409, 190, 34), acao, serviceButton, focusId: 0x3D2301)
                    && ConfirmarCompraImportante(CompraImportante.Oficina, workshopCar, next, workshopBank, preco))
                    BuyWorkshop(vehicle, old, next, preco);
                GUI.enabled = enabled;
                string aviso = string.IsNullOrEmpty(workshopMessage) && session.Online ? session.CurrentNotice : workshopMessage;
                GUI.Label(new Rect(370, 405, 231, 41), aviso ?? "", serviceButton);
            }

            int extras = vehicle.ExtrasMask;
            int armorAtual = CostaBuildExtras.GetArmor(extras);
            int proxArmor = armorAtual + 1;
            bool upgradeArmor = proxArmor <= CostaBuildExtras.MaxArmor;
            int precoArmor = upgradeArmor ? CostaBuildExtras.PriceArmor(proxArmor) : 0;
            bool pneusBlindados = CostaBuildExtras.HasBulletproofTires(extras);
            int heatPlaca = CostaBuildExtras.GetPlateHeat(extras);
            bool avariado = vehicle.Damage != Vector2.zero || vehicle.TireMask != 0 || vehicle.GlassMask != 0;
            bool descHacker = !session.Online && crewSystem != null && crewSystem.TemHackerAtivo;
            int precoPayNSpray = CostaBuildExtras.PricePayNSpray(heatPlaca, avariado, descHacker);
            GUI.Label(new Rect(14, 448, 218, 25),
                $"{L("Plate","Placa")}: {vehicle.PlateCode(workshopCar)}" + (heatPlaca > 0 ? $" · {L("HOT","PROC.")} {heatPlaca}" : ""));
            if (CostaUi.Button(new Rect(463, 446, 137, 28), L("Exit vehicle", "Sair do veículo"), serviceButton,
                focusId: 0x3D2305))
            {
                CloseOverlay();
                TryUseVehicle();
                EndServiceFrame();
                return;
            }
            if (CostaUi.Button(new Rect(14, 478, 187, 32), $"Pay'n'Spray  ${precoPayNSpray:N0}", serviceButton,
                focusId: 0x3D2302))
                RunPayNSpray(vehicle, precoPayNSpray);
            GUI.enabled = enabled && upgradeArmor;
            if (CostaUi.Button(new Rect(210, 478, 187, 32), upgradeArmor ?
                $"{L("Armor","Blindagem")} {proxArmor}  ${precoArmor:N0}" : L("Armor MAX","Blindagem MAX"), serviceButton,
                focusId: 0x3D2303))
                BuyWorkshopExtra(vehicle, CostaBuildExtras.SetArmor(extras, proxArmor), precoArmor);
            GUI.enabled = enabled && !pneusBlindados;
            if (CostaUi.Button(new Rect(413, 478, 187, 32),
                pneusBlindados ? L("BP Tires ✓","Pneus Blind. ✓") : $"{L("BP Tires","Pneus Blind.")}  ${CostaBuildExtras.BulletproofTiresPrice:N0}",
                serviceButton, focusId: 0x3D2304))
                BuyWorkshopExtra(vehicle, CostaBuildExtras.SetBulletproofTires(extras, true), CostaBuildExtras.BulletproofTiresPrice);
            GUI.enabled = enabled;
            EndServiceFrame();
        }

        private readonly string[] textosDaComparacaoOficina = new string[4];
        private readonly int[] sentidoDaComparacaoOficina = new int[4];
        private readonly float[] barraAntesOficina = new float[4];
        private readonly float[] barraDepoisOficina = new float[4];
        private readonly int[] fonteDaComparacaoOficina = new int[4];
        private readonly GUIContent medidaDaComparacaoOficina = new();
        private (CostaVehicle veiculo, long atual, long previa, CostaBuildExtras.SetupProfile setupAtual,
            CostaBuildExtras.SetupProfile setupPrevio, bool pt) chaveDaComparacaoOficina;
        private GUIStyle textoComparacaoOficina;

        private bool CondicaoDisponivelNaOficina =>
            workshopCar >= 0 && (session.Online ? session.TemCondicaoVeicular
                : CostaPostosVeiculares.Civil(workshopCar) && jobs?.Account != null);

        private CostaCondicaoVeicular.Estado CondicaoNaOficina() =>
            !CondicaoDisponivelNaOficina ? default
                : session.Online ? session.CondicaoDoPiloto : CostaLedger.EstadoDaFrota(jobs.Account, workshopCar);

        private void AcelerarPreviaOficina(CostaVehicle vehicle)
        {
            float agora = Time.unscaledTime;
            if (agora < workshopRevCooldown || vehicle == null || effects == null) return;
            workshopRevCooldown = agora + 0.65f;
            workshopRevUntil = agora + 0.45f;
            long previa = workshopCategory < 3
                ? CostaBuildTuning.Change(vehicle.Build, selectedPart, selectedValue)
                : vehicle.Build;
            int escape = CostaBuildTuning.Option(previa, Part.Exhaust);
            int turbo = CostaBuildTuning.Option(previa, Part.Engine);
            var timbre = CostaSomDeConducao.Perfil(vehicle.VisualStyle);
            var afinacao = CostaSomDeConducao.PerfilDoEscape(escape);
            float pitch = Mathf.Clamp((timbre.Base + timbre.Faixa * 0.65f) * afinacao.Tom + 0.35f, 0.72f, 1.55f);
            effects.PlayWithPitch(vehicle.IsBike ? CostaEffects.Cue.BikeEngine : CostaEffects.Cue.CarEngine, 0.34f, pitch);
            if (turbo > 0)
                effects.PlayWithPitch(CostaEffects.Cue.ValvulaTurbo, 0.24f, 0.98f + turbo * 0.06f);
            quadroDaOficina = Time.frameCount;
        }

        private static string NomeDoSetup(CostaBuildExtras.SetupProfile setup) => setup switch
        {
            CostaBuildExtras.SetupProfile.Drift => "Drift",
            CostaBuildExtras.SetupProfile.Arrancada => L("Drag", "Arrancada"),
            _ => L("Street", "Rua")
        };

        private static string DicaDoSetup(CostaBuildExtras.SetupProfile setup, bool isBike) => setup switch
        {
            CostaBuildExtras.SetupProfile.Drift => isBike
                ? L("Unavailable on bikes.", "Indisponível para motos.")
                : L("Looser rear grip, quick steering, easy slides.", "Traseira mais solta, direção rápida e drift fácil."),
            CostaBuildExtras.SetupProfile.Arrancada =>
                L("Stronger launch traction; heavier brake and cornering.", "Saída mais forte e tração; freio e curva mais pesados."),
            _ => L("Balanced factory calibration. Free to restore.", "Calibragem equilibrada de fábrica. Grátis para voltar.")
        };

        private void DrawWorkshopServiceTab(CostaVehicle vehicle, bool enabled)
        {
            var atualSetup = vehicle.Setup;
            if (!CostaBuildExtras.SetupAllowed(selectedSetup, vehicle.IsBike))
                selectedSetup = CostaBuildExtras.SetupProfile.Rua;

            GUI.Label(new Rect(14, 91, 187, 22), L("Setup profile", "Perfil de setup"));
            for (int i = 0; i < 3; i++)
            {
                var perfil = (CostaBuildExtras.SetupProfile)i;
                bool permitido = CostaBuildExtras.SetupAllowed(perfil, vehicle.IsBike);
                GUI.enabled = enabled && permitido;
                string rotulo = (selectedSetup == perfil ? "● " : "") + NomeDoSetup(perfil)
                    + (atualSetup == perfil ? "  ✓" : !permitido ? L("  (Car)", "  (Carro)") : "");
                if (CostaUi.Button(new Rect(14, 115 + i * 35, 187, 32), rotulo, serviceButton,
                    focusId: 0x3D2500 + i) && selectedSetup != perfil)
                {
                    selectedSetup = perfil;
                    CancelarConfirmacaoCompra();
                }
            }
            GUI.enabled = enabled;
            GUI.Label(new Rect(14, 224, 187, 66), DicaDoSetup(selectedSetup, vehicle.IsBike), serviceButton);

            int precoSetup = CostaBuildExtras.PriceSetup(atualSetup, selectedSetup);
            bool setupPermitido = CostaBuildExtras.SetupAllowed(selectedSetup, vehicle.IsBike);
            GUI.enabled = enabled && setupPermitido && selectedSetup != atualSetup;
            string textoSetup = selectedSetup == atualSetup ? L("Active setup", "Setup ativo")
                : precoSetup == 0 ? L("Apply Street · Free", "Voltar p/ Rua · Grátis")
                : $"{L("Apply", "Aplicar")} {NomeDoSetup(selectedSetup)}  ${precoSetup:N0}";
            if (CostaUi.Button(new Rect(14, 298, 187, 34), textoSetup, serviceButton, focusId: 0x3D2510))
                ApplyWorkshopSetup(vehicle, selectedSetup, precoSetup);
            GUI.enabled = enabled;

            bool bodyDamaged = vehicle.Damage != Vector2.zero;
            bool tiresBroken = vehicle.TireMask != 0;
            bool glassBroken = vehicle.GlassMask != 0;
            bool avariado = bodyDamaged || tiresBroken || glassBroken;
            bool temCondicao = CondicaoDisponivelNaOficina;
            var condicao = CondicaoNaOficina();
            int tanque = temCondicao ? Mathf.RoundToInt(condicao.Combustivel * 100f) : 100;
            int desgaste = temCondicao ? Mathf.RoundToInt(condicao.desgaste * 100f) : 0;
            string statusLataria = avariado ? L("Damaged", "Avariado") : "OK";
            string diag = temCondicao
                ? L($"Body: {statusLataria} · Wear {desgaste}% · Fuel {tanque}%",
                    $"Lataria: {statusLataria} · Desg. {desgaste}% · Tanque {tanque}%")
                : L($"Body: {statusLataria} · No fuel/wear tracking",
                    $"Lataria: {statusLataria} · Sem consumo neste modelo");
            if (!session.Online && temCondicao && jobs?.Account != null && PossuiNaColecao(jobs.Account.OwnedVehiclesMask, workshopCar))
            {
                int odo = CostaCondicaoVeicular.MetrosNoMostrador(condicao.odometroMetros);
                diag += odo < 1000 ? $" · {odo} m" : $" · {odo / 1000d:0.0} km";
            }
            GUI.Label(new Rect(215, 278, 385, 22), diag);

            MostrarComparacaoOficina(vehicle, vehicle.Build, vehicle.Build, atualSetup, selectedSetup, 302f);

            bool descHacker = !session.Online && crewSystem != null && crewSystem.TemHackerAtivo;
            int precoReparo = CostaBuildExtras.PriceCleanRepair(bodyDamaged, tiresBroken, glassBroken, descHacker);
            int precoRevisao = temCondicao ? condicao.Preco(manutencao: true) : 0;
            int precoTanque = temCondicao ? condicao.Preco(manutencao: false) : 0;
            int precoTotal = precoReparo + precoRevisao + precoTanque;

            GUI.enabled = enabled && precoReparo > 0;
            if (CostaUi.Button(new Rect(215, 368, 125, 32),
                precoReparo > 0 ? $"{L("Repair", "Reparar")} ${precoReparo}" : L("Body OK", "Lataria OK"),
                serviceButton, focusId: 0x3D2520))
                ExecutarServicoOficina(vehicle, 2, precoReparo, precoRevisao, precoTanque);

            GUI.enabled = enabled && precoRevisao > 0;
            if (CostaUi.Button(new Rect(345, 368, 125, 32),
                precoRevisao > 0 ? $"{L("Service", "Revisão")} ${precoRevisao}" : L("Wear OK", "Desg. OK"),
                serviceButton, focusId: 0x3D2521))
                ExecutarServicoOficina(vehicle, 1, precoReparo, precoRevisao, precoTanque);

            GUI.enabled = enabled && precoTanque > 0;
            if (CostaUi.Button(new Rect(475, 368, 125, 32),
                precoTanque > 0 ? $"{L("Refuel", "Tanque")} ${precoTanque}" : L("Tank 100%", "Tanque 100%"),
                serviceButton, focusId: 0x3D2522))
                ExecutarServicoOficina(vehicle, 0, precoReparo, precoRevisao, precoTanque);

            GUI.enabled = enabled;
            if (CostaUi.Button(new Rect(14, 409, 149, 34), workshopBank ? L("Bank account", "Conta bancária") :
                L("Cash", "Dinheiro"), serviceButton, focusId: 0x3D2300))
            {
                workshopBank = !workshopBank;
                CancelarConfirmacaoCompra();
            }

            GUI.enabled = enabled && precoTotal > 0;
            string totalTxt = precoTotal > 0
                ? $"{L("Full service", "Revisão Total")}  ${precoTotal:N0}"
                : L("All 100%", "Tudo 100%");
            if (CostaUi.Button(new Rect(171, 409, 190, 34), totalTxt, serviceButton, focusId: 0x3D2523))
                ExecutarServicoOficina(vehicle, 3, precoReparo, precoRevisao, precoTanque);
            GUI.enabled = enabled;
            string aviso = string.IsNullOrEmpty(workshopMessage) && session.Online ? session.CurrentNotice : workshopMessage;
            GUI.Label(new Rect(370, 405, 231, 41), aviso ?? "", serviceButton);
        }

        private void ApplyWorkshopSetup(CostaVehicle v, CostaBuildExtras.SetupProfile perfil, int preco)
        {
            if (!CanOpenWorkshop() || car != v || !CostaBuildExtras.SetupAllowed(perfil, v.IsBike)) return;
            if (perfil == v.Setup) return;
            int nextExtras = CostaBuildExtras.SetSetup(v.ExtrasMask, perfil);
            if (session.Online)
            {
                session.WorkshopExtraRequest(workshopCar, nextExtras, preco, workshopBank);
                return;
            }
            if (jobs.Ledger.ApplyExtraWorkshop(jobs.Account, workshopCar, nextExtras, preco, workshopBank))
            {
                v.ApplyExtras(nextExtras);
                effects.Play(CostaEffects.Cue.Purchase, .28f);
                workshopMessage = preco == 0
                    ? L("Setup reset to Street.", "Setup restaurado para Rua.")
                    : L($"Setup set to {NomeDoSetup(perfil)}.", $"Setup calibrado: {NomeDoSetup(perfil)}.");
            }
            else
                workshopMessage = L("Insufficient funds", "Saldo insuficiente");
        }

        private void ExecutarServicoOficina(CostaVehicle v, int modo, int precoReparo, int precoRevisao, int precoTanque)
        {
            if (!CanOpenWorkshop() || car != v) return;
            if (session.Online)
            {
                session.PedirServicoOficina(modo, workshopBank);
                return;
            }
            var estado = CondicaoNaOficina();
            bool incAbastecer = modo is 0 or 3;
            bool incRevisao = modo is 1 or 3;
            int custoReparo = modo is 2 or 3 ? precoReparo : 0;
            int custoPrevisto = (incAbastecer ? precoTanque : 0) + (incRevisao ? precoRevisao : 0) + custoReparo;
            if (custoPrevisto <= 0) return;
            int indicePersistente = CostaPostosVeiculares.Civil(workshopCar) ? workshopCar : -1;
            if (jobs.Ledger.ComprarPacoteOficina(jobs.Account, indicePersistente, estado,
                    incAbastecer, incRevisao, custoReparo, workshopBank, 0, out _))
            {
                if (custoReparo > 0)
                {
                    v.SetDamage(Vector2.zero);
                    v.ResetCombat();
                    v.LavarPintura();
                }
                effects.Play(CostaEffects.Cue.Purchase, .30f);
                workshopMessage = modo switch
                {
                    0 => L("Tank refilled!", "Tanque completo!"),
                    1 => L("Engine wear serviced!", "Desgaste revisado!"),
                    2 => L("Repaired (paint & plate kept)!", "Reparado mantendo cor e placa!"),
                    _ => L("Full service complete!", "Revisão total concluída!")
                };
            }
            else
                workshopMessage = L("Insufficient funds", "Saldo insuficiente");
        }

        private static (int Antes, int Depois, int Sentido) CompararMedidaOficina(float antes, float depois, bool inteiro)
        {
            int fator = inteiro ? 1 : 10;
            int a = (int)System.Math.Round((double)antes * fator, System.MidpointRounding.AwayFromZero);
            int b = (int)System.Math.Round((double)depois * fator, System.MidpointRounding.AwayFromZero);
            // A seta e a tinta representam a mudança visível, não uma
            // diferença menor que o mostrador consegue exibir.
            return (a, b, b.CompareTo(a));
        }

        private void MostrarComparacaoOficina(CostaVehicle veiculo, long atual, long previa,
            CostaBuildExtras.SetupProfile setupAtual, CostaBuildExtras.SetupProfile setupPrevio, float topoY)
        {
            if (Event.current.type != EventType.Repaint) return;
            textoComparacaoOficina ??= new GUIStyle(serviceButton)
            {
                alignment = TextAnchor.MiddleLeft, wordWrap = false, padding = new RectOffset(1, 1, 0, 0)
            };
            int fontePadrao = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ? 12 : 11;
            var chave = (veiculo, atual, previa, setupAtual, setupPrevio, Portuguese);
            if (chaveDaComparacaoOficina != chave)
            {
                chaveDaComparacaoOficina = chave;
                var antes = veiculo.WorkshopPerformance(atual, setupAtual);
                var depois = atual == previa && setupAtual == setupPrevio ? antes : veiculo.WorkshopPerformance(previa, setupPrevio);
                Guardar(0, L("Top", "Vel."), antes.Kmh, depois.Kmh, "km/h", 240f, inteiro: true);
                Guardar(1, L("Launch", "Arr."), antes.Accel, depois.Accel, "m/s²", 32f);
                Guardar(2, L("Brake", "Freio"), antes.Brake, depois.Brake, "m/s²", 36f);
                Guardar(3, L("Corner", "Curva"), antes.Corner, depois.Corner, "m/s²", 18f);
            }

            bool contraste = CostaTvSettings.ContrasteNaTv;
            int perda = CondicaoDisponivelNaOficina
                ? CostaVehicle.PerdaPercentualDaCondicao(CondicaoNaOficina()) : 0;
            textoComparacaoOficina.fontSize = 11;
            textoComparacaoOficina.normal.textColor = contraste ? Color.white
                : perda > 0 ? HarborBlockout.Amber : HarborHud.Muted;
            string cabecalho = perda > 0
                ? L($"Wear/fuel penalty −{perda}% · Check Service tab", $"Desgaste/tanque −{perda}% · Veja Revisão & Setup")
                : L("Current → Preview · Dry road, no nitro", "Atual → Prévia · Piso seco, sem nitro");
            GUI.Label(new Rect(215, topoY, 385, 16), cabecalho, textoComparacaoOficina);

            Color fundoTrilha = new(1f, 1f, 1f, contraste ? 0.25f : 0.14f);
            Color corBase = contraste ? new Color(0.85f, 0.88f, 0.92f, 0.9f) : new Color(0.68f, 0.78f, 0.84f, 0.85f);
            for (int i = 0; i < 4; i++)
            {
                float x = 215f + (i % 2) * 195f;
                float y = topoY + 17f + (i / 2) * 23f;
                int sentido = sentidoDaComparacaoOficina[i];
                textoComparacaoOficina.fontSize = fonteDaComparacaoOficina[i];
                textoComparacaoOficina.normal.textColor = contraste ? Color.white :
                    sentido > 0 ? HarborHud.Foam : sentido < 0 ? HarborBlockout.Amber : HarborHud.Paper;
                GUI.Label(new Rect(x, y, 189f, 14f), textosDaComparacaoOficina[i], textoComparacaoOficina);

                Rect trilha = new(x, y + 14f, 186f, 5f);
                GUI.DrawTexture(trilha, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, fundoTrilha, 0, 0);
                float baseFrac = Mathf.Clamp01(Mathf.Min(barraAntesOficina[i], barraDepoisOficina[i]));
                float maxFrac = Mathf.Clamp01(Mathf.Max(barraAntesOficina[i], barraDepoisOficina[i]));
                GUI.DrawTexture(new Rect(trilha.x, trilha.y, trilha.width * baseFrac, trilha.height),
                    Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, corBase, 0, 0);
                if (maxFrac > baseFrac + 0.002f)
                {
                    Color corDelta = sentido > 0 ? HarborHud.Foam : HarborBlockout.Amber;
                    GUI.DrawTexture(new Rect(trilha.x + trilha.width * baseFrac, trilha.y,
                        trilha.width * (maxFrac - baseFrac), trilha.height),
                        Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, corDelta, 0, 0);
                }
            }

            void Guardar(int i, string nome, float de, float para, string unidade, float escalaMax, bool inteiro = false)
            {
                var valor = CompararMedidaOficina(de, para, inteiro);
                sentidoDaComparacaoOficina[i] = valor.Sentido;
                barraAntesOficina[i] = Mathf.Clamp01(de / escalaMax);
                barraDepoisOficina[i] = Mathf.Clamp01(para / escalaMax);
                string Formatar(int n) => inteiro ? n.ToString() : (n / 10f).ToString("0.0");
                string original = Formatar(valor.Antes);
                textosDaComparacaoOficina[i] = valor.Sentido == 0 ? $"{nome} {original} {unidade}" :
                    $"{nome} {(valor.Sentido > 0 ? "↑" : "↓")} {original} → {Formatar(valor.Depois)} {unidade}";
                textoComparacaoOficina.fontSize = fontePadrao;
                medidaDaComparacaoOficina.text = textosDaComparacaoOficina[i];
                float necessario = Mathf.Max(1f, textoComparacaoOficina.CalcSize(medidaDaComparacaoOficina).x);
                fonteDaComparacaoOficina[i] = Mathf.Clamp(Mathf.FloorToInt(fontePadrao * 186f / necessario),
                    10, fontePadrao);
            }
        }

        private void DrawWorkshopColors(Color original)
        {
            for (int i = 0; i < workshopColors.Length; i++)
            {
                int value = workshopColors[i];
                Rect pos = new(215 + i * 48, 308, 44, 28);
                Color32 swatch = value == 0 ? (Color32)original :
                    new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
                if (CostaUi.Button(pos, selectedValue == value ? "✓" : i == 0 ? L("OEM","Orig.") : " ",
                    serviceButton, focusId: 0x3D2400 + i))
                    SelecionarVarianteOficina(value);
                if (Event.current.type == EventType.Repaint && i > 0)
                    GUI.DrawTexture(new Rect(pos.x + 9, pos.y + 20, pos.width - 18, 4), Texture2D.whiteTexture,
                        ScaleMode.StretchToFill, true, 0, swatch, 0, 0);
            }
            for (int c = 0; c < 3; c++)
            {
                int shift = (2 - c) * 8;
                Color32 baseColor = original;
                int rgb = selectedValue == 0 ? (baseColor.r << 16) | (baseColor.g << 8) | baseColor.b : selectedValue;
                int channel = (rgb >> shift) & 255;
                float x = 215 + c * 130;
                GUI.Label(new Rect(x + 30, 342, 63, 31), $"{"RGB"[c]} {channel}", serviceButton);
                int edited = channel;
                if (CostaUi.Button(new Rect(x, 341, 30, 32), "−", serviceButton, focusId: 0x3D2410 + 2 * c))
                    edited = Mathf.Max(0, channel - 17);
                if (CostaUi.Button(new Rect(x + 94, 341, 30, 32), "+", serviceButton, focusId: 0x3D2411 + 2 * c))
                    edited = Mathf.Min(255, channel + 17);
                if (edited != channel)
                    SelecionarVarianteOficina(Mathf.Max(1, (rgb & ~(255 << shift)) | (edited << shift)));
            }
        }

        private static string WorkshopHint(Part part) => part switch
        {
            Part.Engine => L("Boost rises under load", "Pressão sobe na aceleração"),
            Part.Wheels => L("Steering response", "Resposta da direção"),
            Part.Suspension => L("Body control", "Controle da carroceria"),
            Part.Exhaust => L("Rear look and engine sound", "Visual traseiro e som do motor"),
            Part.Stripe => L("Keeps your base paint", "Preserva a cor da pintura"),
            Part.Underglow => L("Light beneath the vehicle", "Brilho sob o veículo"),
            Part.Nitro => L("Separate boost", "Impulso separado do turbo"),
            _ => L("Preview before purchase", "Prévia antes da compra")
        };

        private void BuyWorkshop(CostaVehicle v,long old,long next,int precoConfirmado)
        {
            if (!CanOpenWorkshop() || car != v || old == next || v.Build != old ||
                !CostaBuildTuning.Allowed(selectedPart, selectedValue, v.IsBike) ||
                precoConfirmado != PrecoDaOficina(selectedPart, selectedValue))
            {
                workshopMessage = L("Quote updated; confirm again.", "Cotação mudou; confirme de novo.");
                return;
            }
            if (session.Online)
                session.WorkshopRequest(workshopCar,selectedPart,selectedValue,workshopBank);
            else if (CostaSession.CanTune(old,selectedPart,selectedValue,jobs.Account))
            {
                if (jobs.Ledger.Apply(jobs.Account,CostaLedger.Operation.Workshop,precoConfirmado,
                    vehicle:workshopCar,build:next,fromBank:workshopBank))
                {
                    v.ApplyBuild(next);
                    RegistrarCompraDaCidade(2);
                    effects.Play(CostaEffects.Cue.Purchase, .28f);
                    workshopMessage = L("Applied","Alteração aplicada");
                }
                else
                {
                    workshopMessage = L("Insufficient funds or tier locked","Saldo insuficiente ou nível bloqueado");
                }
            }
            else
                workshopMessage = L("Insufficient funds or tier locked","Saldo insuficiente ou nível bloqueado");
        }

        private void BuyWorkshopExtra(CostaVehicle v, int nextExtras, int preco)
        {
            if (!CanOpenWorkshop() || car != v || workshopCar < 0 || workshopCar >= CostaVehicle.GarageSize || preco <= 0)
                return;
            if (session.Online)
            {
                session.WorkshopExtraRequest(workshopCar, nextExtras, preco, workshopBank);
                return;
            }
            if (jobs.Ledger.ApplyExtraWorkshop(jobs.Account, workshopCar, nextExtras, preco, workshopBank))
            {
                v.ApplyExtras(nextExtras);
                effects.Play(CostaEffects.Cue.Purchase, .28f);
                workshopMessage = L("Armor/Tires installed!", "Blindagem/Pneus instalados!");
            }
            else
                workshopMessage = L("Insufficient funds", "Saldo insuficiente");
        }

        private void RunPayNSpray(CostaVehicle v, int preco)
        {
            if (!CanOpenWorkshop() || car != v || workshopCar < 0 || workshopCar >= CostaVehicle.GarageSize)
                return;
            int novaSeed = UnityEngine.Random.Range(1, CostaBuildExtras.MaxSeed + 1);
            int nextExtras = CostaBuildExtras.ResprayAndSwapPlate(v.ExtrasMask, novaSeed);
            int corAleatoria = ((UnityEngine.Random.Range(40, 235) << 16) |
                (UnityEngine.Random.Range(40, 235) << 8) | UnityEngine.Random.Range(40, 235));
            long nextBuild = CostaBuildTuning.Change(v.Build, Part.Color, corAleatoria);

            if (session.Online)
            {
                session.PayNSprayRequest(workshopCar, nextExtras, nextBuild, preco, workshopBank);
                return;
            }
            if (jobs.Ledger.ApplyExtraWorkshop(jobs.Account, workshopCar, nextExtras, preco, workshopBank, nextBuild: nextBuild))
            {
                v.ApplyExtras(nextExtras);
                v.ApplyBuild(nextBuild);
                v.SetDamage(Vector2.zero);
                v.ResetCombat();
                effects.Play(CostaEffects.Cue.Purchase, .32f);
                if (wantedLevel > 0 && policeSystem != null && !policeSystem.AlgumPolicialVendo())
                {
                    policeSystem.ReduzirEstrelasPorFuga(ref wantedLevel, 2);
                    pursuit = wantedLevel > 0;
                    workshopMessage = L("Resprayed & plate swapped! Heat dropped.", "Placa clonada e pintura nova! Procura reduzida.");
                }
                else
                    workshopMessage = L("Vehicle resprayed & plate swapped!", "Placa clonada e veículo reparado!");
            }
            else
                workshopMessage = L("Insufficient funds", "Saldo insuficiente");
        }

        private string VariantName() => selectedPart switch
        {
            Part.Volante => selectedValue == 1 ? L("Sport · coral", "Esportivo · coral") : L("Stock", "Original"),
            Part.Pingente => selectedValue == 1 ? L("Sun charm", "Pingente de sol") : L("No charm", "Sem pingente"),
            Part.Seats => selectedValue switch { 1 => L("Caramel", "Caramelo"), 2 => L("Sand", "Areia"),
                3 => L("Graphite", "Grafite"), _ => L("Stock", "Original") },
            Part.CabinLight => selectedValue switch { 1 => L("Amber", "Âmbar"), 2 => L("Blue", "Azul"),
                3 => L("Violet", "Violeta"), _ => L("Stock", "Original") },
            Part.Stripe => selectedValue switch { 1 => L("Racing stripe","Faixa de corrida"),
                2 => L("Twin stripes","Faixa dupla"), 3 => L("Side graphics","Grafismo lateral"), _ => L("Stock","Original") },
            Part.Engine => selectedValue switch { 1 => L("Street turbo","Turbo de rua"),
                2 => L("Sport turbo","Turbo esportivo"), 3 => L("Track turbo","Turbo de pista"), _ => L("Stock","Original") },
            Part.Suspension => selectedValue switch { 1 => L("Sport","Esportiva"),
                2 => "Coilover", 3 => L("Track","Pista"), _ => L("Stock","Original") },
            Part.Exhaust => selectedValue switch { 1 => L("Sport","Esportivo"),
                2 => L("Twin","Duplo"), 3 => L("Track","Pista"), _ => L("Stock","Original") },
            Part.Wheels => selectedValue switch { 1 => L("Graphite · 5 spokes","Grafite · 5 raios"),
                2 => L("Bronze · twin spokes","Bronze · raios duplos"), 3 => L("Silver turbine","Prata turbina"), _ => L("Stock","Original") },
            Part.Color => selectedValue == 0 ? L("Original","Original") : $"#{selectedValue:X6}",
            Part.Paint => selectedValue switch { 1 => L("Metallic","Metálica"),2 => L("Matte","Fosca"),
                3 => L("Pearl","Perolada"),_ => L("Original","Original") },
            Part.Underglow => selectedValue switch { 1 => L("Flamingo Pink","Rosa Flamingo"), 2 => L("Tropical Cyan","Ciano Tropical"),
                3 => L("Amber","Âmbar"), _ => L("Off","Desligado") },
            Part.WindowTint => selectedValue > 0 ? L("Dark tint","Fumê escuro") : L("Clear","Padrão"),
            Part.Nitro => selectedValue > 0 ? L("Nitrous boost","Impulso de nitro") : L("Stock","Padrão"),
            _ => selectedValue == 0 ? L("Original","Original") : $"{L("Level","Nível")} {selectedValue}"
        };

        private static string WorkshopLabel(Part p) => p switch
        {
            Part.Volante => L("Steering wheel", "Volante"),
            Part.Pingente => L("Mirror charm", "Pingente"),
            Part.Wheels => L("Wheels","Rodas"),Part.Tires => L("Tires","Pneus"),Part.Bumper => L("Bumpers","Para-choque"),
            Part.Wing => L("Wing","Aerofólio"),Part.Hood => L("Hood","Capô"),Part.Exhaust => L("Exhaust","Escape"),
            Part.Lights => L("Lights","Faróis"),Part.Mirrors => L("Mirrors","Retrovisores"),Part.Paint => L("Paint","Pintura"),
            Part.Stripe => L("Wrap","Envelopamento"),Part.Seats => L("Seats","Bancos"),Part.CabinLight => L("Cabin light","Luz cabine"),
            Part.Engine => L("Turbo","Turbo"),Part.Gearbox => L("Gearbox","Câmbio"),Part.Brakes => L("Brakes","Freios"),
            Part.Suspension => L("Suspension","Suspensão"),Part.Grip => L("Grip","Aderência"),
            Part.Underglow => L("Underglow","Neon"),Part.WindowTint => L("Tint","Fumê"),Part.Nitro => "Nitro",
            _ => L("Color","Cor")
        };
    }
}
