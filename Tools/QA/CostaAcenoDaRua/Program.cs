using System;
using CostaLivre;
using A = CostaLivre.CostaAcenoDaRua;
int n=0;
void Check(bool b){n++;if(!b)throw new Exception($"case {n}");}
foreach(CostaCitizenActivity kind in Enum.GetValues<CostaCitizenActivity>())
for(int i=-100;i<=100;i++)
{
    float v=i/100f;
    Check(A.Convidativo(kind,v)==((kind is CostaCitizenActivity.Leisure or CostaCitizenActivity.Sheltered) && Math.Abs(i)<=68));
}
for(int j=0;j<360;j++)
for(int d=10;d<=350;d++)
{
    float a=j*MathF.PI/180f;
    float x=MathF.Sin(a)*d/100f, z=MathF.Cos(a)*d/100f;
    float score=A.DistanciaElegivel(x,0f,z,0f,1f);
    if(d>=66&&d<=274) Check(float.IsFinite(score)==(MathF.Cos(a)>=.65f));
    else if(d<64||d>276) Check(float.IsPositiveInfinity(score));
}
Check(float.IsPositiveInfinity(A.DistanciaElegivel(0f,.7f,1.5f,0f,1f)));
Check(float.IsPositiveInfinity(A.DistanciaElegivel(0f,0f,1.5f,0f,.1f)));
Check(float.IsPositiveInfinity(A.DistanciaElegivel(float.NaN,0f,1.5f,0f,1f)));
float last=0f;
for(int i=0;i<=1000;i++)
{
    float t=i/1000f,w=A.Peso(t);
    Check(w>=0 && w<=1.00001f);
    if(t<.23f)Check(w>=last);
    if(t>.76f)Check(w<=last);
    last=w;
}
Check(A.Peso(0f)==0 && A.Peso(1f)==0 && A.Peso(float.NaN)==0);
Check(A.Peso(.5f)==1f && A.Atraso+A.Duracao<A.Espera);
for(int mask=0;mask<8;mask++)
for(int i=-100;i<=10000;i++)
{
    float d=i*.001f;
    bool expected=mask==3 && d>=0f && d<=2.8f*2.8f;
    Check(CostaCitizenRules.EventoAcessivel((mask&1)!=0,(mask&2)!=0,(mask&4)!=0,d)==expected);
}
foreach(float d in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity,-float.Epsilon})
    Check(!CostaCitizenRules.EventoAcessivel(true,true,false,d));
Check(CostaCitizenRules.EventoAcessivel(true,true,false,2.8f*2.8f));
Check(!CostaCitizenRules.EventoAcessivel(true,true,false,MathF.BitIncrement(2.8f*2.8f)));
{
    var geracoes=new int[CostaCitizenRules.MaxIdentities+1];
    // Modelo da expressão anterior: o catálogo solo 112 passa pelo
    // limite antigo e a matriz de gerações online tem 65 entradas.
    bool indiceAntigoFalhou=false;
    try{int id=65;if(id>=1&&id<=112)_=geracoes[id];}
    catch(IndexOutOfRangeException){indiceAntigoFalhou=true;}
    Check(indiceAntigoFalhou&&!CostaCitizenRules.GeracaoDaReplicaValida(65,1,geracoes));
    for(int id=-100;id<=200;id++)
    {
        Check(CostaCitizenRules.GeracaoDaReplicaValida(id,1,geracoes)==(id>=1&&id<=64));
        Check(!CostaCitizenRules.GeracaoDaReplicaValida(id,0,geracoes));
        Check(!CostaCitizenRules.GeracaoDaReplicaValida(id,1,Array.Empty<int>()));
    }
    for(int i=1;i<=64;i++)
    {
        geracoes[i]=100;
        Check(CostaCitizenRules.GeracaoDaReplicaValida(i,100,geracoes));
        Check(CostaCitizenRules.GeracaoDaReplicaValida(i,101,geracoes));
        Check(!CostaCitizenRules.GeracaoDaReplicaValida(i,99,geracoes));
    }
    CostaCitizenFrame anterior=null;
    int antigos=0,novos=0;
    for(int i=0;i<20000;i++)
    {
        int quantidade=(i/1000)%17;
        var velho=anterior;
        var vetor=velho?.citizens;
        anterior=CostaCitizenFrame.PrepararCaptura(anterior,1,i+1,i*.1,quantidade);
        if(quantidade>0)antigos++;
        if(quantidade>0&&!ReferenceEquals(vetor,anterior.citizens))novos++;
        Check(anterior.citizens.Length==quantidade&&anterior.sequence==i+1&&anterior.schema==1);
        Check(velho==null||ReferenceEquals(velho,anterior));
        if(vetor!=null&&vetor.Length==quantidade)Check(ReferenceEquals(vetor,anterior.citizens));
    }
    Console.WriteLine($"Quadros de NPC: {antigos} novas matrizes não vazias no cenário anterior; {novos} matrizes novas na bancada.");
    var r=new Random(505);var slots=new bool[76];var ordem=new System.Collections.Generic.SortedSet<int>();
    int varredura=0,ativos=0;
    for(int i=0;i<5000;i++)
    {
        int slot=r.Next(slots.Length);
        slots[slot]=!slots[slot];
        if(slots[slot])ordem.Add(slot);else ordem.Remove(slot);
        int indice=0;
        foreach(int v in ordem)
        {
            while(indice<slots.Length&&!slots[indice])indice++;
            Check(indice==v);indice++;
        }
        while(indice<slots.Length&&!slots[indice])indice++;
        Check(indice==slots.Length);
        varredura+=slots.Length;ativos+=ordem.Count;
    }
    Console.WriteLine($"Captura por ordem do pool: {varredura} -> {ativos} candidatos no cenário modelado.");

}
{
    var cache=new CostaCitizenRules.OrientacaoPublicada();
    int novas=0;
    for(int k=0;k<100000;k++)
    {
        float x=(k/50)*.001f,y=x*.5f,z=-x;
        bool mudou=cache.Mudou(x,y,z,1f);
        Check(mudou==(k%50==0));
        if(mudou)novas++;
    }
    Check(cache.Mudou(float.NaN,0,0,1)&&cache.Mudou(float.NaN,0,0,1));
    Check(cache.Mudou(0,0,0,1));
    Check(cache.Mudou(float.Epsilon,0,0,1));
    Console.WriteLine($"Euler de NPC: 100000 -> {novas} conversões em cenário de rotação estável.");
}
Console.WriteLine($"{n} targeted resident-greeting assertions passed.");
