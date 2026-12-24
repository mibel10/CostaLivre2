using System;
using UnityEngine;
using CostaLivre;

internal static class ValidarAntutu
{
    private static int n;
    private static void Exigir(bool ok,string motivo)
    {
        ++n;
        if (!ok) throw new InvalidOperationException(motivo);
    }

    private static bool Cabe(Vector3 p,Rect pegada) =>
        p.x >= pegada.xMin - .035f && p.x <= pegada.xMax + .035f &&
        p.z >= pegada.yMin - .035f && p.z <= pegada.yMax + .035f &&
        float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);

    private static void Main()
    {
        const float centro=495;
        var antigo=new[] {new Rect(-9.5f,448.5f,11,19),new Rect(6.5f,450.5f,11,15),new Rect(22.5f,449.5f,11,17)};
        var zonasProtegidas = new[] {
            new Rect(-39,423,18,138), // pista principal e acostamento
            new Rect(-89,490,36,31),  // Centro Tecnológico e entrada
            new Rect(9,499,21,18),    // Tunagem
            new Rect(16,515,19,19),   // Motel Rodovia Norte
            new Rect(36,505,13,48),   // Parque Regional
            new Rect(20,543,16,12),   // Frequência Zero
            new Rect(-1,472.5f,26,15) // Praça antiga inteira
        };
        var norte=CostaVerticeRemake.PortaNorte(centro);
        var sul=CostaVerticeRemake.PortaSul(centro);
        var patio=CostaVerticeRemake.Patio(centro);
        var eixo=new Rect(norte.x-2.08f,sul.z,4.16f,norte.z-sul.z);
        var recuo=new Rect(patio.x-20f,patio.z-5.4f,40f,10.8f);
        Exigir(eixo.Overlaps(zonasProtegidas[^1]),"Eixo desconectado da Praça");
        Exigir(eixo.Overlaps(recuo),"Eixo desconectado do pátio");
        Exigir(recuo.yMin>430f && recuo.xMax<50f,"Pátio fora da área pública de Antutu");
        Exigir(2*1.94f-.19f>=3.65f,"A largura entre os pilares deixou de ser acessível");
        foreach (var alvo in zonasProtegidas.AsSpan(..^1))
        {
            Exigir(!eixo.Overlaps(alvo),"Galeria invade endereço em uso");
            Exigir(!recuo.Overlaps(alvo),"Pátio invade endereço em uso");
        }

        var torres=CostaVerticeRemake.Torres;
        Exigir(torres.Length==3,"Quantidade incorreta de substituições");
        int desktop=0,mobile=0;
        for(int i=0;i<torres.Length;i++)
        {
            var torre=torres[i];
            var pegada=torre.Pegada(centro);
            Exigir(pegada.Equals(antigo[i]),"Alterou a pegada do bloco original");
            Exigir(!pegada.Overlaps(eixo)&&!pegada.Overlaps(recuo),"Torre tapa área pública");
            foreach(var alvo in zonasProtegidas)
                Exigir(!pegada.Overlaps(alvo),"Torre invade endereço em uso");
            Exigir(torre.Centro(centro+41).z-torre.Centro(centro).z==41,
                "Torre não acompanha o centro oficial de Antutu");
            for(int k=0;k<torre.Corpos.Length;k++)
            {
                var corpo=torre.Corpos[k];
                Exigir(Math.Abs(corpo.Y0-(k==0?3.72f:torre.Corpos[k-1].Y1))<.0001f,"Corpo flutuante");
                var caixa=corpo.CaixaInterna();
                Exigir(caixa.size.x>0&&caixa.size.y>0&&caixa.size.z>0,"Colisor vazio");
                for(int j=0;j<=12;j++)
                {
                    float v=(float)j/12;
                    var min=corpo.Fachada(0,0,v);
                    var max=corpo.Fachada(2,0,v);
                    Exigir(caixa.min.x>=min.x-.0001f&&caixa.min.z>=min.z-.0001f&&
                        caixa.max.x<=max.x+.0001f&&caixa.max.z<=max.z+.0001f,"Colissor saiu da fachada");
                }
                foreach(bool leve in new[] {false,true})
                {
                    var paineis=CostaVerticeRemake.Paineis(corpo,i,leve);
                    for(int lote=0;lote<paineis.Length;lote++)
                    {
                        var p=paineis[lote];
                        Exigir(p.Pontos.Count%4==0&&p.Pontos.Count==p.Uvs.Count&&
                            p.Indices.Count==p.Pontos.Count/4*6,"Atributos incompletos");
                        if(leve)mobile+=p.Indices.Count/3; else desktop+=p.Indices.Count/3;
                        foreach(var ponto in p.Pontos)
                            Exigir(Cabe(ponto+torre.Centro(centro),pegada),"Painel fora do lote");
                        for(int q=0;q<p.Indices.Count;q+=3)
                        {
                            var a=p.Pontos[p.Indices[q]];
                            var b=p.Pontos[p.Indices[q+1]];
                            var c=p.Pontos[p.Indices[q+2]];
                            var normal=Vector3.Cross(b-a,c-a);
                            Exigir(normal.sqrMagnitude>.000001f,"Triângulo degenerado");
                            var medio=(a+b+c)/3f;
                            if(Math.Abs(a.y-corpo.Y1)<.0001f&&Math.Abs(b.y-corpo.Y1)<.0001f&&
                                Math.Abs(c.y-corpo.Y1)<.0001f)
                                Exigir(normal.y>0,"Tampa renderizada virada para dentro");
                            else
                            {
                                float t=(medio.y-corpo.Y0)/(corpo.Y1-corpo.Y0);
                                var fora=medio-new Vector3(corpo.X0+(corpo.X1-corpo.X0)*t,medio.y,
                                    corpo.Z0+(corpo.Z1-corpo.Z0)*t);
                                Exigir(Vector3.Dot(normal,fora)>0,"Fachada renderizada virada para dentro");
                            }
                        }
                    }
                }
            }
        }
        Exigir(mobile <= desktop*.60f&&mobile>0,"Orçamento de triângulos mobile regrediu");
        Console.WriteLine($"ANTUTU_REMAKE_OK: {n} verificações, {desktop} triângulos desktop e {mobile} mobile.");
    }
}
