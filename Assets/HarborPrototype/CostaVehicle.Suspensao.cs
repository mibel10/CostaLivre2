using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        // O raio visual é independente da aderência e do envelope de colisão.
        // Quando furado, a redução é radial (Y e Z): elipse girando faria o
        // centro quicar uma vez a cada meia volta, mesmo parado num piso plano.
        private const float RaioFurado = .76f;
        // Os quatro valores pertencem à mesma mola e zeram juntos.
        // O ângulo de rolagem continua independente ao trocar só o piso.
        private struct EstadoDaMola
        {
            internal float Curso, Velocidade, Piso, Apoio;
        }
        private readonly EstadoDaMola[] suspensao;
        private readonly Vector3[] pontoDoPiso, decliveDoPiso;
        private float multiplicadorPneu = 1f;
        private CostaAssentamento assentamento;
        private CostaTermicaFreio termicaFreio;
        private CostaBackfireEscapamento backfire;
        private CostaIgnicaoVeicular ignicao;
        private Renderer[] renderersCarroceria;
        private Renderer[] renderersRodas;
        private MaterialPropertyBlock blocoCosmetico;
        private static readonly int PropSujeiraPiso = Shader.PropertyToID("_SujeiraPiso");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");
        private float sujeiraAplicada = -1f;
        private float brilhoFreioAplicado = -1f;
        private float farolIgnicaoAplicado = 1f;
        private float proximoBackfireVisual;

        internal float SujeiraAtual { get; private set; }
        internal int EstagioFumacaAtual { get; private set; }
        internal float BrilhoDiscoFreio => termicaFreio.Brilho;
        internal float PulsoBackfire => backfire.Pulso;
        internal float IntensidadeFaroisIgnicao => ignicao.IntensidadeFarois > 0f ? ignicao.IntensidadeFarois : 1f;

        // Aplica sujeira de piso com cache de renderers e MaterialPropertyBlock (zero-GC por quadro).
        internal void AplicarSujeiraPiso(float sujeira, MaterialPropertyBlock blocoExterno = null)
        {
            float valor = float.IsNaN(sujeira) || float.IsInfinity(sujeira) ? 0f : Mathf.Clamp01(sujeira);
            SujeiraAtual = valor;
            if (sujeiraAplicada >= 0f && Mathf.Abs(valor - sujeiraAplicada) <= 0.005f)
                return;
            if (shell == null) return;
            renderersCarroceria ??= shell.GetComponentsInChildren<Renderer>(true);
            var bloco = blocoExterno ?? (blocoCosmetico ??= new MaterialPropertyBlock());
            for (int i = 0; i < renderersCarroceria.Length; i++)
            {
                var r = renderersCarroceria[i];
                if (r == null) continue;
                r.GetPropertyBlock(bloco);
                bloco.SetFloat(PropSujeiraPiso, valor);
                r.SetPropertyBlock(bloco);
            }
            sujeiraAplicada = valor;
        }

        // Aplica efeitos visuais de disco de freio, backfire e ignição dos faróis (PC/Xbox).
        internal void AplicarDetalhesMecanicosVisuais(CostaEffects efeitos, float? brilhoOverride = null,
            float? backfireOverride = null, float? faroisOverride = null)
        {
            float farois = faroisOverride.HasValue
                ? (float.IsFinite(faroisOverride.Value) && faroisOverride.Value > 0.001f ? Mathf.Clamp01(faroisOverride.Value) : 1f)
                : IntensidadeFaroisIgnicao;
            if (Mathf.Abs(farois - farolIgnicaoAplicado) > 0.03f)
            {
                farolIgnicaoAplicado = farois;
                AtualizarFarois();
            }
            if (Application.isMobilePlatform) return;

            float brilho = brilhoOverride.HasValue
                ? (float.IsFinite(brilhoOverride.Value) ? Mathf.Clamp01(brilhoOverride.Value) : 0f)
                : BrilhoDiscoFreio;
            if (wheels != null && (brilhoFreioAplicado < 0f || Mathf.Abs(brilho - brilhoFreioAplicado) > 0.02f))
            {
                if (renderersRodas == null || renderersRodas.Length != wheels.Length)
                {
                    renderersRodas = new Renderer[wheels.Length];
                    for (int i = 0; i < wheels.Length; i++)
                        renderersRodas[i] = wheels[i] != null ? wheels[i].GetComponentInChildren<Renderer>(true) : null;
                }
                var bloco = blocoCosmetico ??= new MaterialPropertyBlock();
                Color emissao = brilho > 0.02f ? new Color(1.0f, 0.34f, 0.06f) * (brilho * 1.4f) : Color.black;
                for (int i = 0; i < renderersRodas.Length; i++)
                {
                    var r = renderersRodas[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(bloco);
                    bloco.SetColor(PropEmissionColor, emissao);
                    r.SetPropertyBlock(bloco);
                }
                brilhoFreioAplicado = brilho;
            }

            float pulso = backfireOverride.HasValue
                ? (float.IsFinite(backfireOverride.Value) ? Mathf.Clamp01(backfireOverride.Value) : 0f)
                : PulsoBackfire;
            if (pulso > 0.05f && efeitos != null && Root != null && Time.time >= proximoBackfireVisual)
            {
                proximoBackfireVisual = Time.time + 0.095f;
                Vector3 saida = Root.TransformPoint(new Vector3(0f, 0.34f, -BodyLength * 0.5f));
                bool azul = NitroActive ||
                    CostaBuildTuning.Option(appliedBuild, CostaBuildTuning.Part.Exhaust) >= 3 ||
                    CostaBuildTuning.Option(appliedBuild, CostaBuildTuning.Part.Engine) >= 3;
                efeitos.ChamaEscapamento(saida, -Root.forward, azul);
            }
        }

        // Aplica estado cosmético recebido da rede (Protocolo 61).
        internal void AplicarCosmeticoRemoto(float sujeira, float brilhoFreio, float pulsoBackfire,
            float faroisIgnicao, CostaEffects efeitos)
        {
            AplicarSujeiraPiso(sujeira);
            AplicarDetalhesMecanicosVisuais(efeitos, brilhoFreio, pulsoBackfire, faroisIgnicao);
        }

        // Leitura segura do curso individual da mola para detalhes visuais sem alterar a física.
        internal float CursoDaMola(int i) => (uint)i < (uint)suspensao.Length ? suspensao[i].Apoio : 0f;

        internal void IniciarIgnicao()
        {
            if (!Application.isMobilePlatform)
                ignicao.Iniciar();
        }

        // Atualiza freio incandescente, backfire e ignição apenas em PC/Xbox.
        internal bool AtualizarDetalhesMecanicos(float dt, float freio, float acelerador, bool nitro = false)
        {
            if (Application.isMobilePlatform)
            {
                termicaFreio.Resetar();
                backfire.Resetar();
                ignicao.Resetar();
                return false;
            }
            bool esportivo = IsSportsBody ||
                style is Style.StreetBike or Style.Flecha or Style.Superbike or Style.Cross ||
                CostaBuildTuning.Option(appliedBuild, CostaBuildTuning.Part.Exhaust) >= 2 ||
                CostaBuildTuning.Option(appliedBuild, CostaBuildTuning.Part.Engine) >= 2;
            termicaFreio.Avancar(dt, speed, freio, esportivo);
            ignicao.Avancar(dt);
            return backfire.Avancar(dt, speed, acelerador, esportivo, nitro);
        }

        private float RaioDaRoda(int i) =>
            wheelRest[i].y * multiplicadorPneu * ((TireMask & (1 << i)) == 0 ? 1f : RaioFurado);

        // Zera estados cosméticos e térmicos em reparo, lavagem ou reset de combate.
        internal void ResetarCosmeticos()
        {
            termicaFreio.Resetar();
            backfire.Resetar();
            ignicao.Resetar();
            SujeiraAtual = 0f;
            EstagioFumacaAtual = 0;
            sujeiraAplicada = -1f;
            brilhoFreioAplicado = -1f;
            farolIgnicaoAplicado = 1f;
            proximoBackfireVisual = 0f;
            var bloco = blocoCosmetico;
            if (renderersCarroceria != null)
            {
                bloco ??= (blocoCosmetico = new MaterialPropertyBlock());
                for (int i = 0; i < renderersCarroceria.Length; i++)
                {
                    var r = renderersCarroceria[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(bloco);
                    bloco.SetFloat(PropSujeiraPiso, 0f);
                    r.SetPropertyBlock(bloco);
                }
            }
            if (renderersRodas != null)
            {
                bloco ??= (blocoCosmetico = new MaterialPropertyBlock());
                for (int i = 0; i < renderersRodas.Length; i++)
                {
                    var r = renderersRodas[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(bloco);
                    bloco.SetColor(PropEmissionColor, Color.black);
                    r.SetPropertyBlock(bloco);
                }
            }
        }

        private void RestaurarSuspensao()
        {
            chassisPitch = chassisRoll = 0f;
            assentamento = default;
            ResetarCosmeticos();
            shell.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            System.Array.Clear(suspensao, 0, suspensao.Length);
            System.Array.Clear(decliveDoPiso, 0, decliveDoPiso.Length);
            System.Array.Clear(contatoDeRoda, 0, contatoDeRoda.Length);
            alvoDosEixos = pisoDosEixos = PisoDosEixos.Seco;
            novaAmostra = false;
            proximaLeituraDoPiso = atualizaAtritoDePiso = 0f;
            nextGroundSample = 0;
            apoioDePneu = null;
            UltimoRastro = -1f;
            ApoiarPneus(0f);
        }

        // Usa o plano que já foi amostrado pela suspensão. Não risca o ar
        // ao sair de uma rampa nem projeta a marca sobre o teto de outro carro.
        internal bool LerPegada(int i, out Vector3 centro, out Vector3 lado)
        {
            lado = default;
            if (!LerCentroPegada(i, out centro, out Vector3 escala, out _)) return false;
            lado = Root.right * ((IsBike ? .074f : .112f) * multiplicadorPneu * escala.x);
            lado.y -= Vector3.Dot(decliveDoPiso[i], lado);
            return true;
        }

        private bool LerCentroPegada(int i, out Vector3 centro, out Vector3 escala, out float erro)
        {
            centro = escala = default;
            erro = 0f;
            if ((uint)i >= wheels.Length || decliveDoPiso[i].y < .5f) return false;
            Vector3 eixo = decliveDoPiso[i];
            escala = shell.localScale;
            centro = wheels[i].position - Vector3.up * (RaioDaRoda(i) * escala.y);
            Vector3 passo = centro - pontoDoPiso[i];
            erro = Vector3.Dot(passo, eixo);
            if (passo.sqrMagnitude > 30f || Mathf.Abs(erro) > .115f) return false;
            centro.y += .014f - erro;
            return true;
        }

        private static float CursoDoCubo(float piso, float raio, float altura, float unidade)
        {
            return Mathf.Clamp((piso + raio - altura) / unidade, -.32f, .32f);
        }

        // Lê os planos da sondagem que já alimenta a suspensão, sem raycasts
        // adicionais. Em uma rampa, projeta por no máximo 1,5 m entre amostras.
        private void ApoiarPneus(float dt, bool orientarRodas = false)
        {
            Vector3 escala = shell.localScale;
            shell.GetLocalPositionAndRotation(out Vector3 posicao, out Quaternion inclinacao);
            float altura = posicao.y;
            Vector3 vertical = Quaternion.Inverse(inclinacao) * Vector3.up;
            float unidade = Mathf.Max(.5f, vertical.y * escala.y);
            float resposta = 1f - Mathf.Exp(-42f * dt);
            Root.GetPositionAndRotation(out Vector3 origem, out Quaternion rumo);
            // O raio usa a âncora do chassi, nunca a pose visual da roda.
            // Envie giro e apoio juntos por subpasso. Reparo e reset só movem o centro.
            GiroDasRodas giro = orientarRodas ? PosarVolante() : default;
            for (int i = 0; i < wheels.Length; i++)
            {
                Vector3 centro = Vector3.Scale(wheelRest[i], escala);
                ref var mola = ref suspensao[i];
                float destino = mola.Piso;
                if (decliveDoPiso[i].y > .5f)
                {
                    Vector3 passo = origem + rumo * centro - pontoDoPiso[i];
                    if (passo.x * passo.x + passo.z * passo.z < 2.25f)
                        destino = Mathf.Clamp(centro.y - Vector3.Dot(decliveDoPiso[i], passo), -.095f, .17f);
                }
                mola.Apoio = Mathf.Lerp(mola.Apoio, destino, resposta);
                float raio = RaioDaRoda(i) * escala.y;
                float y = altura + Vector3.Dot(vertical, centro);
                // Compense a oscilação já aplicada à carroceria, em vez de somar
                // duas vezes a mesma mola. Limite o curso em saltos/colisões.
                float curso = CursoDoCubo(mola.Apoio, raio, y, unidade);
                Vector3 local = wheelRest[i] + Vector3.up * curso;
                posesDasRodas[i].Aplicar(wheels[i], local,
                    orientarRodas ? giro.Proxima(wheelSpin[i], wheelRest[i].z > 0f) : (Quaternion?)null);
                PosarPincaDaReserva(i, local);
            }
        }
    }
}
