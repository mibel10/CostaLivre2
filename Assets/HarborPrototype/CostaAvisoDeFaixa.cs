using System;

namespace CostaLivre
{
    internal static class CostaAvisoDeFaixa
    {
        internal const int Total = 3;
        private const float Duracao = 65f;
        internal const float MargemVerde = 2.5f;

        internal static (float x, float z) Ponto(int i, float xPorto, float zLeste) => i switch
        {
            0 => (xPorto, 23.41f), 1 => (12.42f, zLeste), _ => (23.64f, zLeste)
        };

        internal static int Perto(float x, float y, float z, float xPorto, float zLeste, float raio)
        {
            if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z) || Math.Abs(y - .10f) > .58f) return -1;
            for (int i = 0; i < Total; ++i)
            {
                var p = Ponto(i,xPorto,zLeste);
                float dx = x - p.x, dz = z - p.z;
                if (dx*dx + dz*dz <= raio*raio) return i;
            }
            return -1;
        }

        // Não anuncia verde terminando, nem transforma vermelho/amarelo em permissão.
        internal static bool PodeAnunciar(int agora, int emInstantes) => agora == 1 && emInstantes == 1;
        internal static bool DentroDoPrazo(float agora, float inicio)
        {
            float elapsed = agora - inicio;
            return float.IsFinite(elapsed) && elapsed >= 0f && elapsed < Duracao;
        }
    }
}
