using System;

namespace CostaLivre
{
    internal static partial class CostaRacha
    {
        [Serializable]
        internal sealed class Recordes
        {
            public int n, d, a, v;
            internal int Ler(int id) => id switch { 0 => n, 1 => d, 2 => a, 3 => v, _ => 0 };
            internal Recordes Com(int id, int valor) => new()
            {
                n = id == 0 ? valor : n, d = id == 1 ? valor : d,
                a = id == 2 ? valor : a, v = id == 3 ? valor : v
            };
        }

    }
}
