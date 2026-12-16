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
                Exigir(pose.MisturarApoio(0f, 0f) == 0f, "pé livre preso no meio do agachamento");
                Exigir(pose.MisturarApoio(1f, 1f) == 1f, "apoio comum perdido");
                Exigir(pose.MisturarApoio(0f, 1f) == pose.Peso &&
                    pose.MisturarApoio(1f, 0f) == 1f - pose.Peso, "apoio fora da curva das pernas");
                Exigir(pose.Queda is >= 0f and <= .460f && pose.Recuo is >= 0f and <= .157f, "envelope");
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

float ultimo = 0f;
for (int i = 0; i <= 1000; i++)
{
    float t = i / 1000f;
    float transicao = CostaPosturaBaixa.FimDoDeslize(t);
    Exigir(transicao >= ultimo && transicao - ultimo < .005f && transicao <= 1f, "descontinuidade do deslize");
    if (i <= 680 || i == 1000) Exigir(transicao == (i == 1000 ? 1f : 0f), "emenda fora da janela");
    ultimo = transicao;
}
Console.WriteLine($"{testes} verificações de transições de postura OK (10 a 120 Hz).");

int anteriores = testes;
CostaPosturaBaixa furtiva = default;
furtiva.Avancar(true, 0f, true);
var parada = furtiva.Pe(true);
foreach (int hz in new[] { 10, 15, 24, 30, 45, 60, 90, 120 })
foreach (float velocidade in new[] { .42f, 1f, 2f })
{
    CostaPassada ritmo = default;
    float dt = 1f / hz;
    for (int i = 0; i < hz * 4; i++)
    {
        bool bateu = ritmo.Avancar(velocidade * dt, velocidade, false, true);
        furtiva.Deslocar(0f, velocidade, ritmo.Ciclo, dt, i == 0);
        var apoio = furtiva.Pe(ritmo.Esquerdo);
        float fase = ritmo.Ciclo - (ritmo.Esquerdo ? 0f : .5f);
        Exigir(MathF.Abs(apoio.Y - .081f) < 1e-5f, "apoio no ar");
        Exigir(MathF.Abs(apoio.Z + 1.6f * fase - .46f) < 1e-5f, "apoio longitudinal deslizando");
        if (bateu) Exigir(fase < velocidade * dt / 1.6f + .0001f, "som defasado");
    }
    for (int i = 0; i < hz; i++) furtiva.Deslocar(0f, 0f, 0f, dt, false);
    Exigir(furtiva.Pe(true).Equals(parada), "passo fantasma após parada");
}

foreach (float invalido in new[] {float.NaN, float.NegativeInfinity, float.PositiveInfinity, -80f})
{
    furtiva.Deslocar(invalido, .1f, .2f, .1f, true);
    Exigir(furtiva.Pe(true).Equals(parada), "velocidade inválida");
    furtiva.Deslocar(1f, 0f, invalido, .1f, true);
    Exigir(furtiva.Pe(true).Equals(parada), "fase inválida");
}
for (int direcao = 0; direcao < 24; direcao++)
{
    float angulo = direcao * (MathF.PI / 12f);
    float x = MathF.Sin(angulo), z = MathF.Cos(angulo);
    for (int i = 0; i < 1000; i++)
    {
        float fase = i / 1000f;
        furtiva.Deslocar(x, z, fase, 0f, true);
        var e = furtiva.Pe(true);
        var d = furtiva.Pe(false);
        Exigir(e.X < -.06f && d.X > .06f, "pés cruzados");
        Exigir(e.Y is >= .08f and < .15f && d.Y is >= .08f and < .15f, "altura");
        Exigir(e.Y == .081f || d.Y == .081f, "sem apoio");
        Exigir(MathF.Abs(e.Ponta) < 8f && MathF.Abs(d.Ponta) < 8f, "ponta exagerada");
        Exigir(MathF.Abs(furtiva.Balanco) < .025f && MathF.Abs(furtiva.Elevacao) < .013f, "balanço");
        furtiva.Deslocar(-x, z, (fase + .5f) % 1f, 0f, true);
        var outro = furtiva.Pe(false);
        Exigir(MathF.Abs(e.X + outro.X) + MathF.Abs(e.Z - outro.Z) + MathF.Abs(e.Y - outro.Y) < .0001f, "assimetria");
    }
    furtiva.Deslocar(x, z, .99999f, 0f, true);
    var fim = furtiva.Pe(true);
    furtiva.Deslocar(x, z, 0f, 0f, true);
    var comeco = furtiva.Pe(true);
    Exigir(MathF.Abs(fim.X - comeco.X) + MathF.Abs(fim.Z - comeco.Z) + MathF.Abs(fim.Y - comeco.Y) < .0001f, "salto ao repetir");
}

static float Medir(int repeticoes)
{
    CostaPosturaBaixa pose = default;
    float soma = 0f;
    for (int i=0; i<repeticoes; i++)
    {
        pose.Avancar(i % 600 > 30, 1f / 60f);
        pose.Deslocar(.2f, .8f, (i % 48) / 48f, 1f / 60f, false);
        soma += pose.Pe(true).Y + pose.Pe(false).Y + pose.Balanco;
    }
    return soma;
}
Medir(10000);
long inicio = GC.GetAllocatedBytesForCurrentThread();
float soma = Medir(100000);
long alocados = GC.GetAllocatedBytesForCurrentThread() - inicio;
Exigir(soma > 0f && alocados == 0, "alocação recorrente na curva pura");
Console.WriteLine($"{testes-anteriores} verificações de marcha baixa; 100 mil amostras puras: {alocados} B gerenciados (.NET, não Player).");

// Exportar apenas alvos numéricos para o teste opcional de alcance no Blender.
if (args.Length == 2 && args[0] == "--alvos")
{
    using var saida = new StreamWriter(args[1]);
    saida.WriteLine(FormattableString.Invariant($"{CostaPosturaBaixa.Lombar},{CostaPosturaBaixa.Dorsal},{CostaPosturaBaixa.Peito},{CostaPosturaBaixa.Cabeca},{CostaPosturaBaixa.AberturaDoJoelho},{CostaPosturaBaixa.AbrirBracos},{CostaPosturaBaixa.Ombro},{CostaPosturaBaixa.Cotovelo}"));
    for (int direcao = -1; direcao < 16; direcao++)
    for (int i = 0; i < 96; i++)
    {
        float angulo = direcao * (MathF.PI / 8f);
        float ciclo = i / 96f;
        furtiva.Deslocar(direcao < 0 ? 0f : MathF.Sin(angulo), direcao < 0 ? 0f : MathF.Cos(angulo), ciclo, 0f, true);
        var e = furtiva.Pe(true);
        var d = furtiva.Pe(false);
        float fase = direcao < 0 ? ciclo : CostaPassada.NoClipe(ciclo, false);
        saida.WriteLine(FormattableString.Invariant($"{direcao},{fase},{furtiva.Balanco},{furtiva.Elevacao-furtiva.Queda},{-furtiva.Recuo},{e.X},{e.Y},{e.Z},{d.X},{d.Y},{d.Z},{furtiva.Torcao}"));
    }
    return;
}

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
    Ligacao(corpo, "PoseSlide", "CostaPosturaBaixa", "FimDoDeslize");
    Ligacao(corpo, "PoseSlide", corpo, "AplicarPosturaBaixa");
    Ligacao(corpo, "PoseSlide", corpo, "RecolherPernaDoDeslize");
    Ligacao(corpo, "PoseSlide", corpo, "SoltarMaoDoDeslize");
    Ligacao(corpo, "BodyMotion", "CostaPosturaBaixa", "Avancar");
    Ligacao(corpo, "BodyMotion", "CostaPosturaBaixa", "Deslocar");
    Ligacao(corpo, "PlantFoot", "CostaPosturaBaixa", "MisturarApoio");
    Ligacao(corpo, "AplicarPosturaBaixa", "CostaPosturaBaixa", "Pe");
    Ligacao(corpo, "AmostrarMorador", corpo, "AgacharMorador");
    Ligacao(corpo, "AgacharMorador", corpo, "AplicarPosturaBaixa");
    Ligacao(corpo, "AplicarPosturaBaixa", corpo, "PernaAgachada");
    Ligacao(corpo, "PernaAgachada", corpo, "AlignLimb");
    Console.WriteLine("Amostragem e IK ligados a jogador, réplica e pedestres no assembly.");
}
