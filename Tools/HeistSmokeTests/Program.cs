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
Check(CostaHeistRun.Criar("h", false, 4, new[] { "a", "b" }, new[] { "A", "B" }) == null, "Limite de alvos");
for (int alvo = 2; alvo <= 3; alvo++)
{
    var equipe = CostaHeistRun.Criar("h", false, alvo, new[] { "a", "b" }, new[] { "A", "B" });
    Check(equipe != null && equipe.TempoDaCena(1000) < 0, "Planejamento sem cena");
    Check(equipe.Agir("a", 0, Acao.Pronto, 0, 1000) && equipe.Agir("b", 1, Acao.Pronto, 0, 1000)
        && equipe.Agir("a", 2, Acao.Iniciar, 0, 1000), "Início da operação");
    Check(equipe.TempoDaCena(1300) == 300 && equipe.TempoDaCena(10500) < 0, "Janela de sincronização");
}
var invalido = Team();
invalido.membros[0] = null;
Check(!invalido.Agir("a", 0, Acao.Pronto, 0, 1), "membro nulo não causa exceção");
invalido.membros = null;
Check(!invalido.Agir("a", 0, Acao.Pronto, 0, 1), "lista nula não causa exceção");
foreach (int tamanho in new[] { CostaVehicle.LegacyGarageSize, 17, 20, CostaVehicle.GarageSize })
{
    var mods = new long[tamanho];
    mods[tamanho - 1] = 42;
    CostaVehicle.ExpandGarage(ref mods);
    Check(mods.Length == CostaVehicle.GarageSize && mods[tamanho - 1] == 42, "preserva garagem anterior");
    var mesma = mods;
    CostaVehicle.ExpandGarage(ref mods);
    Check(ReferenceEquals(mesma, mods), "não realoca garagem já expandida");
}
var privado = CostaHeistRun.Criar("host", false, 0, new[] { new string('a', 344), new string('b', 344) }, new[] { "A", "B" });
var vista = privado.ParaParticipantes();
Check(vista.VistaValida(0, 2) && vista.VistaValida(1, 2), "projeção válida para os dois participantes");
Check(!vista.VistaValida(-1, 2) && !vista.VistaValida(2, 2) && !vista.VistaValida(0, 3), "índices da interface são limitados");
Check(vista.membros[0].chave == "p0" && vista.membros[1].chave == "p1" && privado.membros[0].chave.Length == 344,
    "identidade durável só fica no host");
Check(!privado.Agir("p0", privado.revisao, Acao.Pronto, 0, 1), "alias não identifica conta no anfitrião");
Check(ReferenceEquals(vista, privado.ParaParticipantes()), "não recria a projeção a cada quadro");
Act(privado, privado.membros[0].chave, Acao.Pronto);
var vistaNova = privado.ParaParticipantes();
Check(vistaNova.membros[0].pronto && !vista.membros[0].pronto && vistaNova.revisao != vista.revisao, "nova revisão isolada");
Check(!ReferenceEquals(vistaNova, privado.Copiar().ParaParticipantes()), "cópia não herda cache de rede");
var run = Team();
Check(!run.Agir("a", 0, Acao.Iniciar, 0, 1), "launch without readiness");
Act(run, "a", Acao.Pronto);
Act(run, "a", Acao.Rota, 1);
Check(!run.membros[0].pronto, "plan change invalidates readiness");
Check(!run.Agir("b", run.revisao, Acao.Alvo, 1, 1000), "nonleader chooses target");
Check(!run.Agir("a", run.revisao - 1, Acao.Pronto, 0, 1000), "stale revision");
Launch(run);
Act(run, "a", Acao.Objetivo, 0);
Check(run.fase == Fase.Preparacao && run.objetivos == 1, "coordenação da preparação");
Check(!run.Agir("a", run.revisao, Acao.Objetivo, 1, 1000), "one actor cannot coordinate twice");
Check(!run.Agir("b", run.revisao, Acao.Objetivo, 0, 1000), "duplicate objective");
Act(run, "b", Acao.Objetivo, 1);
Check(run.fase == Fase.Execucao, "preparation transition");
Act(run, "a", Acao.Objetivo, 0);
var retomado = run.Copiar();
Check(retomado.Observar(18000, false, false) && retomado.pausa, "interrupção entre as ações");
Check(retomado.Observar(62000, true, false) && retomado.coordenacaoAte == 70000, "restam os mesmos 8s");
var expirado = retomado.Copiar();
Check(expirado.Observar(70001, true, false) && expirado.objetivos == 0, "sem janela extra");
Act(retomado, "b", Acao.Objetivo, 1, 70000);
Check(retomado.fase == Fase.Fuga, "último instante após reconexão");
var limite = Team(); Launch(limite);
Check(limite.Observar(limite.prazo, false, false) && limite.fase == Fase.Falhou, "desconexão não renova prazo vencido");
Check(run.coordenacaoAte == 26000 && !run.Observar(22000, true, false),
    "o operador entrega os 25 segundos prometidos no HUD");
Check(run.Observar(26001, true, false) && run.objetivos == 0, "a janela vencida limpa as marcas");
Act(run, "a", Acao.Objetivo, 0, 27000);
Act(run, "b", Acao.Objetivo, 1, 28000);
Check(run.fase == Fase.Fuga, "execution transition");
Act(run, "a", Acao.Extrair, 0, 29000);
int antesDaSaida = run.revisao;
Check(!run.RemoverMarcasDeExtracao(2) && run.revisao == antesDaSaida, "só jogador marcado pode perder sua confirmação");
Check(run.RemoverMarcasDeExtracao(1) && run.revisao == antesDaSaida + 1 && !run.membros[0].extraido,
    "saída revoga a marca em uma única revisão");
Act(run, "b", Acao.Extrair, 0, 30000);
Check(run.fase == Fase.Fuga, "a outra marca não paga antes da equipe voltar");
Act(run, "a", Acao.Extrair, 0, 31000);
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
int revisao = vehicle.revisao;
Check(!vehicle.Agir("b", revisao, Acao.Objetivo, 1, 1000, CostaVehicle.NetworkGarageSize)
    && vehicle.revisao == revisao && vehicle.veiculo == -1 && vehicle.Valido(), "carro solo não entra na rede");
var local = Team(true); Act(local, "a", Acao.Transporte, 1); Launch(local); Act(local, "a", Acao.Objetivo, 0);
Check(local.Agir("a", local.revisao, Acao.Objetivo, 1, 1000, CostaVehicle.SambaIndex), "mantém frota completa no solo");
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
