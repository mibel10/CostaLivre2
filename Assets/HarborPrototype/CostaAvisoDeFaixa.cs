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

        internal enum Acao { Ignorar, Cancelar, Avisar, Armar }

        internal static Acao Escolher(int canto, int pendente, bool verde)
        {
            if (canto < 0 || canto >= Total) return Acao.Ignorar;
            if (canto == pendente) return Acao.Cancelar;
            return verde ? Acao.Avisar : Acao.Armar;
        }

        internal static bool PodeSoar(float agora, ref float proxima)
        {
            if (!float.IsFinite(agora) || agora < 0f) return false;
            if (float.IsFinite(proxima) && agora < proxima) return false;
            proxima = agora + 1.25f;
            return true;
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
