using System.Reflection;
using System.Runtime.Loader;
using CostaLivre;

int testes = 0;
void Exigir(bool ok, string nome)
{
    if (!ok) throw new Exception(nome);
    testes++;
}

foreach (int hz in new[] { 10, 15, 24, 30, 45, 60, 90, 120 })
{
    float dt = 1f / hz;
    CostaPosturaBaixa pose = default;
    for (int repeticao = 0; repeticao < 20; repeticao++)
    {
        foreach (bool baixo in new[] { true, false })
        {
            int i = 0;
            do
            {
                float antes = pose.Peso;
                pose.Avancar(baixo, dt);
                Exigir(baixo ? pose.Peso >= antes : pose.Peso <= antes, "inversão");
                Exigir(pose.Queda is >= 0f and <= .421f && pose.Recuo is >= 0f and <= .125f, "envelope");
                Exigir(++i * dt <= (baixo ? .1481f : .1851f) + dt, "transição presa");
            }
            while (pose.Peso != (baixo ? 1f : 0f));
            Exigir(baixo == pose.Ativa, "pose residual");
        }
        pose.Avancar(true, .068f);
        float parcial = pose.Peso;
        foreach (float invalido in new[] { -dt, 0, float.NaN, float.PositiveInfinity })
        {
            pose.Avancar(false, invalido);
            Exigir(pose.Peso == parcial, "timestep inválido");
        }
        pose.Avancar(false, .012f);
        Exigir(pose.Peso > 0f && pose.Peso < parcial, "reversão no meio");
        pose.Avancar(true, 0, true);
        Exigir(pose.Peso == 1f, "saída de slide ou retorno de réplica");
        pose.Avancar(false, 0, true);
        Exigir(!pose.Ativa && pose.Queda == 0f, "reuso");
    }
}

Console.WriteLine($"{testes} verificações de transições de postura OK (10 a 120 Hz).");

// Opcional: dotnet PosturaBaixaSmokeTests.dll Assembly-CSharp.dll pasta-managed
// Confere a entrada da camada no código efetivamente compilado, não só no fonte.
if (args.Length == 2)
{
    AssemblyLoadContext.Default.Resolving += (ctx, id) =>
    {
        string arquivo = Path.GetFullPath(Path.Combine(args[1], id.Name + ".dll"));
        return File.Exists(arquivo) ? ctx.LoadFromAssemblyPath(arquivo) : null;
    };
    var jogo = Assembly.LoadFrom(Path.GetFullPath(args[0]));
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    MethodInfo Metodo(string tipo, string nome) => jogo.GetType("CostaLivre." + tipo, true)
        .GetMethod(nome, flags) ?? throw new Exception(tipo + "." + nome);
    int Ligacao(string de, string origem, string para, string destino)
    {
        var codigo = Metodo(de, origem).GetMethodBody().GetILAsByteArray();
        int id = Metodo(para, destino).MetadataToken;
        for (int i = 0; i + 4 < codigo.Length; i++)
            if ((codigo[i] == 0x28 || codigo[i] == 0x6f) && BitConverter.ToInt32(codigo, i+1) == id)
                return i;
        throw new Exception($"Falta ligação: {de}.{origem} -> {para}.{destino}");
    }

    const string corpo = "HarborCharacter";
    foreach (var (de, origem) in new[]{ ("HarborRun","MovePlayer"), ("CostaRemoteView","Refresh") })
    {
        int movimento = Ligacao(de, origem, corpo, "BodyMotion");
        int postura = Ligacao(de, origem, corpo, "AplicarPosturaBaixa");
        int piso = Ligacao(de, origem, corpo, "PlantFeet");
        Exigir(movimento < postura && postura < piso, "ordem do apoio em " + de);
    }
    Ligacao(corpo, "BodyMotion", "CostaPosturaBaixa", "Avancar");
    Ligacao(corpo, "AmostrarMorador", corpo, "AgacharMorador");
    Ligacao(corpo, "AgacharMorador", corpo, "AplicarPosturaBaixa");
    Ligacao(corpo, "AplicarPosturaBaixa", corpo, "PernaAgachada");
    Ligacao(corpo, "PernaAgachada", corpo, "AlignLimb");
    Console.WriteLine("Amostragem e IK ligados a jogador, réplica e pedestres no assembly.");
}
