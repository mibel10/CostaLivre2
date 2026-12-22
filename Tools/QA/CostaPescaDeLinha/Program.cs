using System;
using CostaLivre;
using R = CostaLivre.CostaPescaDeLinha.Resultado;

internal static class Program
{
    static int count;
    static void Check(bool ok) { count++; if (!ok) throw new Exception("Check " + count); }

    static R Feed(ref CostaPescaDeLinha line, double duration, double step, bool hold)
    {
        while (duration > 1e-10)
        {
            double dt = Math.Min(step, duration);
            var result = line.Avancar(dt, hold);
            if (result != R.EmCurso) return result;
            duration -= dt;
        }
        return R.EmCurso;
    }

    public static void Main()
    {
        for (int hz = 12; hz <= 360; hz++)
        {
            double frame = 1d / hz;
            var line = new CostaPescaDeLinha();
            line.Fisgar(); Check(Feed(ref line, .9, frame, true) == R.EmCurso);
            Check(line.Tensao >= CostaPescaDeLinha.AvisoTensao);
            Check(Feed(ref line, .6, frame, false) == R.EmCurso);
            Check(line.Tensao < CostaPescaDeLinha.AvisoTensao);
            Check(Feed(ref line, 1.25, frame, true) == R.Pescado);
            line.Fisgar(); Check(Feed(ref line, 4, frame, true) == R.Rompeu);
            line.Fisgar(); Check(Feed(ref line, 4, frame, false) == R.Escapou);
            line.Fisgar(); Check(line.Avancar(0, true) == R.EmCurso);
            Check(line.Avancar(double.NaN, false) == R.EmCurso);
            Check(line.Avancar(double.PositiveInfinity, true) == R.EmCurso);
            Check(line.Recolhido == .19 && line.Tensao == .28);
            line.Fisgar(); Check(line.Avancar(5, true) == R.Rompeu);
            line.Fisgar(); Check(line.Avancar(5, false) == R.Escapou);
        }
        Console.WriteLine($"{count} fishing tension checks passed");
    }
}
