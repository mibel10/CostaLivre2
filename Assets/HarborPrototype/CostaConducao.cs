using System;

namespace CostaLivre
{
    // Cálculos em m/s e graus, sem depender da cena, de buffers nem do FPS.
    internal static class CostaConducao
    {
        // Cronômetro concedido apenas ao concluir a animação de entrada.
        internal static float PrazoDeEscolta(float metros) =>
            Math.Clamp(25f + .42f * metros, 45f, 420f);

        internal static float MargemDeGiro(float raio, float graus)
        {
            // A maior distância de um vértice à sua posição na orientação
            // média é a corda correspondente à metade do giro.
            return 2f * raio * (float)Math.Sin(Math.Min(180f, Math.Abs(graus)) * Math.PI / 720d);
        }

        internal static float VelocidadeDeContato(float normalOrigem, float normalDestino)
        {
            if (!float.IsFinite(normalOrigem) || !float.IsFinite(normalDestino)) return 0f;
            return Math.Clamp(normalDestino - normalOrigem, 0f, 180f);
        }

        internal static float LimiteAvariado(float maxima, int quantidade) => quantidade switch
        {
            0 => maxima,
            1 => maxima * .75f,
            2 => maxima * .45f,
            3 => maxima * .20f,
            _ => Math.Min(maxima, 10f / 3.6f)
        };

        private static float Faixa(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        // Integral exata da curva quadrática de intensidade durante o passo.
        // Nenhum empurrão atrasado ao voltar a acelerar depois de parar na parede.
        internal static float ConsumirImpulso(ref float restante, float duracao, float dt)
        {
            if (!(restante > 0f) || !(dt > 0f)) return 0f;
            float antes = restante;
            restante = Math.Max(0f, antes - dt);
            if (!(duracao > 0f)) return 0f;
            float a = Math.Min(1f, antes / duracao), b = Math.Min(1f, restante / duracao);
            return (a * a + a * b + b * b) * (Math.Min(dt, antes) / (3f * dt));
        }

        // Consumo longitudinal de aderência. Nem controle de tração virtual
        // nem correção da rede podem conceder mais força do que em linha reta.
        internal static float Tracao(float deriva, float piso, float recuperacao) =>
            1f - Faixa((Math.Abs(deriva) - 3f) / 14f) *
                Math.Clamp(.20f + (1f - piso) * .19f - .09f * (recuperacao - 1f), .12f, .39f);

        internal static float PerdaEmDeriva(float deriva, float piso, float recuperacao) =>
            (2.15f + 2.8f * Faixa(Math.Abs(deriva) / 19f)) * (.62f + .38f * piso) *
                Math.Clamp(recuperacao, .80f, 1.20f);

        internal static float ReservaLateral(float aceleracao, bool freando, bool derrapando)
        {
            if (derrapando) return .72f;
            float carga = Faixa(Math.Abs(aceleracao) / (freando ? 24f : 18f));
            return 1f - carga * (freando ? .32f : .16f);
        }

        // Só amacia o excesso de esterço. Preserve o pequeno ajuste de
        // trajetória, as manobras de estacionamento e a derrapagem deliberada.
        internal static float LimitarCurva(float giro, float velocidade, float lateral, bool deriva)
        {
            if (deriva || velocidade <= 10f) return giro;
            float limite = (lateral + 11f) * 57.29578f / velocidade;
            float excesso = Math.Max(0f, Math.Abs(giro) - limite);
            float ajuda = Faixa((velocidade - 10f) / 23f);
            return giro - Math.Sign(giro) * excesso * ajuda * .84f;
        }

        // A componente paralela sobrevive à colisão com atrito. Ao raspar
        // de frente, descarte o resíduo numérico em vez de inverter a direção.
        internal static float RetencaoNaParede(float alinhamento)
        {
            float normal = Math.Clamp(Math.Abs(alinhamento), 0f, 1f);
            if (normal > .985f) return 0f;
            return (float)Math.Sqrt(1f - normal * normal) * (1f - .36f * normal);
        }

        internal static float DesvioRestante(float pretendido, float ateContato, float retencao) =>
            Math.Max(0f, pretendido - ateContato) * Math.Clamp(retencao, 0f, 1f);

        // Não emende atravessando uma troca de câmera, um salto ou uma
        // reconciliação. O limite é espacial e temporal, não um nº de quadros.
        internal static bool EmendarPneu(float intervalo, float distancia2, float velocidade)
        {
            if (!(intervalo > 0f && intervalo <= .19f && distancia2 >= .0025f) ||
                !float.IsFinite(velocidade)) return false;
            float trecho = .62f + Math.Min(100f, Math.Abs(velocidade)) * intervalo * 1.38f;
            return distancia2 <= trecho * trecho;
        }

        internal static byte MarcaDoPneu(float idade, bool forte)
        {
            float vida = forte ? 18f : 10f;
            if (!(idade >= 0f && idade < vida)) return 0;
            // Fade curto no fim. O mesmo segmento não precisa ser recomposto
            // enquanto a roda está longe e a opacidade ainda não mudou.
            return (byte)((forte ? 106f : 37f) * Faixa((vida - idade) * .38f) + .5f);
        }

        internal static float IntervaloDoPiso(float velocidade, bool mobile) =>
            mobile ? Math.Clamp(2.7f / Math.Max(1f, velocidade), .0667f, .14f)
                   : Math.Clamp(1.8f / Math.Max(1f, velocidade), .045f, .095f);

        internal static float Transferencia(float eixo, float aceleracao, float rolagem) =>
            Math.Clamp(eixo * aceleracao * .0024f * rolagem, -.074f, .074f);

        internal static float Arfagem(float diferenca, float aceleracao) =>
            Math.Clamp(diferenca * 10f - aceleracao * .08f, -8f, 8f);
    }
}
