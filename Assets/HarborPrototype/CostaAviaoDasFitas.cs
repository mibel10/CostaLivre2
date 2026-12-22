using System;

namespace CostaLivre
{
    internal struct CostaAviaoDasFitas
    {
        internal const float DaPartidaAteAlvo = 8f;
        private float lado, frente, distancia, tempo, duracao;
        internal bool Ativo { get; private set; }
        internal bool Pousou => Ativo && tempo >= duracao;
        internal float Fracao => Ativo ? tempo / duracao : 0f;
        internal (float X, float Y, float Z) Posição
        {
            get
            {
                float f = Fracao;
                return (lado * distancia * f, .10f + (1f-f)*1.12f + .52f*4f*f*(1f-f),
                    frente * distancia * f);
            }
        }

        internal bool Lançar(float x, float z, bool curto)
        {
            if (!float.IsFinite(x) || !float.IsFinite(z) || z < .93f || Math.Abs(x) > .26f)
                return false;
            float plano = MathF.Sqrt(x*x + z*z);
            lado = x/plano;
            frente = z/plano;
            distancia = curto ? 7.55f : 8.76f;
            duracao = curto ? 1.64f : 2.18f;
            tempo = 0f;
            Ativo = true;
            return true;
        }

        internal void Avancar(float dt)
        {
            if (!Ativo || !float.IsFinite(dt) || dt <= 0f) return;
            tempo = Math.Min(duracao, tempo + Math.Min(dt,.08f));
        }

        internal float ErroDoCentro(float origemX, float origemZ)
        {
            var p = Posição;
            float x = origemX+p.X, z = origemZ+p.Z-DaPartidaAteAlvo;
            return MathF.Sqrt(x*x+z*z);
        }

        internal void Recolher() => Ativo = false;
    }
}
