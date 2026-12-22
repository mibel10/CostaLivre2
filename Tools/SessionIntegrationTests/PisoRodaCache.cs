using System;
using System.Collections.Generic;
using UnityEngine;
using Floor=CostaLivre.CostaAcousticScene.Floor;
namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarCacheDoPisoDaRoda()
        {
            var cena=new CostaAcousticScene();
            var faixas=new List<(Vector3 Min,Vector3 Max,Floor Piso)>();
            var rng=new System.Random(248);
            void Incluir(Vector3 centro,Vector3 dimensoes,Floor piso)
            {
                var b=new Bounds(centro,dimensoes);
                cena.AddFloor(b,piso);
                faixas.Add((b.min,b.max,piso));
            }
            Floor Esperado(Vector3 p,Floor original)
            {
                float topo=p.y-.005f,teto=p.y+.13f;
                foreach(var f in faixas)
                {
                    if(f.Max.y<topo||f.Max.y>teto||p.x<f.Min.x||p.x>f.Max.x||p.z<f.Min.z||p.z>f.Max.z)continue;
                    topo=f.Max.y;original=f.Piso;
                }
                return original;
            }
            Verificar(cena.AcabamentoDaRoda(default,Floor.Asphalt)==Floor.Asphalt,"cena ainda sem piso");
            Incluir(new(0,-.05f,0),new(4,.1f,4),Floor.Wood);
            Verificar(cena.AcabamentoDaRoda(default,Floor.Asphalt)==Floor.Wood,"primeira camada");
            Incluir(new(0,-.05f,0),new(4,.1f,4),Floor.Sand);
            Verificar(cena.AcabamentoDaRoda(default,Floor.Asphalt)==Floor.Sand,"empate após nova camada invalida cache");
            var pontos=new Vector3[96];
            for(int i=0;i<pontos.Length;i++)pontos[i]=new(rng.Next(-8,9),rng.Next(-1,2)*.1f,rng.Next(-8,9));
            for(int ciclo=0;ciclo<80;ciclo++)
            {
                Incluir(new(rng.Next(-8,9),-.05f+rng.Next(-1,2)*.1f,rng.Next(-8,9)),new(rng.Next(1,7),.1f,rng.Next(1,7)),
                    ciclo%2==0?Floor.Wood:Floor.Sand);
                for(int j=0;j<640;j++)
                {
                    Vector3 ponto=pontos[(j+ciclo)%pontos.Length];
                    Floor basePiso=j%7==0?Floor.Asphalt:Floor.Stone;
                    Floor esperado=Esperado(ponto,basePiso);
                    Verificar(cena.AcabamentoDaRoda(ponto,basePiso)==esperado&&cena.AcabamentoDaRoda(ponto,basePiso)==esperado,
                        "cache e consulta original concordam inclusive nas emendas");
                }
            }
            Console.WriteLine("102400 consultas comparadas com varredura linear, incluindo inclusões novas.");
        }
    }
}
