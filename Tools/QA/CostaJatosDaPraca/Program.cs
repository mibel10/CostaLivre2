using System;
using F = CostaLivre.CostaJatosDaPraca;
int checks = 0;
void Check(bool ok) { checks++; if (!ok) throw new Exception($"check {checks}"); }

Check(F.PertoDoBotao(F.FonteX, .047f, F.FonteZ+4.08f));
Check(!F.PertoDoBotao(F.FonteX, .047f, F.FonteZ-4.08f));
Check(!F.PertoDoBotao(float.NaN, 0, 43f));
Check(F.NaPraca(-56, .05f, 47.9f) && !F.NaPraca(-56, .05f, 48.1f));
Check(!F.Correndo(-.01f) && F.Correndo(0f) && !F.Correndo(F.Duracao) && !F.Correndo(float.PositiveInfinity));
for (int i = 0; i < F.Total; ++i)
{
    var p = F.Jato(i);
    float d = (p.x-F.FonteX)*(p.x-F.FonteX)+(p.z-F.FonteZ)*(p.z-F.FonteZ);
    Check(Math.Abs(d-F.RaioDosJatos*F.RaioDosJatos) < .0001f && Math.Sqrt(d)-.042f > .54f && Math.Sqrt(d)+.042f < 3.065f);
    Check(F.Altura(0f,i)==0 && F.Altura(F.Duracao,i)==0);
    Check(F.Altura(.03f,i) < .01f && F.Altura(F.Duracao-.03f,i) < .01f);
    float previous = 0f;
    for (int k = 0; k <= 750; ++k)
    {
        float t=k/100f;
        float height=F.Altura(t,i);
        Check(height >= 0f && height <= .771f && F.AguaY + height < 1.38f);
        Check(Math.Abs(height-previous) < .025f);
        previous=height;
    }
}
Check(Math.Abs(F.Altura(2f,0)-F.Altura(2f,1))>.04f);
Check(F.AguaY>.497f && F.AguaY<.51f);
// Exercita a coreografia original e a espelhada com a mesma curva temporal.
static float Legado(float t, int i)
{
    if (!float.IsFinite(t) || t < 0f || t >= 7.5f) return 0f;
    static float Suave(float x) { x=Math.Clamp(x,0f,1f); return x*x*(3f-2f*x); }
    float env=Suave(t/.9f)*Suave((7.5f-t)/1.1f);
    float onda=.5f+.5f*MathF.Sin(t*2.7f-i*MathF.PI*.5f);
    return env*(.14f+.63f*onda);
}
var rng=new Random(63);
for (int k=0;k<100000;k++)
{
    float t=(float)rng.NextDouble()*9f-1f;
    if(k%997==0) t=float.NaN;
    if(k%991==0) t=float.PositiveInfinity;
    float env=F.Envelope(t);
    for(int i=0;i<F.Total;i++)
    {
        Check(BitConverter.SingleToInt32Bits(F.AlturaComEnvelope(t,i,env,false))==BitConverter.SingleToInt32Bits(Legado(t,i)));
        Check(BitConverter.SingleToInt32Bits(F.AlturaComEnvelope(t,i,env,true))==BitConverter.SingleToInt32Bits(Legado(t,i%2*2)));
        Check(F.AlturaComEnvelope(t,i,env,true)==F.AlturaComEnvelope(t,(i+2)%4,env,true));
    }
}
Console.WriteLine($"{checks} targeted fountain assertions passed.");
