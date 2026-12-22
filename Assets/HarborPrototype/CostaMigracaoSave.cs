using System;
using System.IO;

namespace CostaLivre
{
    // Copia saves locais antigos de DefaultCompany para Costa Livre na primeira
    // abertura após a troca de companyName, sem sobrescrever nem apagar nada.
    internal static class CostaMigracaoSave
    {
        internal const string Marcador = ".migracao-defaultcompany-v1";
        private const string EmpresaAtual = "Costa Livre";
        private const string EmpresaLegada = "DefaultCompany";

        private static readonly string[] PrefixosElegiveis =
        {
            "CostaBank-",
            "CostaLanBank-",
            "CostaSlotSelecionado",
            "CostaPreferencias-v1",
            "CostaCorridasCriadas23-v1",
            "CostaPrevia-v2-"
        };

        internal readonly struct Resultado
        {
            internal readonly bool Executada;
            internal readonly int Copiados;
            internal readonly int Ignorados;
            internal readonly int Falhas;

            internal Resultado(bool executada, int copiados, int ignorados, int falhas)
            {
                Executada = executada;
                Copiados = copiados;
                Ignorados = ignorados;
                Falhas = falhas;
            }
        }

        internal static string PastaLegadaPadrao(string pastaDestino)
        {
            if (string.IsNullOrWhiteSpace(pastaDestino))
                return null;

            string normalizado = Path.GetFullPath(pastaDestino).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string nomeProduto = Path.GetFileName(normalizado);
            string pastaEmpresa = Path.GetDirectoryName(normalizado);
            if (string.IsNullOrEmpty(nomeProduto) || string.IsNullOrEmpty(pastaEmpresa))
                return null;

            string nomeEmpresa = Path.GetFileName(pastaEmpresa);
            if (!string.Equals(nomeEmpresa, EmpresaAtual, StringComparison.OrdinalIgnoreCase))
                return null;

            string pastaAvo = Path.GetDirectoryName(pastaEmpresa);
            if (string.IsNullOrEmpty(pastaAvo))
                return null;

            return Path.Combine(pastaAvo, EmpresaLegada, nomeProduto);
        }

        internal static bool ArquivoElegivel(string nomeArquivo)
        {
            if (string.IsNullOrEmpty(nomeArquivo))
                return false;

            if (nomeArquivo.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
                nomeArquivo.EndsWith(".new", StringComparison.OrdinalIgnoreCase) ||
                nomeArquivo.EndsWith(".writer-lock", StringComparison.OrdinalIgnoreCase))
                return false;

            for (int i = 0; i < PrefixosElegiveis.Length; i++)
            {
                if (nomeArquivo.StartsWith(PrefixosElegiveis[i], StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        internal static Resultado MigrarPasta(string pastaDestino, string pastaLegada)
        {
            if (string.IsNullOrWhiteSpace(pastaDestino) || string.IsNullOrWhiteSpace(pastaLegada))
                return default;

            string destinoAbs = Path.GetFullPath(pastaDestino).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string legadoAbs = Path.GetFullPath(pastaLegada).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            if (string.Equals(destinoAbs, legadoAbs, StringComparison.OrdinalIgnoreCase))
                return default;

            if (!Directory.Exists(legadoAbs))
                return default;

            string caminhoMarcador = Path.Combine(destinoAbs, Marcador);
            if (File.Exists(caminhoMarcador))
                return default;

            Directory.CreateDirectory(destinoAbs);

            int copiados = 0;
            int ignorados = 0;
            int falhas = 0;

            foreach (string origem in Directory.EnumerateFiles(legadoAbs))
            {
                string nome = Path.GetFileName(origem);
                if (!ArquivoElegivel(nome))
                    continue;

                string destino = Path.Combine(destinoAbs, nome);
                if (File.Exists(destino))
                {
                    ignorados++;
                    continue;
                }

                try
                {
                    File.Copy(origem, destino, overwrite: false);
                    copiados++;
                }
                catch (IOException)
                {
                    if (File.Exists(destino))
                        ignorados++;
                    else
                        falhas++;
                }
                catch (UnauthorizedAccessException)
                {
                    falhas++;
                }
            }

            if (falhas == 0)
            {
                try
                {
                    File.WriteAllText(caminhoMarcador, "v1\n");
                }
                catch (IOException)
                {
                    falhas++;
                }
                catch (UnauthorizedAccessException)
                {
                    falhas++;
                }
            }

            return new Resultado(true, copiados, ignorados, falhas);
        }

#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_EDITOR_WIN || UNITY_EDITOR_LINUX
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void MigrarAoIniciar()
        {
            try
            {
                string destino = UnityEngine.Application.persistentDataPath;
                string legado = PastaLegadaPadrao(destino);
                Resultado resultado = MigrarPasta(destino, legado);
                if (resultado.Executada && (resultado.Copiados > 0 || resultado.Falhas > 0))
                {
                    UnityEngine.Debug.Log(
                        $"Migração de save DefaultCompany -> Costa Livre: {resultado.Copiados} copiado(s), " +
                        $"{resultado.Ignorados} mantido(s), {resultado.Falhas} falha(s).");
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"Falha ao migrar saves antigos: {ex.Message}");
            }
        }
#endif
    }
}
