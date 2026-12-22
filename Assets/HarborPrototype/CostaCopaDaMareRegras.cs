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

        // Três curvas fechadas na esfera, sem arte externa ou arquivo extra.
        internal static float CosturaDaBola(float u,float v)
        {
            if(!float.IsFinite(u)||!float.IsFinite(v))return 0f;
            u-=MathF.Floor(u);v=Math.Clamp(v,0f,1f);
            float lon=u*(2f*MathF.PI),lat=v*MathF.PI;
            float raio=MathF.Sin(lat),x=raio*MathF.Cos(lon),z=raio*MathF.Sin(lon),y=MathF.Cos(lat);
            float d=Math.Min(Math.Abs(y),Math.Min(Math.Abs((x+z)*.70710678f),Math.Abs((x-z)*.70710678f)));
            float t=Math.Clamp((d-.019f)/.050f,0f,1f);
            return 1f-t*t*(3f-2f*t);
        }

        internal static bool PausaPorControle(bool dupla,bool suspensoP1,bool suspensoP2)=>
            dupla&&(suspensoP1||suspensoP2);

        internal static float AlturaDaCamera(float aspecto) =>
            Math.Max(20f, 28f / Math.Max(.62f, float.IsFinite(aspecto) ? aspecto : 1f));
    }
}
