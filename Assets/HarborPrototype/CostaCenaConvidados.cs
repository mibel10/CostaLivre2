using UnityEngine;
using static CostaLivre.CostaDesafioDeRitmo;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaCenaConvidados
    {
        private const int TotalLuzes = 6;
        private static readonly Color Marfim = new(.9f, .84f, .69f);
        private static readonly Color Turquesa = new(.13f, .62f, .63f);
        private static readonly Color Cobre = new(.91f, .43f, .23f);
        private static readonly Color Escuro = new(.066f, .11f, .16f);
        private readonly Transform praca, palco;
        private readonly GameObject planoDeCalado, planoDoPalco;
        private readonly Light[] luzes = new Light[TotalLuzes];
        private readonly MeshRenderer[] lentes = new MeshRenderer[TotalLuzes];
        private readonly Material[] lentesAcesas = new Material[TotalLuzes];
        private readonly Material lenteApagada, pulsoNeutro, pulsoAtivo, pulsoCerto, pulsoErro;
        private readonly MeshRenderer[] sinaisPraca = new MeshRenderer[Respostas], sinaisPalco = new MeshRenderer[Respostas];
        private readonly HarborBlockout arte;
        private readonly Vector3 origemPraca, origemPalco;
        private CostaRigConvidado dio, manon, daniela;
        private GameObject protagonista;
        private int luzesAcesas = -1;
        private int gestoRespondido = -1;
        private float respostaAte;
        private bool respostaCerta;

        internal CostaCenaConvidados(HarborBlockout arte, Transform pai, Vector3 pontoPraca, Vector3 pontoPalco)
        {
            this.arte = arte;
            origemPraca = pontoPraca;
            origemPalco = pontoPalco;
            praca = CriarLocal("Praça do desafio de Calado", pai, pontoPraca);
            palco = CriarLocal("Cenografia do Último Refrão", pai, pontoPalco);
            planoDeCalado = CriarLocal("Demonstração de Dio", praca, pontoPraca).gameObject;
            planoDoPalco = CriarLocal("Coreografia da orla", palco, pontoPalco).gameObject;

            lenteApagada = arte.MaterialDoConvidado(new(.12f, .17f, .19f));
            pulsoNeutro = arte.MaterialDoConvidado(new(.20f, .24f, .27f));
            pulsoAtivo = arte.MaterialNeon(new(.67f, .42f, .12f));
            pulsoCerto = arte.MaterialNeon(new(.11f, .55f, .36f));
            pulsoErro = arte.MaterialNeon(new(.51f, .12f, .10f));

            Piso(praca, "Faixa de pedra da praça", new(0f, .048f, 0f), new(5.8f, .012f, 4.25f), new(.31f,.38f,.38f));
            Piso(praca, "Faixa central", new(0f, .056f, 0f), new(5.55f, .009f, .075f), Marfim);
            Piso(praca, "Linha oeste", new(-2.72f, .055f, 0f), new(.06f, .014f, 4.0f), Turquesa);
            Piso(praca, "Linha leste", new(2.72f, .055f, 0f), new(.06f, .014f, 4.0f), Turquesa);
            PintarMarcos(praca, sinaisPraca, -1.72f);
            Vector3 placa = new(0f, 1.28f, 1.90f);
            Piso(praca, "Placa do desafio de Calado", placa, new(2.65f, .47f, .12f), Escuro);
            Piso(praca, "Suporte da placa de Calado", new(0f, .55f, 1.92f), new(.09f, 1.10f, .10f), Escuro);
            arte.Sign(L("POSE OR LOSE (JOJO)", "POSE OU PERDE (JOJO)"),
                pontoPraca + placa + new Vector3(0f, 0f, -.08f), .24f, Marfim);

            Piso(palco, "Tablado do refrão", new(0, .053f, 1.38f), new(4.9f,.045f,2.84f), Escuro);
            Piso(palco, "Borda de cobre", new(0,.08f,.03f), new(4.67f,.018f,.09f), Cobre);
            Piso(palco, "Travessa superior", new(0f,2.62f,2.62f), new(4.8f,.09f,.10f), Escuro);
            PintarMarcos(palco, sinaisPalco, .16f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Piso(palco, "Coluna da travessa", new(lado * 2.33f, 1.33f, 2.62f), new(.12f,2.60f,.13f), Escuro);
                Piso(palco, "Painel acústico", new(lado * 1.83f,.99f,2.68f), new(.77f,1.87f,.06f),
                    lado < 0 ? Turquesa : Cobre);
                Piso(palco, "Remate do painel", new(lado * 1.83f,1.55f,2.63f), new(.77f,.065f,.04f), Marfim);
            }
            for (int i = 0; i < TotalLuzes; i++)
            {
                float x = -1.93f + i * .772f;
                Vector3 ponto = new(x, 2.52f, 2.57f);
                Color cor = i % 2 == 0 ? Turquesa : Cobre;
                Piso(palco, "Carcaça da luminária", ponto, new(.23f,.23f,.25f), Escuro);
                lentes[i] = Piso(palco, "Indicador da luminária", ponto + new Vector3(0,0,-.14f),
                    new(.15f,.10f,.05f), Escuro);
                lentesAcesas[i] = arte.MaterialNeon(cor);
                if (Application.isMobilePlatform && i % 2 != 0)
                    continue;
                Transform suporte = CriarLocal("Foco do palco", planoDoPalco.transform, pontoPalco + ponto);
                suporte.rotation = Quaternion.LookRotation(new Vector3(x * -.25f, -1.75f, -1.7f));
                var luz = suporte.gameObject.AddComponent<Light>();
                luz.type = LightType.Spot;
                luz.range = 5.2f;
                luz.spotAngle = 71f;
                luz.color = cor;
                luz.intensity = Application.isMobilePlatform ? 3f : 2f;
                luz.shadows = LightShadows.None;
                luzes[i] = luz;
            }
            Desativar();
        }

        private static Transform CriarLocal(string nome, Transform pai, Vector3 posicao)
        {
            Transform local = new GameObject(nome).transform;
            local.SetParent(pai, false);
            local.position = posicao;
            return local;
        }

        private MeshRenderer Piso(Transform raiz, string nome, Vector3 ponto, Vector3 tamanho, Color cor)
        {
            var render = arte.Part(raiz, PrimitiveType.Cube, nome, ponto, tamanho, cor).GetComponent<MeshRenderer>();
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return render;
        }

        private void PintarMarcos(Transform raiz, MeshRenderer[] linhas, float z)
        {
            for (int i = 0; i < linhas.Length; i++)
                linhas[i] = Piso(raiz, $"Batida {i + 1}", new((i - 1) * 1.23f, .086f, z),
                    new(.61f, .014f, .20f), Marfim);
        }

        internal bool Ativar(Missao tipo, Transform jogador, GameObject modeloDio, GameObject modeloManon, GameObject modeloDaniela)
        {
            gestoRespondido = -1;
            if (tipo == Missao.Pose)
            {
                dio ??= CostaRigConvidado.Montar(modeloDio, planoDeCalado.transform, new(1.28f,.06f,1.18f), 180f, arte);
                if (dio == null)
                    return false;
                Vector3 pos = jogador.position - origemPraca;
                float lado = pos.x > .48f ? -1f : 1f;
                dio.Raiz.localPosition = new(lado * 1.37f, .06f, 1.18f);
                dio.Raiz.localRotation = Quaternion.Euler(0, 180f - lado * 12f, 0);
                protagonista = jogador.gameObject;
                planoDeCalado.SetActive(true);
            }
            else
            {
                manon ??= CostaRigConvidado.Montar(modeloManon, planoDoPalco.transform, new(-.86f,.084f,1.38f), 169f, arte);
                daniela ??= CostaRigConvidado.Montar(modeloDaniela, planoDoPalco.transform, new(.86f,.084f,1.47f), 191f, arte);
                if (manon == null || daniela == null)
                    return false;
                planoDoPalco.SetActive(true);
            }
            return true;
        }

        internal void Desativar()
        {
            planoDeCalado.SetActive(false);
            planoDoPalco.SetActive(false);
            protagonista = null;
            PintarLuzes(0);
            RestaurarSinais(sinaisPraca);
            RestaurarSinais(sinaisPalco);
        }

        internal void MostrarResposta(int gesto, bool certa, double tempo)
        {
            gestoRespondido = gesto;
            respostaCerta = certa;
            respostaAte = (float)tempo + .30f;
        }

        internal void Apresentar(CostaDesafioDeRitmo jogo, Camera camera, float dt, bool corte = false)
        {
            bool pose = jogo.Tipo == Missao.Pose;
            var fase = jogo.Etapa;
            int pulso = jogo.Pulso;
            bool demo = fase == Fase.Demonstracao, resposta = fase == Fase.Resposta, resultado = fase == Fase.Resultado;
            bool emResposta = resposta && jogo.Decorrido < respostaAte && gestoRespondido >= 0;
            int gesto = demo ? jogo.Comando(pulso) : emResposta && respostaCerta ? gestoRespondido : -1;
            float fracao = jogo.AndamentoDoPulso;
            if (pose)
            {
                dio.PoseDoDesafio(gesto, fracao, resultado, jogo.Venceu, dt);
                AtualizarSinais(sinaisPraca, jogo);
            }
            else
            {
                manon.Dancar(demo || resposta ? jogo.Comando(pulso) : -1,
                    fracao, true, resposta, jogo.Venceu, resultado, dt);
                daniela.Dancar(gesto, fracao, false, resposta, jogo.Venceu, resultado, dt);
                AtualizarSinais(sinaisPalco, jogo);
                PintarLuzes(fase == Fase.Entrada ? TotalLuzes :
                    Mathf.Min(TotalLuzes, jogo.Acertos * TotalLuzes / jogo.AcertosParaVencer));
            }

            Vector3 foco, vista;
            if (pose)
            {
                Vector3 alvoDio = dio.Raiz.position + new Vector3(0f, .98f, 0f);
                Vector3 alvoJogador = protagonista.transform.position + new Vector3(0f, .92f, 0f);
                foco = demo ? Vector3.Lerp(alvoDio, alvoJogador, .28f) : Vector3.Lerp(alvoJogador, alvoDio, .45f);
                vista = foco + new Vector3(.70f, 1.0f, -5.1f);
            }
            else
            {
                foco = origemPalco + new Vector3(0, 1.04f, 1.46f);
                vista = foco + new Vector3(demo ? -.54f : .63f, .83f, -5.15f);
            }
            // A margem acima do rodapé mantém pés e mãos visíveis.
            foco.y -= .24f;
            if (Physics.Linecast(foco + Vector3.up * .28f, vista, out RaycastHit obstaculo,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && obstaculo.distance > 1.65f)
                vista = Vector3.MoveTowards(obstaculo.point, foco, .26f);
            float transicao = corte ? 1f : 1f - Mathf.Exp(-4f * dt);
            Transform enquadramento = camera.transform;
            enquadramento.position = Vector3.Lerp(enquadramento.position, vista, transicao);
            enquadramento.rotation = Quaternion.Slerp(enquadramento.rotation,
                Quaternion.LookRotation(foco - vista), transicao);
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, pose ? 44f : 42f, transicao);
        }

        private void AtualizarSinais(MeshRenderer[] sinais, CostaDesafioDeRitmo jogo)
        {
            for (int i = 0; i < sinais.Length; i++)
            {
                Material material = jogo.Estado(i) switch
                {
                    Julgamento.Acerto => pulsoCerto,
                    Julgamento.Erro => pulsoErro,
                    _ => jogo.Pulso == i && (jogo.Etapa == Fase.Demonstracao || jogo.NaJanela)
                        ? pulsoAtivo : pulsoNeutro
                };
                if (sinais[i].sharedMaterial != material)
                    sinais[i].sharedMaterial = material;
            }
        }

        private void RestaurarSinais(MeshRenderer[] sinais)
        {
            foreach (var render in sinais)
                render.sharedMaterial = pulsoNeutro;
        }

        private void PintarLuzes(int acesas)
        {
            if (luzesAcesas == acesas)
                return;
            luzesAcesas = acesas;
            for (int i = 0; i < TotalLuzes; i++)
            {
                bool acesa = i < acesas;
                lentes[i].sharedMaterial = acesa ? lentesAcesas[i] : lenteApagada;
                if (luzes[i] != null)
                    luzes[i].enabled = acesa;
            }
        }
    }
}
