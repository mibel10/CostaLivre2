using System;

namespace CostaLivre
{
    internal static class CostaCopaDaMareRegras
    {
        internal const int Alvo = 10;
        internal static int Time(int atleta) => atleta >> 1;
        internal static int Dupla(int atleta) => atleta ^ 1;
        internal static bool ModoNoCronometro(int azul, int laranja, float segundos) =>
            azul < Alvo && laranja < Alvo && (segundos > 0f || azul == laranja);

        internal static int ProximaEtapa(int etapaAtual, int azul, int laranja) =>
            etapaAtual == 0 && azul > laranja ? 1 : 0;

        internal static bool PodeTomarPosse(int atacante, int portador, float distancia2, float protegido) =>
            atacante is >= 0 and < 4 && portador is >= 0 and < 4 &&
            Time(atacante) != Time(portador) && distancia2 is >= 0f and <= 1.44f && protegido <= 0f;

        internal static bool PodeSoltarArremesso(float distancia) => distancia is >= 0 and <= 10f;

        internal static bool Acertou(float distancia, float pressaoDosOponentes2, bool humano, ref int tentativasIa)
        {
            if (!PodeSoltarArremesso(distancia) || !float.IsFinite(pressaoDosOponentes2) || pressaoDosOponentes2 < 0f)
                return false;
            float margem = humano ? (pressaoDosOponentes2 < 1.8f ? 3.15f : 7.1f) :
                (pressaoDosOponentes2 < 1.15f ? 3.25f : 5.7f);
            return distancia <= margem || !humano && ++tentativasIa % 4 == 0;
        }

        internal static float AlturaDaCamera(float aspecto) =>
            Math.Max(20f, 28f / Math.Max(.62f, float.IsFinite(aspecto) ? aspecto : 1f));
    }
}
