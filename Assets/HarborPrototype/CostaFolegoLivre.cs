using System;

namespace CostaLivre
{
    internal static class CostaFolegoLivre
    {
        internal const float FaixaDaSuperficie = -.80f;
        internal const float RecomporPorSegundo = 9f;

        internal static bool NaSuperficie(float y) => float.IsFinite(y) && y >= FaixaDaSuperficie;

        internal static float Atualizar(float reserva,float maximo,float antes,float depois,float delta)
        {
            if (!float.IsFinite(reserva) || !float.IsFinite(maximo) || maximo <= 0f ||
                !float.IsFinite(antes) || !float.IsFinite(depois) || !float.IsFinite(delta) || delta <= 0f) return reserva;
            bool superficieAntes = NaSuperficie(antes), superficieDepois = NaSuperficie(depois);
            if (superficieAntes && superficieDepois) return Math.Min(maximo,reserva+RecomporPorSegundo*delta);
            if (!superficieAntes && !superficieDepois) return Math.Max(0f,reserva-delta);
            // Divide o quadro na fronteira real; em subida sem fôlego suficiente
            // para alcançar a lâmina d'água, mantém a saída de segurança do cais.
            float fracaoAntes = Math.Clamp((FaixaDaSuperficie-antes)/(depois-antes),0f,1f);
            if (superficieAntes)
                return Math.Max(0f,Math.Min(maximo,reserva+RecomporPorSegundo*delta*fracaoAntes)-delta*(1f-fracaoAntes));
            float restante = reserva - delta*fracaoAntes;
            return restante <= 0f ? 0f : Math.Min(maximo,restante+RecomporPorSegundo*delta*(1f-fracaoAntes));
        }
    }
}
