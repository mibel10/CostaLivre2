using System;
using F = CostaLivre.CostaFolegoLivre;
int n=0;
void Check(bool ok){n++;if(!ok)throw new Exception($"check {n}");}

foreach(int fps in new[]{20,24,30,45,60,90,120,144})
{
    float ar=21f;
    for(int j=0;j<fps*5;j++)
    {
        ar=F.Atualizar(ar,35f,-2f,-2f,1f/fps);
        Check(ar>=0f && ar<21f);
    }
    Check(Math.Abs(ar-16f)<.002f);
    for(int j=0;j<fps*4;j++)
    {
        ar=F.Atualizar(ar,35f,-.75f,-.75f,1f/fps);
        Check(ar>=16f&&ar<=35f);
    }
    Check(ar==35f);
}
Check(F.NaSuperficie(-.75f)&&F.NaSuperficie(-.80f)&&!F.NaSuperficie(-.805f)&&!F.NaSuperficie(float.NaN));
Check(Math.Abs(F.Atualizar(12f,35f,-.90f,-.75f,.09f) - 12.21f)<.0002f);
Check(Math.Abs(F.Atualizar(12f,35f,-.75f,-.9f,.09f) - 12.21f)<.0002f);
Check(F.Atualizar(.04f,35f,-.90f,-.75f,.09f)==0f);
Check(F.Atualizar(.025f,35f,-2f,-2f,.08f)==0f);
Check(F.Atualizar(34.9f,35f,-.75f,-.75f,.09f)==35f);
Check(F.Atualizar(20f,35f,float.NaN,-.75f,.09f)==20f);
Check(F.Atualizar(20f,35f,-.75f,-.75f,0f)==20f);
Console.WriteLine($"{n} targeted free-dive assertions passed.");
