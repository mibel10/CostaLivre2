// dotnet run -c Release -p:UnityManagedDir=... [-- Assembly-CSharp.dll pasta/Managed]
// Usa a própria matemática do contato e Vector3 do Player, não PhysX ou Mecanim.
using CostaLivre;
using System.Reflection;
using System.Runtime.Loader;
using UnityEngine;

ProvaParkour.Conferir();
int testes = 0;
void Exigir(bool ok, string caso)
{
    if (!ok) throw new InvalidOperationException(caso);
    testes++;
}

foreach (Vector3 n in new[] {default, Vector3.down, Vector3.forward, new Vector3(.8f, .6f, 0f),
    new Vector3(float.NaN, 1f, 0f), new Vector3(0f, float.PositiveInfinity, 0f)})
    Exigir(!CostaContatoDoPe.PisoValido(n), "normal inválida aceita");

foreach (int hz in new[] {10, 15, 24, 30, 45, 60, 90, 120})
{
    float alpha = 1 - MathF.Exp(-24f / hz);
    foreach (float ny in new[] {.67f, .72f, .87f, .98f, 1f})
    for (int i = 0; i < 16; i++)
    {
        float a = MathF.PI * i / 8f;
        float r = MathF.Sqrt(1f - ny * ny);
        var n = new Vector3(r * MathF.Cos(a), ny, r * MathF.Sin(a));
        float gap = CostaContatoDoPe.Folga(.077f, ny);
        var pe = new CostaContatoDoPe();
        var offset = pe.Resolver(gap, n, 1f, false, true, false, alpha, false, default, out bool capturar);
        Exigir(capturar && pe.Ancorado && pe.Pressao == 1f, "não apoiou ao chegar");
        Exigir(Math.Abs((.077f + offset.y) * ny - .077f) < 1e-5f, "espessura perpendicular na rampa");
        // Diferença já no referencial atual da plataforma. O teste no
        // Editor verifica TransformPoint e o impacto físico do raio.
        for (int f = 0; f < hz; f++)
        {
            float t = f / (float)hz;
            float x = .061f * MathF.Sin(3f * t), z = .043f * MathF.Cos(t);
            var d = new Vector3(x, -(x*n.x + z*n.z) / ny, z);
            offset = pe.Resolver(gap, n, 1f, false, true, false, alpha, true, d, out capturar);
            Exigir(!capturar && pe.Ancorado && (offset - d + Vector3.up * gap).sqrMagnitude < 1e-9f,
                "a âncora derivou no plano");
        }
        offset = pe.Resolver(gap, n, 1f, false, true, false, alpha, true, new(.04f,.165f,0f), out capturar);
        Exigir(capturar && offset.x == 0f && offset.z == 0f, "atravessou a quina no mesmo collider");
        offset = pe.Resolver(gap, n, 1f, false, true, false, alpha, false, new(.05f,0f,0f), out capturar);
        Exigir(capturar && offset.x == 0f, "outro elevador herdou a base anterior");
        offset = pe.Resolver(gap, n, 1f, false, true, false, alpha, true, new(.29f,0f,0f), out capturar);
        Exigir(capturar && offset.x == 0f, "teleporte retém a sola");
        offset = pe.Resolver(.03f, n, 0f, false, false, false, alpha, true, new(.05f,0f,0f), out capturar);
        Exigir(!capturar && !pe.Ancorado && pe.Peso == 0f && offset.sqrMagnitude == 0f, "voo com pé preso");
        offset = pe.Resolver(-.019f, n, 0f, false, false, false, alpha, false, default, out _);
        Exigir(pe.Peso == 0f && offset.y == .019f, "penetração ao levantar o pé");
        offset = pe.Resolver(.12f, n, 1f, false, false, true, alpha, true, new(.04f,0f,0f), out _);
        Exigir(!pe.Ancorado && pe.Pressao == 1f && offset.y == -.12f && offset.x == 0f, "pouso atrasado");
        offset = pe.Resolver(.004f, n, 1f, false, false, false, alpha, true, new(.04f,0f,0f), out _);
        Exigir(!pe.Ancorado && offset.x == 0f, "agachado em repouso travou");
    }

    foreach (float janela in new[]{.133f,.158f,.25f,.32f,.365f,.49f})
    for (int lado=0;lado<2;lado++)
    {
        CostaContatoDoPe pe=default;
        for (int i=0; i<1000; i++)
        {
            float fase=CostaPassada.ApoioNaJanela(i/1000f,lado,janela);
            var ajuste=pe.Resolver(.024f, Vector3.up, fase, janela<.2f, true, false, alpha, true,
                new(.06f,0f,0f), out _);
            Exigir(pe.Peso <= fase && pe.Pressao <= fase && ajuste.y >= -.024f && ajuste.y <= 0f, "janela ultrapassada");
            if (fase == 0f) Exigir(!pe.Ancorado && ajuste.sqrMagnitude == 0f, "vestígio da passada anterior");
        }
    }
}

var peLimite = new CostaContatoDoPe();
for (int i = -500; i<=500; i++)
{
    float folga = i/1000f;
    var n = new Vector3(.6f,.8f,0f);
    var d = new Vector3(-.1f,.075f,0f);
    Vector3 ajuste = peLimite.Resolver(folga,n,1f,true,true,false,.4f,true,d,out _);
    Exigir(ajuste.y is >= -.18001f and <= .27001f && Math.Abs(ajuste.x) <= .1f, "alcance");
    if (i < 0) Exigir(ajuste.y >= Math.Min(.27f,-folga) - .00001f, "penetração");
}
foreach (float invalido in new[] {float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1000f})
{
    peLimite.Resolver(0f, Vector3.up, 1f, false, true, false, .5f, false, default, out _);
    var d = peLimite.Resolver(invalido, Vector3.up, 1f, false, true, false, .5f, true, default, out _);
    Exigir(d.sqrMagnitude == 0f && !peLimite.Ancorado && peLimite.Peso == 0f, "estado corrompido persistiu");
}
// Alternar altura no limite não pode gerar um vetor não finito ao
// reduzir a componente horizontal de uma rampa ou recalcular a âncora.
for (int i = 0; i < 2000; i++)
{
    Vector3 d = peLimite.Resolver(i % 2 == 0 ? -.33f : .129f, Vector3.up, 1f, true, true,
        false, 1f, true, new(.04f, 0f, 0f), out _);
    Exigir(float.IsFinite(d.sqrMagnitude) && d.y is >= -.18f and <= .27f, "limite com divisor nulo");
}
static float Costear(int n)
{
    CostaContatoDoPe pe = default;
    float r=0f;
    for (int i=0; i<n; i++)
    {
        float fase=CostaPassada.Apoio((i%64)/64f, false, 0);
        r+=pe.Resolver(.01f,Vector3.up,fase,false,true,false,.3f,true,new(.07f,0f,0f),out _).x;
    }
    return r;
}
Costear(10000);
long antes=GC.GetAllocatedBytesForCurrentThread();
float soma=Costear(100000);
long bytes=GC.GetAllocatedBytesForCurrentThread()-antes;
Exigir(soma > 0f && bytes == 0, "alocação recorrente");
Console.WriteLine($"{testes} verificações de IK, 10–120 Hz; {bytes} B gerenciados em 100 mil resoluções .NET (sem PhysX).");

if(args.Length==2)
{
    AssemblyLoadContext.Default.Resolving += (ctx, id) =>
    {
        string arquivo = Path.GetFullPath(Path.Combine(args[1], id.Name + ".dll"));
        return File.Exists(arquivo) ? ctx.LoadFromAssemblyPath(arquivo) : null;
    };
    var jogo = Assembly.LoadFrom(Path.GetFullPath(args[0]));
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    MethodInfo Metodo(string tipo,string nome) => jogo.GetType("CostaLivre."+tipo,true).GetMethod(nome,flags)
        ??throw new Exception(tipo+"."+nome);
    int Ligacoes(string de,string origem,string para,string destino)
    {
        byte[] codigo=Metodo(de,origem).GetMethodBody().GetILAsByteArray();
        int id=Metodo(para,destino).MetadataToken;
        int n=0;
        for(int i=0;i+4<codigo.Length;i++)
            if((codigo[i]==0x28||codigo[i]==0x6f)&&BitConverter.ToInt32(codigo,i+1)==id)n++;
        return n;
    }
    const string corpo="HarborCharacter";
    foreach(var (tipo,metodo) in new[]{("HarborRun","MovePlayer"),("HarborRun","UpdateSplitScreen"),("CostaRemoteView","Refresh")})
        Exigir(Ligacoes(tipo,metodo,corpo,"PlantFeet")==1,"apoio ausente ou duplicado em "+tipo+"."+metodo);
    Exigir(Ligacoes(corpo,"PlantFeet",corpo,"PlantFoot")==2, "não processou os dois pés");
    foreach(var (tipo,metodo) in new[]{(corpo,"PoloDoJoelho"),(corpo,"AlignLimb"),(corpo,"ApoioVisual"),
        ("CostaPassada","Apoio"),("CostaContatoDoPe","Resolver")})
        Exigir(Ligacoes(corpo,"PlantFoot",tipo,metodo)==1, "caminho do contato: "+metodo);
    Console.WriteLine("P1, P2 e réplicas ligados ao solver, dois pés, dois caminhos de passada e polo no assembly.");
}

// blender -b -t 1 --python-exit-code 1 -P Tools/CostaPersonagens/VerificarPassadaReborn.py -- amostras-ik juntas.txt
// dotnet ContatoPesSmokeTests.dll juntas.txt
// Em solo plano, mede o alvo no clipe serializado e calcula separadamente
// o que excede a extensão máxima usada pelo solver de duas juntas.
if (args.Length == 1)
{
    var clipes = new HashSet<string>();
    CostaContatoDoPe contato = default;
    Vector3 ancora = default;
    float excessoMax = 0, erroMax = 0;
    int poses = 0, apoios = 0, foraDoAlcance = 0, livres = 0;
    foreach (string linha in File.ReadLines(args[0]))
    {
        var partes = linha.Split(' ');
        float Valor(int i) => float.Parse(partes[i], System.Globalization.CultureInfo.InvariantCulture);
        Vector3 Junta(int i) => new(Valor(i), Valor(i+1), Valor(i+2));
        string nome = partes[0];
        int lado = int.Parse(partes[1]), n = int.Parse(partes[2]);
        if (n == 0)
        {
            clipes.Add(nome);
            contato = default;
        }
        float janela = Valor(3);
        float fase = nome == "Repouso" ? 1f : CostaPassada.ApoioNaJanela((n / 480f + lado * .5f) % 1f, lado, janela);
        Vector3 coxa = Junta(4), joelho = Junta(7), pe = Junta(10);
        Vector3 piso = new(pe.x, 0, pe.z);
        float gap = CostaContatoDoPe.Folga(pe.y, 1f);
        Vector3 ajuste = contato.Resolver(gap, Vector3.up, fase, janela < .2f, true, false, .35f,
            contato.Ancorado, ancora - piso, out bool gravar);
        if (gravar) ancora = piso;
        if (contato.Pressao == 1f)
        {
            apoios++;
            Vector3 alvo = pe + ajuste;
            erroMax = Math.Max(erroMax, (alvo - ancora - Vector3.up * .077f).magnitude);
            float alcance = (coxa - joelho).magnitude + (joelho - pe).magnitude - .005f;
            float excesso = (coxa - alvo).magnitude - alcance;
            if (excesso > 0f) foraDoAlcance++;
            excessoMax = Math.Max(excessoMax, excesso);
        }
        if (fase == 0f && gap >= 0f)
        {
            livres++;
            Exigir(ajuste.sqrMagnitude == 0f && !contato.Ancorado, "pé em voo alterado: " + nome);
        }
        poses++;
    }
    Console.WriteLine($"{clipes.Count} clipes, {poses} amostras; {livres} livres, {apoios} apoios plenos. " +
        $"Erro do alvo {erroMax * 1000:F4} mm, {foraDoAlcance} extensões limitadas, excesso máx. {excessoMax * 1000:F3} mm.");
    Exigir(poses == 7680 && clipes.Count == 8 && apoios > 1500 && livres > 3000, "amostras ausentes");
    Exigir(erroMax < .00001f && excessoMax < .008f, "deriva ou extensão excessiva");
}
