namespace CostaLivre
{
    // Não cria IDs de garagem: cada ficha encaixa sobre um carro comprável
    // que já existe. Ajustes usados no expositor são demonstrações locais.
    internal static class CostaCatalogoUltra
    {
        internal readonly struct Ficha
        {
            internal readonly int Indice;
            internal readonly string Nome;
            internal readonly string Estilo;
            internal readonly int Cor, Cabine, Kit;
            internal Ficha(int indice, string nome, string estilo, int cor, int cabine, int kit)
            {
                Indice = indice; Nome = nome; Estilo = estilo; Cor = cor; Cabine = cabine; Kit = kit;
            }
        }

        private static readonly Ficha[] fichas =
        {
            new(8, "Brisa Compact", "Compact", 0x79c8b2, 0, 1),
            new(9, "Atlântico Executivo", "Executive", 0x9e6949, 1, 0),
            new(6, "Solstice Voluta", "Voluta", 0x5799fb, 2, 2),
            new(7, "Mirante Vértice GT", "Vertice", 0xef614c, 3, 3),
            new(16, "Arraia Strada V12", "Arraia", 0xe7b461, 4, 3),
            new(17, "Vento Corsa", "Vento", 0xb4e1f0, 5, 1),
            new(18, "Duna Trilha", "Duna", 0xc19d67, 6, 0),
            new(24, "Brasa Popular", "Brasa", 0xf19855, 7, 1),
            new(22, "Falcão Cupê", "Falcao", 0x8d8feb, 8, 2),
            new(21, "Corvo V12", "Corvo", 0xb5d86a, 9, 3)
        };

        internal static int Total => fichas.Length;
        internal static Ficha Obter(int posicao) => fichas[posicao];
        internal static int Proximo(int atual) => (atual + 1) % Total;

        internal static bool Achar(string estilo, out Ficha ficha)
        {
            foreach (var item in fichas)
                if (item.Estilo == estilo)
                { ficha = item; return true; }
            ficha = default;
            return false;
        }

        internal static float AlturaNova(float atual, bool subir, float segundos)
        {
            const float Maxima = 1.36f;
            float passo = System.Math.Clamp(segundos, 0f, .10f) * .85f;
            return subir ? System.Math.Min(Maxima, atual + passo) : System.Math.Max(0f, atual - passo);
        }
    }
}
