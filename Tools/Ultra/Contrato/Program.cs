using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using CostaLivre;
using UnityEngine;
using Estado = CostaLivre.CostaPacoteUltra.Estado;
using Grupo = CostaLivre.CostaPacoteUltra.Grupo;
using Objeto = UnityEngine.Object;

using var zip = ZipFile.OpenRead(args[0]);
int total = 0, rejeitados = 0;
foreach (var entrada in zip.Entries)
{
    if (!entrada.FullName.StartsWith("CL2-ULTRA/textures/") || !entrada.Name.EndsWith(".png")) continue;
    using var stream = entrada.Open();
    var bytes = new byte[entrada.Length];
    stream.ReadExactly(bytes);
    int canal = entrada.Name.EndsWith("_mask.png") ? 2 : entrada.Name.EndsWith("_normal.png") ? 1 : 0;
    Checar(CostaPacoteUltra.PngValido(bytes, canal), entrada.Name);
    total++;
    foreach (int i in new[] { 0, 8, 12, 18, 22, 24, 25, 26, 27, 28, 33, 37, bytes.Length - 9 })
    {
        byte antes = bytes[i];
        bytes[i] ^= 255;
        Checar(!CostaPacoteUltra.PngValido(bytes, canal), "Corrupção aceita na posição " + i);
        bytes[i] = antes;
        rejeitados++;
    }
    Checar(!CostaPacoteUltra.PngValido(bytes.AsSpan(0, 53).ToArray(), canal), "Truncamento aceito");
    rejeitados++;
}
Checar(total == CostaPacoteUltra.Quantidade, "Quantidade de mapas");
Console.WriteLine($"Leitor de produção: {total} PNG 4K da distribuição aceitos, {rejeitados} mutações rejeitadas.");

var raiz = Path.Combine(Path.GetTempPath(), "cl2-ultra-teste-" + Guid.NewGuid().ToString("N"));
try
{
    Directory.CreateDirectory(raiz);
    ZipFile.ExtractToDirectory(args[0], raiz);
    Application.dataPath = Path.Combine(raiz, "CL2_Data");
    Application.platform = RuntimePlatform.WindowsPlayer;
    Application.streamingAssetsPath = Path.Combine(Application.dataPath, "StreamingAssets");
    Directory.CreateDirectory(Application.streamingAssetsPath);
    string legada = Path.Combine(raiz, CostaPacoteUltra.Pasta);
    string embutida = Path.Combine(Application.streamingAssetsPath, CostaPacoteUltra.Pasta);
    // Move o pacote real para dentro da instalação, sem duplicar o ZIP.
    Directory.Move(legada, embutida);
    Directory.CreateDirectory(legada);
    File.WriteAllText(Path.Combine(legada, "manifest.txt"), "xxxxxxxxxxxx");
    var hdLegada = Path.Combine(raiz, CostaPacoteHd.Pasta);
    var hdEmbutida = Path.Combine(Application.streamingAssetsPath, CostaPacoteHd.Pasta);
    Directory.CreateDirectory(hdLegada);
    Checar(CostaPacoteHd.RaizDeInstalacao(CostaPacoteHd.Pasta) == hdLegada, "HD legado");
    Directory.CreateDirectory(hdEmbutida);
    Checar(CostaPacoteHd.RaizDeInstalacao(CostaPacoteHd.Pasta) == hdEmbutida, "HD integrado primeiro");
    var ultra = new CostaPacoteUltra();
    var placa = new Material();
    var original = new Texture();
    placa.SetTexture("_BaseMap", original);
    placa.EnableKeyword("_DETAIL_SCALED");
    placa.SetFloat("_OcclusionStrength", .32f);
    ultra.Registrar(placa, Grupo.Placa);
    ultra.Atualizar(false, true, true);
    ultra.Atualizar(true, false, true);
    ultra.Atualizar(true, true, false);
    Checar(ultra.Status == Estado.Desligado && ImageConversion.LoadCount == 0, "Ausente fora de menu ou Super Batata");
    SystemInfo.graphicsMemorySize = 1024;
    ultra.Atualizar(true, true, true);
    Checar(ultra.Status == Estado.SemSuporte && ImageConversion.LoadCount == 0, "Bloqueio sem VRAM");
    ultra.Atualizar(false, true, true);
    SystemInfo.graphicsMemorySize = 2048;
    ultra.Atualizar(true, true, true);
    Checar(ultra.Status == Estado.Carregando, "ABRIU manifesto");
    Thread.Sleep(35);
    ultra.Atualizar(true, true, false);
    Checar(ultra.Status == Estado.Carregando && ImageConversion.LoadCount == 0, "Decodificação não pausa");
    Carregar();
    Checar(ultra.Status == Estado.Ligado && ImageConversion.LoadCount == 12 && ultra.MapasProntos == 12, "Ativação 4K atômica");
    var carregada = (Texture2D)placa.GetTexture("_BaseMap");
    Checar(carregada != null && carregada.width == 4096 && carregada.format == TextureFormat.DXT5 &&
        placa.IsKeywordEnabled("_NORMALMAP") && !placa.IsKeywordEnabled("_DETAIL_SCALED"), "Material 4K BC3");
    var tardia = new Material();
    ultra.Registrar(tardia, Grupo.Placa);
    Checar(tardia.GetTexture("_BaseMap") == carregada, "Registro depois de ativo");
    ultra.Atualizar(true, false, true);
    Checar(ultra.Status == Estado.Desligado && placa.GetTexture("_BaseMap") == original &&
        tardia.GetTexture("_BaseMap") == null && (bool)original && !((Objeto)carregada) &&
        placa.GetFloat("_OcclusionStrength") == .32f && placa.IsKeywordEnabled("_DETAIL_SCALED") &&
        !placa.IsKeywordEnabled("_NORMALMAP"), "Restauração + memória liberada");
    ImageConversion.Falhar = true;
    Carregar();
    Checar(ultra.Status == Estado.Incompleto && placa.GetTexture("_BaseMap") == original, "Sem falso 4K");
    ultra.Encerrar();
    ImageConversion.Falhar = false;
    var pasta = Path.Combine(embutida, "textures");
    Directory.Delete(legada, recursive: true);
    Directory.Move(embutida, legada);
    Checar(CostaPacoteHd.RaizDeInstalacao(CostaPacoteUltra.Pasta) == legada, "Ultra legado sem pasta integrada");
    Directory.CreateDirectory(embutida);
    File.WriteAllText(Path.Combine(embutida, "manifest.txt"), "cl2-ultra-v1\n");
    Carregar();
    Checar(ultra.Status == Estado.Incompleto && placa.GetTexture("_BaseMap") == original,
        "Ultra embutido inválido não mistura mapas legados");
    ultra.Encerrar();
    Directory.Delete(embutida, recursive: true);
    Directory.Move(legada, embutida);
    File.Delete(Path.Combine(pasta, "ultra_asfalto_albedo.png"));
    Carregar();
    Checar(ultra.Status == Estado.Incompleto && placa.GetTexture("_BaseMap") == original, "Arquivo ausente");
    ultra.Encerrar();
    Console.WriteLine("Fluxo simulado: integrado antes do legado, menu, preset leve, VRAM baixa, 12 mapas, troca atômica, registro tardio, restauração, BC3 indisponível e arquivo ausente.");

    void Carregar()
    {
        for (int i = 0; i < 2000 && ultra.Status is Estado.Desligado or Estado.Carregando; i++)
        {
            ultra.Atualizar(true, true, true);
            if (ultra.Status == Estado.Carregando)
                Checar(placa.GetTexture("_BaseMap") == original, "Mapas visíveis antes da leitura completa");
            Thread.Sleep(2);
        }
    }
}
finally { Directory.Delete(raiz, recursive: true); }

static void Checar(bool ok, string caso)
{
    if (!ok) throw new Exception(caso);
}
