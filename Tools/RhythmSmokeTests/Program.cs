using System;
using CostaLivre;

int n = 0;
void Check(bool ok) { if (!ok) throw new Exception("Verificação " + n); n++; }
var ritmo = new CostaPulsoMusical(1, 3, 4, 5, 6);
foreach (CostaPulsoMusical.Nivel nivel in Enum.GetValues<CostaPulsoMusical.Nivel>())
foreach (double fps in new[] { 15d, 30, 60, 120 })
foreach (double atraso in new[] { -.2, -.08, 0, .06, .2 })
{
    ritmo.Iniciar(5, .66, nivel, atraso);
    foreach (int batida in new[] { 1, 3, 4, 5, 6 })
    {
        double acertar = 5 + batida * .66 + atraso;
        double frame = Math.Ceiling(acertar * fps) / fps;
        ritmo.Avancar(frame);
        Check(ritmo.Tocar(frame) >= CostaPulsoMusical.Acerto.Bom);
        Check(ritmo.Tocar(frame) < CostaPulsoMusical.Acerto.Bom);
    }
    Check(ritmo.Acertos == 5 && ritmo.Terminou);
}
ritmo.Iniciar(5, .66, CostaPulsoMusical.Nivel.Padrao, 0);
Check(ritmo.Tocar(5.66) == CostaPulsoMusical.Acerto.Perfeito);
ritmo.Avancar(7.25);
Check(ritmo.Combo == 0 && ritmo.MelhorCombo == 1);
Check(ritmo.Tocar(double.NaN) == CostaPulsoMusical.Acerto.Nenhum);
Check(CostaPulsoMusical.Milissegundos(400) == 200);
Console.WriteLine(n + " verificações de ritmo aprovadas.");
