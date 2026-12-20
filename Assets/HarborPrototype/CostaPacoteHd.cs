using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace CostaLivre
{
    // Não entra em Resources, nem em StreamingAssets. Os arquivos e a preferência
    // são locais. O servidor, os saves e os presets não conhecem o pacote.
    internal sealed class CostaPacoteHd
    {
        internal const string Chave = "CostaPacoteHdV1";
        internal const string Pasta = "CL2-HD";
        private const int MaxPng = 24 * 1024 * 1024;
        internal enum Estado { Desligado, Carregando, Ligado, Incompleto, SemSuporte }
        internal enum Grupo { Nenhum, Asfalto, Calcada, Fachada, PisoGaragem, MetalGaragem, Pintura, Couro, Borracha }
        private static readonly string[] Nomes = {
            "", "orla_asfalto", "orla_calcada", "orla_fachada", "garagem_piso", "garagem_metal",
            "carro_pintura", "carro_couro", "carro_borracha"
        };
        private static readonly string[] Sufixos = { "_albedo.png", "_normal.png", "_mask.png" };
        private static readonly string[] Campos = { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" };
        private static readonly string[] Palavras = { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" };
        internal static bool Plataforma =>
            Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.LinuxPlayer or
                RuntimePlatform.WindowsEditor or RuntimePlatform.LinuxEditor;
        internal static bool Suporte => Plataforma && !Application.isBatchMode && SystemInfo.maxTextureSize >= 2048 &&
            SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
        private static bool Dxt => SystemInfo.SupportsTextureFormat(TextureFormat.DXT5);
        internal Estado Status { get; private set; }

        private readonly Dictionary<Material, Grupo> alvos = new();
        private readonly Dictionary<Material, Original> originais = new();
        private Texture2D[,] texturas;
        private CancellationTokenSource cancelamento;
        private Task<byte[]> leitura;
        private string raiz;
        private int etapa;

        private sealed class Original
        {
            internal readonly Texture[] Mapas = new Texture[4];
            internal readonly bool[] Ativas = new bool[3];
            internal readonly float Intensidade;
            internal readonly bool Detalhe;
            internal Original(Material material)
            {
                for (int i = 0; i < Campos.Length; i++) Mapas[i] = material.GetTexture(Campos[i]);
                for (int i = 0; i < Palavras.Length; i++) Ativas[i] = material.IsKeywordEnabled(Palavras[i]);
                Intensidade = material.GetFloat("_OcclusionStrength");
                Detalhe = material.IsKeywordEnabled("_DETAIL_SCALED");
            }
        }

        internal bool MaterialEmHd(Material material) => Status == Estado.Ligado && originais.ContainsKey(material);

        internal void Registrar(Material material, Grupo grupo)
        {
            if (grupo == Grupo.Nenhum || !material) return;
            foreach (string campo in Campos)
                if (!material.HasProperty(campo)) return;
            alvos[material] = grupo;
            if (Status == Estado.Ligado) Aplicar(material, grupo);
        }

        internal void Atualizar(bool pedido, bool permitido, bool decodificar)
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
            if (Status == Estado.Desligado)
            {
                raiz = RaizDeInstalacao(Pasta);
                cancelamento = new CancellationTokenSource();
                etapa = -1;
                texturas = new Texture2D[Nomes.Length, Sufixos.Length];
                Status = Estado.Carregando;
                Agendar();
                return;
            }
            // Decodificar um único mapa por quadro e só com jogo parado em menu.
            // A leitura em disco não ocupa a thread da Unity.
            if (Status != Estado.Carregando || !decodificar || !leitura.IsCompleted)
                return;
            if (leitura.Status != TaskStatus.RanToCompletion || leitura.Result == null)
            {
                Limpar(Estado.Incompleto);
                return;
            }
            if (etapa >= 0)
            {
                int grupo = etapa / Sufixos.Length + 1, mapa = etapa % Sufixos.Length;
                var textura = Decodificar(leitura.Result, mapa);
                if (!textura)
                {
                    Limpar(Estado.Incompleto);
                    return;
                }
                textura.name = "Costa HD · " + Nomes[grupo] + Sufixos[mapa];
                textura.wrapMode = TextureWrapMode.Repeat;
                textura.filterMode = FilterMode.Trilinear;
                textura.anisoLevel = 8;
                texturas[grupo, mapa] = textura;
            }
            if (++etapa == (Nomes.Length - 1) * Sufixos.Length)
            {
                leitura = null;
                Status = Estado.Ligado;
                foreach (var alvo in alvos)
                    if (alvo.Key) Aplicar(alvo.Key, alvo.Value);
            }
            else Agendar();
        }

        private static Texture2D Decodificar(byte[] bytes, int mapa)
        {
            var linear = mapa != 0;
            Texture2D destino = null, origem = null;
            RenderTexture alvo = null;
            var anterior = RenderTexture.active;
            try
            {
                // Unity escolhe DXT5 para PNG. Nem todo backend consegue
                // recomprimir em execução, mesmo podendo desenhar BC3.
                if (Dxt)
                {
                    destino = new Texture2D(4, 4, TextureFormat.DXT5, true, linear);
                    if (ImageConversion.LoadImage(destino, bytes, true) &&
                        destino.format is (TextureFormat.DXT1 or TextureFormat.DXT5))
                        return destino;
                    UnityEngine.Object.Destroy(destino);
                    destino = null;
                }
                origem = new Texture2D(4, 4, TextureFormat.RGBA32, false, linear);
                if (!ImageConversion.LoadImage(origem, bytes, true)) return null;
                const int limite = 1024;
                if (origem.width <= limite)
                {
                    // Gerar mipmaps mesmo quando o arquivo já é pequeno.
                    UnityEngine.Object.Destroy(origem);
                    origem = null;
                    destino = new Texture2D(4, 4, TextureFormat.RGBA32, true, linear);
                    if (ImageConversion.LoadImage(destino, bytes, true)) return destino;
                    UnityEngine.Object.Destroy(destino);
                    return null;
                }
                origem.filterMode = FilterMode.Bilinear;
                alvo = RenderTexture.GetTemporary(limite, limite, 0, RenderTextureFormat.ARGB32,
                    linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                bool srgb = GL.sRGBWrite;
                try
                {
                    GL.sRGBWrite = !linear && QualitySettings.activeColorSpace == ColorSpace.Linear;
                    Graphics.Blit(origem, alvo);
                }
                finally { GL.sRGBWrite = srgb; }
                RenderTexture.active = alvo;
                destino = new Texture2D(limite, limite, TextureFormat.RGBA32, true, linear);
                destino.ReadPixels(new Rect(0, 0, limite, limite), 0, 0, false);
                destino.Apply(true, true);
                return destino;
            }
            catch (Exception ex) when (ex is ArgumentException or UnityException)
            {
                if (destino) UnityEngine.Object.Destroy(destino);
                return null;
            }
            finally
            {
                RenderTexture.active = anterior;
                if (alvo) RenderTexture.ReleaseTemporary(alvo);
                if (origem) UnityEngine.Object.Destroy(origem);
            }
        }

        // Nos Players desktop, StreamingAssets é uma pasta de arquivos locais.
        // Não misture uma pasta que veio com o jogo a outra instalação: se
        // estiver incompleta, mostre erro em vez de mascarar com arquivos antigos.
        internal static string RaizDeInstalacao(string pasta)
        {
            var streaming = Application.streamingAssetsPath;
            if (!string.IsNullOrWhiteSpace(streaming))
            {
                var embutida = Path.Combine(streaming, pasta);
                if (Directory.Exists(embutida) || File.Exists(embutida)) return embutida;
            }
            return Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? Application.dataPath, pasta);
        }

        private void Agendar()
        {
            string caminho = etapa < 0 ? Path.Combine(raiz, "manifest.txt") :
                Path.Combine(raiz, "textures", Nomes[etapa / Sufixos.Length + 1] + Sufixos[etapa % Sufixos.Length]);
            int tipo = etapa < 0 ? -1 : etapa % Sufixos.Length;
            var token = cancelamento.Token;
            leitura = Task.Run(() => Ler(caminho, tipo, token), token);
        }

        private static byte[] Ler(string caminho, int tipo, CancellationToken token)
        {
            try
            {
                using var stream = new FileStream(caminho, FileMode.Open, FileAccess.Read, FileShare.Read);
                long tamanho = stream.Length;
                if (tipo < 0 ? tamanho != 9 && tamanho != 10 : tamanho < 33 || tamanho > MaxPng) return null;
                var bytes = new byte[(int)tamanho];
                int lidos = 0;
                while (lidos != bytes.Length && !token.IsCancellationRequested)
                {
                    int trecho = stream.Read(bytes, lidos, Math.Min(bytes.Length - lidos, 131072));
                    if (trecho == 0) return null;
                    lidos += trecho;
                }
                if (lidos != bytes.Length || token.IsCancellationRequested) return null;
                if (tipo < 0)
                    return System.Text.Encoding.ASCII.GetString(bytes) is "cl2-hd-v1" or "cl2-hd-v1\n" ? bytes : null;
                return PngValido(bytes, tipo) ? bytes : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            { return null; }
        }

        internal static bool PngValido(byte[] bytes, int tipo)
        {
            if (bytes == null || bytes.Length < 33 || bytes.Length > MaxPng ||
                bytes[0] != 137 || bytes[1] != 80 || bytes[2] != 78 || bytes[3] != 71 ||
                bytes[4] != 13 || bytes[5] != 10 || bytes[6] != 26 || bytes[7] != 10 ||
                BigEndian(bytes, 8) != 13 || BigEndian(bytes, 12) != 0x49484452)
                return false;
            int largura = BigEndian(bytes, 16), altura = BigEndian(bytes, 20);
            return largura == altura && (largura is 1024 or 2048) && bytes[24] == 8 &&
                bytes[25] == (tipo == 2 ? 6 : 2) && bytes[26] == 0 && bytes[27] == 0 && bytes[28] == 0;
        }

        private static int BigEndian(byte[] bytes, int i) =>
            (bytes[i] << 24) | (bytes[i + 1] << 16) | (bytes[i + 2] << 8) | bytes[i + 3];

        private void Aplicar(Material material, Grupo grupo)
        {
            if (!originais.ContainsKey(material)) originais.Add(material, new Original(material));
            int i = (int)grupo;
            material.SetTexture(Campos[0], texturas[i, 0]);
            material.SetTexture(Campos[1], texturas[i, 1]);
            material.SetTexture(Campos[2], texturas[i, 2]);
            material.SetTexture(Campos[3], texturas[i, 2]);
            // A combinação está serializada no HarborSurfaceResponse.mat.
            // Não empilhar o antigo microdetalhe de concreto sobre os mapas HD.
            material.DisableKeyword("_DETAIL_SCALED");
            foreach (string palavra in Palavras) material.EnableKeyword(palavra);
            material.SetFloat("_OcclusionStrength", .75f);
        }

        private void Limpar(Estado estado)
        {
            // Restaura só o que o pacote trocou: tintas, chuva, escala UV,
            // dano, livery e valores dos presets continuam sendo do jogo.
            foreach (var item in originais)
            {
                if (!item.Key) continue;
                for (int i = 0; i < Campos.Length; i++) item.Key.SetTexture(Campos[i], item.Value.Mapas[i]);
                for (int i = 0; i < Palavras.Length; i++)
                    if (item.Value.Ativas[i]) item.Key.EnableKeyword(Palavras[i]);
                    else item.Key.DisableKeyword(Palavras[i]);
                if (item.Value.Detalhe) item.Key.EnableKeyword("_DETAIL_SCALED");
                else item.Key.DisableKeyword("_DETAIL_SCALED");
                item.Key.SetFloat("_OcclusionStrength", item.Value.Intensidade);
            }
            originais.Clear();
            if (texturas != null)
                foreach (var textura in texturas)
                    if (textura) UnityEngine.Object.Destroy(textura);
            texturas = null;
            cancelamento?.Cancel();
            cancelamento?.Dispose();
            cancelamento = null;
            leitura = null;
            Status = estado;
        }

        internal void Encerrar() => Limpar(Estado.Desligado);
    }
}
