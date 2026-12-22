using System;

namespace CostaLivre
{
    internal static class CostaAlamedaDoMirante
    {
        internal const float Duracao = 55f;
        internal const float EntradaX = 47.05f, EntradaZ = 91.88f;
        internal const float ChegadaX = 48f, ChegadaZ = 117f;
        private const float Altura = .046f;
        internal const int Total = 6;

        internal static (float x, float z) Marco(int i) => i switch
        {
            0 => (46.3f, 94.6f), 1 => (48.3f, 97.7f), 2 => (49.1f, 101.8f),
            3 => (49.2f, 106.2f), 4 => (48.8f, 110.6f), 5 => (48.3f, 114.7f),
            _ => (ChegadaX, ChegadaZ)
        };

        internal static bool PertoDaEntrada(float x, float y, float z) =>
            Dentro(x, y, z, EntradaX, EntradaZ, 1.15f);

        internal static bool Chegou(float x, float y, float z) =>
            Dentro(x, y, z, ChegadaX, ChegadaZ, 1.8f);

        private static bool Dentro(float x, float y, float z, float cx, float cz, float raio)
        {
            float dx = x - cx, dz = z - cz, dy = y - Altura;
            return dx * dx + dy * dy + dz * dz <= raio * raio;
        }

        internal static bool NoPasseio(float x, float y, float z) =>
            x >= 36f && x <= 57f && z >= 90.5f && z <= 121f && Math.Abs(y - Altura) <= 2f;

        internal static bool Acesa(float agora, float apagarEm) =>
            float.IsFinite(agora) && float.IsFinite(apagarEm) && agora < apagarEm;
    }
}
