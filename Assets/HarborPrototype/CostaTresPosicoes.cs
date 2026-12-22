using System;
namespace CostaLivre
{
    internal struct CostaTresPosicoes
    {
        internal const int Total = 3;
        internal int Tentadas { get; private set; }
        internal int Cestas { get; private set; }
        internal bool Completo => Tentadas >= Total;

        internal (float X, float Z, float Centro, float Largura, float Ritmo) Ponto =>
            Tentadas switch
            {
                0 => (60f,107.7f,.51f,.21f,1.07f),
                1 => (56.7f,110.1f,.41f,.18f,1.20f),
                _ => (63.3f,110.1f,.63f,.15f,1.34f)
            };

        internal bool Acertou(float cursor)
        {
            var p = Ponto;
            return !Completo && MathF.Abs(cursor - p.Centro) <= p.Largura * .5f;
        }

        internal bool Registrar(bool cesta)
        {
            if (Completo) return false;
            Tentadas++;
            if (cesta) Cestas++;
            return true;
        }
    }
}
