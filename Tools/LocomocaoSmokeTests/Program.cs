using CostaLivre;
using UnityEngine;
using static CostaLivre.CostaLocomocao;

int verificacoes = 0;
void Confere(bool ok, string nome)
{
    verificacoes++;
    if (!ok) throw new Exception(nome);
}

var pulso = new Pulso();
pulso.Registrar(71, 1, 0);
Confere(pulso.Ler(71, 0, 0, false) == (1, 0), "toque breve no quadro");
Confere(pulso.Ler(71, 0, 0, false) == default, "não repetir o toque");
pulso.Registrar(75, 0, 1);
Confere(pulso.Ler(76, 0, 0, false) == default, "sem herança de pausa");
pulso.Registrar(80, 0, 1);
Confere(pulso.Ler(80, 0, 0, true) == default, "toque na tela tem precedência");
pulso.Registrar(81, 0, 1);
Confere(pulso.Ler(81, -1, 0, false) == (-1, 0), "entrada mantida tem precedência");
Confere(pulso.Ler(82, float.NaN, 1, true) == default, "entrada inválida não desloca");

foreach (bool analogico in new[] { false, true })
{
    var corrida = new Corrida();
    Confere(corrida.Ler(!analogico, analogico, 1, 3), "iniciar corrida");
    Confere(!corrida.Ler(!analogico, analogico, 1, 0), "fim do fôlego");
    for (int i = 1; i < 125; i++)
        Confere(!corrida.Ler(!analogico, analogico, 1, i * .01f), "sem soluços ao recuperar");
    Confere(corrida.Ler(!analogico, analogico, 1, 1.25f), "retomar após recuperar");
    Confere(corrida.Ler(!analogico, analogico, .8f * .8f, 2), "histerese da corrida");
    Confere(!corrida.Ler(false, analogico, .6f * .6f, 2), "soltar corrida");
}

var salto = new SaltoLocal();
Confere(!salto.Consumir(.01f, true, false), "sem coyote ao surgir no ar");
Confere(salto.Consumir(.11f, false, true), "reter pedido até o chão");
Confere(!salto.Consumir(.12f, false, false), "um salto por borda");
Confere(!salto.Consumir(.13f, true, false), "sem salto duplo");
Confere(!salto.Consumir(.28f, false, true), "pedido expirado");
Confere(salto.Consumir(.36f, true, false), "coyote após último apoio");
Confere(!PodePular(1, 2, .85f, false, false), "tempo de coyote expirado");
Confere(!PodePular(1, 2, .99f, true, true), "postura bloqueada");

float piorErroVoo = 0, menor = 100f, maior = -1f, piorAntes = 0f;
foreach (int hz in new[] { 10, 15, 24, 30, 45, 60, 90, 120, 144, 240 })
{
    float dt = 1f / hz;
    foreach (var (inicio, g) in new[] { (5.8f, 19f), (5.8f, 8.5f), (6f, 17f) })
    {
        float y = 0, v = inicio, antigo = 0;
        for (int i = 1; i <= hz; i++)
        {
            y += Queda(ref v, g, dt);
            antigo += v * dt; // Euler usado no Dia 3, mesmas condições sem contato.
            float t = i * dt, esperado = inicio * t - g * t * t * .5f;
            piorErroVoo = Math.Max(piorErroVoo, Math.Abs(y - esperado));
            piorAntes = Math.Max(piorAntes, Math.Abs(antigo - esperado));
            Confere(Math.Abs(y - esperado) < .0001f, "integração vertical");
        }
    }

    float x = 0, vx = 0;
    for (int i = 0; i < hz; i++)
    {
        Passo p = Integrar(vx, 0, 7.3f, 0, 7.3f, 32f, dt, true, false, false);
        Confere(p.X > 0f && p.Vx >= vx && p.Vx <= 7.3001f, "partida sem quadro morto");
        x += p.X;
        vx = p.Vx;
    }
    menor = Math.Min(menor, x);
    maior = Math.Max(maior, x);

    float parada = 0;
    for (int i = 0; i < hz; i++)
    {
        Passo p = Integrar(vx, 0, 0, 0, 7.3f, 48f, dt, true, true, false);
        Confere(p.X >= 0f && p.Vx <= vx && p.Vx >= 0, "freio sem marcha a ré");
        parada += p.X;
        vx = p.Vx;
    }
    Confere(vx == 0f && parada > .43f && parada < .56f, "parada controlada");

    float z = 0;
    vx = 5f;
    for (int i = 0; i < hz; i++)
    {
        var p = Integrar(vx, z, -5f, 3f, 5f, 39f, dt, true, true, false);
        Confere(p.Vx * p.Vx + p.Vz * p.Vz <= 25.0001f, "mudança de direção limitada");
        vx = p.Vx;
        z = p.Vz;
    }
    Confere(vx < -4.2f && z > 2.5f, "virada diagonal");

    CostaCameraAPe cam = default;
    cam.Nivelar(0f, true, dt, true);
    float estabilizar = cam.Nivelar(.20f, true, dt, false);
    Confere(estabilizar < 0f && estabilizar > -.2f, "suavização de degrau");
    for (int i = 1; i < hz; i++)
        estabilizar = cam.Nivelar(.20f, true, dt, false);
    Confere(Math.Abs(estabilizar) < .0001f, "câmera fica nivelada");
    Confere(cam.Nivelar(2f, true, dt, false) == 0f, "teleporte");
    Confere(cam.Nivelar(2.15f, false, dt, false) == 0f, "salto sem arrasto");
    float braco = CostaCameraAPe.Braco(3.65f, 3.65f, .21f, dt, false, false, .45f);
    Confere(braco <= .21f, "recolhimento imediato no obstáculo");
    for (int i = 0; i < hz; i++)
    {
        float proximo = CostaCameraAPe.Braco(braco, 3.65f, 4.1f, dt, false, false, .45f);
        Confere(proximo >= braco && proximo <= 3.65f, "reabertura monotônica");
        braco = proximo;
    }
    Confere(braco > 3.63f, "braço se recupera");
}
Confere(maior - menor < .0001f, "distância de arranque por taxa de quadros");
Confere(TetoDaTransicao(4.4f, 7.3f, 7.3f, false) == 4.4f, "host, mira e agachado mantêm teto rígido");
Confere(TetoDaTransicao(4.4f, 7.3f, 18f, true) == 7.3f, "impulso residual não excede corrida");
Confere(TetoDaTransicao(4.4f, 7.3f, 2f, true) == 4.4f, "não limita retomada da caminhada");
Confere(TetoDaTransicao(4.4f, 7.3f, float.NaN, true) == 4.4f, "velocidade inválida não amplia teto");
float transicaoMenor = float.MaxValue, transicaoMaior = 0f;
foreach (int hz in new[] { 10, 15, 30, 60, 120, 240 })
{
    const float corrida = 7.3f, caminhada = 4.4f;
    float vx = corrida, x = 0, dt = 1f / hz;
    for (int i = 0; i < hz; i++)
    {
        float teto = TetoDaTransicao(caminhada, corrida, vx, true);
        var p = Integrar(vx, 0f, caminhada, 0f, teto, 35f, dt, true, true, false);
        Confere(p.Vx <= vx && p.Vx >= caminhada && p.X <= teto * dt, "soltar corrida desacelera sem criar impulso");
        if (i == 0) Confere(p.X > caminhada * dt, "soltar corrida preserva a suavidade do primeiro passo");
        vx = p.Vx;
        x += p.X;
    }
    Confere(vx - caminhada < .001f && x - caminhada < .25f, "caminhada retomada sem deslize longo");
    transicaoMenor = Math.Min(transicaoMenor, x);
    transicaoMaior = Math.Max(transicaoMaior, x);
}
Confere(transicaoMaior - transicaoMenor < .001f, "transição de corrida independe da taxa de quadros");


var gerador = new Random(184);
for (int i = 0; i < 25000; i++)
{
    float max = .1f + (float)gerador.NextDouble() * 9f;
    float dt = .001f + (float)gerador.NextDouble() * .15f;
    var p = Integrar(gerador.Next(-12, 13), gerador.Next(-12, 13), gerador.Next(-12, 13),
        gerador.Next(-12, 13), max, 37, dt, i % 7 != 0, i % 3 == 1, i % 11 == 0);
    Confere(p.X * p.X + p.Z * p.Z <= max * max * dt * dt + 1e-5f, "deslocamento limitado");
    Confere(p.Vx * p.Vx + p.Vz * p.Vz <= max * max + .0001f, "velocidade final limitada");
}
Confere(Livre(.18f, -.05f, .18f, -.05f) && !Livre(.18f, -.05f, 0f, -.05f), "bloqueio de um eixo");
Confere(Integrar(0, 0, 5, 0, 6, 32, 0f, true, false, false).X == 0f, "pausa");
Confere(Trechos(0) == 1 && Trechos(.30f) == 2 && Trechos(100) == 16, "orçamento de colisão");

var cc = new CharacterController();
cc.contatos.Enqueue(CollisionFlags.Above | CollisionFlags.Sides);
cc.contatos.Enqueue(CollisionFlags.Below);
cc.contatos.Enqueue(CollisionFlags.None);
var hit = HarborRun.TestarPasso(cc, new(.6f, .45f, 0), 0);
Confere(hit == (CollisionFlags.Above | CollisionFlags.Sides), "somente último apoio");
Confere(cc.passos.Count == 3 && cc.passos[0].y > 0 && cc.passos[1].y == 0f && cc.passos[2].y == 0f,
    "teto interrompe subida sem cancelar lateral");
foreach (var (piso, inclinacao, degrau, apoio) in new[]
    { (-.22f, 1f, .25f, true), (-.22f, 1f, .15f, false), (-.35f, 1f, .25f, false),
      (-.22f, .5f, .25f, false), (-.2f, 1f, 0f, false) })
{
    Physics.piso = piso;
    Physics.inclinacao = inclinacao;
    cc = new CharacterController();
    cc.contatos.Enqueue(CollisionFlags.None);
    cc.contatos.Enqueue(CollisionFlags.Below);
    hit = HarborRun.TestarPasso(cc, new(.1f, -.02f, 0), degrau);
    Confere(hit.HasFlag(CollisionFlags.Below) == apoio && cc.passos.Count == (apoio ? 2 : 1), "descer sem colar no vazio");
}

Physics.sondas = 0;
Physics.parede = 4f;
Application.isMobilePlatform = true;
HarborRun teste = new();
for (int frame = 0; frame < 600; frame++)
    teste.TestarOmbro(frame / 60f);
Confere(Physics.sondas <= 101, "ombro sem consulta contínua");
int n = Physics.sondas;
Physics.parede = .75f;
Confere(teste.TestarOmbro(11f) == 1f && teste.TestarOmbro(11.11f) == -1f, "evitar quina");
Confere(teste.TestarOmbro(11.8f, true) == -1f, "não cruzar ombros em cobertura");
Physics.parede = 4f;
Confere(teste.TestarOmbro(12f) == -1f && teste.TestarOmbro(12.4f) == 1f, "retorno à preferência");
CostaCameraAPe ombro = default;
Confere(ombro.Trocar(1f, 1f) == -1 && !ombro.Sondar(2.59f, false, false) &&
    ombro.Sondar(2.61f, false, false), "respeitar escolha manual");
Physics.parede = .24f;
Confere(HarborRun.TestarBraco(4f) <= .24f, "impacto próximo");

float EmTaxa(float hz)
{
    float v = 0f, passo = 1f / hz;
    int passos = (int)Math.Round(0.5f * hz);
    for (int i = 0; i < passos; i++)
    {
        float prox = CostaCameraAPe.Aproximar(v, 1f, 12f, passo);
        Confere(prox >= v - 1e-6f && prox <= 1f + 1e-6f, "espiada sem overshoot");
        v = prox;
    }
    return v;
}
float e30 = EmTaxa(30f), e60 = EmTaxa(60f), e144 = EmTaxa(144f);
Confere(Math.Abs(e30 - e60) < 1e-3f && Math.Abs(e60 - e144) < 1e-3f && e60 > .99f,
    "convergência de câmera independente de dt");
Confere(CostaCameraAPe.Aproximar(float.NaN, 1f, 12f, .016f) == 1f &&
    CostaCameraAPe.Aproximar(.5f, 0f, 12f, float.NaN) == 0f, "aproximação segura em NaN");

float soma = 0f;
long inicioBytes = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 100000; i++)
    soma += Integrar(i % 5, i % 6, 3, 2, 6, 32f, .016f, true, false, false).X;
long bytes = GC.GetAllocatedBytesForCurrentThread() - inicioBytes;
Confere(bytes == 0 && soma > 0, "sem alocações na integração");
Console.WriteLine($"Salto isolado por 1s (10–240 Hz), desvio máx. em m: Euler {piorAntes:F6}, integral {piorErroVoo:F6}. Arranque: {menor:F6}–{maior:F6} m.");
Console.WriteLine($"Ombro, 600 quadros livres no perfil móvel: {n} consultas na bancada contra 1200 antes. 100 mil integrações: {bytes} B.");
Console.WriteLine($"Locomoção: {verificacoes} verificações C# com contatos injetados; sem Unity/PhysX.");
