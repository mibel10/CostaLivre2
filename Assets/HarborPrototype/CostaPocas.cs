using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // O registro nasce da criação dos quads visíveis; sem shader não há água.
    // Cada célula contém só recortes que a atravessam. Não há colliders novos,
    // leitura da GPU, listas temporárias ou varredura da cidade por roda.
    internal sealed class CostaPocas
    {
        private readonly Dictionary<Vector2Int, List<Area>> malha = new();
        private static int Casa(float x) => Mathf.FloorToInt(x * .125f);

        private readonly struct Area
        {
            private readonly Vector3 centro;
            private readonly Vector2 u, v;
            private readonly bool orla;

            internal Area(Vector3 ponto, float raioX, float raioZ, float seno, float cosseno, bool avenida)
            {
                centro = ponto;
                u = new Vector2(cosseno, -seno) / raioX;
                v = new Vector2(seno, cosseno) / raioZ;
                orla = avenida;
            }

            private Vector2 Local(Vector3 p)
            {
                Vector2 d = new(p.x - centro.x, p.z - centro.z);
                return new Vector2(Vector2.Dot(u,d), Vector2.Dot(v,d));
            }

            // Mesmas UV e ondulações da borda de CoastalPuddle e CostaMarcasDeRua.
            // Somente a metade interna da transição (máscara >= 0,5) respinga.
            private bool Dentro(Vector2 p, float filme, float chuva)
            {
                float x = p.x, z = p.y;
                if (Mathf.Abs(x) > 1f || Mathf.Abs(z) > 1f) return false;
                float d = p.sqrMagnitude;
                if (orla)
                    return d + Mathf.Sin(19f*x + 9f*z) * .055f + Mathf.Sin(23f*z - 6f*x) * .035f
                        <= .57f + .255f * filme;
                return d + Mathf.Sin(11f*z + 6f*x) * .106f + Mathf.Sin(17f*x - 4f*z) * .074f
                    <= .04f + .68f * chuva;
            }

            internal bool Cortou(Vector3 de, Vector3 ate, float filme, float chuva, out Vector3 ponto)
            {
                ponto = default;
                if (!orla && chuva <= .05f) return false;
                Vector2 atual = Local(ate), trajeto = Local(de) - atual;
                float t = trajeto.sqrMagnitude > .00001f
                    ? Mathf.Clamp01(-Vector2.Dot(atual, trajeto) / trajeto.sqrMagnitude) : 0f;
                Vector2 p = atual + trajeto * t;
                if (p.sqrMagnitude > 1.03f) return false;
                // Não perca uma poça estreita entre sondagens em alta velocidade.
                // Se a roda ainda está na água, a espuma acompanha o contato atual.
                if (Dentro(atual, filme, chuva)) t = 0f;
                else if (!Dentro(p, filme, chuva)) return false;
                ponto = Vector3.Lerp(ate, de, t);
                if (Mathf.Abs(ponto.y - centro.y) > .085f) return false;
                ponto.y = centro.y;
                return true;
            }
        }

        internal void Adicionar(Vector3 ponto, float raioX, float raioZ, float giro, bool orla)
        {
            if (raioX <= 0f || raioZ <= 0f) return;
            float s = Mathf.Sin(giro * Mathf.Deg2Rad), c = Mathf.Cos(giro * Mathf.Deg2Rad);
            float dx = Mathf.Abs(c) * raioX + Mathf.Abs(s) * raioZ;
            float dz = Mathf.Abs(s) * raioX + Mathf.Abs(c) * raioZ;
            var area = new Area(ponto, raioX, raioZ, s, c, orla);
            int fimX = Casa(ponto.x + dx), fimZ = Casa(ponto.z + dz);
            for (int x = Casa(ponto.x - dx); x <= fimX; x++)
                for (int z = Casa(ponto.z - dz); z <= fimZ; z++)
                {
                    var chave = new Vector2Int(x, z);
                    if (!malha.TryGetValue(chave, out var lista)) malha.Add(chave, lista = new List<Area>(4));
                    lista.Add(area);
                }
        }

        internal bool Atravessou(Vector3 de, Vector3 ate, float filme, out Vector3 ponto)
        {
            ponto = default;
            if (filme <= .13f || malha.Count == 0 || (ate-de).sqrMagnitude > 22f*22f) return false;
            float chuva = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, .95f, filme));
            int fimX = Casa(Mathf.Max(de.x, ate.x)), fimZ = Casa(Mathf.Max(de.z, ate.z));
            for (int x = Casa(Mathf.Min(de.x, ate.x)); x <= fimX; x++)
                for (int z = Casa(Mathf.Min(de.z, ate.z)); z <= fimZ; z++)
                    if (malha.TryGetValue(new Vector2Int(x, z), out var lista))
                        for (int i = 0; i < lista.Count; i++)
                            if (lista[i].Cortou(de, ate, filme, chuva, out ponto)) return true;
            return false;
        }
    }
}
