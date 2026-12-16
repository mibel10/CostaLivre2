using System;
using CostaLivre;
using Sinal = CostaLivre.CostaUltimoNegativo.Sinal;
using R = CostaLivre.CostaChamados.Resposta;

internal static class Negativo
{
    internal static void Testar(Action<bool> ok)
    {
        var convite = new CostaUltimoNegativo();
        Sinal Passar(float t, float x, float z, float vx, float vz, bool livre = true) =>
            convite.Avaliar(t,x,0,z,vx,vz,livre);
        ok(Passar(1,69,36,0,10) == Sinal.Nada); // virou sem ouvir
        ok(Passar(2,19,27,8,0,false) == Sinal.Nada);
        ok(Passar(3,19,27,-8,0) == Sinal.Nada);
        ok(Passar(4,19,27,8,0) == Sinal.Convite);
        ok(Passar(9,77,27,8,0) == Sinal.Nada && !convite.Convidado);
        ok(Passar(11,69,36,0,10) == Sinal.Nada);
        ok(Passar(50,20,27,8,0) == Sinal.Convite);
        ok(Passar(67,69,36,0,10) == Sinal.Nada && !convite.Convidado);
        ok(Passar(99,20,27,8,0) == Sinal.Convite);
        ok(Passar(103,69,36,0,10,false) == Sinal.Nada && !convite.Convidado);
        ok(Passar(145,20,27,8,0) == Sinal.Convite);
        ok(Passar(151,69,36,0,10) == Sinal.Seguir && !convite.Convidado);
        ok(Passar(165,20,27,8,0) == Sinal.Nada);
        var job = new CostaChamados();
        job.Iniciar(CostaChamados.Tipo.TrilhaDaMare,0);
        ok(!job.IniciarNegativo() && job.Ativo && job.Trabalho == CostaChamados.Tipo.TrilhaDaMare);
        job.Cancelar();
        ok(job.IniciarNegativo());
        job.SeguirNegativo(.2f,true,true,true);
        float antes = job.RotaMovel, restante = job.Segundos;
        for(int i=0; i<300; i++) job.SeguirNegativo(0f,true,false,false);
        ok(job.RotaMovel == antes && job.Segundos == restante);
        ok(job.SeguirNegativo(.1f,true,true,true,outraProva:true) == R.Falhou && !job.Ativo && !job.Pagar);
        foreach (int fps in new[]{ 15,30,60,120 })
        {
            job.IniciarNegativo();
            int mudancas = 0;
            for (int i=0;i<fps*20 && job.Ativo && !job.Pagar;i++)
            {
                float metros = job.RotaMovel*CostaUltimoNegativo.Metros;
                var alvo = CostaUltimoNegativo.Posicao(metros);
                var carro = CostaUltimoNegativo.Posicao(metros-6f);
                bool segue = alvo.NaCola(carro.X,0,carro.Z,carro.FrenteX*6.4f,carro.FrenteZ*6.4f);
                var r = job.SeguirNegativo(1f/fps,true,segue,true);
                if (r == R.MudouEtapa) mudancas++;
            }
            ok(mudancas == 1 && job.Pagar && job.RotaMovel is > .59f and < .64f);
            int pagos = 0;
            ok(!job.ConfirmarPagamento(300,1,(p,v) => false) && job.Pagar);
            ok(job.SeguirNegativo(1,false,false,false) == R.Pagamento);
            ok(job.ConfirmarPagamento(300,1,(p,v) => { pagos++; return true; }));
            ok(!job.ConfirmarPagamento(300,1,(p,v) => { pagos++; return true; }) && pagos == 1);
            ok(!job.Ativo && !job.Negativo);
        }
        var reta = CostaUltimoNegativo.Posicao(0);
        ok(!reta.NaCola(69,0,44,0,0) && !reta.NaCola(69,0,44,0,-5) &&
            !reta.NaCola(69,0,56,0,5) && !reta.NaCola(69,2,44,0,5));
        job.IniciarNegativo();
        ok(job.SeguirNegativo(.1f,false,true,true) == R.Falhou && !job.Ativo);
        job.IniciarNegativo();
        for (int i=0;i<100;i++) job.SeguirNegativo(.25f,true,false,true);
        ok(!job.Ativo && !job.Pagar);
        job.IniciarNegativo();
        for (int i=0;i<100;i++) job.SeguirNegativo(.25f,true,true,false);
        ok(!job.Ativo && !job.Pagar);
        job.IniciarNegativo();
        job.Cancelar();
        ok(!job.Negativo && job.SeguirNegativo(.2f,true,true,true) == R.Nenhuma);
    }
}
