using System;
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
            T resultado = null;
            revisao = 0;
            ativo = -1;
            for (int slot = 0; slot < 2; slot++)
            {
                observados[slot] = default; // Se a leitura falhar, não é seguro escrever sobre este caminho.
                try
                {
                    // O leitor mantém o descritor da revisão que abriu. Em
                    // Windows, compartilhar exclusão deixa a próxima gravação
                    // trocar o slot inativo sem bloquear esta leitura.
                    using var arquivo = new FileStream(caminho + "." + slot, FileMode.Open,
                        FileAccess.Read, FileShare.Read | FileShare.Delete);
                    long tamanho = arquivo.Length;
                    using var reader = new BinaryReader(arquivo);
                    byte[] cabecalho = reader.ReadBytes(Header);
                    observados[slot] = new Selo(tamanho, cabecalho);
                    if (tamanho <= Header || tamanho > Limite + Header || cabecalho.Length != Header)
                        continue;
                    using var metadados = new BinaryReader(new MemoryStream(cabecalho, writable: false));
                    long numero = metadados.ReadInt64();
                    if (numero <= revisao)
                        continue;
                    byte[] hash = metadados.ReadBytes(HashSize);
                    int tamanhoDados = (int)tamanho - Header;
                    byte[] dados = reader.ReadBytes(tamanhoDados);
                    if (hash.Length != HashSize || dados.Length != tamanhoDados)
                        continue;
                    using var sha = SHA256.Create();
                    if (!hash.AsSpan().SequenceEqual(Hash(sha, numero, dados)))
                        continue;
                    T candidato = validar(dados);
                    if (candidato == null)
                        continue;
                    ativo = slot;
                    revisao = numero;
                    resultado = candidato;
                }
                catch (FileNotFoundException) { observados[slot] = Selo.Ausente; }
                catch (DirectoryNotFoundException) { observados[slot] = Selo.Ausente; }
                catch (Exception erro) when (ErroDeArquivo(erro) || erro is CryptographicException)
                {
                    // Um slot truncado ou inacessível não impede a leitura do outro.
                }
            }
            return resultado;
        }

        internal bool Gravar(byte[] dados)
        {
            lock (gate) return GravarInterno(dados);
        }

        private Selo LerSeloDoDisco(int slot)
        {
            try
            {
                using var stream = new FileStream(caminho + "." + slot, FileMode.Open,
                    FileAccess.Read, FileShare.Read | FileShare.Delete);
                using var reader = new BinaryReader(stream);
                long tamanho = stream.Length;
                return new Selo(tamanho, reader.ReadBytes(Header));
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
                using (var sha = SHA256.Create())
                {
                    criouTemporario = true;
                    byte[] hash = Hash(sha, numero, dados);
                    cabecalho = new byte[Header];
                    var id = BitConverter.GetBytes(numero);
                    if (!BitConverter.IsLittleEndian) Array.Reverse(id);
                    Buffer.BlockCopy(id, 0, cabecalho, 0, id.Length);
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

        private static byte[] Hash(HashAlgorithm sha, long numero, byte[] dados)
        {
            byte[] id = BitConverter.GetBytes(numero);
            if (!BitConverter.IsLittleEndian)
                Array.Reverse(id);
            sha.TransformBlock(id, 0, id.Length, null, 0);
            sha.TransformFinalBlock(dados, 0, dados.Length);
            return sha.Hash;
        }

        private static bool ErroDeArquivo(Exception erro) =>
            erro is IOException or UnauthorizedAccessException or NotSupportedException;
    }
}
