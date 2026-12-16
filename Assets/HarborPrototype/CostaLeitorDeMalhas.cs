using System;
using System.Buffers.Binary;
using System.IO;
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
