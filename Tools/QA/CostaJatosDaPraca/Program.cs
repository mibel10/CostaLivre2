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
Console.WriteLine($"{checks} targeted fountain assertions passed.");
