using System;

namespace CostaLivre
{
    // Desvio da Linha 02 em passeio livre. O convite não ocupa uma vaga de
    // chamado, não muda a rota no GPS e expira mesmo quando ignorado.
    internal struct CostaUltimoNegativo
    {
        internal enum Sinal { Nada, Convite, Seguir }
        private float ate, repetir;
        internal bool Convidado => ate > 0;
        internal void Esquecer() => ate = 0;

        internal bool NaJanela(float agora, float x, float z) =>
            Convidado || agora >= repetir && x is >= 16f and <= 37f && z is >= 23f and <= 30.5f;

        internal Sinal Avaliar(float agora, float x, float y, float z, float vx, float vz, bool livre)
        {
            if (!livre || !float.IsFinite(agora) || !float.IsFinite(vx) || !float.IsFinite(vz) ||
                !(Math.Abs(y) < .75f && x is >= 14f and <= 74f && z is >= 22f and <= 43f))
            {
                Esquecer();
                return Sinal.Nada;
            }
            if (!Convidado)
            {
                if (!NaJanela(agora,x,z) || vx < 2f || vx <= Math.Abs(vz)) return Sinal.Nada;
                ate = agora + 16f;
                repetir = agora + 45f;
                return Sinal.Convite;
            }
            if (agora >= ate || (z > 34f && x < 61f))
                Esquecer();
            else if (x is >= 62f and <= 73f && z >= 35f && vz > 1.5f && vz > Math.Abs(vx))
            {
                Esquecer();
                repetir = agora + 120f;
                return Sinal.Seguir;
            }
            return Sinal.Nada;
        }

        // Mesma mão da volta da Linha 02, com arco tangente de raio 5 m no
        // cruzamento. O cupê CLM2 é modelado com o capô em +X, não em +Z.
        internal readonly struct Pose
        {
            internal readonly float X, Z, FrenteX, FrenteZ;
            internal Pose(float x, float z, float fx, float fz)
            { X = x; Z = z; FrenteX = fx; FrenteZ = fz; }

            internal bool NaCola(float x, float y, float z, float vx, float vz)
            {
                float dx = X-x, dz = Z-z;
                float atras = dx*FrenteX + dz*FrenteZ;
                return Math.Abs(y) < .8f && atras is >= 4f and <= 13f &&
                    Math.Abs(dx*FrenteZ - dz*FrenteX) <= 4f && vx*FrenteX + vz*FrenteZ >= 2f;
            }
        }

        internal const float Metros = 23.25f + Arco + 45f;
        private const float Arco = (float)Math.PI * 2.5f;
        internal static Pose Posicao(float metros)
        {
            float curva = Math.Clamp(metros,0f,Metros) - 23.25f;
            if (curva <= 0) return new(69.25f,73.25f + curva,0,1);
            if (curva >= Arco) return new(64.25f - (curva-Arco),78.25f,-1,0);
            float angulo = curva / 5f;
            float c = (float)Math.Cos(angulo), s = (float)Math.Sin(angulo);
            return new(64.25f + 5f*c,73.25f + 5f*s,-s,c);
        }
    }
}
