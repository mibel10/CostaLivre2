using System;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;

namespace CostaLivre
{
    // Só o slot inativo é substituído. Uma falha entre a exclusão e o rename deixa o último slot válido intacto.
    internal sealed class CostaArquivoTransacional
    {
        private const int Limite = 64 * 1024 * 1024;
        private const int HashSize = 32;
        private const int Header = sizeof(long) + HashSize;
        private readonly string caminho;
        private readonly Action<string, string> moverSlot;
        private long revisao;
        private int ativo = -1;
        private readonly object gate = new();
        private readonly Selo[] observados = { Selo.Ausente, Selo.Ausente };

        private readonly struct Selo
        {
            internal static readonly Selo Ausente = new(-1, Array.Empty<byte>());
            internal readonly long Tamanho;
            internal readonly byte[] Cabecalho;
            internal Selo(long tamanho, byte[] cabecalho) { Tamanho = tamanho; Cabecalho = cabecalho; }
            internal long Numero => Tamanho > Header && Tamanho <= Limite + Header && Cabecalho?.Length == Header
                ? BinaryPrimitives.ReadInt64LittleEndian(Cabecalho) : 0;
            internal bool Igual(Selo outro) => Tamanho == outro.Tamanho && Cabecalho != null &&
                outro.Cabecalho != null && Cabecalho.AsSpan().SequenceEqual(outro.Cabecalho);
        }

        internal CostaArquivoTransacional(string caminho) : this(caminho, File.Move) { }

        // Permite simular uma falha de E/S entre Delete e Move nos testes.
        internal CostaArquivoTransacional(string caminho, Action<string, string> moverSlot)
        {
            this.caminho = caminho;
            this.moverSlot = moverSlot ?? throw new ArgumentNullException(nameof(moverSlot));
        }

        internal bool TemArquivos => File.Exists(caminho + ".0") || File.Exists(caminho + ".1");

        internal T Ler<T>(Func<byte[], T> validar) where T : class
        {
            lock (gate) return LerInterno(validar);
        }

        private T LerInterno<T>(Func<byte[], T> validar) where T : class
        {
            revisao = 0;
            ativo = -1;
            // Guarde os dois selos para detectar outro escritor, mas só leia e
            // desserialize a geração anterior se a preferida for inválida.
            // Em empate, .0 mantém a prioridade original.
            using var a = AbrirSlot(0);
            using var b = AbrirSlot(1);
            return observados[1].Numero > observados[0].Numero
                ? TentarLer(1, b, validar) ?? TentarLer(0, a, validar)
                : TentarLer(0, a, validar) ?? TentarLer(1, b, validar);
        }

        // O mesmo descritor liga o cabeçalho ao payload, mesmo se outro processo
        // substituir o slot. Não antecipe 4 KiB para uma consulta de só 40 bytes.
        private BinaryReader AbrirLeitor(int slot) => new(new FileStream(caminho + "." + slot, FileMode.Open,
            FileAccess.Read, FileShare.Read | FileShare.Delete, bufferSize: Header));

        private static Selo LerSelo(BinaryReader leitor) => new(leitor.BaseStream.Length, leitor.ReadBytes(Header));

        private BinaryReader AbrirSlot(int slot)
        {
            observados[slot] = default; // Falha de leitura não autoriza sobrescrever o arquivo.
            BinaryReader leitor = null;
            try
            {
                leitor = AbrirLeitor(slot);
                observados[slot] = LerSelo(leitor);
                return leitor;
            }
            catch (FileNotFoundException) { observados[slot] = Selo.Ausente; }
            catch (DirectoryNotFoundException) { observados[slot] = Selo.Ausente; }
            catch (Exception erro) when (ErroDeArquivo(erro)) { }
            leitor?.Dispose();
            return null;
        }

        private T TentarLer<T>(int slot, BinaryReader leitor, Func<byte[], T> validar) where T : class
        {
            Selo selo = observados[slot];
            long numero = selo.Numero;
            if (leitor == null || numero <= 0) return null;
            try
            {
                int tamanhoDados = (int)selo.Tamanho - Header;
                byte[] dados = leitor.ReadBytes(tamanhoDados);
                if (dados.Length != tamanhoDados ||
                    !selo.Cabecalho.AsSpan(sizeof(long)).SequenceEqual(Hash(selo.Cabecalho, dados)))
                    return null;
                T candidato = validar(dados);
                if (candidato == null) return null;
                ativo = slot;
                revisao = numero;
                return candidato;
            }
            catch (Exception erro) when (ErroDeArquivo(erro) || erro is CryptographicException)
            {
                // Preserve a proteção contra escrita se o arquivo sumiu na leitura.
                if (erro is FileNotFoundException or DirectoryNotFoundException)
                    observados[slot] = Selo.Ausente;
                return null;
            }
        }

        internal bool Gravar(byte[] dados)
        {
            lock (gate) return GravarInterno(dados);
        }

        private Selo LerSeloDoDisco(int slot)
        {
            try
            {
                using var leitor = AbrirLeitor(slot);
                return LerSelo(leitor);
            }
            catch (FileNotFoundException) { return Selo.Ausente; }
            catch (DirectoryNotFoundException) { return Selo.Ausente; }
        }

        private bool GravarInterno(byte[] dados)
        {
            if (dados == null || dados.Length == 0 || dados.Length > Limite || revisao == long.MaxValue)
                return false;
            int slot = ativo == 0 ? 1 : 0;
            long numero = revisao + 1;
            string destino = caminho + "." + slot;
            string temporario = destino + ".new";
            bool criouTemporario = false;
            FileStream exclusao = null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(caminho)));
                // Não apagar o arquivo de lock: o descritor mantém a posse entre processos.
                exclusao = new FileStream(caminho + ".writer-lock", FileMode.OpenOrCreate,
                    FileAccess.ReadWrite, FileShare.None);
                if (!observados[0].Igual(LerSeloDoDisco(0)) || !observados[1].Igual(LerSeloDoDisco(1)))
                    return false;
                File.Delete(temporario);
                byte[] cabecalho;
                using (var stream = new FileStream(temporario, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new BinaryWriter(stream))
                {
                    criouTemporario = true;
                    cabecalho = new byte[Header];
                    BinaryPrimitives.WriteInt64LittleEndian(cabecalho, numero);
                    byte[] hash = Hash(cabecalho, dados);
                    Buffer.BlockCopy(hash, 0, cabecalho, sizeof(long), HashSize);
                    writer.Write(cabecalho);
                    writer.Write(dados);
                    writer.Flush();
                    try { stream.Flush(flushToDisk: true); }
                    catch (PlatformNotSupportedException) { stream.Flush(); }
                }
                File.Delete(destino);
                // Nossa exclusão foi bem-sucedida sob o lock: se o rename falhar, o
                // estado esperado do slot inativo agora é ausente. O ativo não muda.
                observados[slot] = Selo.Ausente;
                moverSlot(temporario, destino);
                observados[slot] = new Selo(Header + (long)dados.Length, cabecalho);
                revisao = numero;
                ativo = slot;
                return true;
            }
            catch (Exception erro) when (ErroDeArquivo(erro) || erro is CryptographicException)
            {
                // O ativo nunca é tocado; só o temporário da tentativa que falhou é descartado.
                if (criouTemporario)
                    try { File.Delete(temporario); }
                    catch (Exception limpeza) when (ErroDeArquivo(limpeza)) { }
                return false;
            }
            finally { exclusao?.Dispose(); }
        }

        private static byte[] Hash(byte[] cabecalho, byte[] dados)
        {
            using var sha = SHA256.Create();
            sha.TransformBlock(cabecalho, 0, sizeof(long), null, 0);
            // TransformFinalBlock devolve uma cópia do bloco. Finalize vazio
            // para não duplicar todo o save na leitura e na gravação.
            sha.TransformBlock(dados, 0, dados.Length, null, 0);
            sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            return sha.Hash;
        }

        private static bool ErroDeArquivo(Exception erro) =>
            erro is IOException or UnauthorizedAccessException or NotSupportedException;
    }
}
