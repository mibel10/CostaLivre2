using System;

namespace CostaLivre
{
    // Regra de mercado somente para o solo; não participa do protocolo multiplayer
    // nem substitui o débito transacional feito pelo livro de contas.
    internal struct CostaOfertaLocal
    {
        internal int Estoque, Procura, UltimoPeriodo;

        internal static int Capacidade(int categoria) => categoria switch { 1 => 20, 2 => 9, _ => 42 };
        internal static int Reposicao(int categoria) => categoria switch { 1 => 3, 2 => 1, _ => 8 };
        internal static int Periodo(long segundos) => (int)Math.Clamp(segundos / 900L, 0L, int.MaxValue);

        internal static CostaOfertaLocal Ler(int valor, int periodoSalvo, int agora, int categoria)
        {
            int capacidade = Capacidade(categoria);
            int estoque = valor & 255, procura = (valor >> 8) & 255;
            if (valor < 0 || valor > 65535 || estoque > capacidade || procura > capacidade || periodoSalvo < 0)
                return new CostaOfertaLocal { Estoque = capacidade, UltimoPeriodo = agora };
            var estado = new CostaOfertaLocal { Estoque = estoque, Procura = procura, UltimoPeriodo = periodoSalvo };
            estado.Repor(agora, categoria);
            return estado;
        }

        internal int Valor => Estoque | (Procura << 8);

        internal bool Repor(int agora, int categoria)
        {
            if (agora <= UltimoPeriodo)
                return false;
            int n = Math.Min(12, agora - UltimoPeriodo);
            int capacidade = Capacidade(categoria);
            int reposicao = Reposicao(categoria);
            Estoque = Math.Min(capacidade, Estoque + n * reposicao);
            Procura = Math.Max(0, Procura - n * reposicao);
            UltimoPeriodo = agora;
            return true;
        }

        internal void Vender(int categoria)
        {
            Estoque = Math.Max(0, Estoque - 1);
            Procura = Math.Min(Capacidade(categoria), Procura + 2);
        }

        // O último item não fecha uma loja nem trava uma missão. A escassez
        // sobe a cotação; pedidos extras são atendidos sem dívida de estoque.
        internal float Fator(int categoria)
        {
            float capacidade = Capacidade(categoria);
            return Math.Clamp(.98f + .10f * (1f - Estoque / capacidade) + .07f * (Procura / capacidade), .98f, 1.15f);
        }
    }
}
