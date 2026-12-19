using CostaLivre;
using static CostaLivre.CostaVehicle;
using static CostaLivre.CostaSomDeConducao;
using Retorno = CostaLivre.CostaSomInteracao.Resposta;

int casos = 0;
void Exigir(bool ok, string caso)
{
    if (!ok) throw new InvalidOperationException(caso);
    casos++;
}

Mix.Testar(Exigir);
Exigir(FamiliaSonora(Style.Flecha) == Gravacao.Moto && FamiliaSonora(Style.Furia) == Gravacao.Esportivo &&
    FamiliaSonora(Style.Corvo) == Gravacao.Esportivo && FamiliaSonora(Style.Caminhao) == Gravacao.Pesado &&
    FamiliaSonora(Style.Compact) == Gravacao.Rua, "famílias e amostras corretas");
foreach (var estilo in Enum.GetValues<Style>())
{
    var anterior = Passagem(estilo, 0);
    for (int passo = 1; passo <= 100; passo++)
    {
        var som = Passagem(estilo, passo / 100f);
        Exigir(som.Tom > anterior.Tom && som.Ganho > anterior.Ganho &&
            som.Posicao == Perfil(estilo).Posicao && som.Tom < 1.95f && som.Ganho < 1.35f,
            "passagem suave e emissor consistente");
        anterior = som;
    }
    Exigir(Passagem(estilo, float.NaN) == Passagem(estilo, 0), "passagem rejeita velocidade inválida");
}
var assinaturaAnterior = Bairro(-20, 265, 495, 721);
for (int z = -19; z <= 900; z++)
{
    var novo = Bairro(z, 265, 495, 721);
    Exigir(novo.Vento is >= .77f and <= 1.22f && novo.Rua is >= .79f and <= 1.23f &&
        Math.Abs(novo.Vento - assinaturaAnterior.Vento) < .007f && Math.Abs(novo.Rua - assinaturaAnterior.Rua) < .007f,
        "mistura geográfica contínua sem saltos de ganho");
    assinaturaAnterior = novo;
}
Exigir(Bairro(float.NaN, 265, 495, 721) == (1f, 1f) && Bairro(360, 265, 495, 721) == (1f, 1f) &&
    Bairro(721, 265, 495, 721).Vento > Bairro(495, 265, 495, 721).Vento &&
    Bairro(495, 265, 495, 721).Rua > Bairro(721, 265, 495, 721).Rua, "assinaturas e região neutra");

void Conferir(in CostaSomDeConducao som)
{
    Exigir(som.Marcha is >= 0 and <= 5 && som.Carga is >= 0 and <= 1, "faixa da transmissão");
    Exigir(som.Tom is >= .55f and <= 1.58f && som.Volume is > 0 and <= .40f, "envelope de motor");
    Exigir(som.Escape is >= 0 and < .41f && som.Cabine is >= 0 and <= 1, "cabine e escape");
}

CostaSomDeConducao Ler(Leitura entrada)
{
    var som = new CostaSomDeConducao();
    Exigir(!som.Atualizar(entrada, 1f / 60f), "primeira pose não faz barulho de engate");
    Conferir(som);
    return som;
}

var frota = Enum.GetValues<Style>();
var timbres = new HashSet<(float, float, float)>();
foreach (var estilo in frota)
{
    var perfil = Perfil(estilo);
    Exigir(timbres.Add((perfil.Base, perfil.Faixa, perfil.Ganho)), "timbre distinto por categoria");
    bool moto = estilo is Style.StreetBike or Style.Cruiser or Style.Flecha;
    var motor = MotorOriginal(estilo);
    var leitura = new Leitura { Estilo = estilo, Limite = motor.Final, Velocidade = motor.Final * .61f, Pedal = 1f };
    var externo = Ler(leitura);
    leitura.Cabine = true;
    var dentro = Ler(leitura);
    leitura.VidroQuebrado = true;
    var quebrado = Ler(leitura);
    if (moto)
        Exigir(externo.Escape == 0 && dentro.Volume == externo.Volume && dentro.Cabine == 0, "moto sem cabine nem segunda voz");
    else
        Exigir(dentro.Volume < quebrado.Volume && quebrado.Volume < externo.Volume &&
            dentro.Escape < quebrado.Escape && quebrado.Escape < externo.Escape, "vedação dos vidros");
    leitura.Cabine = false;
    leitura.VidroQuebrado = false;
    leitura.DanosNaFrente = perfil.Posicao >= 0 ? 1f : 0f;
    leitura.DanosAtras = 1f - leitura.DanosNaFrente;
    var avariado = Ler(leitura);
    Exigir(avariado.Volume < externo.Volume && avariado.Tom < externo.Tom, "avaria perto do motor");
    (leitura.DanosNaFrente, leitura.DanosAtras) = (leitura.DanosAtras, leitura.DanosNaFrente);
    Exigir(Ler(leitura).Volume == externo.Volume, "batida no outro eixo não simula pane do motor");
    leitura.EmChamas = true;
    Exigir(Ler(leitura).Volume == avariado.Volume, "falha por fogo no tanque");
    leitura.EmChamas = false;
    leitura.DanosAtras = leitura.DanosNaFrente = 0f;
    leitura.Pedal = -1f;
    Exigir(Ler(leitura).Carga == 0f, "inversão de sentido primeiro freia");
    leitura.Velocidade = moto ? -3f : -7f;
    var re = Ler(leitura);
    Exigir(re.Marcha == 0 && re.Carga == 1f, "sem troca falsa em marcha ré");
    leitura.Velocidade = 0f;
    leitura.Pedal = 1f;
    leitura.Nitro = true;
    Exigir(Ler(leitura).Volume > externo.Volume * .5f, "carga de nitro");
    leitura.Nitro = false;
    leitura.Freando = true;
    Exigir(Ler(leitura).Carga == 0f, "pedal de freio");
    leitura.Derrapando = true;
    Exigir(Ler(leitura).Carga == 1f, "derrapagem tracionada");
    leitura.Derrapando = leitura.Freando = false;

    // Alimentar o som com a integração efetiva do chassi do Dia 4, não
    // com um contador sintético que sobe uma marcha por quadro.
    var h = CategoryHandling(estilo);
    var b = Distribuicao(estilo);
    var p = new ParametrosDeMarcha(motor.Final, motor.Motor, BrakeAcceleration * h.Brakes,
        motor.Direcao, 1f, 0f, moto, false);
    foreach (int hz in new[] { 10, 30, 45, 60, 90, 120 })
    {
        var som = new CostaSomDeConducao();
        float velocidade = 0, volante = 0, deriva = 0, dt = 1f / hz;
        int engates = 0;
        for (int i = 0; i < 7 * hz; i++)
        {
            bool freio = i >= hz * 5;
            var trecho = Integrar(h, b, p, PisoDosEixos.Seco, ref velocidade, ref volante, ref deriva,
                dt, 0f, freio ? 0f : 1f, freio, false, 0f);
            leitura.Velocidade = velocidade;
            leitura.Pedal = freio ? 0f : 1f;
            leitura.Freando = trecho.Riscando;
            leitura.Derrapando = trecho.Derrapando;
            leitura.Cabine = i < hz * 5;
            if (som.Atualizar(leitura, dt)) { Exigir(!freio, "não engatar subindo durante freada"); engates++; }
            Conferir(som);
        }
        Exigir(engates == 5, $"cinco engates em seis relações: {estilo}/{hz} Hz ({engates})");
        Exigir(som.Marcha == 0 && som.Cabine < .001f, "parada e saída da cabine");
    }
}

var salto = new CostaSomDeConducao();
salto.Atualizar(new Leitura { Limite = 30 }, .03f);
Exigir(!salto.Atualizar(new Leitura { Velocidade = 30f, Limite = 30f, Pedal = 1f }, .1f),
    "salto de rede não dispara uma série de engates");
Exigir(SelecionarMarcha(.17f, 0) == 0 && SelecionarMarcha(.17f, 1) == 1, "histerese de marcha");
foreach (var extremo in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -100f, 0f, 1000f })
{
    salto.Atualizar(new Leitura { Velocidade = extremo, Pedal = extremo, Limite = extremo,
        DanosNaFrente = extremo, DanosAtras = extremo }, extremo);
    Conferir(salto);
}

var fraca = Batida(3f, 1f, 0f);
var forte = Batida(24f, 1f, 0f);
Exigir(forte.Ganho > fraca.Ganho && forte.Tom < fraca.Tom, "impacto forte soa mais grave");
Exigir(Batida(24f, .05f, 0f).Ganho < forte.Ganho && Batida(24f, 1f, 1f).Ganho < forte.Ganho,
    "raspão e cabine mais discretos");
float orla = CostaClimaVisual.Aderencia(.1f, .9f, 58f, 56f);
// Os dois pontos estão no núcleo da chuva. No lado oeste (x < 22)
// não há lâmina costeira; no cais a aderência já inclui alagamento.
float faixaOeste = CostaClimaVisual.Aderencia(.1f, .9f, 21f, 56f);
Exigir(Math.Abs(Umidade(faixaOeste) - .9f) < .0001f && Umidade(1) == 0f, "temporal sem alagamento");
Exigir(orla < faixaOeste && Umidade(orla) == 1f, "spray saturado no cais alagado");
Exigir(Pneu(Textura.Pavimento, orla, true, false, false, 0f).Som == Textura.Agua, "spray na chuva");
Exigir(Pneu(Textura.Pavimento, 1, true, false, false, 0f).Som == Textura.Silencio, "sem freio a seco");
Exigir(Pneu(Textura.Pavimento, 1, true, true, false, 0f).Som == Textura.Aro, "pneu furado");
Exigir(Pneu(Textura.Pavimento, 1, false, false, false, 0f).Som == Textura.Pavimento, "freio no asfalto");
foreach (var piso in new[] { Textura.Solta, Textura.Agua, Textura.Madeira, Textura.Metal })
{
    var pista = Pneu(piso, orla, false, false, false, 0f);
    Exigir(pista.Som == piso && pista.Ganho > Pneu(piso, orla, false, false, false, 1f).Ganho,
        "material preservado, cabine mais discreta");
}

foreach (int hz in new[] { 10, 30, 45, 60, 90, 120 })
foreach (bool movel in new[] { true, false })
{
    int eventos = 0;
    var via = new CostaSomDeConducao();
    for (int i = 0; i < hz * 60; i++)
        if (via.Rolar(60f, 1f / hz, movel, true)) eventos++;
    Exigir(eventos > 100 && eventos <= (movel ? 137 : 208), "orçamento temporal de rodagem");
    Exigir(!via.Rolar(0f, 1f / hz, movel, true) && !via.Rolar(60f, 1f / hz, movel, false),
        "parado ou sem irregularidades");
}

// Entrada e saída pela abertura de uma sala, sem trocar nem duplicar amostras.
foreach (int hz in new[] { 10, 30, 45, 60, 90, 120 })
{
    float sala = 0f, anterior = .18f;
    float passo = 1f - MathF.Exp(-5.5f / hz);
    for (int i = 0; i < 3 * hz; i++)
    {
        bool entrando = i < hz;
        sala += ((entrando ? 1f : 0f) - sala) * passo;
        float motor = RetornoDaSala(sala, 0f, 1f, false);
        float escape = RetornoDaSala(sala, 0f, 1f, true);
        Exigir(motor >= .18f && motor <= escape && escape <= .911f, "envios sem saturar");
        Exigir(entrando ? motor >= anterior : motor <= anterior, "troca sem salto de direção");
        Exigir(RetornoDaSala(sala, 1f, 1f, false) <= motor, "cabine filtra sala");
        if (i == hz - 1)
            Exigir(motor > .76f && motor > RetornoDaSala(sala, 0f, 0f, false), "motor carregado sob a cobertura");
        anterior = motor;
    }
    Exigir(anterior == .18f, "na rua volta ao envio original");
}
Exigir(RetornoDaSala(float.NaN, 0f, 1f, false) == .18f, "sala indisponível");

var combo = new CostaSomInteracao();
Exigir(combo.Tentar(0f, out float nota) && nota == 1f, "primeira confirmação");
Exigir(!combo.Tentar(.01f, out _), "não dobrar confirmação");
Exigir(combo.Tentar(.30f, out _) && combo.Tentar(.61f, out nota) && nota > 1f, "sequência de recebimentos");
for (int i = 1; i < 40; i++)
    Exigir(combo.Tentar(1f + i * .2f, out nota) && nota <= 1.26f, "limite do combo");
Exigir(combo.Tentar(25f, out nota) && nota == 1f, "reinício da sequência");
foreach (int codigo in new[] { 15, 16, 17, 21, 38, 40, 45, 54 })
    Exigir(CostaSomInteracao.Interpretar(codigo) == Retorno.Pagamento, "recebimento confirmado");
foreach (int codigo in new[] { 23, 24, 35, 37, 41 })
    Exigir(CostaSomInteracao.Interpretar(codigo) == Retorno.Negada, "não tocar sucesso na recusa");
for (int codigo = 25; codigo <= 33; codigo++)
    Exigir(CostaSomInteracao.Interpretar(codigo) == Retorno.Terminal, "terminal de interior");
foreach (int codigo in new[] { 39, 49, 50, 51, 55 })
    Exigir(CostaSomInteracao.Interpretar(codigo) == Retorno.Nenhuma, "progresso ou pendência não é dinheiro recebido");
Exigir(CostaSomInteracao.Interpretar(34) == Retorno.Atendimento &&
    CostaSomInteracao.Interpretar(36) == Retorno.Transacao &&
    CostaSomInteracao.Interpretar(0) == Retorno.Nenhuma && CostaSomInteracao.Interpretar(999) == Retorno.Nenhuma,
    "retornos independentes e aviso desconhecido");

// Distinção audível vem da mesma lógica invocada por Drive no desktop e
// no celular, mesmo sem a segunda voz de escape neste último.
foreach (var estilo in frota)
{
    var l = new Leitura { Estilo = estilo, Limite = 40f, Velocidade = 17f, Pedal = .82f };
    var antes = Ler(l);
    for (int nivel = 1; nivel <= 3; nivel++)
    {
        l.NivelDeEscape = nivel;
        var depois = new CostaSomDeConducao();
        Exigir(!depois.Atualizar(l, .03f) && depois.Tom < antes.Tom && depois.Volume > antes.Volume,
            "troca do escape perceptível na voz principal");
        Exigir(depois.Escape > antes.Escape && depois.Escape <= .63f && depois.Volume <= .46f,
            "ganho de escape audível sem saturar");
        antes = depois;
    }
}
foreach (int hz in new[] { 10, 30, 60, 120 })
{
    var som = new CostaSomDeConducao();
    var l = new Leitura { Estilo = Style.Furia, Limite = 42f, Velocidade = 25f, Pedal = .90f, PressaoDoTurbo = .93f };
    float dt = 1f / hz;
    som.Atualizar(l, dt);
    Exigir(som.Valvula == 0f, "sem válvula ao engatar");
    float tomCarregado = som.Tom;
    l.PressaoDoTurbo = 0f;
    som.Atualizar(l, dt);
    Exigir(tomCarregado > som.Tom, "assobio cresce com pressão");
    som.Atualizar(l, dt); // sem pressão: não dispara
    l.Pedal = 0f;
    som.Atualizar(l, dt);
    Exigir(som.Valvula == 0f, "alívio sem pressão não gera evento");
    l.Pedal = .8f;
    l.PressaoDoTurbo = .9f;
    som.Atualizar(l, dt);
    l.Pedal = 0f;
    som.Atualizar(l, dt);
    Exigir(som.Valvula == .9f, "um sopro ao soltar turbo carregado");
    for (int i = 0; i < hz / 2; i++)
    {
        som.Atualizar(l, dt);
        Exigir(som.Valvula == 0f, "sem repetição ao continuar soltando");
    }
    l.Pedal = .8f;
    som.Atualizar(l, dt);
    l.Velocidade = -5f;
    l.Pedal = 0f;
    som.Atualizar(l, dt);
    Exigir(som.Valvula == 0f, "ré não solta válvula");
}

var loop = new CostaSomDeConducao();
var carga = new Leitura { Estilo = Style.Vento, Limite = 60, Pedal = .8f, DanosAtras = .45f };
long Ciclo()
{
    long inicio = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 100_000; i++)
    {
        carga.Velocidade = i % 61;
        carga.NivelDeEscape = i % 4;
        carga.PressaoDoTurbo = i % 2 == 0 ? .9f : 0f;
        loop.Atualizar(carga, 1f / 60f);
        loop.Rolar(carga.Velocidade, 1f / 60f, true, true);
    }
    return GC.GetAllocatedBytesForCurrentThread() - inicio;
}
Ciclo();
long bytes = Ciclo();
Exigir(bytes == 0, "alocação no cálculo contínuo");
Console.WriteLine($"Áudio de condução: {casos} verificações, {frota.Length} estilos, 6 taxas; {bytes} B em 100 mil passos do cálculo .NET. Não reproduz som nem executa Unity.");
