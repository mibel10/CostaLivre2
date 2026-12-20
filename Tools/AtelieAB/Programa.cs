using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Duble;
using UnityEngine;

static void Exigir(bool valor, string nome)
{
    if (!valor) throw new InvalidDataException(nome);
}
static bool Iguais<T>(T[] a, T[] b) where T : struct =>
    MemoryMarshal.AsBytes(a.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(b.AsSpan()));

int pecas = 0, malhas = 0, pneus = 0, figuras = 0, indices = 0, invalidos = 0;
var albuns = Directory.GetFiles(args[0], "Atelie*.bytes").Order().Select(caminho =>
{
    string album = Path.GetFileNameWithoutExtension(caminho)["Atelie".Length..];
    return (album, bytes: File.ReadAllBytes(caminho),
        figura: album is "Proa" or "ProaLeve" or "Estiva" or "EstivaLeve" or "Companhia" or "CompanhiaLeve");
}).ToArray();

void Comparar(string album, byte[] bytes, bool figura)
{
    var originais = Antes.LerAtelie(bytes);
    var novos = Depois.LerAtelie(bytes);
    Exigir(originais.Keys.SequenceEqual(novos.Keys), album);
    foreach (var (nome, grupo) in originais)
    {
        Exigir(grupo.Length == novos[nome].Length, nome);
        for (int i = 0; i < grupo.Length; i++)
        {
            var x = grupo[i];
            var y = novos[nome][i];
            Exigir(x.Nome == y.Nome && x.Eixo == y.Eixo && x.Pivo.Equals(y.Pivo) && x.Cor.Equals(y.Cor)
                && (int)x.Acabamento == (int)y.Acabamento, nome);
            pecas++;
        }
    }
    ConferirMalhas(album, bytes, figura);
}

void ConferirMalhas(string album, byte[] bytes, bool figura)
{
    var a = Antes.Preparar(album, bytes, figura);
    var b = Depois.Preparar(album, bytes, figura);
    Exigir(a.Count == b.Count && a.Count > 0, album);
    for (int i = 0; i < a.Count; i++)
    {
        var x = a[i];
        var y = b[i];
        Exigir(x.name == y.name && Iguais(x.vertices, y.vertices) && Iguais(x.normals, y.normals)
            && Iguais(x.uv, y.uv) && Iguais(x.colors32, y.colors32) && Iguais(x.bindposes, y.bindposes)
            && Iguais(x.boneWeights, y.boneWeights) && x.tangentes == y.tangentes && x.upload == y.upload
            && x.refezNormais == y.refezNormais && Iguais(x.borda, y.borda)
            && x.dados.Length == y.dados.Length && y.dados.Length % 3 == 0, album + "/" + i);
        for (int j = 0; j < x.dados.Length; j++)
            Exigir(x.Indice(j) == y.Indice(j) && (uint)y.Indice(j) < y.vertices.Length, album);
        malhas++;
        if (x.name == "Tire") pneus++;
        if (figura) figuras++;
        indices += x.dados.Length;
    }
}

void Rejeitar(string album, byte[] bytes, bool figura)
{
    static string Erro(Action acao)
    {
        try { acao(); }
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException)
        { return e.GetType().Name + ": " + e.Message; }
        return null;
    }
    Malha.Vivas = 0;
    string a = Erro(() => Antes.Preparar(album, bytes, figura));
    if (album.StartsWith("Orla")) Exigir(Malha.Vivas == 0, "Vazamento A: " + album);
    string b = Erro(() => Depois.Preparar(album, bytes, figura));
    if (album.StartsWith("Orla")) Exigir(Malha.Vivas == 0, "Vazamento B: " + album);
    Exigir(a != null && a == b, album + ": " + a + " / " + b);
    invalidos++;
}

foreach (var (album, bytes, figura) in albuns)
{
    Comparar(album, bytes, figura);
    Rejeitar(album, bytes[..^1], figura);
    Rejeitar(album, [..bytes, 0], figura);
    using var entrada = new BinaryReader(new MemoryStream(bytes));
    entrada.BaseStream.Position = 6;
    entrada.ReadString(); entrada.ReadByte(); entrada.ReadString();
    int eixo = (int)entrada.BaseStream.Position;
    int n = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(eixo + 18));
    foreach (var (pos, valor) in new[] { (0, 0), (4, 0), (eixo + 1, 255), (eixo + 20, 4),
                                        (eixo + 22 + n * 16, n), (eixo + 22 + n * 16, 65535) })
    {
        byte[] copia = (byte[])bytes.Clone();
        BinaryPrimitives.WriteUInt16LittleEndian(copia.AsSpan(pos), (ushort)valor);
        Rejeitar(album, copia, figura);
    }
}
Exigir(pneus > 0 && figuras > 0 && malhas > figuras, "Faltam pneus, figurinos ou cenário.");
Console.WriteLine($"{albuns.Length} álbuns: {pecas} peças, {malhas} malhas ({figuras} roupas, {pneus} pneus), {indices} índices iguais.");

// Testar o domínio sem sinal e o limite de 16.000 vértices da costura.
static byte[] Amostra(ushort n, byte eixo = 0)
{
    using var dados = new MemoryStream();
    using var w = new BinaryWriter(dados);
    w.Write(0x324D4C43); w.Write((ushort)1); w.Write("A"); w.Write((byte)1); w.Write("B");
    w.Write(eixo); w.Write(new byte[17]); w.Write(n); w.Write((ushort)3);
    for (int i = 0; i < n; i++) { w.Write(0L); w.Write((short)32767); w.Write(0); w.Write((short)0); }
    w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)(n - 1));
    return dados.ToArray();
}
Comparar("Limite", Amostra(47999), false);
Comparar("Limite", Amostra(16000), true);
var dupla = Amostra(8000);
dupla[8] = 2;
Comparar("Duas peças", [..dupla, ..Amostra(8000)[9..]], true);
Rejeitar("Duas peças", [..dupla, ..Amostra(8001)[9..]], true);
Rejeitar("Limite", Amostra(48000), false);
Rejeitar("Limite", Amostra(16001), true);
Rejeitar("Eixo", Amostra(3, 5), true);
Console.WriteLine($"Limites OK; {invalidos} entradas inválidas rejeitadas da mesma forma.");

void Medir((string album, byte[] bytes, bool figura)[] albuns)
{
    long Alocar(Func<string, byte[], bool, List<Malha>> rotina, long[] porAlbum, out double ms)
    {
        long tempo = Stopwatch.GetTimestamp();
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < albuns.Length; i++)
        {
            var (album, bytes, figura) = albuns[i];
            long parcial = GC.GetAllocatedBytesForCurrentThread();
            GC.KeepAlive(rotina(album, bytes, figura));
            porAlbum[i] = GC.GetAllocatedBytesForCurrentThread() - parcial;
        }
        ms = Stopwatch.GetElapsedTime(tempo).TotalMilliseconds;
        return GC.GetAllocatedBytesForCurrentThread() - inicio;
    }

    var porAlbumA = new long[albuns.Length];
    var porAlbumB = new long[albuns.Length];
    var antes = new long[15];
    var depois = new long[15];
    var msA = new double[antes.Length];
    var msB = new double[depois.Length];
    for (int i = -3; i < antes.Length; i++)
    {
        int j = Math.Max(0, i);
        if (i % 2 == 0) antes[j] = Alocar(Antes.Preparar, porAlbumA, out msA[j]);
        depois[j] = Alocar(Depois.Preparar, porAlbumB, out msB[j]);
        if (i % 2 != 0) antes[j] = Alocar(Antes.Preparar, porAlbumA, out msA[j]);
    }
    for (int i = 0; i < albuns.Length; i++)
        Exigir(porAlbumA[i] > porAlbumB[i], "Sem redução em " + albuns[i].album);
    Array.Sort(antes);
    Array.Sort(depois);
    Array.Sort(msA);
    Array.Sort(msB);
    Console.WriteLine($"Tempo decorrido .NET / varredura (mediana 15 pares): {msA[7]:F3} → {msB[7]:F3} ms.");
    Console.WriteLine($"Alocação .NET / varredura, sem GPU (mediana 15 pares): {antes[7]} → {depois[7]} B.");
    Exigir(depois[7] < antes[7], "Sem redução na alocação.");
}

bool medir = Environment.GetEnvironmentVariable("COSTA_ATELIE_CORRECAO") != "1";
if (medir) Medir(albuns);
malhas = indices = pneus = invalidos = 0;
var frota = Directory.GetFiles(args[0], "Orla*.bytes").Order().Select(caminho =>
    (album: Path.GetFileNameWithoutExtension(caminho), bytes: File.ReadAllBytes(caminho), figura: false)).ToArray();
foreach (var (album, bytes, _) in frota)
{
    Malha.Capturar = true; // registrar cada dobra antes de reutilizarem o vetor de avarias
    ConferirMalhas(album, bytes, false);
    Malha.Capturar = false;
    Rejeitar(album, bytes[..^1], false);
    Rejeitar(album, [..bytes, 0], false);
    int partes = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(4));
    for (int i = 0, p = 6; i < partes; i++)
    {
        int n = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(p + 14));
        int m = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(p + 16));
        p += 20 + 12 * n + 2 * m;
        var anterior = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(p - 2));
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(p - 2), (ushort)n);
        Rejeitar(album, bytes, false);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(p - 2), anterior);
    }
}
Exigir(pneus > 0 && malhas > pneus, "Frota sem rodas ou carrocerias.");
Console.WriteLine($"{frota.Length} CLV1: {malhas} malhas com avarias, rodas e LOD, {indices} índices iguais; {invalidos} rejeições sem malhas retidas.");
// Quantidade de índices pode superar 65.535, mesmo com cada valor em UInt16.
var carro = frota.First(a => a.bytes[6] == 0).bytes;
int vertices = BinaryPrimitives.ReadUInt16LittleEndian(carro.AsSpan(20));
int faces = BinaryPrimitives.ReadInt32LittleEndian(carro.AsSpan(22));
int fim = 26 + 12 * vertices + 2 * faces;
using (var extremo = new MemoryStream())
{
    using var w = new BinaryWriter(extremo);
    w.Write(carro, 0, 20); w.Write((ushort)18000); w.Write(90000);
    for (int i = 0; i < 18000; i++) w.Write(carro, 26 + 12 * (i % vertices), 12);
    for (int i = 0; i < 90000; i++) w.Write((ushort)(i % 18000));
    w.Write(carro, fim, carro.Length - fim);
    ConferirMalhas("OrlaLimite", extremo.ToArray(), false);
    BinaryPrimitives.WriteUInt16LittleEndian(extremo.GetBuffer().AsSpan(26 + 12 * 18000), ushort.MaxValue);
    Rejeitar("OrlaLimite", extremo.ToArray(), false);
    Console.WriteLine("Limite CLV1 de 18.000 vértices / 90.000 índices OK; valor 65.535 rejeitado.");
}
if (medir) Medir(frota);

namespace Duble
{
    // Capturar os argumentos sem converter índices nem contar cópias do renderizador.
    sealed class Malha
    {
        public string name;
        public static bool Capturar;
        public static int Vivas;
        public Malha() => Vivas++;
        public static void Destroy(Malha m)
        {
            if (m.destruida) throw new Exception("Descarte repetido.");
            m.destruida = true;
            Vivas--;
        }
        public Vector3[] pontos, normals;
        public Vector3[] vertices { get => pontos; set => pontos = Capturar ? (Vector3[])value.Clone() : value; }
        public Vector4[] borda;
        public void SetUVs(int canal, Vector4[] dados) => borda = canal == 1 ? dados : throw new ArgumentException();
        public bool refezNormais, destruida;
        public void RecalculateNormals() => refezNormais = true;
        public Vector2[] uv;
        public BoneWeight[] boneWeights;
        public Color32[] colors32;
        public Matrix4x4[] bindposes;
        public bool tangentes, upload;
        public Array dados;
        public int[] triangles { set => dados = value; }
        public void SetTriangles(ushort[] v, int sub) => dados = sub == 0 ? v : throw new ArgumentException();
        public int Indice(int i) => dados is int[] a ? a[i] : ((ushort[])dados)[i];
        public void RecalculateTangents() => tangentes = true;
        public void UploadMeshData(bool marcar) => upload = marcar;
    }

    sealed class Osso { }
    sealed class Rig { public Matrix4x4 Encaixe(Osso osso) => Matrix4x4.identity; }
    sealed record Arquivo(byte[] bytes);
    static class Dispositivo
    {
        public static ColorSpace activeColorSpace => ColorSpace.Gamma;
        public static bool isMobilePlatform => false;
    }
    static class Recursos
    {
        public static Arquivo Atual;
        public static bool Liberado => Atual == null;
        public static Arquivo Load<T>(string nome) => Atual ?? throw new Exception("Álbum carregado duas vezes.");
        public static void UnloadAsset(Arquivo arquivo) => Atual = null;
    }
    static class Aviso { public static void LogWarning(string texto) => throw new InvalidDataException(texto); }
}
