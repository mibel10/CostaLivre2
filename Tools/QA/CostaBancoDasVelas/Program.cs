using System;
using B = CostaLivre.CostaBancoDasVelas;
int check=0;
void OK(bool result) { check++; if (!result) throw new Exception($"check {check}"); }

for(int x=-75;x<=75;x++)
for(int z=-128;z<=-72;z++)
{
    bool perto=B.Perto(x*.01f, .1f, z*.01f);
    if (Math.Abs(x)<66 && Math.Abs(z+98)<18) OK(perto);
    else if (Math.Abs(x)>66 || Math.Abs(z+98)>18) OK(!perto);
    if (perto)
    {
        OK(-z*.01f >= .799f);
        OK(Math.Abs(B.Lugar(x*.01f)) <= .58f);
        OK(Math.Abs(B.Lugar(x*.01f)-x*.01f)<.09f);
    }
}
OK(B.Perto(0f,.22f,-.98f));
OK(!B.Perto(0f,.241f,-.98f));
OK(!B.Perto(float.NaN,0f,-.98f));
OK(!B.Perto(0f,0f,.98f));
OK(!B.Levantar(.10f,0f,false));
OK(!B.Levantar(.12f,0f,false));
OK(B.Levantar(.121f,0f,false));
OK(B.Levantar(.10f,.10f,false));
OK(B.Levantar(0f,0f,true));
OK(B.Levantar(float.NaN,0f,false));
Console.WriteLine($"{check} targeted bench assertions passed.");
