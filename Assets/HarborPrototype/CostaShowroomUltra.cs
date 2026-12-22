using System;
using UnityEngine;
using UnityEngine.Rendering;
using static CostaLivre.CostaText;
using Finish = CostaLivre.HarborBlockout.Finish;
using Part = CostaLivre.CostaBuildTuning.Part;

namespace CostaLivre
{
    internal sealed class CostaShowroomUltra
    {
        internal static readonly Vector3 Centro = CostaDealership.SantaLuzShowroom + new Vector3(0,0,6.6f);
        internal static readonly Vector3 PainelModelo = Centro + new Vector3(-3.35f,0,-1.87f);
        internal static readonly Vector3 PainelElevador = Centro + new Vector3(3.36f,0,-1.87f);
        internal static readonly Vector3 PainelKit = Centro + new Vector3(3.39f,0,1.30f);
        private static readonly Vector3 baseDoElevador = new(0,.1f,.36f);
        internal enum Comando { Nenhum, Modelo, Elevador, Kit }
        private readonly HarborBlockout arte;
        private readonly Transform dono;
        private Transform sala, elevador;
        private TextMesh nome;
        private CostaVehicle exposto;
        private float altura, abertura;
        private int indice;
        private bool subir, sobMedida;

        internal CostaShowroomUltra(HarborBlockout arte, Transform dono)
        { this.arte = arte; this.dono = dono; }

        internal bool Montado => sala != null && exposto != null;
        internal static bool Perto(Vector3 p, float raio) =>
            (p - Centro).sqrMagnitude <= raio * raio;

        internal static Comando NoPainel(Vector3 posicao)
        {
            if (Mathf.Abs(posicao.y) > 1.5f) return Comando.Nenhum;
            if ((posicao - PainelModelo).sqrMagnitude < 1.24f * 1.24f) return Comando.Modelo;
            if ((posicao - PainelElevador).sqrMagnitude < 1.24f * 1.24f) return Comando.Elevador;
            if ((posicao - PainelKit).sqrMagnitude < 1.24f * 1.24f) return Comando.Kit;
            return Comando.Nenhum;
        }

        internal string Nome => CostaCatalogoUltra.Obter(indice).Nome;

        internal string Texto(Comando comando) => comando switch
        {
            Comando.Modelo => L("Show the next car", "Exibir o próximo carro"),
            Comando.Elevador => subir ? L("Lower the lift", "Baixar elevador") : L("Raise the lift", "Subir elevador"),
            Comando.Kit => sobMedida ? L("Return to stock", "Ver original") : L("Show tuned trim & open doors", "Ver tuning e abrir portas"),
            _ => string.Empty
        };

        internal void Atualizar(bool perto, bool habilitado, float dt, Func<int,CostaVehicle> modelo)
        {
            if (!habilitado)
            {
                Liberar();
                return;
            }
            if (!perto)
            {
                if (sala != null && sala.gameObject.activeSelf) sala.gameObject.SetActive(false);
                return;
            }
            if (sala == null) Montar();
            if (!sala.gameObject.activeSelf) sala.gameObject.SetActive(true);
            if (exposto == null) Exibir(modelo);
            float nova = CostaCatalogoUltra.AlturaNova(altura, subir, dt);
            if (nova != altura)
            {
                altura = nova;
                elevador.localPosition = baseDoElevador + Vector3.up * altura;
            }
            if (exposto == null) return;
            float novaAbertura = Mathf.MoveTowards(abertura, sobMedida ? .86f : 0f, Mathf.Max(0f,dt) * 1.85f);
            if (novaAbertura != abertura)
            {
                abertura = novaAbertura;
                exposto.PoseDoor(-1, abertura);
                exposto.PoseDoor(1, abertura * .82f);
            }
        }

        internal string Usar(Comando comando, Func<int,CostaVehicle> modelo)
        {
            if (!Montado) return null;
            switch (comando)
            {
                case Comando.Modelo:
                    indice = CostaCatalogoUltra.Proximo(indice);
                    Exibir(modelo);
                    return L("On display: ", "Em exibição: ") + Nome;
                case Comando.Elevador:
                    subir = !subir;
                    return subir ? L("Demonstration lift rising", "Elevador de demonstração subindo")
                        : L("Demonstration lift lowering", "Elevador de demonstração descendo");
                case Comando.Kit:
                    sobMedida = !sobMedida;
                    AplicarKit();
                    return sobMedida ? L("Showroom tune (preview only)", "Tuning da vitrine (somente demonstração)")
                        : L("Factory trim", "Acabamento original");
                default:
                    return null;
            }
        }

        private void Montar()
        {
            sala = new GameObject("Costa Motors • galeria de luxo Ultra").transform;
            sala.SetParent(dono, false);
            sala.position = Centro;
            Color pedra = new(.125f,.182f,.205f);
            Color nogueira = new(.395f,.210f,.115f);
            Color latão = new(.765f,.572f,.287f);
            Color chuva = new(.14f,.29f,.36f,.31f);
            Color preto = new(.049f,.063f,.076f);
            Color linho = new(.910f,.843f,.713f);
            Color quente = new(1.0f,.76f,.43f);
            Color fria = new(.34f,.77f,.90f);

            Transform Caixa(string etiqueta, Vector3 p, Vector3 s, Color cor, Finish ac = Finish.Standard, Transform pai = null)
            {
                var parte = arte.Part(pai ?? sala,PrimitiveType.Cube,etiqueta,p,s,cor,finish:ac);
                if (parte.TryGetComponent(out Renderer r) && ac != Finish.VidroPredio)
                {
                    r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
                    if (ac == Finish.Couro)
                        r.sharedMaterial = arte.MaterialDeCenaUltra(cor, CostaPacoteUltra.Grupo.Couro);
                    else if (etiqueta == "Pedestal de demonstração")
                        r.sharedMaterial = arte.MaterialDeCenaUltra(cor, CostaPacoteUltra.Grupo.Placa);
                }
                return parte.transform;
            }
            void Lum(string etiqueta, Vector3 p, Vector3 s, Color cor, Transform pai = null)
            {
                Transform faixa = Caixa(etiqueta,p,s,cor,Finish.Standard,pai);
                if (faixa.TryGetComponent(out Renderer r)) r.sharedMaterial = arte.MaterialNeon(cor);
            }
            TextMesh Placa(string titulo, Vector3 p, float escala, Color cor)
            {
                TextMesh txt = arte.Sign(titulo,sala.TransformPoint(p),escala,cor);
                if (txt != null) txt.transform.SetParent(sala,true);
                return txt;
            }
            void Lampada(Vector3 p, Color cor)
            {
                var spot = new GameObject("Foco da galeria").AddComponent<Light>();
                spot.transform.SetParent(sala,false);
                spot.transform.localPosition = p;
                spot.transform.localRotation = Quaternion.Euler(90,0,0);
                spot.type = LightType.Spot;
                spot.spotAngle = 72f;
                spot.innerSpotAngle = 43f;
                spot.range = 5.0f;
                spot.intensity = 2.25f;
                spot.color = cor;
                spot.shadows = LightShadows.None;
            }

            Caixa("Piso de pedra lapidada",new(0,.025f,0),new(10.6f,.052f,8.85f),pedra,Finish.Metal);
            Caixa("Faixa de circulação clara",new(0,.053f,-3.23f),new(10.1f,.010f,1.46f),linho);
            Caixa("Cobertura flutuante Costa Motors",new(0,3.87f,.13f),new(11.03f,.16f,8.65f),preto,Finish.Metal);
            Caixa("Fáscia de nogueira",new(0,3.72f,-4.10f),new(10.85f,.31f,.18f),nogueira);
            // Ritmo de marcenaria sob o teto preto: peças largas e estreitas
            // alternam simetricamente, mesma contagem e altura livre.
            for(int i=-4;i<=4;i++)
                Caixa("Ripa do forro",new(i*1.02f,3.76f,0),new(i%2==0?.36f:.24f,.05f,8.06f),nogueira);
            Caixa("Parede expositora de nogueira",new(0,1.73f,4.08f),new(10.48f,3.37f,.23f),nogueira);
            Color veio = new(.225f,.112f,.059f);
            for(int i=-5;i<=5;i++)
                Caixa("Relevo vertical da nogueira",new(i*.78f,1.73f,3.938f),new(i%2==0?.075f:.045f,3.29f,.065f),veio);
            Lum("Assinatura de entrada",new(0,3.545f,-4.22f),new(10.48f,.024f,.042f),quente);
            for(int lado=-1;lado<=1;lado+=2)
            {
                for(int ponta=-1;ponta<=1;ponta+=2)
                    Caixa("Coluna estrutural",new(lado*5.23f,1.88f,ponta*3.82f),new(.22f,3.77f,.22f),latão,Finish.Metal);
                // Vidro só na metade de fundo: entrada frontal e corredor lateral abertos.
                Caixa("Vitral com transparência",new(lado*5.24f,1.86f,1.98f),new(.026f,3.47f,3.54f),chuva,Finish.VidroPredio);
                Caixa("Base do lounge",new(lado*4.13f,.25f,2.62f),new(1.45f,.48f,1.58f),preto,Finish.Couro);
                Caixa("Encosto do lounge",new(lado*4.66f,.58f,2.62f),new(.27f,.52f,1.59f),nogueira,Finish.Couro);
                Lum("Luz rasante lateral",new(lado*4.64f,.061f,0),new(.024f,.014f,7.3f),fria);
                Caixa("Trilho do elevador",new(lado*1.84f,1.41f,.36f),new(.18f,2.82f,.22f),latão,Finish.Metal);
                Lum("Faixa de segurança do elevador",new(lado*1.84f,.11f,-1.14f),new(.035f,.026f,.46f),quente);
                Lampada(new(lado*1.46f,3.62f,1.05f),CostaLuzDetalhe.LuzDoAtelie(quente, lado < 0));
            }
            Placa("COSTA MOTORS • ATELIÊ",new(0,3.73f,-4.21f),.187f,linho);
            Placa("COLEÇÃO ESPECIAL",new(0,2.93f,3.92f),.17f,linho);
            nome = Placa("",new(0,2.57f,3.91f),.136f,quente);
            foreach (var (p,titulo) in new[] {
                (PainelModelo, "MODELO / MODEL"), (PainelElevador, "ELEVADOR / LIFT"), (PainelKit, "TUNING")
            })
            {
                Vector3 local = p - Centro;
                Caixa("Pedestal de demonstração",local+Vector3.up*.445f,new(.61f,.90f,.49f),preto,Finish.Metal);
                Lum("Tela do pedestal",local+new Vector3(0,.901f,0),new(.54f,.031f,.39f),fria);
                Placa(titulo,local+new Vector3(0,.71f,-.251f),.072f,linho);
            }

            elevador = new GameObject("Elevador motorizado • plataforma de demonstração").transform;
            elevador.SetParent(sala,false);
            elevador.localPosition = baseDoElevador;
            Caixa("Base móvel do elevador",Vector3.zero,new(3.49f,.16f,4.91f),preto,Finish.Metal,elevador);
            for(int lado=-1;lado<=1;lado+=2)
            {
                Caixa("Barra que acompanha o carro",new(lado*1.75f,0,0),new(.18f,.18f,4.97f),latão,Finish.Metal,elevador);
                Lum("Sinal da plataforma",new(lado*1.40f,.065f,-2.41f),new(.38f,.04f,.045f),quente,elevador);
            }
        }

        private void Exibir(Func<int,CostaVehicle> buscar)
        {
            DesmontarCarro();
            var ficha = CostaCatalogoUltra.Obter(indice);
            var carro = buscar(ficha.Indice);
            if (carro == null || carro.VisualStyle.ToString() != ficha.Estilo) return;
            exposto = new CostaVehicle(arte,elevador,elevador.TransformPoint(Vector3.up*.085f),195f,carro.OriginalPaint,
                style:carro.VisualStyle,preview:true,entregaOrla:carro.TemAcabamentoDaOrla);
            exposto.DefinirEsculturaHd(arte,arte.PacoteHdAtivo);
            exposto.DefinirCabineUltra(arte,true);
            abertura = 0f;
            AplicarKit();
            if (nome != null) nome.text = ficha.Nome + "  •  " + (indice+1) + "/" + CostaCatalogoUltra.Total;
        }

        private void AplicarKit()
        {
            if (exposto == null) return;
            long ajuste = 0L;
            var ficha = CostaCatalogoUltra.Obter(indice);
            if (sobMedida)
            {
                ajuste = CostaBuildTuning.Change(ajuste,Part.Wheels,1 + ficha.Kit % 3);
                ajuste = CostaBuildTuning.Change(ajuste,Part.Bumper,1 + ficha.Kit % 3);
                ajuste = CostaBuildTuning.Change(ajuste,Part.Stripe,1 + ficha.Cabine % 3);
                ajuste = CostaBuildTuning.Change(ajuste,Part.Color,ficha.Cor);
                ajuste = CostaBuildTuning.Change(ajuste,Part.Seats,1 + ficha.Cabine % 3);
                ajuste = CostaBuildTuning.Change(ajuste,Part.Underglow,1 + ficha.Cabine % 3);
                ajuste = CostaBuildTuning.Change(ajuste,Part.CabinLight,1 + ficha.Cabine % 3);
            }
            exposto.ApplyBuild(ajuste);
            exposto.DefinirCabineUltra(arte,true);
            exposto.SetRunningLights(sobMedida ? 1f : .62f);
        }

        private void DesmontarCarro()
        {
            if (exposto == null) return;
            arte.LiberarVeiculoDePrevia(exposto);
            exposto = null;
        }

        internal void Liberar()
        {
            DesmontarCarro();
            if (sala == null) return;
            sala.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(sala.gameObject);
            sala = null;
            altura = 0f;
            subir = false;
            sobMedida = false;
            indice = 0;
        }
    }
}
