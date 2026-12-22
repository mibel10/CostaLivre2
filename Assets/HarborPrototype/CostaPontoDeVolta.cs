using System;

namespace CostaLivre
{
    internal static class CostaPontoDeVolta
    {
        internal static bool MesmoPiso(float dx,float dy,float dz) =>
            float.IsFinite(dx) && float.IsFinite(dy) && float.IsFinite(dz) &&
            Math.Abs(dy) <= .42f && dx*dx+dz*dz <= .55f*.55f;

        internal static bool JaChegou(float dx,float dy,float dz) =>
            float.IsFinite(dx) && float.IsFinite(dy) && float.IsFinite(dz) &&
            Math.Abs(dy) <= .65f && dx*dx+dz*dz <= 3f*3f;

        internal static bool PodeTrazerGps(bool temPonto,bool temMarcador,bool temObjetivo) =>
            temPonto && !temMarcador && !temObjetivo;
    }
}
