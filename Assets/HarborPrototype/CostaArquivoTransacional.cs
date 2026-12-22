using System;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;

namespace CostaLivre
{
    // Só o slot inativo é substituído. A reserva continua legível durante a troca,
    // inclusive se o último slot ativo se corrompeu depois da leitura.
    internal sealed class CostaArquivoTransacional
    {
        internal enum Gravacao
        {
            NaoTentada, Confirmada, DadosInvalidos, LimiteDeRevisao, LeituraAnteriorInsegura,
            // Houve divergência entre selos legíveis, sem identificar quem escreveu.
            ConflitoDeBase,
            // A exclusão ou a leitura dos selos falhou; pode ser trava, permissão ou E/S.
            BaseInacessivel,
            FalhaAntesDaPublicacao,
            // O ponto de publicação foi alcançado: não há prova de commit ou de ausência dele.
            PublicacaoIndeterminada
        }

        // Não repetir a mesma escrita quando a base ou a publicação ficaram
        // incertas. Só uma nova leitura (ou correção dos dados) pode decidir.
        internal static bool ExigeReleitura(Gravacao resultado) => resultado is
            Gravacao.ConflitoDeBase or Gravacao.LeituraAnteriorInsegura or
            Gravacao.PublicacaoIndeterminada or Gravacao.LimiteDeRevisao or Gravacao.DadosInvalidos;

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

        // Permite simular uma falha de E/S na publicação da nova geração.
        internal CostaArquivoTransacional(string caminho, Action<string, string> moverSlot)
        {
            this.caminho = caminho;
            this.moverSlot = moverSlot ?? throw new ArgumentNullException(nameof(moverSlot));
        }

        private const string Reserva = ".anterior";
        internal bool TemArquivos => File.Exists(caminho + ".0") || File.Exists(caminho + ".1") ||
            File.Exists(caminho + ".0" + Reserva) || File.Exists(caminho + ".1" + Reserva);

        // O fallback de leitura pode servir para exibição, mas não é uma base
        // segura para uma sessão que altere o arquivo se uma geração ficou incerta.
        internal bool LeituraInsegura { get; private set; }
        // Não usar File.Exists depois da leitura para decidir se o save era novo:
        // a geração pode ter mudado entre a leitura dos selos e a consulta.
        internal bool EncontrouGeracao => observados[0].Tamanho >= 0 || observados[1].Tamanho >= 0;

        internal T Ler<T>(Func<byte[], T> validar) where T : class
        {
            lock (gate)
            {
                T resultado = LerInterno(validar);
                LeituraInsegura = observados[0].Cabecalho == null || observados[1].Cabecalho == null;
                return resultado;
            }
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
        private static BinaryReader AbrirArquivo(string nome) => new(new FileStream(nome, FileMode.Open,
            FileAccess.Read, FileShare.Read | FileShare.Delete, bufferSize: Header));

        private BinaryReader AbrirLeitor(int slot)
        {
            string nome = caminho + "." + slot;
            // Interrupção entre os dois renames: o arquivo antigo ainda é a
            // geração publicada. Nunca promover um .new, que pode ser parcial.
            try { return AbrirArquivo(nome); }
            catch (FileNotFoundException) { return AbrirArquivo(nome + Reserva); }
        }

        private static Selo LerSelo(BinaryReader leitor)
        {
            long tamanho = leitor.BaseStream.Length;
            byte[] cabecalho = leitor.ReadBytes(Header);
            if (cabecalho.Length != Math.Min(tamanho, Header))
                throw new IOException("Geração alterada ou ilegível durante a leitura.");
            return new Selo(tamanho, cabecalho);
        }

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
                if (dados.Length != tamanhoDados)
                {
                    observados[slot] = default;
                    return null;
                }
                if (!selo.Cabecalho.AsSpan(sizeof(long)).SequenceEqual(Hash(selo.Cabecalho, dados)))
                    return null;
                T candidato = validar(dados);
                if (candidato == null) return null;
                ativo = slot;
                revisao = numero;
                return candidato;
            }
            catch (Exception erro) when (ErroDeArquivo(erro) || erro is CryptographicException)
            {
                // O fallback permite ler, não sobrescrever uma geração que pode
                // estar íntegra. Só uma nova leitura bem-sucedida libera a escrita.
                observados[slot] = default;
                return null;
            }
        }

        internal bool Gravar(byte[] dados) => GravarComDiagnostico(dados) == Gravacao.Confirmada;

        internal Gravacao GravarComDiagnostico(byte[] dados)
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

        private static void TentarExcluir(string nome)
        {
            try { File.Delete(nome); }
            catch (Exception erro) when (ErroDeArquivo(erro)) { }
        }

        private Gravacao GravarInterno(byte[] dados)
        {
            if (dados == null || dados.Length == 0 || dados.Length > Limite)
                return Gravacao.DadosInvalidos;
            if (revisao == long.MaxValue)
                return Gravacao.LimiteDeRevisao;
            int slot = ativo == 0 ? 1 : 0;
            long numero = revisao + 1;
            string destino = caminho + "." + slot;
            string temporario = destino + ".new";
            string reserva = destino + Reserva;
            bool criouTemporario = false, reservou = false;
            FileStream exclusao = null;
            Gravacao falha = Gravacao.BaseInacessivel;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(caminho)));
                // Não apagar o arquivo de lock: o descritor mantém a posse entre processos.
                exclusao = new FileStream(caminho + ".writer-lock", FileMode.OpenOrCreate,
                    FileAccess.ReadWrite, FileShare.None);
                if (!observados[0].Igual(LerSeloDoDisco(0)) || !observados[1].Igual(LerSeloDoDisco(1)))
                    return LeituraInsegura ? Gravacao.LeituraAnteriorInsegura : Gravacao.ConflitoDeBase;
                falha = Gravacao.FalhaAntesDaPublicacao;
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
                // File.Move no mesmo diretório, sem depender de File.Replace no
                // Player. Se só há reserva (queda anterior), não a descarte aqui.
                bool tinhaGeracao = observados[slot].Tamanho >= 0;
                if (tinhaGeracao && File.Exists(destino))
                {
                    File.Delete(reserva);
                    File.Move(destino, reserva);
                    reservou = true;
                }
                falha = Gravacao.PublicacaoIndeterminada;
                moverSlot(temporario, destino);
                if (tinhaGeracao) TentarExcluir(reserva);
                observados[slot] = new Selo(Header + (long)dados.Length, cabecalho);
                revisao = numero;
                ativo = slot;
                return Gravacao.Confirmada;
            }
            catch (Exception erro) when (ErroDeArquivo(erro) || erro is CryptographicException)
            {
                // Se até a restauração falhar, AbrirLeitor encontra a reserva
                // pelo mesmo selo. O próximo retry não requer perder o backup.
                if (reservou)
                    try { File.Move(reserva, destino); }
                    catch (Exception restauracao) when (ErroDeArquivo(restauracao)) { }
                if (criouTemporario) TentarExcluir(temporario);
                return falha;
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
