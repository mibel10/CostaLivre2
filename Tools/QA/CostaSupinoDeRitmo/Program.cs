using System;
using CostaLivre;
using S = CostaLivre.CostaSupinoDeRitmo.Sinal;
static class Program
{
    static int count;
    static void Eq(bool ok) { count++; if (!ok) throw new Exception("Check " + count); }
    static void Window(ref CostaSupinoDeRitmo gym, double dt)
    {
        int guard = 0;
        while (Math.Abs(gym.Cursor - gym.Centro) > gym.Largura / 2 && guard++ < 1000)
            gym.Atualizar(dt, false, false);
        Eq(guard < 1000);
        Eq(gym.Atualizar(0, true, true) == S.Sustentar);
    }
    static void Main()
    {
        for (int hz = 15; hz <= 300; hz++)
        {
            double dt = 1d / hz;
            var gym = new CostaSupinoDeRitmo();
            Eq(gym.Atualizar(0, true, true) == S.ForaDoVerde);
            Window(ref gym, dt);
            Eq(gym.Atualizar(.10, false, false) == S.SoltouCedo);
            Window(ref gym, dt);
            Eq(gym.Atualizar(1.2, false, true) == S.SegurouDemais);
            Window(ref gym, dt);
            Eq(gym.Atualizar(1.2, false, false) == S.SegurouDemais);
            for (int i = 0; i < 15; i++)
            {
                Window(ref gym, dt);
                int warning = 0;
                while (warning++ < 1000 && gym.Atualizar(dt, false, true) != S.SoltarAgora) {}
                Eq(warning < 1000 && gym.Baixando);
                Eq(gym.Atualizar(dt, false, false) == S.Repeticao);
                Eq(!gym.Baixando && gym.Cursor == 0);
            }
            Window(ref gym,dt);
            int espera=0;
            while(espera++<1000 && gym.Atualizar(dt,false,true)!=S.SoltarAgora){}
            Eq(gym.Baixando && espera<1000);
            gym.InterromperRepeticao();
            Eq(!gym.Baixando && gym.Cursor==0);
            Eq(gym.Atualizar(0,false,false)==S.Nenhum);
            Window(ref gym,dt);
            Eq(gym.Atualizar(1.2,false,true)==S.SegurouDemais);
            Eq(gym.Atualizar(double.NaN, true, true) == S.Nenhum);
        }
        for(int hz=15;hz<=300;hz++)
        {
            var gym=new CostaSupinoDeRitmo();gym.IniciarTreinoProgressivo();
            double dt=1d/hz;
            for(int rep=1;rep<=5;rep++)
            {
                Eq(gym.ProximaRepeticao==rep&&gym.Largura==(rep<=2?.42:rep<=4?.36:.30));
                Window(ref gym,dt);
                int guard=0;
                while(guard++<1000&&gym.Atualizar(dt,false,true)!=S.SoltarAgora){}
                Eq(guard<1000&&gym.Baixando);
                Eq(gym.Atualizar(dt,false,false)==S.Repeticao);
            }
        }
        Console.WriteLine($"{count} gym checks passed");
    }
}
