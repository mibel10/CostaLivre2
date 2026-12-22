using System;

namespace CostaLivre
{
    internal struct CostaAncoraDaMarina
    {
        internal bool Baixada { get; private set; }
        private bool neutro;
        private float neutroPor;

        internal static bool PodeBaixar(float x,float z,float velocidade) =>
            x >= 94f && x <= 127f && z >= 44f && z <= 75f &&
            float.IsFinite(velocidade) && Math.Abs(velocidade) <= .62f;

        internal static bool PodeManter(float x,float z,float velocidade) =>
            x >= 93.5f && x <= 127.5f && z >= 43.5f && z <= 75.5f &&
            float.IsFinite(velocidade) && Math.Abs(velocidade) <= .67f;

        internal void Baixar()
        {
            this = default;
            Baixada = true;
        }
        internal void Recolher() => this = default;

        internal bool Segurar(float manete,float leme,float delta)
        {
            if (!Baixada) return false;
            if (!float.IsFinite(manete) || !float.IsFinite(leme) || !float.IsFinite(delta) || delta <= 0f)
                return true;
            float forca = Math.Max(Math.Abs(manete),Math.Abs(leme));
            if (!neutro)
            {
                neutroPor = forca <= .15f ? neutroPor + Math.Min(delta,.1f) : 0f;
                neutro = neutroPor >= .14f;
            }
            else if (forca >= .43f)
                Recolher();
            return Baixada;
        }
    }
}
