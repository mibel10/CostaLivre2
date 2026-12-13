using System;

namespace CostaLivre
{
    // Pé esquerdo no contato em 0, direito em .5. O relógio é espacial:
    // andar contra um obstáculo ou perder um quadro de animação não inventa passos.
    internal struct CostaPassada
    {
        private float ciclo;
        internal float Ciclo => ciclo;
        internal bool Esquerdo => ciclo < .5f;

        // Trilhas originais de Walker: apoio de caminhada = 54 mm / frame
        // (23 intervalos), corrida = ~240 mm (16). Amplie o passo só ao
        // ultrapassar a marcha natural, sem mudar a velocidade de gameplay.
        internal static float MetrosPorCiclo(float velocidade, bool correr, bool agachado)
        {
            if (correr) return 3.84f;
            if (agachado) return 1.60f;
            float t = Math.Min(1f, Math.Max(0f, (velocidade - 1.65f) / 2.5f));
            return 1.242f + .838f * t * t * (3f - 2f * t);
        }

        internal bool Avancar(float metros, float velocidade, bool correr, bool agachado)
        {
            if (!(metros >= 0f && metros <= 1.5f && velocidade >= 0f && velocidade < 60f))
            {
                ciclo = 0f;
                return false;
            }
            if (metros <= .00001f || velocidade < .08f) return false;
            float fase = ciclo + metros / MetrosPorCiclo(velocidade, correr, agachado);
            bool contato = (int)(ciclo * 2f) != (int)(fase * 2f);
            ciclo = fase - (int)fase;
            return contato;
        }

        // Inicio do apoio medido nas curvas de foot_L, não no início do arquivo.
        internal static float NoClipe(float ciclo, bool correr)
        {
            float fase = ciclo + (correr ? .276f : .065f);
            return fase - (int)fase;
        }

        internal static float Apoio(float ciclo, bool correr, int lado)
        {
            float t = ciclo - lado * .5f;
            if (t < 0f) t += 1f;
            // O tornozelo da corrida atinge a menor altura no quadro 6/17.
            // Entre os apoios da corrida há voo. Não segure o calcanhar no ar.
            float soltar = correr ? .133f : .49f;
            float f = Math.Min(1f, Math.Max(0f, Math.Min(t / .026f, (soltar - t) / .073f)));
            return f * f * (3f - 2f * f);
        }
    }
}
