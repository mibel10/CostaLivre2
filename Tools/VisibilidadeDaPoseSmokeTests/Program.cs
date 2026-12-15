using CostaLivre;
using System.Reflection;
using System.Runtime.Loader;

int n = 0;
void Exigir(bool ok, string erro)
{
    if (!ok) throw new InvalidOperationException(erro);
    n++;
}

const float longe = 80f * 80f;
Exigir(CostaRitmoDaPose.Distancia(longe, longe, 1f) == 1f, "P2");
Exigir(CostaRitmoDaPose.Distancia(longe, 3f, float.PositiveInfinity) == 3f, "P1");
Exigir(CostaRitmoDaPose.Distancia(2f, longe, longe) == 2f, "interação");
foreach (float d in new[] { float.NaN, float.NegativeInfinity, float.PositiveInfinity, -1f })
    Exigir(CostaRitmoDaPose.Distancia(d, d, d) == 0f, "distância não confiável");
foreach (int hz in new[] { 10, 15, 24, 30, 45, 60, 90, 120 })
foreach (int id in new[] { -101, 0, 1, 2, 3 })
foreach (bool leve in new[] { false, true })
foreach (int salto in new[] { 1, 2, 3, 4 })
{
    float dt = 1f / hz;
    CostaRitmoDaPose pose = default;
    int origem = int.MaxValue - 7;
    for (int i = 0; i < hz * 5; i += salto)
    {
        bool fez = pose.Avancar(unchecked(origem + i), id, (double)i/hz, dt, longe,
            false, leve, out float delta, visivel: false);
        if (i == 0) Exigir(fez && delta == dt, "sem pose de entrada");
        if (i > 2) Exigir(!fez && pose.Oculta && delta == 0, "passou fora do quadro");
    }
    Exigir(pose.Avancar(200, id, 5, dt, longe, false, leve, out float retorno, true)
        && !pose.Oculta && retorno == dt, "volta imediata sem saltar 5 segundos");
    for (int i = 1; i < hz; i++)
    {
        bool movimento = i % 3 == 1, interacao = i % 3 == 2;
        float d = movimento || interacao ? longe : CostaRitmoDaPose.PrimeiroPlano2;
        Exigir(pose.Avancar(200 + i, id, 5d + (double)i/hz, dt, d, movimento, leve, out float amostra,
            visivel: false, essencial: interacao) && Math.Abs(amostra - dt) < 1e-5f, "perdeu amostra crítica");
    }
    // Um mesmo frame pode exigir uma reavaliação, mas nunca um segundo delta.
    Exigir(pose.Avancar(199 + hz, id, 5d + (double)(hz - 1)/hz, dt, longe, false, leve, out float repetida,
        visivel: false, essencial: true) && repetida == 0f, "dobrou o relógio");
    pose = default;
    Exigir(pose.Avancar(0, id, 0, dt, longe, false, leve, out float nova, false)
        && nova == dt && !pose.Oculta, "vazou estado do ocupante anterior");
}

static int Contar(bool todosVisiveis)
{
    int chamadas = 0;
    for (int ator = 0; ator < 64; ++ator)
    {
        CostaRitmoDaPose ritmo = default;
        for (int f = 0; f < 60 * 60; ++f)
        {
            // Metade dos atores na tela. Troca de enquadramento a cada dez segundos.
            bool visivel = todosVisiveis || (ator + f / 600) % 2 == 0;
            if (ritmo.Avancar(f, ator, f / 60d, 1f / 60f, longe, false, true, out _, visivel)) chamadas++;
        }
    }
    return chamadas;
}
Contar(false);
long inicio = GC.GetAllocatedBytesForCurrentThread();
int antes = Contar(true), depois = Contar(false);
long alocado = GC.GetAllocatedBytesForCurrentThread() - inicio;
Exigir(antes >= 57600 && depois > 28800 && depois < 30000, "contagem de pedidos distantes");
Exigir(alocado == 0, "alocação na política pura");
Console.WriteLine($"{n} verificações. 64 atores distantes, 3600 quadros: {antes} pedidos só com LOD; " +
    $"{depois} com 50% fora da tela. {alocado} B gerenciados no laço .NET, não mede o Player.");

// Opcional: inspecionar as chamadas compiladas. Não simula renderização da Unity.
if (args.Length == 2)
{
    AssemblyLoadContext.Default.Resolving += (ctx, id) =>
    {
        var caminho = Path.GetFullPath(Path.Combine(args[1], id.Name + ".dll"));
        return File.Exists(caminho) ? ctx.LoadFromAssemblyPath(caminho) : null;
    };
    var jogo = Assembly.LoadFrom(Path.GetFullPath(args[0]));
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    MethodInfo Metodo(string tipo, string nome) => jogo.GetType("CostaLivre." + tipo, true)
        .GetMethod(nome, flags) ?? throw new Exception(tipo + "." + nome);
    void Liga(string tipo, string origem, string destino, string metodo, bool esperado = true)
    {
        var codigo = Metodo(tipo, origem).GetMethodBody().GetILAsByteArray();
        int id = Metodo(destino, metodo).MetadataToken;
        bool achou = false;
        for (int i = 0; i + 4 < codigo.Length; i++)
            if ((codigo[i] == 0x28 || codigo[i] == 0x6f) && BitConverter.ToInt32(codigo, i+1) == id) achou = true;
        Exigir(achou == esperado, $"{tipo}.{origem} -> {destino}.{metodo}");
    }
    const string corpo = "HarborCharacter";
    Liga("HarborRun", "Update", "HarborBlockout", "ObservarAtores");
    Liga("HarborBlockout", "ObservarAtores", corpo + "+Art", "Observar");
    Liga(corpo, "DeveAmostrar", corpo + "+Art", "DistanciaParaPose");
    Liga(corpo, "DeveAmostrar", corpo, "PeleEnquadrada");
    Liga(corpo, "DeveAmostrar", "CostaRitmoDaPose", "Avancar");
    foreach (string nome in new[] { "AnimateDistance", "AmostrarMorador", "AmostrarRepousoDeNpc" })
        Liga(corpo, nome, corpo, "DeveAmostrar");
    foreach (string nome in new[] { "Animate", "PassoRemoto", "PosaAoVolante", "Sentar", "CruzarPorta", "PlantFeet" })
        Liga(corpo, nome, corpo, "DeveAmostrar", false);
    Console.WriteLine("Câmeras, pele e relógio ligados aos três caminhos de NPC. Grafo crítico fora do corte.");
}
