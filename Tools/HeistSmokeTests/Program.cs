using CostaLivre;
using static CostaLivre.CostaHeistPlan;

static void Check(bool value, string why) { if (!value) throw new InvalidOperationException(why); }
static CostaHeistRun Team(bool solo = false) => CostaHeistRun.Criar("host-a", solo, 0,
    solo ? new[] { "a" } : new[] { "a", "b" }, solo ? new[] { "A" } : new[] { "A", "B" });
static void Act(CostaHeistRun run, string who, Acao action, int value = 0, long now = 1000) =>
    Check(run.Agir(who, run.revisao, action, value, now), $"{action} rejected for {who}");
static void Launch(CostaHeistRun run)
{
    Act(run, "a", Acao.Pronto);
    if (!run.solo) Act(run, "b", Acao.Pronto);
    Act(run, "a", Acao.Iniciar);
}

Check(CostaHeistRun.Criar("h", false, 0, new[] { "a", "a" }, new[] { "A", "A" }) == null, "duplicate identity");
Check(CostaHeistRun.Criar("h", false, 2, new[] { "a", "b" }, new[] { "A", "B" }) == null, "target bounds");
var run = Team();
Check(!run.Agir("a", 0, Acao.Iniciar, 0, 1), "launch without readiness");
Act(run, "a", Acao.Pronto);
Act(run, "a", Acao.Rota, 1);
Check(!run.membros[0].pronto, "plan change invalidates readiness");
Check(!run.Agir("b", run.revisao, Acao.Alvo, 1, 1000), "nonleader chooses target");
Check(!run.Agir("a", run.revisao - 1, Acao.Pronto, 0, 1000), "stale revision");
Launch(run);
Act(run, "a", Acao.Objetivo, 0);
Check(!run.Agir("a", run.revisao, Acao.Objetivo, 1, 1000), "one actor cannot coordinate twice");
Check(!run.Agir("b", run.revisao, Acao.Objetivo, 0, 1000), "duplicate objective");
Act(run, "b", Acao.Objetivo, 1);
Check(run.fase == Fase.Execucao, "preparation transition");
Act(run, "a", Acao.Objetivo, 0);
Check(run.Observar(22000, true, false) && run.objetivos == 0, "coordination window resets");
Act(run, "a", Acao.Objetivo, 0, 23000);
Act(run, "b", Acao.Objetivo, 1, 24000);
Check(run.fase == Fase.Fuga, "execution transition");
Act(run, "a", Acao.Extrair, 0, 25000);
Act(run, "b", Acao.Extrair, 0, 26000);
Check(run.fase == Fase.PagamentoPendente, "escape waits for result commit");
Check(!run.Observar(999999999, false, true), "pending result cannot expire or fail");
Check(!run.Agir("a", run.revisao, Acao.Abandonar, 0, 27000), "pending result cannot be abandoned");

var solo = Team(true); Launch(solo);
Act(solo, "a", Acao.Objetivo, 0); Act(solo, "a", Acao.Objetivo, 1);
Act(solo, "a", Acao.Objetivo, 0); Act(solo, "a", Acao.Objetivo, 1); Act(solo, "a", Acao.Extrair);
Check(solo.fase == Fase.PagamentoPendente, "same domain solo sequential");
var paused = Team(); Launch(paused);
Check(paused.PrepararObservacao(1900, true, false) == null, "steady tick has no candidate to allocate");
int beforePause = paused.revisao;
var candidate = paused.PrepararObservacao(2000, false, false);
Check(candidate != null && candidate.pausa && candidate.revisao == beforePause + 1 &&
    !paused.pausa && paused.revisao == beforePause, "pause candidate does not mutate ledger state before commit");
Check(paused.Observar(2000, false, false) && paused.pausa, "disconnect pauses");
Check(paused.Observar(3000, true, false) && !paused.pausa && paused.prazo == 362000, "reconnect extends only the pause");
Check(paused.Observar(4000, false, false), "second pause");
Check(paused.Observar(64000, false, false) && paused.fase == Fase.Interrompido, "bounded reconnect");
var dead = Team(); Launch(dead); Check(dead.Observar(2000, true, true) && dead.fase == Fase.Falhou, "death fails");
var copy = Team(); var cloned = copy.Copiar(); cloned.membros[0].nome = "changed";
Check(copy.membros[0].nome == "A", "snapshot is independent");
var vehicle = Team(); Act(vehicle, "a", Acao.Transporte, 1); Launch(vehicle); Act(vehicle, "a", Acao.Objetivo, 0);
Check(!vehicle.Agir("b", vehicle.revisao, Acao.Objetivo, 1, 1000), "vehicle preparation requires authoritative reservation");
Check(vehicle.Agir("b", vehicle.revisao, Acao.Objetivo, 1, 1000, 3) && vehicle.veiculo == 3, "reserved vehicle identity");

var claim = new CostaHeistReceipt { run = run.id, beneficiario = "a", valor = 2500, efeito = 1 };
Check(CostaHeistReceipt.Acrescentar(Array.Empty<CostaHeistReceipt>(), new[] { claim }, out var receipts), "receipt created");
receipts[0].pago = true;
Check(CostaHeistReceipt.Acrescentar(receipts, new[] { claim }, out var replay) && replay.Length == 1 && replay[0].pago, "replay cannot repay");
var conflicting = claim.Copiar(); conflicting.valor++;
Check(!CostaHeistReceipt.Acrescentar(receipts, new[] { conflicting }, out _), "conflicting payout rejected");
var state = CostaHeistConsequences.Aplicar(default, 1);
Check(CostaHeistConsequences.ValorDeVenda(state, 1000) == 1100 && state.furtivos == 1, "persistent consequence projects real sale bonus");
Console.WriteLine("Heist domain assertions passed (not a Unity or network simulation).");
