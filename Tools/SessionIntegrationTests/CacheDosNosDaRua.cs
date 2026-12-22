using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarCacheDosNosDaRua()
        {
            var nos=new List<CostaWorldInteractive.Node>();
            var cache=new CostaWorldInteractive.CacheDaBusca();
            var rng=new System.Random(173);
            int versao=0;
            var pos=new Vector3(2,0,3);var p2=new Vector3(-4,1,2);
            for(int i=0;i<64;i++)
                nos.Add(new CostaWorldInteractive.Node{Position=new Vector3(rng.Next(-10,11),rng.Next(-2,3),rng.Next(-12,13)),Radius=rng.Next(1,7),RequiresVehicle=i%3==0});
            CostaWorldInteractive.Node Linear(Vector3 p,bool d)
            {
                float menor=float.PositiveInfinity;CostaWorldInteractive.Node melhor=null;
                foreach(var no in nos)
                {
                    if(no.Collected||no.RequiresVehicle!=d)continue;
                    float a=(p-no.Position).sqrMagnitude;
                    if(a<=no.Radius*no.Radius&&a<menor){menor=a;melhor=no;}
                }
                return melhor;
            }
            for(int i=0;i<120000;i++)
            {
                if(i%1800==0){nos[rng.Next(nos.Count)].Collected=true;versao++;}
                if(i%4200==0)nos.Add(new CostaWorldInteractive.Node{Position=pos,Radius=2});
                if(i%4==0&&i%149==0)pos=new Vector3(rng.Next(-8,9),0,rng.Next(-8,9));
                var ponto=i%2==0?pos:p2;
                bool dirigindo=i%2!=0;
                Verificar(ReferenceEquals(cache.Buscar(nos,versao,ponto,dirigindo),Linear(ponto,dirigindo)),"resultado de interação divergiu");
            }
            Console.WriteLine("120000 consultas do cache comparadas com varredura linear, incluindo coleta e inclusão.");
        }
    }
}
