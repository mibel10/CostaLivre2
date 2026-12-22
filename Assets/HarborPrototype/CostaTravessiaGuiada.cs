using System;

namespace CostaLivre
{
    internal struct CostaTravessiaGuiada
    {
        internal const float Preparar = .64f, Navegar = 9.10f, Duracao = Preparar + Navegar;
        internal enum Resultado { Nenhum, Navegando, Atracou, Assumiu }
        private float x0, z0, x1, z1, rumo0, variacaoRumo, distancia, tempo;
        private bool lemeArmado;

        internal bool Ativa { get; private set; }
        internal float X { get; private set; }
        internal float Z { get; private set; }
        internal float Rumo { get; private set; }
        internal float Velocidade { get; private set; }

        internal bool Iniciar(float inicioX, float inicioZ, float fimX, float fimZ, float rumo)
        {
            this = default;
            if (!float.IsFinite(inicioX) || !float.IsFinite(inicioZ) ||
                !float.IsFinite(fimX) || !float.IsFinite(fimZ) || !float.IsFinite(rumo)) return false;
            float dx = fimX - inicioX, dz = fimZ - inicioZ;
            distancia = MathF.Sqrt(dx * dx + dz * dz);
            // Ninguém extrapola o percurso curto de um cais a outro.
            if (!float.IsFinite(distancia) || distancia < 2f || distancia > 47f) return false;
            rumo0 = Giro(rumo);
            float alvo = MathF.Atan2(dx, dz) * (180f / MathF.PI);
            variacaoRumo = Giro(alvo - rumo0 + 180f) - 180f;
            x0 = X = inicioX; z0 = Z = inicioZ;
            x1 = fimX; z1 = fimZ;
            Rumo = rumo0;
            Ativa = true;
            return true;
        }

        internal void Cancelar() => this = default;

        internal Resultado Avancar(float dt, float leme, float acelerador)
        {
            if (!Ativa || !float.IsFinite(dt) || dt <= 0f) return Resultado.Nenhum;
            float comando = Math.Max(float.IsFinite(leme) ? Math.Abs(leme) : 0f,
                float.IsFinite(acelerador) ? Math.Abs(acelerador) : 0f);
            // O mesmo botão/direção que trouxe o pedestre até o cais não
            // deve desligar a travessia antes de ele soltar o controle.
            if (comando <= .16f) lemeArmado = true;
            else if (lemeArmado && comando >= .40f)
            {
                Ativa = false;
                return Resultado.Assumiu;
            }
            tempo = Math.Min(Duracao, tempo + Math.Min(.10f, dt));
            Rumo = Giro(rumo0 + variacaoRumo * Suave(Math.Clamp(tempo / Preparar, 0f, 1f)));
            if (tempo >= Duracao)
            {
                X = x1;
                Z = z1;
                Velocidade = 0f;
                Ativa = false;
                return Resultado.Atracou;
            }

            float u = Math.Clamp((tempo - Preparar) / Navegar, 0f, 1f), s = Suave(u);
            X = x0 + (x1 - x0) * s;
            Z = z0 + (z1 - z0) * s;
            Velocidade = distancia * (6f * u * (1f - u)) / Navegar;
            return Resultado.Navegando;
        }

        private static float Suave(float t) => t * t * (3f - 2f * t);
        private static float Giro(float x) => ((x % 360f) + 360f) % 360f;
    }
}
