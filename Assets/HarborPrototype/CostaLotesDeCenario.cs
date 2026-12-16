using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // A montagem intercala muitas combinações de material, célula e passe.
    // Encadear por ordem de chegada evita uma List e a folga de CombineInstance
    // por combinação, sem reordenar as fontes de cada malha.
    internal sealed class CostaLotesDeCenario
    {
        internal const int MaximoEstatico = 24;
        private const int Pagina = 512;

        internal sealed class Grupo
        {
            internal int Primeiro = -1, Ultimo = -1, Quantidade;
        }

        private struct Peca
        {
            internal Matrix4x4 Local;
            internal Mesh Forma;
            internal MeshRenderer Original;
            internal int Proxima;
        }

        private readonly List<Peca[]> paginas = new();
        private readonly CombineInstance[][] temporarios = new CombineInstance[MaximoEstatico + 1][];
        private int quantidade;

        private ref Peca Em(int i) => ref paginas[i / Pagina][i % Pagina];
        internal MeshRenderer Original(int i) => Em(i).Original;
        internal int Proxima(int i) => Em(i).Proxima;

        internal void Adicionar(Grupo grupo, Mesh forma, Matrix4x4 local, MeshRenderer original)
        {
            int i = quantidade++;
            if (i % Pagina == 0) paginas.Add(new Peca[Pagina]);
            Em(i) = new Peca { Local = local, Forma = forma, Original = original, Proxima = -1 };
            if (grupo.Ultimo < 0) grupo.Primeiro = i;
            else Em(grupo.Ultimo).Proxima = i;
            grupo.Ultimo = i;
            ++grupo.Quantidade;
        }

        // O streaming retém as fontes. Só o CombineMeshes síncrono pode
        // reaproveitar o vetor anterior; o tamanho é sempre o da fatia exata.
        internal CombineInstance[] Reunir(ref int i, int tamanho, in Matrix4x4 paraCelula,
            bool reter, out long vertices)
        {
            var fontes = reter ? new CombineInstance[tamanho] :
                (temporarios[tamanho] ??= new CombineInstance[tamanho]);
            vertices = 0;
            for (int j = 0; j < tamanho; j++)
            {
                ref var p = ref Em(i);
                fontes[j] = new CombineInstance { mesh = p.Forma, transform = paraCelula * p.Local };
                if (!reter) vertices += p.Forma.vertexCount;
                i = p.Proxima;
            }
            return fontes;
        }
    }
}
