using System;

namespace CostaLivre
{
    // Registro local sem alocação por quadro para arcos de direção de dano no HUD.
    // Ângulo em graus relativo à câmera no plano XZ (0 = frente, +90 = direita).
    internal sealed class CostaIndicadorDeDano
    {
        internal const int Capacidade = 4;
        private const float DuracaoCheia = 0.6f;
        private const float DuracaoTotal = 1.0f;
        private const float JanelaMesmaDirecao = 20f;

        private readonly float[] angulos = new float[Capacidade];
        private readonly float[] inicios = new float[Capacidade];

        internal CostaIndicadorDeDano() => Limpar();

        internal void Limpar()
        {
            for (int i = 0; i < Capacidade; i++)
            {
                angulos[i] = 0f;
                inicios[i] = float.NegativeInfinity;
            }
        }

        internal void Registrar(float ox, float oz, float cx, float cz, float fx, float fz, float agora)
        {
            if (!float.IsFinite(ox + oz + cx + cz + fx + fz + agora))
                return;
            float dx = ox - cx;
            float dz = oz - cz;
            if (dx * dx + dz * dz < 1e-6f)
                return;
            float f2 = fx * fx + fz * fz;
            if (f2 < 1e-6f)
                return;
            float invF = 1f / MathF.Sqrt(f2);
            fx *= invF;
            fz *= invF;
            float frente = dx * fx + dz * fz;
            float direita = dx * fz - dz * fx;
            float angulo = MathF.Atan2(direita, frente) * (180f / MathF.PI);

            int destino = 0;
            float maisAntigo = float.PositiveInfinity;
            for (int i = 0; i < Capacidade; i++)
            {
                if (Alfa(i, agora) > 0f && MathF.Abs(DeltaAngulo(angulos[i], angulo)) < JanelaMesmaDirecao)
                {
                    inicios[i] = agora;
                    return;
                }
                if (inicios[i] < maisAntigo)
                {
                    maisAntigo = inicios[i];
                    destino = i;
                }
            }
            angulos[destino] = angulo;
            inicios[destino] = agora;
        }

        internal float Alfa(int i, float agora)
        {
            if ((uint)i >= Capacidade || !float.IsFinite(agora))
                return 0f;
            float idade = agora - inicios[i];
            if (!(idade >= 0f && idade < DuracaoTotal))
                return 0f;
            return idade <= DuracaoCheia ? 1f : 1f - (idade - DuracaoCheia) / (DuracaoTotal - DuracaoCheia);
        }

        internal float Angulo(int i) => (uint)i < Capacidade ? angulos[i] : 0f;

        private static float DeltaAngulo(float a, float b)
        {
            float d = (b - a) % 360f;
            if (d > 180f) d -= 360f;
            else if (d < -180f) d += 360f;
            return d;
        }
    }
}
