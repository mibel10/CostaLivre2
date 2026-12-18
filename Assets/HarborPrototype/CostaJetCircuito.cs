using System;

namespace CostaLivre
{
    // Rules independent of Unity: the deadline advances only in gameplay updates.
    internal sealed class CostaJetCircuito
    {
        internal enum Resultado { Nenhum, Portao, Concluido, Esgotado }
        internal const int Total = 4;
        internal bool Ativo { get; private set; }
        internal int Portao { get; private set; }
        internal float Tempo { get; private set; }

        internal void Iniciar()
        {
            Ativo = true;
            Portao = 0;
            Tempo = 90f;
        }

        internal void Cancelar()
        {
            Ativo = false;
            Portao = 0;
            Tempo = 0;
        }

        internal Resultado Avancar(float dt, float x, float z)
        {
            if (!Ativo || !float.IsFinite(dt) || dt < 0 || !float.IsFinite(x) || !float.IsFinite(z))
                return Resultado.Nenhum;
            Tempo = Math.Max(0, Tempo - dt);
            if (Tempo <= 0)
            {
                Ativo = false;
                return Resultado.Esgotado;
            }
            var alvo = Ponto(Portao);
            float dx = x - alvo.x, dz = z - alvo.z;
            if (dx*dx + dz*dz > 3.5f*3.5f) return Resultado.Nenhum;
            Portao++;
            if (Portao == Total)
            {
                Ativo = false;
                return Resultado.Concluido;
            }
            return Resultado.Portao;
        }

        internal static (float x, float z) Ponto(int i) => i switch
        {
            0 => (102,68), 1 => (125,64), 2 => (116,48), 3 => (96,51),
            _ => throw new ArgumentOutOfRangeException(nameof(i))
        };
    }
}
