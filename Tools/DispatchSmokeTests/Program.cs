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
    Check(job.Pagar && job.Premio(36) is >= 180 and <= 800);
    Check(job.Passar(.2f, 1, true, 0, true) == Resposta.Pagamento);
    job.Cancelar();
    Check(job.Passar(.2f, 1, true, 0, true) == Resposta.Nenhuma && !job.Pagar);
    job.Iniciar(tipo, 44);
    for (int i = 0; i < 600; i++) job.Passar(.25f, 100, false, 0, false);
    Check(!job.Ativo && !job.Pagar);
}
for(int anterior=0;anterior<6;anterior++)
    for(uint s=0;s<100;s++) Check(CostaChamados.Proximo(anterior,s,0)!=anterior);
Console.WriteLine($"{n} verificações de chamados urbanos concluídas.");
