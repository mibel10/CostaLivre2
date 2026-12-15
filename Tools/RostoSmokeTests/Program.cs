using CostaLivre;
using CostaLivre.Editor;
using System.Numerics;
using System.Reflection;
using System.Runtime.Loader;

int n = 0;
void Exigir(bool ok, string erro)
{
    if (!ok) throw new InvalidOperationException(erro);
    n++;
}
static bool Faixa(float valor) => valor is >= 0f and <= 1f;
static bool Neutro(CostaExpressao e) =>
    e.Acolher == 0f && e.Tensao == 0f && e.Palpebras == 0f && e.Boca == 0f && e.Peso == 0f;

foreach (int hz in new[] { 10, 15, 24, 30, 45, 60, 90, 120 })
foreach (float duracao in new[] { .25f, 1.9f, 3.9f, 6.37f })
foreach (float tom in new[] { -2f, -.47f, 0f, .29f, 1.4f })
foreach (bool leve in new[] { false, true })
{
    bool acento = false, piscou = false;
    for (int i = 0; i <= MathF.Ceiling(hz * duracao); i++)
    {
        float t = (float)i/hz, fase = t/duracao, foco = CostaPlanos.Atencao(t, duracao);
        var rosto = CostaExpressao.Ler(1.3f, tom, fase, foco, t, leve);
        Exigir(Faixa(rosto.Boca) && Faixa(rosto.Acolher) && Faixa(rosto.Tensao)
            && Faixa(rosto.Palpebras) && Faixa(rosto.Peso), "peso inválido");
        Exigir(rosto.Acolher * rosto.Tensao == 0f && (tom > 0f || rosto.Acolher == 0f)
            && (tom < 0f || rosto.Tensao == 0f), "intenção incorreta");
        if (t <= 0 || t >= duracao) Exigir(Neutro(rosto), "corte de fala fora do neutro");
        if (rosto.Boca > .3f && (tom == 0f || rosto.Tensao + rosto.Acolher > .05f)) acento = true;
        if (rosto.Palpebras > .2f) piscou = true;
        Exigir(CostaExpressao.Ler(0f, tom, fase, foco, t, leve).Boca == 0f, "boca sem áudio");
        Exigir(Neutro(rosto.Soltar(1f)) && rosto.Soltar(.25f).Boca == 0f, "saída da fala");
    }
    Exigir(acento && (!leve || !piscou) && (leve || duracao < 1.5f || piscou), "acento/nível de detalhe");
}
foreach (float ruim in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
{
    Exigir(Neutro(CostaExpressao.Ler(1f, ruim, .5f, .7f, 1f, false)), "tom inválido");
    Exigir(Neutro(CostaExpressao.Ler(1f, 1f, ruim, .7f, 1f, false)), "tempo inválido");
    Exigir(CostaExpressao.Ler(ruim, 1f, .5f, .7f, 1f, false).Boca == 0f, "envio de NaN");
}
float Medir()
{
    float soma = 0;
    for (int i = 0; i < 100000; i++)
    {
        float t = i % 97 / 97f;
        soma += CostaExpressao.Ler(t, -.4f, t, .75f, t * 3f, false).Soltar(t * .15f).Palpebras;
    }
    return soma;
}
Medir();
long inicio = GC.GetAllocatedBytesForCurrentThread();
float total = Medir();
long alocacoes = GC.GetAllocatedBytesForCurrentThread() - inicio;
Exigir(total > 0f && alocacoes == 0, "memória no laço puro");
Console.WriteLine($"{n} verificações de expressão 10–120 Hz. 100 mil amostras .NET: {alocacoes} B gerenciados.");

// Usar o mesmo cálculo do importador sobre as malhas em repouso do Blender.
if (args.Length == 2 && args[0] == "--geometria")
{
    string[] canais = { CostaCanaisDoRosto.Fala, CostaCanaisDoRosto.Acolher, CostaCanaisDoRosto.Tensao,
        CostaCanaisDoRosto.Palpebras };
    foreach (var perfil in Enum.GetValues<CostaFormaFacial.Perfil>())
    {
        string nome = perfil == CostaFormaFacial.Perfil.Walker ? "Walker" : "Protagonista" + perfil;
        using var arquivo = new BinaryReader(File.OpenRead(Path.Combine(args[1], nome + ".bin")));
        int nVertices = arquivo.ReadInt32(), nTriangulos = arquivo.ReadInt32();
        Vector3 Ler() => new(arquivo.ReadSingle(), arquivo.ReadSingle(), arquivo.ReadSingle());
        Vector3 e = Ler(), d = Ler(), centro = (e + d) * .5f, cabeca = Ler(), pes = .5f * (Ler() + Ler());
        var eixo = Vector3.Normalize(e - d);
        var y = Vector3.Normalize(cabeca - pes - Vector3.Dot(cabeca - pes, eixo) * eixo);
        var z = Vector3.Normalize(Vector3.Cross(eixo, y));
        if (Vector3.Dot(z, centro - cabeca) < 0f) z = -z;
        float escala = Vector3.Distance(e, d) / .0638f;
        float altura = Vector3.Dot(centro - cabeca, y) / escala;
        float recuo = Vector3.Dot(centro - cabeca, z) / escala;
        Exigir(altura is > .043f and < .054f && recuo is > .070f and < .085f, "proporção incompatível");
        var pontos = new Vector3[nVertices];
        var formas = new Vector3[canais.Length, nVertices];
        int[] contagem = new int[canais.Length];
        for (int j = 0; j < nVertices; j++)
        {
            Vector3 p = (Ler() - centro) / escala;
            pontos[j] = new(Vector3.Dot(p, eixo), Vector3.Dot(p, y), Vector3.Dot(p, z));
            for (int i = 0; i < canais.Length; i++)
            {
                var v = pontos[j];
                var delta = CostaFormaFacial.Deslocar(perfil, canais[i], v.X, v.Y, v.Z);
                formas[i,j] = new(delta.x, delta.y, delta.z);
                if (delta == default) continue;
                Exigir(MathF.Abs(v.X) < .068f && v.Y > -.12f && v.Y < .084f && v.Z > -.023f, "fora da face");
                Exigir(formas[i,j].Length() < .009f, "deslocamento isolado alto");
                contagem[i]++;
            }
        }
        Exigir(contagem.All(c => c > 12), "expressão vazia");
        var indices = new int[3*nTriangulos];
        for (int j=0; j<indices.Length; j++) indices[j]=arquivo.ReadInt32();
        float maximo = 0f;
        var amostra = new Vector3[nVertices];
        int invertidos = 0, testados = 0;
        foreach (float emocao in new[] { -1f, 0f, 1f })
        foreach (float volume in new[] { 0f, 1f })
        foreach (float piscada in new[] { 0f, 1f })
        {
            for (int j=0; j<nVertices; j++)
            {
                Vector3 deslocamento = formas[0,j] * volume + formas[1,j] * MathF.Max(0f, emocao)
                    + formas[2,j] * MathF.Max(0f, -emocao) + formas[3,j] * piscada;
                amostra[j] = pontos[j] + deslocamento;
                maximo = MathF.Max(maximo, deslocamento.Length());
            }
            for (int j=0; j<indices.Length; j+=3)
            {
                int a=indices[j], b=indices[j+1], c=indices[j+2];
                if (pontos[a] == amostra[a] && pontos[b] == amostra[b] && pontos[c] == amostra[c]) continue;
                Vector3 Normal(Vector3[] p) => Vector3.Cross(p[b]-p[a], p[c]-p[a]);
                var original = Normal(pontos);
                if (original == Vector3.Zero) continue; // triângulo degenerado na origem
                testados++;
                if (Vector3.Dot(original, Normal(amostra)) <= 0f) invertidos++;
            }
        }
        Console.WriteLine($"{nome}: {nVertices} vértices, canais {string.Join('/',contagem)}, máximo {maximo*1000:F3} mm, " +
            $"inversões {invertidos}/{testados} triângulos alterados em 12 misturas.");
        Exigir(maximo < .012f && invertidos == 0, "distorção de malha em " + nome);
    }
    return;
}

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
    void Liga(string tipo, string origem, string destino, string metodo)
    {
        var codigo = Metodo(tipo, origem).GetMethodBody().GetILAsByteArray();
        int id = Metodo(destino, metodo).MetadataToken;
        for (int i = 0; i + 4 < codigo.Length; i++)
            if ((codigo[i] == 0x28 || codigo[i] == 0x6f) && BitConverter.ToInt32(codigo, i+1) == id) return;
        throw new Exception($"Falta ligação: {tipo}.{origem} -> {destino}.{metodo}");
    }
    const string corpo = "HarborCharacter";
    Liga("CostaCinematics", "Sample", corpo, "Speak");
    Liga("HarborRun", "AnimarConversaDaOrla", corpo, "Speak");
    Liga(corpo, "Speak", "CostaExpressao", "Ler");
    Liga(corpo, "Speak", corpo, "AtualizarRosto");
    Liga(corpo, "AtualizarRosto", corpo + "+CanaisFaciais", "Aplicar");
    Liga(corpo, "LimparMorador", corpo, "ClearExpression");
    Liga(corpo, "ClearExpression", corpo, "AtualizarRosto");
    Liga("CostaCinematics", "Tick", corpo + "+SaidaDeFala", "Misturar");
    Liga(corpo + "+SaidaDeFala", "Misturar", "CostaExpressao", "Soltar");
    Liga("CostaCinematics", "Sample", "CostaPlanos+Legenda", "Texto");
    Liga("CostaCinematics", "Sample", "CostaPlanos+Legenda", "Resposta");
    Liga("CostaCinematics", "Sample", "CostaCinematics", "AtualizarDublagem");
    Liga("CostaCinematics", "Sample", "CostaCinematics", "Enquadrar");
    Liga("CostaCinematics", "Sample", "CostaCinematics", "MontarTransicao");
    Liga("CostaCinematics", "Enquadrar", "CostaPlanos", "Lente");
    Liga("CostaCinematics", "Compor", "CostaPlanos", "Marca");
    Liga("CostaCinematics", "MontarTransicao", "CostaPlanos", "Mascara");
    Liga("CostaCinematics", "Tick", "CostaPlanos", "Mascara");
    Liga("HarborRun", "LateUpdate", "CostaCinematics", "get_FocoDoPlano");
    Console.WriteLine("19 ligações de fala, rosto, pool, enquadramento, montagem e pulo de cena no assembly.");
}
