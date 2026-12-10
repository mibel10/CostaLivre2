using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using CostaLivre;

int testes = 0;
void Check(bool condicao)
{
    if (!condicao) throw new InvalidOperationException($"Falhou na checagem {testes + 1}");
    testes++;
}
var quadros = new CostaQuadrosDaSessao();
Check(quadros.Aceitar(0, 0));
Check(!quadros.Aceitar(-1, .01f));
Check(quadros.Aceitar(1, .02f));
Check(quadros.Aceitar(3, .04f));
Check(!quadros.Aceitar(2, .06f));
Check(!quadros.Aceitar(3, .08f));
Check(!quadros.Aceitar(0, .08f));
Check(!quadros.TemDados);
Check(quadros.Aceitar(4, .23f));
Check(quadros.TemDados && quadros.AtrasoVisual > .12f && quadros.AtrasoVisual <= .24f);
quadros.Limpar();
Check(!quadros.TemDados && quadros.Aceitar(1, .25f));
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
Console.WriteLine($"{testes} checagens: CostaWire TCP loopback/datagrama, ordem e janelas de variação simuladas.");

namespace UnityEngine
{
    internal static class Debug
    {
        internal static void LogWarning(string s) => Console.Error.WriteLine(s);
    }
}
