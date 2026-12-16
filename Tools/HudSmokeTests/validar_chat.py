"""A/B .NET 8 de formatação local do chat. Não carrega fontes, Unity, Vivox ou rede."""
import os
from pathlib import Path
import subprocess
import tempfile

p = Path(__file__).resolve().parents[2] / "Assets/HarborPrototype"
chat = (p / "HarborRunChat.cs").read_text(encoding="utf-8")
sessao = (p / "CostaSession.cs").read_text(encoding="utf-8")


def trecho(s, ini, fim):
    i = s.index(ini)
    return s[i:s.index(fim, i)]


programa = '''
using System;
class CostaSession {
''' + trecho(sessao, 'internal readonly struct ChatMessage', 'private readonly List<ChatMessage>') + '''
}
class Program {
    class Conteudo { public string text; }
    private readonly Conteudo chatMeasureContent = new();
''' + trecho(chat, 'private const int MaxLinhasDoChat', 'private readonly List<string> activeSpeakers') + '''
''' + trecho(chat, 'private string LinhaDoChat(', 'private CostaControlesHud.GestoPtt') + r'''
    // Expressão e limites anteriores ao reaproveitamento, como referência independente.
    static string LimitarTextoDoChatAntes(string texto, int limite)
    {
        if (string.IsNullOrEmpty(texto))
            return "";
        string limpo = texto.Replace('\r', ' ').Replace('\n', ' ');
        return limpo.Length > limite ? limpo.Substring(0, limite) : limpo;
    }

    static string Antes(CostaSession.ChatMessage msg) => msg.System
        ? LimitarTextoDoChatAntes(msg.Text, 200)
        : $"{LimitarTextoDoChatAntes(msg.Sender, 32)}: {LimitarTextoDoChatAntes(msg.Text, 200)}";

    int verificacoes;
    static void Main() => new Program().Testar();

    void Validar(bool ok)
    {
        if (!ok) throw new Exception("Falha no caso " + verificacoes);
        verificacoes++;
    }

    void Testar()
    {
        string[] textos = { null, "", "Leve", "Léve", "a: b", "[DM]", "Espaço ",
            "\n", "\r\n", "  ", "Gui\r: z\n", new string('z', 32), new string('z', 33),
            new string('x', 199) + "🚗", new string('x', 199) + "\nabc", new string('X', 5000) };
        var r = new Random(1512);
        for (int f = 0; f < 4000; f++)
        {
            int total = f % 7;
            for (int i = 0; i < total; i++)
            {
                var m = new CostaSession.ChatMessage(textos[r.Next(textos.Length)],
                    textos[r.Next(textos.Length)], 42f, r.Next(3) == 0, r.Next(8));
                string a = Antes(m), b = LinhaDoChat(i, m);
                Validar(a == b);
                Validar(ReferenceEquals(b, LinhaDoChat(i, m)));
            }
            LiberarLinhasDoChat(total);
            for (int i = total; i < 6; i++)
                Validar(linhasDoChat == null || linhasDoChat[i] == null);
        }
        var mensagens = new CostaSession.ChatMessage[6];
        for (int i = 0; i < mensagens.Length; i++)
            mensagens[i] = new($"Vizinho {i}", $"Vamos para o porto de carro? {i}", 42f);
        long Medir(bool novo, int vezes)
        {
            long inicio = GC.GetAllocatedBytesForCurrentThread();
            for (int f = 0; f < vezes; f++)
            {
                for (int i = 0; i < 6; i++)
                    chatMeasureContent.text = novo ? LinhaDoChat(i, mensagens[i]) : Antes(mensagens[i]);
                if (novo) LiberarLinhasDoChat(6);
            }
            return GC.GetAllocatedBytesForCurrentThread() - inicio;
        }
        Medir(false, 1000); Medir(true, 1000);
        long antes = Medir(false, 10000), depois = Medir(true, 10000);
        Validar(depois < antes);
        LiberarLinhasDoChat(0);
        Validar(chatMeasureContent.text == "");
        for (int i = 0; i < 6; i++) Validar(linhasDoChat[i] == null);
        Console.WriteLine($"{verificacoes} verificações; 10.000 repinturas de 6 rótulos (.NET, após aquecimento): {antes} B → {depois} B.");
    }
}
'''
with tempfile.TemporaryDirectory(prefix="costa-chat-") as d:
    q = Path(d)
    (q / "Chat.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
<OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
</PropertyGroup></Project>""", encoding="utf-8")
    (q / "Program.cs").write_text(programa, encoding="utf-8")
    subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "-c", "Release"], cwd=q, check=True)
