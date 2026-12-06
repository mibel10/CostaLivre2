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
        private long revisao;
        private int ativo = -1;

        internal CostaArquivoTransacional(string caminho) => this.caminho = caminho;

        internal bool TemArquivos => File.Exists(caminho + ".0") || File.Exists(caminho + ".1");

        internal T Ler<T>(Func<byte[], T> validar) where T : class
        {
            T resultado = null;
            revisao = 0;
            ativo = -1;
            for (int slot = 0; slot < 2; slot++)
            {
                try
                {
                    // O leitor mantém o descritor da revisão que abriu. Em
                    // Windows, compartilhar exclusão deixa a próxima gravação
                    // trocar o slot inativo sem bloquear esta leitura.
                    using var arquivo = new FileStream(caminho + "." + slot, FileMode.Open,
                        FileAccess.Read, FileShare.Read | FileShare.Delete);
                    long tamanho = arquivo.Length;
                    if (tamanho <= Header || tamanho > Limite + Header)
                        continue;
                    using var reader = new BinaryReader(arquivo);
                    long numero = reader.ReadInt64();
                    if (numero <= revisao)
                        continue;
                    byte[] hash = reader.ReadBytes(HashSize);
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
                catch (Exception erro) when (ErroDeArquivo(erro) || erro is CryptographicException)
                {
                    // Um slot truncado ou inacessível não impede a leitura do outro.
                }
            }
            return resultado;
        }

        internal bool Gravar(byte[] dados)
        {
            if (dados == null || dados.Length == 0 || dados.Length > Limite || revisao == long.MaxValue)
                return false;
            int slot = ativo == 0 ? 1 : 0;
            long numero = revisao + 1;
            string destino = caminho + "." + slot;
            string temporario = destino + ".new";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(caminho)));
                File.Delete(temporario);
                using (var stream = new FileStream(temporario, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new BinaryWriter(stream))
                using (var sha = SHA256.Create())
                {
                    writer.Write(numero);
                    writer.Write(Hash(sha, numero, dados));
                    writer.Write(dados);
                    writer.Flush();
                    try { stream.Flush(flushToDisk: true); }
                    catch (PlatformNotSupportedException) { stream.Flush(); }
                }
                File.Delete(destino);
                File.Move(temporario, destino);
                revisao = numero;
                ativo = slot;
                return true;
            }
            catch (Exception erro) when (ErroDeArquivo(erro) || erro is CryptographicException)
            {
                // O ativo nunca é tocado; só o temporário da tentativa que falhou é descartado.
                try { File.Delete(temporario); }
                catch (Exception limpeza) when (ErroDeArquivo(limpeza)) { }
                return false;
            }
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
