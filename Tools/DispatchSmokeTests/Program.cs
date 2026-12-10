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
Console.WriteLine($"{n} verificações de chamados urbanos concluídas.");
