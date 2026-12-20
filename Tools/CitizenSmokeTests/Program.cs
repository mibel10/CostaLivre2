using CostaLivre;

int checks = 0;
void Check(bool condition, string label)
{
    if (!condition) throw new InvalidOperationException(label);
    checks++;
}

int antesDaRua = checks;
var cabelos = new HashSet<int>();
var atlas = new HashSet<int>();
for (int id = 1; id <= CostaCitizenRules.MaxIdentities; id++)
{
    int cor = CostaPessoasDaRua.AtlasIndex(id), cabelo = CostaPessoasDaRua.Cabelo(id);
    atlas.Add(cor);
    cabelos.Add(cabelo);
    Check(cor >= 0 && cor < CostaPessoasDaRua.AtlasCount && cabelo >= 0 && cabelo < CostaPessoasDaRua.CabeloCount,
        "O mesmo ID válido recebe o mesmo atlas e cabelo em qualquer vaga.");
    for (int minuto = 0; minuto < 24 * 60; minuto += 5)
    foreach (bool folga in new[] { false, true })
    foreach (var goal in Enum.GetValues<CostaCitizenGoal>())
    {
        float hora = minuto / 60f;
        bool ocorreu = CostaPessoasDaRua.PontoSolo(id, goal, hora, folga, out float x, out float z);
        bool oficina = goal == CostaCitizenGoal.Work && id is 1 or 7;
        bool quadra = goal == CostaCitizenGoal.Leisure && CostaPessoasDaRua.Treino(id, hora, folga);
        Check(ocorreu == (oficina || quadra), "Atividades alheias, fuga e abrigo mantêm os destinos.");
        if (oficina)
            Check(x is > -41f and < -37f && z is >= 50f and <= 52f, "Âncora não invade os pilares do elevador.");
        if (quadra)
            Check(x is > -99f and < -93f && z is > -15f and < -14f, "Âncora fora das linhas e travessas.");
    }
}
Check(cabelos.Count == 16 && atlas.Count == 20, "Todos os cabelos e atlas estão em uso pelos perfis.");
Check(!CostaPessoasDaRua.Treino(4, 16.19f, false) && CostaPessoasDaRua.Treino(4, 16.21f, false) &&
    CostaPessoasDaRua.Treino(16, 17.8f, false) && !CostaPessoasDaRua.Treino(16, 18.11f, false),
    "Treinos têm começo e encerramento separados.");
foreach (var tarefa in Enum.GetValues<CostaCitizenActivity>())
for (int id = 1; id <= 64; id++)
foreach (float v in new[] { 0f, .08f, .081f, 2f })
{
    var estado = CostaPessoasDaRua.Possivel(id, tarefa, v);
    bool perigo = tarefa is CostaCitizenActivity.Dead or CostaCitizenActivity.Injured or
        CostaCitizenActivity.Surrendered or CostaCitizenActivity.SeekingShelter or CostaCitizenActivity.Sheltered or
        CostaCitizenActivity.Fleeing or CostaCitizenActivity.CallingPolice or CostaCitizenActivity.WaitingTraffic;
    Check(!perigo || estado == CostaPessoasDaRua.Gesto.Nenhum, "Nenhum gesto de passeio interrompe perigo, tráfego ou reação.");
    Check(CostaPessoasDaRua.Contexto(estado, 128, 0, 133) == CostaPessoasDaRua.Gesto.Nenhum,
        "Fora da zona exata, linguagem corporal existente permanece.");
    Check(CostaPessoasDaRua.Contexto(estado, 40, float.NaN, 22) == CostaPessoasDaRua.Gesto.Nenhum,
        "Altura inválida nunca ativa gestos.");
}
Check(CostaPessoasDaRua.Contexto(CostaPessoasDaRua.Possivel(5, CostaCitizenActivity.Leisure, 0), 41, 0, 21)
    == CostaPessoasDaRua.Gesto.LembrancaDaOrla, "Turista na praia.");
Check(CostaPessoasDaRua.Contexto(CostaPessoasDaRua.Possivel(1, CostaCitizenActivity.Working, 0), -39.4f, .07f, 50)
    == CostaPessoasDaRua.Gesto.ConferirBancada, "Funcionário sob o teto da oficina.");
Check(CostaPessoasDaRua.Contexto(CostaPessoasDaRua.Possivel(4, CostaCitizenActivity.ReturningHome, .9f), -95, .07f, -13)
    == CostaPessoasDaRua.Gesto.DespedidaDaQuadra, "Saída a pé da quadra.");
Console.WriteLine($"Pessoas da rua: {checks - antesDaRua} regras e limites verificados.");

Check(CostaCitizenRules.Hour(-1) == 23 && CostaCitizenRules.Hour(25) == 1, "normalização de hora");
Check(CostaCitizenRules.Hour(float.NaN) == 8, "hora inválida não propaga NaN");
Check(CostaCitizenRules.InWindow(23, 17, 2) && CostaCitizenRules.InWindow(1, 17, 2) &&
    !CostaCitizenRules.InWindow(12, 17, 2), "turno cruza meia-noite");
Check(CostaCitizenRules.ScheduledGoal(1, 9, false) == CostaCitizenGoal.Work, "trabalho diurno");
Check(CostaCitizenRules.ScheduledGoal(1, 18, false) == CostaCitizenGoal.Leisure, "lazer após trabalho");
Check(CostaCitizenRules.ScheduledGoal(1, 4, false) == CostaCitizenGoal.Home, "retorno a casa");
Check(CostaCitizenRules.ScheduledGoal(1, 23, true) == CostaCitizenGoal.Work, "trabalho noturno");
for (int id = 1; id <= 64; id++)
{
    var before = CostaCitizenRules.ScheduledGoal(id, 9, false);
    _ = CostaCitizenRules.ScheduledGoal(64 - id + 1, 18, true);
    Check(before == CostaCitizenRules.ScheduledGoal(id, 9, false), "identidade não depende de ordem/lista");
}
Check(CostaCitizenRules.Goal(7, 9, false, 1, true, true) == CostaCitizenGoal.Escape, "perigo vence chuva");
Check(CostaCitizenRules.Goal(7, 9, false, 1, true, false) == CostaCitizenGoal.Shelter, "chuva busca abrigo");
Check(CostaCitizenRules.Goal(7, 9, false, 1, false, false) == CostaCitizenGoal.Work, "já coberto mantém turno");
Check(CostaCitizenRules.Goal(7, 9, false, 0, true, false) == CostaCitizenGoal.Work, "fim da chuva retoma turno");

// Semana, plantão e folga: a mesma hora só muda de atividade segundo
// identidade e calendário, nunca por ordem do pool ou frequência de desenho.
int folgas = 0;
for (int id = 1; id <= CostaCitizenRules.MaxIdentities; id++)
{
    bool plantao = CostaCitizenRules.Compromisso(id, 10, false, true).Meta == CostaCitizenGoal.Work;
    if (!plantao) folgas++;
    foreach (bool noturno in new[] { false, true })
    foreach (bool fimDeSemana in new[] { false, true })
    {
        var periodos = new HashSet<CostaPeriodo>();
        for (int passo = 0; passo < 96; passo++)
        {
            float hora = passo * .25f;
            var turno = CostaCitizenRules.Compromisso(id, hora, noturno, fimDeSemana);
            periodos.Add(turno.Periodo);
            Check(turno.Periodo == CostaCitizenRules.Compromisso(id, hora + 24, noturno, fimDeSemana).Periodo &&
                turno.Ritmo is > .75f and < 1.20f && turno.Permanencia(id, passo) is >= 7 and <= 30,
                "Relógio cíclico, cadência e duração das atividades");
            if (!fimDeSemana)
                Check(turno.Meta == CostaCitizenRules.ScheduledGoal(id, hora, noturno),
                    "A agenda e o destino da primeira materialização coincidem");
        }
        bool folga = fimDeSemana && !plantao;
        Check(periodos.Contains(CostaPeriodo.Casa) && periodos.Contains(CostaPeriodo.Intervalo) &&
            periodos.Contains(CostaPeriodo.Praca) == folga && periodos.Contains(CostaPeriodo.Passeio) == folga &&
            periodos.Contains(CostaPeriodo.Expediente) == !folga &&
            periodos.Contains(CostaPeriodo.Ida) == !folga && periodos.Contains(CostaPeriodo.Saida) == !folga,
            "Roteiro de trabalho ou folga com descanso e pausa");
    }
}
Check(folgas > 0 && folgas < CostaCitizenRules.MaxIdentities, "Há lazer e plantões simultâneos");
Console.WriteLine($"Agenda: {folgas} de {CostaCitizenRules.MaxIdentities} perfis folgam no fim de semana.");

var tempo = new CostaReacaoAoTempo();
var servico = CostaCitizenRules.Compromisso(2, 10f, false, false);
var descanso = CostaCitizenRules.Compromisso(2, 18f, false, false);
Check(tempo.Decidir(servico, 0, .46f, false, false, 0) == CostaCitizenGoal.Work,
    "Permanecer no emprego quando o teto já cobre o cidadão");
Check(tempo.Decidir(servico, 1, .46f, true, false, 0) == CostaCitizenGoal.Shelter,
    "Chuva forte em área aberta");
for (int i = 0; i < 20; i++)
    Check(tempo.Decidir(servico, 2 + i, i % 2 == 0 ? .41f : .43f, false, false, 0) == CostaCitizenGoal.Shelter,
        "Sem oscilação ao se aproximar do teto ou na fronteira da chuva");
Check(tempo.Decidir(servico, 22, .29f, false, true, 0) == CostaCitizenGoal.Escape,
    "O perigo interrompe o abrigo");
Check(tempo.Decidir(servico, 23, .29f, true, false, 0) == CostaCitizenGoal.Shelter &&
    tempo.Decidir(descanso, 24, .29f, true, false, 0) == CostaCitizenGoal.Leisure,
    "Após três segundos secos, usar a nova agenda em vez do turno antigo");
Check(tempo.Decidir(servico, 25, .9f, true, false, 3) == CostaCitizenGoal.Work &&
    tempo.Decidir(descanso, 58, .9f, true, false, 0) == CostaCitizenGoal.Leisure &&
    tempo.Decidir(descanso, 59, .9f, true, false, 0) == CostaCitizenGoal.Shelter,
    "Abrigo sem caminho não congela o pedestre e volta a ser consultado");
{
    var clima = new CostaReacaoAoTempo();
    Check(clima.Decidir(servico, 100, .9f, true, false, 0, 2) == CostaCitizenGoal.Shelter,
        "não desistir só por dois bloqueios no caminho");
    Check(clima.Decidir(descanso, 102, .9f, true, false, 0, 3) == CostaCitizenGoal.Leisure,
        "rota calculada mas fisicamente bloqueada retoma compromisso atual");
    Check(clima.Decidir(servico, 104, .9f, true, true, 0) == CostaCitizenGoal.Escape,
        "perigo continua prioritário durante intervalo de abrigo");
    Check(clima.Decidir(servico, 106, .29f, true, false, 0) == CostaCitizenGoal.Work &&
        clima.Decidir(servico, 106.5, .9f, true, false, 0) == CostaCitizenGoal.Work,
        "trégua curta não libera o caminho recentemente bloqueado");
    Check(clima.Decidir(servico, 110, .29f, true, false, 0) == CostaCitizenGoal.Work &&
        clima.Decidir(servico, 112, .9f, true, false, 0) == CostaCitizenGoal.Shelter,
        "estiagem encerra bloqueio antes da próxima tempestade");
}
for (int id = 1; id <= CostaCitizenRules.MaxIdentities; id++)
{
    Check(CostaCitizenRules.LadoDeSaida(id, 12f, 7f, -1.2f, 0) == -1 &&
        CostaCitizenRules.LadoDeSaida(id, 12f, 7f, 1.2f, 0) == 1,
        "Escolher a calçada próxima em vez de correr no eixo do veículo");
    Check(CostaCitizenRules.LadoDeSaida(id, -5f, -3f, 1.2f, 0) == 1 &&
        CostaCitizenRules.LadoDeSaida(id, -5f, 3f, 1.2f, 0) == 0 &&
        CostaCitizenRules.LadoDeSaida(id, 12f, -3f, 1.2f, 0) == 0,
        "Apenas o lado para onde o veículo realmente se desloca");
    Check(CostaCitizenRules.LadoDeSaida(id, 10f, 5f, 1f, 0) == 0 &&
        CostaCitizenRules.LadoDeSaida(id, 12f, 15f, 1f, 0) == 0 &&
        CostaCitizenRules.LadoDeSaida(id, 19f, 14f, 3.8f, 0) == 0 &&
        CostaCitizenRules.LadoDeSaida(id, 19f, 14f, 1f, 3f) == 0 &&
        CostaCitizenRules.LadoDeSaida(id, float.NaN, 3f, 1f, 0) == 0,
        "Fora do horizonte ou de outro andar não provoca reação");
    Check(Math.Abs(CostaCitizenRules.LadoDeSaida(id, 16f, 4f, 0f, 0)) == 1,
        "No meio da pista escolher um lado consistente");
}

var life = new CostaCitizenLife(65);
Check(life.Health == 65 && life.Alive, "uma fonte de HP");
Check(life.Damage(25) && life.Health == 40, "dano aplicado uma vez");
Check(life.Kill() && !life.Kill() && !life.Alive && life.Health == 0, "morte idempotente");
Check(!life.Damage(10), "morto não recebe dano repetido");
life.SetHealth(65);
Check(life.Health == 0 && life.Dead, "setter não ressuscita morto");
for (int cycle = 0; cycle < 100; cycle++)
{
    life.Reset(cycle % 2 == 0 ? 65 : 140);
    Check(life.Alive && life.Health == life.Maximum && !life.Dead, "pool restaura vida normal/chefe");
    life.Kill();
}
life.Reset(55);
Check(!life.Damage(float.NaN) && !life.Damage(-4) && life.Health == 55, "dano inválido rejeitado");
Check(CostaCitizenRules.GenerationAfter(int.MaxValue) == 1 && CostaCitizenRules.GenerationAfter(1) == 2,
    "geração não volta a uma antiga no overflow");
Check(CostaCitizenRules.GenerationIsNewer(1, int.MaxValue) &&
    !CostaCitizenRules.GenerationIsNewer(int.MaxValue, 1) &&
    !CostaCitizenRules.GenerationIsNewer(7, 8), "ordem de geração sobrevive ao wrap e rejeita snapshots antigos");

{
    // A identidade continua única mesmo quando a geração muda. Testar todos os
    // pares também impede que uma futura ampliação do domínio reaproveite bits.
    var lote = new CostaCitizenFrame { epoch = 1, sequence = 3, time = 1.2, citizens = new CostaCitizenSnapshot[2] };
    for (int i = 1; i <= CostaCitizenRules.MaxIdentities; i++)
    for (int j = 1; j <= CostaCitizenRules.MaxIdentities; j++)
    {
        lote.citizens[0] = new CostaCitizenSnapshot { id = i, generation = 1, health = 55 };
        lote.citizens[1] = new CostaCitizenSnapshot { id = j, generation = 2, health = 55 };
        Check(CostaCitizenRules.Valid(lote) == (i != j), "unicidade dos IDs do quadro");
    }
    lote.citizens[0].id = 2;
    foreach (int id in new[] { int.MinValue, -1, 0, CostaCitizenRules.MaxIdentities + 1, int.MaxValue })
    {
        lote.citizens[1].id = id;
        Check(!CostaCitizenRules.Valid(lote), "identidade fora do cadastro");
    }
    lote.citizens = new CostaCitizenSnapshot[CostaCitizenRules.MaxVisible];
    for (int i = 0; i < lote.citizens.Length; i++)
        lote.citizens[i] = new CostaCitizenSnapshot { id = CostaCitizenRules.MaxIdentities - i, generation = 1,
            x = i, y = .1f, z = -i, yaw = 90, pitch = 10, roll = 5, speed = 1, health = 55,
            vital = CostaCitizenVital.Alive, activity = CostaCitizenActivity.GoingToWork, surrender = 0 };
    Check(CostaCitizenRules.Valid(lote), "lote cheio em ordem decrescente");
    long antes = GC.GetAllocatedBytesForCurrentThread();
    bool todosValidos = true;
    for (int i = 0; i < 1000; i++) todosValidos &= CostaCitizenRules.Valid(lote);
    Check(todosValidos && GC.GetAllocatedBytesForCurrentThread() == antes, "máscara reinicia por lote sem alocar");
    lote.citizens[^1].id = lote.citizens[0].id;
    Check(!CostaCitizenRules.Valid(lote), "último ID repetido");
    lote.citizens = Array.Empty<CostaCitizenSnapshot>();
    Check(CostaCitizenRules.Valid(lote), "lote vazio limpa a réplica");
}

var progress = new CostaCitizenProgress();
Check(progress.Tick(1, 0, 0, true) == 0, "watchdog começa sem falso positivo");
Check(progress.Tick(3.01, 0, 0, true) == 1, "watchdog pede primeiro replanejamento");
Check(progress.Tick(5.02, 0, 0, true) == 2 && progress.Tick(7.03, 0, 0, true) == 3,
    "bloqueio persistente tem tentativas limitadas");
Check(progress.Tick(8, 0, 0, false) == 0 && progress.Attempts == 0, "sinal/rendição/serviço não contam como travamento");
Check(progress.Tick(10.1, 1, 0, true) == 0, "progresso reinicia watchdog");
// Reiniciar a busca apaga o relógio de dois segundos, mas só deve
// acumular bloqueios enquanto o morador não conseguir sair do lugar.
foreach (int fps in new[] { 5, 10, 30, 45, 60, 90, 120 })
foreach (float velocidade in new[] { 1.1f, 4.8f })
{
    var bloqueios = new CostaBloqueiosDePercurso();
    float x = -126f, z = 214f;
    for (int obstaculo = 0; obstaculo < 5; obstaculo++)
    {
        Check(bloqueios.Atualizar(x, z, true) == 1, "bloqueio anterior não migra para a próxima esquina");
        int falhas = -1;
        for (int i = 0; i < fps; i++)
        {
            x += .6f * velocidade / fps;
            z -= .8f * velocidade / fps;
            falhas = bloqueios.Atualizar(x, z, false);
        }
        Check(falhas == 0, $"avanço contínuo a {fps} FPS encerra a sequência de bloqueios");
    }
}
{
    var bloqueios = new CostaBloqueiosDePercurso();
    Check(bloqueios.Atualizar(0, 0, true) == 1, "primeiro bloqueio");
    for (int i = 0; i < 600; i++)
        Check(bloqueios.Atualizar((i & 1) == 0 ? .15f : -.15f, 0, false) == 1,
            "oscilação no mesmo trecho não simula deslocamento");
    Check(bloqueios.Atualizar(.2f, 0, true) == 2 && bloqueios.Atualizar(.3f, 0, true) == 3,
        "três travamentos consecutivos voltam a solicitar recuperação");
    Check(bloqueios.Atualizar(.32f, 0, true) == 3, "bloqueios visíveis não estouram o contador");
    Check(bloqueios.Atualizar(.36f, 0, true) == 1, "novo local inicia sua própria sequência");
    Check(bloqueios.Atualizar(.36f, .4f, false) == 0, "avanço no eixo Z também encerra bloqueio");
    long antes = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 100000; i++) bloqueios.Atualizar(i * .01f, 0, i % 16 == 0);
    Check(GC.GetAllocatedBytesForCurrentThread() == antes, "controle de bloqueios não aloca por passo");
}
{
    Check(!CostaRetornoDePedestre.Perto(0, 0, 0), "não aceitar a origem como posição de retorno");
    Check(!CostaRetornoDePedestre.Perto(.12f, 0, 0), "rejeitar tremor abaixo do deslocamento mínimo");
    Check(CostaRetornoDePedestre.Perto(.13f, 0, 0) && CostaRetornoDePedestre.Perto(0, -.15f, 0),
        "uma correção curta também recupera o nível do piso logo abaixo");
    Check(!CostaRetornoDePedestre.Perto(.5f, .241f, .3f) && !CostaRetornoDePedestre.Perto(.5f, -.241f, .3f),
        "não atravessar níveis verticais");
    Check(CostaRetornoDePedestre.Perto(1.3f, 0, 0) && !CostaRetornoDePedestre.Perto(1.3f, .1f, 0) &&
        !CostaRetornoDePedestre.Perto(1f, 0, 1f), "limitar a distância espacial a um ajuste local");
    Check(!CostaRetornoDePedestre.Perto(0, float.NaN, 0) && !CostaRetornoDePedestre.Perto(float.PositiveInfinity, 0, 0),
        "não recuperar rumo ou altura inválida");
    foreach (bool fora in new[] {false, true})
    {
        int cursor = 0, passos = fora ? 5 : 4;
        for (int i = 0; i < 3 * passos; i++)
            Check(CostaRetornoDePedestre.ProximaSonda(ref cursor, fora) == i % passos + (fora ? 0 : 1),
                "alternar a direção; só projetar a origem quando saiu da malha");
    }
}
Check(Math.Abs(CostaCitizenRules.SegmentDistanceSquared(0, 1, -2, 0, 2, 0) - 1) < .001,
    "cápsula de jogador usa distância ao corredor");
Check(CostaCitizenRules.SegmentDistanceSquared(0, 0, 0, 0, 0, 0) == 0, "corredor parado não divide por zero");

{
    // Compara o corredor original com a triagem nos dois sentidos, inclusive
    // a milímetros da extremidade em coordenadas altas e com giro diagonal.
    const float raio = 1.12f + .36f;
    foreach (float velocidade in new[] { 0f, .149f, .15f, 4f, 8.5f, 40f, 85f })
    foreach (float z in new[] { -256f, 0f, 721f, 1200f })
    for (int grau = -360; grau <= 360; grau += 3)
    {
        float a = grau * MathF.PI / 180f, x = -123.25f;
        float alcance = CostaCitizenRules.ProjecaoDeCarro(velocidade, false);
        float dx = MathF.Sin(a), dz = MathF.Cos(a);
        float bx = x + dx * alcance, bz = z + dz * alcance;
        float curto = CostaCitizenRules.LimiteDaSonda2(alcance, raio);
        float vx = bx - x, vz = bz - z, comprimento2 = vx * vx + vz * vz;
        foreach (float folga in new[] { -1f, -.001f, 0f, .001f, 1f })
        {
            float px = bx + dx * (raio + folga), pz = bz + dz * (raio + folga);
            float t = Math.Clamp(((px - x) * vx + (pz - z) * vz) / comprimento2, 0f, 1f);
            float rx = px - x - t * vx, rz = pz - z - t * vz;
            float antes = rx * rx + rz * rz;
            Check(antes == CostaCitizenRules.SegmentDistanceSquared(px, pz, x, z, bx, bz) &&
                antes == CostaCitizenRules.DistanciaAoTrecho2(px - x, pz - z, vx, vz, comprimento2),
                "distância exata do trecho reaproveitado");
            Check(antes >= raio * raio || !CostaCitizenRules.ForaDaSonda(px, pz, x, z, curto),
                "não descartar pedestre no corredor");
            Check(folga != 1f || CostaCitizenRules.ForaDaSonda(px, pz, x, z, curto), "descartar fora do alcance");
        }
    }
}

// Mesmo predicado usado pelo tráfego, sem arredondar a decisão final.
{
    int comparacoes = 0, estreitamentos = 0;
    uint rng = 812321u;
    float RandomSigned()
    {
        rng = unchecked(rng * 1664525u + 1013904223u);
        return ((rng >> 8) / 16777216f * 2f) - 1f;
    }
    for (int i = 0; i < 240000; i++)
    {
        float dx = i % 17 == 0 ? 0f : RandomSigned() * 28f;
        float dz = i % 19 == 0 ? 0f : RandomSigned() * 28f;
        float raio = 1.5f;
        float x = i % 3 == 0 ? dx + raio + RandomSigned() * .002f : RandomSigned() * 88f;
        float z = i % 3 == 0 ? dz + RandomSigned() * 2f : RandomSigned() * 88f;
        var faixa = new CostaCitizenRules.FaixaDaSonda(dx, dz, raio);
        bool antigo = CostaCitizenRules.DistanciaAoTrecho2(x, z, dx, dz, dx * dx + dz * dz) < raio * raio;
        Check(antigo == faixa.Dentro(x, z), "triagem pedestre preserva a decisão geométrica");
        comparacoes++;
        if (faixa.PodeAlcancar(x, z)) estreitamentos++;
    }
    Check(estreitamentos < comparacoes / 2, "sonda local evita a maioria das projeções na amostra dispersa");
    Console.WriteLine($"Sonda da frota: {comparacoes} projeções antes, {estreitamentos} depois na amostra sintética.");
    var valida = new CostaCitizenRules.FaixaDaSonda(1f, 1f, 1.5f);
    Check(!valida.Dentro(float.NaN, 0f) && !valida.Dentro(float.PositiveInfinity, 0f),
        "posição inválida não cria bloqueio");
}

Check(!CostaCitizenRules.Weekend(0, 1200) && CostaCitizenRules.Weekend(1200, 1200) &&
    CostaCitizenRules.Weekend(2400, 1200) && !CostaCitizenRules.Weekend(3600, 1200),
    "weekend bounded to two days");
Check(CostaCitizenRules.Weekend(8*1200, 1200) && !CostaCitizenRules.Weekend(double.NaN, 1200),
    "week wraps and invalid clock is rejected");
Check(CostaCitizenRules.PopulationBudget(18,12,13,0,false,false)==18, "mobile has extra bodies with spare capacity");
Check(CostaCitizenRules.PopulationBudget(18,12,13,1,true,false)<=12, "weekend does not override frame pressure");
Check(CostaCitizenRules.PopulationBudget(18,12,13,0,true,true)<=12, "rain reduces outdoor density");
Check(CostaCitizenRules.WitnessResponse(3,4)==1 &&
    Enumerable.Range(1,64).Select(id=>CostaCitizenRules.WitnessResponse(id,400)).Distinct().Count()==3,
    "nearby danger forces retreat; further witnesses vary");

// Testes das regras puras usadas pelo trânsito, população e economia do Dia 2.
for (int capacity = 1; capacity <= 40; capacity++)
for (int region = 0; region <= 5; region++)
for (int hour = 0; hour < 24; hour++)
{
    int normal = CostaCitizenRules.LimitarCidade(capacity / 2, capacity, region, hour, 0, false);
    int chuva = CostaCitizenRules.LimitarCidade(capacity / 2, capacity, region, hour, 1, false);
    Check(normal >= 1 && normal <= capacity && chuva >= 1 && chuva <= normal, "limite e chuva da população");
    for (int category = 0; category < 3; category++)
    {
        float valor = CostaCitizenRules.FatorDePreco(region, hour, .8f, true, category);
        Check(float.IsFinite(valor) && valor >= .90f && valor <= 1.14f, "cotação limitada nas três categorias");
    }
}
{
    const int carros = 16;
    const float dt = 1f / 60f;
    var ritmos = new CostaCitizenRules.RitmoDoTrafego[carros];
    var tempos = new float[carros];
    int maiorRajada = 0;
    for (int quadro = 0; quadro < 600; quadro++)
    {
        int neste = 0;
        for (int i = 0; i < carros; i++)
        {
            float passo = ritmos[i].Passo(i, .20f, dt);
            Check(passo >= 0f && passo <= .22f, "física distante mantém passo máximo");
            tempos[i] += passo;
            if (passo > 0f) neste++;
        }
        maiorRajada = Math.Max(maiorRajada, neste);
    }
    Check(maiorRajada < carros / 2, "reduz pico de consultas dos carros que saíram juntos do primeiro plano");
    for (int i = 0; i < carros; i++)
    {
        Check(tempos[i] >= 9.78f && tempos[i] <= 10.01f, "preserva tempo de simulação distante");
        Check(ritmos[i].Passo(i, 0f, dt) == dt, "volta imediatamente à simulação próxima");
    }
    Console.WriteLine($"Tráfego distante: pico de {maiorRajada}/{carros} passos no mesmo quadro (bancada C#).");
}

Check(CostaCitizenRules.IntervaloDeTrafego(41f * 41f, 1f, true) == 0f, "tráfego perto não perde ticks");
Check(CostaCitizenRules.IntervaloDeTrafego(60f * 60f, 0f, false) <
    CostaCitizenRules.IntervaloDeTrafego(80f * 80f, 0f, false), "distância reduz a frequência");
Check(CostaCitizenRules.IntervaloDeTrafego(80f * 80f, 1f, true) <= .22f &&
    CostaCitizenRules.IntervaloDeTrafego(float.NaN, 1f, true) == 0f, "intervalo válido e recuperação de entrada inválida");

Check(CostaCitizenRules.LimiteDeEventos(2, true, 0f) == 1, "mobile limita simultaneidade ambiental");
Check(CostaCitizenRules.LimiteDeEventos(2, false, .7f) == 1, "pressão corta novos eventos");
Check(CostaCitizenRules.LimiteDeEventos(20, false, 0f) == 2, "desktop mantém tipos simultâneos com teto");
Check(CostaCitizenRules.LimiteDeEventos(0, false, 0f) == 0, "eventos ambientais desativáveis");
var vias = new CostaCaminhoViario(7);
vias.Ligar(0, 1, 2f); vias.Ligar(1, 2, 2f); vias.Ligar(2, 5, 2f);
vias.Ligar(1, 3, 3f); vias.Ligar(3, 4, 3f); vias.Ligar(4, 5, 2f);
vias.Ligar(5, 6, 1f); vias.Ligar(0, 5, float.NaN);
int[] saida = new int[vias.Total];
int n = vias.Buscar(0, 6, saida);
Check(n == 5 && saida.Take(n).SequenceEqual(new[] {0, 1, 2, 5, 6}), "vias escolhem o caminho curto");
n = vias.Buscar(0, 6, saida, 1, 2);
Check(n == 6 && saida.Take(n).SequenceEqual(new[] {0, 1, 3, 4, 5, 6}), "interdição escolhe rota alternativa");
Check(vias.Buscar(6, 0, saida) == 0 && vias.Buscar(0, 6, new int[2]) == 0, "sentido e espaço de destino validados");
{
    // O último vizinho inserido é o primeiro visitado, não o vencedor de empate.
    var rede = new CostaCaminhoViario(6);
    rede.Ligar(0, 1, 1f); rede.Ligar(0, 2, 1f); rede.Ligar(0, 4, 9f);
    rede.Ligar(1, 4, 1f); rede.Ligar(2, 4, 1f); rede.Ligar(4, 0, .25f);
    Check(rede.Buscar(0, 4, saida) == 3 && saida[1] == 1, "desempate estável e melhoria de rota já aberta");
    rede.Ligar(1, 4, 3f); rede.Ligar(2, 4, float.NaN);
    Check(rede.Buscar(0, 4, saida) == 3 && saida[1] == 2, "recalcular custo sem manter aresta duplicada");
    Check(rede.Buscar(0, 4, saida, 2, 4) == 3 && saida[1] == 1 &&
        rede.Buscar(0, 4, saida) == 3 && saida[1] == 2, "interdição não altera o grafo");
    Check(rede.Buscar(0, 5, saida) == 0 && !rede.Ligado(0, 5), "ciclo sem destino alcançável");
    for (int i = 0; i < rede.Total; i++)
        for (int j = 0; j < rede.Total; j++)
            rede.Ligar(i, j, 1f);
    for (int i = 0; i < rede.Total; i++)
        for (int j = 0; j < rede.Total; j++)
            Check(i == j ? !rede.Ligado(i, j) : rede.Ligado(i, j) &&
                rede.Buscar(i, j, saida) == 2 && saida[0] == i && saida[1] == j, "crescimento preserva todas as ligações");
    long inicio = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 10000; i++) rede.Buscar(0, 5, saida, 0, 5);
    Check(GC.GetAllocatedBytesForCurrentThread() == inicio, "rotas reutilizam a mesma área de trabalho");
}

for (int c = 0; c < 3; c++)
{
    var estoque = CostaOfertaLocal.Ler(-1, -1, 100, c);
    float inicial = estoque.Fator(c);
    for (int venda = 0; venda < 100; venda++) estoque.Vender(c);
    Check(estoque.Estoque == 0 && estoque.Fator(c) > inicial, "escassez limita estoque e aumenta preço");
    var recuperado = CostaOfertaLocal.Ler(estoque.Valor, estoque.UltimoPeriodo, 99, c);
    Check(recuperado.Estoque == 0 && recuperado.Procura == estoque.Procura, "montagem do save retém estado com relógio recuado");
    recuperado.Repor(200, c);
    Check(recuperado.Estoque == CostaOfertaLocal.Capacidade(c) && recuperado.Procura == 0,
        "reposição após ausência é limitada à capacidade");
}

// Em calçadas com várias duplas independentes, a primeira vaga elegível
// não pode monopolizar toda a simulação ao terminar o intervalo de descanso.
foreach (int vagas in new[] { 24, 36, 52 })
foreach (double intervalo in new[] { 2.2d, 3.8d })
{
    var grupo = new VizinhosDeTeste(vagas);
    var roda = new CostaRodaDeConversa(vagas);
    for (int i = 0; i < vagas; i += 2) grupo.Ligar(i, i + 1);
    for (int passo = 0; passo < 3 * vagas / 2; passo++)
    {
        double agora = 10d + passo * intervalo;
        Check(roda.Formar(grupo, agora, false, out int a, out int b, out int c), "dupla disponível");
        Check(a / 2 == b / 2 && a != b && c == -1 && grupo.Fim[a] + 9d < agora &&
            grupo.Fim[b] + 9d < agora, "preserva distância, descanso e orçamento sem terceiro");
        grupo.Registrar(a, b, agora);
    }
    Check(grupo.Consultas <= 3 * (3 * vagas / 2), "não consultar a rua inteira para unir vizinhos");
    for (int i = 0; i < vagas; i++) Check(grupo.Vezes[i] == 3, "todas as duplas tiveram a mesma vez");
}
{
    var roda = new CostaRodaDeConversa(4);
    var grupo = new VizinhosDeTeste(4);
    Check(!roda.Formar(grupo, 20, true, out int a, out int b, out int c) &&
        a == -1 && b == -1 && c == -1 && grupo.Caminhos == 6,
        "sem contato, cada par examinado no máximo uma vez");
    grupo.Ligar(0, 1);
    grupo.Registrar(0, 1, 20);
    Check(!roda.Formar(grupo, 33, false, out _, out _, out _), "não antecipar intervalo da dupla");
    grupo.Ligar(0, 2);
    Check(roda.Formar(grupo, 34, false, out a, out b, out c) && a == 0 && b == 2 && c == -1,
        "preferir outro vizinho em vez de repetir uma conversa");
    grupo.Fim[2] = 50;
    Check(roda.Formar(grupo, 35, true, out a, out b, out c) && a == 1 && b == 0 && c == -1,
        "dupla anterior continua válida quando isolada");
    grupo.Ligar(0, 3);
    roda.Reiniciar();
    Check(roda.Formar(grupo, 36, true, out a, out b, out c) && a == 0 && b == 3 && c == 1,
        "volta ao solo limpa a vez e permite um trio sem duplicação");
    grupo.Fim[0] = 55;
    Check(!roda.Formar(grupo, 37, true, out _, out _, out _), "fila não reutiliza vagas inativas");
    long inicio = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 10000; i++)
        roda.Formar(grupo, 80, true, out _, out _, out _);
    Check(GC.GetAllocatedBytesForCurrentThread() == inicio, "fila social não aloca por rodada");
}

SantaLuzVivaSmokeTests.Executar(Check);
Console.WriteLine($"Citizen rules: {checks} verificações concluídas.");

sealed class VizinhosDeTeste : ICostaVizinhos
{
    private readonly bool[,] ligados;
    private readonly int[] ultimo;
    internal readonly int[] Vezes;
    internal readonly double[] Fim;
    internal int Consultas, Caminhos;

    internal VizinhosDeTeste(int n)
    {
        ligados = new bool[n, n];
        ultimo = new int[n];
        Vezes = new int[n];
        Fim = new double[n];
    }

    internal void Ligar(int a, int b) => ligados[a, b] = ligados[b, a] = true;
    internal void Registrar(int a, int b, double agora)
    {
        Fim[a] = Fim[b] = agora + 4d;
        ultimo[a] = b + 1;
        ultimo[b] = a + 1;
        Vezes[a]++;
        Vezes[b]++;
    }
    public bool Disponivel(int vaga, double agora)
    {
        Consultas++;
        return Fim[vaga] + 9d < agora;
    }
    public bool UltimaDupla(int a, int b) => ultimo[a] == b + 1 || ultimo[b] == a + 1;
    public bool SemParede(int a, int b) => true;
    public bool AoAlcance(int a, int b, int outro)
    {
        Caminhos++;
        return a != b && b != outro && ligados[a, b];
    }
}
