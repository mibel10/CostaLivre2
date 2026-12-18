using CostaLivre;
using static CostaLivre.CostaVehicle;

int verificacoes = 0;
void Exigir(bool ok, string caso)
{
    if (!ok) throw new InvalidOperationException(caso);
    verificacoes++;
}

var seco = PisoDosEixos.Seco;
var pisos = new[] { seco, new PisoDosEixos(.68f, .68f, 0f), new PisoDosEixos(.68f, 1f, 0f),
    new PisoDosEixos(1f, .68f, 0f), new PisoDosEixos(.8f, .8f, -.4f) };
int[] taxas = { 10, 15, 30, 45, 60, 90, 120, 144 };
var frota = Enum.GetValues<Style>();
Exigir((int)Style.Flecha == 21 && (int)Style.Caminhao == 22 && (int)Style.Guincho == 23 &&
    (int)Style.Ambulancia == 24 && frota.Length >= 25, "catálogo de dirigibilidade sem renumerar estilos legados");
Exigir(MotorOriginal(Style.Caminhao).Final < MotorOriginal(Style.Guincho).Final &&
    MotorOriginal(Style.Guincho).Final < MotorOriginal(Style.Ambulancia).Final &&
    CategoryHandling(Style.Caminhao).WheelAngle < CategoryHandling(Style.Ambulancia).WheelAngle,
    "frota dedicada tem velocidade e esterçamento distintos");

float Parar(Style estilo, int hz, float inicial, PisoDosEixos atrito, float pedal = 0f)
{
    var carro = new Carro(estilo, inicial);
    for (int i = 0; i < hz * 10 && carro.V != 0f; i++)
    {
        float antes = carro.V;
        carro.Mover(1f / hz, 0f, pedal, pedal == 0f, atrito);
        Exigir(carro.V * antes >= 0f && Math.Abs(carro.V) < Math.Abs(antes),
            "frear não pode inverter sentido nem gerar energia");
    }
    Exigir(carro.V == 0f, "veículo deve parar");
    return carro.Z;
}

foreach (int hz in taxas)
{
    float freada = Parar(Style.Sedan, hz, 20f, seco);
    Exigir(Math.Abs(freada - 10f) < .0002f, "freada por integral, não velocidade ao fim do quadro");
    Exigir(Math.Abs(Parar(Style.Sedan, hz, 20, seco, -1) - freada) < .0002f,
        "a ré antes de parar deve primeiro frear");
    Exigir(Math.Abs(Parar(Style.Sedan, hz, -5f, seco) + .625f) < .0002f, "frear em marcha ré");
    var sedan = new Carro(Style.Sedan, 0f);
    for (int i = 0; i < hz; i++) sedan.Mover(1f / hz, 0f, 1f, false, seco);
    Exigir(Math.Abs(sedan.Z - 4f) < .0002f, "saída sem exceder distância");
    Console.WriteLine($"Sedan {hz,3} Hz: 0→8 m/s {sedan.Z:F5} m; 20→0 m/s {freada:F5} m");
}
var pisoMisto = new Apoios();
pisoMisto.Somar(true, -1, .68f);
pisoMisto.Somar(false, -1, .78f);
pisoMisto.Somar(true, 1, 1f);
pisoMisto.Somar(false, 1, .98f);
var mistura = pisoMisto.Resultado;
Exigir(Math.Abs(mistura.Frente - .84f) < .00001f && Math.Abs(mistura.Tras - .88f) < .00001f &&
    Math.Abs(mistura.Assimetria - .26f) < .00001f, "quatro contatos no limite da pista");
var contatoUnico = new Apoios();
contatoUnico.Somar(true, 0f, .71f);
Exigir(contatoUnico.Resultado.Tras == .71f && contatoUnico.Resultado.Assimetria == 0f,
    "não criar apoio falso no eixo vazio");
Exigir(new Apoios().Resultado.Medio == 1f, "sem sondagem inicial");
// Três apoios reais: somente o eixo que perdeu uma roda deve perder 8%.
foreach (bool faltaNaFrente in new[] { false, true })
foreach (int ladoFaltante in new[] { -1, 1 })
{
    var apoios = new Apoios();
    foreach (bool frente in new[] { false, true })
    foreach (int lado in new[] { -1, 1 })
        if (frente != faltaNaFrente || lado != ladoFaltante)
            apoios.Somar(frente, lado, frente ? .8f : .6f);
    var referencia = apoios.Resultado;
    var parcial = apoios.NoTerreno(Distribuicao(Style.Sedan));
    Exigir(Math.Abs(parcial.Frente - referencia.Frente * (faltaNaFrente ? .92f : 1f)) < .00001f &&
        Math.Abs(parcial.Tras - referencia.Tras * (faltaNaFrente ? 1f : .92f)) < .00001f &&
        parcial.Assimetria == referencia.Assimetria,
        "contato parcial reduz somente o eixo descarregado, em ambos os lados");
}
foreach (int quantidade in new[] { 0, 1, 2, 4 })
{
    var apoios = new Apoios();
    for (int i = 0; i < quantidade; i++) apoios.Somar(i < 2, i % 2 == 0 ? -1 : 1, .8f);
    var referencia = apoios.Resultado;
    var terreno = apoios.NoTerreno(Distribuicao(Style.Sedan));
    Exigir(terreno.Frente == referencia.Frente && terreno.Tras == referencia.Tras,
        "fallback com menos apoios e quatro rodas planas sem perda artificial");
}
foreach (var hz in taxas)
{
    var piso = PisoDosEixos.Seco;
    for (int i = 0; i < hz; i++) piso.Aproximar(mistura, 1f / hz);
    Exigir(Math.Abs(piso.Assimetria - .26f * (1f - MathF.Exp(-8f))) < .00001f,
        "filtro de contato por tempo");
}

float Via(Style tipo, float fe, float fd, float te, float td)
{
    var apoios = new Apoios();
    apoios.Somar(true, -1, 1f, fe); apoios.Somar(true, 1, 1f, fd);
    apoios.Somar(false, -1, 1f, te); apoios.Somar(false, 1, 1f, td);
    return apoios.NoTerreno(Distribuicao(tipo)).Medio;
}
Exigir(Via(Style.Track, .12f, .14f, 0f, .02f) == 1f, "uma rampa plana não provoca torção");
Exigir(Via(Style.Duna, .12f, 0f, 0f, .12f) > Via(Style.Track, .12f, 0f, 0f, .12f),
    "barra flexível do Duna sustenta melhor os apoios diagonais");
Exigir(Via(Style.Track, .12f, 0f, 0f, .12f) >= .88f && Via(Style.Track, .12f, 0f, 0f, .12f) < 1f,
    "torção na via reduz e limita aderência");
var perfis = new HashSet<Balanco>();
float piorTrajeto = 0f, piorGiro = 0f, piorAcel = 0f;
foreach (var estilo in frota)
{
    var b = Distribuicao(estilo);
    var h = CategoryHandling(estilo);
    var motor = MotorOriginal(estilo);
    Exigir(perfis.Add(b), "perfis distintos na frota");
    for (int i = 0; i <= 150; i++)
        Exigir(h.PowerAt(i / 100f) is > 0f and <= 1.00001f, "limite de aceleração da sessão");
    Exigir(Parar(estilo, 30, 12, pisos[1]) > Parar(estilo, 30, 12, seco), "frenagem no piso solto");
    Exigir(Math.Abs(b.Apoio(.16f, 1, .2f) + b.Apoio(-.04f, -1, .2f) - .12f) < .00001f,
        "barra não cria sustentação");
    foreach (var piso in pisos)
    {
        Carro Volta(int hz)
        {
            var carro = new Carro(estilo, 0);
            for (int i = 0; i < 6 * hz; i++)
            {
                int t = i / hz;
                float antes = carro.V;
                var trecho = carro.Mover(1f / hz, t switch { 1 => .34f, 2 => -.42f, 3 => .84f, _ => 0f },
                    t < 5 ? 1f : 0f, t is 3 or 5, piso);
                Exigir(carro.V >= 0 && carro.V <= motor.Final + 1e-4f, "máxima respeitada");
                piorAcel = Math.Max(piorAcel, carro.V - antes - motor.Motor / hz);
                Exigir(carro.V - antes <= motor.Motor / hz + .00005f, "aceleração sob teto por pacote");
                Exigir(Math.Abs(trecho.Giro) <= 155f * motor.Direcao / hz + .0001f,
                    "taxa de giro compatível com a sessão");
                Exigir(Math.Abs(trecho.Giro) <= trecho.Distancia * (23f * motor.Direcao * 1.05f) + .1f,
                    "curvatura válida da pose");
                Exigir(Math.Abs(carro.Deriva) <= 26f && Math.Abs(carro.Volante) <= 1f,
                    "limites de esterço e deriva");
            }
            return carro;
        }
        var referencia = Volta(120);
        foreach (var hz in taxas)
        {
            var carro = Volta(hz);
            float dx = carro.X - referencia.X, dz = carro.Z - referencia.Z;
            piorTrajeto = Math.Max(piorTrajeto, MathF.Sqrt(dx * dx + dz * dz));
            piorGiro = Math.Max(piorGiro, Math.Abs(carro.Yaw - referencia.Yaw));
        }
    }
    var esquerda = new Carro(estilo, 11f);
    var direita = new Carro(estilo, 11f);
    var parado = new Carro(estilo, 0f);
    var re = new Carro(estilo, -2f);
    for (int i = 0; i < 120; i++)
    {
        esquerda.Mover(.01f, -1f, 1f, false, seco);
        direita.Mover(.01f, 1f, 1f, false, seco);
        parado.Mover(.01f, .9f, 0f, false, seco);
        re.Mover(.01f, 1f, -1f, false, seco);
    }
    Exigir(esquerda.X == -direita.X && esquerda.Z == direita.Z && esquerda.Yaw == -direita.Yaw,
        "curva espelhada");
    Exigir(parado.Yaw == 0f && parado.Z == 0f && parado.X == 0f && parado.Volante > .5f,
        "esterço parado não gira a carroceria");
    Exigir(re.Yaw < 0f && re.V < 0f && re.V >= (re.Parametros.Moto ? -3f : -7f),
        "giro e limite da marcha ré");
}
Console.WriteLine($"Diferença velocidade/teto: {piorAcel:F8} m/s. Desvio máximo vs 120 Hz em percurso de 6 s, {frota.Length} modelos × 5 superfícies: {piorTrajeto:F5} m, {piorGiro:F5}°.");
Exigir(piorTrajeto < .5f && piorGiro < .6f, "curva e frenagem em diferentes FPS");

float Saida(Style tipo, PisoDosEixos asfalto)
{
    var carro = new Carro(tipo, 0f);
    for (int i = 0; i < 60; i++) carro.Mover(1f / 60f, 0f, 1f, false, asfalto);
    return carro.V;
}
Exigir(Saida(Style.Compact, pisos[2]) < Saida(Style.Compact, pisos[3]), "tração dianteira do compacto");
Exigir(Saida(Style.Super, pisos[2]) > Saida(Style.Super, pisos[3]), "tração traseira do esportivo");
Exigir(Distribuicao(Style.Duna).Atrito(.68f) > Distribuicao(Style.Track).Atrito(.68f), "Duna em areia");
Exigir(Saida(Style.Vento, seco) > Saida(Style.Arraia, seco), "Vento mantém arrancada superior");
var freioCurva = new Carro(Style.Sedan, 18f);
var mao = new Carro(Style.Sedan, 18f);
for (int i = 0; i < 18; i++)
{
    Exigir(!freioCurva.Mover(1f / 60, .2f, 0, true, seco).Derrapando, "pequena correção sem deriva de mão");
    mao.Mover(1f / 60, 1f, 0, true, seco);
}
Exigir(mao.V < 18f && freioCurva.V < mao.V && Math.Abs(mao.Deriva) > 6f,
    "deriva deliberada também perde energia");
for (int i = 0; i < 60; i++) mao.Mover(1f / 60, 0, 0, false, seco);
Exigir(Math.Abs(mao.Deriva) < .01f, "a cauda recupera ao soltar o volante");
var limitado = new Carro(Style.Vento, 0f);
limitado.Mover(8f, 1f, 1f, false, seco);
Exigir(limitado.V <= limitado.Parametros.Motor * .25f + .0001f, "retomada após travamento");
float vAntes = limitado.V;
foreach (var v in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
{
    limitado.Mover(v, 1f, 1f, false, seco);
    limitado.Mover(1f / 30f, v, 1f, false, seco);
    limitado.Mover(1f / 30f, 0f, v, false, seco);
}
Exigir(vAntes == limitado.V, "ignorar comando não finito");
var freadaMista = new Carro(Style.Sedan, 20f);
freadaMista.Mover(.1f, 0f, 0f, true, mistura);
Exigir(freadaMista.Yaw > 0f, "frenagem em pista dividida puxa para o lado aderente");

foreach (var estilo in frota)
{
    var h = CategoryHandling(estilo);
    (float pos, float vel) Ressalto(int hz)
    {
        float x = 0, v = 0;
        for (int i = 0; i < hz / 5; i++)
            CostaMolaNumerica.Avancar(ref x, ref v, .12f, 1f / hz, 115f * h.Spring, 15f * h.Damping);
        return (x, v);
    }
    var ref120 = Ressalto(120);
    foreach (int hz in taxas)
    {
        if (hz % 5 != 0) continue;
        var a = Ressalto(hz);
        Exigir(Math.Abs(a.pos - ref120.pos) < .001f && Math.Abs(a.vel - ref120.vel) < .01f,
            "curso e velocidade de mola independem da taxa");
    }
}
// Estado entregue ao host: máximas, aceleração, direção da corda e
// curvatura nos intervalos de publicação. Não substitui uma sessão em Unity.
foreach (var tipo in frota)
foreach (float pacote in new[] { .025f, .05f, .10f, .15f })
{
    var carro = new Carro(tipo, 0f);
    var p = carro.Parametros;
    for (int i = 0; i < 200; i++)
    {
        float v0 = carro.V;
        bool freando = i > 147;
        var trecho = Integrar(carro.Perfil, carro.Carga, p, seco, ref carro.V, ref carro.Volante,
            ref carro.Deriva, pacote, i < 136 ? 0f : 1f, 1f, freando, !freando, 0f);
        Exigir(carro.V <= p.Final * NitroSpeedMultiplier + .0001f &&
            carro.V - v0 <= p.Motor * NitroAccelerationMultiplier * pacote + .0001f, "aceleração e nitro");
        float diferenca = (trecho.RumoMedio - trecho.Giro * .5f) * MathF.PI / 180f;
        float lateral = (1f - MathF.Cos(diferenca)) * trecho.Distancia;
        Exigir(lateral <= .55f, "ângulo de pose admissível com nitro e freio de mão");
        Exigir(trecho.Distancia <= Math.Max(v0, carro.V) * pacote + .0001f, "distância da pose");
    }
    var danificado = new ParametrosDeMarcha(p.Final * .45f, p.Motor, p.Freio, p.Direcao,
        .45f, -12f, p.Moto, true);
    carro.V = p.Final;
    for (int i = 0; i < 12; i++)
    {
        var trecho = Integrar(carro.Perfil, carro.Carga, danificado, seco, ref carro.V, ref carro.Volante,
            ref carro.Deriva, pacote, -.5f, 1f, false, false, .7f);
        Exigir(carro.V <= danificado.Final && trecho.Distancia <= danificado.Final * pacote + .0001f,
            "pneus danificados limitam mesmo sob perturbação");
    }
}
// Três poses de 12 Hz podem se acumular em um intervalo de até 250 ms.
// Integre os quadros do cliente antes de medir a corda, não reinicie a
// direção entre as poses. Espelha o filtro angular de ValidNetworkTravel e
// o teto quantizado pós-nitro de UpdatePose, sem simular o transporte/PhysX.
float piorProjecao = 0f;
foreach (var tipo in frota)
foreach (int quadros in new[] { 5, 6, 10, 12, 15 })
foreach (bool aposNitro in new[] { false, true })
foreach (int acerto in new[] { 0, 1, 2, 3 })
{
    var carro = new Carro(tipo, 0f, acerto);
    float teto = carro.Parametros.Final;
    carro.V = teto * (aposNitro ? NitroSpeedMultiplier : 1f);
    for (int i = 0; i < 180; i += quadros)
    {
        float x = carro.X, z = carro.Z, yaw = carro.Yaw;
        float v = MathF.Round(carro.V * 10f) / 10f;
        for (int j = 0; j < quadros; j++)
            carro.Mover(1f / 60f, 1f, 1f, true, seco, predicaoDeRede: true);
        float dx = carro.X - x, dz = carro.Z - z;
        float rumo = (yaw + carro.Yaw) * (MathF.PI / 360f);
        float perda = Math.Abs(MathF.Sqrt(dx * dx + dz * dz) - (dx * MathF.Sin(rumo) + dz * MathF.Cos(rumo)));
        piorProjecao = Math.Max(piorProjecao, perda);
        Exigir(perda <= .55f, "deriva sujeita à correção no intervalo entre poses");
        float maximo = Math.Max(teto, v - 3.5f * (quadros / 60f));
        Exigir(MathF.Round(carro.V * 10f) <= MathF.Round(maximo * 10f), "excesso ao encerrar o nitro");
    }
}
var solo = new Carro(Style.Vento, 54f);
var online = solo;
for (int i = 0; i < 30; i++)
{
    solo.Mover(1f / 60f, 1f, 0f, true, seco);
    online.Mover(1f / 60f, 1f, 0f, true, seco, predicaoDeRede: true);
}
Exigir(Math.Abs(online.Deriva) > 6f && Math.Abs(solo.Deriva) > Math.Abs(online.Deriva),
    "preservar o freio de mão e a deriva maior no solo");
solo = online = new Carro(Style.Vento, 54f);
for (int i = 0; i < 120; i++)
{
    solo.Mover(1f / 60f, .15f, 0f, true, seco);
    online.Mover(1f / 60f, .15f, 0f, true, seco, predicaoDeRede: true);
    Exigir(online.V == solo.V && online.X == solo.X && online.Z == solo.Z && online.Yaw == solo.Yaw,
        "o freio convencional não depende da rede");
}
Console.WriteLine($"Perda máxima de projeção entre poses até 250 ms: {piorProjecao:F5} m.");

// Entrada, sustentação, parada e retorno com a desaceleração real da frota.
foreach (int hz in taxas)
foreach (var estilo in frota)
{
    if (estilo is Style.Cruiser or Style.StreetBike) continue;
    float dt = 1f / hz;
    var veiculo = new Carro(estilo, 20f);
    var vertical = new CostaAssentamento();
    float mola = 115f * veiculo.Perfil.Spring;
    float amortecedor = 15f * veiculo.Perfil.Damping;
    float pico = 0f, curso = 0f;
    for (int i = 0; i < 4 * hz; i++)
    {
        float antes = veiculo.V;
        veiculo.Mover(dt, 0f, 0f, true, seco);
        curso = vertical.Avancar(dt, veiculo.V, (veiculo.V - antes) / dt, mola, amortecedor, true);
        Exigir(curso >= -.005f && curso < .037f, "curso contido sem bater no limite");
        pico = Math.Max(curso, pico);
    }
    Exigir(pico > .012f && curso == 0f, "a carroceria comprime e repousa");
    Exigir(vertical.Avancar(dt, 18f, -4f, mola, amortecedor, true) == 0f, "rolagem livre");
    Exigir(vertical.Avancar(dt, -5f, -12f, mola, amortecedor, true) == 0f, "aceleração em ré");
    Exigir(vertical.Avancar(dt, 18f, -19f, mola, amortecedor, true) > 0f, "início da freada");
    Exigir(vertical.Avancar(dt, 18f, -19f, mola, amortecedor, false) == 0f &&
        vertical.Avancar(dt, 18f, 0f, mola, amortecedor, true) == 0f, "sem impulso residual após corte ou voo");
}

// Dia 19: o torque enche sob carga, mas nunca aumenta o limite que o
// anfitrião já conhecia. Teste etapas no motor/chassi de todos os modelos.
foreach (var estilo in frota)
foreach (int hz in new[] { 30, 60, 120 })
{
    var h = CategoryHandling(estilo);
    var b = Distribuicao(estilo);
    var motor = MotorOriginal(estilo);
    float ultimaSaida = 0f;
    for (int nivel = 0; nivel <= 3; nivel++)
    {
        var rotor = new Turbina();
        float v = 0f, direcao = 0f, deriva = 0f, passo = 1f / hz;
        float nominal = motor.Motor * (1f + .1f * nivel);
        bool moto = estilo is Style.StreetBike or Style.Cruiser or Style.Flecha;
        for (int i = 0; i < hz * 5; i++)
        {
            bool freio = i >= hz * 4;
            bool nitro = i >= hz * 3 && !freio;
            rotor.Avancar(nivel, v, motor.Final, 1f, freio, passo);
            float antes = v;
            var p = new ParametrosDeMarcha(motor.Final, nominal * EntregaDoMotor(nivel, rotor.Pressao),
                BrakeAcceleration * h.Brakes, motor.Direcao, 1f, 0f, moto, false,
                RespostaDosAros(nivel), RecuperacaoDoAcerto(nivel));
            var trecho = Integrar(h, b, p, seco, ref v, ref direcao, ref deriva,
                passo, 0f, 1f, freio, nitro, 0f, predicaoDeRede: true);
            Exigir(rotor.Pressao is >= 0f and <= 1f && Math.Abs(trecho.Giro) <= .00001f, "pressão estável e giro conservado");
            float tetoDeAceleracao = nominal * (nitro ? NitroAccelerationMultiplier : 1f) * passo;
            Exigir(v - antes <= tetoDeAceleracao + .00012f &&
                v <= motor.Final * NitroSpeedMultiplier + .00012f, "teto de aceleração/rede e nitro");
            if (i == hz / 2)
            {
                Exigir(v > ultimaSaida, "cada estágio melhora a saída fria");
                ultimaSaida = v;
            }
        }
        Exigir(rotor.Pressao == 0f, "freada descarrega a turbina");
    }
}
var rua = new Turbina();
var pista = new Turbina();
rua.Avancar(1, 12f, 40f, 1f, false, .04f);
pista.Avancar(3, 12f, 40f, 1f, false, .04f);
Exigir(rua.Pressao > pista.Pressao && pista.Pressao > 0f, "turbina menor enche mais cedo");
Exigir(pista.Ler(0) == 0f && pista.Ler(3) > 0f, "troca de motor invalida pressão imediatamente");
pista.Reconfigurar(3);
Exigir(pista.Ler(3) > 0f, "outra peça não altera o nível do motor");
pista.Reconfigurar(0);
pista.Reconfigurar(3);
Exigir(pista.Ler(3) == 0f, "reverter instalação sem Drive não ressuscita a pressão");
pista.Avancar(0, 20f, 40f, 1f, false, .04f);
Exigir(pista.Pressao == 0f, "remover turbo não conserva pressão");
pista.Avancar(3, -4f, 40f, -1f, false, .04f);
pista.Avancar(3, float.PositiveInfinity, 40f, 1f, false, .04f);
Exigir(pista.Pressao == 0f && EntregaDoMotor(1, float.NaN) == EntregaDoMotor(1, 0f), "ré e entradas não finitas");
Exigir(RespostaDosAros(0) == 1f && AmortecimentoDoAcerto(0) == 1f &&
    RolagemDoAcerto(0) == 1f && RecuperacaoDoAcerto(0) == 1f && EntregaDoMotor(0, 0f) == 1f,
    "original preservado");

(float volante, float deriva, float giro) ManobraComAcerto(int aro, int suspensao)
{
    var h = CategoryHandling(Style.Sedan);
    var b = Distribuicao(Style.Sedan);
    float v = 14f, volante = 0f, deriva = 7f;
    var p = new ParametrosDeMarcha(21f, 8f, 20f, 1.12f, 1f, 0f, false, false,
        RespostaDosAros(aro), RecuperacaoDoAcerto(suspensao));
    var trecho = Integrar(h, b, p, seco, ref v, ref volante, ref deriva,
        .04f, .34f, .9f, false, false, 0f);
    Exigir(Math.Abs(trecho.Giro) <= Math.Min(155f * p.Direcao * .04f, trecho.Distancia * 23f * p.Direcao) + .001f,
        "aro/suspensão não alargam teto angular");
    return (volante, deriva, trecho.Giro);
}
var original = ManobraComAcerto(0, 0);
var forjada = ManobraComAcerto(2, 0);
var pistaFirme = ManobraComAcerto(0, 3);
Exigir(forjada.volante > original.volante && forjada.giro > original.giro, "aro responde sem mudar limite de direção");
Exigir(Math.Abs(pistaFirme.deriva) < Math.Abs(original.deriva) &&
    AmortecimentoDoAcerto(3) > AmortecimentoDoAcerto(2) && RolagemDoAcerto(3) < RolagemDoAcerto(2),
    "suspensão recupera a deriva e reduz rolagem");

// Dia 25: a mola progressiva continua limitada e se estabiliza em 3 s,
// inclusive sob taxas baixas; a opção padrão preserva o comportamento legado.
foreach (int hz in new[] { 15, 30, 60, 120 })
foreach (float sentido in new[] { -1f, 1f })
{
    float curso = 0f, velocidadeMola = 0f;
    for (int i = 0; i < hz; i++)
    {
        CostaMolaNumerica.Avancar(ref curso, ref velocidadeMola, .10f * sentido, 1f / hz, 115f, 15f, true);
        Exigir(float.IsFinite(curso) && float.IsFinite(velocidadeMola) && Math.Abs(curso) < .25f,
            "mola progressiva: compressão finita e limitada");
    }
    Exigir(Math.Abs(curso - .10f * sentido) < .001f, "mola progressiva acomoda degrau");
    for (int i = 0; i < 3 * hz; i++)
    {
        CostaMolaNumerica.Avancar(ref curso, ref velocidadeMola, 0f, 1f / hz, 115f, 15f, true);
        Exigir(float.IsFinite(curso) && float.IsFinite(velocidadeMola) && Math.Abs(curso) < .25f,
            "mola progressiva: retorno finito e limitado");
    }
    Exigir(Math.Abs(curso) < .001f, "mola progressiva retorna ao repouso");
    float antigo = .08f, va = -1.2f, explicito = antigo, ve = va;
    CostaMolaNumerica.Avancar(ref antigo, ref va, .03f, 1f / hz, 115f, 15f);
    CostaMolaNumerica.Avancar(ref explicito, ref ve, .03f, 1f / hz, 115f, 15f, false);
    Exigir(antigo == explicito && va == ve, "padrão mantém mola legada");
}

var bancada = new Carro(Style.Vento, 0f);
long inicio = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 100000; i++) bancada.Mover(1f / 60f, .84f, 1f, false, seco);
long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
Exigir(bytes == 0, "sem alocar no integrador");
Console.WriteLine($"Chassi: {verificacoes} verificações; {bytes} B gerenciados em 100 mil passos .NET, sem Unity/PhysX.");

struct Carro
{
    public float X, Z, Yaw, V, Volante, Deriva;
    public readonly Handling Perfil;
    public readonly Balanco Carga;
    public readonly ParametrosDeMarcha Parametros;

    public Carro(Style tipo, float velocidade, int acerto = 0)
    {
        this = default;
        V = velocidade;
        var motor = MotorOriginal(tipo);
        Perfil = CategoryHandling(tipo);
        Carga = Distribuicao(tipo);
        Parametros = new ParametrosDeMarcha(motor.Final * (1f + .065f * acerto),
            motor.Motor * (1f + .10f * acerto + .035f * acerto),
            BrakeAcceleration * Perfil.Brakes * (1f + .115f * acerto), motor.Direcao,
            Math.Min(1.25f, 1f + .065f * acerto + .045f * acerto), 0,
            tipo is Style.Cruiser or Style.StreetBike or Style.Flecha, false,
            RespostaDosAros(acerto), RecuperacaoDoAcerto(acerto));
    }

    public MovimentoDeChassi Mover(float dt, float x, float y, bool freio, PisoDosEixos piso,
        bool predicaoDeRede = false)
    {
        var mov = Integrar(Perfil, Carga, Parametros, piso, ref V, ref Volante, ref Deriva,
            dt, x, y, freio, false, 0f, predicaoDeRede);
        float rumo = (Yaw + mov.RumoMedio) * MathF.PI / 180f;
        X += mov.Sentido * MathF.Sin(rumo) * mov.Distancia;
        Z += mov.Sentido * MathF.Cos(rumo) * mov.Distancia;
        Yaw += mov.Giro;
        return mov;
    }
}
