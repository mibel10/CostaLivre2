namespace CostaLivre;

internal sealed partial class PttToque
{
    // Somente tipos de entrada/estado; a decisão e o cancelamento vêm de HarborRunChat.
    private static class Time { internal static int frameCount; }
    private readonly struct Rect
    {
        internal bool Contains((int X, int Y) p) => p.X is >= 10 and < 20 && p.Y is >= 10 and < 20;
    }
    private sealed class Touchscreen
    {
        internal static Touchscreen current;
        internal bool added = true, enabled = true;
        internal Dedo[] touches = [];
    }
    private readonly record struct Controle<T>(T Valor) { internal T ReadValue() => Valor; }
    private readonly record struct Pressao(bool isPressed, bool wasPressedThisFrame);
    private readonly record struct Dedo(Controle<int> touchId, Pressao press,
        Controle<(int, int)> position, Controle<(int, int)> startPosition);
    private sealed class CostaTouch
    {
        internal static bool Available = true;
        internal int Ocupado = -1;
        internal bool DedoOcupado(int id) => id == Ocupado;
    }
    private sealed class VozSimulada
    {
        internal int Cancelamentos;
        internal void CancelarPtt() => Cancelamentos++;
    }

    private readonly CostaTouch touch = new();
    private readonly VozSimulada vivoxVoice = new();
    private static Dedo Toque(bool inicio, int id = 4, bool ativo = true, int x = 15, int xInicial = 15) =>
        new(new(id), new(ativo, inicio), new((x, 15)), new((xInicial, 15)));

    private bool Quadro(Touchscreen tela, Dedo[] dedos, bool botaoVisivel = true)
    {
        Touchscreen.current = tela;
        if (tela != null) tela.touches = dedos;
        ++Time.frameCount;
        if (botaoVisivel) quadroDoBotaoPtt = Time.frameCount - 1;
        return LerToquePtt(Time.frameCount / 60.0);
    }

    public static int Main()
    {
        var p = new PttToque();
        var a = new Touchscreen();
        var b = new Touchscreen();
        var erros = new List<string>();
        int total = 0;
        void Exigir(bool ok, string msg) { total++; if (!ok) erros.Add(msg); }
        Exigir(!p.Quadro(a, [Toque(false)]), "dedo já apoiado não inicia");
        Exigir(p.Quadro(a, [Toque(true)]) && p.Quadro(a, [Toque(false)]), "toque mantém dono na mesma tela");
        Exigir(!p.Quadro(b, [Toque(false)]), "substituição da tela não herda PTT com mesmo ID do contato");
        Exigir(!p.Quadro(a, [Toque(false)]), "volta para tela antiga não restaura posse");
        Exigir(p.Quadro(b, [Toque(true)]) && p.Quadro(b, [Toque(false)]), "novo toque na substituta funciona");
        b.added = false;
        Exigir(!p.Quadro(b, [Toque(false)]), "dispositivo removido não mantém PTT");
        b.added = true;
        Exigir(!p.Quadro(b, [Toque(false)]), "dispositivo recolocado precisa de novo gesto");
        Exigir(p.Quadro(b, [Toque(true)]), "novo toque após recolocar");
        b.enabled = false;
        Exigir(!p.Quadro(b, [Toque(false)]), "dispositivo desativado não mantém PTT");
        b.enabled = true;
        Exigir(!p.Quadro(b, [Toque(false)]), "reativar não reinicia PTT");
        Exigir(p.Quadro(b, [Toque(true)]) && !p.Quadro(null, []), "sem tela solta a voz");
        Exigir(!p.Quadro(b, [Toque(false)]), "retorno após tela nula exige início");
        Exigir(!p.Quadro(b, [Toque(true, xInicial: 4)]), "arrastar de fora não inicia");
        Exigir(p.Quadro(b, [Toque(true)]) && !p.Quadro(b, [Toque(false, x: 8)]), "sair do botão encerra");
        Exigir(!p.Quadro(b, [Toque(false)]), "arrastar de volta não reabre");
        p.touch.Ocupado = 4;
        Exigir(!p.Quadro(b, [Toque(true)]), "dedo de gameplay não abre PTT");
        p.touch.Ocupado = -1;
        Exigir(!p.Quadro(b, [Toque(false)]), "dedo liberado não reabre sem novo pressionamento");
        Exigir(p.Quadro(b, [Toque(true)]) && !p.Quadro(b, [Toque(false)], false), "botão fora do último quadro não transmite");
        Exigir(p.Quadro(b, [Toque(true)]), "toque retoma após interface");
        p.InterromperPtt();
        Exigir(p.vivoxVoice.Cancelamentos == 1 && !p.Quadro(b, [Toque(false)]), "cancelamento do jogo descarta a captura");
        Exigir(p.Quadro(b, [Toque(true)]) && p.Quadro(b, [Toque(true, id: 5), Toque(false)]),
            "segundo dedo não rouba captura do primeiro");
        Exigir(!p.Quadro(b, [Toque(false, id: 5)]) && p.Quadro(b, [Toque(true, id: 5)]),
            "após soltar, segundo dedo requer novo movimento inicial");
        foreach (var erro in erros) Console.Error.WriteLine(erro);
        Console.WriteLine($"PTT por toque: {total - erros.Count}/{total} casos de entrada local; sem microfone ou rede.");
        return erros.Count == 0 ? 0 : 1;
    }
}
