using System;

namespace CostaLivre
{
    // Reserva por cena; só a thread da apresentação toca as peças.
    // Uma vaga devolvida não mantém referência depois de sair da reserva.
    internal sealed class CostaReservaInterior<T>
    {
        private readonly T[] livres;
        private readonly Action<T> soltar;
        private int capacidade;
        internal int Quantidade { get; private set; }

        internal CostaReservaInterior(int maximo, Action<T> soltar)
        {
            livres = new T[maximo];
            this.soltar = soltar;
        }

        internal void Limitar(int limite)
        {
            capacidade = Math.Min(livres.Length, Math.Max(0, limite));
            while (Quantidade > capacidade && Retirar(out T excedente)) soltar(excedente);
        }

        // Se não couber, a peça permanece na raiz do andar que a Unity destruirá.
        internal bool Guardar(T item)
        {
            if (Quantidade >= capacidade) return false;
            livres[Quantidade++] = item;
            return true;
        }

        internal bool Retirar(out T item)
        {
            if (Quantidade == 0)
            {
                item = default;
                return false;
            }
            item = livres[--Quantidade];
            livres[Quantidade] = default;
            return true;
        }
    }
}
