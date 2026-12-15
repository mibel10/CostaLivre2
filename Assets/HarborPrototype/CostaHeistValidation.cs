#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using static CostaLivre.CostaHeistPlan;

namespace CostaLivre
{
    // Opt-in: não executa ao importar/abrir a cena. Sem alterar o perfil pessoal.
    public static class CostaHeistValidation
    {
        public static void Run()
        {
            string root = Path.Combine(Path.GetTempPath(), "costa-heist-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                string path = Path.Combine(root, "ledger");
                var storage = new CostaArquivoTransacional(path);
                storage.Ler(bytes => bytes);
                bool fail = false;
                var ledger = new CostaLedger(path, bytes => !fail && storage.Gravar(bytes));
                var a = ledger.Get("a"); var b = ledger.Get("b");
                var run = CostaHeistRun.Criar("test-host", false, 0, new[] { "a", "b" }, new[] { "A", "B" });
                Require(ledger.SalvarAssalto(run), "initial durable plan");
                var changed = run.Copiar(); changed.Agir("a", 0, Acao.Pronto, 0, 1000);
                fail = true;
                Require(!ledger.SalvarAssalto(changed, 0) && ledger.Assalto(run.id).revisao == 0, "fault rolls back revision");
                fail = false;
                Require(ledger.SalvarAssalto(changed, 0), "retry same revision"); run = changed;
                void Act(string who, Acao acao, int value = 0)
                {
                    var next = run.Copiar();
                    Require(next.Agir(who, run.revisao, acao, value, 1000) && ledger.SalvarAssalto(next, run.revisao), "action persisted " + acao);
                    run = next;
                }
                Act("b", Acao.Pronto); Act("a", Acao.Iniciar);
                Act("a", Acao.Objetivo, 0); Act("b", Acao.Objetivo, 1);
                Act("a", Acao.Objetivo, 0); Act("b", Acao.Objetivo, 1);
                Act("a", Acao.Extrair); Act("b", Acao.Extrair);
                fail = true;
                Require(!ledger.ResolverAssalto(run.id) && ledger.Assalto(run.id).fase == Fase.PagamentoPendente, "failed result not removed");
                fail = false;
                Require(ledger.ResolverAssalto(run.id), "result and rights saved");
                a.cash = CostaLedger.Limit; // White-box: força saldo cheio antes de pagar.
                ledger.PagarRecebiveis();
                Require(ledger.Recebivel("a") > 0 && ledger.Recebivel("b") == 0, "full wallet keeps entitlement");
                int before = b.cash;
                Require(ledger.ResolverAssalto(run.id), "result retry idempotent"); ledger.PagarRecebiveis();
                Require(b.cash == before && b.heists.concluidos == 1, "beneficiary credited once");
                var loaded = new CostaLedger(path);
                Require(loaded.Assalto(run.id).fase == Fase.Concluido && loaded.Recebivel("a") > 0 && loaded.Get("b").cash == before,
                    "reload keeps receipts and unpaid rights");
                Require(ledger.RecolherSaque(b, 0), "sale inventory saved");
                int serial = b.serial + 1;
                var bonus = new[] { new CostaHeistReceipt { run = "vitrine-test", beneficiario = "b", valor = 400 } };
                fail = true;
                Require(!ledger.VenderSaque(b, 1, serial, false, bonus) && b.cash == before &&
                    b.networkBag[1] == 2 && b.serial < serial, "sale fault cannot consume or partially pay");
                fail = false;
                Require(ledger.VenderSaque(b, 1, serial, false, bonus) && b.networkBag[1] == 1 &&
                    !ledger.VenderSaque(b, 1, serial, false, bonus) && b.networkBag[1] == 1, "sale retry once");
                Debug.Log("COSTA HEIST checks passed: revision rollback, durable pending result, receipt replay, full-wallet entitlement and reload.");
            }
            finally { Directory.Delete(root, true); }
        }

        private static void Require(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException("COSTA HEIST CHECK FAILED: " + reason);
        }
    }
}
#endif
