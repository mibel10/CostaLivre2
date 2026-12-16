using System;
using System.IO;
using UnityEngine;
using CostaLivre;

internal static class Program
{
    private static int Main()
    {
        TestarDuplaRodaESkins();
        TestarPortaMalasArsenal();
        TestarOrlaGramERecompensaViral();
        TestarNoticiasDaOrla();
        TestarAtributosFisicosEMoteis();
        TestarRadioCarroForteEncontrosEClima();
        TestarMigracaoSaveLegadoLeonida();
        Console.WriteLine("LeonidaGta6Tests: TODOS OS TESTES PASSARAM.");
        return 0;
    }

    private static void Assert(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException("FALHA: " + msg);
    }

    private static void TestarDuplaRodaESkins()
    {
        var duo = CostaDuoSave.Validar(null);
        Assert(duo.activeIndex == 0 && duo.profiles[0].name == "Lúcia" && duo.profiles[1].name == "Jason",
            "Dupla deve iniciar com Lúcia e Jason.");
        Assert(duo.profiles[0].outfit != duo.profiles[1].outfit && duo.profiles[0].fashion != duo.profiles[1].fashion,
            "Cada protagonista deve ter skin própria.");

        var sys = new CostaDuoSystem();
        sys.OpenWheel(duo.activeIndex);
        Assert(sys.WheelOpen && sys.HoveredIndex == 1, "Roda deve abrir destacando o outro protagonista.");
        sys.HandleWheelInput(new Vector2(-0.8f, 0f));
        Assert(sys.HoveredIndex == 0, "Analógico/tecla esquerda deve selecionar Lúcia.");
        sys.HandleWheelInput(new Vector2(0.8f, 0f));
        Assert(sys.HoveredIndex == 1, "Analógico/tecla direita deve selecionar Jason.");

        bool applied = false;
        sys.CloseWheel(true, duo, new Vector3(10f, 0f, 20f), 90f, 88, 2, 5000, null, () => applied = true);
        Assert(sys.IsSwitching && sys.Phase == CostaDuoSystem.SwitchPhase.Ascending,
            "Troca deve iniciar animação estilo GTA V subindo.");

        float maxAltura = 0f;
        for (int i = 0; i < 30 && sys.IsSwitching; i++)
        {
            sys.TickTransitionPose(0.1f, duo, null, out Vector3 camPos, out _);
            if (camPos.y > maxAltura) maxAltura = camPos.y;
        }
        Assert(!sys.IsSwitching && applied && duo.activeIndex == 1 && maxAltura >= 110f,
            "Transição completa deve subir ao céu, aplicar perfil e ativar Jason.");
        Assert(Math.Abs(duo.profiles[0].x - 10f) < 0.01f && duo.profiles[0].pocketCash == 5000,
            "Posição e carteira de Lúcia devem ficar salvas.");
    }

    private static void TestarPortaMalasArsenal()
    {
        int owned = (1 << 0) | (1 << 1) | (1 << 3) | (1 << 5); // Pistol, Shotgun, Rifle, Knife
        int trunk = 0;
        int next = CostaTrunkSystem.SwapNextHeavy(owned, ref trunk, 1);
        Assert(next == 3 && (trunk & (1 << 1)) != 0 && (trunk & (1 << 3)) == 0,
            "Troca no porta-malas deve guardar Shotgun e liberar Rifle.");
        int back = CostaTrunkSystem.SwapNextHeavy(owned, ref trunk, next);
        Assert(back == 1 && (trunk & (1 << 3)) != 0 && (trunk & (1 << 1)) == 0,
            "Segunda troca deve alternar de volta para Shotgun.");
    }

    private static void TestarOrlaGramERecompensaViral()
    {
        var og = new CostaOrlaGram();
        var save = CostaOrlaGramSave.Validar(null);
        for (int i = 0; i < 5; i++)
            og.RegisterEvent(save, "#ViceChaos", 15, "@orla_live", "Chaos in Vice!", "Caos em Vice!");
        Assert(save.viralFame == 75 && save.bountyActive && og.Feed.Count == 5,
            "OrlaGram deve acumular fama viral, ativar bounty e limitar feed.");
        og.RegisterEvent(save, "#Pista", 0, "@orla_live", "A", "A");
        og.RegisterEvent(save, "#Porto", 0, "@cais", "B", "B");
        Assert(og.Feed.Count == 6 && og.Feed[0].Author == "@cais", "Manter as seis publicações mais recentes.");
        Assert(CostaOrlaGram.TryCollectViralBounty(save, out int reward) && reward > 900,
            "Deve permitir coletar recompensa viral.");
    }

    private static void TestarNoticiasDaOrla()
    {
        var rede = new CostaOrlaGram();
        var save = CostaOrlaGramSave.Validar(null);
        rede.AcompanharFoto(0);
        rede.AcompanharFoto(2);
        Assert(rede.Feed.Count == 0, "Sem post inventado na abertura ou desfecho sem missão.");
        rede.RegisterEvent(save, "#CostaCrime", 12, "@vizinha", "Live", "Ao vivo");
        for (int i = 0; i < 500; ++i) rede.AcompanharFoto(1);
        rede.AcompanharFoto(2);
        rede.AcompanharFoto(2);
        Assert(rede.Feed.Count == 3 && rede.Feed[0].Pt.Contains("negativo") && rede.Feed[0].En.Contains("negative"),
            "Adesão e resgate geram um post cada, com os dois idiomas.");
        rede.AcompanharFoto(0);
        rede.AcompanharFoto(1);
        rede.AcompanharFoto(3);
        Assert(rede.Feed.Count == 5 && !rede.Feed[0].Pt.Contains("Salvamos"), "Abandono não anuncia resgate.");
        var visivel = new Vector3(.5f, .5f, 4f);
        Assert(CostaOrlaGram.NoCampoDeVisao(9, visivel) && !CostaOrlaGram.NoCampoDeVisao(1600, visivel) &&
            !CostaOrlaGram.NoCampoDeVisao(9, new Vector3(.5f, .5f, -4f)) &&
            !CostaOrlaGram.NoCampoDeVisao(9, new Vector3(1.1f, .5f, 4f)), "Só notícias próximas e à vista.");
        Assert(!rede.InicioDoDesvio(false) && rede.InicioDoDesvio(true), "Início de desvio confirmado.");
        rede.PublicarDesvio();
        for (int i = 0; i < 500; ++i)
            Assert(!rede.InicioDoDesvio(true), "Não repetir batida ou mostrá-la a quem chegou depois.");
        Assert(rede.Feed.Count == 6 && rede.Feed[0].Pt.Contains("batida") && save.viralFame == 12 &&
            save.postsCount == 1 && save.lastTag == "#CostaCrime", "Notícia não muda o save nem a fama.");
        rede.ReiniciarNoticias(true);
        Assert(!rede.InicioDoDesvio(true) && rede.Feed.Count == 1 && rede.Feed[0].Author == "@vizinha",
            "Reset não republica colisão anterior nem apaga publicação viral.");
        Assert(!rede.InicioDoDesvio(false) && rede.InicioDoDesvio(true), "Novo desvio independente.");
        float ate = CostaRadio.ValidadeDoAviso(12f, 0f, true, 2, true, true);
        Assert(ate == 17f && CostaRadio.ValidadeDoAviso(13f, ate, true, 2, true, false) == ate &&
            CostaRadio.ValidadeDoAviso(17f, ate, true, 2, true, false) == 0f,
            "Boletim não renova por quadro.");
        Assert(CostaRadio.ValidadeDoAviso(13f, ate, true, 0, true, true) == 0f &&
            CostaRadio.ValidadeDoAviso(13f, ate, false, 2, true, true) == 0f &&
            CostaRadio.ValidadeDoAviso(13f, ate, true, 2, false, false) == 0f &&
            CostaRadio.ValidadeDoAviso(13f, 0f, true, 2, true, false) == 0f,
            "Sem boletim se rádio desligado, a pé, desvio encerrado ou não presenciado.");
    }

    private static void TestarAtributosFisicosEMoteis()
    {
        var stats = CostaBodyStatsSave.Validar(null);
        CostaBodyStats.AddStamina(stats, 40);
        CostaBodyStats.AddShooting(stats, 50);
        CostaBodyStats.AddDriving(stats, 30);
        CostaBodyStats.AddRespect(stats, 20);
        Assert(CostaBodyStats.StaminaMultiplier(stats) > 1.2f &&
               CostaBodyStats.RecoilMultiplier(stats) < 0.8f &&
               CostaBodyStats.GripBonus(stats) > 1.05f &&
               CostaBodyStats.PayoutMultiplier(stats) > 1.05f,
            "Todos os 4 atributos devem gerar multiplicadores reais.");
        Assert(CostaMotels.FindNearby(CostaMotels.All[0].Position) == 0,
            "Deve detectar Motel Maré Mansa na posição configurada.");
    }

    private static void TestarRadioCarroForteEncontrosEClima()
    {
        string boletim = CostaRadio.BuildLiveBulletin(3, false, 0);
        Assert(boletim.Length > 0, "Rádio deve gerar boletim de notícia ao vivo.");
        Assert(CostaArmoredTruck.RollPayout(40) > CostaArmoredTruck.RollPayout(0),
            "Respeito maior deve aumentar saque do carro-forte.");
        var enc = new CostaStreetEncounters();
        enc.Tick(50f, Vector3.zero, out string ann);
        Assert(enc.Active && !string.IsNullOrEmpty(ann), "Encontro aleatório de rua deve iniciar.");
        float seco = CostaClimaVisual.Aderencia(0f, 0f, 30f, 40f);
        float alagado = CostaClimaVisual.Aderencia(0.95f, 0.95f, 38f, 40f);
        Assert(alagado < seco, "Tempestade tropical e alagamento costeiro devem reduzir aderência.");
    }

    private static void TestarMigracaoSaveLegadoLeonida()
    {
        string dir = Path.Combine(Path.GetTempPath(), "CostaLeonidaTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "ledger.json");
            string legacyJson = "{\"version\":1,\"accounts\":[{\"key\":\"solo\",\"cash\":3000,\"personal\":500,\"business\":0,\"serial\":1,\"mods\":[0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0],\"history\":[]}]}";
            File.WriteAllText(path, legacyJson);

            var ledger = new CostaLedger(path);
            Assert(ledger.Disponivel, "Save legado deve abrir normalmente.");
            var acc = ledger.ContaSoloExistente;
            Assert(acc.duo != null && acc.bodyStats != null && acc.orlaGram != null,
                "Novos campos Leonida devem ser inicializados automaticamente.");
            Assert(ledger.ApplyLeonidaState(acc, -CostaMotels.StayPrice, 0, CostaLedger.Operation.MotelStay),
                "ApplyLeonidaState deve persistir estadia de motel.");
            Assert(acc.cash == 3000 - CostaMotels.StayPrice, "Saldo atualizado após estadia.");
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
