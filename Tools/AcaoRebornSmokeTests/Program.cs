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
