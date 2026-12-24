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
        private MaterialPropertyBlock blocoCosmetico;
        private static readonly int PropSujeiraPiso = Shader.PropertyToID("_SujeiraPiso");
        private float sujeiraAplicada = -1f;

        internal float SujeiraAtual { get; private set; }
        internal float BrilhoDiscoFreio => termicaFreio.Brilho;
        internal float PulsoBackfire => backfire.Pulso;
        internal float IntensidadeFaroisIgnicao => ignicao.IntensidadeFarois;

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

        // Leitura segura do curso individual da mola para detalhes visuais sem alterar a física.
        internal float CursoDaMola(int i) => (uint)i < (uint)suspensao.Length ? suspensao[i].Apoio : 0f;

        internal void IniciarIgnicao()
        {
            if (!Application.isMobilePlatform)
                ignicao.Iniciar();
        }

        // Atualiza freio incandescente, backfire e ignição apenas em PC/Xbox.
        internal bool AtualizarDetalhesMecanicos(float dt, float freio, float acelerador)
        {
            if (Application.isMobilePlatform)
            {
                termicaFreio.Resetar();
                backfire.Resetar();
                ignicao.Resetar();
                return false;
            }
            bool esportivo = IsSportsBody || style == Style.StreetBike || style == Style.Flecha;
            termicaFreio.Avancar(dt, speed, freio, esportivo);
            ignicao.Avancar(dt);
            return backfire.Avancar(dt, speed, acelerador, esportivo);
        }

        private float RaioDaRoda(int i) =>
            wheelRest[i].y * multiplicadorPneu * ((TireMask & (1 << i)) == 0 ? 1f : RaioFurado);

        private void RestaurarSuspensao()
        {
            chassisPitch = chassisRoll = 0f;
            assentamento = default;
            termicaFreio.Resetar();
            backfire.Resetar();
            ignicao.Resetar();
            SujeiraAtual = 0f;
            sujeiraAplicada = -1f;
            if (renderersCarroceria != null)
            {
                var bloco = blocoCosmetico ??= new MaterialPropertyBlock();
                for (int i = 0; i < renderersCarroceria.Length; i++)
                {
                    var r = renderersCarroceria[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(bloco);
                    bloco.SetFloat(PropSujeiraPiso, 0f);
                    r.SetPropertyBlock(bloco);
                }
            }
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
