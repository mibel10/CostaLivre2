using CostaLivre;
using UnityEngine;

int campos = 0;
void Conferir(bool condicao)
{
    if (!condicao) throw new InvalidDataException($"Divergência no campo {campos}.");
    campos++;
}

// Percorrer exatamente os campos gravados por album.py e coach.py. O leitor
// antigo serve de oráculo, inclusive em nomes acentuados e floats sem arredondar.
void Comparar(byte[] bytes)
{
    using var antigo = new BinaryReader(new MemoryStream(bytes, false));
    var atual = new CostaLeitorDeMalhas(bytes);
    uint formato = antigo.ReadUInt32();
    bool album = formato == 0x324D4C43;
    Conferir((album || formato == 0x31564C43) && atual.ReadUInt32() == formato);
    int total = antigo.ReadUInt16();
    Conferir(atual.ReadUInt16() == total);
    for (int i = 0; i < total; i++)
    {
        int grupos = 1;
        if (album)
        {
            Conferir(antigo.ReadString() == atual.ReadString());
            grupos = antigo.ReadByte();
            Conferir(atual.ReadByte() == grupos);
        }
        for (int j = 0; j < grupos; j++)
        {
            if (album) Conferir(antigo.ReadString() == atual.ReadString());
            for (int c = 0; c < (album ? 6 : 2); c++) Conferir(antigo.ReadByte() == atual.ReadByte());
            for (int c = 0; c < 3; c++)
                Conferir(BitConverter.SingleToInt32Bits(antigo.ReadSingle()) ==
                         BitConverter.SingleToInt32Bits(atual.ReadSingle()));
            int n = antigo.ReadUInt16(), m = album ? antigo.ReadUInt16() : antigo.ReadInt32();
            Conferir(atual.ReadUInt16() == n && (album ? atual.ReadUInt16() : atual.ReadInt32()) == m);
            for (int c = 0; c < n; c++)
            {
                var completo = album ? atual.ReadVerticeClm() : default;
                var ponto = album ? completo.Base : atual.ReadVertice();
                Conferir(antigo.ReadInt16() == ponto.x);
                Conferir(antigo.ReadInt16() == ponto.y);
                Conferir(antigo.ReadInt16() == ponto.z);
                Conferir(antigo.ReadInt16() == ponto.nx);
                Conferir(antigo.ReadInt16() == ponto.ny);
                Conferir(antigo.ReadInt16() == ponto.nz);
                if (!album) continue;
                Conferir(antigo.ReadInt16() == completo.u);
                Conferir(antigo.ReadInt16() == completo.v);
            }
            var indices = new ushort[m];
            atual.ReadIndices(indices, n, "índice");
            foreach (ushort indice in indices) Conferir(antigo.ReadUInt16() == indice);
            Conferir(antigo.BaseStream.Length - antigo.BaseStream.Position == atual.Restantes);
        }
    }
    Conferir(atual.Restantes == 0);
}

string pasta = args.Length == 1 ? args[0] :
    Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/HarborPrototype/Resources/Harbor");
var arquivos = Directory.GetFiles(pasta, "Atelie*.bytes").Concat(Directory.GetFiles(pasta, "Orla*.bytes"))
    .Select(File.ReadAllBytes).ToArray();
Conferir(arquivos.Any(a => a[2] == 'M') && arquivos.Any(a => a[2] == 'V'));
foreach (var arquivo in arquivos) Comparar(arquivo);
using (var amostra = new MemoryStream())
{
    string nome = new string('茶', 127);
    using var escritor = new BinaryWriter(amostra);
    escritor.Write(nome);
    var bytes = amostra.ToArray();
    var leitor = new CostaLeitorDeMalhas(bytes);
    Conferir(leitor.ReadString() == nome && leitor.Restantes == 0);
    for (int fim = 0; fim < bytes.Length; fim++)
    {
        try { new CostaLeitorDeMalhas(bytes.AsSpan(0, fim)).ReadString(); Conferir(false); }
        catch (EndOfStreamException) { Conferir(true); }
    }
}

foreach (var bytes in new[] { new byte[] { 255, 255 }, new byte[] { 254, 2 } })
{
    bool rejeitado = false;
    try { new CostaLeitorDeMalhas(bytes).ReadString(); }
    catch (InvalidDataException) { rejeitado = true; }
    Conferir(rejeitado);
}
for (int n = 0; n < 4; n++)
{
    var leitor = new CostaLeitorDeMalhas(new byte[n]);
    try { leitor.ReadSingle(); Conferir(false); }
    catch (EndOfStreamException) { Conferir(leitor.Restantes == n); }
}

// Posições ímpares, UInt16 altos, leitura curta e primeiro índice inválido.
var sequencia = new byte[] { 0, 0, 0, 255, 127, 126, 187, 42 };
var altos = new ushort[3];
var parcial = new CostaLeitorDeMalhas(sequencia.AsSpan(1));
parcial.ReadIndices(altos, 47999, "índice");
Conferir(altos[0] == 0 && altos[1] == 32767 && altos[2] == 47998 && parcial.ReadByte() == 42);
try { new CostaLeitorDeMalhas(sequencia.AsSpan(1)).ReadIndices(altos, 47998, "limite"); Conferir(false); }
catch (InvalidDataException e) { Conferir(e.Message == "limite"); }
for (int n = 0; n < 16; n++)
{
    var dados = new byte[n];
    try { new CostaLeitorDeMalhas(dados).ReadVerticeClm(); Conferir(false); }
    catch (EndOfStreamException) { Conferir(true); }
    if (n >= 12) continue;
    try { new CostaLeitorDeMalhas(dados).ReadVertice(); Conferir(false); }
    catch (EndOfStreamException) { Conferir(true); }
    if (n >= 6) continue;
    try { new CostaLeitorDeMalhas(dados).ReadIndices(altos, 47999, "índice"); Conferir(false); }
    catch (EndOfStreamException) { Conferir(true); }
}

// O dublê simula uma cópia por leitura de bytes, não mede o alocador nativo da Unity.
long Medir(TextAsset.Modo modo)
{
    var fontes = arquivos.Select(bytes => new TextAsset(bytes, modo)).ToArray();
    long inicio = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < fontes.Length; i++)
    {
        var dados = CostaLeitorDeMalhas.Fonte(fontes[i]);
        Conferir(dados.SequenceEqual(arquivos[i]));
        Conferir(fontes[i].Copias == (modo == TextAsset.Modo.Vista ? 0 : 1));
    }
    return GC.GetAllocatedBytesForCurrentThread() - inicio;
}
foreach (var modo in Enum.GetValues<TextAsset.Modo>()) Medir(modo);
long vista = Medir(TextAsset.Modo.Vista), copia = Medir(TextAsset.Modo.SemVista);
Conferir(vista < copia && copia - vista >= arquivos.Sum(a => a.Length));
Console.WriteLine($"{arquivos.Length} catálogos; {campos} verificações. Fonte simulada: cópia {copia} B; vista {vista} B.");

namespace UnityEngine
{
    internal sealed class TextAsset(byte[] origem, TextAsset.Modo modo)
    {
        internal enum Modo { Vista, SemVista, NaoSuportado, NaoImplementado }
        internal int Copias { get; private set; }
        internal byte[] bytes { get { Copias++; return (byte[])origem.Clone(); } }
        internal Vista GetData<T>() => modo switch
        {
            Modo.NaoSuportado => throw new PlatformNotSupportedException(),
            Modo.NaoImplementado => throw new NotImplementedException(),
            Modo.SemVista => default,
            _ => new Vista(origem)
        };

        internal readonly struct Vista(byte[] dados)
        {
            internal bool IsCreated => dados != null;
            internal ReadOnlySpan<byte> AsReadOnlySpan() => dados;
        }
    }
}
