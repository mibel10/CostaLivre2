using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaPacoteUltra
    {
        internal const string Chave = "CostaPacoteUltraV1";
        internal const string Pasta = "CL2-ULTRA";
        internal enum Estado { Desligado, Carregando, Ligado, Incompleto, SemSuporte }
        internal enum Grupo { Asfalto, Azulejo, Couro, Placa }
        private const int Dimensao = 4096;
        private const int MaxPng = 68 * 1024 * 1024;
        private const string Manifesto = "cl2-ultra-v1\n";
        private const string ManifestoXbox = "cl2-ultra-xbox-bc3-v1\n";
        private const int BytesBc3Xbox = 22369648;
        private const int MipsBc3Xbox = 13;
        private static readonly ProfilerMarker PerfilEnvioBc3Xbox = new("CL2.UltraXbox.EnvioBc3");
        private static readonly ProfilerMarker PerfilVinculoUltraXbox = new("CL2.UltraXbox.VinculoMateriais");
        private static readonly string[] Nomes = { "ultra_asfalto", "ultra_azulejo", "ultra_couro", "ultra_placa" };
        private static readonly string[] Sufixos = { "_albedo.png", "_normal.png", "_mask.png" };
        private static readonly string[] Campos = { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" };
        private static readonly string[] Palavras = { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_DETAIL_SCALED" };
        internal static bool Xbox => CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
        internal static bool Plataforma => CostaPacoteHd.Plataforma || Xbox;
        // São 256 MiB para os 12 mapas BC3 com mipmaps. Xbox tem memória
        // compartilhada e não precisa do pico do decodificador PNG.
        internal static bool Suporte => Plataforma && !Application.isBatchMode &&
            SystemInfo.maxTextureSize >= Dimensao && SystemInfo.SupportsTextureFormat(TextureFormat.DXT5) &&
            SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null &&
            (Xbox ? SystemInfo.systemMemorySize >= 4096 :
                SystemInfo.systemMemorySize >= 8192 && SystemInfo.graphicsMemorySize >= 2048);

        internal Estado Status { get; private set; }
        internal int MapasProntos => etapa < 0 ? 0 : etapa;
        internal const int Quantidade = 12;
        private int etapa;
        private string raiz;
        private bool bc3Xbox;
        private Texture2D[] mapas;
        private CancellationTokenSource cancelamento;
        private Task<byte[]> leitura;
        private readonly Dictionary<Material, Grupo> alvos = new();
        private readonly Dictionary<Material, Original> originais = new();

        private sealed class Original
        {
            internal readonly Texture[] Mapas = new Texture[4];
            internal readonly bool[] PalavrasAtivas = new bool[4];
            internal readonly float Oclusao;

            internal Original(Material m)
            {
                for (int i = 0; i < Campos.Length; i++) Mapas[i] = m.GetTexture(Campos[i]);
                for (int i = 0; i < Palavras.Length; i++) PalavrasAtivas[i] = m.IsKeywordEnabled(Palavras[i]);
                Oclusao = m.GetFloat("_OcclusionStrength");
            }
        }

        internal bool MaterialEmUltra(Material m) => Status == Estado.Ligado && originais.ContainsKey(m);

        internal void Registrar(Material m, Grupo grupo)
        {
            if (!m || alvos.ContainsKey(m)) return;
            foreach (var campo in Campos)
                if (!m.HasProperty(campo)) return;
            alvos.Add(m, grupo);
            if (Status == Estado.Ligado) Aplicar(m, grupo);
        }

        internal void Atualizar(bool pedido, bool permitido, bool emMenu)
        {
            if (!pedido || !permitido)
            {
                if (Status != Estado.Desligado) Limpar(Estado.Desligado);
                return;
            }
            if (!Suporte)
            {
                if (Status != Estado.SemSuporte) Limpar(Estado.SemSuporte);
                return;
            }
            if (!emMenu) return;

            if (Status == Estado.Desligado)
            {
                bc3Xbox = Xbox;
                // No console só aceite arquivos pré-comprimidos incluídos no AppX.
                // Não considere um pacote desktop separado ao lado do executável.
                var streaming = bc3Xbox ? Application.streamingAssetsPath : null;
                if (bc3Xbox && string.IsNullOrWhiteSpace(streaming))
                {
                    Limpar(Estado.Incompleto);
                    return;
                }
                raiz = bc3Xbox ? Path.Combine(streaming, Pasta) : CostaPacoteHd.RaizDeInstalacao(Pasta);
                mapas = new Texture2D[Quantidade];
                cancelamento = new CancellationTokenSource();
                etapa = -1;
                Status = Estado.Carregando;
                Agendar();
                return;
            }

            if (Status != Estado.Carregando) return;
            if (bc3Xbox && etapa == Quantidade)
            {
                // Não acumule o último upload e a troca atômica de materiais
                // no mesmo quadro. O menu ainda pode cancelar o pacote antes do vínculo.
                using (PerfilVinculoUltraXbox.Auto()) Finalizar();
                return;
            }
            if (leitura == null || !leitura.IsCompleted) return;
            if (leitura.Status != TaskStatus.RanToCompletion || leitura.Result == null)
            {
                Limpar(Estado.Incompleto);
                return;
            }
            if (etapa >= 0)
            {
                int tipo = etapa % Sufixos.Length;
                Texture2D mapa;
                if (bc3Xbox)
                {
                    using (PerfilEnvioBc3Xbox.Auto()) mapa = EnviarBc3Xbox(leitura.Result, tipo);
                }
                else mapa = Decodificar(leitura.Result, tipo);
                if (!mapa)
                {
                    Limpar(Estado.Incompleto);
                    return;
                }
                mapa.name = "Costa Ultra · " + Nomes[etapa / Sufixos.Length] + Sufixos[tipo];
                mapa.wrapMode = TextureWrapMode.Repeat;
                mapa.filterMode = FilterMode.Trilinear;
                mapa.anisoLevel = 8;
                mapas[etapa] = mapa;
            }
            if (++etapa == Quantidade)
            {
                leitura = null;
                if (!bc3Xbox) Finalizar();
            }
            // O upload copia os blocos antes de retornar. Reuse o buffer do
            // mapa anterior no console, sem alocar 22 MiB a cada leitura.
            else Agendar(bc3Xbox && etapa > 0 ? leitura.Result : null);
        }

        private void Finalizar()
        {
            cancelamento.Dispose();
            cancelamento = null;
            Status = Estado.Ligado;
            foreach (var alvo in alvos)
                if (alvo.Key) Aplicar(alvo.Key, alvo.Value);
        }

        private static Texture2D EnviarBc3Xbox(byte[] arquivo, int tipo)
        {
            if (arquivo == null || arquivo.Length != BytesBc3Xbox) return null;
            Texture2D destino = null;
            try
            {
                destino = new Texture2D(Dimensao, Dimensao, TextureFormat.DXT5, MipsBc3Xbox,
                    tipo != 0, createUninitialized: true);
                if (destino.format == TextureFormat.DXT5 && destino.mipmapCount == MipsBc3Xbox)
                {
                    destino.LoadRawTextureData(arquivo);
                    destino.Apply(updateMipmaps: false, makeNoLongerReadable: true);
                    return destino;
                }
            }
            catch (Exception ex) when (ex is ArgumentException or UnityException) { }
            if (destino) UnityEngine.Object.Destroy(destino);
            return null;
        }

        private static Texture2D Decodificar(byte[] arquivo, int tipo)
        {
            // PNG em DXT5 é a rota de compressão nativa documentada do LoadImage.
            // Um backend sem encoder retorna false ou outra codificação: não
            // anuncie 4K se não foi possível manter as doze texturas em BC3.
            Texture2D destino = null;
            try
            {
                destino = new Texture2D(4, 4, TextureFormat.DXT5, true, tipo != 0);
                if (ImageConversion.LoadImage(destino, arquivo, true) &&
                    destino.width == Dimensao && destino.height == Dimensao &&
                    destino.format == TextureFormat.DXT5 && destino.mipmapCount > 1)
                    return destino;
            }
            catch (Exception ex) when (ex is ArgumentException or UnityException) { }
            if (destino) UnityEngine.Object.Destroy(destino);
            return null;
        }

        private void Agendar(byte[] buffer = null)
        {
            int tipo = etapa < 0 ? -1 : etapa % Sufixos.Length;
            bool precomprimido = bc3Xbox;
            string sufixo = tipo < 0 ? null : Sufixos[tipo];
            if (precomprimido && sufixo != null) sufixo = Path.ChangeExtension(sufixo, ".bc3");
            var caminho = tipo < 0 ? Path.Combine(raiz, "manifest.txt") :
                Path.Combine(raiz, "textures", Nomes[etapa / Sufixos.Length] + sufixo);
            var token = cancelamento.Token;
            leitura = Task.Run(() => Ler(caminho, tipo, precomprimido, buffer, token), token);
        }

        private static byte[] Ler(string caminho, int tipo, bool precomprimido, byte[] buffer, CancellationToken token)
        {
            try
            {
                using var arquivo = new FileStream(caminho, FileMode.Open, FileAccess.Read, FileShare.Read);
                long tamanho = arquivo.Length;
                string manifesto = precomprimido ? ManifestoXbox : Manifesto;
                if (tipo < 0 ? tamanho != manifesto.Length :
                    precomprimido ? tamanho != BytesBc3Xbox : tamanho < 57 || tamanho > MaxPng) return null;
                var dados = precomprimido && buffer?.Length == tamanho ? buffer : new byte[(int)tamanho];
                for (int lidos = 0; lidos < dados.Length;)
                {
                    if (token.IsCancellationRequested) return null;
                    int trecho = arquivo.Read(dados, lidos, Math.Min(131072, dados.Length - lidos));
                    if (trecho == 0) return null;
                    lidos += trecho;
                }
                if (token.IsCancellationRequested) return null;
                return (tipo < 0 ? System.Text.Encoding.ASCII.GetString(dados) == manifesto : precomprimido || PngValido(dados, tipo)) ?
                    dados : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            { return null; }
        }

        internal static bool PngValido(byte[] dados, int tipo)
        {
            if (tipo < 0 || tipo > 2 || dados == null || dados.Length < 57 || dados.Length > MaxPng ||
                BigEndian(dados, 0) != unchecked((int)0x89504E47) || BigEndian(dados, 4) != 0x0D0A1A0A ||
                BigEndian(dados, 8) != 13 || BigEndian(dados, 12) != 0x49484452 ||
                BigEndian(dados, 16) != Dimensao || BigEndian(dados, 20) != Dimensao ||
                dados[24] != 8 || dados[25] != (tipo == 2 ? 6 : 2) || dados[26] != 0 ||
                dados[27] != 0 || dados[28] != 0)
                return false;
            bool temImagem = false;
            // As imagens originais usam apenas IHDR, IDAT e IEND. Não aceite
            // chunks anexos comprimidos nem registros fora do arquivo.
            for (int i = 33; i <= dados.Length - 12;)
            {
                int len = BigEndian(dados, i);
                if (len < 0 || len > dados.Length - 12 - i) return false;
                int chunk = BigEndian(dados, i + 4);
                if (chunk == 0x49454E44) return temImagem && len == 0 && i == dados.Length - 12;
                if (chunk != 0x49444154) return false;
                temImagem |= len > 0;
                i += 12 + len;
            }
            return false;
        }

        private static int BigEndian(byte[] a, int i) =>
            a[i] << 24 | a[i + 1] << 16 | a[i + 2] << 8 | a[i + 3];

        private void Aplicar(Material m, Grupo grupo)
        {
            if (!originais.ContainsKey(m)) originais.Add(m, new Original(m));
            int i = (int)grupo * Sufixos.Length;
            m.SetTexture(Campos[0], mapas[i]);
            m.SetTexture(Campos[1], mapas[i + 1]);
            m.SetTexture(Campos[2], mapas[i + 2]);
            m.SetTexture(Campos[3], mapas[i + 2]);
            for (int j = 0; j < 3; j++) m.EnableKeyword(Palavras[j]);
            m.DisableKeyword(Palavras[3]);
            m.SetFloat("_OcclusionStrength", .78f);
        }

        private void Limpar(Estado estado)
        {
            foreach (var original in originais)
            {
                var m = original.Key;
                if (!m) continue;
                for (int i = 0; i < Campos.Length; i++) m.SetTexture(Campos[i], original.Value.Mapas[i]);
                for (int i = 0; i < Palavras.Length; i++)
                    if (original.Value.PalavrasAtivas[i]) m.EnableKeyword(Palavras[i]);
                    else m.DisableKeyword(Palavras[i]);
                m.SetFloat("_OcclusionStrength", original.Value.Oclusao);
            }
            originais.Clear();
            if (mapas != null)
                foreach (var mapa in mapas)
                    if (mapa) UnityEngine.Object.Destroy(mapa);
            mapas = null;
            cancelamento?.Cancel();
            cancelamento?.Dispose();
            cancelamento = null;
            leitura = null;
            etapa = 0;
            Status = estado;
        }

        internal void Encerrar() => Limpar(Estado.Desligado);
    }
}
