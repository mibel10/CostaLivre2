using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using CostaLivre;
using UnityEngine;
using Estado = CostaLivre.CostaPacoteUltra.Estado;
using Grupo = CostaLivre.CostaPacoteUltra.Grupo;
using Objeto = UnityEngine.Object;

if (args.Length == 1 && args[0] == "--xbox")
{
    TestarXbox();
    return;
}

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

static void TestarXbox()
{
    const int tamanho = 22369648;
    int mipBytes = 0;
    for (int dim = 4096; dim > 0; dim /= 2)
    {
        int blocos = Math.Max(1, (dim + 3) / 4);
        mipBytes += blocos * blocos * 16;
    }
    Checar(mipBytes == tamanho, "Tamanho da cadeia BC3");
    var raiz = Path.Combine(Path.GetTempPath(), "cl2-ultra-xbox-" + Guid.NewGuid().ToString("N"));
    try
    {
        Application.platform = RuntimePlatform.WSAPlayerX64;
        Application.dataPath = Path.Combine(raiz, "Data");
        Application.streamingAssetsPath = Path.Combine(Application.dataPath, "StreamingAssets");
        SystemInfo.systemMemorySize = 4096;
        SystemInfo.graphicsMemorySize = 0;
        Checar(!CostaPacoteUltra.Suporte, "Não habilita UWP desktop por engano");
        CostaHudLayout.Atual = CostaHudLayout.Plataforma.Xbox;
        Checar(CostaPacoteUltra.Suporte, "Xbox suporta memória compartilhada em vez de VRAM declarada");
        SystemInfo.systemMemorySize = 4095;
        Checar(!CostaPacoteUltra.Suporte, "Orçamento mínimo de memória");
        SystemInfo.systemMemorySize = 4096;
        var caminho = Path.Combine(Application.streamingAssetsPath, CostaPacoteUltra.Pasta);
        string pasta = Path.Combine(caminho, "textures");
        Directory.CreateDirectory(pasta);
        string manifesto = Path.Combine(caminho, "manifest.txt");
        string ultimo = Path.Combine(pasta, "ultra_placa_mask.bc3");
        const string marca = "cl2-ultra-xbox-bc3-v1\n";

        var ultra = new CostaPacoteUltra();
        var material = new Material();
        var original = new Texture();
        material.SetTexture("_BaseMap", original);
        ultra.Registrar(material, Grupo.Asfalto);
        foreach (string grupo in new[] { "asfalto", "azulejo", "couro", "placa" })
        foreach (string mapa in new[] { "albedo", "normal", "mask" })
            Gravar(Path.Combine(pasta, $"ultra_{grupo}_{mapa}.bc3"), tamanho);
        File.WriteAllText(manifesto, marca);

        ultra.Atualizar(false, true, true);
        ultra.Atualizar(true, false, true);
        ultra.Atualizar(true, true, false);
        Checar(ultra.Status == Estado.Desligado && Texture2D.RawCount == 0, "Não lê com opt-out, preset baixo ou em jogo");
        Checar(Carregar() == Estado.Ligado && Texture2D.RawCount == 12 && Texture2D.BuffersDistintos == 1 && ImageConversion.LoadCount == 0,
            "Usa 12 texturas BC3 com um só buffer, sem decodificador PNG");
        var albedo = (Texture2D)material.GetTexture("_BaseMap");
        var normal = (Texture2D)material.GetTexture("_BumpMap");
        Checar(albedo.width == 4096 && albedo.mipmapCount == 13 && albedo.format == TextureFormat.DXT5 &&
            !albedo.Linear && normal.Linear && normal.Uninitialized && normal.NoLongerReadable, "Mipmaps, cor e cópias CPU");
        ultra.Atualizar(true, false, false);
        Checar(ultra.Status == Estado.Desligado && !albedo && !normal && material.GetTexture("_BaseMap") == original,
            "Desempenho restaura original e descarta texturas mesmo fora do menu");
        File.WriteAllText(manifesto, "cl2-ultra-v1\n");
        Checar(Carregar() == Estado.Incompleto && Texture2D.RawCount == 12, "Não aceita manifesto PNG no Xbox");
        ultra.Encerrar();
        File.WriteAllText(manifesto, marca);
        Gravar(ultimo, tamanho - 1);
        Checar(Carregar() == Estado.Incompleto && material.GetTexture("_BaseMap") == original,
            "Último mapa truncado não aplica nenhum mapa");
        ultra.Encerrar();
        Gravar(ultimo, tamanho + 1);
        Checar(Carregar() == Estado.Incompleto && !ultra.MaterialEmUltra(material), "Rejeita bytes adicionais");
        ultra.Encerrar();
        Gravar(ultimo, tamanho);
        Texture2D.FalharRaw = true;
        Checar(Carregar() == Estado.Incompleto && material.GetTexture("_BaseMap") == original,
            "Falha de upload não deixa material quebrado");
        ultra.Encerrar();
        Texture2D.FalharRaw = false;
        Directory.Move(caminho, Path.Combine(raiz, CostaPacoteUltra.Pasta));
        Checar(Carregar() == Estado.Incompleto, "Ignora pacote ao lado da instalação do Xbox");
        ultra.Encerrar();

        Estado Carregar()
        {
            for (int i = 0; i < 2500 && ultra.Status is Estado.Desligado or Estado.Carregando; i++)
            {
                ultra.Atualizar(true, true, true);
                if (ultra.Status == Estado.Carregando)
                    Checar(material.GetTexture("_BaseMap") == original, "Sem trocar antes de validar todos os mapas");
                Thread.Sleep(2);
            }
            return ultra.Status;
        }
    }
    finally { Directory.Delete(raiz, recursive: true); }
    Console.WriteLine("Xbox simulado: mipmaps BC3, memória compartilhada, menu, opt-in, preset, 12 uploads, cancelamento, manifesto, truncamento, bytes a mais e upload inválido.");

    static void Gravar(string caminho, long tamanho)
    {
        using var arquivo = File.Create(caminho);
        arquivo.SetLength(tamanho); // Arquivo esparso, sem duplicar o pacote de distribuição.
    }
}

static void Checar(bool ok, string caso)
{
    if (!ok) throw new Exception(caso);
}
