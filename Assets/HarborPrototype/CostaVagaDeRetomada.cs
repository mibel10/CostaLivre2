using System;

namespace CostaLivre
{
    // Antes de ResetRun a frota ainda ocupa o lugar da partida anterior.
    // Projete a vaga que cada carro ocupará depois do reset, sem mover o mundo
    // para descobrir se o save é recuperável.
    internal readonly struct CostaVagaDeRetomada
    {
        private readonly float x, y, z, largura, altura, comprimento, seno, cosseno;

        internal CostaVagaDeRetomada(float x, float y, float z, float largura, float altura,
            float comprimento, float angulo)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.largura = largura * .5f;
            this.altura = altura;
            this.comprimento = comprimento * .5f;
            float rad = angulo * (MathF.PI / 180f);
            seno = MathF.Sin(rad);
            cosseno = MathF.Cos(rad);
        }

        internal bool OcupadaPor(in CostaVagaDeRetomada outra)
        {
            // Cada ponto é o centro da base; andares diferentes não se bloqueiam.
            if (y + altura <= outra.y || outra.y + outra.altura <= y) return false;
            float dx = outra.x - x, dz = outra.z - z;
            float paralelo = MathF.Abs(cosseno * outra.cosseno + seno * outra.seno);
            float cruzado = MathF.Abs(cosseno * outra.seno - seno * outra.cosseno);
            // Quatro eixos separadores das duas caixas orientadas, com 5 cm de folga.
            const float margem = .05f;
            bool separado =
                MathF.Abs(dx*cosseno - dz*seno) > largura + outra.largura*paralelo + outra.comprimento*cruzado + margem ||
                MathF.Abs(dx*seno + dz*cosseno) > comprimento + outra.comprimento*paralelo + outra.largura*cruzado + margem ||
                MathF.Abs(dx*outra.cosseno - dz*outra.seno) > outra.largura + largura*paralelo + comprimento*cruzado + margem ||
                MathF.Abs(dx*outra.seno + dz*outra.cosseno) > outra.comprimento + comprimento*paralelo + largura*cruzado + margem;
            return !separado;
        }
    }
}
