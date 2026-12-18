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
        private int faseAnterior, marcadas, fasesSemDano;
        private bool contraAtacou;
        internal int Vitais { get; private set; }
        internal int Respostas { get; private set; }
        internal int Fase { get; private set; }
        internal bool Encerrado { get; private set; }
        internal bool Janela { get; private set; }
        internal bool Aviso { get; private set; }
        internal float EntradaDaFase { get; private set; }
        internal int Impactos => marcadas;
        internal bool Perfeito => fasesSemDano == 7;
        internal bool Venceu => Encerrado && Respostas == 3 && Vitais > 0;
        internal int FaixaAlvo => Fase switch { 0 => 1, 1 => -1, _ => 0 };
        internal void Reiniciar()
        {
            faseAnterior = marcadas = Fase = Respostas = 0;
            contraAtacou = Encerrado = Janela = Aviso = false;
            ultimoTempo = 0d;
            Antecipacao = EntradaDaFase = 0f;
            Vitais = 3;
            fasesSemDano = 7;
        }

        internal static bool NaFaixaSegura(int fase, float x) => float.IsFinite(x) &&
            Math.Abs(x) <= 1.1f && (fase switch
            {
                0 => x > .5f, 1 => x < -.5f, 2 => Math.Abs(x) < .43f, _ => false
            });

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
            while (marcadas < 4 && Vitais > 0)
            {
                int faseDoGolpe = Math.Min(marcadas, 2);
                double instante = faseDoGolpe * Intervalo + (marcadas == 2 ? PrimeiroDoPar : Golpe);
                if (tempo < instante) break;
                if (faseDoGolpe != fase || tempo - instante > .22d || !naArea || !NaFaixaSegura(fase, x))
                {
                    Vitais--;
                    fasesSemDano &= ~(1 << faseDoGolpe);
                }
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

    // Ensaio local no mesmo compasso do palco; não grava placares nem prêmios online.
    internal sealed class CostaEnsaioEspecial
    {
        internal double Tempo { get; private set; }
        internal int Pontos { get; private set; }
        private int ultimaNota;
        internal int Pulso { get; private set; }
        internal bool Finalizou { get; private set; }

        internal void Reiniciar() { Tempo = 0d; Pulso = Pontos = 0; ultimaNota = -1; Finalizou = false; }

        internal void Avancar(double segundos, double intervalo, int total)
        {
            if (Finalizou || !double.IsFinite(segundos) || segundos <= 0d ||
                !double.IsFinite(intervalo) || intervalo <= 0d || total <= 0) return;
            double fim = total * intervalo;
            Tempo = Math.Min(fim, Tempo + segundos);
            Finalizou = Tempo >= fim;
            Pulso = Finalizou ? total : Math.Min(total - 1, (int)(Tempo / intervalo));
        }

        internal bool Tocar(int nota, int esperada)
        {
            if (Finalizou || nota is < 0 or > 2 || nota != esperada || ultimaNota == Pulso) return false;
            ultimaNota = Pulso;
            Pontos++;
            return true;
        }
    }
}
