using System;
namespace CostaLivre
{
    internal struct CostaTresPosicoes
    {
        internal const int Total = 3;
        internal int Tentadas { get; private set; }
        internal int Cestas { get; private set; }
        internal bool Completo => Tentadas >= Total;
        private bool mare;
        internal bool Mare => mare;
        internal int PosicaoAtual => Math.Min(Total,Tentadas+1);
        internal enum Lado { Centro, Esquerda, Direita }
        internal Lado LadoAtual => PosicaoAtual switch { 1=>Lado.Centro,2=>Lado.Esquerda,_=>Lado.Direita };

        internal void Iniciar(bool quadraDaMare)
        {
            this=default;
            mare=quadraDaMare;
        }

        internal static bool QuadraAceita(string id) => id is "minigame_basket" or "minigame_basket_mare";

        internal (float X, float Z, float Centro, float Largura, float Ritmo) Ponto =>
            mare ? Tentadas switch
            {
                0 => (-90.1f,-22.5f,.51f,.21f,1.07f),
                1 => (-87.4f,-19.2f,.41f,.18f,1.20f),
                _ => (-87.4f,-25.8f,.63f,.15f,1.34f)
            } : Tentadas switch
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
