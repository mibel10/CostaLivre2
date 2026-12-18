using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using CostaLivre;

int testes = 0;
void Check(bool condicao)
{
    if (!condicao) throw new InvalidOperationException($"Falhou na checagem {testes + 1}");
    testes++;
}
// A janela da frota não extrapola, retrocede por jitter nem gira 358 graus ao cruzar o norte.
foreach (int hz in new[] { 15, 30, 45, 60, 90, 120 })
{
    var frota = new CostaCurvaDaFrota();
    frota.Receber(new(0, 7, 0, 0, 0, 359, 10, .2f));
    frota.Receber(new(.1, 7, 1, 0, 0, 1, 10, -.2f));
    Check(frota.Ler(.12, .12f, out var p) && p.Rumo > 359f && p.Rumo < 361f);
    float anterior = p.X;
    for (int i = 0; i < hz * 4; ++i)
    {
        double tempo = .13 + (double)i / hz;
        int indice = (int)(tempo*10);
        double chegada = indice*.1;
        frota.Receber(new(chegada, 7, indice, 0, 0, 1, 10, -.2f));
        frota.Receber(new(chegada-.06, 7, -90, 0, 0, 75, 10, -.2f));
        Check(frota.Ler(tempo, i%6 == 0 ? .22f : .12f, out p));
        Check(p.X >= anterior - .0001f && p.X <= indice && p.Condutor == 7);
        anterior = p.X;
    }
    frota.Receber(new(4.2, 3, 42, 0, 0, 5, 8, 0));
    Check(!frota.Ler(4.23, .12f, out p));
    frota.Receber(new(4.24, 3, 42.4f, 0, 0, 5, 8, 0));
    Check(frota.Ler(4.25, .13f, out p) && p.Condutor == 3);
    frota.Receber(new(4.25, 3, -90, 0, 0, 5, 8, 0));
    Check(!frota.Ler(4.26, .13f, out p));
    frota.Receber(new(5.3, 3, -90.4f, 0, 0, 5, 8, 0));
    Check(!frota.Ler(5.31, .13f, out p));
}
// Simulação de chegada de rajadas e pausa do relógio de apresentação;
// sem substituir a pose aceita nem escrever atividade da autoridade.
{
    var carro = new CostaCurvaDaFrota();
    carro.Receber(new(1, 1, 2, 0, 0, 359, 10, 0));
    Check(carro.Apresentar(1, .12f, out var pose, out bool corte) && corte && pose.X == 2);
    carro.Receber(new(1.2, 2, 5, 0, 0, 1, 10, 0));
    carro.Receber(new(1.24, 2, 5.4f, 0, 0, 1, 10, 0));
    carro.Receber(new(1.28, 2, 5.8f, 0, 0, 1, 10, 0));
    Check(carro.Apresentar(1.28, .24f, out pose, out corte) && corte && pose.X == 5.8f && pose.Condutor == 2);
    Check(carro.Apresentar(1.29, .24f, out pose, out corte) && !corte && pose.X == 5.8f);
    Check(carro.Apresentar(1.81, .12f, out pose, out corte) && !corte && pose.X == 5.8f && pose.Velocidade == 0f);
    carro.Receber(new(1.9, 2, 11f, 0, 0, 1, 10, 0));
    Check(carro.Apresentar(1.9, .12f, out pose, out corte) && corte && pose.X == 11f && pose.Velocidade == 10f);

    Check(!CostaContinuidadeVisual.MovimentoObsoleto(.31) && CostaContinuidadeVisual.MovimentoObsoleto(.33));
    Check(!CostaContinuidadeVisual.CortarMorador(.083, .5f*.5f, 4f, 5f));
    Check(!CostaContinuidadeVisual.CortarMorador(.083, 3f*3f, 20f, 25f));
    Check(CostaContinuidadeVisual.CortarMorador(.083, 30f*30f, 4f, 5f));
    Check(CostaContinuidadeVisual.CortarMorador(.61, .5f*.5f, 4f, 5f));
    Check(CostaContinuidadeVisual.CortarMorador(double.NaN, 1f, 1f, 1f));
}
// Salas sobrepostas e cancelamentos não trocam autoridade nem deixam listagem órfã.
{
    var primeiro = new Uri("wss://sala-a.example/");
    var segundo = new Uri("wss://sala-b.example/");
    var atual = new CostaPosseDaSala(primeiro, "atual", "atual-prova");
    var antiga = new CostaPosseDaSala(segundo, "antiga", "antiga-prova");
    Check(atual.Tomar(segundo, "atual") == null && atual.Tomar(primeiro, "antiga") == null);
    Check(antiga.Tomar(primeiro, "atual") == null && antiga.Tomar(segundo, "antiga") == "antiga-prova");
    int vencedores = 0;
    Parallel.For(0, 32, _ =>
    {
        if (atual.Tomar(primeiro, "atual") == "atual-prova") Interlocked.Increment(ref vencedores);
    });
    Check(vencedores == 1 && atual.Tomar(primeiro, "atual") == null);
    int saidas = 0;
    Task Sair(object recurso) { Interlocked.Increment(ref saidas); return Task.CompletedTask; }
    await CostaPosseDaSala.LiberarPendente(Task.FromResult(new object()), Sair);
    var acelerada = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
    var desistiu = CostaPosseDaSala.LiberarPendente(acelerada.Task, Sair);
    Check(saidas == 1);
    acelerada.SetResult(new object());
    await desistiu;
    await CostaPosseDaSala.LiberarPendente(Task.FromCanceled<object>(new CancellationToken(true)), Sair);
    await CostaPosseDaSala.LiberarPendente(Task.FromException<object>(new TimeoutException()), Sair);
    await CostaPosseDaSala.LiberarPendente(Task.FromResult<object>(null), Sair);
    Check(saidas == 2);
}
// Mesmo vetor HMAC do launcher Rust. Não há conta, jogo nem serviço remoto no teste.
{
    var canal = new CostaSocialChannel(string.Concat(System.Linq.Enumerable.Repeat("09", 32)));
    const string pedido = "0123456789abcdef0123456789abcdef";
    const string titular = "2b6573e05187d7f9270d6b59613701c3782c1a0512c60e16a021c95f88fbe7ae";
    const string assinatura = "8215cda1a4aef9aa30b709d0a48dfff65e23c7237fa533dffb3b9951a2d8aa54";
    string pacote = $"cl2-action-v1\n{pedido}\n200\n{titular}\npresence\naway\n{assinatura}";
    Check(canal.Owner("xyz") == titular);
    Check(!canal.Take(pacote, pedido, "outra", 201, out _, out _));
    Check(!canal.Take(pacote, pedido, "xyz", 211, out _, out _));
    Check(!canal.Take(pacote, pedido, "xyz", 197, out _, out _));
    Check(!canal.Take(pacote.Replace("away","busy"), pedido, "xyz", 201, out _, out _));
    Check(canal.Take(pacote, pedido, "xyz", 201, out string acao, out string destino));
    Check(acao == "presence" && destino == "away");
    Check(!canal.Take(pacote, pedido, "xyz", 203, out _, out _));
    Check(canal.Acknowledge(pedido, "queued") ==
        $"cl2-ack-v1\n{pedido}\nqueued\n933dc858b9f52b18e7c64c634f9d5556e4c0838954cd2bc430f55a58152827f4");
}
{
    var fila = new CostaInviteLedger();
    Check(fila.CanSend("a", 0));
    fila.Record("a", "evento", 100);
    Check(!fila.CanSend("a", 100));
    Check(fila.Active("b", 200) == "");
    fila.Cancel("a", "outro");
    Check(fila.Active("a", 201) == "evento");
    fila.Cancel("a", "evento");
    Check(fila.Active("a", 202) == "" && !fila.CanSend("a", 203));
    Check(fila.CanSend("a", 15_100));
    fila.Record("a", "novo", 15_110);
    fila.Cancel("a", "evento");
    Check(fila.Active("a", 16_000) == "novo");
    Check(fila.Active("a", 315_110) == "" && fila.CanSend("a", 315_110));
    fila.Record("a", "conta-anterior", 315_111);
    fila.Clear();
    Check(fila.Active("a", 315_112) == "" && fila.CanSend("a", 315_112));
    for (int vez = 0; vez < 512; vez++)
        fila.Record("contato-" + vez, "id-" + vez, 500_000);
    Check(!fila.CanSend("mais-um", 500_001) && fila.Active("contato-511", 500_001) == "id-511");
    Check(fila.CanSend("mais-um", 800_000));
    fila.Record("mais-um", "rastreavel", 800_001);
    Check(fila.Active("mais-um", 800_002) == "rastreavel");
}
for (int modo = 0; modo < 3; modo++)
{
    int portao = 0, volta = 0;
    int total = modo == CostaModosDeCorrida.Circuito ? 12 : 6;
    for (int passo = 1; passo <= total; passo++)
        Check(CostaModosDeCorrida.PassarPortao(modo, 6, ref portao, ref volta) == (passo == total));
    Check(portao == 6 && volta == total / 6);
    Check(!CostaModosDeCorrida.PassarPortao(modo, 6, ref portao, ref volta));
}
Check(CostaModosDeCorrida.MaisRapido(5100, 2, 5600, 1));
Check(CostaModosDeCorrida.MaisRapido(5100, 1, 5100, 2));
Check(!CostaModosDeCorrida.MaisRapido(5100, 2, 5100, 1));
Check(CostaModosDeCorrida.Proximo(CostaModosDeCorrida.Tempo) == CostaModosDeCorrida.Sprint);
var quadros = new CostaQuadrosDaSessao();
Check(quadros.Aceitar(0, 0));
Check(!quadros.Aceitar(-1, .01f));
Check(quadros.Aceitar(1, .02f));
Check(quadros.Aceitar(3, .04f));
Check(!quadros.Aceitar(2, .06f));
Check(!quadros.Aceitar(3, .08f));
Check(!quadros.Aceitar(0, .08f));
Check(!quadros.TemDados);
Check(quadros.AtrasoVisual > .12f && quadros.AtrasoVisual < .2f);
Check(!quadros.Aceitar(4, float.NaN) && !quadros.Aceitar(4, .03f));
Check(quadros.Aceitar(4, .23f));
Check(quadros.TemDados && quadros.AtrasoVisual > .12f && quadros.AtrasoVisual <= .24f);
quadros.Limpar();
Check(!quadros.TemDados && quadros.Aceitar(1, .25f) && quadros.AtrasoVisual == .12f);
for (int i = 1; i <= 18; ++i)
{
    Check(quadros.Aceitar(i * 3 + 1, .25f + .249f * i));
    Check(quadros.AtrasoVisual > .12f && quadros.AtrasoVisual <= .24f);
}
for (int i = 1; i <= 60; ++i) Check(quadros.Aceitar(55 + i, .25f + .249f * 18 + .083f * i));
Check(quadros.AtrasoVisual < .121f);
bool[] fatia = new bool[70]; fatia[0] = fatia[69] = true;
for (int i = -3; i <= 79; ++i)
    Check(CostaQuadrosDaSessao.VeiculoNaFatia(fatia, i) == (i is -1 or 0 or 69));
Check(CostaQuadrosDaSessao.VeiculoNaFatia(null, -1) && !CostaQuadrosDaSessao.VeiculoNaFatia(null, 0));
Check(CostaQuadrosDaSessao.PontoRepresentavel(-5000f, 130f, 1500f));
Check(CostaQuadrosDaSessao.MovimentoRepresentavel(-355f, 95f));
Check(CostaQuadrosDaSessao.NormalizarRumo(-451f) == 269f);
Check(CostaQuadrosDaSessao.NormalizarRumo(720f) == 0f);
foreach (float minimo in new[] { -float.Epsilon, -0.0000001f, -0.00001f, 360.001f })
    Check(CostaQuadrosDaSessao.NormalizarRumo(minimo) is >= 0f and < 360f);
foreach (int lotacao in new[] { 0, 1, 2, 4, 8 })
for (int banco = -1; banco <= 8; ++banco)
{
    Check(CostaQuadrosDaSessao.BancoValido(banco, lotacao) == (banco >= 0 && banco < lotacao));
    Check(!CostaQuadrosDaSessao.OcupacaoConflita(-1, banco, -1, banco));
    for (int outro = 0; outro < lotacao; ++outro)
    {
        Check(CostaQuadrosDaSessao.OcupacaoConflita(17, banco, 17, outro) == (banco == outro));
        Check(!CostaQuadrosDaSessao.OcupacaoConflita(17, banco, 18, outro));
    }
}
Check(CostaQuadrosDaSessao.PoseValida(-1,-1,0,0,1,0));
Check(CostaQuadrosDaSessao.PoseValida(1,0,1,.2f,.3f,1));
foreach (float valor in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -1.01f, 1.01f })
{
    Check(!CostaQuadrosDaSessao.PoseValida(valor,0,0,0,0,0));
    Check(!CostaQuadrosDaSessao.PoseValida(0,valor,0,0,0,0));
    Check(!CostaQuadrosDaSessao.PoseValida(0,0,valor,0,0,0));
    Check(!CostaQuadrosDaSessao.PoseValida(0,0,0,valor,0,0));
    Check(!CostaQuadrosDaSessao.PoseValida(0,0,0,0,valor,0));
    Check(!CostaQuadrosDaSessao.PoseValida(0,0,0,0,0,valor));
}
foreach (float grande in new[] { float.MaxValue, float.MinValue, -99999999f, 99999999f })
{
    Check(!CostaQuadrosDaSessao.PontoRepresentavel(grande, 0f, 0f));
    Check(!CostaQuadrosDaSessao.PontoRepresentavel(0f, grande, 0f));
    Check(!CostaQuadrosDaSessao.PontoRepresentavel(0f, 0f, grande));
    Check(!CostaQuadrosDaSessao.MovimentoRepresentavel(grande, 10f));
    Check(!CostaQuadrosDaSessao.MovimentoRepresentavel(30f, grande));
    Check(!CostaQuadrosDaSessao.EstadoVisualValido(grande, 0f, 1f, .5f));
    Check(CostaQuadrosDaSessao.NormalizarRumo(grande) is >= 0f and < 360f);
}
for (int velocidade = -100; velocidade <= 100; ++velocidade)
{
    float viagem = Math.Abs(velocidade) * .2f;
    Check(!CostaCurvaDaFrota.CortarReposicao(viagem*viagem, velocidade));
    Check(CostaCurvaDaFrota.CortarReposicao(40f*40f, velocidade));
}
Check(CostaQuadrosDaSessao.EstadoVisualValido(32, 0f, 1f, .5f));
foreach (float ruim in new[] { float.NaN, float.NegativeInfinity, 1.01f, -.01f })
{
    Check(!CostaQuadrosDaSessao.EstadoVisualValido(0f, ruim, .4f, 0f));
    Check(!CostaQuadrosDaSessao.EstadoVisualValido(0f, .4f, ruim, 0f));
    Check(!CostaQuadrosDaSessao.EstadoVisualValido(0f, .4f, .4f, ruim));
}
Check(!CostaQuadrosDaSessao.EstadoVisualValido(float.PositiveInfinity, .2f, .3f, .4f));
for (int ping = 0; ping < 5; ping++)
foreach (int perda in new[] { 1, 3, 5, 10 })
{
    var rng = new Random(19 + ping);
    var pacotes = new System.Collections.Generic.List<(float tempo, int id)>();
    float atraso = new[] {.030f, .060f, .100f, .150f, .250f}[ping];
    for (int i = 1; i <= 1000; i++)
        if (rng.Next(100) >= perda)
            pacotes.Add((i * .083f + atraso / 2 + (float)rng.NextDouble() * .20f, i));
    pacotes.Sort();
    int maiorAceito = 0;
    quadros.Limpar();
    foreach (var pacote in pacotes)
    {
        bool aceito = quadros.Aceitar(pacote.id, pacote.tempo);
        Check(aceito == (pacote.id > maiorAceito));
        if (aceito) maiorAceito = pacote.id;
    }
    Check(quadros.AtrasoVisual is >= .12f and <= .24f);
}
using (var origem = new CostaWire())
using (var destino = new CostaWire())
{
    origem.SendState(Encoding.UTF8.GetBytes("{\"mundo\":1}"), "{\"id\":1}");
    origem.SendState(Encoding.UTF8.GetBytes("{\"mundo\":2}"), "{\"id\":1}");
    Check(origem.TakeOutgoing(out byte[] datagrama));
    Check(destino.ReceiveDatagram(datagrama, datagrama.Length));
    Check(destino.Receive(out string recebido) && recebido == "{\"mundo\":2,\"id\":1}");
    Check(!origem.TakeOutgoing(out _));
    Check(!destino.ReceiveDatagram(datagrama, datagrama.Length - 1));
}
// Uma pose pendente não vira uma sequência de poses atrasadas. Comandos
// confiáveis na frente e atrás dela preservam a ordem e não ficam sem envio.
using (var origem = new CostaWire())
using (var destino = new CostaWire())
{
    origem.Send("antes");
    Check(origem.PodeEnviarPose);
    origem.EnviarPose("pose A");
    origem.Send("durante");
    for (int i = 0; i < 250; i++) origem.EnviarPose("pose excedente");
    origem.Send("depois");
    Check(!origem.PodeEnviarPose && !origem.Closed);
    void Consumir(string esperado)
    {
        Check(origem.TakeOutgoing(out byte[] dados));
        Check(destino.ReceiveDatagram(dados, dados.Length));
        Check(destino.Receive(out var texto) && texto == esperado);
    }
    Consumir("antes");
    Check(!origem.PodeEnviarPose);
    Consumir("pose A");
    Check(origem.PodeEnviarPose);
    origem.EnviarPose("pose B");
    Consumir("durante");
    Consumir("depois");
    Consumir("pose B");
    Check(origem.PodeEnviarPose && !origem.TakeOutgoing(out _));
}
using var servidor = new TcpListener(IPAddress.Loopback, 0);
servidor.Start();
int porta = ((IPEndPoint)servidor.LocalEndpoint).Port;
using var tcp = await CostaWire.ConnectTcp(IPAddress.Loopback, porta, default);
using var par = new CostaWire(await servidor.AcceptTcpClientAsync());
tcp.Send("{\"type\":\"ping\"}");
string mensagem = null;
for (int tentativas = 0; tentativas < 100 && !par.Receive(out mensagem); tentativas++)
    await Task.Delay(10);
Check(mensagem == "{\"type\":\"ping\"}");
tcp.EnviarPose("A");
tcp.EnviarPose("B");
using (var prazoPose = new CancellationTokenSource(TimeSpan.FromSeconds(3)))
{
    Check(await Esperar(par, prazoPose.Token) == "A");
    Check(await Esperar(par, prazoPose.Token) == "B");
}
QuadrosNaFila.Testar(Check);
await QuadrosNaFila.TestarTcpFracionado(Check);
using (var prazoEstado = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
{
    var mundo = Encoding.UTF8.GetBytes("{\"mapa\":\"São João\"}");
    foreach (int tamanho in new[] { 31000, 4, 2100, 7 })
    {
        string nome = new string('x', tamanho);
        tcp.SendState(mundo, "{\"nome\":\"" + nome + "\"}");
        Check(await Esperar(par, prazoEstado.Token) == "{\"mapa\":\"São João\",\"nome\":\"" + nome + "\"}");
    }
}
CostaSession.TestarEventos(Check);
CostaSession.TestarAdmissao(Check);
CostaSession.TestarRetomada(Check);
CostaSession.TestarRodadas(Check);
CostaSession.TestarCircuitoMisto(Check);
CostaSession.TestarRedeVariavel(Check);
Console.WriteLine($"{testes} checagens: CostaWire TCP loopback/datagrama, ordem e janelas de variação simuladas.");

if (Array.IndexOf(args, "--carga") >= 0)
    foreach (int clientes in new[] { 2, 4, 8, 16, 32, 64 })
        await CargaLocal(clientes);

static async Task<string> Esperar(CostaWire wire, CancellationToken prazo)
{
    string envelope;
    while (!wire.Receive(out envelope))
        await Task.Delay(1, prazo);
    // A retirada precisa acontecer exatamente uma vez.
    return envelope;
}

static async Task CargaLocal(int quantidade)
{
    const int rodadas = 24;
    using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(20));
    using var escuta = new TcpListener(IPAddress.Loopback, 0);
    escuta.Start(quantidade);
    int porta = ((IPEndPoint)escuta.LocalEndpoint).Port;
    using var processo = Process.GetCurrentProcess();
    var cpuAntes = processo.TotalProcessorTime;
    var tempo = Stopwatch.StartNew();
    var tarefas = new Task[quantidade * 2];
    for (int i = 0; i < quantidade; i++)
    {
        int indice = i;
        tarefas[i * 2] = Eco();
        tarefas[i * 2 + 1] = Enviar(indice);
    }
    await Task.WhenAll(tarefas);
    tempo.Stop();
    processo.Refresh();
    Console.WriteLine($"Loopback {quantidade,2}: {quantidade * rodadas,4} ecos; {tempo.Elapsed.TotalMilliseconds:F0} ms total; " +
        $"{(processo.TotalProcessorTime - cpuAntes).TotalMilliseconds:F0} ms CPU e {processo.WorkingSet64 / 1048576.0:F1} MiB RSS do processo combinado.");

    async Task Eco()
    {
        using var par = new CostaWire(await escuta.AcceptTcpClientAsync(prazo.Token));
        for (int rodada = 0; rodada < rodadas; rodada++)
            par.Send(await Esperar(par, prazo.Token));
        // Não fechar antes que o writer libere o último eco.
        if (await Esperar(par, prazo.Token) != "fim")
            throw new InvalidOperationException("Fechamento de teste inesperado.");
        par.Send("ok");
        while (!par.Closed)
            await Task.Delay(1, prazo.Token);
    }

    async Task Enviar(int cliente)
    {
        using var wire = await CostaWire.ConnectTcp(IPAddress.Loopback, porta, prazo.Token);
        for (int rodada = 0; rodada < rodadas; rodada++)
        {
            string mensagem = $"{{\"cliente\":{cliente},\"rodada\":{rodada}}}";
            wire.Send(mensagem);
            if (await Esperar(wire, prazo.Token) != mensagem)
                throw new InvalidOperationException("Eco duplicado, trocado ou corrompido.");
        }
        wire.Send("fim");
        if (await Esperar(wire, prazo.Token) != "ok")
            throw new InvalidOperationException("Fechamento de teste não confirmado.");
    }
}

namespace UnityEngine
{
    internal static class Debug
    {
        internal static void LogWarning(string s) => Console.Error.WriteLine(s);
    }
}
