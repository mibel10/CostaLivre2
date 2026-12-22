using System;
using System.IO;
using UnityEngine;
using CostaLivre;

internal static class Program
{
    private static int Main()
    {
        TestarAlinhamentoFrotaEMods();
        TestarBuildExtras();
        TestarChopShop();
        TestarImperioELavagem();
        TestarComparsas();
        TestarMigracaoETransacoesLedger();
        Console.WriteLine("ViceSystemsTests: TODOS OS TESTES PASSARAM.");
        return 0;
    }

    private static void Assert(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException("FALHA: " + msg);
    }

    private static void TestarAlinhamentoFrotaEMods()
    {
        // O carro da prisão fica fora do livro, tanto com 20 vagas legadas como no catálogo atual.
        foreach (int vagas in new[] { 20, CostaVehicle.GarageSize })
        {
            long[] mods = new long[vagas];
            int[] extras = new int[vagas];
            int totalCars = CostaVehicle.GarageSize + 1;
            int limite = Math.Min(totalCars, Math.Min(CostaVehicle.GarageSize, mods.Length));
            Assert(limite == vagas && totalCars > limite, "Veículo sem vaga não recebe tunagem.");
            for (int i = 0; i < limite; i++)
            {
                mods[i] = i + 1;
                extras[i] = CostaBuildExtras.SetArmor(0, 1);
            }
            Assert(mods[vagas - 1] == vagas && extras[vagas - 1] != 0,
                "Último carro da garagem configurado corretamente.");
        }
    }

    private static void TestarBuildExtras()
    {
        int e = 0;
        e = CostaBuildExtras.SetArmor(e, 3);
        Assert(CostaBuildExtras.GetArmor(e) == 3, "Armor deve ser 3.");
        Assert(Math.Abs(CostaBuildExtras.DamageMultiplier(e) - 0.35f) < 0.001f, "Multiplicador de dano nível 3 deve ser 0.35.");
        e = CostaBuildExtras.SetBulletproofTires(e, true);
        Assert(CostaBuildExtras.HasBulletproofTires(e), "Pneus blindados devem estar ativos.");
        e = CostaBuildExtras.SetPlateHeat(e, 4);
        Assert(CostaBuildExtras.GetPlateHeat(e) == 4, "PlateHeat deve ser 4.");
        string p1 = CostaBuildExtras.GetPlateCode(e, 0);
        int e2 = CostaBuildExtras.ResprayAndSwapPlate(e, 512);
        Assert(CostaBuildExtras.GetPlateHeat(e2) == 0, "Pay'n'Spray deve zerar calor da placa.");
        Assert(CostaBuildExtras.GetArmor(e2) == 3 && CostaBuildExtras.HasBulletproofTires(e2), "Pay'n'Spray deve preservar blindagem e pneus.");
        Assert(CostaBuildExtras.GetPlateCode(e2, 0) != p1, "Pay'n'Spray deve trocar o código da placa.");
        Assert(CostaBuildExtras.PricePayNSpray(4, true, true) < CostaBuildExtras.PricePayNSpray(4, true, false), "Hacker deve reduzir preço do Pay'n'Spray.");
    }

    private static void TestarChopShop()
    {
        var orders = new CostaChopShop.Order[3];
        CostaChopShop.GetDailyOrders(20000, orders);
        Assert(orders[0].Style != orders[1].Style && orders[1].Style != orders[2].Style && orders[0].Style != orders[2].Style,
            "Os 3 pedidos diários do Desmanche devem ser distintos.");
        int slot = CostaChopShop.FindOrderSlot(20000, 0, orders[1].Style);
        Assert(slot == 1, "Deve localizar o slot correto do pedido.");
        int pagoIntacto = CostaChopShop.EvaluatePayout(orders[1].BasePayout, Vector2.zero, hasChopEmpire: true);
        int pagoBatido = CostaChopShop.EvaluatePayout(orders[1].BasePayout, Vector2.one, hasChopEmpire: false);
        Assert(pagoIntacto > pagoBatido, "Carro intacto com esquema deve pagar mais que batido.");
    }

    private static void TestarImperioELavagem()
    {
        var imp = new CostaEmpireSave();
        Assert(CostaEmpireSystem.TryBuyScheme(imp, 1, 25000, out int cost) && cost == 22000, "Deve comprar Boate Rosa Nights.");
        Assert(CostaEmpireSystem.TryUpgradeScheme(imp, 1, 2, 20000, out int upCost) && upCost > 0, "Deve evoluir lavanderia.");
        int dep = CostaEmpireSystem.DepositDirtyToScheme(imp, 1, 3000, 5000);
        Assert(dep == 3000 && imp.dirtyStock[1] == 3000, "Deve depositar dinheiro sujo no esquema.");
        CostaEmpireSystem.TickCycle(imp, hasHacker: true, out int cleanGain, out _);
        Assert(cleanGain > 0 && imp.dirtyStock[1] < 3000, "Ciclo deve lavar dinheiro sujo para limpo.");
        CostaEmpireSystem.ResolveRaid(imp, 1, defended: true, out int bonus);
        Assert(bonus > 0 && imp.heat == 0, "Defender raid deve zerar calor e dar bônus.");
    }

    private static void TestarComparsas()
    {
        var crew = CostaCrewSave.Validar(null);
        Assert(CostaCrewSystem.TryHire(crew, 1, 5000, out int c1) && c1 == 3000, "Deve contratar Atirador.");
        Assert(CostaCrewSystem.TryHire(crew, 2, 5000, out int c2) && c2 == 3500, "Deve contratar Hacker.");
        Assert(CostaCrewSystem.HasActiveRole(crew, CostaCrewSystem.RoleHacker), "Hacker deve estar ativo.");
        Assert(CostaCrewSystem.CutPercent(crew) == 10, "Dois comparsas nível 1 devem somar 10% de corte.");
        bool subiu = CostaCrewSystem.GrantXp(crew, 120);
        Assert(subiu && crew.members[1].level == 2, "XP deve subir nível dos comparsas ativos.");

        // Desativar o primeiro comparsa deixa uma lacuna, não desloca o segundo.
        Assert(CostaCrewSystem.ToggleActive(crew, 1) && crew.activeSlot0 == -1 && crew.activeSlot1 == 2,
            "Mantém o segundo comparsa no próprio assento.");
        var hacker = crew.members[2];
        hacker.level = 4;
        hacker.xp = 399;
        hacker.loyalty = 98;
        Assert(CostaCrewSystem.GrantXp(crew, 2) && hacker.level == 5 && hacker.xp == 1 && hacker.loyalty == 100 &&
            crew.members[1].level == 2 && crew.members[1].xp == 20, "XP preserva excedente e respeita inativos e teto.");
        for (int i = 0; i < 64; i++) CostaCrewSystem.GrantXp(crew, 1);
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 8192; i++) CostaCrewSystem.GrantXp(crew, 1);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
        Assert(hacker.level == 5 && hacker.xp == 1 && bytes == 0,
            $"Conceder XP não deve recriar a lista de comparsas ({bytes} B).");
    }

    private static void TestarMigracaoETransacoesLedger()
    {
        string dir = Path.Combine(Path.GetTempPath(), "CostaViceTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "ledger.json");
            // Save legado mínimo sem dirtyCash, vehicleExtras, empire ou crew
            string legacyJson = "{\"version\":1,\"accounts\":[{\"key\":\"solo\",\"cash\":5000,\"personal\":1000,\"business\":0,\"serial\":1,\"mods\":[0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0],\"history\":[]}]}";
            File.WriteAllText(path, legacyJson);

            var ledger = new CostaLedger(path);
            Assert(ledger.Disponivel, "Save legado sem novos campos deve abrir normalmente.");
            var acc = ledger.ContaSoloExistente;
            Assert(acc != null && acc.cash == 5000 && acc.dirtyCash == 0, "Saldo legado preservado e dirtyCash = 0.");
            Assert(acc.vehicleExtras != null && acc.vehicleExtras.Length == CostaVehicle.GarageSize, "vehicleExtras inicializado.");
            Assert(acc.empire != null && acc.crew != null, "empire e crew inicializados na migração.");

            Assert(ledger.ApplyDirty(acc, 2500, CostaLedger.Operation.DirtyGain, chopDay: 20000, chopMask: 1),
                "ApplyDirty deve gravar dinheiro sujo.");
            int nextExtra = CostaBuildExtras.SetArmor(0, 2);
            Assert(ledger.ApplyExtraWorkshop(acc, 0, nextExtra, 500, nextBuild: 12345L),
                "ApplyExtraWorkshop atômico deve gravar extras e build.");
            Assert(acc.cash == 4500 && acc.vehicleExtras[0] == nextExtra && acc.mods[0] == 12345L,
                "Valores em memória e disco consistentes após Pay'n'Spray atômico.");
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
