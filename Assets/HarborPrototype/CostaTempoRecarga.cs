using UnityEngine;

namespace CostaLivre
{
    internal static class CostaTempoRecarga
    {
        internal static bool Iniciar(ref float prazo, float agora, float duracao)
        {
            if (prazo != 0f || duracao <= 0f)
                return false;
            prazo = agora + duracao;
            return true;
        }

        internal static bool Completar(ref float prazo, float agora)
        {
            if (prazo <= 0f || agora < prazo)
                return false;
            prazo = 0f;
            return true;
        }

        internal static float Progresso(float prazo, float agora, float duracao) =>
            prazo > agora && duracao > 0f ? Mathf.Clamp01(1f - (prazo - agora) / duracao) : -1f;
    }

    internal struct CostaConfirmacaoRecarga
    {
        private int ultima;

        internal void Sincronizar(int numero) => ultima = numero;

        internal bool Receber(int numero)
        {
            if (numero <= ultima)
                return false;
            ultima = numero;
            return true;
        }
    }
}
