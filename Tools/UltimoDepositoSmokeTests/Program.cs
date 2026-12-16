using CostaLivre;
using M = CostaLivre.CostaUltimoDepositoRules;
using F = CostaLivre.CostaUltimoDepositoRules.Fase;
using C = CostaLivre.CostaUltimoDepositoRules.CargaTipo;
using E = CostaLivre.CostaUltimoDepositoRules.Saida;

int n = 0;
void Check(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
    n++;
}

for (int seed = -256; seed < 256; seed++)
{
    var m = new M(seed);
    Check(m.Stage == F.Pistas && m.SeloDaPista(0) == -1 && !m.Observar(-1) && !m.Observar(2), "valid roles");
    Check(m.Observar(0) && !m.Observar(0) && !m.EscolherMalote(0, 0) && m.Observar(1), "each reads independently");
    int certo = m.SeloDaPista(0) == m.SeloDaPista(1) ? 0 : 1;
    Check(m.EscolherMalote(0, 1-certo) && m.EscolherMalote(1, 1-certo) && m.Stage == F.Pistas &&
        m.Suspeita(0, 0) == 18 && m.Suspeita(1, 0) == 0, "wrong bag, local suspicion");
    m.Tick(9);
    Check(m.Suspeita(0, 0) == 0 && m.EscolherMalote(0, certo) && m.EscolherMalote(1, 1-certo) &&
        m.Stage == F.Pistas && m.EscolherMalote(1, certo) && m.Stage == F.Cofre, "decay and explicit agreement");
    Check(m.Confirmar(0) && !m.Confirmar(0) && m.Confirmar(1) && m.Stage == F.Cofre, "wrong alignment");
    for (int i = 0; i < 2; i++)
    {
        for (int step = 0; step < 6 && m.Anel(i) != m.Simbolo(1-i); step++)
            Check(m.Girar(i, 1), "rotation");
        Check(m.Anel(i) == m.Simbolo(1-i), "cross-panel target");
    }
    Check(m.Confirmar(0) && m.Girar(1, -1) && m.Girar(1, 1) && m.Confirmar(1) &&
        m.Stage == F.Cofre && m.Confirmar(0) && m.Stage == F.Carga, "rotation cancels old readiness");
    Check(!m.Pegar(0, C.Ambos) && m.Pegar(0, C.Dinheiro) && !m.Pegar(1, C.Dinheiro) && !m.Pegar(0, C.Livro) &&
        m.Largou(0, C.Dinheiro) && m.Pegar(0, C.Livro), "exclusive cargo with pickup and return");
    m.Tick(float.NaN);
    m.Suspeitar(0, 2, float.PositiveInfinity);
    bool alarm = (seed & 1) != 0;
    if (alarm)
    {
        m.Suspeitar(0, 2, 120);
        m.Tick(70);
        Check(!m.Sair(0, E.Saguao) && m.Suspeita(0, 2) == 0, "alarm stays after suspicion clears");
    }
    Check(m.Alarme == alarm && m.SaidaServico == alarm, "route matches pressure");
    Check(!m.Sair(1, (E)99) && m.Sair(0, alarm ? E.Servico : E.Saguao) &&
        !m.Sair(0, E.Servico) && !m.Largou(0, C.Livro) && m.Resgatado == C.Livro, "extract once");
    if (seed % 4 == 0) m.Tick(M.Duracao);
    else Check(m.Pegar(1, C.Dinheiro) && m.Sair(1, E.Servico) && m.Resgatado == C.Ambos, "partner can still take their bag");
    Check(m.Stage == F.Concluida && m.FinalPerfeito == (!alarm && seed % 4 != 0), "partial or perfect");
}
var failure = new M(0);
failure.Tick(M.Duracao - 34);
Check(failure.AvisoFechamento && failure.SaidaServico && !failure.Alarme, "scheduled lobby closure");
failure.Tick(34);
Check(!failure.EmCurso && failure.Stage == F.Revanche && failure.Resgatado == C.Nenhuma, "replay without duplicate rewards");
Console.WriteLine($"{n:N0} verificações, 512 sementes de missão.");

n = 0;
for (int ocupadas = 0; ocupadas <= 65535; ocupadas++)
for (int anterior = 0; anterior <= 16; anterior++)
{
    int escolha = CostaVagasVisuais.Proxima(ocupadas, 0x00ff, anterior);
    Check(ocupadas == 65535 ? escolha == 0 : escolha is > 0 and <= 16 && (ocupadas & (1 << (escolha-1))) == 0,
        "uma vaga exclusiva por jogador");
    if (anterior > 0 && (ocupadas & (1 << (anterior-1))) == 0)
        Check(escolha == anterior, "reconexão preserva vaga livre");
}
Check(Enumerable.Range(0, 16).Select(CostaVagasVisuais.Combinacao).Distinct().Count() == 16, "16 visuais");
Console.WriteLine($"{n:N0} verificações de vagas e combinações.");
