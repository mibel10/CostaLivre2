using System;
using CostaLivre;

internal static class ReservaDeSalas
{
    internal static void Testar(Action<bool,string> exigir)
    {
        int descartadas = 0;
        var reserva = new CostaReservaInterior<int>(48, _ => descartadas++);
        exigir(!reserva.Guardar(7) && !reserva.Retirar(out _), "Sem orçamento não ocupar memória");
        reserva.Limitar(100);
        for (int i = 0; i < 48; i++) exigir(reserva.Guardar(i), "Reserva normal");
        exigir(!reserva.Guardar(48), "Excedente fica com a sala de origem");
        reserva.Limitar(24);
        exigir(descartadas == 24 && !reserva.Guardar(24), "No perfil leve, liberar as 24 vagas excedentes");
        for (int i = 23; i >= 0; i--) exigir(reserva.Retirar(out int n) && n == i, "Ordem de retorno");
        exigir(!reserva.Retirar(out _), "Não há duplicatas");
        bool ok = true;
        long antes = GC.GetAllocatedBytesForCurrentThread();
        for (int ciclo = 0; ciclo < 2000; ciclo++)
        {
            for (int i = 0; i < 24; i++) ok &= reserva.Guardar(i);
            for (int i = 23; i >= 0; i--) ok &= reserva.Retirar(out int n) && n == i;
        }
        long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
        exigir(ok && bytes == 0 && reserva.Quantidade == 0, "Sem alocação na circulação das vagas");
        Console.WriteLine($"Reserva de interiores: 48.000 devoluções e retiradas, {bytes} B na estrutura .NET; sem instanciar objetos Unity.");
        reserva.Guardar(1);
        reserva.Guardar(2);
        reserva.Limitar(0);
        reserva.Limitar(0);
        exigir(descartadas == 26 && reserva.Quantidade == 0 && !reserva.Guardar(3),
            "Pressão libera todas as peças uma única vez");
        reserva.Limitar(2);
        exigir(reserva.Guardar(7) && reserva.Retirar(out int nova) && nova == 7,
            "Recuperação sem referência ao lote anterior");
    }
}
