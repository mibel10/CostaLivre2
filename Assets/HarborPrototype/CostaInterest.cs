using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaInterest
    {
        private const float Cell = 80;
        // Só quem já recebeu a entidade usa a margem de saída. Uma oscilação
        // na borda não deve apagar e recriar o modelo a cada atualização.
        private const float Entrada = 155f, Saida = 168f;

        internal static bool Entrou(Vector3 alvo, Vector3 centro) =>
            (alvo - centro).sqrMagnitude <= Entrada * Entrada;
        private readonly Dictionary<(int,int),int> cells = new();
        private int[] next = new int[32];
        private Vector3[] points = new Vector3[32];
        private int count;
        private bool useHash;

        internal void Begin(int expected)
        {
            Clear();
            useHash=expected>=96;
        }

        private static (int x,int z) Key(Vector3 p) => (Mathf.FloorToInt(p.x/Cell),Mathf.FloorToInt(p.z/Cell));
        internal void Clear()
        {
            cells.Clear();
            count = 0;
        }
        internal void Add(Vector3 position)
        {
            if (count == next.Length)
            {
                if (count > 0 && count <= int.MaxValue / 2) Array.Resize(ref next,count*2);
                if (count > 0 && count <= int.MaxValue / 2) Array.Resize(ref points,count*2);
            }
            if (!useHash)
            {
                points[count++]=position;
                return;
            }
            var key = Key(position);
            next[count] = cells.TryGetValue(key,out int head) ? head : -1;
            points[count] = position;
            cells[key] = count++;
        }

        internal void Query(Vector3 center,List<int> indices)
        {
            indices.Clear();
            if(!useHash)
            {
                for(int i=0;i<count;i++)
                    if((points[i]-center).sqrMagnitude<=Saida*Saida) indices.Add(i);
                return;
            }
            var min = Key(center-new Vector3(Saida,0,Saida));
            var max = Key(center+new Vector3(Saida,0,Saida));
            for(int z=min.z;z<=max.z;z++)
                for(int x=min.x;x<=max.x;x++)
                    if(cells.TryGetValue((x,z),out int first))
                        for(int i=first;i>=0;i=next[i])
                            if((points[i]-center).sqrMagnitude <= Saida*Saida)
                                indices.Add(i);
        }
    }
}
