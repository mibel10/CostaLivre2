using System;

namespace CostaLivre
{
    internal static class CostaBancoDasVelas
    {
        // BancoDaPraca tem caixa de 1 m de profundidade; a pose parte da face sem encosto.
        internal const float Frente = .98f;
        internal static bool Perto(float x, float y, float z) =>
            Math.Abs(x) <= .66f && Math.Abs(y) <= .24f && Math.Abs(z + Frente) <= .18f;
        // Frente livre do banco do abrigo: banco tem meio-fundo .295 m
        // e o CharacterController ocupa .36 m; margem mínima de .05 m.
        internal static bool PertoDoAbrigo(float x, float y, float z, int lado)
        {
            float frente = -x * lado;
            return (lado == 1 || lado == -1) && frente >= .705f && frente <= 1.03f &&
                Math.Abs(y) <= .27f && Math.Abs(z) <= .72f;
        }

        internal static float LugarDoAbrigo(float z) => Math.Clamp(z, -.64f, .64f);
        internal static float Lugar(float x) => Math.Clamp(x, -.58f, .58f);
        internal static bool Levantar(float x, float z, bool botao) =>
            botao || !float.IsFinite(x) || !float.IsFinite(z) || x*x + z*z > .12f*.12f;
    }
}
