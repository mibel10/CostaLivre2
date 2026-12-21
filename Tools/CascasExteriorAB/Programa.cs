using System.Diagnostics;
using System.Runtime.CompilerServices;

// Subconjunto reconstruído de CostaCity.Build/BuildDistrict: blocos comerciais,
// terreno da cidade e dos distritos. Não é uma contagem da cena completa.
static List<Bounds> Amostra()
{
    List<Bounds> caixas = new();
    void Bloco(float x, float z, float largura, float fundo, float altura) =>
        caixas.Add(new(new(x, altura / 2, z), new(largura / 2, altura / 2, fundo / 2)));
    void Piso(float x, float z, float largura, float fundo) =>
        caixas.Add(new(new(x, -.25f, z), new(largura / 2, .25f, fundo / 2)));
    Piso(-88.5f, -25, 127, 94); Piso(0, -43, 50, 42); Piso(-37, 95, 230, 146);
    Bloco(32, 151, 21, 12, 24); Bloco(-137, 121, 13, 16, 13); Bloco(-55, 118, 17, 7, 10);
    Bloco(-140, 65, 14, 19, 12); Bloco(-12, 139, 18, 18, 17); Bloco(5, -43, 16, 14, 8);
    int i = 0;
    foreach (int z in new[] { 265, 495, 721 })
    {
        Piso(-27, z, 154, 130);
        for (int lado = -1; lado <= 1; lado += 2)
            for (int b = 0; b < 6; b++)
            {
                if (lado < 0 ? b == 0 || i == 2 && b == 4 || i == 0 && b == 5
                             : b < 2 || i == 0 && b == 3 || i == 2 && b == 4) continue;
                Bloco(b < 3 ? -91 + b * 16 : -4 + (b - 3) * 16, z + lado * 37,
                      11, 15 + b % 3 * 2, i == 1 ? 11 + (b % 4) * 6 : 6 + (b % 3) * 3 + i);
            }
        i++;
    }
    return caixas;
}

static (IRotina Rotina, GameObject[] Objetos) Montar(List<Bounds> caixas, bool leve, bool antes)
{
    IRotina r = antes ? new Antes(leve) : new Depois(leve);
    var objetos = new GameObject[caixas.Count];
    for (int i = 0; i < caixas.Count; i++)
    {
        var o = objetos[i] = new GameObject("Teste");
        o.Renderer.bounds = caixas[i];
        o.Renderer.Id = i;
        r.Adicionar(o, i % 4 == 0);
    }
    return (r, objetos);
}

static void Comparar(List<Bounds> caixas, bool leve, Cena[] cenas)
{
    var a = Montar(caixas, leve, true);
    var b = Montar(caixas, leve, false);
    List<int> escritasA = new(), escritasB = new();
    foreach (var cena in cenas)
    {
        escritasA.Clear(); escritasB.Clear();
        MeshRenderer.Escritas = escritasA; a.Rotina.Executar(cena);
        MeshRenderer.Escritas = escritasB; b.Rotina.Executar(cena);
        if (!escritasA.SequenceEqual(escritasB)) throw new Exception($"Ordem/quantidade de trocas: {cena}");
        for (int i = 0; i < caixas.Count; i++)
        {
            var p = a.Objetos[i]; var q = b.Objetos[i];
            if (a.Rotina.Distante(i) != b.Rotina.Distante(i) ||
                p.Renderer.sharedMaterial.Id != q.Renderer.sharedMaterial.Id ||
                p.Renderer.receiveShadows != q.Renderer.receiveShadows ||
                p.Renderer.shadowCastingMode != q.Renderer.shadowCastingMode ||
                p.Filtro.sharedMesh.Id != q.Filtro.sharedMesh.Id ||
                p.Lod?.Estado != q.Lod?.Estado) throw new Exception($"Diferença: {cena} / {i}");
        }
    }
    MeshRenderer.Escritas = null;
    Console.WriteLine($"{caixas.Count * cenas.Length:N0} estados iguais, perfil leve={leve}.");
}

static (double Tempo, long Bytes, int Consultas) Medir(IRotina rotina, Cena[] carga)
{
    Bounds.Consultas = 0;
    long gc = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp();
    float tempo = 0;
    for (int r = 0; r < 20; r++) foreach (var cena in carga)
        rotina.Executar(cena with { Tempo = tempo += .24f });
    return (Stopwatch.GetElapsedTime(t).TotalMilliseconds, GC.GetAllocatedBytesForCurrentThread() - gc, Bounds.Consultas);
}

static void Prova(string nome, List<Bounds> caixas, Cena[] carga)
{
    // Cada novo ciclo usa uma nova instância; não recue o relógio durante a medição.
    var a = Montar(caixas, true, true).Rotina; var b = Montar(caixas, true, false).Rotina;
    var ta = new double[17]; var tb = new double[17];
    int ca = 0, cb = 0;
    for (int i = -4; i < ta.Length; i++)
    {
        var ra = Medir(a, carga);
        var rb = Medir(b, carga);
        if (i >= 0)
        {
            if (ra.Bytes != 0 || rb.Bytes != 0) throw new Exception("Alocação em rota aquecida");
            if (i % 2 == 0) { ta[i] = ra.Tempo; tb[i] = rb.Tempo; ca = ra.Consultas; cb = rb.Consultas; }
            else { ta[i] = rb.Tempo; tb[i] = ra.Tempo; }
        }
        a = Montar(caixas, true, i % 2 != 0).Rotina;
        b = Montar(caixas, true, i % 2 == 0).Rotina;
    }
    Array.Sort(ta); Array.Sort(tb);
    Console.WriteLine($"{nome}: consultas {ca} → {cb}; mediana {ta[8]:F3} → {tb[8]:F3} ms; 0 B em ambos.");
    if (nome == "Vizinhança" ? cb != ca : cb > ca || nome == "Parada" && cb >= ca)
        throw new Exception("Número de chamadas inesperado em " + nome);
}

var caixas = Amostra();
Console.WriteLine($"{caixas.Count} volumes do recorte, dublês .NET, não Unity Player.");
foreach (bool dupla in new[] { false, true })
{
    var rota = Enumerable.Range(0, 1500).Select(i => new Cena(
        new(-30, 2, -20 + i % 750), new(0, 3, 740 - i % 750), dupla,
        i >= 750 ? 175 : 85, i * .24f)).ToArray();
    Comparar(caixas, true, rota);
    Comparar(caixas, false, rota);
    Prova(dupla ? "Dupla" : "Solo", caixas, rota);
}
// Contraexemplo: todas as caixas próximas no eixo Z. Não existe nada a podar.
var bairro = Enumerable.Range(0, 1500).Select(i => new Cena(
    new(-30, 2, 60 + i % 5), default, false, 175, i * .24f)).ToArray();
Prova("Vizinhança", caixas.GetRange(0,9), bairro);
// Câmera parada, primeira alteração mínima, troca de alcance e entrada de P2.
var parada = Enumerable.Range(0, 1500).Select(i => new Cena(
    new(-30, 2, i < 500 ? 68f : MathF.BitIncrement(68f)), new(0, 3, 700),
    i >= 1000, i < 750 ? 175f : 85f, i * .24f)).ToArray();
Comparar(caixas, true, parada);
Comparar(caixas, false, parada);
Prova("Parada", caixas, parada);
var tardia = new Cena(new(-30, 2, 68f), default, false, 175f, 0f);
var normal = Montar(caixas, true, false).Rotina;
normal.Executar(tardia);
normal.Adicionar(new GameObject("Lote carregado depois") {
    Renderer = { bounds = new Bounds(new(0, 2, 700), new(2, 2, 2)) }
}, false);
normal.Executar(tardia with { Tempo = .24f });
if (!normal.Distante(caixas.Count)) throw new Exception("A inclusão tardia precisa revisar o lote.");
var casos = new List<Cena>();
foreach (float r in new[] { 0f, 55f, 85f, 175f, 201f, float.PositiveInfinity, float.NaN })
foreach (float z in new[] { -8193, -400, 0, 350, 8192, float.NaN, float.PositiveInfinity })
foreach (float delta in new[] { -8f, 8f, 9f, 10f, 12f, 20f })
{
    float d = r + delta;
    foreach (float n in new[] { d, MathF.BitIncrement(d), MathF.BitDecrement(d) })
        casos.Add(new(new(0,0,z), new(0,0,n), true, r, casos.Count * .24f));
}
caixas.Add(new(new(0,0,0), new(2,2,1)));
caixas.Add(new(new(0,0,9000), new(2,2,1)));
caixas.Add(new(new(0,0,float.NaN), new(2,2,1)));
caixas.Add(new(new(0,0,0), new(-1,2,1)));
Comparar(caixas, true, casos.ToArray());

interface IRotina
{
    void Executar(Cena cena);
    void Adicionar(GameObject o, bool fachada);
    bool Distante(int id);
}
readonly record struct Cena(Vector3 P1, Vector3 P2, bool Dupla, float Alcance, float Tempo);
readonly record struct Vector3(float x, float y, float z);
readonly record struct Bounds(Vector3 center, Vector3 extents)
{
    public Vector3 size => new(extents.x * 2, extents.y * 2, extents.z * 2);
    public static int Consultas;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public float SqrDistance(Vector3 p)
    {
        Consultas++;
        float x = Math.Max(0f, Math.Abs(center.x - p.x) - extents.x);
        float y = Math.Max(0f, Math.Abs(center.y - p.y) - extents.y);
        float z = Math.Max(0f, Math.Abs(center.z - p.z) - extents.z);
        return x * x + y * y + z * z;
    }
}
static class Mathf
{
    public static float Min(float a, float b) => a < b ? a : b;
    public static float Max(float a, float b) => a > b ? a : b;
    public static float Clamp(float v, float min, float max) => Math.Clamp(v, min, max);
    public static int RoundToInt(float f) => (int)MathF.Round(f, MidpointRounding.ToEven);
    public static int FloorToInt(float f) => (int)MathF.Floor(f);
}
static class HarborGraphics { public static bool PerfilLeveDoLauncher => false; }
static class SystemInfo { public static int systemMemorySize => 8192; }
enum ShadowCastingMode { Off, On }
enum LODFadeMode { CrossFade }
class Mesh(int id) { public readonly int Id = id; }
class Material(int id)
{
    public readonly int Id = id;
    public Shader shader { get; } = new();
}
class Shader { public string name => "Universal Render Pipeline/Lit"; }
class Renderer { }
class MeshRenderer : Renderer
{
    public static List<int> Escritas;
    public int Id, lightProbeUsage, reflectionProbeUsage;
    public Bounds bounds;
    public bool receiveShadows = true;
    public ShadowCastingMode shadowCastingMode = ShadowCastingMode.On;
    private Material cor = new(1);
    public Material sharedMaterial { get => cor; set { cor = value; Escritas?.Add(Id); } }
}
class MeshFilter { public Mesh sharedMesh = new(1); }
struct LOD(float h, Renderer[] dados)
{
    public float screenRelativeTransitionHeight = h, fadeTransitionWidth;
    public Renderer[] renderers = dados;
}
class LODGroup
{
    public LODFadeMode fadeMode;
    public bool animateCrossFading;
    public (float, float, int) Estado;
    public void SetLODs(LOD[] n) => Estado = (n[0].screenRelativeTransitionHeight, n[0].fadeTransitionWidth, Estado.Item3 + 1);
    public void RecalculateBounds() { }
}
class GameObject
{
    public int layer;
    public GameObject transform => this;
    public MeshRenderer Renderer = new();
    public MeshFilter Filtro = new();
    public LODGroup Lod;
    public GameObject(string nome) { }
    public void SetParent(GameObject pai, bool mundo) { }
    public T GetComponent<T>() where T : class => Renderer as T ?? Filtro as T ?? Lod as T;
    public T AddComponent<T>() where T : class
    {
        if (typeof(T) == typeof(LODGroup)) Lod = new();
        return GetComponent<T>();
    }
}
