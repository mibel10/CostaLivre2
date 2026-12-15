using System;
using System.IO;
using System.Text;

namespace CostaLivre
{
    internal static class CostaExportacaoBenchmark
    {
        // O diagnóstico só ganha extensão JSON depois de completamente escrito.
        // Temporário e destino ficam na mesma pasta para que o rename não copie dados.
        internal static bool Publicar(string caminho, string json) => Publicar(caminho, json, File.Move);

        internal static bool Publicar(string caminho, string json, Action<string, string> concluir)
        {
            string temporario = caminho + "." + Guid.NewGuid().ToString("N") + ".partial";
            bool criou = false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(caminho)));
                using (var arquivo = new FileStream(temporario, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    criou = true;
                    using var texto = new StreamWriter(arquivo, new UTF8Encoding(false));
                    texto.Write(json);
                    texto.Flush();
                    arquivo.Flush();
                }
                concluir(temporario, caminho);
                return true;
            }
            catch (Exception erro) when (ErroDeArquivo(erro))
            {
                return false;
            }
            finally
            {
                if (criou)
                    try { File.Delete(temporario); }
                    catch (Exception erro) when (ErroDeArquivo(erro)) { }
            }
        }

        private static bool ErroDeArquivo(Exception erro) =>
            erro is IOException or UnauthorizedAccessException or NotSupportedException;
    }
}
