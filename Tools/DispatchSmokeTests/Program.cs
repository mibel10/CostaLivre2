using System;
using CostaLivre;
using Tipo = CostaLivre.CostaChamados.Tipo;
using Resposta = CostaLivre.CostaChamados.Resposta;
int n = 0;
void Check(bool certo) { if (!certo) throw new Exception("Regra " + n); n++; }
var job = new CostaChamados();
foreach (var tipo in Enum.GetValues<Tipo>())
{
    job.Iniciar(tipo, 36);
    Check(job.Ativo && job.Segundos > 0 && job.Etapa == 0);
    Check(job.Passar(.1f,float.NaN,true,0,true) == Resposta.Nenhuma && job.Etapa == 0);
    if (tipo == Tipo.Perseguicao)
    {
        for (int i = 0; i < 88; i++) job.Passar(.03f, 2, false, 10, false);
        Check(!job.Pagar);
        for (int i = 0; i < 88; i++) job.Passar(.03f, 2, true, 10, false);
    }
    else if (tipo == Tipo.Protecao)
    {
        for (int i = 0; i < 48; i++) job.Passar(.25f, 3, false, 0, false);
        Check(job.Perigo && !job.Pagar && job.Protegido > 0);
        Check(job.Passar(.25f, 3, false, 0, true) == Resposta.ConsumiuAcao);
        for (int i = 0; i < 95; i++) job.Passar(.25f, 3, false, 0, false);
    }
    else
    {
        Check(job.Passar(.25f, 30, true, 0, true) == Resposta.Nenhuma);
        if (job.Volante) Check(job.Passar(.25f, 1, false, 2, true) == Resposta.Nenhuma);
        if (tipo == Tipo.Resgate) Check(job.Passar(.25f, 1, true, 3, true) == Resposta.Nenhuma);
        for (int i = 0; i < job.TotalDePontos; i++) job.Passar(.1f, 1, true, 0, tipo != Tipo.Corrida);
    }
    Check(job.Pagar);
    Check(job.Passar(.2f, 1, true, 0, true) == Resposta.Pagamento);
    job.Cancelar();
    Check(job.Passar(.2f, 1, true, 0, true) == Resposta.Nenhuma && !job.Pagar);
    job.Iniciar(tipo, 44);
    for (int i = 0; i < 600; i++) job.Passar(.25f, 100, false, 0, false);
    Check(!job.Ativo && !job.Pagar);
}
// Prêmio exato no estado fresco de Iniciar(tipo, 36): Segundos iniciais 72 (40 em Perseguicao,
// 33 em Corrida) e Premio = clamp(160 + 36*2 + tipo*18 + (int)Segundos, 180, 800).
foreach (var (tipo, premioEsperado) in new (Tipo, int)[] {
    (Tipo.Entrega, 304), (Tipo.Resgate, 322), (Tipo.Perseguicao, 308),
    (Tipo.Investigacao, 358), (Tipo.Corrida, 337), (Tipo.Protecao, 394) })
{
    job.Iniciar(tipo, 36);
    Check(job.Premio(36) == premioEsperado);
}
job.Iniciar(Tipo.Protecao, 36);
Check(job.Premio(10000) == 800); // teto do clamp
job.Iniciar(Tipo.Entrega, 36);
for (int i = 0; i < 288; i++) job.Passar(.25f, 100, false, 0, false); // zera os 72 s sem avançar etapa
Check(job.Premio(0) == 180); // piso do clamp: 160 < 180
foreach (var (anterior, semente, deslocamento, esperado) in new (int, uint, int, int)[] {
    (0, 0, 0, 1), (0, 1, 0, 2), (0, 4, 0, 5), (0, 5, 0, 1), (0, 9, 0, 5),
    (4, 0, 0, 5), (5, 0, 0, 0), (5, 1, 0, 1), (2, 3, 1, 1),
    (-1, 0, 0, 0), (-5, 2, 0, 2), (3, 0, -1, 3), (0, uint.MaxValue, 0, 1) })
    Check(CostaChamados.Proximo(anterior, semente, deslocamento) == esperado);

// Central de emergência: gravidade, duplicados em alturas diferentes, ordem,
// tentativas sob interdição, limite de quatro e descarte ao trocar a autoridade.
var central = new CostaCentralResgate();
Check(!central.Solicitar(double.NaN, 0, 0, 0, false));
Check(!central.Solicitar(0, float.PositiveInfinity, 0, 0, false));
Check(!central.Solicitar(0, 0, 0, float.NaN, true));
Check(central.Selecionar(0, out _) < 0);
Check(central.Solicitar(1, 0, 0, 0, false));
Check(central.Solicitar(4, 8, 1, 0, false) && central.Total == 1);
Check(central.Solicitar(5, 0, 3, 0, false) && central.Total == 2);
Check(central.Solicitar(6, 1, 0, 0, true) && central.Total == 2);
Check(central.Solicitar(7, 2, 0, 0, true) && central.Total == 2);
int vaga = central.Selecionar(8, out var grave);
Check(vaga >= 0 && grave.Ferido && grave.X == 1 && grave.Aberto == 1 && grave.Expira == 111);
central.Resultado(vaga, false, 8);
Check(central.Solicitar(9, 0, 0, 0, true));
int outra = central.Selecionar(9, out var leve);
Check(outra != vaga && !leve.Ferido && leve.Y == 3);
central.Resultado(outra, true, 9);
Check(central.Selecionar(9.99, out _) < 0);
double tempo = 10;
for (int tentativa = 1; tentativa < 8; tentativa++)
{
    vaga = central.Selecionar(tempo, out grave);
    Check(vaga >= 0 && grave.Tentativas == tentativa);
    central.Resultado(vaga, false, tempo);
    tempo += Math.Min(6, 2 + tentativa);
    Check(central.Selecionar(tempo - .001, out _) < 0);
}
vaga = central.Selecionar(tempo, out grave);
central.Resultado(vaga, true, tempo);
Check(central.Total == 0 && !central.Recolocar(tempo, leve));
Check(central.Recolocar(tempo, grave) && !central.Recolocar(tempo, grave));
Check(central.Selecionar(tempo + 1, out _) < 0);
vaga = central.Selecionar(tempo + 2, out var reenviado);
Check(vaga >= 0 && reenviado.Expira == grave.Expira && reenviado.Reenvios == 1);
central.Resultado(vaga, true, tempo + 2);
Check(!central.Recolocar(tempo + 3, reenviado) && !central.Recolocar(grave.Expira, grave));
Check(central.Solicitar(200, 0, 0, 0, false));
Check(central.Solicitar(232, 0, 0, 0, false));
Check(central.Selecionar(235, out _) < 0 && central.Total == 0);
for (int i = 1; i <= 4; i++) Check(central.Solicitar(300, i * 10, 0, 0, i == 3));
Check(!central.Solicitar(301, 50, 0, 0, false));
Check(central.Solicitar(302, 50, 0, 0, true) && central.Total == 4);
foreach (var x in new int[] { 30, 50, 10, 20 })
{
    vaga = central.Selecionar(303, out var proximo);
    Check(vaga >= 0 && proximo.X == x);
    central.Resultado(vaga, true, 303);
}
for (int i = 1; i <= 4; i++) Check(central.Solicitar(400, i * 10, 0, 0, true));
Check(!central.Solicitar(400, 50, 0, 0, true));
central.Limpar();
Check(central.Total == 0 && central.Selecionar(400, out _) < 0);

// A operação não deve substituir a rota por uma busca parcial nem ignorar
// o sentido de uma rua fechada. O ponto final continua sendo o hospital.
var grafo = new CostaCaminhoViario(6);
grafo.Ligar(0, 1, 1);
grafo.Ligar(1, 2, 2);
grafo.Ligar(2, 5, 1);
grafo.Ligar(1, 3, 2);
grafo.Ligar(3, 4, 3);
grafo.Ligar(5, 4, 1); // sentido contrário
var nos = new int[6];
var reserva = new int[6];
Check(grafo.Buscar(0, 5, nos) == 4);
Check(CostaCentralResgate.Desviar(grafo, nos, 4, 2, 5, reserva) == 0);
Check(nos[0] == 0 && nos[1] == 1 && nos[2] == 2 && nos[3] == 5);
grafo.Ligar(4, 5, 1);
Check(CostaCentralResgate.Desviar(grafo, nos, 4, 0, 5, reserva) == 0);
Check(CostaCentralResgate.Desviar(grafo, nos, 4, 2, 5, nos) == 0);
Check(CostaCentralResgate.Desviar(grafo, nos, 4, 2, 5, reserva) == 4);
Check(nos[0] == 1 && nos[1] == 3 && nos[2] == 4 && nos[3] == 5);

foreach (int hz in new[] { 5, 10, 13, 30, 60, 120 })
    foreach (bool economico in new[] { false, true })
    {
        CostaRelogioResgate relogio = default;
        int consultas = 0;
        double ultima = 0;
        for (int t = 0; t < hz * 60; t++)
        {
            double agora = (double)t / hz;
            if (!relogio.Tentar(agora, economico)) continue;
            Check(agora >= 2.25 && (consultas == 0 || agora - ultima >= (economico ? 5 : 3) - 1e-6));
            ultima = agora;
            consultas++;
        }
        Check(consultas >= (economico ? 11 : 18) && consultas <= (economico ? 12 : 20));
        relogio.Avancou();
        Check(!relogio.Tentar(72, economico) && !relogio.Tentar(74, economico) && relogio.Tentar(74.25, economico));
    }

long antes = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 100000; i++)
{
    if (!central.Solicitar(500 + i, 0, 0, 0, true)) throw new Exception("Fila bloqueada");
    int indice = central.Selecionar(500 + i, out _);
    central.Resultado(indice, true, 500 + i);
    int total = grafo.Buscar(0, 5, nos);
    if (CostaCentralResgate.Desviar(grafo, nos, total, 2, 5, reserva) != 4)
        throw new Exception("Não chegou ao hospital");
}
long alocado = GC.GetAllocatedBytesForCurrentThread() - antes;
Check(alocado == 0 && central.Total == 0);
Console.WriteLine($"{n} verificações de chamados urbanos concluídas. Fila + desvio: {alocado} B em 100000 ciclos .NET.");
