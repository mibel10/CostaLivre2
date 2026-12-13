using System;
using System.Collections.Generic;

namespace CostaLivre
{
    // Índice de estruturas que conservam o pivô da montagem da cidade.
    // Cada dono guarda o elo anterior junto dos seus dados, sem lista por célula.
    internal sealed class CostaQuadrasFixas
    {
        private readonly Dictionary<(int, int), int> cabeca = new();
        private readonly float lado;
        internal CostaQuadrasFixas(float lado) => this.lado = lado;
        internal int Celula(float x) => (int)MathF.Floor(x / lado);
        internal int Primeiro(int x, int z) => cabeca.TryGetValue((x, z), out int id) ? id : -1;
        internal int Inserir(float x, float z, int id)
        {
            int cx = Celula(x), cz = Celula(z);
            int anterior = Primeiro(cx, cz);
            cabeca[(cx, cz)] = id;
            return anterior;
        }
    }

    internal sealed class CostaRondaDoVento
    {
        internal const float Raio = 48f;
        private const float Margem = 8f, Busca = Raio + Margem;
        private readonly CostaQuadrasFixas grade = new(Busca);
        private readonly List<(float X, float Z, int Proximo)> pontos = new(180);
        private readonly List<int> perto = new(180), saidas = new(32);
        private float anteriorX, anteriorZ;
        private int cursor;
        private bool recalcular = true;
        internal int Saidas => saidas.Count;
        internal int IndiceQueSaiu(int i) => saidas[i];
        internal int Candidatos => perto.Count;
        internal int Proximo()
        {
            int id = perto[cursor];
            if (++cursor == perto.Count) cursor = 0;
            return id;
        }

        internal void Inserir(float x, float z)
        {
            pontos.Add((x, z, grade.Inserir(x, z, pontos.Count)));
            // Crescer apenas na montagem, nunca enquanto se dirige.
            if (perto.Capacity < pontos.Count) perto.Capacity = pontos.Capacity;
            if (saidas.Capacity < pontos.Count) saidas.Capacity = pontos.Capacity;
            recalcular = true;
        }

        internal void Atualizar(float x, float z)
        {
            saidas.Clear();
            if (!float.IsFinite(x) || !float.IsFinite(z)) return;
            float dx = x - anteriorX, dz = z - anteriorZ;
            // A coroa extra de 8 m garante que nenhum pivô a menos de 48 m
            // fique fora da seleção entre dois recálculos.
            if (!recalcular && dx*dx + dz*dz < Margem*Margem) return;
            recalcular = false;
            anteriorX = x;
            anteriorZ = z;
            for (int i = 0; i < perto.Count; ++i)
            {
                int id = perto[i];
                if (!NaBusca(id)) saidas.Add(id);
            }
            perto.Clear();
            int cx = grade.Celula(x), cz = grade.Celula(z);
            for (int i = -1; i <= 1; ++i)
            for (int j = -1; j <= 1; ++j)
            for (int id = grade.Primeiro(cx+i, cz+j); id >= 0; id = pontos[id].Proximo)
                if (NaBusca(id)) perto.Add(id);
            cursor = perto.Count > 0 ? cursor % perto.Count : 0;
        }

        private bool NaBusca(int id)
        {
            var p = pontos[id];
            float dx = p.X - anteriorX, dz = p.Z - anteriorZ;
            return dx*dx + dz*dz <= Busca*Busca;
        }
    }
}
