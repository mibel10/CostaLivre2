using System;

namespace CostaLivre
{
    internal struct CostaApoioDaBandeja
    {
        internal const int Total = 2;
        private const float Alcance = 22f, Espera = 55f;
        private int placa; // zero representa a bandeja nas mãos
        private float desde;
        internal bool Ativo => placa != 0;
        internal int Indice => placa - 1;
        internal int SegundosRestantes(float agora) => Ativo && float.IsFinite(agora)
            ? (int)Math.Ceiling(Math.Clamp(Espera - (agora - desde), 0f, Espera)) : 0;
        internal static (float x,float y,float z) Parapeito(int i) =>
            i == 0 ? (-71.8f,1.9675f,-33.19f) : (-121.8f,3.4675f,-42.19f);

        internal static (float x,float y,float z) Pe(int i)
        {
            var p = Parapeito(i);
            return (p.x,p.y-.7675f,p.z-.94f);
        }

        internal static int Perto(float x,float y,float z)
        {
            for (int i=0;i<Total;++i)
            {
                var p = Pe(i);
                float dx=x-p.x,dz=z-p.z;
                if (Math.Abs(y-p.y) <= .42f && dx*dx+dz*dz <= .82f*.82f) return i;
            }
            return -1;
        }

        internal void Apoiar(int i,float tempo)
        {
            if ((uint)i >= Total || !float.IsFinite(tempo)) return;
            placa = i+1;
            desde = tempo;
        }

        internal bool Abandonou(float x,float y,float z,float agora)
        {
            if (!Ativo) return false;
            var p = Pe(Indice);
            float dx=x-p.x,dy=y-p.y,dz=z-p.z,dt=agora-desde;
            return !(dt>=0f && dt<Espera && dx*dx+dy*dy+dz*dz<=Alcance*Alcance);
        }

        internal void Recolher() => this = default;
    }
}
