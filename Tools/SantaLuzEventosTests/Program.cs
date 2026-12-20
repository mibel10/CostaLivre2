using CostaLivre;
using R = CostaLivre.CostaSantaLuzEventoRegras;
using P = CostaLivre.CostaSantaLuzEventoRegras.Ponto;
using Evento = CostaLivre.TipoSantaLuzEvento;
using Res = CostaLivre.CostaSantaLuzEventoRegras.Resultado;

int checks = 0;
void Ver(bool certa, string porque)
{
    checks++;
    if (!certa) throw new InvalidOperationException(porque);
}
void Eq<T>(T a, T b, string contexto) where T : struct =>
    Ver(EqualityComparer<T>.Default.Equals(a, b), $"{contexto}: esperado {b}, obtido {a}");

Eq(R.Agenda(7.99f, 0f, Evento.Nenhum), Evento.Nenhum, "antes da abertura");
Eq(R.Agenda(8f, 0f, Evento.Nenhum), Evento.Feira, "feira abre na entrada padrão");
Eq(R.Agenda(13.99f, .59f, Evento.Feira), Evento.Feira, "histerese da feira");
Eq(R.Agenda(13.99f, .59f, Evento.Nenhum), Evento.Nenhum, "não abre abaixo da margem de retorno");
Eq(R.Agenda(14f, 0f, Evento.Feira), Evento.Nenhum, "feira fecha no horário");
Eq(R.Agenda(15.5f, .40f, Evento.Nenhum), Evento.Nenhum, "não abre Volta com piso molhado");
Eq(R.Agenda(19.99f, .42f, Evento.Volta), Evento.Volta, "Volta não oscila em chuva leve");
Eq(R.Agenda(20f, .70f, Evento.Volta), Evento.Vigilia, "transição para Vigília");
Eq(R.Agenda(0f, 0f, Evento.Vigilia), Evento.Vigilia, "Vigília atravessa a meia-noite");
Eq(R.Agenda(1.5f, 0f, Evento.Vigilia), Evento.Nenhum, "Vigília termina na madrugada");
foreach (float invalido in new[] { float.NaN, float.NegativeInfinity, float.PositiveInfinity, -1f, 25f })
{
    Eq(R.Agenda(invalido, 0f, Evento.Feira), Evento.Nenhum, "hora inválida");
    Eq(R.Agenda(8f, invalido, Evento.Feira), Evento.Nenhum, "chuva inválida");
}
for (int i = 0; i < 1440; i++)
{
    float h = i / 60f;
    for (int ch = 0; ch <= 100; ch++)
    {
        float chuva = ch / 100f;
        Evento seco = R.Agenda(h, chuva, Evento.Nenhum);
        switch (seco)
        {
            case Evento.Feira: Ver(h >= 8 && h < 14 && chuva <= .49f, "horário/clima Feira"); break;
            case Evento.Volta: Ver(h >= 15.5f && h < 20 && chuva <= .39f, "horário/clima Volta"); break;
            case Evento.Vigilia: Ver((h >= 20 || h < 1.5f) && chuva <= .72f, "horário/clima Vigília"); break;
            default: break;
        }
        Ver(seco == Evento.Nenhum || R.Duracao(seco) > 0f && R.Premio(seco) > 0, "cada janela tem uma atividade válida");
    }
}

Eq(R.Dia(0, 200, 1500), 0, "dia inicial");
Eq(R.Dia(1150, 200, 1500), 0, "meia-noite não concede nova recompensa");
Eq(R.Dia(1300, 200, 1500), 1, "amanhecer libera ocorrência nova");
Eq(R.Dia(double.NaN, 200, 1500), 0, "relógio inválido");
Eq(R.DistanciaDesvio(Evento.Nenhum), 0f, "sem atividade sem desvio");
Eq(R.DistanciaDesvio(Evento.Vigilia), 0f, "Vigília não interfere na rua");
Ver(R.DistanciaDesvio(Evento.Feira) is >= 10f and <= 13f &&
    R.DistanciaDesvio(Evento.Volta) is >= 9f and <= 12f, "áreas de desvio locais");
Ver(R.TemporalPara(Evento.Volta, .50f) && !R.TemporalPara(Evento.Feira, .50f), "segurança específica");

var jogo = new R.Prova();
P bancaInicial = R.Em(Evento.Feira, 0);
jogo.NovoDia(0);
Eq(jogo.Passo(bancaInicial, .1f, true, true), Res.Nada, "passe livre sem aceitar");
Eq(jogo.UsarFeira(R.Em(Evento.Feira, 1), true), Res.Nada, "sem recolher sem consentimento");
Eq(jogo.Iniciar(Evento.Feira, bancaInicial, false, true, 0), Res.Nada, "banca não abre do carro");
Eq(jogo.Iniciar((Evento)(-1), bancaInicial, true, false, 0), Res.Nada, "tipo inválido é rejeitado");
Eq(jogo.Iniciar(Evento.Feira, new P(bancaInicial.X, 4, bancaInicial.Z), true, false, 0), Res.Nada, "terraço não inicia a feira");
Eq(jogo.Iniciar(Evento.Feira, bancaInicial, true, false, 0), Res.Iniciou, "participação explícita");
Eq(jogo.UsarFeira(R.Em(Evento.Feira, 2), true), Res.Nada, "não pula banca");
Eq(jogo.UsarFeira(R.Em(Evento.Feira, 1), false), Res.Nada, "não recebe sem estar a pé");
for (int i = 1; i <= R.Total(Evento.Feira); i++)
    Eq(jogo.UsarFeira(R.Em(Evento.Feira, i), true), i < R.Total(Evento.Feira) ? Res.Marco : Res.Pronto, "ordem e devolução Feira");
int tentativas = 0, saldo = 0;
bool Pago(int premio) { tentativas++; saldo += premio; return true; }
Eq(jogo.Pagar(7f, _ => { tentativas++; return false; }), Res.Nada, "falha de escrita adia o crédito");
Eq(jogo.Pagar(8.99f, Pago), Res.Nada, "não martela escrita em cada quadro");
Eq(jogo.Pagar(9f, Pago), Res.Terminou, "retenta só após guarda");
Eq(jogo.Pagar(10f, Pago), Res.Nada, "pagamento idempotente nesta ocorrência");
Ver(saldo == 180 && tentativas == 2 && !jogo.Ativa, "prêmio gravado uma vez");
Eq(jogo.Iniciar(Evento.Feira, bancaInicial, true, false, 0), Res.Nada, "não repete o prêmio no mesmo dia");
jogo.NovoDia(1);
Eq(jogo.Iniciar(Evento.Feira, bancaInicial, true, false, 0), Res.Iniciou, "feira volta no dia seguinte");
Eq(jogo.Cancelar(), Res.Resetou, "cancelamento voluntário");
Ver(!jogo.JaPago(Evento.Feira), "cancelamento não consome ocorrência");
Eq(jogo.Iniciar(Evento.Feira, bancaInicial, true, false, 0), Res.Iniciou, "permite retomar");
Eq(jogo.Passo(new P(500, 0, 500), .03f, true, true), Res.Resetou, "sair do bairro encerra a tentativa");

P largada = R.Em(Evento.Volta, 0);
Eq(jogo.Iniciar(Evento.Volta, largada, false, true, 1.16f), Res.Nada, "não começa em movimento");
Eq(jogo.Iniciar(Evento.Volta, largada, false, false, 0), Res.Nada, "só motorista");
Eq(jogo.Iniciar(Evento.Volta, largada, false, true, 0), Res.Iniciou, "largada a partir do carro");
P gate = R.Em(Evento.Volta, 1);
Eq(jogo.Passo(gate, .02f, true, true), Res.Nada, "teleporte não carimba");
Eq(jogo.Passo(new P(gate.X, gate.Y, gate.Z + .4f), .1f, true, true), Res.Nada, "sentido oposto");
Eq(jogo.Passo(new P(gate.X, gate.Y + 4f, gate.Z - .4f), .1f, true, true), Res.Nada, "andar superior não conta");
jogo.Pausar();
Eq(jogo.Passo(new P(gate.X, gate.Y, gate.Z - .4f), .1f, true, true), Res.Nada, "não atravessa portão durante a pausa");
Eq(jogo.Cancelar(), Res.Resetou, "mudança de contexto limpa a volta");
Eq(jogo.Iniciar(Evento.Volta, largada, false, true, 0), Res.Iniciou, "largada repetida após desistência");

void Ir(P desde, P ate, float velocidade)
{
    float d = MathF.Sqrt(desde.Distancia2(ate));
    int passos = Math.Max(1, (int)MathF.Ceiling(d / (velocidade * .05f)));
    for (int i = 1; i <= passos; ++i)
    {
        float t = i / (float)passos;
        P p = new(desde.X + (ate.X - desde.X) * t, desde.Y + (ate.Y - desde.Y) * t, desde.Z + (ate.Z - desde.Z) * t);
        var result = jogo.Passo(p, .05f, true, true);
        Ver(result != Res.Perdeu && result != Res.Resetou, "trajeto em ruas reais cabe no orçamento");
    }
}
P p1 = new(15.75f, .04f, 120.75f);
P p2 = new(15.75f, .04f, 78.25f);
P p3 = new(-27.75f, .04f, 78.25f);
P p4 = new(-27.75f, .04f, 120.75f);
P final = new(largada.X + .9f, largada.Y, largada.Z);
Ir(largada, p1, 10f);
Ir(p1, p2, 11f);
Eq(jogo.Etapa, 2, "primeiro arco: norte a sul");
Ir(p2, p3, 11f);
Eq(jogo.Etapa, 3, "segundo arco: leste a oeste");
Ir(p3, p4, 11f);
Eq(jogo.Etapa, 4, "terceiro arco: sul a norte");
Ir(p4, final, 11f);
Ver(jogo.Pagamento && jogo.Restante > 25f, "volta acessível aos modelos básicos");
Eq(jogo.Pagar(60f, Pago), Res.Terminou, "paga a volta completa");
Ver(saldo == 460, "valor exato de dois eventos");
jogo.NovoDia(2);
jogo.Iniciar(Evento.Volta, largada, false, true, 0);
for (int i = 0; i < 25; i++)
    Eq(jogo.Passo(largada, 2f, true, true), Res.Nada, "hitch não conta portão");
Eq(jogo.Etapa, 1, "volta não avançou sem atravessar nenhum portão");
Eq(jogo.Passo(largada, 30f, true, true), Res.Nada, "limite de contagem de hitch");
Eq(jogo.Passo(largada, 2f, true, true), Res.Nada, "últimos segundos");
Eq(jogo.Passo(largada, 2f, true, true), Res.Perdeu, "tempo esgotado reinicia tudo");
Eq(jogo.Pagar(70f, Pago), Res.Nada, "timeout não paga");

P abrigo = R.Em(Evento.Vigilia, 0);
Eq(jogo.Iniciar(Evento.Vigilia, abrigo, true, false, 0), Res.Iniciou, "inicio da vigília");
P lamp = R.Em(Evento.Vigilia, 1);
for (int i = 0; i < 20; i++)
    Eq(jogo.Passo(new P(lamp.X + (i % 2 == 0 ? -.3f : .3f), lamp.Y, lamp.Z), .1f, true, true), Res.Nada, "andar dentro do círculo não acende");
Eq(jogo.Passo(lamp, .1f, true, true), Res.Nada, "entrada da primeira lanterna");
for (int i = 0; i < 10; i++)
    Eq(jogo.Passo(lamp, .1f, true, true), Res.Nada, "espera por confirmação da primeira vela");
jogo.Pausar();
Eq(jogo.Passo(lamp, .1f, true, true), Res.Nada, "pausa limpa permanência parcial");
for (int i = 1; i <= R.Total(Evento.Vigilia); i++)
{
    lamp = R.Em(Evento.Vigilia, i);
    Eq(jogo.Passo(new P(lamp.X, lamp.Y, lamp.Z - 2f), .1f, true, true), Res.Nada, "fora do círculo");
    Eq(jogo.Passo(lamp, .1f, true, true), Res.Nada, "chegar à próxima");
    for (int passo = 0; passo < 12; passo++)
        Eq(jogo.Passo(lamp, .10f, true, true), Res.Nada, "permanece no círculo");
    // A pequena folga cobre a soma de floats (.1f repetido).
    Eq(jogo.Passo(lamp, .105f, true, true), i == R.Total(Evento.Vigilia) ? Res.Pronto : Res.Marco, "acender lanterna após ficar parado");
}
Eq(jogo.Pagar(80f, Pago), Res.Terminou, "completa três lanternas");
Ver(saldo == 610, "Feira, Volta e Vigília pagaram uma vez");
Eq(jogo.Iniciar(Evento.Vigilia, abrigo, true, false, 0), Res.Nada, "mesma noite não paga novamente");
Console.WriteLine($"Santa Luz Viva: {checks} checks; Feira, Volta, Vigília, clima/relógio, desistência, pausa, timeout e pagamento.");
