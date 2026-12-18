using System;

namespace CostaLivre
{
    // Relógio de tomadas independente do motor, com limites constantes e sem alocar ao filmar.
    internal sealed class CostaDiretor23
    {
        internal const int Limite = 8;
        private readonly float[] duracoes = new float[Limite];
        internal int Total { get; private set; }
        internal int Trecho { get; private set; }
        private float tempo;
        internal bool Rodando { get; private set; }
        internal float Progresso => Rodando ? Suavizar(tempo / duracoes[Trecho]) : 0f;
        internal bool Adicionar(float segundos)
        {
            if (Rodando || Total == Limite || !float.IsFinite(segundos)) return false;
            duracoes[Total++] = Math.Clamp(segundos, 1f, 12f);
            return true;
        }
        internal bool Remover()
        {
            if (Rodando || Total == 0) return false;
            Total--;
            return true;
        }
        internal bool Iniciar()
        {
            if (Rodando || Total < 2) return false;
            Trecho = 0;
            tempo = 0f;
            Rodando = true;
            return true;
        }
        internal void Pausar() => Rodando = false;
        internal void Limpar()
        {
            Rodando = false;
            Total = Trecho = 0;
            tempo = 0f;
        }
        // True sinaliza que o quadro final deve ser desenhado exatamente na última marca.
        internal bool Avancar(float delta)
        {
            if (!Rodando || !float.IsFinite(delta) || delta <= 0f) return false;
            tempo += Math.Min(delta, .10f);
            while (tempo >= duracoes[Trecho])
            {
                tempo -= duracoes[Trecho++];
                if (Trecho == Total - 1)
                {
                    Rodando = false;
                    return true;
                }
            }
            return false;
        }
        private static float Suavizar(float p) => p * p * (3f - 2f * p);
    }
}
