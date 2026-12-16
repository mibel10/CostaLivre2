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
        private int workshopCar = -1;
        private Part selectedPart;
        private int selectedValue;
        private bool workshopBank = true;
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

        private bool CanOpenWorkshop() => car != null && car != prisao?.Carro && car.Customizable && !car.Wrecked && car.Speed < .52f
            && (!session.Online || session.Local?.seatIndex == 0) && CostaBuildTuning.AtWorkshop(car.Root.position);

        private int PrecoDaOficina(Part p, int valor)
        {
            int cheio = CostaBuildTuning.Price(p, valor);
            return session.Online ? cheio : CotarNaCidade(ShopPrice(cheio), 2);
        }

        private void OpenWorkshop()
        {
            workshopCar = Array.IndexOf(cars,car);
            if (workshopCar < 0 || workshopCar >= CostaVehicle.GarageSize) return;
            workshopMessage = "";
            selectedPart = Part.Wheels;
            selectedValue = CostaBuildTuning.Option(car.Build,selectedPart);
            workshopModel = new CostaVehicle(harbor, transform, PreviewSite, 0, car.OriginalPaint,
                style: car.VisualStyle, preview: true, entregaOrla: car.TemAcabamentoDaOrla);
            workshopImage = new RenderTexture(496,280,16) { antiAliasing = 1 };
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
            workshopCamera.backgroundColor = new(.07f,.105f,.11f);
            workshopCamera.nearClipPlane = .08f;
            workshopCamera.farClipPlane = 14;
            workshopCamera.fieldOfView = 42;
            workshopCamera.allowHDR = false;
            workshopCamera.allowMSAA = false;
            cameraOrbit = 0;
            UpdateWorkshopCamera();
            OpenOverlay(FieldOverlay.Workshop);
        }

        private void UpdateWorkshopCamera()
        {
            if (workshopCamera == null || workshopCar < 0) return;
            float heading = selectedPart switch
            {
                Part.Wheels or Part.Tires or Part.Mirrors => 85,
                Part.Exhaust or Part.Wing => 155,
                Part.Seats or Part.CabinLight or Part.Pingente => 105,
                _ => 36
            };
            cameraOrbit = Mathf.LerpAngle(cameraOrbit,heading,1-Mathf.Exp(-Time.unscaledDeltaTime*8));
            if (Mathf.Abs(Mathf.DeltaAngle(cameraOrbit,heading)) < .1f)
                cameraOrbit = heading;
            long build = CostaBuildTuning.Change(cars[workshopCar].Build,selectedPart,selectedValue);
            bool redraw = lastWorkshopHeading != cameraOrbit || lastWorkshopPart != selectedPart || lastWorkshopBuild != build;
            workshopCamera.enabled = redraw;
            if (!redraw)
                return;
            bool styleChanged = float.IsNaN(lastWorkshopHeading) || lastWorkshopBuild != build;
            lastWorkshopHeading = cameraOrbit;
            lastWorkshopPart = selectedPart;
            lastWorkshopBuild = build;
            Vector3 focus = PreviewSite + (selectedPart switch
            {
                Part.Exhaust or Part.Wing => new Vector3(0,.65f,-.86f),
                Part.Lights or Part.Bumper or Part.Hood => new Vector3(0,.62f,.92f),
                Part.Wheels or Part.Tires => new Vector3(0,.39f,.34f),
                _ => new Vector3(0,.75f,0)
            });
            float distance = selectedPart is Part.Hood or Part.Paint or Part.Color or >= Part.Engine and <= Part.Grip ? 5.4f : 4.05f;
            Vector3 eye = focus + Quaternion.Euler(0,cameraOrbit,0)*new Vector3(0,1.42f,distance);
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

        private void ReleaseWorkshop()
        {
            if (workshopCamera != null)
            {
                workshopCamera.enabled = false;
                Destroy(workshopCamera.gameObject);
            }
            if (workshopModel != null) harbor.LiberarVeiculoDePrevia(workshopModel);
            if (workshopImage != null) { workshopImage.Release(); Destroy(workshopImage); }
            workshopCamera = null; workshopModel = null; workshopImage = null; workshopCar = -1;
        }

        private void DrawWorkshop()
        {
            if (workshopCar < 0) return;
            var vehicle = cars[workshopCar];
            DrawServiceFrame(L("COASTAL MOTOR WORKS","OFICINA COSTEIRA"),467);
            if (overlay != FieldOverlay.Workshop) { EndServiceFrame(); return; }
            if (workshopImage != null) GUI.DrawTexture(new Rect(215,54,385,219),workshopImage,ScaleMode.ScaleToFit);
            for (int i=0;i<CostaBuildTuning.Count;i++)
            {
                Part p = (Part)i;
                Rect row = new(12 + (i / 12) * 99, 50 + (i % 12) * 29, 96, 27);
                GUI.enabled = CostaBuildTuning.Allowed(p,0,vehicle.IsBike);
                if (CostaUi.Button(row,WorkshopLabel(p),serviceButton))
                {
                    CancelarConfirmacaoCompra();
                    selectedPart = p;
                    selectedValue = CostaBuildTuning.Option(vehicle.Build,p);
                }
                GUI.enabled = true;
            }
            GUI.Label(new Rect(219,279,372,27),WorkshopLabel(selectedPart)+" · "+VariantName());
            if (selectedPart == Part.Color)
            {
                for (int c=0;c<3;c++)
                {
                    int shift = (2-c)*8;
                    int v = (selectedValue>>shift)&255;
                    float canalX = 218 + c * 125;
                    GUI.Label(new Rect(canalX + 32, 311, 64, 25), $"{("RGB"[c])} {v}");
                    int novo = v;
                    if (CostaUi.Button(new Rect(canalX,307,28,30),"−",serviceButton)) novo = (v + 239) & 255;
                    if (CostaUi.Button(new Rect(canalX+93,307,28,30),"+",serviceButton)) novo = (v + 17) & 255;
                    if (novo != v)
                    {
                        selectedValue = (selectedValue & ~(255<<shift)) | (novo << shift);
                        CancelarConfirmacaoCompra();
                    }
                }
            }
            else
            {
                int count = CostaBuildTuning.MaxOption(selectedPart) + 1;
                if (CostaUi.Button(new Rect(219,307,70,30),"◂",serviceButton)) selectedValue = (selectedValue + count - 1) % count;
                if (CostaUi.Button(new Rect(520,307,70,30),"▸",serviceButton)) selectedValue = (selectedValue + 1) % count;
            }
            long old = vehicle.Build;
            long next = CostaBuildTuning.Change(old,selectedPart,selectedValue);
            var antes = vehicle.WorkshopPerformance(old);
            var depois = vehicle.WorkshopPerformance(next);
            GUI.Label(new Rect(215,339,384,18), L("Dry road · undamaged · no nitro","Piso seco · sem dano · sem nitro"));
            GUI.Label(new Rect(215,357,195,20), $"{L("Top speed","Vel. máxima")} {antes.Kmh:0} → {depois.Kmh:0} km/h");
            GUI.Label(new Rect(411,357,188,20), $"{L("Accel.","Acel.")} {antes.Accel:0.0} → {depois.Accel:0.0} m/s²");
            GUI.Label(new Rect(215,377,195,20), $"{L("Braking","Frenagem")} {antes.Brake:0.0} → {depois.Brake:0.0} m/s²");
            GUI.Label(new Rect(411,377,188,20), $"{L("Corner","Curva")} {antes.Corner:0.0} → {depois.Corner:0.0} m/s²");
            if (CostaUi.Button(new Rect(13,405,149,33),workshopBank ? L("Bank account","Conta bancária") : L("Cash","Dinheiro"),serviceButton))
            {
                workshopBank = !workshopBank;
                CancelarConfirmacaoCompra();
            }
            int preco = PrecoDaOficina(selectedPart, selectedValue);
            bool confirmar = CompraAguardando(CompraImportante.Oficina, workshopCar, next, workshopBank, preco);
            GUI.enabled = old != next;
            if (CostaUi.Button(new Rect(171,405,190,33),
                    (confirmar ? L("Confirm","Confirmar") : L("Buy","Comprar"))+$"  ${preco:N0}",serviceButton)
                && ConfirmarCompraImportante(CompraImportante.Oficina, workshopCar, next, workshopBank, preco))
                BuyWorkshop(vehicle, old, next, preco);
            GUI.enabled = true;
            GUI.Label(new Rect(370,406,231,22),session.Online ? session.CurrentNotice : workshopMessage);
            // Pay'n'Spray, Blindagem & Pneus Blindados
            int extras = vehicle.ExtrasMask;
            int armorAtual = CostaBuildExtras.GetArmor(extras);
            int proxArmor = (armorAtual + 1) % (CostaBuildExtras.MaxArmor + 1);
            int precoArmor = proxArmor == 0 ? 0 : CostaBuildExtras.PriceArmor(proxArmor);
            bool pneusBlindados = CostaBuildExtras.HasBulletproofTires(extras);
            int heatPlaca = CostaBuildExtras.GetPlateHeat(extras);
            bool avariado = vehicle.Damage != Vector2.zero || vehicle.TireMask != 0 || vehicle.GlassMask != 0;
            bool descHacker = !session.Online && crewSystem != null && crewSystem.TemHackerAtivo;
            int precoPayNSpray = CostaBuildExtras.PricePayNSpray(heatPlaca, avariado, descHacker);

            GUI.Label(new Rect(13, 439, 175, 22),
                $"{L("Plate","Placa")}: {vehicle.PlateCode(workshopCar)}" + (heatPlaca > 0 ? $" · {L("HOT","PROC.")} {heatPlaca}" : ""));
            if (CostaUi.Button(new Rect(13, 463, 185, 30),
                $"{L("Pay'n'Spray","Pay'n'Spray")}  ${precoPayNSpray:N0}", serviceButton))
                RunPayNSpray(vehicle, precoPayNSpray);

            GUI.enabled = proxArmor > armorAtual;
            if (CostaUi.Button(new Rect(206, 463, 145, 30),
                proxArmor > armorAtual ? $"{L("Armor","Blindagem")} Nv{proxArmor} ${precoArmor:N0}" : L("Armor MAX","Blindagem MAX"), serviceButton))
                BuyWorkshopExtra(vehicle, CostaBuildExtras.SetArmor(extras, proxArmor), precoArmor);
            GUI.enabled = !pneusBlindados;
            if (CostaUi.Button(new Rect(359, 463, 145, 30),
                pneusBlindados ? L("BP Tires ✓","Pneus Blind. ✓") : $"{L("BP Tires","Pneus Blind.")} ${CostaBuildExtras.BulletproofTiresPrice:N0}", serviceButton))
                BuyWorkshopExtra(vehicle, CostaBuildExtras.SetBulletproofTires(extras, true), CostaBuildExtras.BulletproofTiresPrice);
            GUI.enabled = true;

            if (CostaUi.Button(new Rect(463,432,139,29),L("Exit vehicle","Sair do veículo"),serviceButton))
            {
                CloseOverlay();
                TryUseVehicle();
            }
            EndServiceFrame();
        }

        private void BuyWorkshop(CostaVehicle v,long old,long next,int precoConfirmado)
        {
            if (!CanOpenWorkshop() || car != v || v.Build != old ||
                precoConfirmado != PrecoDaOficina(selectedPart, selectedValue))
            {
                workshopMessage = L("Quote updated; confirm again.", "Cotação mudou; confirme de novo.");
                return;
            }
            if (session.Online)
                session.WorkshopRequest(workshopCar,selectedPart,selectedValue,workshopBank);
            else if (CostaSession.CanTune(old,selectedPart,selectedValue,jobs.Account))
            {
                v.ApplyBuild(next);
                if (jobs.Ledger.Apply(jobs.Account,CostaLedger.Operation.Workshop,precoConfirmado,
                    vehicle:workshopCar,build:next,fromBank:workshopBank))
                {
                    RegistrarCompraDaCidade(2);
                    workshopMessage = L("Applied","Alteração aplicada");
                }
                else
                {
                    v.ApplyBuild(old);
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
            if (jobs.Ledger.ApplyExtraWorkshop(jobs.Account, workshopCar, nextExtras, preco, workshopBank) &&
                jobs.Ledger.Apply(jobs.Account, CostaLedger.Operation.Workshop, 1, vehicle: workshopCar, build: nextBuild, fromBank: workshopBank))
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
            Part.Color => selectedValue == 0 ? L("Original","Original") : $"#{selectedValue:X6}",
            Part.Paint => selectedValue switch { 1 => L("Metallic","Metálica"),2 => L("Matte","Fosca"),
                3 => L("Pearl","Perolada"),_ => L("Original","Original") },
            Part.Underglow => selectedValue switch { 1 => L("Vice Pink","Rosa Vice"), 2 => L("Tropical Cyan","Ciano Tropical"),
                3 => L("Solar Gold","Ouro Solar"), _ => L("Off","Desligado") },
            Part.WindowTint => selectedValue > 0 ? L("Dark tint","Fumê escuro") : L("Clear","Padrão"),
            Part.Nitro => selectedValue > 0 ? L("Turbo boost","Impulso de nitro") : L("Stock","Padrão"),
            _ => selectedValue == 0 ? L("Original","Original") : $"{L("Level","Nível")} {selectedValue}"
        };

        private static string WorkshopLabel(Part p) => p switch
        {
            Part.Volante => L("Steering wheel", "Volante"),
            Part.Pingente => L("Mirror charm", "Pingente"),
            Part.Wheels => L("Wheels","Rodas"),Part.Tires => L("Tires","Pneus"),Part.Bumper => L("Bumpers","Para-choque"),
            Part.Wing => L("Wing","Aerofólio"),Part.Hood => L("Hood","Capô"),Part.Exhaust => L("Exhaust","Escape"),
            Part.Lights => L("Lights","Faróis"),Part.Mirrors => L("Mirrors","Retrovisores"),Part.Paint => L("Paint","Pintura"),
            Part.Stripe => L("Livery","Faixa"),Part.Seats => L("Seats","Bancos"),Part.CabinLight => L("Cabin light","Luz cabine"),
            Part.Engine => L("Engine","Motor"),Part.Gearbox => L("Gearbox","Câmbio"),Part.Brakes => L("Brakes","Freios"),
            Part.Suspension => L("Spring","Suspensão"),Part.Grip => L("Grip","Aderência"),
            Part.Underglow => L("Underglow","Neon"),Part.WindowTint => L("Tint","Fumê"),Part.Nitro => "Nitro",
            _ => L("Color","Cor")
        };
    }
}
