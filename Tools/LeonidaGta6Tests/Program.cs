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
        TestarRadioDoDesfechoDaCampanha();
        TestarMigracaoSaveLegadoLeonida();
        TestarTransacoesSolo();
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

        var anterior = duo;
        sys.CloseWheel(true, duo, new Vector3(10f, 0f, 20f), 90f, 88, 2, null, _ => false);
        for (int i = 0; i < 30 && sys.IsSwitching; i++)
            sys.TickTransitionPose(.1f, duo, null, out _, out _);
        Assert(!sys.IsSwitching && duo.activeIndex == 0 && duo.profiles[0].x != 10f,
            "Gravação recusada não publica a troca nem altera o perfil original.");
        sys.OpenWheel(duo.activeIndex);
        bool applied = false;
        sys.CloseWheel(true, duo, new Vector3(10f, 0f, 20f), 90f, 88, 2, null, candidato =>
        {
            duo = candidato;
            return applied = true;
        });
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
        Assert(Math.Abs(duo.profiles[0].x - 10f) < 0.01f && anterior.activeIndex == 0 && anterior.profiles[0].x != 10f,
            "Posição de Lúcia é publicada na cópia aceita, sem alterar o snapshot anterior.");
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
        Assert(!enc.TryResolve(enc.ActivePoint, 51f, _ => false, out int recusado, out _, out string aviso) &&
            recusado == 0 && aviso == null && enc.Active, "Banco ocupado não consome o encontro nem anuncia prêmio.");
        enc.Tick(130f, Vector3.zero, out _);
        Assert(enc.Active && enc.TryResolve(Vector3.zero, 130f, _ => true, out int pago, out int fama, out aviso) &&
            pago > 0 && fama == 8 && aviso?.Length > 0 && !enc.Active,
            "Encontro alcançado não expira com o prêmio pendente e confirma uma vez, mesmo após sair.");
        Assert(!enc.TryResolve(enc.ActivePoint, 131f, _ => true, out _, out _, out _), "Prêmio não se repete.");
        float seco = CostaClimaVisual.Aderencia(0f, 0f, 30f, 40f);
        float alagado = CostaClimaVisual.Aderencia(0.95f, 0.95f, 38f, 40f);
        Assert(alagado < seco, "Tempestade tropical e alagamento costeiro devem reduzir aderência.");
    }

    private static void TestarRadioDoDesfechoDaCampanha()
    {
        var campanhaEmCurso = new CostaCampaign.Progress { node = "cl2_16", decisions = new[] { "cl2_publicar" } };
        string confirmado = CostaCampaignConsequences.FinalConfirmado(campanhaEmCurso);
        Assert(!CostaRadio.PodeAnunciarDesfecho(confirmado, null, 0, false),
            "Escolha ainda não confirmada não é notícia.");
        var finais = new[] { "cl2_liberdade", "cl2_imperio", "cl2_queda" };
        var manchetes = new System.Collections.Generic.HashSet<string>();
        foreach (string final in finais)
        {
            confirmado = CostaCampaignConsequences.FinalConfirmado(new CostaCampaign.Progress { node = final });
            string manchete = CostaRadio.BoletimDoDesfecho(confirmado);
            Assert(manchete.Length > 0 && manchetes.Add(manchete), "Cada final tem manchete própria.");
            Assert(CostaRadio.PodeAnunciarDesfecho(confirmado, null, 0, false), "Final confirmado anuncia na volta.");
            Assert(!CostaRadio.PodeAnunciarDesfecho(confirmado, confirmado, 0, false),
                "O mesmo final não repete no mesmo passeio.");
            Assert(!CostaRadio.PodeAnunciarDesfecho(confirmado, null, 1, false) &&
                   !CostaRadio.PodeAnunciarDesfecho(confirmado, null, 0, true),
                "Perseguição e temporal têm prioridade.");
        }
        confirmado = CostaCampaignConsequences.FinalConfirmado(new CostaCampaign.Progress
        {
            node = "calado_epilogo_orla", decisions = new[] { "cl2_publicar", "cl2_assumir" }
        });
        Assert(CostaRadio.BoletimDoDesfecho(confirmado).Length == 0, "Histórico contraditório não vira manchete.");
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
            Assert(ledger.ApplyCoastalState(acc, -CostaMotels.StayPrice, 0, CostaLedger.Operation.MotelStay),
                "ApplyCoastalState deve persistir estadia de motel.");
            Assert(acc.cash == 3000 - CostaMotels.StayPrice, "Saldo atualizado após estadia.");
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    private static void TestarTransacoesSolo()
    {
        var pasta = Directory.CreateTempSubdirectory("cl2-solo-audit-");
        try
        {
            string selecao = Path.Combine(pasta.FullName, "slot");
            Assert(CostaSlots.LerSelecionado(new CostaArquivoTransacional(selecao)) == (0, false, false),
                "Primeira abertura sem seletor é normal.");
            Assert(new CostaArquivoTransacional(selecao).Gravar(new byte[] { 2 }) &&
                CostaSlots.LerSelecionado(new CostaArquivoTransacional(selecao)) == (2, false, false),
                "Seletor válido preserva o slot escolhido.");
            File.WriteAllBytes(selecao + ".0", new byte[] { 1, 2 });
            File.WriteAllBytes(selecao + ".1", new byte[] { 1, 2 });
            Assert(CostaSlots.LerSelecionado(new CostaArquivoTransacional(selecao)) == (0, true, true),
                "Duas gerações corrompidas exigem escolha, não abertura silenciosa do Espaço 1.");
            Assert(CostaSlots.RecuperarSelecao(new CostaArquivoTransacional(selecao), 2) &&
                CostaSlots.LerSelecionado(new CostaArquivoTransacional(selecao)) == (2, false, false) &&
                !CostaSlots.RecuperarSelecao(new CostaArquivoTransacional(selecao), 0),
                "A escolha explícita restaura apenas o seletor corrompido e não troca um slot válido.");

            string path = Path.Combine(pasta.FullName, "ledger");
            bool falha = false;
            var store = new CostaArquivoTransacional(path);
            using var liberar = new System.Threading.ManualResetEventSlim(true);
            var ledger = new CostaLedger(path, bytes => liberar.Wait(TimeSpan.FromSeconds(5)) && !falha && store.Gravar(bytes));
            var conta = ledger.Get("solo", 5000);
            Assert(conta.duo.profiles[1].initialized && conta.empire != null && conta.crew != null &&
                conta.bodyStats != null && conta.orlaGram != null, "Slot novo tem defaults Leonida antes de reabrir.");
            const int veiculo = CostaVehicle.FlechaIndex;
            var preparo = new CostaCondicaoVeicular.Estado { desgaste = .2f };
            var maisRodado = new CostaCondicaoVeicular.Estado { desgaste = .35f };
            ledger.RegistrarCondicaoVeicular(conta, veiculo, preparo);
            liberar.Reset();
            Assert(ledger.IniciarGravacaoDeRodagem() && ledger.GravacaoOcupada, "Rodagem envia I/O ao worker.");
            Assert(!ledger.SaveTerritoryState(conta, 1, bonus: 700) && conta.cash == 5000,
                "Durante I/O, nenhuma parte do prêmio é publicada.");
            ledger.RegistrarCondicaoVeicular(conta, veiculo, maisRodado);
            liberar.Set();
            ledger.FinishBank(wait: true);
            Assert(ledger.GravarCondicaoVeicular() &&
                CostaLedger.EstadoDaFrota(new CostaLedger(path).Get("solo"), veiculo).Nivel() == maisRodado.Nivel(),
                "Rodagem extra no worker não é marcada gravada prematuramente.");

            var dupla = conta.duo.Copiar();
            dupla.activeIndex = 1;
            var livre = new CostaCheckpoint { node = CostaCheckpoint.Livre, health = 42, healthMaximum = 100, daylight = 100d };
            conta.retomadaLivre = livre;
            int caixa = conta.cash;
            falha = true;
            Assert(!ledger.SaveTerritoryState(conta, 1, 15, 700) &&
                conta.territoryMask == 0 && conta.territoryVault == 0 && conta.cash == caixa,
                "Falha de disco reverte território, cofre e bônus juntos.");
            Assert(!ledger.SalvarTrocaDeProtagonista(conta, dupla) && conta.duo.activeIndex == 0 &&
                conta.cash == caixa, "Troca falha sem publicar personagem ou saldo.");
            Assert(!ledger.RegistrarEstadia(conta, 1, CostaMotels.StayPrice, 100, 1f, 22000d) &&
                conta.motelsMask == 0 && ReferenceEquals(conta.retomadaLivre, livre) && conta.cash == caixa,
                "Falha de disco não cobra motel nem marca visita ou vida.");
            Assert(!ledger.AplicarPortaMalas(conta, 1 << 1) && conta.trunkMask == 0,
                "Falha de disco não troca itens guardados no porta-malas.");
            falha = false;
            Assert(ledger.SaveTerritoryState(conta, 1, 15, 700) &&
                conta.territoryMask == 1 && conta.territoryVault == 15 && conta.cash == caixa + 700,
                "Território, cofre e bônus são publicados juntos.");
            Assert(ledger.SalvarTrocaDeProtagonista(conta, dupla) && conta.duo.activeIndex == 1 &&
                conta.duo.profiles[0].pocketCash == caixa + 700 && conta.cash == conta.duo.profiles[1].pocketCash,
                "Troca salva a bolsa anterior e usa a carteira de destino.");
            Assert(ledger.RegistrarEstadia(conta, 1, CostaMotels.StayPrice, 100, 1f, 22000d),
                "Motel grava débito, visita, hora e vida no mesmo save.");
            var salvo = new CostaLedger(path).Get("solo");
            Assert(salvo.duo.activeIndex == 1 && salvo.territoryMask == 1 && salvo.territoryVault == 15 &&
                salvo.motelsMask == 2 && salvo.retomadaLivre.health == 100 && salvo.retomadaLivre.daylight == 22000d &&
                salvo.cash == salvo.duo.profiles[1].pocketCash - CostaMotels.StayPrice,
                "Reabrir o save lê todos os estados confirmados.");
            salvo.empire.ownedMask = 1;
            salvo.empire.dirtyStock[0] = 100;
            Assert(!CostaEmpireSystem.TentarGravarCiclo(salvo.empire, false, (_, _) => false,
                out var proposta, out int ganho, out _) && ganho == 0 && saldoOriginal(proposta),
                "Império com gravação recusada não consome o estoque.");
            Assert(CostaEmpireSystem.TentarGravarCiclo(salvo.empire, false,
                (copia, valor) => copia.dirtyStock[0] < 100 && valor > 0,
                out proposta, out ganho, out _) && ganho > 0 && proposta.dirtyStock[0] < 100 &&
                saldoOriginal(salvo.empire),
                "Império repete proposta preservada até confirmar o crédito.");

            bool saldoOriginal(CostaEmpireSave estado) => ReferenceEquals(estado, salvo.empire) && estado.dirtyStock[0] == 100;
        }
        finally { pasta.Delete(recursive: true); }
    }
}
