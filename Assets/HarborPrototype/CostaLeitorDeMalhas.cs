using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace CostaLivre
{
    // CLM2 e CLV1 são little endian. A vista pertence ao TextAsset: só vale
    // durante a decodificação, antes do UnloadAsset. Nunca a reter no catálogo.
    internal ref struct CostaLeitorDeMalhas
    {
        private readonly ReadOnlySpan<byte> dados;
        private int posicao;

        internal CostaLeitorDeMalhas(ReadOnlySpan<byte> bytes)
        {
            dados = bytes;
            posicao = 0;
        }

        internal static ReadOnlySpan<byte> Fonte(UnityEngine.TextAsset recurso)
        {
#if UNITY_6000_0_OR_NEWER
            try
            {
                var vista = recurso.GetData<byte>();
                if (vista.IsCreated) return vista.AsReadOnlySpan();
            }
            catch (Exception e) when (e is NotSupportedException or NotImplementedException)
            {
                // O backend não expõe a vista. Só neste caminho usar a cópia.
            }
#endif
            return recurso.bytes;
        }

        internal int Restantes => dados.Length - posicao;

        private ReadOnlySpan<byte> Tomar(int n)
        {
            if (n > Restantes) throw new EndOfStreamException();
            var trecho = dados.Slice(posicao, n);
            posicao += n;
            return trecho;
        }

        internal byte ReadByte() => Tomar(1)[0];
        internal short ReadInt16() => BinaryPrimitives.ReadInt16LittleEndian(Tomar(2));
        internal ushort ReadUInt16() => BinaryPrimitives.ReadUInt16LittleEndian(Tomar(2));
        internal int ReadInt32() => BinaryPrimitives.ReadInt32LittleEndian(Tomar(4));
        internal uint ReadUInt32() => BinaryPrimitives.ReadUInt32LittleEndian(Tomar(4));
        internal float ReadSingle() => BitConverter.Int32BitsToSingle(ReadInt32());

        // Seis Int16 contíguos (mais dois de UV no CLM2). Read<T> aceita
        // endereços não alinhados, inclusive depois de nomes UTF-8 de tamanho ímpar.
        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        internal struct Vertice
        {
            internal short x, y, z, nx, ny, nz;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Vertice ReadVertice()
        {
            if (BitConverter.IsLittleEndian) return MemoryMarshal.Read<Vertice>(Tomar(12));
            return new Vertice
            {
                x = ReadInt16(), y = ReadInt16(), z = ReadInt16(),
                nx = ReadInt16(), ny = ReadInt16(), nz = ReadInt16()
            };
        }

        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        internal struct VerticeClm
        {
            internal Vertice Base;
            internal short u, v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal VerticeClm ReadVerticeClm()
        {
            if (BitConverter.IsLittleEndian) return MemoryMarshal.Read<VerticeClm>(Tomar(16));
            return new VerticeClm { Base = ReadVertice(), u = ReadInt16(), v = ReadInt16() };
        }

        // O início do bloco pode ser ímpar depois de nomes UTF-8. Copiar como
        // bytes para o próprio vetor de destino, sem converter a vista de origem.
        internal void ReadIndices(ushort[] destino, int limite, string erro)
        {
            if (BitConverter.IsLittleEndian)
            {
                var bytes = MemoryMarshal.AsBytes(destino.AsSpan());
                Tomar(bytes.Length).CopyTo(bytes);
            }
            else
                for (int i = 0; i < destino.Length; i++) destino[i] = ReadUInt16();
            foreach (ushort indice in destino)
                if (indice >= limite) throw new InvalidDataException(erro);
        }

        internal string ReadString()
        {
            // O gerador do Ateliê usa nomes de até 127 bytes. Também aceitar o
            // prefixo de 7 bits do BinaryReader para nomes antigos com acentos.
            int n = ReadByte();
            if (n >= 128) n = (n & 127) | (ReadByte() << 7);
            // O limite de 127 caracteres UTF-16 permite até 381 bytes UTF-8.
            if (n > 381) throw new InvalidDataException("nome CLM2");
            return Encoding.UTF8.GetString(Tomar(n));
        }
    }
}
