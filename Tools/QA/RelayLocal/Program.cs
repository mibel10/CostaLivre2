// Integração de transporte, não de personagens. O relay só escuta em loopback.
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using CostaLivre;

using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(30));
var cancelamento = limite.Token;
Console.CancelKeyPress += (_, e) => { e.Cancel = true; limite.Cancel(); };

string servidor = Path.GetFullPath(Path.Combine("Server", "relay", "relay.mjs"));
if (!File.Exists(servidor)) throw new Exception("Inicie o ensaio na raiz do repositório.");
if (!Directory.Exists(Path.Combine("Server", "relay", "node_modules", "ws")))
    throw new Exception("Execute npm ci --ignore-scripts em Server/relay antes do ensaio.");

int Porta(TcpListener tcp) => ((IPEndPoint)tcp.LocalEndpoint).Port;
int porta;
using (var livre = new TcpListener(IPAddress.Loopback, 0))
{
    livre.Start();
    porta = Porta(livre);
}

var inicio = new ProcessStartInfo("node") {
    RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false
};
inicio.ArgumentList.Add(servidor);
inicio.Environment["PORT"] = porta.ToString();
inicio.Environment["BIND"] = "127.0.0.1";
inicio.Environment["TRUST_RENDER_PROXY"] = "0";

var pronto = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
using var node = new Process { StartInfo = inicio, EnableRaisingEvents = true };
node.OutputDataReceived += (_, e) =>
{
    // Não copiar logs do relay (contêm identificadores temporários).
    if (e.Data?.Contains("\"event\":\"relay_listening\"") == true) pronto.TrySetResult();
};
node.ErrorDataReceived += (_, _) => { };
node.Exited += (_, _) => pronto.TrySetException(new Exception("O relay encerrou antes de aceitar conexões."));
node.Start();
string fase = "inicialização";
int entregas = 0;
try
{
    node.BeginOutputReadLine();
    node.BeginErrorReadLine();
    await pronto.Task.WaitAsync(cancelamento);
    string endereco = $"ws://127.0.0.1:{porta}";
    Exigir(CostaInternetRoom.TryEndpoint(endereco, out var destino) && destino.IsLoopback, "Endereço local");
    using var consulta = new HttpClient(new HttpClientHandler { UseProxy = false });
    using var local = new TcpListener(IPAddress.Loopback, 0);
    local.Start();

    // Limite de 30 consultas/minuto do próprio serviço. Em vez de uma consulta
    // por quadro, o ensaio aceita no máximo cinco por mudança de metadados.
    async Task AguardarLista(string codigo, string nome, int quantidade, bool trancada, int protocolo = 0, int modo = 0)
    {
        var uri = CostaInternetRoom.HttpEndpoint(destino, "/rooms");
        for (int i = 0; i < 5; i++)
        {
            await Task.Delay(80, cancelamento);
            using var lista = JsonDocument.Parse(await consulta.GetStringAsync(uri, cancelamento));
            var salas = lista.RootElement.GetProperty("rooms");
            if (nome == null && salas.GetArrayLength() == 0) return;
            if (nome != null && salas.GetArrayLength() == 1 &&
                salas[0].GetProperty("code").GetString() == codigo &&
                salas[0].GetProperty("name").GetString().EndsWith(nome, StringComparison.Ordinal) &&
                salas[0].GetProperty("players").GetInt32() == quantidade &&
                salas[0].GetProperty("maxPlayers").GetInt32() == CostaSession.MaxPlayers &&
                salas[0].GetProperty("protocol").GetInt32() == protocolo &&
                salas[0].GetProperty("mode").GetInt32() == modo &&
                salas[0].GetProperty("locked").GetBoolean() == trancada) return;
        }
        throw new Exception("Listagem divergente");
    }

    fase = "abertura e anúncio";
    using var primeiro = new CostaInternetRoom(destino);
    using var propria = await primeiro.Host(Porta(local), "Orla", "Ana", true, false, cancelamento);
    using var propriaNoServidor = new CostaWire(await local.AcceptTcpClientAsync(cancelamento));
    propria.Send("host local");
    await Receber(propriaNoServidor, "host local");
    string codigo = primeiro.Code;
    await AguardarLista(codigo, "Orla", 1, false);

    fase = "convite e tráfego";
    Exigir(CostaInternetRoom.TryInvite($"{endereco}/join/{codigo}", endereco, out var url, out var sala)
        && sala == codigo && new Uri(url) == destino, "Código de convite inválido");
    using var visitante = await CostaInternetRoom.Join(destino, sala, cancelamento);
    using var ladoHost = await Aceitar(primeiro);
    await Trocar(ladoHost, visitante);
    primeiro.UpdateListing("Praça", "Ana", true, 2, CostaSession.MaxPlayers, true, 46, 3);
    await AguardarLista(codigo, "Praça", 2, true, 46, 3);
    primeiro.UpdateListing("Privada", "Ana", false, 2, CostaSession.MaxPlayers, true);
    await AguardarLista(codigo, null, 0, false);

    fase = "atualização concorrente do anúncio";
    // Simula o envio anterior congestionado sem depender de timing de rede.
    // O anúncio definitivo deve chegar assim que o controle for liberado.
    var controle = (SemaphoreSlim)typeof(CostaInternetRoom)
        .GetField("controlSend", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
        .GetValue(primeiro)!;
    await controle.WaitAsync(cancelamento);
    try
    {
        primeiro.UpdateListing("Obsoleta", "Ana", true, 1, CostaSession.MaxPlayers, false, 59, 1);
        primeiro.UpdateListing("Intermediária", "Ana", false, 2, CostaSession.MaxPlayers, true, 59, 1);
        primeiro.UpdateListing("Final", "Ana", true, 2, CostaSession.MaxPlayers, false, 59, 2);
    }
    finally { controle.Release(); }
    await AguardarLista(codigo, "Final", 2, false, 59, 2);

    fase = "saída do anfitrião";
    var posse = visitante.Posse;
    Exigir(posse != null, "Autorização de migração ausente");
    primeiro.Dispose();
    while (!visitante.Closed || !primeiro.Ended) await Task.Delay(10, cancelamento);
    // A sala era pública no instante da falha; a migração não pode deixá-la
    // disponível na lista enquanto ninguém é anfitrião.
    await AguardarLista(codigo, null, 0, false);

    fase = "migração";
    using var segundo = new CostaInternetRoom(destino);
    using var promovida = await segundo.Claim(Porta(local), codigo, posse, cancelamento);
    using var promovidaNoServidor = new CostaWire(await local.AcceptTcpClientAsync(cancelamento));
    Exigir(segundo.Code == codigo && posse.Tomar(destino, codigo) == null, "Posse não consumida");
    promovida.Send("host promovido");
    await Receber(promovidaNoServidor, "host promovido");

    fase = "migração sem anúncio do novo anfitrião";
    // Claim não envia metadados. Nunca mostrar nome/vagas do host antigo.
    await AguardarLista(codigo, null, 0, false);

    fase = "reentrada";
    segundo.UpdateListing("Ponte", "Bia", true, 1, CostaSession.MaxPlayers, false);
    await AguardarLista(codigo, "Ponte", 1, false);
    using var volta = await CostaInternetRoom.Join(destino, codigo, cancelamento);
    using var novoHost = await Aceitar(segundo);
    await Trocar(novoHost, volta);
    volta.Dispose();
    while (!novoHost.Closed) await Task.Delay(10, cancelamento);
    fase = "remoção de sala pública na saída voluntária";
    segundo.PrepararSaidaVoluntaria();
    segundo.Dispose();
    await AguardarLista(codigo, null, 0, false);

    fase = "remoção de sala vazia após saída abrupta";
    using var vazia = new CostaInternetRoom(destino);
    using var canalVazio = await vazia.Host(Porta(local), "Vazia", "Cris", true, false, cancelamento);
    using var canalVazioLocal = new CostaWire(await local.AcceptTcpClientAsync(cancelamento));
    await AguardarLista(vazia.Code, "Vazia", 1, false);
    vazia.Dispose();
    await AguardarLista(vazia.Code, null, 0, false);

    Console.WriteLine($"Relay local OK: host, convite, listagem concorrente, privacidade, saída abrupta, migração e reentrada; {entregas} quadros TCP/WebSocket.");
}
catch (Exception e)
{
    // Não imprimir URLs de objetos WebSocket nem parâmetros de migração.
    Console.Error.WriteLine($"Falha em {fase}: {e.GetType().Name}" + (e.GetType() == typeof(Exception) ? ": " + e.Message : ""));
    return 1;
}
finally
{
    if (!node.HasExited) node.Kill();
    await node.WaitForExitAsync();
}
return 0;

static void Exigir(bool ok, string erro)
{
    if (!ok) throw new Exception(erro);
}

async Task<CostaWire> Aceitar(CostaInternetRoom anfitriao)
{
    CostaWire par;
    while (!anfitriao.TryAccept(out par)) await Task.Delay(5, cancelamento);
    return par;
}

async Task Receber(CostaWire canal, string esperado)
{
    string mensagem;
    int tamanho;
    while (!canal.Receive(out mensagem, out tamanho))
    {
        Exigir(!canal.Closed, "Canal encerrado antes da entrega");
        await Task.Delay(5, cancelamento);
    }
    Exigir(mensagem == esperado && tamanho == Encoding.UTF8.GetByteCount(esperado) + 4,
        "Texto ou tamanho alterado");
    entregas++;
}

async Task Trocar(CostaWire host, CostaWire convidado)
{
    host.Send("Início da sessão");
    await Receber(convidado, "Início da sessão");
    convidado.Send("Píer");
    await Receber(host, "Píer");
    host.SendState(Encoding.UTF8.GetBytes("{\"sala\":42}"), "{\"nome\":\"João\"}");
    await Receber(convidado, "{\"sala\":42,\"nome\":\"João\"}");
    // O mesmo socket reutiliza o buffer, mas não envia a sobra do quadro grande.
    foreach (int tamanho in new[] { 32000, 3 })
    {
        var estado = new string('a', tamanho);
        host.SendState(Encoding.UTF8.GetBytes("{\"sala\":42}"), "{\"estado\":\"" + estado + "\"}");
        await Receber(convidado, "{\"sala\":42,\"estado\":\"" + estado + "\"}");
    }
    var longo = new string('x', CostaWire.Limit);
    convidado.Send(longo);
    await Receber(host, longo);
}

// Somente a constante da sessão e as duas APIs Unity usadas pelo transporte.
namespace CostaLivre { internal static class CostaSession { internal const int MaxPlayers = 16; } }
namespace UnityEngine
{
    internal static class JsonUtility
    {
        internal static string ToJson(object dados) =>
            JsonSerializer.Serialize(dados, new JsonSerializerOptions { IncludeFields = true });
    }
    internal static class Debug { internal static void LogWarning(string mensagem) => Console.Error.WriteLine(mensagem); }
}
