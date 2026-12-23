using TomCinema = CostaLivre.CostaPerseguicaoCinema.Tom;
// Fora do Player; requer só .NET 8. A partir da raiz do repositório (shell POSIX):
// d=$(mktemp -d); dotnet new console -f net8.0 -o "$d" --no-restore
// cp Tools/CameraSmokeTests/Program.cs Assets/HarborPrototype/Costa{CameraViaria,Desfoque,PerseguicaoCinema}.cs "$d/"
// dotnet run -c Release --project "$d"
using System;
using CostaLivre;

int checks = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException(description);
    checks++;
}
bool Near(float a, float b) => Math.Abs(a - b) < .0002f;
CostaCameraViaria Drive(int hz, float speed, float turn, float drift, float steer, float road, float comfort)
{
    CostaCameraViaria state = default;
    for (int i = 0; i < hz; ++i)
        state.Avancar(1f / hz, speed, turn, drift, steer, road, comfort);
    return state;
}

// O seletor exibe o valor ativo mesmo quando o preset é automático.
Check(CostaDesfoque.Percentual(30, 2, 0, false, false, false, 0) == 14, "30 FPS com desfoque automático");
Check(CostaDesfoque.Mudou(false, 0, 0), "zero explícito deve substituir o padrão automático");
Check(!CostaDesfoque.Mudou(true, 0, 0), "opção idêntica não precisa regravar");
foreach (int fps in new[] { 30, 45, 60, 90, 120 })
{
    Check(CostaDesfoque.Percentual(fps, 3, 0, false, false, true, 0) == 0, "desligado permanece desligado");
    Check(CostaDesfoque.Percentual(fps, 3, 0, false, false, true, 25) == 25, "preferência explícita");
}
Check(CostaDesfoque.Percentual(30, 2, 2, false, false, false, 0) == 0 &&
      CostaDesfoque.Percentual(30, 2, 0, true, false, false, 0) == 0 &&
      CostaDesfoque.Percentual(30, 2, 0, false, true, false, 0) == 0, "sem padrão caro sob pressão ou preset leve");

// Sem alvo consultado, o automático só pode ficar zerado quando a política
// antiga já o desativava. A preferência manual da câmera não depende dos Hz.
foreach (int fps in new[] { -1, 0, 1, 24, 30, 33, 34, 45, 60, 90, 120 })
foreach (int perfil in new[] { 0, 1, 2, 3, 4 })
foreach (int pressao in new[] { 0, 1, 2, 3 })
foreach (bool extremo in new[] { false, true })
foreach (bool leve in new[] { false, true })
{
    int alvo = CostaDesfoque.AutomaticoPossivel(perfil, pressao, extremo, leve) ? fps : 0;
    int esperado = fps is > 0 and <= 33 && perfil >= 2 && pressao < 2 && !extremo && !leve ? 14 : 0;
    Check(CostaDesfoque.Percentual(alvo, perfil, pressao, extremo, leve, false, 0) == esperado,
        "automático sem ler Hz quando o perfil não permite");
    foreach (int escolha in new[] { -1, 0, 14, 25, 100, 101 })
        Check(CostaDesfoque.Percentual(0, perfil, pressao, extremo, leve, true, escolha) == Math.Clamp(escolha, 0, 100),
            "manter desfoque manual sem ler Hz da tela");
}

Check(CostaCameraViaria.PesoDoPortal(0f, 1f, 2f) == 1f, "portal center");
foreach (var point in new[] { (9f, 1f, 2f), (0f, 15f, 2f), (0f, 1f, 7f), (0f, -2f, 2f), (float.NaN, 0f, 0f) })
    Check(CostaCameraViaria.PesoDoPortal(point.Item1, point.Item2, point.Item3) == 0f, "portal outside");
float expectedPortal = 1f - (float)Math.Exp(-1.85f);
foreach (int hz in new[] { 24, 30, 45, 60, 90, 120, 144 })
{
    float level = 0f;
    for (int i = 0; i < hz; ++i)
        level = CostaCameraViaria.AdaptarPortal(level, 1f, 1f / hz);
    Check(Near(level, expectedPortal), "portal adaptation must not depend on refresh rate");
    for (int i = 0; i < hz; ++i)
        level = CostaCameraViaria.AdaptarPortal(level, 0f, 1f / hz);
    Check(Near(level, expectedPortal * (float)Math.Exp(-3.6f)), "daylight recovery");
}
// A vista atravessa a mesma faixa física, mas o céu e a rua atrás da
// câmera já não recebem a compensação da galeria. Nenhum recorte angular duro.
foreach (float distancia in new[] { 3f, 5.45f, 9f, 17f })
{
    float anterior = 1f;
    for (int grau = 0; grau <= 1800; grau++)
    {
        float avanco = MathF.Cos(grau * MathF.PI / 1800f) * distancia;
        float peso = CostaCameraViaria.PesoDaVistaDoPortal(avanco, distancia * distancia);
        Check(peso <= anterior && anterior - peso < .011f, "transição angular contínua");
        if (grau <= 300) Check(peso == 1f, "vista frontal conserva a abertura");
        if (grau >= 640) Check(peso == 0f, "olhar fora da galeria não ativa a compensação");
        anterior = peso;
    }
}
Check(CostaCameraViaria.PesoDaVistaDoPortal(float.NaN, 25f) == 0f &&
    CostaCameraViaria.PesoDaVistaDoPortal(4f, float.PositiveInfinity) == 0f &&
    CostaCameraViaria.PesoDaVistaDoPortal(4f, 0f) == 0f, "vista inválida não altera o EV");
Check(CostaCameraViaria.AtenuarVistaDoPortal(float.NaN, .45f, 0f) == .45f &&
    CostaCameraViaria.AtenuarVistaDoPortal(.45f, 0f, float.NaN) == .45f &&
    Near(CostaCameraViaria.AtenuarVistaDoPortal(.5f, 0f, 2f), .39f), "primeira amostra, pausa e quadro longo");
foreach (int hz in new[] {15, 30, 60, 120})
{
    float dt = 1f / hz, olha = 1f;
    for (int i = 0; i < hz; i++)
    {
        float passo = CostaCameraViaria.AtenuarVistaDoPortal(olha, 0f, dt);
        Check(passo >= 0f && olha-passo <= 1.1001f*dt, "giro sem piscar");
        olha = passo;
    }
    Check(olha == 0f, "giro assentado não carrega a abertura anterior");
}
Check(CostaCameraViaria.FolgaDaLente(1f, 5f) == 0f &&
      CostaCameraViaria.FolgaDaLente(5f, 5f) == 1f, "cinematic lens in a tight/open path");
float previousLens = 0f;
for (int i = 0; i <= 100; i++)
{
    float value = CostaCameraViaria.FolgaDaLente(i * .05f, 5f);
    Check(value >= previousLens && value <= 1f, "camera clearance blend must be bounded and monotone");
    previousLens = value;
}

var reference = Drive(60, 25f, 42f, 5f, 8f, 0f, .65f);
Check(reference.Curva > 0f && reference.Lado > 0f, "the bend must become visible");
foreach (int hz in new[] { 24, 30, 45, 60, 90, 120, 144 })
{
    var car = Drive(hz, 25f, 42f, 5f, 8f, 0f, .65f);
    var left = Drive(hz, 25f, -42f, -5f, -8f, 0f, .65f);
    Check(Near(car.Curva, reference.Curva) && Near(car.Lado, reference.Lado) &&
        Near(car.Lente, reference.Lente) && Near(car.Horizonte, reference.Horizonte) &&
        Near(car.Elevacao, reference.Elevacao), "refresh rate changed the response");
    Check(Near(car.Curva, -left.Curva) && Near(car.Lado, -left.Lado) &&
        Near(car.Horizonte, left.Horizonte) && Near(car.Elevacao, left.Elevacao), "asymmetric corner");
    var road = Drive(hz, 60f, 0f, 0f, 0f, 1f, 1f);
    var city = Drive(hz, 60f, 0f, 0f, 0f, 0f, 1f);
    Check(road.Horizonte > city.Horizonte && road.Lente > city.Lente &&
        road.Lente <= 3f && road.Lado == 0f, "straight road framing");
    Check(Drive(hz, 22f, 0f, -14f, 0f, 0f, 1f).Curva < 0f, "measured path");
    Check(Drive(hz, 22f, 255f, 0f, 0f, 0f, 1f).Curva == 0f, "network yaw jump");
    Check(Drive(hz, -8f, 42f, 5f, 8f, 1f, 1f).Lente == 0f, "reverse");
    Check(Drive(hz, 2f, 42f, 5f, 8f, 1f, 1f).Curva == 0f, "parking");
    car.Avancar(0f, 0f, 0f, 0f, 0f, 0f, 1f);
    Check(Near(car.Lado, reference.Lado), "pause");
    for (int i = 0; i < hz; ++i) car.Avancar(1f / hz, 0f, 0f, 0f, 0f, 0f, 1f);
    Check(Math.Abs(car.Curva) < .04f && Math.Abs(car.Lado) < .002f, "free look did not settle");
    left.Avancar(1f / hz, 40f, -45f, -8f, -12f, 0f, 0f);
    Check(left.Curva == 0f && left.Lado == 0f && left.Lente == 0f && left.Horizonte == 0f &&
        left.Elevacao == 0f, "reduced motion");
    var brake = Drive(hz, 39f, 0f, 0f, 0f, 1f, 1f);
    Check(brake.Frenagem == 0f, "no false brake on cruise");
    for (int i = 1; i <= hz; ++i)
        brake.Avancar(1f / hz, 39f - 10f * i / hz, 0f, 0f, 0f, 1f, 1f);
    Check(Near(brake.Frenagem, .5f * (1f - (float)Math.Exp(-10))), "brake damping per second");
    brake.Avancar(1f / hz, 28f, 0f, 0f, 0f, 1f, 0f);
    Check(brake.Frenagem == 0f, "comfort override");
    brake.Avancar(1f / hz, 44f, 0f, 0f, 0f, 1f, 1f);
    brake.Avancar(1f / hz, 15f, 0f, 0f, 0f, 1f, 1f);
    Check(brake.Frenagem == 0f, "correction is not braking");
    brake.Avancar(.6f, 8f, 0f, 0f, 0f, 1f, 1f);
    Check(brake.Frenagem == 0f, "hitch is not braking");
    float exposure = -.73f;
    for (int i = 0; i < hz; ++i)
    {
        float next = CostaCameraViaria.Adaptar(exposure, .65f, 1f, 1f / hz);
        Check(next >= exposure && next <= .65f, "exposure overshoot");
        exposure = next;
    }
    Check(Near(exposure, (float)(.65 - 1.38 * Math.Exp(-6))), "exposure rate");
    foreach (bool entering in new[] { false, true })
    {
        float duration = entering ? 1.10f : .58f;
        float last = entering ? 0f : 1f, previous = last;
        for (int i = 0; i <= Math.Ceiling(duration * hz); ++i)
        {
            float time = Math.Min(1f, i / (duration * hz));
            float body = CostaCameraViaria.Travessia(entering, time);
            float eye = CostaCameraViaria.Cabine(entering, time);
            Check(entering ? body >= last && eye >= previous : body <= last && eye <= previous, "door direction");
            Check(Math.Abs(eye - previous) * hz < 3f && Math.Abs(body - last) * hz < 2.7f, "door cut");
            if (entering && time <= .40f) Check(eye == 0f, "cancel left camera inside");
            last = body;
            previous = eye;
        }
        Check(last == (entering ? 1f : 0f) && previous == last, "handover not complete");
    }
}

float carWind = 0f, bikeWind = 0f, window = 0f, seat = 0f;
for (int i = 0; i <= 1000; ++i)
{
    float speed = i * .08f;
    float a = CostaCameraViaria.Vento(speed, false);
    float b = CostaCameraViaria.Vento(speed, true);
    Check(a >= carWind && b >= bikeWind && a <= b && b <= 1f, "wind envelope");
    if (speed < 4.5f) Check(a == 0 && b == 0, "low-speed wind");
    carWind = a; bikeWind = b;
    var (w, s) = CostaCameraViaria.Arco(i * .001f);
    Check(w >= window && s >= seat && s <= w && w <= 1f, "window and seat path");
    Check(w - window < .0021f && s - seat < .003f, "arc jerk");
    window = w; seat = s;
}
Check(window == 1f && seat == 1f && carWind == .7f && bikeWind == 1f, "endpoints");
Check(CostaCameraViaria.Vento(float.NaN, true) == 0f, "invalid speed");
Check(CostaCameraViaria.Adaptar(-.28f, -.28f, 1f, .016f) == -.28f, "false exposure pulse");
Check(CostaCameraViaria.Adaptar(.12f, -.2f, 0f, 0f) == -.2f, "reference when idle");
Check(CostaCameraViaria.Adaptar(float.NaN, .3f, 1f, .033f) == .3f, "invalid exposure");
reference.Avancar(.02f, float.NaN, 1f, 1f, 1f, 0f, 1f);
Check(reference.Curva == 0f && reference.Lente == 0f, "invalid trajectory");

var jitter = new Random(8724);
for (int i = 0; i < 25000; ++i)
{
    float Value() => (float)(jitter.NextDouble() * 2 - 1);
    reference.Avancar(Math.Abs(Value()) * .4f, Value() * 80f, Value() * 240f, Value() * 180f,
        Value() * 13f, Value() * 2f, Value() * 1.8f);
    Check(Math.Abs(reference.Curva) <= 15f && Math.Abs(reference.Lado) <= .46f &&
        reference.Lente is >= 0f and <= 3f && reference.Horizonte is >= -1.14f and <= 3.55f &&
        reference.Elevacao is >= 0f and <= .38f, "trajectory exceeded visual budget");
}
Console.WriteLine($"{checks} camera, exposure and wind checks OK (pure C#, no rendering).");

int baseline = checks;
foreach (int hz in new[] { 10, 15, 20, 24, 30, 45, 60, 90, 120, 144 })
{
    CostaManobraViaria manobra = default;
    float dt = 1f / hz;
    for (int i = 0; i < hz; i++)
    {
        manobra.LerMarcha(dt, i % 2 == 0 ? -.8f : .01f, false, false);
        Check(!manobra.Re, "pulsos de freio não viram a câmera");
    }
    for (int i = 0; i < hz; i++) manobra.LerMarcha(dt, -4f, false, false);
    Check(manobra.Re && manobra.PesoDeRe > .97f, "ré confirmada");
    for (int i = 0; i < hz; i++) manobra.LerMarcha(dt, .27f, false, false);
    Check(manobra.Re, "balanço de estacionamento");
    Check(manobra.Arco(179f) == 179f && manobra.Arco(-177f) == 183f, "continuidade no limite angular");
    manobra.LerMarcha(dt, -.01f, true, false);
    Check(manobra.Arco(-178f) == -178f && manobra.Arco(177f) == -183f, "retorno do controle manual");
    Check(manobra.Arco(111f) == 111f, "libera o arco ao retomar");
    for (int i = 0; i < hz; i++) manobra.LerMarcha(dt, 6f, false, false);
    Check(!manobra.Re && manobra.PesoDeRe < .018f, "frente retomada");
    manobra.Colisao(28f, -.95f, 1.14f);
    for (int i = 0; i < hz; i++)
    {
        var (lado, altura, recuo) = manobra.Impacto(dt, 1f);
        Check(lado is >= -.18f and <= 0f && altura is >= 0f and <= .12f && recuo is >= 0f and <= .27f, "pulso limitado");
        if (i == 0) Check(lado < 0f && altura > 0f && recuo > 0f, "resposta direcional");
        if ((i + 1) * dt > .49f) Check(lado == 0f && recuo == 0f, "pulso terminou");
        float antes = manobra.Desvio;
        float alto = manobra.MedirDesvio(dt, 4.4f, 1.18f, .7f);
        Check(alto >= antes && alto <= .70001f, "elevação na parede");
    }
    Check(Near(manobra.Desvio, .7f * (1f - (float)Math.Exp(-14f))), "filtro por tempo");
    for (int i = 0; i < hz; i++) manobra.MedirDesvio(dt, 4.4f, 5f, .7f);
    Check(manobra.Desvio == 0f, "liberar segunda varredura");
    manobra.Colisao(24f, 1f, 1f);
    Check(manobra.Impacto(dt, 0f) == default && manobra.Impacto(dt, 1f) == default, "desativar tremor sem pulso residual");
    manobra.Colisao(19f, 1f, 1f);
    manobra.MedirDesvio(dt, 4f, 1f, 1f);
    manobra.LerMarcha(dt, -7f, false, true);
    Check(manobra.Desvio == 0f && !manobra.Re && manobra.Impacto(dt, 1f) == default, "movimento reduzido");
}
foreach (int hz in new[] { 10, 15, 30, 45, 60, 90, 120 })
{
    CostaManobraViaria manobra = default;
    manobra.Colisao(28f, .6f, 1f);
    float recuo = 0f;
    for (int i = 0; i < hz / 5; i++) recuo = manobra.Impacto(1f / hz, 1f).recuo;
    float t = .20f / .073f;
    Check(Near(recuo, .27f * t * (float)Math.Exp(1f - t)), "mesmo pulso em diferentes taxas");
}

CostaManobraViaria stress = default;
for (int i = 0; i < 25000; i++)
{
    float Valor() => (float)jitter.NextDouble() * 2f - 1f;
    float dt = Valor() * .35f;
    stress.LerMarcha(dt, Valor() * 60f, i % 7 == 0, i % 97 == 0);
    stress.Colisao(Valor() * 35f, Valor(), 1.15f);
    var pulso = stress.Impacto(dt, Valor() * 1.4f);
    float contorno = stress.MedirDesvio(dt, Valor() * 6f, Valor() * 10f, Valor() * 1.4f);
    Check(contorno is >= 0f and <= 1f && Math.Abs(stress.Arco(Valor() * 180f)) <= 215f &&
        stress.PesoDeRe is >= 0f and <= 1f && Math.Abs(pulso.lado) <= .180001f && pulso.recuo <= .270001f, "limites de manobra");
}
stress.LerMarcha(float.NaN, 9f, false, false);
Check(stress.Arco(float.NaN) == 0f && stress.Desvio == 0f && stress.Impacto(.03f, 1f) == default, "entrada inválida");
Console.WriteLine($"{checks - baseline} verificações de manobra, batida e desvio de câmera, sem consultas à cena.");

// A curva é lida uma vez por quadro. Um toque breve não deve puxar a
// imagem, mas uma mudança de direção sustentada deve trocar o enquadramento.
foreach (int hz in new[] { 24, 30, 45, 60, 90, 120, 144 })
{
    float dt = 1f / hz;
    var curva = new CostaCameraViaria();
    curva.Avancar(dt, 21f, 0f, 0f, 12f, 0f, 1f);
    Check(curva.Curva > 0f && curva.Curva < 7.92f * (1f - MathF.Exp(-6.3f * dt)), "toque de um quadro");
    for (int n = 0; n < hz; n++)
    {
        float antes = curva.Curva;
        curva.Avancar(dt, 21f, 0f, 0f, 12f, 0f, 1f);
        Check(curva.Curva >= antes && curva.Curva <= 7.921f, "entrada progressiva sem ultrapassar");
    }
    for (int n = 0; n < hz / 3; n++) curva.Avancar(dt, 21f, 0f, 0f, -12f, 0f, 1f);
    Check(curva.Curva < -6f && curva.Lado < 0f, "saída em S");
    curva.Avancar(dt, 21f, 0f, 0f, -12f, 0f, 0f);
    curva.Avancar(dt, 21f, 0f, 0f, 0f, 0f, 1f);
    Check(curva.Curva == 0f && curva.Lado == 0f, "não deixar impulso ao reduzir movimento");
    var deriva = Drive(hz, 24f, 0f, 12f, -13f, 0f, 1f);
    Check(deriva.Curva > 6f && deriva.Lado > 0f, "contravolante não esconde a trajetória");
    var reduzida = Drive(hz, 24f, 0f, 12f, -13f, 0f, .25f);
    Check(Near(reduzida.Curva, deriva.Curva * .25f), "balanço governado pelo ajuste existente");
}
// O editor de perseguições é apresentação, não uma segunda máquina de autoridade.
var rotaCinema = new CostaPerseguicaoCinema.Rota();
Check(!rotaCinema.Escolher(100, 104), "começa pelo destino mais próximo");
Check(!rotaCinema.Escolher(104, 100), "oscilação não troca a saída");
Check(rotaCinema.Escolher(225, 64), "mudar só quando há vantagem clara");
Check(rotaCinema.Escolher(100, 104), "margem simétrica");
Check(!rotaCinema.Escolher(64, 225), "retoma portão principal ao cruzar a margem");
Check(!rotaCinema.Escolher(float.NaN, 99), "posição inválida limpa a orientação");
Check(rotaCinema.Escolher(101, 100), "depois de limpar o recorte não herda a orientação antiga");

var beat = new CostaPerseguicaoCinema.Beat();
Check(!beat.Observar("save", TomCinema.Comboio, 1f) && beat.Visivel == TomCinema.Comboio,
    "retomada apresenta assunto sem repetir o som");
Check(beat.Observar("save", TomCinema.EscoltaParada, 2f) && beat.Visivel == TomCinema.EscoltaParada,
    "uma batida sonora quando a escolta para de fato");
Check(!beat.Observar("save", TomCinema.EscoltaParada, 2.1f), "sem som a cada frame");
Check(!beat.Observar("save", TomCinema.EscoltaParada, 5.3f) && beat.Visivel == TomCinema.Nenhum,
    "faixa some no tempo certo");
Check(beat.Observar("save", TomCinema.Contato, 6f) && beat.Observar("save", TomCinema.Busca, 7f),
    "mudança real de fase tem feedback");
Check(!beat.Observar("save", TomCinema.Contato, 8f), "instabilidade do contato não repete o som");
Check(!beat.Observar("reconectado", TomCinema.Busca, 9f), "reconectar não reapresenta o áudio");
Check(!beat.Observar(null, TomCinema.Busca, 10f) && beat.Visivel == TomCinema.Nenhum,
    "sem placa ou áudio fora da execução confirmada");

foreach (TomCinema tom in Enum.GetValues<TomCinema>())
{
    float anteriorCinema = 0f;
    for (int k = 0; k <= 80; k++)
    {
        float lente = CostaPerseguicaoCinema.AlvoDaLente(k, .7f, true, tom);
        Check(lente >= anteriorCinema && lente <= .7f, "lente contínua, respeita o teto configurado");
        anteriorCinema = lente;
    }
    Check(CostaPerseguicaoCinema.AlvoDaLente(40f, 0f, true, tom) == 0f &&
        CostaPerseguicaoCinema.AlvoDaLente(float.PositiveInfinity, .9f, true, tom) == 0f,
        "desativado ou amostra inválida não movimenta a lente");
}
Check(CostaPerseguicaoCinema.AlvoDaLente(15f, 1f, true, TomCinema.Busca) <
    CostaPerseguicaoCinema.AlvoDaLente(15f, 1f, true, TomCinema.Contato), "busca solta a pressão da lente");

// Lote 1 AAA — Ideia 1: Inclinacao (roll), FovExtra e CostaCameraStunt
var rollRef = Drive(60, 38f, 40f, 4f, 6f, .5f, 1f);
Check(rollRef.Inclinacao > 0f && rollRef.Inclinacao <= 2.81f, "inclinação lateral em curva");
Check(rollRef.FovExtra > 0f && rollRef.FovExtra <= 6.51f, "FOV extra em alta velocidade");
foreach (int hz in new[] { 24, 30, 60, 120, 144 })
{
    var dir = Drive(hz, 38f, 40f, 4f, 6f, .5f, 1f);
    var esq = Drive(hz, 38f, -40f, -4f, -6f, .5f, 1f);
    Check(Near(dir.Inclinacao, rollRef.Inclinacao) && Near(dir.FovExtra, rollRef.FovExtra),
        "inclinação e FOV extra independentes da taxa de quadros");
    Check(Near(dir.Inclinacao, -esq.Inclinacao) && Near(dir.FovExtra, esq.FovExtra),
        "inclinação simétrica esquerda/direita");
}
var semConforto = Drive(60, 45f, 40f, 4f, 6f, 1f, 0f);
Check(semConforto.Inclinacao == 0f && semConforto.FovExtra == 0f, "conforto zero zera roll e FOV extra");
float fovAnt = 0f;
for (int v = 0; v <= 55; v++)
{
    var st = Drive(60, v, 0f, 0f, 0f, 1f, 1f);
    Check(st.FovExtra >= fovAnt - .0001f && st.FovExtra <= 6.51f, "FOV extra monótono e limitado");
    fovAnt = st.FovExtra;
}

CostaCameraStunt stunt = default;
for (int i = 0; i < 18; i++) stunt.Avancar(1f / 60f, true, 3.2f, 20f, 1f);
Check(!stunt.Ativa && Near(stunt.EscalaTempoSolo, 1f), "stunt aguarda limiar de 0.35s no ar");
for (int i = 0; i < 30; i++) stunt.Avancar(1f / 60f, true, 3.2f, 20f, 1f);
Check(stunt.Ativa && stunt.Peso > .5f && stunt.EscalaTempoSolo < .85f && stunt.EscalaTempoSolo >= .62f,
    "stunt ativa em salto prolongado com slow-mo limitado");
for (int i = 0; i < 60; i++) stunt.Avancar(1f / 60f, false, 0f, 20f, 1f);
Check(!stunt.Ativa && stunt.Peso == 0f && Near(stunt.EscalaTempoSolo, 1f),
    "stunt retorna suavemente ao pousar");
stunt.Avancar(1f / 60f, true, float.NaN, 20f, 1f);
Check(!stunt.Ativa && Near(stunt.EscalaTempoSolo, 1f), "stunt ignora valores não finitos");

// Lote 1 AAA — Ideia 2: CostaTransicaoAerea (3 estágios estilo GTA V)
CostaTransicaoAerea aerea = default;
aerea.Iniciar(1.35f);
Check(aerea.Ativa && aerea.Estagio == 0 && Near(aerea.Altura, CostaTransicaoAerea.AltitudeInicial),
    "transição aérea inicia em altitude alta");
float alturaAnt = aerea.Altura;
bool viuEstagio1 = false, viuEstagio2 = false;
for (int i = 0; i < 90; i++)
{
    aerea.Avancar(1f / 60f);
    Check(aerea.Altura <= alturaAnt + .001f && aerea.Altura >= 0f, "descida aérea monótona");
    alturaAnt = aerea.Altura;
    if (aerea.Estagio == 1) viuEstagio1 = true;
    if (aerea.Estagio == 2) viuEstagio2 = true;
}
Check(!aerea.Ativa && viuEstagio1 && viuEstagio2 && Near(aerea.Progresso, 1f) && aerea.Altura == 0f,
    "transição aérea percorre os 3 estágios e encerra limpa");
aerea.Iniciar(1.35f);
aerea.Avancar(1f / 60f, instantaneo: true);
Check(!aerea.Ativa && Near(aerea.Progresso, 1f), "modo instantâneo cancela transição aérea");

Console.WriteLine($"Câmera: {checks} verificações ao todo, sem renderização.");
