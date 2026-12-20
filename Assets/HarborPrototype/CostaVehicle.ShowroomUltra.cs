using UnityEngine;
using UnityEngine.Rendering;
using Finish = CostaLivre.HarborBlockout.Finish;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private Transform assinaturaUltra, faixaKitUltra, difusorKitUltra;
        private bool semCabineUltra;
        private long buildDaAssinatura = long.MinValue;

        internal void DefinirCabineUltra(HarborBlockout art, bool ativo)
        {
            if (Root == null || semCabineUltra) return;
            if (!ativo)
            {
                if (assinaturaUltra != null)
                {
                    assinaturaUltra.gameObject.SetActive(false);
                    Object.Destroy(assinaturaUltra.gameObject);
                    assinaturaUltra = null;
                    faixaKitUltra = null;
                    difusorKitUltra = null;
                    buildDaAssinatura = long.MinValue;
                }
                return;
            }
            if (assinaturaUltra == null)
            {
                if (!CostaCatalogoUltra.Achar(style.ToString(), out var ficha))
                {
                    semCabineUltra = true;
                    return;
                }
                MontarCabineUltra(art, ficha);
            }
            if (assinaturaUltra == null || appliedBuild == buildDaAssinatura) return;
            buildDaAssinatura = appliedBuild;
            if (faixaKitUltra != null)
            {
                int nivel = CostaBuildTuning.Option(appliedBuild, CostaBuildTuning.Part.Stripe);
                faixaKitUltra.gameObject.SetActive(nivel > 0);
                faixaKitUltra.localScale = new Vector3(.10f + .052f * nivel, .024f, .70f);
            }
            if (difusorKitUltra != null)
            {
                int nivel = CostaBuildTuning.Option(appliedBuild, CostaBuildTuning.Part.Bumper);
                difusorKitUltra.gameObject.SetActive(nivel > 0);
                difusorKitUltra.localScale = new Vector3(1.12f + nivel * .19f, .036f + nivel * .024f, .13f + nivel * .06f);
            }
        }

        private void MontarCabineUltra(HarborBlockout art, CostaCatalogoUltra.Ficha ficha)
        {
            using var escopo = art.EscopoDoCarroHd(true);
            assinaturaUltra = new GameObject("Ultra • assinatura " + ficha.Nome).transform;
            assinaturaUltra.SetParent(shell, false);
            assinaturaUltra.gameObject.layer = shell.gameObject.layer;
            Vector3 volante = steeringPivot.localPosition;
            Color tom = ShowroomCor(ficha.Cor);
            Color couro = Color.Lerp(new(.05f,.062f,.073f), tom, .235f);
            Color metal = Color.Lerp(new(.43f,.49f,.52f), tom, .48f);
            var preto = new Color(.032f,.040f,.045f);
            Transform P(string nome, Vector3 onde, Vector3 escala, Color cor, Finish acabamento = Finish.Standard,
                PrimitiveType forma = PrimitiveType.Cube)
            {
                var p = art.Part(assinaturaUltra, forma, "Ultra interior · " + nome, onde, escala, cor, false, acabamento);
                p.layer = shell.gameObject.layer;
                if (p.TryGetComponent(out Renderer r))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    if (acabamento == Finish.Couro)
                        r.sharedMaterial = art.MaterialDeCenaUltra(cor, CostaPacoteUltra.Grupo.Couro);
                    if (nome is "luz de relação" or "linha de troca" or "barras de instrumentos")
                        r.sharedMaterial = art.MaterialNeon(cor);
                }
                return p.transform;
            }

            float y = volante.y - .093f;
            float z = volante.z + .185f;
            P("console revestido", new(0,y-.13f,z-.20f), new(.29f,.145f,.49f), couro, Finish.Couro);
            P("friso transversal", new(0,y+.035f,z+.03f), new(1.19f,.022f,.04f), metal, Finish.Metal);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 banco = CentroDoBanco(lado);
                P("costura contrastante do assento", banco + new Vector3(lado * .137f,.014f,-.018f),
                    new(.016f,.008f,.254f), tom);
            }

            // Cada painel tem silhueta/disposição própria, não só uma cor diferente.
            switch (ficha.Cabine)
            {
                case 0: // ilha central com três comandos e rádio
                    P("rádio flutuante",new(0,y+.064f,z-.14f),new(.28f,.105f,.024f),preto);
                    for(int i=-1;i<=1;i++) P("seletor de ar",new(i*.081f,y-.032f,z-.173f),new(.039f,.035f,.034f),tom,Finish.Metal,PrimitiveType.Sphere);
                    break;
                case 1:
                    P("prateleira de nogueira",new(.17f,y+.048f,z+.005f),new(.88f,.050f,.105f),tom);
                    for(int i=0;i!=4;i++) P("lâmina acetinada",new(.12f,y+.075f,z-.04f+i*.019f),new(.71f,.004f,.007f),metal,Finish.Metal);
                    break;
                case 2:
                    P("tela voltada ao piloto",new(-.298f,y+.080f,z-.104f),new(.39f,.145f,.028f),preto).localRotation=Quaternion.Euler(9,12,0);
                    P("luz de relação",new(-.300f,y+.098f,z-.125f),new(.31f,.016f,.009f),tom,Finish.Standard);
                    break;
                case 3:
                    for(int i=0;i!=3;i++) P("manômetro circular",new(-.29f+i*.132f,y+.111f,z-.05f),new(.105f,.098f,.023f),metal,Finish.Metal,PrimitiveType.Sphere);
                    P("suporte de pista",new(-.17f,y+.041f,z-.032f),new(.44f,.09f,.14f),preto);
                    break;
                case 4:
                    P("ponte de alumínio",new(0,y-.02f,z-.23f),new(.32f,.067f,.43f),metal,Finish.Metal).localRotation=Quaternion.Euler(-11,0,0);
                    for(int i=0;i!=5;i++) P("teclas basculantes",new(-.11f+i*.055f,y+.029f,z-.22f),new(.026f,.028f,.062f),tom);
                    break;
                case 5:
                    P("visor de telemetria",new(-.303f,y+.119f,z-.03f),new(.29f,.133f,.022f),preto);
                    P("linha de troca",new(-.303f,y+.162f,z-.046f),new(.25f,.014f,.008f),tom,Finish.Standard);
                    P("suporte de telemetria",new(-.303f,y+.036f,z-.005f),new(.19f,.11f,.11f),metal,Finish.Metal);
                    break;
                case 6:
                    for(int lado=-1;lado<=1;lado+=2) P("alça de trilha",new(lado*.25f,y+.029f,z-.14f),new(.065f,.12f,.067f),tom,Finish.Rubber);
                    P("rádio de trilha e moldura",new(.071f,y+.069f,z-.08f),new(.245f,.15f,.060f),preto);
                    P("faixa da sintonia",new(.071f,y+.090f,z-.117f),new(.18f,.027f,.006f),metal,Finish.Metal);
                    break;
                case 7:
                    P("rádio retrô horizontal",new(.026f,y+.044f,z-.080f),new(.33f,.105f,.029f),metal,Finish.Metal);
                    P("visor analógico",new(.026f,y+.054f,z-.101f),new(.21f,.020f,.009f),preto);
                    for(int lado=-1;lado<=1;lado+=2) P("botão cromado",new(.026f+lado*.133f,y+.046f,z-.109f),new(.045f,.045f,.030f),tom,Finish.Metal,PrimitiveType.Sphere);
                    break;
                case 8:
                    P("volante com aro sugerido na moldura",new(-.239f,y+.055f,z-.070f),new(.51f,.098f,.105f),preto);
                    for(int i=0;i!=4;i++) P("fendas do console cupê",new(.17f+i*.088f,y+.052f,z-.137f),new(.057f,.040f,.024f),tom);
                    break;
                default:
                    P("faixa integral de instrumentos",new(-.015f,y+.099f,z-.075f),new(.92f,.089f,.020f),preto);
                    for(int i=0;i!=7;i++) P("barras de instrumentos",new(-.390f+i*.117f,y+.099f,z-.089f),new(.09f,.014f,.008f),tom,Finish.Standard);
                    P("eixo central em carbono",new(0,y-.025f,z-.275f),new(.17f,.061f,.255f),metal,Finish.Metal);
                    break;
            }
            float capô = CabineBaixa ? .570f : .660f;
            faixaKitUltra = P("assinatura externa de vinil",new(0,capô,1.44f),new(.14f,.023f,.70f),tom,Finish.Paint);
            difusorKitUltra = P("assinatura do difusor traseiro",
                new(0,.205f,-2.195f),new(1.43f,.070f,.18f),metal,Finish.Metal);
        }

        internal static Color ShowroomCor(int rgb) => new Color(((rgb >> 16) & 255) / 255f,
            ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
