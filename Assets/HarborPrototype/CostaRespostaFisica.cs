using System;

namespace CostaLivre
{
    // A resposta só descreve a pose. Posição, vida e o relógio da ação continuam
    // pertencendo ao controlador/host. Todos os ângulos estão em graus.
    internal static class CostaRespostaFisica
    {
        internal static float Suave(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        internal static float Abalo(float fase, float intensidade)
        {
            if (!(fase > 0f && fase < 1f) || float.IsNaN(intensidade) || float.IsInfinity(intensidade)) return 0f;
            float ataque = Suave(fase / .18f) * (1f - Suave((fase - .18f) / .43f));
            float volta = Suave((fase - .47f) / .22f) * (1f - Suave((fase - .69f) / .31f));
            return (6f + 16f * Math.Clamp(intensidade, 0f, 1f)) * (ataque - .14f * volta);
        }
    }

    // Corpo articulado leve: integração semi-implícita, batente unilateral do
    // piso e amortecimento. Não há Rigidbody extra colidindo com o jogador.
    internal struct CostaQueda
    {
        private float angulo, velocidade, descanso;
        internal bool Ativa { get; private set; }
        internal bool Dormindo => descanso >= .6f;
        internal float Peso { get; private set; }
        internal float Inclinacao => angulo * Peso;

        internal void Iniciar(float forca)
        {
            if (float.IsInfinity(forca) || float.IsNaN(forca)) forca = 0f;
            angulo = Inclinacao;
            velocidade = 112f + 139f * Math.Clamp(forca, 0f, 1f);
            descanso = 0f;
            Ativa = true;
            Peso = 1f;
        }

        // Tempo negativo = queda sem recuperação (ou ainda em voo).
        internal void Avancar(float dt, bool voo, float restante = -1f)
        {
            if (!Ativa || !(dt > 0f && dt <= float.MaxValue) || float.IsNaN(restante)) return;
            if (restante == 0f) { this = default; return; }
            Peso = restante < 0f ? 1f : CostaRespostaFisica.Suave(restante / .60f);
            if (Dormindo) return;
            float tempo = Math.Min(dt, .1f);
            int n = Math.Max(1, (int)Math.Ceiling(tempo * 120f));
            float h = tempo / n;
            for (int i = 0; i < n; i++)
            {
                // No ar o impulso perde força; ao apoiar, o peso completa a queda.
                if (voo)
                    velocidade += ((74f - angulo) * 43f - velocidade * 11f) * h;
                else
                    velocidade += (275f + 5f * angulo - velocidade * 1.35f) * h;
                angulo += velocidade * h;
                if (angulo >= 87f)
                {
                    angulo = 87f;
                    velocidade = velocidade > 58f ? -velocidade * .135f : 0f;
                }
                if (!voo && angulo == 87f && velocidade == 0f)
                    descanso += h;
                else descanso = 0f;
            }
        }
    }
}
