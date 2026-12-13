using System;

namespace CostaLivre
{
    internal sealed class CostaDueloDio
    {
        internal const double Intervalo = 5.2;
        internal const double Duracao = 3 * Intervalo;
        private const double Golpe = 2.25;
        private const double PrimeiroDoPar = 1.35;
        private double ultimoTempo;
        internal bool SegundoGolpe => Fase == 2 && marcadas == 3 && !Encerrado;
        internal float Antecipacao { get; private set; }
        private int faseAnterior, marcadas;
        private bool contraAtacou;
        internal int Vitais { get; private set; }
        internal int Respostas { get; private set; }
        internal int Fase { get; private set; }
        internal bool Encerrado { get; private set; }
        internal bool Janela { get; private set; }
        internal bool Aviso { get; private set; }
        internal float EntradaDaFase { get; private set; }
        internal int Impactos => marcadas;
        internal bool Venceu => Respostas == 3 && Vitais > 0;
        internal void Reiniciar()
        {
            faseAnterior = marcadas = Fase = Respostas = 0;
            contraAtacou = Encerrado = Janela = Aviso = false;
            ultimoTempo = 0d;
            Antecipacao = EntradaDaFase = 0f;
            Vitais = 3;
        }

        internal static bool NaFaixaSegura(int fase, float x) => fase switch
        {
            0 => x > .5f,
            1 => x < -.5f,
            _ => Math.Abs(x) < .43f
        };

        internal void Observar(double tempo, float x, bool naArea)
        {
            if (!double.IsFinite(tempo) || tempo < ultimoTempo || Encerrado) return;
            ultimoTempo = tempo;
            naArea &= float.IsFinite(x);
            int fase = Math.Min(2, (int)(Math.Min(tempo, Duracao) / Intervalo));
            double local = tempo - fase * Intervalo;
            if (fase != faseAnterior)
            {
                contraAtacou = false;
                faseAnterior = fase;
            }
            Fase = fase;
            EntradaDaFase = (float)Math.Clamp(local / .82, 0d, 1d);
            // Um salto do relógio nunca transforma ataques já vencidos em contra-ataques válidos.
            // A terceira faixa exige segurar o centro nos dois pulsos anunciados.
            // A janela de resposta abre só após o segundo. Cada pulso conta uma vez.
            while (marcadas < 4)
            {
                int faseDoGolpe = Math.Min(marcadas, 2);
                double instante = faseDoGolpe * Intervalo + (marcadas == 2 ? PrimeiroDoPar : Golpe);
                if (tempo < instante) break;
                if (faseDoGolpe != fase || !naArea || !NaFaixaSegura(fase, x))
                    Vitais = Math.Max(0, Vitais - 1);
                marcadas++;
            }
            Encerrado = tempo >= Duracao || Vitais == 0;
            Aviso = !Encerrado && local < Golpe;
            double inicio = SegundoGolpe ? PrimeiroDoPar : 0d;
            double alvo = fase == 2 && !SegundoGolpe ? PrimeiroDoPar : Golpe;
            Antecipacao = Aviso ? (float)Math.Clamp((local - inicio) / (alvo - inicio), 0d, 1d) : 0f;
            Janela = !Encerrado && naArea && NaFaixaSegura(fase, x) &&
                local >= Golpe + .20 && local <= Intervalo - .40 && !contraAtacou;
        }

        internal bool Revidar()
        {
            if (!Janela) return false;
            contraAtacou = true;
            Janela = false;
            Respostas++;
            return true;
        }
    }
}
