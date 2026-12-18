using System;
using System.Linq;
using CostaLivre;

int verify = 0;
foreach (bool leve in new[]{false,true})
foreach (bool fatiar in new[]{false,true})
for(int zona=0;zona<5;zona++)
{
    var c=new CostaCity(leve);
    var s=new CostaWorldBuildSlice(fatiar);
    var etapas=c.Gerar(s,zona).ToArray();
    var a=c.Arte;
    Console.WriteLine($"Z{zona} {(leve?"leve":"normal")}, fatias: {etapas.Length}, caixas: {a.Blocos.Count}; sólidos {a.volumesFixos.Count}; nav manuais {a.Nav.Count}; agrupados {a.Decoracoes}; placas {a.Sinais}");
    void Ok(bool v,string msg) {if(!v) throw new Exception($"Z{zona}: {msg}");verify++;}
    Ok((!fatiar||etapas.Length>0) && etapas.All(f=>float.IsFinite(f)&&f>=0&&f<=1),"progressos válidos");
    Ok(etapas.Zip(etapas.Skip(1)).All(d=>d.First<=d.Second),"progresso monotônico");
    Ok(a.Blocos.All(b=>float.IsFinite(b.Obj.transform.position.x+b.Obj.transform.position.y+b.Obj.transform.position.z) &&
        Math.Min(Math.Min(b.Size.x,b.Size.y),b.Size.z)>0),"caixas válidas");
    Ok(a.Blocos.Any(b=>b.Solid),"geometria física real");
    Ok(a.Blocos.Where(b=>b.Solid&&!b.Bake && b.Obj.transform.position.y-b.Size.y/2<2f)
      .All(b=>a.Nav.Any(n=>n.P==b.Obj.transform.position&&n.Size==b.Size)),"caixas sólidas sem bake abaixo de pessoa têm navegação explícita");
    Ok(a.models.All(m=>m.I.Count%3==0&&m.I.All(j=>j>=0&&j<m.V.Count)&&m.UV.Count==m.V.Count),"índices e UV");
    Ok(a.volumesFixos.All(v=>v.Owner.transform.position.z>=-76f&&v.Owner.transform.position.z<=793f &&
        v.Owner.transform.position.x>=-156f&&v.Owner.transform.position.x<=185f),"centros dentro dos limites do nav");
}
Console.WriteLine($"{verify}/{verify} amostras aprovadas (solução geométrica e substitutos de Unity).");

// Varra saves terrestres hipotéticos nas áreas recuperáveis. Consulta
// volumétrica conservadora (XZ inflado por raio e faixas em Y) do C# gerado;
// não mede os colisores legados, orientação de carro nem nav da Unity.
int vazios=0;
foreach (int yaw in new[]{-1,0,22,45,67,90})
for(int reg=0;reg<4;reg++)
{
    var c=new CostaCity(true);
    _ = c.Gerar(new(false),reg).ToArray();
    var a=c.Arte;
    bool carro=yaw>=0;
    var blocos=a.Blocos.Where(b=>b.Solid && b.Obj.transform.position.y + b.Size.y*.5f > .20f &&
        b.Obj.transform.position.y - b.Size.y*.5f < (carro ? 1.55f : 1.80f)).ToArray();
    var area=reg switch {
        0=>CostaCity.AreaMorroDaMare,
        1=>new UnityEngine.Rect(2.8f,273.5f,43f,55f),
        2=>new UnityEngine.Rect(-10,435,44,39),
        _=>CostaCity.AreaResortVice
    };
    float rad=yaw*MathF.PI/180, ci=MathF.Abs(MathF.Cos(rad)), si=MathF.Abs(MathF.Sin(rad));
    var afast=carro ? (1.32f*ci+2.39f*si,2.39f*ci+1.32f*si) : (.38f,.38f);
    bool Ocupado(float x,float z) => blocos.Any(b=>
        Math.Abs(x-b.Obj.transform.position.x)<b.Size.x*.5f+afast.Item1 &&
        Math.Abs(z-b.Obj.transform.position.z)<b.Size.z*.5f+afast.Item2);
    bool NoDistrito(float x,float z) => reg==0
        ? x > -149 && x < -47 && z > -61 && z < 20
        : CostaCity.Districts[reg-1].Area.Contains(new(x,z));
    bool Desvio(float x,float z)
    {
        for(int anel=1;anel<=(reg==0?12:5);anel++)
        for(int lado=0;lado<16;lado++)
        {
            float rot=lado*MathF.PI*.125f;
            float s=x+MathF.Cos(rot)*anel*3,r=z+MathF.Sin(rot)*anel*3;
            if (NoDistrito(s,r) && !Ocupado(s,r)) return true;
        }
        return false;
    }
    int bloqueados=0, resgataveis=0;
    string primeira="";
    for(float x=area.xMin+.25f;x<area.xMax;x+=.5f)
    for(float z=area.yMin+.25f;z<area.yMax;z+=.5f)
    {
        if (!Ocupado(x,z)) continue;
        bloqueados++;
        if (Desvio(x,z)) resgataveis++;
        else if(primeira=="")primeira=$"primeiro {x:F2},{z:F2}";
    }
    Console.WriteLine($"Z{reg} {(carro?$"carro {yaw}°":"a pé")}: {resgataveis}/{bloqueados} amostras geométricas desobstruíveis no limite de recuperação {primeira}");
    vazios+=bloqueados-resgataveis;
}
if(vazios!=0) throw new Exception($"{vazios} pontos interpolados sem saída no universo de volumes novos.");
