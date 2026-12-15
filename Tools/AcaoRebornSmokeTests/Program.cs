using CostaLivre;
using static CostaLivre.CostaPassagemReborn;

int n = 0;
void Verificar(bool ok, string contexto)
{
    if (!ok) throw new InvalidOperationException(contexto);
    n++;
}
bool Igual(float a, float b) => MathF.Abs(a - b) < .00001f;
foreach (int hz in new[] { 10, 15, 24, 30, 45, 60, 90, 120, 144 })
{
    float t = 0f, y = 0f, fase = 0f;
    while (fase < 1f && t < 1f)
    {
        var passo = new PassoNaParede(fase, 1f / hz, .67f);
        Verificar(passo.Fase > fase && passo.Fase <= 1f && passo.Tempo > 0f, "fase crescente");
        fase = passo.Fase;
        t += passo.Tempo;
        y += passo.Subida;
    }
    Verificar(Igual(t, .67f) && Igual(y, .67f * (1.35f - 1.90f) * .5f), "integral da parede por FPS");
    var parado = new PassoNaParede(fase, .14f, .67f);
    Verificar(parado.Tempo == 0f && parado.Subida == 0f, "fim de parede não cria movimento");
    foreach (float altura in new[] { .35f, .7f, .975f, 1.6f, 2.335f })
    foreach (float velocidade in new[] { 2.5f, 5f, 8f, 9.2f })
    {
        foreach (bool emSala in new[] { false, true })
        foreach (bool assistida in new[] { false, true })
        {
            float duracao = Duracao(.44f, emSala, assistida, altura, velocidade);
            if (!assistida || emSala || altura >= .98f)
                Verificar(Igual(duracao, .44f), "mantém relógio da sala e escalada convencional");
            Verificar(duracao >= .334f && duracao <= .44f, "ritmo limitado");
            int topos = 0;
            float antes = 0f;
            while (antes < 1f)
            {
                float seguinte = Math.Min(1f, antes + 1f / hz / duracao);
                if (CruzaTopo(antes, seguinte)) topos++;
                antes = seguinte;
            }
            Verificar(topos == 1, "apoio consultado uma vez na quina");
        }
        Verificar(IntervaloDeSonda(velocidade, true) * velocidade <= .28001f &&
            IntervaloDeSonda(velocidade, false) <= .06f, "orçamento da sonda");
    }
}
Verificar(Duracao(.44f, false, true, .5f, 8f) < Duracao(.44f, false, true, .5f, 3f),
    "rapidez muda transposição assistida baixa");
Verificar(CruzaTopo(.6f, .62f) && !CruzaTopo(.62f, .64f), "amostra exatamente na quina");
Verificar(AcumularBloqueio(.07f, .25f, .05f, .04f) >= .10f &&
    AcumularBloqueio(.07f, .25f, .12f, .04f) == 0f, "abandona obstrução persistente, recupera avanço");
for (int bits = 0; bits < 64; bits++)
    Verificar(Entrada((bits&1)!=0, (bits&2)!=0, (bits&4)!=0, (bits&8)!=0,
        (bits&16)!=0, (bits&32)!=0) == (bits==1), "prioridade da entrada da travessia");
Console.WriteLine($"{n} verificações de travessia (relógios e decisões; sem colisões Unity).");

int inicio = n;
foreach (float ombro in new[] { -.5f, .5f, 1f, -1f })
foreach (int bloqueio in new[] { -1, 1, 2 })
{
    var preferencia = new CostaDeslizeCobertura();
    int padrao = ombro > 0f ? -1 : 1;
    Verificar(preferencia.Candidato(0, ombro, 0f) == padrao, "lado correspondente ao ombro");
    preferencia.Confirmar(bloqueio, ombro, 1f);
    for (int i = 0; i < 50; i++)
    {
        float tempo = 1f + i / 100f;
        int a = preferencia.Candidato(0, ombro, tempo);
        int b = preferencia.Candidato(1, ombro, tempo);
        int c = preferencia.Candidato(2, ombro, tempo);
        Verificar(a != b && b != c && a != c && a + b + c == 2 &&
            a * b * c == -2, "três consultas distintas");
        Verificar(a == (i < 16 ? bloqueio : padrao), "histerese com prazo");
        Verificar(preferencia.Candidato(0, -ombro, tempo) == -padrao, "troca de ombro imediata");
    }
}
foreach (float gesto in new[] { .15f, .22f, .38f, .50f, .8f, 1f })
{
    Verificar(CostaDeslizeCobertura.Sair(gesto * gesto, gesto), "desprende em baixa amplitude");
    Verificar(!CostaDeslizeCobertura.Sair(gesto * gesto, gesto * .30f), "drift ao longo da parede");
    Verificar(!CostaDeslizeCobertura.ConservarCanto(-.5f, -gesto, gesto * gesto), "descarta face invertida");
    Verificar(CostaDeslizeCobertura.ConservarCanto(0f, -.1f, gesto * gesto), "mantém quina perpendicular");
}
Console.WriteLine($"{n-inicio} verificações de cobertura, saída e escolha do ombro (sem PhysX).");

inicio = n;
for (int flags = 0; flags < 32; flags++)
{
    var condicao = CostaJanelaDeAcao.Classificar((flags&1)!=0,(flags&2)!=0,(flags&4)!=0,(flags&8)!=0,(flags&16)!=0);
    var esperado = (flags&1)==0 ? CostaJanelaDeAcao.Restricao.Inativa :
        (flags&2)!=0 ? CostaJanelaDeAcao.Restricao.Transicao :
        (flags&4)!=0 ? CostaJanelaDeAcao.Restricao.Postura :
        (flags&24)==8 ? CostaJanelaDeAcao.Restricao.EmCobertura : CostaJanelaDeAcao.Restricao.Livre;
    Verificar(esperado == condicao, "ordem de prioridade");
}
var livre = CostaJanelaDeAcao.Restricao.Livre;
foreach (CostaJanelaDeAcao.Restricao situacao in Enum.GetValues<CostaJanelaDeAcao.Restricao>())
for (int flags = 0; flags < 128; flags++)
{
    bool toque = (flags&1)!=0, mantido = (flags&2)!=0, trocou = (flags&4)!=0, ocupado = (flags&8)!=0;
    bool pode = (flags&16)!=0, manual = (flags&32)!=0, vazio = (flags&64)!=0;
    var janela = new CostaJanelaDeAcao();
    float ate = 1.2f;
    var r = janela.Resolver(ref ate, 1f, situacao, toque, mantido, trocou, ocupado, pode, manual, vazio);
    Verificar(!r.Recarga || (!r.Toque && !r.Mantido && !ocupado && pode), "intenção exclusiva");
    if (situacao != livre || (trocou && !toque))
    {
        Verificar(!r.Toque && !r.Mantido && ate == 0f, "não deixa ação pendente");
        var seguinte = janela.Resolver(ref ate, 1.05f, livre, false, mantido, false, false, true, false, false);
        Verificar(!seguinte.Toque && !seguinte.Mantido, "não dispara ao sair de transição");
        ate = 1.40f;
        var retomada = janela.Resolver(ref ate, 1.20f, livre, true, true, false, false, true, false, false);
        Verificar(retomada.Toque && retomada.Mantido, "nova borda rearma após transição");
    }
    if (situacao == CostaJanelaDeAcao.Restricao.Inativa || situacao == CostaJanelaDeAcao.Restricao.Transicao)
        Verificar(!r.Recarga, "sem pedido durante interrupção");
    if (situacao == CostaJanelaDeAcao.Restricao.EmCobertura && manual && pode && !ocupado)
        Verificar(r.Recarga, "mantém ação de reposição em cobertura");
}
foreach (int hz in new [] { 10, 30, 45, 60, 90, 120 })
{
    var janela = new CostaJanelaDeAcao();
    float ate = .20f;
    for (int i = 0; i <= hz; i++)
    {
        float agora = i / (float)hz;
        var r = janela.Resolver(ref ate, agora, livre, i == 0, false, false, false, false, false, false);
        Verificar(r.Toque == (agora < .2f), "expiração real do toque curto");
    }
}
Console.WriteLine($"{n-inicio} verificações de arbitragem de ações por estado.");

inicio = n;
var p1 = new CostaEcoDeAcao();
var p2 = new CostaEcoDeAcao();
p1.Registrar(CostaEcoDeAcao.Marca.Cobertura, 1f);
p2.Registrar(CostaEcoDeAcao.Marca.Acerto, 1f);
Verificar(p1.Atual(1f) == CostaEcoDeAcao.Marca.Cobertura &&
    p2.Atual(1f) == CostaEcoDeAcao.Marca.Acerto, "dois HUDs sem vazamento");
p2.Registrar(CostaEcoDeAcao.Marca.Bloqueio, 1f);
Verificar(p2.Atual(1f) == CostaEcoDeAcao.Marca.Acerto, "não sobrepor contato no mesmo pulso");
p2.Registrar(CostaEcoDeAcao.Marca.Baixa, 1f);
p2.Registrar(CostaEcoDeAcao.Marca.Acerto, 1.12f);
Verificar(p2.Atual(1.13f) == CostaEcoDeAcao.Marca.Baixa, "preservar evento principal");
Verificar(p2.Atual(.5f) == CostaEcoDeAcao.Marca.Neutra, "recuo do relógio");
foreach (CostaEcoDeAcao.Marca marca in Enum.GetValues<CostaEcoDeAcao.Marca>())
{
    if (marca == CostaEcoDeAcao.Marca.Neutra) continue;
    foreach (int hz in new[] { 10, 15, 30, 45, 60, 90, 120, 240 })
    {
        var eco = new CostaEcoDeAcao();
        eco.Registrar(marca, 0f);
        float alpha = 1f, escala = 1.26f;
        bool expirou = false;
        for (int i = 0; i <= hz; i++)
        {
            float t = i / (float)hz;
            var q = eco.Amostrar(t, false);
            if (q.Tipo == CostaEcoDeAcao.Marca.Neutra)
            {
                expirou = true;
                Verificar(t >= .16f && q.Escala == 1f, "a marca volta ao repouso");
                continue;
            }
            Verificar(!expirou && q.Tipo == marca && t < .28f, "duração e exclusividade");
            Verificar(q.Opacidade <= alpha && q.Opacidade >= 0f && q.Escala <= escala &&
                q.Escala >= 1f, "decaimento monotônico sem flash");
            alpha = q.Opacidade;
            escala = q.Escala;
            var fixo = eco.Amostrar(t, true);
            Verificar(fixo.Tipo == marca && fixo.Opacidade == 1f && fixo.Escala == 1f,
                "modo de movimento reduzido");
        }
        Verificar(expirou, "sem marcador permanente");
    }
}
Console.WriteLine($"{n-inicio} verificações de eventos visuais e redução de movimento (sem renderização).");
Console.WriteLine($"Acao Reborn: {n} verificações em .NET.");
