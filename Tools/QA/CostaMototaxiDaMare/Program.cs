using System;
using CostaLivre;
using Moto=CostaLivre.CostaMototaxiDaMare;
static class Program
{
    static int n,pagos;
    static void Eq(bool b){n++;if(!b)throw new Exception($"Check {n}");}
    static bool Passar(ref Moto moto,Moto.Passo etapa,bool usar=true,bool pagar=true,float velocidade=0)
    {
        Eq(moto.Etapa==etapa);
        var p=Moto.Ponto(etapa,moto.Abrigo,moto.Noite,moto.Descida);
        return moto.Avancar(p.x,p.y,p.z,velocidade,usar,m=>{if(!pagar)return false;pagos++;Eq(m==motoPreco);return true;});
    }
    static int motoPreco;
    static void Rodar(ref Moto a,bool chuva,bool noite,bool descida,int completas)
    {
        a.Iniciar(chuva,noite);
        Eq(a.Completas==completas&&a.Descida==descida&&a.Estreia==(completas==0));
        var inicial=a.Etapa;var p=Moto.Ponto(inicial,a.Abrigo,a.Noite,a.Descida);
        Eq(!a.Avancar(p.x,p.y,p.z,float.PositiveInfinity,true,null)&&a.Etapa==inicial);
        Eq(!a.Avancar(p.x,p.y,p.z,float.NaN,true,null)&&a.Etapa==inicial);
        Eq(!a.Avancar(p.x,p.y+2f,p.z,0f,true,null)&&a.Etapa==inicial);
        Eq(!a.Avancar(p.x+4f,p.y,p.z,0f,true,null)&&a.Etapa==inicial);
        motoPreco=a.Recompensa;
        if(descida)
        {
            Eq(!a.TemPassageiro);
            Eq(Passar(ref a,Moto.Passo.SubidaVazia,false));
            Eq(Passar(ref a,Moto.Passo.PatamarVazio,false)&&!a.TemPassageiro);
            Eq(Passar(ref a,Moto.Passo.AltoVazio,false)&&!a.TemPassageiro);
        }
        if(!a.Estreia)
        {
            Eq(!Passar(ref a,Moto.Passo.Embarque,false)&&!a.TemPassageiro);
            Eq(!Passar(ref a,Moto.Passo.Embarque,true,velocidade:1)&&!a.TemPassageiro);
            Eq(Passar(ref a,Moto.Passo.Embarque)&&a.TemPassageiro);
        }
        Eq(a.Conforto==0);
        if(a.TemPassageiro)
        {
            for(int f=0;f<360;f++)a.ObservarConforto(7f,1f/60f);
            Eq(a.Conforto==5);
            a.PausarConforto();Eq(a.Conforto==5);
            a.ObservarConforto(float.NaN,1f/60);Eq(a.Conforto==5);
        }
        if(descida)
        {
            Eq(Passar(ref a,Moto.Passo.RetornoAlto,false)&&a.TemPassageiro);
            Eq(Passar(ref a,Moto.Passo.RetornoPatamar,false)&&a.TemPassageiro);
            Eq(Passar(ref a,Moto.Passo.RetornoRua,false)&&a.TemPassageiro);
        }
        else
        {
            Eq(Passar(ref a,Moto.Passo.RuaLeste,false));
            Eq(Passar(ref a,Moto.Passo.Patamar,false));
            if(!chuva)Eq(Passar(ref a,Moto.Passo.Alto,false));
        }
        int antes=pagos;
        bool tutorial=a.Estreia;
        if(!tutorial)Eq(Passar(ref a,Moto.Passo.Desembarque,pagar:false)&&a.Ativo&&a.Completas==completas&&pagos==antes);
        Eq(!Passar(ref a,Moto.Passo.Desembarque,false)&&a.Ativo);
        Eq(Passar(ref a,Moto.Passo.Desembarque)&&!a.Ativo&&!a.TemPassageiro&&a.Completas==completas+1);
        Eq(pagos==antes+(tutorial?0:1));
    }
    static void Main()
    {
        for(int i=0;i<300;i++){
            Moto a=default;
            Rodar(ref a,false,false,false,0);
            Rodar(ref a,false,false,false,1);
            Rodar(ref a,false,false,true,2);
            Rodar(ref a,true,false,false,3);
            Rodar(ref a,false,true,false,4);
            Rodar(ref a,false,false,false,5);
            Rodar(ref a,false,false,true,6);
            a.Iniciar(false,false);a.Cancelar();Eq(!a.Ativo&&!a.TemPassageiro&&a.Completas==7);
        }
        foreach(int fps in new[]{15,30,60,120,240})
        {
            var boa=new CostaConducao.AvaliacaoTaxi();var rapida=new CostaConducao.AvaliacaoTaxi();
            for(int f=0;f<fps*8;f++)
            {
                boa.Observar(8f,1f/fps,12f,5.5f);
                rapida.Observar(18f,1f/fps,12f,5.5f);
            }
            Eq(boa.Nota==5&&rapida.Nota==1);
        }
        Console.WriteLine($"{n} mototaxi route checks passed, {pagos} completed paid rides");
    }
}
