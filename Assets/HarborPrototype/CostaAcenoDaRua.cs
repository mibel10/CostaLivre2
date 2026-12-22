using System;

namespace CostaLivre
{
    internal static class CostaAcenoDaRua
    {
        internal const float Duracao = .82f, Atraso = .23f, Espera = 2.35f;
        internal static bool Convidativo(CostaCitizenActivity a,float v) =>
            float.IsFinite(v) && Math.Abs(v) <= .68f &&
            a is CostaCitizenActivity.Leisure or CostaCitizenActivity.Sheltered;

        internal static float DistanciaElegivel(float dx,float dy,float dz,float fx,float fz)
        {
            float d = dx*dx+dz*dz;
            float s = fx*fx+fz*fz;
            if (!float.IsFinite(d) || !float.IsFinite(s) || !float.IsFinite(dy) ||
                s <= .1f || d < .65f*.65f || d > 2.75f*2.75f || Math.Abs(dy) > .58f) return float.PositiveInfinity;
            float dot = dx*fx+dz*fz;
            return dot > 0f && dot*dot >= .65f*.65f*d*s ? d : float.PositiveInfinity;
        }

        internal static float Peso(float t)
        {
            if (!float.IsFinite(t) || t <= 0f || t >= 1f) return 0f;
            float u = Math.Clamp(Math.Min(t / .23f,(1f-t)/.24f),0f,1f);
            return u*u*(3f-2f*u);
        }
    }
}
