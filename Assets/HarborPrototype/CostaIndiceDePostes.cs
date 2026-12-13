using System;
using System.Collections.Generic;

namespace CostaLivre
{
    // As células têm o mesmo lado do alcance. Uma rua precisa consultar
    // no máximo nove células, inclusive ao cruzar o zero ou sair de uma ponte.
    internal sealed class CostaIndiceDePostes
    {
        internal const float Alcance = 66f;
        private readonly Dictionary<(int, int), int> cabeca = new();
        private readonly List<Poste> postes = new();
        internal int Consultados { get; private set; }

        private struct Poste
        {
            internal int Proximo, Grupo;
            internal float X, Y, Z;
            internal bool Aceso;
        }

        internal struct Amostra
        {
            internal int Id, Grupo;
            internal float X, Y, Z, Distancia2;
        }

        private static int Celula(float x) => (int)MathF.Floor(x / Alcance);

        internal int Inserir(float x, float y, float z, int grupo)
        {
            var chave = (Celula(x), Celula(z));
            int id = postes.Count;
            postes.Add(new Poste { X=x, Y=y, Z=z, Grupo=grupo, Aceso=true,
                Proximo=cabeca.TryGetValue(chave, out int anterior) ? anterior : -1 });
            cabeca[chave] = id;
            return id;
        }

        internal bool Alimentar(int id, bool ligado)
        {
            if ((uint)id >= (uint)postes.Count) return false;
            var p = postes[id];
            if (p.Aceso == ligado) return false;
            p.Aceso = ligado;
            postes[id] = p;
            return true;
        }

        internal int Selecionar(float x, float y, float z, float[] brilho, int limite, Amostra[] destino)
        {
            Consultados = 0;
            if (limite <= 0 || !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z)) return 0;
            limite = Math.Min(limite, destino.Length);
            if (limite == 0) return 0;
            int cx = Celula(x), cz = Celula(z), n = 0;
            for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                if (!cabeca.TryGetValue((cx+i, cz+j), out int id)) continue;
                while (id >= 0)
                {
                    int atual = id;
                    var p = postes[id];
                    id = p.Proximo;
                    ++Consultados;
                    if (!p.Aceso || (uint)p.Grupo >= (uint)brilho.Length || !(brilho[p.Grupo] > .001f)) continue;
                    float dx = p.X-x, dy = p.Y-y, dz = p.Z-z;
                    float d = dx*dx + dy*dy + dz*dz;
                    if (!(d <= Alcance*Alcance)) continue;
                    // Mesma precedência da inserção original para postes simétricos.
                    int pos = n;
                    while (pos > 0)
                    {
                        ref var a = ref destino[pos-1];
                        if (a.Distancia2 < d || a.Distancia2 == d && a.Id < atual) break;
                        if (pos < limite) destino[pos] = a;
                        --pos;
                    }
                    if (pos >= limite) continue;
                    destino[pos] = new Amostra { Id=atual, Grupo=p.Grupo, X=p.X, Y=p.Y, Z=p.Z, Distancia2=d };
                    if (n < limite) ++n;
                }
            }
            return n;
        }
    }
}
