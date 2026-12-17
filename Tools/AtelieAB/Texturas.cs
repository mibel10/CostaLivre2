using System.Runtime.InteropServices;
using UnityEngine;
using Duble;

// Dublê do armazenamento RGBA32. Comparar somente os bytes que chegam ao
// Apply e a configuração de cada textura, não inferir mipmaps ou cor na GPU.
static long Conferir(Func<Textura> original, Func<Textura> nova)
{
    var a = original();
    var b = nova();
    if (!a.Enviada || !b.Enviada || a.name != b.name || a.Tamanho != b.Tamanho ||
        a.filterMode != b.filterMode || a.wrapMode != b.wrapMode ||
        !MemoryMarshal.AsBytes(a.Mip.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(b.Mip.AsSpan())))
        throw new Exception("Divergência em " + a.name);
    static long Medir(Func<Textura> gerar)
    {
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 20; i++) GC.KeepAlive(gerar());
        return (GC.GetAllocatedBytesForCurrentThread() - inicio) / 20;
    }
    long antes = Medir(original), depois = Medir(nova);
    if (antes - depois < 4 * a.Mip.Length) throw new Exception("Cópia não eliminada: " + a.name);
    Console.WriteLine($"{a.name}: {a.Mip.Length} pixels iguais, {antes} → {depois} B com dublê.");
    return antes - depois;
}

long reducao = Conferir(Antes.Mural, Depois.Mural)
             + Conferir(Antes.Placa.Grafismo, Depois.Placa.Grafismo)
             + Conferir(Antes.Painel.Grafismo, Depois.Painel.Grafismo);
Console.WriteLine($"Alocação temporária evitada no ensaio .NET: {reducao} B / conjunto.");

namespace Duble
{
    sealed class Textura
    {
        public string name;
        public FilterMode filterMode;
        public TextureWrapMode wrapMode;
        public readonly (int, int) Tamanho;
        public readonly Color32[] Mip;
        public bool Enviada;
        private bool atribuido;

        public Textura(int w, int h, TextureFormat formato, bool mips, bool linear = false)
        {
            if (formato != TextureFormat.RGBA32 || !mips || linear) throw new Exception("Formato alterado.");
            Tamanho = (w, h);
            Mip = new Color32[w * h];
            Array.Fill(Mip, new Color32(55, 201, 27, 103));
        }
        public void SetPixels32(Color32[] cores)
        {
            if (atribuido || cores.Length != Mip.Length) throw new Exception("Cópia inválida.");
            cores.CopyTo(Mip, 0);
            atribuido = true;
        }
        public T[] GetPixelData<T>(int mip)
        {
            if (mip != 0 || atribuido || typeof(T) != typeof(Color32)) throw new Exception("Vista inválida.");
            atribuido = true;
            return (T[])(object)Mip;
        }
        public void Apply(bool mips, bool descartar)
        {
            if (!atribuido || !mips || !descartar || Enviada) throw new Exception("Upload alterado.");
            Enviada = true;
        }
    }
}
