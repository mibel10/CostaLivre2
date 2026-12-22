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
        foreach(var peixe in Enum.GetValues<CostaPescaDeLinha.Especie>())
        for(int hz=12;hz<=360;hz++)
        {
            var line=new CostaPescaDeLinha();
            line.Fisgar(peixe);
            double frame=1d/hz;
            Check(Feed(ref line,.7,frame,true)==R.EmCurso);
            Check(Feed(ref line,.5,frame,false)==R.EmCurso);
            Check(Feed(ref line,1.4,frame,true)==R.Pescado);
            line.Fisgar(peixe);Check(line.Avancar(5,true)==R.Rompeu);
            line.Fisgar(peixe);Check(line.Avancar(5,false)==R.Escapou);
        }
        foreach(var peixe in Enum.GetValues<CostaPescaDeLinha.Especie>())
        for(int hz=12;hz<=360;hz++)
        {
            // Curtas puxadas mantêm a tensão fora da zona de aviso.
            var line=new CostaPescaDeLinha();
            line.Fisgar(peixe);
            R result=R.EmCurso;
            for(int ciclo=0;ciclo<12&&result==R.EmCurso;ciclo++)
            {
                result=Feed(ref line,.55,1d/hz,true);
                if(result==R.EmCurso)result=Feed(ref line,.48,1d/hz,false);
            }
            Check(result==R.Pescado);
            Check(CostaPescaDeLinha.CapturaDelicada(line.PicoDeTensao));
            line.Fisgar(peixe);
            Check(line.PicoDeTensao==.28);
        }
        Check(!CostaPescaDeLinha.CapturaDelicada(.72));
        Check(!CostaPescaDeLinha.CapturaDelicada(double.NaN));
        Check(!CostaPescaDeLinha.CapturaDelicada(double.PositiveInfinity));
        Check(!CostaPescaDeLinha.CapturaDelicada(0));
        for(int a=0;a<400;a++)
        for(int b=0;b<100;b++)
        {
            float dt=a/100f, restante=b/100f;
            Check(CostaPescaDeLinha.TempoDaJanela(dt,restante)==Math.Min(dt,restante));
        }
        Check(CostaPescaDeLinha.TempoDaJanela(1,-1)==0);
        Check(CostaPescaDeLinha.TempoDaJanela(float.NaN,1)==0);
        Check(CostaPescaDeLinha.TempoDaJanela(1,float.PositiveInfinity)==0);
        int mascara=0;
        for(int i=0;i<30;i++)
        {
            mascara=CostaPescaDeLinha.RegistrarEspecie(mascara,CostaPescaDeLinha.DaTentativa(i));
            Check(CostaPescaDeLinha.TotalCapturado(mascara)==Math.Min(i+1,3));
        }
        Check(CostaPescaDeLinha.TotalCapturado(0xffff)==3);
        Console.WriteLine($"{count} fishing tension checks passed");
    }
}
