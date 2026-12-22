using System;
using CostaLivre;
using R=CostaLivre.CostaJetPasseio.Entrada;
static class Program
{
    static int n;
    static void E(bool b) { n++; if(!b) throw new Exception("Check "+n); }
    static void Main()
    {
        for(int mask=0;mask<32;mask++)
        {
            bool K(int i)=>(mask & 1<<i)!=0;
            var r=CostaJetPasseio.Escolher(K(0),K(1),K(2),K(3),K(4));
            E(!K(0) || r==R.Prova || r==R.Passeio);
            E((r==R.Passeio)==(K(0)&&K(2)&&K(3)&&!K(4)));
            E((r==R.Retomar)==(!K(0)&&K(1)&&K(2)&&K(3)&&K(4)));
            E(K(2) || r is R.Nenhuma or R.Prova);
            E(CostaJetPasseio.ManterNaIlha(K(0),K(1),K(2)) == (K(0)&&K(1)&&K(2)));
        }
        var prova=new CostaJetCircuito();
        E(!prova.Ativo);
        prova.Iniciar();
        E(prova.Ativo&&prova.Tempo==90);
        for(int i=0;i<CostaJetCircuito.Total;i++)
        {
            var p=CostaJetCircuito.Ponto(i);
            E(prova.Avancar(1f,p.x,p.z)==(i==3?CostaJetCircuito.Resultado.Concluido:CostaJetCircuito.Resultado.Portao));
        }
        E(!prova.Ativo&&prova.Portao==4);
        prova.Iniciar(); E(prova.Avancar(90f,100,60)==CostaJetCircuito.Resultado.Esgotado);
        prova.Cancelar(); E(!prova.Ativo&&prova.Portao==0&&prova.Tempo==0);
        Console.WriteLine($"{n} jet ski mode and legacy circuit checks passed");
    }
}
