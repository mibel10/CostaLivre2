using System;

namespace CostaLivre
{
    internal struct CostaPetecaDosOficios
    {
        internal const float X = -8.7f, Z = 87.65f, Y = .046f;
        internal const float Voo = 1.46f;
        internal const int Total = 10;
        internal bool Ativa { get; private set; }
        internal int Toques { get; private set; }
        private float iniciou;
        private (float x,float z) de, para;
        private int giro;

        internal (float x,float y,float z) Posicao(float tempo)
        {
            if (!Ativa) return (X,Y + .32f,Z);
            var t = Progresso(tempo);
            return (de.x + (para.x-de.x)*t,
                Y + 1.10f - .99f*t + 5.10f*t*(1f-t), de.z + (para.z-de.z)*t);
        }

        internal void Iniciar(float agora, int variante)
        {
            Ativa = true;
            Toques = 0;
            giro = variante & 3;
            iniciou = agora;
            (de, para) = ((X,Z), Alvo(0,giro));
        }

        internal bool ChegouAoChao(float agora) => Ativa && Progresso(agora) >= 1f;

        internal bool EmAlcance(float agora,float x,float y,float z)
        {
            if (Math.Abs(y-Y) > .42f) return false;
            var p = Posicao(agora);
            return (x-p.x)*(x-p.x)+(z-p.z)*(z-p.z) <= .98f*.98f;
        }

        internal bool HoraDoToque(float agora)
        {
            if (!Ativa) return false;
            float t = Progresso(agora);
            return t >= .59f && t <= .91f;
        }

        internal bool Tocar(float agora,float x,float y,float z)
        {
            if (!HoraDoToque(agora) || !EmAlcance(agora,x,y,z)) return false;
            var p = Posicao(agora);
            ++Toques;
            iniciou = agora;
            de = (p.x,p.z);
            if (Toques >= Total) Ativa = false;
            else para = Alvo(Toques,giro);
            return true;
        }

        internal void Parar() => this = default;
        internal static bool NaPraca(float x,float y,float z) =>
            Math.Abs(x-X) <= 5.4f && Math.Abs(z-Z) <= 3.5f && Math.Abs(y-Y) <= .9f;
        private float Progresso(float agora)
        {
            float elapsed = agora - iniciou;
            return !float.IsFinite(elapsed) ? 1f : Math.Clamp(elapsed/Voo,0f,1f);
        }
        private static (float x,float z) Alvo(int toque,int giro)
        {
            var p = ((toque + giro) & 3) switch
            {
                0 => (-1.36f, .58f), 1 => (.85f, .88f), 2 => (1.35f, -.62f), _ => (-.75f,-.84f)
            };
            return (X+p.Item1,Z+p.Item2);
        }
    }
}
