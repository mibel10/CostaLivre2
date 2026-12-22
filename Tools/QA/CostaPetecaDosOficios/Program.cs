using System;
using P = CostaLivre.CostaPetecaDosOficios;
int checks=0;
void Check(bool x){checks++;if(!x)throw new Exception($"check {checks}");}
for(int variante=0;variante<32;variante++)
{
    P p=default;
    float agora=23f;
    Check(!p.Ativa);
    p.Iniciar(agora,variante);
    Check(p.Ativa && p.Toques==0);
    for(int lance=0;lance<P.Total;lance++)
    {
        for(int i=0;i<=100;i++)
        {
            var t=agora+P.Voo*(i/100f);
            var b=p.Posicao(t);
            Check(P.NaPraca(b.x,P.Y,b.z));
            Check(b.x>=-10.1f && b.x<=-7.3f && b.z>=86.80f && b.z<=88.54f);
            Check(b.y>=P.Y && b.y<=2.02f);
            if(i<58 || i>92)Check(!p.HoraDoToque(t));
        }
        var toque=agora+P.Voo*.75f;
        var atual=p.Posicao(toque);
        Check(!p.Tocar(toque,atual.x+1.01f,P.Y,atual.z));
        Check(!p.Tocar(toque,atual.x,P.Y+.43f,atual.z));
        Check(!p.Tocar(agora,atual.x,P.Y,atual.z));
        agora=toque;
        Check(p.Tocar(agora,atual.x,P.Y,atual.z));
        Check(p.Toques==lance+1);
        if (lance+1<P.Total)
        {
            var novo=p.Posicao(agora);
            Check(Math.Abs(novo.x-atual.x)<.0001f && Math.Abs(novo.z-atual.z)<.0001f);
        }
    }
    Check(!p.Ativa && p.Toques==10);
    p.Parar();
    Check(!p.Ativa && p.Toques==0);
}
P fora=default;
fora.Iniciar(0f,0);
Check(!fora.ChegouAoChao(1.44f) && fora.ChegouAoChao(1.47f));
Check(fora.ChegouAoChao(float.NaN) && !fora.HoraDoToque(float.NaN));
Check(!fora.EmAlcance(0f,float.NaN,P.Y,P.Z));
Console.WriteLine($"{checks} targeted shuttlecock assertions passed.");
