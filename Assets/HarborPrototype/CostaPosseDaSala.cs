using System;
using System.Threading;
using System.Threading.Tasks;

namespace CostaLivre
{
    // A prova pertence ao transporte que concluiu o ingresso. Uma tarefa de
    // outra sala, mesmo concluída mais tarde, não altera a eleição atual.
    internal sealed class CostaPosseDaSala
    {
        private readonly Uri relay;
        private readonly string sala;
        private string prova;

        internal CostaPosseDaSala(Uri relay, string sala, string prova)
        {
            this.relay = relay;
            this.sala = sala;
            this.prova = prova;
        }

        internal string Tomar(Uri destino, string codigo) =>
            relay != null && relay.Equals(destino) && !string.IsNullOrEmpty(sala) &&
            string.Equals(sala, codigo, StringComparison.Ordinal)
                ? Interlocked.Exchange(ref prova, null) : null;

        // O SDK pode terminar a criação no intervalo entre dois ticks.
        // Quem desiste da tarefa ainda é dono de qualquer sala que ela entregar.
        internal static async Task LiberarPendente<T>(Task<T> tarefa, Func<T, Task> liberar) where T : class
        {
            T recurso;
            try { recurso = await tarefa; }
            catch (Exception) { return; } // A tela já foi fechada; observe cancelamento ou falha tardia.
            if (recurso != null)
                await liberar(recurso);
        }
    }
}
