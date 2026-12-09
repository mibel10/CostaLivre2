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
        private readonly Material lenteApagada, marcaLivre, marcaOcupada;
        private readonly Transform marcaDoTrio;
        private readonly MeshRenderer[] contornoDaMarca = new MeshRenderer[4];
        private readonly HarborBlockout arte;
        private readonly Vector3 origemPraca, origemPalco;
        private CostaRigConvidado dio, manon, daniela;
        private Transform protagonista, corpoDoProtagonista;
        private Collider colisorDoProtagonista;
        private readonly RaycastHit[] obstaculosDaCamera = new RaycastHit[12];
        private int luzesAcesas = -1;
        private Vector3 ladoDaRevelacao;
        private readonly MeshRenderer[] faixasDio = new MeshRenderer[3];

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
            marcaLivre = arte.MaterialNeon(new(.94f, .64f, .22f));
            marcaOcupada = arte.MaterialNeon(new(.18f, .78f, .51f));
            marcaDoTrio = CriarLocal("Terceira posição do trio", planoDoPalco.transform, pontoPalco);
            float raio = RaioDaMarca * .93f;
            contornoDaMarca[0] = Piso(marcaDoTrio, "Frente da marca", new(0, 0, -raio), new(raio * 2, .014f, .048f), Marfim);
            contornoDaMarca[1] = Piso(marcaDoTrio, "Fundo da marca", new(0, 0, raio), new(raio * 2, .014f, .048f), Marfim);
            contornoDaMarca[2] = Piso(marcaDoTrio, "Lado esquerdo", new(-raio, 0, 0), new(.048f, .014f, raio * 2), Marfim);
            contornoDaMarca[3] = Piso(marcaDoTrio, "Lado direito", new(raio, 0, 0), new(.048f, .014f, raio * 2), Marfim);

            Piso(praca, "Faixa de pedra da praça", new(0f, .048f, 0f), new(5.8f, .012f, 4.25f), new(.31f,.38f,.38f));
            Piso(praca, "Faixa central", new(0f, .056f, 0f), new(5.55f, .009f, .075f), Marfim);
            Piso(praca, "Linha oeste", new(-2.72f, .055f, 0f), new(.06f, .014f, 4.0f), Turquesa);
            Piso(praca, "Linha leste", new(2.72f, .055f, 0f), new(.06f, .014f, 4.0f), Turquesa);
            Piso(praca, "Limite frontal da pose", new(0f, .055f, -1.96f), new(5.44f, .014f, .06f), Turquesa);
            faixasDio[0] = Piso(planoDeCalado.transform, "Abrigo direito", new(1.48f,.064f,-.11f), new(1.95f,.008f,3.56f), Turquesa);
            faixasDio[1] = Piso(planoDeCalado.transform, "Abrigo esquerdo", new(-1.48f,.064f,-.11f), new(1.95f,.008f,3.56f), Turquesa);
            faixasDio[2] = Piso(planoDeCalado.transform, "Abrigo central", new(0,.064f,-.11f), new(.84f,.008f,3.56f), Turquesa);
            Vector3 placa = new(0f, 1.28f, 1.90f);
            Piso(praca, "Placa do desafio de Calado", placa, new(2.65f, .47f, .12f), Escuro);
            Piso(praca, "Suporte da placa de Calado", new(0f, .55f, 1.92f), new(.09f, 1.10f, .10f), Escuro);
            arte.Sign(L("POSE OR LOSE (JOJO)", "POSE OU PERDE (JOJO)"),
                pontoPraca + placa + new Vector3(0f, 0f, -.08f), .24f, Marfim);

            Piso(palco, "Tablado do refrão", new(0, .053f, 1.38f), new(4.9f,.045f,2.84f), Escuro);
            Piso(palco, "Borda de cobre", new(0,.08f,.03f), new(4.67f,.018f,.09f), Cobre);
            Piso(palco, "Travessa superior", new(0f,2.62f,2.62f), new(4.8f,.09f,.10f), Escuro);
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

        internal bool Ativar(Missao tipo, Transform jogador, Transform corpo, GameObject modeloDio,
            GameObject modeloManon, GameObject modeloDaniela)
        {
            if (tipo == Missao.Pose)
            {
                dio ??= CostaRigConvidado.Montar(modeloDio, planoDeCalado.transform, new(1.28f,.06f,1.18f), 180f, arte);
                if (dio == null)
                    return false;
                Vector3 pos = jogador.position - origemPraca;
                float lado = pos.x > .48f ? -1f : 1f;
                dio.Raiz.localPosition = new(lado * 1.37f, .06f, 1.18f);
                dio.Raiz.localRotation = Quaternion.Euler(0, 180f - lado * 12f, 0);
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
            protagonista = jogador;
            corpoDoProtagonista = corpo;
            colisorDoProtagonista = jogador.GetComponent<CharacterController>();
            ladoDaRevelacao = Vector3.zero;
            return true;
        }

        internal void Desativar()
        {
            planoDeCalado.SetActive(false);
            planoDoPalco.SetActive(false);
            protagonista = null;
            corpoDoProtagonista = null;
            colisorDoProtagonista = null;
            PintarLuzes(0);
            marcaDoTrio.gameObject.SetActive(false);
        }

        internal void Apresentar(CostaDesafioDeRitmo jogo, Camera camera, float dt, bool corte = false)
        {
            var fase = jogo.Etapa;
            Vector3 localJogador = protagonista.position;
            Vector3 foco = localJogador + Vector3.up * 1.05f;
            Vector3 deslocamento = new(0, 2.28f, -5.65f);
            bool pose = jogo.Tipo == Missao.Pose;
            float fov = 48f;
            if (pose)
            {
                bool parado = fase == Fase.TempoParado;
                bool revelacao = fase is Fase.Revelacao or Fase.Resultado;
                for (int i = 0; i < faixasDio.Length; i++)
                {
                    bool ativa = parado && jogo.Duelo.Fase == i && !jogo.Duelo.Encerrado;
                    if (faixasDio[i].enabled != ativa) faixasDio[i].enabled = ativa;
                }
                if (parado)
                {
                    float faseEntrada = Mathf.SmoothStep(0, 1, jogo.Duelo.EntradaDaFase);
                    float lado = jogo.Duelo.Fase == 0 ? -.56f : jogo.Duelo.Fase == 1 ? .56f : 0f;
                    foco = Vector3.Lerp(foco, dio.Raiz.position + Vector3.up * 1.1f, Mathf.Lerp(.37f, .13f, faseEntrada));
                    deslocamento = new Vector3(lado * faseEntrada, 2.28f, -5.65f);
                    fov = Mathf.Lerp(43f, 49f, faseEntrada);
                }
                dio.PoseDoDesafio(parado ? jogo.Duelo.Fase : 0, parado && !jogo.Duelo.Janela ? 0f : jogo.Pulso,
                    revelacao, jogo.Venceu, dt);
                if (revelacao)
                {
                    if (ladoDaRevelacao == Vector3.zero)
                    {
                        Vector3 rosto = corpoDoProtagonista.forward;
                        rosto.y = 0f;
                        ladoDaRevelacao = rosto.normalized;
                        corte = true;
                    }
                    float giro = Mathf.SmoothStep(-23f, 23f, jogo.ProgressoDaRevelacao);
                    deslocamento = Quaternion.Euler(0, giro, 0) * ladoDaRevelacao * 3.7f + Vector3.up * 1.02f;
                    foco = Vector3.Lerp(foco, dio.Raiz.position + Vector3.up, .18f);
                    fov = 45f;
                }
            }
            else
            {
                Vector3 vaga = jogo.MarcaAtual;
                float balanco = Mathf.Sin(jogo.Pulso * Mathf.PI * 2f);
                PosicionarDancarina(manon, vaga, -1f, balanco, dt, corte);
                PosicionarDancarina(daniela, vaga, 1f, -balanco, dt, corte);
                bool formando = fase == Fase.Formacao;
                bool bis = fase == Fase.Bis;
                bool final = fase == Fase.Resultado || bis;
                manon.Dancar(formando ? 0 : -1, jogo.Pulso, true, formando, jogo.Venceu, final, dt);
                daniela.Dancar(formando ? 2 : -1, jogo.Pulso, false, formando, jogo.Venceu, final, dt);
                AtualizarMarca(jogo);
                int luzesDaFormacao = jogo.Formacoes * TotalLuzes / TotalFormacoes;
                PintarLuzes(fase == Fase.Entrada ? TotalLuzes :
                    Mathf.Clamp(Mathf.RoundToInt(luzesDaFormacao * jogo.EnergiaDoPalco +
                        (jogo.Pulso < .16f ? jogo.EnergiaDoPalco : 0f)), 0, TotalLuzes));
                foco = Vector3.Lerp(foco, origemPalco + new Vector3(0, .98f, 1.24f), .62f);
                deslocamento = new(0, 2.05f, -5.25f);
                if (bis)
                {
                    float t = Mathf.SmoothStep(0, 1, jogo.ProgressoDoBis);
                    foco = origemPalco + new Vector3(0, .94f, 1.34f);
                    deslocamento = new Vector3(Mathf.Lerp(1.18f, -.64f, t), Mathf.Lerp(1.72f, 1.24f, t), Mathf.Lerp(-5.18f, -4.05f, t));
                    fov = Mathf.Lerp(48f, 43f, t);
                    if (jogo.Venceu) PintarLuzes(TotalLuzes);
                }
            }

            Vector3 vista = VistaSemObstaculo(foco, deslocamento);
            float transicao = corte ? 1f : 1f - Mathf.Exp(-5f * dt);
            Transform enquadramento = camera.transform;
            Vector3 posicao = Vector3.Lerp(enquadramento.position, vista, transicao);
            enquadramento.SetPositionAndRotation(posicao, Quaternion.LookRotation(foco - posicao));
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, fov, transicao);
        }

        private Vector3 VistaSemObstaculo(Vector3 foco, Vector3 deslocamento)
        {
            float alcance = deslocamento.magnitude;
            Vector3 direcao = deslocamento / alcance;
            int acertos = Physics.SphereCastNonAlloc(foco, .20f, direcao, obstaculosDaCamera, alcance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < acertos; i++)
                if (obstaculosDaCamera[i].collider != colisorDoProtagonista)
                    alcance = Mathf.Min(alcance, Mathf.Max(.30f, obstaculosDaCamera[i].distance - .13f));
            return foco + direcao * alcance;
        }

        private static void PosicionarDancarina(CostaRigConvidado dancarina, Vector3 vaga, float lado, float balanco,
            float dt, bool corte)
        {
            var raiz = dancarina.Raiz;
            Vector3 destino = new(vaga.x + lado * (1.13f + .095f * balanco), .084f,
                Mathf.Min(2.20f, vaga.z + .51f + balanco * .11f));
            raiz.localPosition = corte ? destino : Vector3.Lerp(raiz.localPosition, destino, 1f - Mathf.Exp(-4f * dt));
            raiz.localRotation = Quaternion.Euler(0, 180f - 22f * lado, balanco * 3f);
        }

        private void AtualizarMarca(CostaDesafioDeRitmo jogo)
        {
            bool visivel = jogo.MarcaDisponivel;
            if (marcaDoTrio.gameObject.activeSelf != visivel)
                marcaDoTrio.gameObject.SetActive(visivel);
            if (!visivel)
                return;
            marcaDoTrio.localPosition = jogo.MarcaAtual;
            // A faixa frontal mantém uma referência de preenchimento além da mudança de cor.
            var faixa = contornoDaMarca[0].transform;
            Vector3 escala = faixa.localScale;
            escala.x = RaioDaMarca * 1.86f * Mathf.Lerp(.30f, 1f, jogo.ProgressoDaMarca);
            faixa.localScale = escala;
            var material = jogo.ProgressoDaMarca > 0f ? marcaOcupada : marcaLivre;
            foreach (var render in contornoDaMarca)
                if (render.sharedMaterial != material)
                    render.sharedMaterial = material;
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
