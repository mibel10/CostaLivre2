using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaBuildTuning;
using BuildPart = CostaLivre.CostaBuildTuning.Part;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private long appliedBuild;
        private bool customizable;
        private HarborBlockout workshopArt;
        private Color originalPaint;
        private List<(Renderer Mesh, Vector3 Scale, BuildPart Part)> styling;
        private Transform addOns;
        private readonly MaterialPropertyBlock paintBlock = new();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");
        private static readonly int Coat = Shader.PropertyToID("_ClearCoatMask");
        private static readonly int CoatSmoothness = Shader.PropertyToID("_ClearCoatSmoothness");
        internal long Build => appliedBuild;
        internal int NivelDoFarol => Option(appliedBuild, BuildPart.Lights);
        internal Style VisualStyle => style;
        internal Color OriginalPaint => originalPaint;
        internal bool Customizable => customizable;

        private void SetupCustomization(HarborBlockout art, bool allowed, Color color)
        {
            customizable = allowed;
            if (!allowed) return;
            workshopArt = art;
            originalPaint = color;
            styling = new();
        }

        private void RegistrarPecaDaOficina(Renderer renderer, string nome)
        {
            if (nome is "Alloy rim" or "Alloy spoke" or "Aro de liga distante")
                RegistrarRodaDaOficina(renderer, nome == "Aro de liga distante");
            BuildPart? part = nome switch
            {
                "Sculpted body" or "Wedge body" or "Roof" or "Swept roof" or "Door skin" or "Tank and fairing" => BuildPart.Paint,
                "Tire" => BuildPart.Tires,
                "Deformable front trim" or "Deformable rear trim" => BuildPart.Bumper,
                "Headlight" or "Headlamp" => BuildPart.Lights,
                "Mirror" => BuildPart.Mirrors,
                "Volante · aro, cubo e raios" => BuildPart.Volante,
                "Glazing" or "Swept glazing" or "Windshield" => BuildPart.WindowTint,
                _ => null
            };
            if (!part.HasValue) return;
            styling.Add((renderer,renderer.transform.localScale,part.Value));
            if (part.Value is BuildPart.Paint or BuildPart.Bumper)
            {
                RegistrarPainelVinil(renderer);
                RegistrarVernizDaOficina(renderer,part.Value);
            }
            if (part.Value == BuildPart.Paint)
            {
                renderer.GetPropertyBlock(paintBlock);
                AplicarAcabamentoFabrica(paintBlock);
                renderer.SetPropertyBlock(paintBlock);
                paintBlock.Clear();
            }
        }

        private void AplicarAcabamentoFabrica(MaterialPropertyBlock block, bool pinturaOriginal = true)
        {
            // Compacto lavado pelo sol, executivo brilhante e verniz profundo nos esportivos.
            var acabamento = style switch
            {
                Style.Compact or Style.Brasa => (.17f, .57f, .10f),
                Style.Executive or Style.Vila => (.39f, .88f, .36f),
                Style.Serra or Style.Picape => (.24f, .69f, .18f),
                Style.Arraia or Style.Vento or Style.Furia or Style.Corvo or Style.Superbike => (.52f, .92f, .68f),
                Style.Voluta or Style.Vertice or Style.Super or Style.Track or Style.Falcao or Style.Lince or Style.Conversivel or Style.Muscle => (.42f, .89f, .47f),
                _ => (.25f, .73f, .20f)
            };
            // Sol e maresia: só no verniz original de carros comuns. A cor de
            // fábrica também é a semente da prévia, sem depender do índice na sessão.
            float desgaste = pinturaOriginal && (style == Style.Sedan || style == Style.Compact || style == Style.Brasa || style == Style.Vila)
                ? Mathf.Repeat(originalPaint.r * 13f + originalPaint.g * 7f + originalPaint.b * 3f, 1f)
                : 0f;
            block.SetFloat(Metallic, acabamento.Item1 * (1f - .16f * desgaste));
            block.SetFloat(Smoothness, acabamento.Item2 - .21f * desgaste);
            block.SetFloat(Coat, acabamento.Item3 * (1f - .78f * desgaste));
            block.SetFloat(CoatSmoothness, CostaLuzDetalhe.BrilhoDoVerniz(0, acabamento.Item2, desgaste));
        }

        private static void AplicarVernizDaOficina(MaterialPropertyBlock block, int pintura)
        {
            var reflexo = CostaLuzDetalhe.ReflexoDaPintura(pintura);
            block.SetFloat(Metallic, reflexo.Metal);
            block.SetFloat(Smoothness, reflexo.Polimento);
            block.SetFloat(Coat, reflexo.Verniz);
            block.SetFloat(CoatSmoothness, CostaLuzDetalhe.BrilhoDoVerniz(pintura, reflexo.Polimento));
        }

        internal void ApplyBuild(long build)
        {
            if (!customizable || build == appliedBuild)
                return;
            // Os acabamentos novos são a base restaurável do destroço.
            if(Wrecked)RestaurarPinturaDaAvaria();
            int paint = Option(build,BuildPart.Paint);
            int rgb = Option(build,BuildPart.Color);
            Color bodyColor = CorDaCarroceria(build,acabamentoPerto && workshopArt.VernizVeicularDisponivel);
            foreach (var target in styling)
            {
                int level = Option(build,target.Part);
                Transform mesh = target.Mesh.transform;
                mesh.localScale = target.Scale;
                target.Mesh.GetPropertyBlock(paintBlock);
                switch (target.Part)
                {
                    case BuildPart.Paint:
                        paintBlock.SetColor(BaseColor,bodyColor);
                        if (paint == 0) AplicarAcabamentoFabrica(paintBlock, rgb == 0);
                        else AplicarVernizDaOficina(paintBlock, paint);
                        break;
                    case BuildPart.Tires: mesh.localScale = target.Scale * (1 + level*.028f); break;
                    case BuildPart.Bumper:
                        paintBlock.SetColor(BaseColor,level == 0 ? bodyColor : new(.15f,.19f,.20f));
                        break;
                    case BuildPart.Lights:
                        mesh.localScale = Vector3.Scale(target.Scale,new Vector3(1+level*.13f,1-level*.11f,1));
                        paintBlock.SetColor(BaseColor, level switch
                        {
                            1 => Color.white, 2 => new(.58f,.84f,1f), 3 => new(1f,.75f,.36f),
                            _ => target.Mesh.sharedMaterial.color
                        });
                        // Na prévia a hora não muda. Escreva a emissão nova no mesmo
                        // bloco da lente antes de trocar o código de montagem.
                        AplicarLuzNaLente(paintBlock, mesh.localPosition.x, false, CostaLuzDetalhe.TomDoFarol(level).Emissao);
                        break;
                    case BuildPart.Mirrors: mesh.localScale = target.Scale * (1 + level*.11f); break;
                    case BuildPart.Volante:
                        mesh.localScale = target.Scale * (level == 1 ? .91f : 1f);
                        paintBlock.SetColor(BaseColor, level == 1 ? new Color(.78f, .19f, .08f) : target.Mesh.sharedMaterial.color);
                        break;
                    case BuildPart.WindowTint:
                        paintBlock.SetColor(BaseColor, level > 0 ? new Color(.03f, .045f, .06f, .64f) : target.Mesh.sharedMaterial.color);
                        paintBlock.SetFloat(Smoothness, level > 0 ? 0.96f : 0.90f);
                        break;
                }
                target.Mesh.SetPropertyBlock(paintBlock);
                paintBlock.Clear();
            }

            if (addOns != null)
            {
                // Não segure os renderers descartados da personalização.
                tecidosDePerto?.RemoveAll(x => x.Peca == null || x.Peca.transform.IsChildOf(addOns));
                addOns.gameObject.SetActive(false);
                Object.Destroy(addOns.gameObject);
            }
            addOns = new GameObject("Modular accessories").transform;
            addOns.SetParent(shell,false);
            void Module(string label, Vector3 p, Vector3 size, Color c) =>
                workshopArt.Part(addOns,PrimitiveType.Cube,label,p,size,c);
            Color dark = new(.12f,.14f,.15f);
            int wing = Option(build,BuildPart.Wing);
            if (!IsBike && wing > 0)
            {
                float y = (style == Style.Duna || style == Style.Serra ? 1.11f : style == Style.Samba ? 1.04f : style == Style.Vento ? .99f : .91f)+wing*.11f;
                for (int side=-1;side<=1;side+=2)
                    Module("Wing support",new(side*.44f,y*.5f+.38f,-1.83f),new(.09f,y-.76f,.12f),dark);
                workshopArt.Aerofolio(addOns,new(0,y,-1.82f),new(1.22f+wing*.13f,.08f,.19f+wing*.06f),bodyColor);
            }
            int hood = Option(build,BuildPart.Hood);
            if (!IsBike && hood > 0)
                for (int i=0;i<hood*2;i++)
                    Module("Hood intake",new((i%2==0?-1:1)*.23f,style == Style.Duna || style == Style.Serra ? 1.06f : style == Style.Vento || style == Style.Furia || style == Style.Corvo ? .718f : style == Style.Samba ? .914f : .795f,(style == Style.Vento || style == Style.Furia || style == Style.Corvo ? 1.42f : 1.32f)+i/2*.13f),
                        new(.21f,.105f,.094f),dark);
            int exhaust = Option(build,BuildPart.Exhaust);
            for (int i=0;i<exhaust;i++)
                workshopArt.Part(addOns,PrimitiveType.Cylinder,"Exhaust tip",
                    IsBike ? new(.29f,.41f,-.82f+i*.21f) : new(.61f-i*.23f,.26f,-2.23f),
                    new(.106f,.12f,.106f),new(.48f,.50f,.46f),finish:HarborBlockout.Finish.Metal).transform
                    .localRotation=Quaternion.Euler(90,0,0);
            if (!IsBike && Option(build, BuildPart.Pingente) != 0)
            {
                Module("Cordão do retrovisor", EspelhoInterno + Vector3.down * .065f, new(.005f, .10f, .005f), dark);
                workshopArt.Part(addOns, PrimitiveType.Sphere, "Pingente", EspelhoInterno + Vector3.down * .122f,
                    new(.059f, .059f, .025f), new Color(.96f, .65f, .14f));
            }
            int seats = Option(build,BuildPart.Seats);
            int cabin = Option(build,BuildPart.CabinLight);
            if (bancosOriginais != null)
                bancosOriginais.SetActive(seats == 0);
            if (!IsBike && seats > 0)
                for (int side=-1;side<=1;side+=2)
                {
                    Color fabric = seats == 1 ? new(.65f,.37f,.19f) : seats == 2 ? new(.64f,.55f,.44f) : new(.20f,.24f,.26f);
                    Vector3 banco = CentroDoBanco(side);
                    AjustarBanco("Cabin seat",banco,new(.42f,.15f,.47f));
                    AjustarBanco("Seat back",banco + new Vector3(0,.20f,-.21f),new(.41f,.48f,.12f));

                    void AjustarBanco(string nome,Vector3 centro,Vector3 medida)
                    {
                        var peca = workshopArt.Part(addOns,PrimitiveType.Cube,nome,centro,medida,fabric);
                        RegistrarAcabamentoCabine(workshopArt,peca,fabric,seats switch
                        {
                            1 => HarborBlockout.Finish.Couro, 2 => HarborBlockout.Finish.Tecido,
                            _ => HarborBlockout.Finish.Jeans
                        });
                    }
                }
            if (!IsBike && cabin > 0)
            {
                var light = new GameObject("Cabin lighting").AddComponent<Light>();
                light.transform.SetParent(addOns,false);
                light.transform.localPosition = new(0,1.24f,-.25f);
                light.color = cabin == 1 ? new(.79f,.33f,.12f) : cabin == 2 ? new(.12f,.54f,.9f) : new(.62f,.21f,.79f);
                light.range = 1.7f;
                light.intensity = .72f;
                light.shadows = LightShadows.None;
                if (CostaHdrpRayTracing.HdrpAtivo)
                {
                    var hd = light.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
                    UnityEngine.Rendering.HighDefinition.HDAdditionalLightData.InitDefaultHDAdditionalLightData(hd);
                    light.lightUnit = UnityEngine.Rendering.LightUnit.Lumen;
                    light.intensity = 180f;
                    hd.affectsVolumetric = true;
                    hd.volumetricDimmer = 0.6f;
                }
            }
            if (HasNitro(build))
            {
                GameObject bottle = workshopArt.Part(addOns, PrimitiveType.Cylinder, "Nitro canister",
                    IsBike ? new(-0.24f, 0.54f, -0.58f) : new(0f, 0.34f, -2.18f),
                    new(0.085f, 0.22f, 0.085f), new Color(0.14f, 0.62f, 0.96f), finish: HarborBlockout.Finish.Metal);
                bottle.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            AplicarArosDaOficina(Option(build, BuildPart.Wheels));
            int faixa = Option(build, BuildPart.Stripe);
            if (!AplicarEnvelopamento(faixa) && faixa > 0)
            {
                Color cor = faixa == 1 ? new(.86f,.81f,.67f) : faixa == 2 ? new(.85f,.24f,.13f) : new(.16f,.54f,.50f);
                if (orlaStripe != null)
                {
                    var detalhe = workshopArt.FinishedModel(addOns, orlaStripe, cor, HarborBlockout.Finish.Paint, true);
                    detalhe.localScale = new Vector3(faixa == 3 ? 1f : .48f, 1f, 1f);
                }
                else
                    Module("Body stripe", new(0, IsBike ? .86f : .817f, IsBike ? .17f : 1.39f),
                        new(faixa == 3 ? .36f : .17f, .012f, IsBike ? .26f : 1.26f), cor);
            }
            AplicarNeonDaOficina(Option(build, BuildPart.Underglow));
            // Pintar ou instalar outra peça não descarrega a turbina ativa.
            turbina.Reconfigurar(Option(build, BuildPart.Engine));
            int farolAnterior = NivelDoFarol;
            appliedBuild = build;
            SincronizarEsculturaHd();
            if (farolAnterior != NivelDoFarol && estadoEscultura == null)
                AtualizarFarois();
            DefinirAcabamentoDePerto(workshopArt,acabamentoPerto);
            multiplicadorPneu = 1f + Option(build, BuildPart.Tires) * .028f;
            ApoiarPneus(0f);
            AtualizarLuzPainel();
            AtualizarEscalaDosParaChoques();
            if(Wrecked)AplicarFuligemDaAvaria();
        }

        internal float BrakePower => BrakePowerForBuild(appliedBuild);
        private float BrakePowerForBuild(long build) => BrakeAcceleration * handling.Brakes * CostaBuildTuning.Brakes(build);
        private float TireGrip => TireGripForBuild(appliedBuild, Grip);
        private static float TireGripForBuild(long build, float surfaceGrip) =>
            Mathf.Clamp(surfaceGrip * CostaBuildTuning.Grip(build), 0f, 1.25f);
    }
}
