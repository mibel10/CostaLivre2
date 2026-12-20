using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaOrlaModels
    {
        // A borracha fica presa ao casco, e não ao pano que é recolhido ou
        // quebrado. Mesmo contorno da geometria original, sem supor o estilo.
        private static Mesh Guarnicao(Vector3[] p, Vector3[] n, int[] tr)
        {
            var bordas = new Dictionary<(Vector3, Vector3), int>();
            var arestas = new List<(int a,int b,int i)>();
            for (int t = 0; t < tr.Length; t += 3)
            {
                Marca(tr[t], tr[t+1], tr[t+2]);
                Marca(tr[t+1], tr[t+2], tr[t]);
                Marca(tr[t+2], tr[t], tr[t+1]);
            }
            void Marca(int a, int b, int i)
            {
                if (p[a] == p[b]) return;
                var pa = p[a]; var pb = p[b];
                bool frente = pa.x < pb.x || pa.x == pb.x &&
                    (pa.y < pb.y || pa.y == pb.y && pa.z < pb.z);
                var chave = frente ? (pa,pb) : (pb,pa);
                if (!bordas.TryGetValue(chave, out int endereco))
                {
                    bordas.Add(chave, arestas.Count);
                    arestas.Add((a,b,i));
                }
                else if (endereco >= 0)
                {
                    arestas[endereco] = (-1,-1,-1);
                    bordas[chave] = -1;
                }
            }
            var pontos = new List<Vector3>();
            var normais = new List<Vector3>();
            var coords = new List<Vector2>();
            var indices = new List<int>();
            var meios = new Dictionary<Vector3, Vector3>();
            // Para conectar os cantos, use a bissetriz de cada dupla de
            // arestas, limitada a uma largura fixa inclusive em ângulos agudos.
            foreach (var (a,b,c) in arestas)
            {
                if (a < 0) continue;
                var d = p[b]-p[a];
                if (d.sqrMagnitude < .000025f) continue;
                Vector3 dentro = (p[c]-p[a] - d * (Vector3.Dot(p[c]-p[a],d)/d.sqrMagnitude)).normalized;
                if (dentro.sqrMagnitude < .5f) continue;
                Somar(p[a],dentro);
                Somar(p[b],dentro);
            }
            void Somar(Vector3 pos, Vector3 w)
            {
                meios.TryGetValue(pos, out Vector3 soma);
                meios[pos] = soma + w;
            }

            foreach (var (a,b,c) in arestas)
            {
                if (a < 0 || !meios.TryGetValue(p[a],out Vector3 wa) || !meios.TryGetValue(p[b],out Vector3 wb))
                    continue;
                if ((p[b]-p[a]).sqrMagnitude < .000025f || wa.sqrMagnitude < .001f || wb.sqrMagnitude < .001f) continue;
                if (pontos.Count >= 3072) return null; // teto mesmo em asset novo
                wa.Normalize();
                wb.Normalize();
                Vector3 normal = (n[a]+n[b]).normalized;
                if (normal.sqrMagnitude < .5f) continue;
                // Tira arredondada de 18 mm, 4 mm de relevo. A aba externa
                // ultrapassa a linha do vidro 2 mm, sem estreitar a pista.
                int v = pontos.Count;
                pontos.Add(p[a] + n[a]*.0016f - wa*.002f);
                pontos.Add(p[b] + n[b]*.0016f - wb*.002f);
                pontos.Add(p[a] + n[a]*.006f + wa*.007f);
                pontos.Add(p[b] + n[b]*.006f + wb*.007f);
                pontos.Add(p[a] + n[a]*.002f + wa*.016f);
                pontos.Add(p[b] + n[b]*.002f + wb*.016f);
                bool inverter = Vector3.Dot(Vector3.Cross(pontos[v+1]-pontos[v],pontos[v+2]-pontos[v]),normal) < 0;
                float distancia = Vector3.Distance(p[a],p[b]);
                for (int i = 0; i < 6; i++)
                {
                    normais.Add((normal + (i < 2 ? -(wa+wb)*.22f : i >= 4 ? (wa+wb)*.24f : Vector3.zero)).normalized);
                    coords.Add(new((i&1)*distancia,i/2*.5f));
                }
                Face(v,v+1,v+2); Face(v+1,v+3,v+2);
                Face(v+2,v+3,v+4); Face(v+3,v+5,v+4);
                void Face(int i,int j,int k)
                {
                    indices.Add(i);
                    indices.Add(inverter?k:j);
                    indices.Add(inverter?j:k);
                }
            }
            return MalhaDeOtico("Guarnição chanfrada dos vidros", pontos,normais,coords,indices);
        }

        // A face já esculpida ganha um miolo em prisma. Bordas e dimensões
        // mantidas; só as faces grandes que olham de frente/trás recebem relevo.
        // Uma única superfície emissiva e o mesmo renderer, inclusive o freio.
        private static Mesh Lapidar(Vector3[] p, Vector3[] n, Vector2[] uv, ushort[] tr, bool lanterna)
        {
            if (p.Length > 5000 || tr.Length > 18000) return null;
            List<Vector3> pontos = new(p), normais = new(n);
            List<Vector2> coords = new(uv);
            List<int> indices = new(tr.Length);
            int extra = 0;
            for (int t = 0; t < tr.Length; t += 3)
            {
                int a = tr[t], b = tr[t+1], c = tr[t+2];
                Vector3 u = p[b]-p[a], v = p[c]-p[a];
                Vector3 normal = Vector3.Cross(u,v);
                float area2 = normal.sqrMagnitude;
                if (extra < 192 && area2 >= .0000015f && area2 <= .009f &&
                    Mathf.Min(u.sqrMagnitude, Mathf.Min(v.sqrMagnitude, (p[c]-p[b]).sqrMagnitude)) >= .00014f &&
                    normal.z * (lanterna ? -1f : 1f) >= .32f * Mathf.Sqrt(area2))
                {
                    normal /= Mathf.Sqrt(area2);
                    // Centro elevado só 3–8 mm: o DRL e a frente do carro
                    // não mudam, em vez de um cilindro flutuando sobre a chapa.
                    float altura = Mathf.Min(.008f,Mathf.Sqrt(Mathf.Min(u.sqrMagnitude,v.sqrMagnitude))*.17f);
                    Vector3 centro = (p[a]+p[b]+p[c])/3f + normal*altura;
                    Face(a,b); Face(b,c); Face(c,a);
                    extra++;
                    void Face(int i,int j)
                    {
                        int k = pontos.Count;
                        var eixo = Vector3.Cross(p[j]-p[i],centro-p[i]).normalized;
                        pontos.Add(centro); normais.Add(eixo); coords.Add((uv[a]+uv[b]+uv[c])/3f);
                        indices.Add(i); indices.Add(j); indices.Add(k);
                    }
                }
                else { indices.Add(a); indices.Add(b); indices.Add(c); }
            }
            return extra == 0 ? null : MalhaDeOtico(lanterna?"Lanterna facetada":"Farol facetado",
                pontos,normais,coords,indices);
        }

        private static Mesh MalhaDeOtico(string nome,List<Vector3> p,List<Vector3> n,List<Vector2> uv,List<int> tr)
        {
            if (p.Count == 0 || tr.Count == 0) return null;
            var malha = new Mesh { name = nome };
            try
            {
                malha.SetVertices(p);
                malha.SetNormals(n);
                malha.SetUVs(0,uv);
                malha.SetTriangles(tr,0);
                malha.RecalculateTangents();
                malha.UploadMeshData(true);
                return malha;
            }
            catch (ArgumentException)
            {
                UnityEngine.Object.Destroy(malha);
                return null;
            }
        }
    }
}
