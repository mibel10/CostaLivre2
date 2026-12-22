using System;
using CostaLivre;
static class Program
{
    static int n;
    static void Eq(bool b) { n++; if (!b) throw new Exception("Check " + n); }
    static void Main()
    {
        for (int consumed = 0; consumed <= 4095; consumed++)
        for (int wallet = -1; wallet <= 99; wallet++)
        {
            var s = new CostaCondicaoVeicular.Estado { combustivelConsumido = consumed / 4095f, desgaste = .26f };
            int full = s.Preco(false);
            bool partial = s.CotarAbastecimentoParcial(wallet, out int cost, out var done);
            Eq(partial == (wallet > 0 && wallet < full));
            if (!partial) { Eq(cost == 0 && done.Nivel() == s.Nivel()); continue; }
            int after = done.Nivel() >> 12;
            int liters = consumed - after;
            Eq(after > 0 && after < consumed && done.desgaste == s.desgaste);
            Eq(cost > 0 && cost <= wallet && cost < full);
            Eq(cost == (95 * liters + 4094) / 4095);
            Eq((95 * (liters + 1) + 4094) / 4095 > wallet);
            Eq(done.Nivel() <= s.Nivel());
        }
        var broken = new CostaCondicaoVeicular.Estado { combustivelConsumido = float.NaN };
        Eq(!broken.CotarAbastecimentoParcial(50, out _, out _));
        for(int i=0;i<=10000;i++)
        {
            var est=new CostaCondicaoVeicular.Estado { combustivelConsumido=i/10000f };
            float fuel=est.Combustivel;
            Eq(est.FaixaDoCombustivel==(fuel<=.01f?2:fuel<=.12f?1:0));
        }
        for(int c=0;c<=1000;c++)
        for(int d=0;d<=1000;d+=7)
        {
            var est=new CostaCondicaoVeicular.Estado {combustivelConsumido=c/1000f,desgaste=d/1000f};
            int esperado=est.Combustivel<=.25f?0:est.desgaste>=.60f?1:-1;
            Eq(est.ServicoSugerido==esperado);
        }
        CostaCondicaoVeicular.Viagem v=default;
        Eq(!v.TemLeitura && v.Metros==0 && v.PicoKmH==0);
        Eq(!v.Registrar(float.NaN,1));
        Eq(!v.Registrar(1,float.PositiveInfinity));
        Eq(!v.Registrar(41,3));
        Eq(!v.Registrar(-1,1));
        Eq(v.Registrar(.5f,3) && !v.TemLeitura);
        Eq(v.Registrar(.5f,-4) && v.TemLeitura && v.Metros==1);
        Eq(v.Registrar(10,2) && Math.Abs(v.PicoKmH-14.4f)<.00001f);
        double distancia=11d;
        for(int i=0;i<3000;i++)
        {
            float metros=(i%40)+.125f;
            Eq(v.Registrar(metros,(i%50)-25));
            distancia+=metros;
            Eq(v.Metros==distancia);
        }
        Eq(v.PicoKmH==90f);
        foreach(float velocidade in new[]{-14f,-.1f,0f,.1f,10f,50f/3.6f,14f,float.NaN,float.PositiveInfinity})
        foreach(bool nitro in new[]{false,true})
        foreach(bool drift in new[]{false,true})
        foreach(bool contato in new[]{false,true})
            Eq(CostaCondicaoVeicular.TrechoEconomico(velocidade,nitro,drift,contato)==
                (float.IsFinite(velocidade)&&velocidade>0f&&velocidade<=50f/3.6f&&!nitro&&!drift&&!contato));
        CostaCondicaoVeicular.Viagem ecologica=default;
        Eq(ecologica.PercentualEco==-1);
        for(int i=0;i<1000;i++)
        {
            bool eco=i%2==0;
            Eq(ecologica.Registrar(10,10,eco:eco));
            Eq(ecologica.MetrosEco==((i+2)/2)*10);
            if(i>=4)Eq(ecologica.PercentualEco==(int)Math.Round(ecologica.MetrosEco*100/((i+1)*10)));
        }
        Eq(ecologica.MarcoEconomico==5000&&ecologica.PercentualEco==50);
        foreach(var (metros,esperado) in new[]{(-1d,500),(0d,500),(499.999d,500),(500d,1000),
            (999.999d,1000),(1000d,2500),(2499.999d,2500),(2500d,5000),(4999.999d,5000),(5000d,0),(double.NaN,500)})
            Eq(CostaCondicaoVeicular.ProximoMarcoEco(metros)==esperado);
        Eq(!ecologica.Registrar(41,10,eco:true)&&ecologica.MetrosEco==5000);
        var ecoReset=new[]{ecologica,ecologica};
        Eq(CostaCondicaoVeicular.ZerarViagem(ecoReset,0)&&ecoReset[0].MetrosEco==0&&ecoReset[1].MetrosEco==5000);
        CostaCondicaoVeicular.Viagem consumo=default;
        Eq(consumo.AutonomiaEstimada(1)==-1);
        var tanqueModelado = new CostaCondicaoVeicular.Estado();
        for (int i=0;i<1000;i++)
        {
            if (i==500) tanqueModelado=tanqueModelado.Servico(false);
            float antes=tanqueModelado.combustivelConsumido;
            Eq(tanqueModelado.Rodar(2f,10f,false,false,false));
            Eq(consumo.Registrar(2f,10f,antes,tanqueModelado.combustivelConsumido));
            if(i<24) Eq(consumo.AutonomiaEstimada(1)==-1);
        }
        Eq(consumo.Metros==2000d && consumo.MetrosComConsumo==2000d);
        Eq(consumo.AutonomiaEstimada(1)>=5300 && consumo.AutonomiaEstimada(1)<=5400);
        Eq(consumo.AutonomiaEstimada(0)==0 && consumo.AutonomiaEstimada(float.NaN)==-1);
        double medido=consumo.Consumo;
        Eq(consumo.Registrar(20,10,.999f,1f) && consumo.Consumo==medido);
        Eq(consumo.Registrar(20,10,1f,1f) && consumo.Consumo==medido);
        Eq(consumo.Registrar(20,10,.3f,.1f) && consumo.Consumo==medido);
        Eq(consumo.Registrar(20,10,float.NaN,.3f) && consumo.Consumo==medido);
        Eq(consumo.Registrar(20,10,0,.8f) && consumo.Consumo==medido);
        int ultima=-1;
        for(int i=0;i<=10000;i++)
        {
            int estimativa=consumo.AutonomiaEstimada(i/10000f);
            Eq(estimativa>=ultima && estimativa%100==0);
            ultima=estimativa;
        }
        var km=new CostaCondicaoVeicular.Estado { combustivelConsumido=.4f,desgaste=.5f };
        int estadoSemKm=km.Nivel();
        for(int i=0;i<100000;i++)
        {
            Eq(km.RegistrarOdometro(.125f,20f));
            Eq(km.odometroMetros==(i+1)*.125d);
            Eq(km.Nivel()==estadoSemKm);
        }
        Eq(!km.RegistrarOdometro(41f,1f)&&!km.RegistrarOdometro(float.NaN,1f));
        Eq(!km.RegistrarOdometro(10f,float.PositiveInfinity)&&km.odometroMetros==12500d);
        Eq(km.Servico(false).odometroMetros==km.odometroMetros&&km.Servico(true).odometroMetros==km.odometroMetros);
        Eq(km.Valido().odometroMetros==km.odometroMetros);
        Eq(CostaCondicaoVeicular.Decodificar(km.Nivel()).odometroMetros==0d);
        Eq(km.CotarAbastecimentoParcial(20,out _,out var parcialKm)&&parcialKm.odometroMetros==km.odometroMetros);
        km.odometroMetros=1_000_000_000d-1;
        Eq(km.RegistrarOdometro(5f,1f)&&km.odometroMetros==1_000_000_000d&&!km.RegistrarOdometro(5f,1f));
        km.odometroMetros=double.NaN;Eq(km.Valido().odometroMetros==0);
        for(int metros=0;metros<100000;metros++)
        {
            int exibido=CostaCondicaoVeicular.MetrosNoMostrador(metros+.99);
            Eq(exibido==(metros<1000?metros:metros/100*100));
        }
        Eq(CostaCondicaoVeicular.MetrosNoMostrador(double.NaN)==0);
        Eq(CostaCondicaoVeicular.MetrosNoMostrador(-10)==0);
        Eq(CostaCondicaoVeicular.MetrosNoMostrador(1e20)==1_000_000_000);
        int[] niveis={1,5,10,25,50,100};
        for(int i=0;i<niveis.Length;i++)
        {
            double limite=niveis[i]*1000d;
            Eq(CostaCondicaoVeicular.MarcoDaRodagem(limite)==niveis[i]);
            Eq(CostaCondicaoVeicular.MarcoDaRodagem(limite-.00001)==(i==0?0:niveis[i-1]));
            Eq(CostaCondicaoVeicular.ProximoMarcoDaRodagem(limite)==(i+1==niveis.Length?0:niveis[i+1]));
        }
        for(int m=0;m<=101000;m++)
        {
            int esperado=0;
            foreach(int nivel in niveis)if(m>=nivel*1000)esperado=nivel;
            Eq(CostaCondicaoVeicular.MarcoDaRodagem(m)==esperado);
        }
        Eq(CostaCondicaoVeicular.MarcoDaRodagem(double.NaN)==0);
        for (int escolhido=0;escolhido<27;escolhido++)
        {
            var viagens = new CostaCondicaoVeicular.Viagem[27];
            for (int k=0;k<27;k++) Eq(viagens[k].Registrar(k+1, 6+k));
            Eq(!CostaCondicaoVeicular.ZerarViagem(viagens,-1));
            Eq(!CostaCondicaoVeicular.ZerarViagem(viagens,27));
            Eq(!CostaCondicaoVeicular.ZerarViagem(null,escolhido));
            Eq(CostaCondicaoVeicular.ZerarViagem(viagens,escolhido));
            Eq(!CostaCondicaoVeicular.ZerarViagem(viagens,escolhido));
            for (int k=0;k<27;k++)
            {
                Eq(viagens[k].Metros==(k==escolhido?0:k+1));
                Eq(viagens[k].PicoKmH==(k==escolhido?0:(6+k)*3.6f));
            }
            Eq(viagens[escolhido].Registrar(1, 2));
            Eq(viagens[escolhido].Metros==1 && viagens[escolhido].AutonomiaEstimada(1)==-1);
        }
        Console.WriteLine($"{n} partial refueling checks passed");
    }
}
