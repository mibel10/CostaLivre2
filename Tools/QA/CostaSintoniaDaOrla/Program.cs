using System;
using CostaLivre;
static class Program
{
    static void Main()
    {
        int n=0;
        for(int total=1;total<29;total++)
        for(int atual=-2;atual<=total+2;atual++)
        for(int direcao=-100;direcao<=100;direcao++)
        {
            int esperado=atual>=0&&atual<total?atual:0;
            esperado+=direcao;
            while(esperado<0) esperado+=total;
            while(esperado>=total) esperado-=total;
            if(CostaSintoniaDaOrla.Proxima(atual,direcao,total)!=esperado)
                throw new Exception("Invalid station");
            n++;
        }
        if(CostaSintoniaDaOrla.Proxima(4,int.MinValue,5)!=1 ||
           CostaSintoniaDaOrla.Proxima(4,int.MaxValue,5)!=1 ||
           CostaSintoniaDaOrla.Proxima(5,1,0)!=0)
            throw new Exception("Invalid edge");
        for(int total=0;total<20;total++)
        for(int atual=-4;atual<24;atual++)
        for(int ultima=-4;ultima<24;ultima++)
        {
            int esperado=total<=1?0:ultima>0&&ultima<total?ultima:1;
            if(CostaSintoniaDaOrla.UltimaLigada(ultima,total)!=esperado ||
               CostaSintoniaDaOrla.AlternarEnergia(atual,ultima,total)!=(atual>0&&atual<total?0:esperado))
                throw new Exception("Invalid power toggle");
            int proxima=CostaSintoniaDaOrla.AlternarEnergia(atual,ultima,total);
            int memoria=CostaSintoniaDaOrla.MemoriaDaTroca(atual,proxima,ultima,total);
            if(atual>0&&atual<total && (memoria!=atual || CostaSintoniaDaOrla.AlternarEnergia(0,memoria,total)!=atual))
                throw new Exception("Station lost on first toggle after migration");
            if(proxima>0&&memoria!=proxima)throw new Exception("Wrong remembered station");
            n+=3;
        }
        ValidarReproducao();
        void ValidarReproducao()
        {
            for(int total=0;total<20;total++)
            for(int valor=-100;valor<100;valor++)
            {
                int esperado=total<=1?0:valor>=0&&valor<total?valor:1;
                if(CostaSintoniaDaOrla.EstacaoSalva(valor,total)!=esperado) throw new Exception("Invalid saved station");
                n++;
            }
            // Modela alternância de carro, pausa, mudo e estação usando só a
            // decisão real de produção, sem invocar áudio nativo.
            for(int seq=0;seq<65536;seq++)
            {
                bool playing=false,paused=false;
                int station=1,clip=0;
                for(int i=0;i<8;i++)
                {
                    int cmd=(seq>>(i*2))&3;
                    bool audible=cmd!=0;
                    if(cmd==2 || cmd==3) {
                        station=CostaSintoniaDaOrla.Proxima(station,cmd==2?1:-1,5);
                        playing=paused=false;
                    }
                    var action=CostaSintoniaDaOrla.Reproducao(station,audible,playing,paused,clip==station);
                    switch(action)
                    {
                        case CostaSintoniaDaOrla.AcaoAudio.Parar: playing=paused=false; break;
                        case CostaSintoniaDaOrla.AcaoAudio.Pausar: playing=false; paused=true; break;
                        case CostaSintoniaDaOrla.AcaoAudio.Retomar:
                            if(!paused||clip!=station) throw new Exception("Wrong resume");
                            playing=true; paused=false; break;
                        case CostaSintoniaDaOrla.AcaoAudio.Iniciar: clip=station; playing=true; paused=false; break;
                    }
                    if(playing!=(audible&&station>0)||playing&&clip!=station||playing&&paused)
                        throw new Exception("Unexpected playback");
                    n++;
                }
            }
        }
        Console.WriteLine($"{n+3} station selection checks passed");
    }
}
