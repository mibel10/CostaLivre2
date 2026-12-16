using System;
using System.Threading;
using Grade = CostaLivre.CostaRegioesExternas;

internal static class IndiceCompacto
{
    internal static void Testar(Action<bool, string> exigir)
    {
        // Índice maior do que a cena efetiva: raízes removidas na indexação
        // não viram lotes-fantasma. Misture setores e empates de prioridade.
        const int n = 4096;
        static Grade Criar()
        {
            var grade = new Grade(n + 47);
            for (int i = 0; i < n; i++)
                grade.Adicionar(i % 48, i % 2 == 0 ? -12f : 12f, 0f, 1f, 100L + i);
            return grade;
        }
        var plano = new Grade.Plano();
        var perto = new Grade.Janela(new(0, 0, 0, 0, 80), default, false);
        var longe = new Grade.Janela(new(0, 400, 0, 400, 80), default, false);
        void Consultar(Grade grade, Grade.Janela janela, float hora)
        {
            plano.Iniciar(grade, janela, hora, 8192);
            exigir(SpinWait.SpinUntil(() => plano.Pronto, 5000) && plano.Confirmar(grade),
                "Uma consulta no índice fechado deve terminar");
        }

        Consultar(new Grade(0), perto, 0f);
        exigir(plano.Entradas == 0 && plano.Saidas == 0, "Cena vazia");
        var parcial = new Grade(3);
        parcial.Adicionar(0, 0, 0, float.NaN, 100);
        parcial.Adicionar(0, 0, 0, 1, 100);
        parcial.Adicionar(0, 0, 0, 1, 100);
        parcial.Montou(1, 0f);
        Consultar(parcial, perto, 5f);
        exigir(plano.Saidas == 0 && plano.Entradas == 1 && plano.ProximaEntrada() == 2,
            "Raio inválido num setor ocupado não descarta vizinhos válidos");
        Criar();
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        var mundo = Criar();
        long alocados = GC.GetAllocatedBytesForCurrentThread() - inicio;
        Console.WriteLine($"Índice externo: {n} lotes, {mundo.Quantidade} setores, {alocados} B alocados na construção (.NET).");
        exigir(mundo.Quantidade == 48 && alocados < 48 * n, "Sem listas expansíveis por setor nem tabela de ocupação por lote");
        Consultar(mundo, perto, 0f);
        exigir(plano.Entradas == n && plano.Saidas == 0, "Só os lotes efetivos entram");
        bool recusou = false;
        try { mundo.Adicionar(0, 0, 0, 1, 100); }
        catch (InvalidOperationException) { recusou = true; }
        exigir(recusou, "Não reabrir o índice enquanto o worker puder consultá-lo");
        for (int i = 0; i < n; i++)
        {
            exigir(plano.ProximaEntrada() == i, "Empate: preservar ID original após compactação");
            mundo.Montou(i, 0f);
        }
        Consultar(mundo, longe, Grade.Retencao);
        exigir(plano.Saidas == n, "Manter ocupação e retenção das peças de cada setor");
        for (int i = 0; i < n; i++)
        {
            exigir(plano.ProximaSaida() == i, "Ordem de saída após compactação");
            mundo.Soltou(i);
        }
        Consultar(mundo, longe, 4f);
        exigir(plano.SetoresVisitados == 0 && plano.Saidas == 0, "Todos os setores distantes voltaram a ficar vazios");
    }
}
