using System;
using System.IO;
using System.Security.Cryptography;
using CostaLivre;
using Gravacao = CostaLivre.CostaArquivoTransacional.Gravacao;
static void Check(bool actual, string why) { if (!actual) throw new InvalidOperationException(why); }
for (int angulo = -180; angulo <= 180; angulo += 5)
{
    float a = angulo * (MathF.PI / 180f);
    var carro = new CostaVagaDeRetomada(0f, 0f, 0f, 2f, 1.6f, 4f, angulo);
    var outroAndar = new CostaVagaDeRetomada(0f, 3f, 0f, 2f, 1.6f, 4f, angulo);
    Check(!carro.OcupadaPor(outroAndar), "garagem sobreposta em outro andar");
    for (int i = 0; i <= 60; ++i)
    {
        float d = i * .1f;
        var paralelo = new CostaVagaDeRetomada(MathF.Cos(a)*d, 0, -MathF.Sin(a)*d, 2, 1.6f, 4, angulo);
        var cruzado = new CostaVagaDeRetomada(MathF.Cos(a)*d, 0, -MathF.Sin(a)*d, 2, 1.6f, 4, angulo+90);
        var pe = new CostaVagaDeRetomada(MathF.Sin(a)*d, 0, MathF.Cos(a)*d, .8f, 1.8f, .8f, angulo);
        Check(carro.OcupadaPor(paralelo) == (d <= 2.05f), "duas vagas paralelas");
        Check(carro.OcupadaPor(cruzado) == (d <= 3.05f), "veículo atravessado");
        Check(carro.OcupadaPor(pe) == (d <= 2.45f) && carro.OcupadaPor(pe) == pe.OcupadaPor(carro),
            "pé na vaga após ResetRun");
    }
}
var root = Directory.CreateTempSubdirectory("costa-save-test-");
try {
    string path = Path.Combine(root.FullName, "save");
    var save = new CostaArquivoTransacional(path);
    byte[] Latest() => new CostaArquivoTransacional(path).Ler(x => x);
    Check(Latest() == null, "missing file");
    Check(!save.Gravar(null) && save.GravarComDiagnostico(Array.Empty<byte>()) == Gravacao.DadosInvalidos, "empty out");
    Check(save.Gravar(new byte[] { 1 }), "first revision");
    Check(save.Gravar(new byte[] { 2 }), "second revision");
    Check(Latest()[0] == 2, "prefers latest");
    var latest = File.ReadAllBytes(path + ".1");
    File.WriteAllBytes(path + ".1", latest[..^1]);
    Check(Latest()[0] == 1, "falls back after truncation");
    latest[^1] ^= 1;
    File.WriteAllBytes(path + ".1", latest);
    Check(Latest()[0] == 1, "falls back after checksum failure");
    File.WriteAllBytes(path + ".0.new", new byte[] { 99 });
    Check(Latest()[0] == 1, "ignores incomplete temp");
    var repaired = new CostaArquivoTransacional(path);
    Check(repaired.Ler(x => x)[0] == 1, "load for resave");
    Check(repaired.Gravar(new byte[] { 7 }) && Latest()[0] == 7, "next save repairs inactive slot");
    var current = new CostaArquivoTransacional(path);
    Check(current.Ler(x => x[0] == 7 ? null : x)[0] == 1, "serializer may reject higher revision");
    var writerA = new CostaArquivoTransacional(path);
    var writerB = new CostaArquivoTransacional(path);
    Check(writerA.Ler(x => x)[0] == 7 && writerB.Ler(x => x)[0] == 7, "writers open together");
    Check(writerA.Gravar(new byte[] { 8 }) && writerA.Gravar(new byte[] { 9 }), "fresh writer saves");
    Check(!writerB.Gravar(new byte[] { 10 }) &&
        writerB.GravarComDiagnostico(new byte[] { 10 }) == Gravacao.ConflitoDeBase &&
        Latest()[0] == 9, "stale writer reports conflict without overwriting");
    Check(writerB.Ler(x => x)[0] == 9 && writerB.Gravar(new byte[] { 10 }) && Latest()[0] == 10, "reloaded writer succeeds");
    Check(!new CostaArquivoTransacional(path).Gravar(new byte[] { 11 }), "reject blind replacement of an existing save");
    using (var busy = new FileStream(path + ".writer-lock", FileMode.OpenOrCreate,
        FileAccess.ReadWrite, FileShare.None))
    {
        Check(writerB.GravarComDiagnostico(new byte[] { 12 }) == Gravacao.BaseInacessivel,
            "writer lock should not look like a conflict with readable seals");
        Check(Latest()[0] == 10, "busy write leaves the current data intact");
    }
    Check(writerB.Gravar(new byte[] { 12 }) && Latest()[0] == 12, "writer can retry after unlock");
    bool falharMovimento = true;
    var falhaDePublicacao = new CostaArquivoTransacional(path, (origem, destino) =>
    {
        Check(!File.Exists(destino), "inactive slot was reserved before publication");
        if (falharMovimento) throw new IOException("rename interrompido no teste");
        File.Move(origem, destino);
    });
    Check(falhaDePublicacao.Ler(x => x)[0] == 12, "read before transient rename failure");
    Check(falhaDePublicacao.GravarComDiagnostico(new byte[] { 13 }) == Gravacao.PublicacaoIndeterminada,
        "rename failure does not promise that publication was absent");
    Check(Latest()[0] == 12, "rename failure leaves active slot intact");
    falharMovimento = false;
    Check(falhaDePublicacao.Gravar(new byte[] { 14 }) && Latest()[0] == 14,
        "same writer retries successfully without reload after failed rename");
    // Formato legado independente: Int64 little-endian, SHA-256(revisão || dados), dados.
    static byte[] Geracao(long numero, byte[] dados)
    {
        using var fluxo = new MemoryStream();
        using var writer = new BinaryWriter(fluxo);
        writer.Write(numero);
        writer.Write(dados);
        var hash = SHA256.HashData(fluxo.ToArray());
        fluxo.Position = sizeof(long);
        writer.Write(hash);
        writer.Write(dados);
        return fluxo.ToArray();
    }

    var antigo = Geracao(256, new byte[] { 21 });
    var recente = Geracao(257, new byte[] { 22 });
    File.WriteAllBytes(path + ".0", antigo);
    File.WriteAllBytes(path + ".1", recente);
    int validacoes = 0;
    byte[] Validar(byte[] dados) { validacoes++; return dados; }
    Check(save.Ler(Validar)[0] == 22 && validacoes == 1, "não desserializa o slot antigo quando o novo é válido");
    Check(save.Ler(x => x[0] == 22 ? null : x)[0] == 21, "fallback após rejeição lógica do slot novo");
    foreach (Exception falha in new Exception[] { new IOException(), new FileNotFoundException(),
        new DirectoryNotFoundException(), new UnauthorizedAccessException(), new NotSupportedException(),
        new CryptographicException() })
    {
        Check(save.Ler(x => x[0] == 22 ? throw falha : x)[0] == 21 && save.LeituraInsegura,
            "o fallback após falha de leitura é só para leitura");
        Check(save.GravarComDiagnostico(new byte[] { 25 }) == Gravacao.LeituraAnteriorInsegura && Latest()[0] == 22,
            $"erro transitório não permite sobrescrever a geração mais nova: {falha.GetType().Name}");
    }
    Check(save.Ler(x => x)[0] == 22 && !save.LeituraInsegura && save.Gravar(new byte[] { 25 }) && Latest()[0] == 25,
        "releitura íntegra libera a escrita");
    File.WriteAllBytes(path + ".0", antigo);
    File.WriteAllBytes(path + ".1", Geracao(256, new byte[] { 23 }));
    Check(Latest()[0] == 21 && save.Ler(x => x[0] == 21 ? null : x)[0] == 23, "empate prioriza .0 somente se válido");
    File.WriteAllBytes(path + ".0", Geracao(258, new byte[] { 24 }));
    Check(save.Ler(Validar)[0] == 24 && validacoes == 2, "ordem inversa aceita o primeiro sem duplicar trabalho");
    File.WriteAllBytes(path + ".1", recente);
    Check(!save.Gravar(new byte[] { 25 }) && Latest()[0] == 24, "mudança só no selo inativo também bloqueia escrita");
    File.WriteAllBytes(path + ".0", antigo);
    recente[^1] ^= 1;
    File.WriteAllBytes(path + ".1", recente);
    Check(save.Ler(Validar)[0] == 21 && validacoes == 3, "não passa dados corrompidos ao desserializador");
    recente[^1] ^= 1;
    File.WriteAllBytes(path + ".1.new", recente[..17]);
    for (int i = 0; i <= 40; ++i)
    {
        File.WriteAllBytes(path + ".1", recente[..i]);
        Check(save.Ler(Validar)[0] == 21, "cabeçalho parcial ou sem dados não oculta a revisão anterior");
    }
    Check(save.Gravar(new byte[] { 22 }) && File.ReadAllBytes(path + ".1").AsSpan().SequenceEqual(recente)
        && !File.Exists(path + ".1.new"), "repara após escrita parcial e mantém bytes legados");
    File.WriteAllBytes(path + ".0", Geracao(long.MinValue, new byte[] { 24 }));
    Check(Latest()[0] == 22, "rejeita número de revisão não positivo");
    File.WriteAllBytes(path + ".0", Geracao(long.MaxValue, new byte[] { 25 }));
    Check(save.Ler(Validar)[0] == 25 &&
        save.GravarComDiagnostico(new byte[] { 26 }) == Gravacao.LimiteDeRevisao, "sem overflow de revisão");

    string diagnostico = path + "-diagnostico";
    var preparo = new CostaArquivoTransacional(diagnostico);
    Check(preparo.GravarComDiagnostico(new byte[] { 1 }) == Gravacao.Confirmada, "gravação tipada confirmada");
    using (File.Open(diagnostico + ".0", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        Check(preparo.GravarComDiagnostico(new byte[] { 2 }) == Gravacao.BaseInacessivel,
            "base momentaneamente ilegível não é conflito legível");
    Directory.CreateDirectory(diagnostico + ".1.new");
    Check(preparo.GravarComDiagnostico(new byte[] { 2 }) == Gravacao.FalhaAntesDaPublicacao,
        "falhou ao preparar o temporário, sem tentar publicar");
    Directory.Delete(diagnostico + ".1.new");
    var incerto = new CostaArquivoTransacional(diagnostico, (origem, destino) =>
    {
        File.Move(origem, destino);
        throw new IOException("falha injetada após publicar");
    });
    Check(incerto.Ler(x => x)[0] == 1 &&
        incerto.GravarComDiagnostico(new byte[] { 2 }) == Gravacao.PublicacaoIndeterminada &&
        new CostaArquivoTransacional(diagnostico).Ler(x => x)[0] == 2 &&
        incerto.GravarComDiagnostico(new byte[] { 3 }) == Gravacao.ConflitoDeBase &&
        new CostaArquivoTransacional(diagnostico).Ler(x => x)[0] == 2,
        "resultado incerto pode conter a nova geração; sem retry sobre a nova base");
    Console.WriteLine("Gravação: acesso bloqueado, conflito de selos, preparação, publicação incerta e confirmação distintos.");

    foreach (int alvo in new[] { 0, 1 })
    {
        string baseDupla = path + "-dupla-" + alvo;
        string inativo = baseDupla + "." + alvo, ativo = baseDupla + "." + (1 - alvo);
        File.WriteAllBytes(inativo, antigo);
        File.WriteAllBytes(ativo, recente);
        var gravador = new CostaArquivoTransacional(baseDupla, (origem, destino) =>
        {
            Check(destino == inativo && !File.Exists(inativo), "reserva precede a publicação");
            Check(new CostaArquivoTransacional(baseDupla).Ler(x => x)?[0] == 21,
                "backup legível no meio da troca mesmo com o slot ativo corrompido");
            throw new IOException("interromper publicação");
        });
        Check(gravador.Ler(x => x)[0] == 22, "geração atual antes da falha dupla");
        var corrompido = (byte[])recente.Clone();
        corrompido[^1] ^= 1;
        File.WriteAllBytes(ativo, corrompido); // mesmo tamanho e cabeçalho; selo não mudou
        Check(!gravador.Gravar(new byte[] { 33 }) && File.ReadAllBytes(inativo).AsSpan().SequenceEqual(antigo) &&
            !File.Exists(inativo + ".new"), "preserva o único backup íntegro quando o rename falha");

        // Simula queda de energia depois de reservar o inativo e antes do rename.
        File.Move(inativo, inativo + ".anterior");
        File.WriteAllBytes(inativo + ".new", Geracao(300, new byte[] { 99 }));
        File.Delete(ativo);
        var reinicio = new CostaArquivoTransacional(baseDupla);
        Check(reinicio.TemArquivos && !reinicio.Gravar(new byte[] { 34 }) && reinicio.Ler(x => x)[0] == 21,
            "recupera reserva sem promover temporário, nem aceitar escrita às cegas");
        Check(reinicio.Gravar(new byte[] { 35 }) && reinicio.Gravar(new byte[] { 36 }) &&
            !File.Exists(inativo + ".anterior") && !File.Exists(inativo + ".new") &&
            new CostaArquivoTransacional(baseDupla).Ler(x => x)[0] == 36,
            "após a queda volta à rotação normal dos dois slots e recolhe a reserva");
    }
    Console.WriteLine("Save: 6 falhas de leitura e 2 orientações de interrupção e falha dupla verificadas.");

    // Exercita o arquivo completo, não só o cálculo de SHA. A margem cobre os
    // custos fixos de E/S e criptografia, mas não uma segunda cópia do payload.
    byte[] grande = new byte[256 * 1024];
    new Random(138).NextBytes(grande);
    File.WriteAllBytes(path + ".0", Geracao(65536, grande));
    File.WriteAllBytes(path + ".1", Geracao(65537, grande));
    save.Ler(Validar);
    long inicio = GC.GetAllocatedBytesForCurrentThread();
    var carregado = save.Ler(Validar);
    long alocadoLeitura = GC.GetAllocatedBytesForCurrentThread() - inicio;
    Check(carregado.AsSpan().SequenceEqual(grande) && alocadoLeitura < grande.Length + 65536,
        "na leitura só aloca um payload");
    inicio = GC.GetAllocatedBytesForCurrentThread();
    bool gravou = save.Gravar(grande);
    long alocadoEscrita = GC.GetAllocatedBytesForCurrentThread() - inicio;
    Check(gravou && alocadoEscrita < 65536 && File.ReadAllBytes(path + ".0").AsSpan().SequenceEqual(Geracao(65538, grande)),
        "a gravação não copia o payload e mantém a ordem dos bytes");
    Console.WriteLine($"Save 256 KiB: leitura {alocadoLeitura} B, gravação {alocadoEscrita} B alocados na thread.");
    Console.WriteLine("Transactional assertions passed: corruption fallback, stale snapshots, writer lock, and rename retry");
}
finally { root.Delete(true); }

var budget = new CostaAdaptiveBudget();
bool MemorySample(double t, bool memory) => budget.Sample(t, 60, 16.6, 5, 6, memory);
Check(!MemorySample(0, true) && !MemorySample(.55, true), "memory transient does not downgrade");
Check(!MemorySample(1.1, false), "one sample without pressure breaks the sequence");
Check(!MemorySample(1.65, true) && !MemorySample(2.2, true) && MemorySample(2.75, true),
    "persistent memory pressure lowers cost even with 60 FPS");
Check(budget.CpuTier == 1 && budget.GpuTier == 0, "memory pressure targets world budget before GPU");
Check(!MemorySample(3.3, true) && !MemorySample(3.85, true) && !MemorySample(4.4, true),
    "cooldown prevents rapid tier changes");
for (int i = 0; i < 80; ++i) MemorySample(4.95 + i * .55, true);
Check(budget.CpuTier == 4 && budget.GpuTier == 0, "memory reduction is bounded");
for (int i = 0; i < 120; ++i) MemorySample(49 + i * .55, false);
Check(budget.CpuTier == 0, "budget recovers after verified memory and timing headroom");
PreferenciasAposLeituraIncerta.Testar(Check);
Console.WriteLine("Adaptive memory assertions passed: debounce, stable-FPS reduction, cooldown, bound and recovery");

var janela = new float[128];
Array.Fill(janela, 16f);
janela[124] = 501f;
Check(CostaAdaptiveBudget.CustoDaJanela(janela, 8, 16, 60) == 16, "pico isolado na virada do anel");
janela[125] = 411f;
Check(CostaAdaptiveBudget.CustoDaJanela(janela, 8, 16, 60) > 50, "travadas consecutivas contam");
Check(CostaAdaptiveBudget.CustoDaJanela(janela, 30, 16, 60) == 16, "não reusa pico em outra janela");
Array.Fill(janela, float.NaN);
Check(CostaAdaptiveBudget.CustoDaJanela(janela, 0, 200, 60) == 0, "dados indisponíveis");
Check(CostaAdaptiveBudget.PressaoDeMemoria(false, 2300, 4096, false), "entra em contenção");
Check(CostaAdaptiveBudget.PressaoDeMemoria(true, 2150, 4096, false), "não oscila na fronteira");
Check(!CostaAdaptiveBudget.PressaoDeMemoria(true, 1950, 4096, false), "recuperação");
Check(CostaAdaptiveBudget.PressaoDeMemoria(false, 0, 0, true), "aviso do sistema é prioritário");
foreach (var (cpu, gpu) in new[] { (31, 6), (5, 30), (29, 30), (0, 0) })
{
    budget.Reset();
    for (int i = 0; i < 19; ++i)
    {
        budget.Sample(i * .6, 60, 33d, cpu, gpu, false);
        Check(!budget.Sample(i * .6, 60, 100, 100, 100, false), "ignora repetição de janela");
    }
    Check(cpu != 31 || budget.GpuTier == 0 && budget.CpuTier > 0, "CPU não borra a imagem");
    Check(gpu != 30 || cpu > 6 || budget.GpuTier > 0 && budget.CpuTier == 0, "GPU recebe redução");
    Check(cpu != 0 || budget.GpuTier >= 2 && budget.CpuTier >= 1, "intercala mundo sem temporizador");
}
Console.WriteLine("Janelas de desempenho, gargalos e histerese de memória verificados.");

Array.Fill(janela, 16f);
janela[127] = 300f;
double custo = CostaAdaptiveBudget.CustoDaJanela(janela, 4, 20, 60, out double atraso);
Check(custo == 16 && atraso == 0, "carga isolada não contamina sinal de saturação");
for (int i = 0; i < 5; i++) janela[(127 + i) % 128] = 35;
custo = CostaAdaptiveBudget.CustoDaJanela(janela, 4, 20, 60, out atraso);
Check(custo == 20.75 && atraso == .25, "fração atrasada atravessa volta do anel");
foreach (int alvo in new[] { 30, 45, 60, 90, 120 })
{
    double ms = 1000d / alvo;
    bool Saturar(double t, double cpu = .4, double gpu = 1.5, double fracao = .5, bool memoria = false) =>
        budget.Sample(t, alvo, 1.55 * ms, cpu * ms, gpu * ms, memoria, fracao);
    budget.Reset();
    Check(!Saturar(0) && Saturar(.55), "duas janelas de GPU sob carga");
    Check(budget.GpuTier == 2 && budget.CpuTier == 0, "resolução responde à GPU");
    Check(!Saturar(1.1) && !Saturar(2) && !Saturar(3.5), "não redimensiona a cada janela");
    for (int i = 0; i < 60; i++) Saturar(4 + i * .55);
    Check(budget.GpuTier == 8 && budget.CpuTier == 0, "degraus limitados");
    budget.InterromperJanela();
    Check(budget.GpuTier == 8 && budget.FrameMs == 0, "pausa não restabelece carga máxima");
    for (int i = 0; i < 200; i++) budget.Sample(38 + i * .6, alvo, ms, .5 * ms, .4 * ms, false);
    Check(budget.GpuTier == 0, "recuperação em etapas sob folga medida");
    foreach (var (cpu, gpu, fracao, memoria) in new[] {
        (1.5, .4, .5, false), (1.5, 1.6, .5, false), (0, 1.6, .5, false),
        (.4, double.NaN, .6, false), (.4, 1.5, .1, false), (.4, 1.5, .5, true) })
    {
        budget.Reset();
        Check(!Saturar(0, cpu, gpu, fracao, memoria) && !Saturar(.6, cpu, gpu, fracao, memoria),
            "sem redução rápida por CPU, memória, pico isolado ou medidor ausente");
    }
    budget.Reset();
    Check(!Saturar(0) && !Saturar(3), "suspensão cancela série");
    budget.InterromperJanela();
    Check(!Saturar(3.6), "menu breve cancela série");
    Check(!budget.Sample(4.2, alvo * 2, ms, ms * .3, ms, false, .9), "troca de meta cancela série");
}
foreach (bool mobile in new[] { false, true })
foreach (bool extremo in new[] { false, true })
for (int teto = 25; teto <= 100; teto += 5)
{
    int anterior = teto;
    for (int nivel = 0; nivel <= 8; nivel++)
    {
        int escala = CostaAdaptiveBudget.Escala(teto, nivel, 25, mobile, extremo);
        Check(escala >= 25 && escala <= anterior && anterior - escala <= 5, "escala limitada e progressiva");
        anterior = escala;
    }
}
Check(CostaAdaptiveBudget.Escala(70, 2, 25, true, false) == 65 &&
    CostaAdaptiveBudget.Escala(70, 8, 25, true, false) == 50, "Android: reação e piso de imagem");
Console.WriteLine("Escala adaptativa: 5 metas, 576 combinações de escala e bordas de saturação verificadas.");

var raizMigracao = Directory.CreateTempSubdirectory("costa-migracao-test-");
try
{
    string destino = Path.Combine(raizMigracao.FullName, "Costa Livre", "Costa Livre 2");
    string legado = CostaMigracaoSave.PastaLegadaPadrao(destino);
    Check(legado == Path.Combine(raizMigracao.FullName, "DefaultCompany", "Costa Livre 2"),
        "caminho legado resolvido corretamente");
    Check(CostaMigracaoSave.PastaLegadaPadrao(Path.Combine(raizMigracao.FullName, "OutroNome", "Costa Livre 2")) == null,
        "ignora pasta fora de Costa Livre");

    var semLegado = CostaMigracaoSave.MigrarPasta(destino, legado);
    Check(!semLegado.Executada && !File.Exists(Path.Combine(destino, CostaMigracaoSave.Marcador)),
        "pasta legada ausente não cria marcador");

    Directory.CreateDirectory(legado);
    File.WriteAllText(Path.Combine(legado, "CostaBank-v1.json"), "legado-bank");
    File.WriteAllText(Path.Combine(legado, "CostaPreferencias-v1.0"), "legado-prefs");
    File.WriteAllText(Path.Combine(legado, "CostaSlotSelecionado.0"), "legado-slot");
    File.WriteAllText(Path.Combine(legado, "CostaBank-v1.json.writer-lock"), "ignorar-lock");
    File.WriteAllText(Path.Combine(legado, "CostaPreferencias-v1.0.new"), "ignorar-new");
    File.WriteAllText(Path.Combine(legado, "unrelated.txt"), "ignorar-outro");

    Directory.CreateDirectory(destino);
    File.WriteAllText(Path.Combine(destino, "CostaBank-v1.json"), "novo-bank");

    var primeira = CostaMigracaoSave.MigrarPasta(destino, legado);
    Check(primeira.Executada && primeira.Copiados == 2 && primeira.Ignorados == 1 && primeira.Falhas == 0,
        "migração copia elegíveis e não sobrescreve destino");
    Check(File.ReadAllText(Path.Combine(destino, "CostaBank-v1.json")) == "novo-bank",
        "save novo preservado");
    Check(File.ReadAllText(Path.Combine(destino, "CostaPreferencias-v1.0")) == "legado-prefs" &&
          File.ReadAllText(Path.Combine(destino, "CostaSlotSelecionado.0")) == "legado-slot",
        "arquivos legados copiados");
    Check(!File.Exists(Path.Combine(destino, "CostaBank-v1.json.writer-lock")) &&
          !File.Exists(Path.Combine(destino, "CostaPreferencias-v1.0.new")) &&
          !File.Exists(Path.Combine(destino, "unrelated.txt")),
        "temporários e arquivos não elegíveis ignorados");
    Check(File.Exists(Path.Combine(legado, "CostaBank-v1.json")) &&
          File.Exists(Path.Combine(legado, "CostaPreferencias-v1.0")),
        "pasta legada preservada intacta");
    Check(File.Exists(Path.Combine(destino, CostaMigracaoSave.Marcador)),
        "marcador de migração gravado");

    File.WriteAllText(Path.Combine(legado, "CostaLanBank-v1.json"), "adicionado-depois");
    var segunda = CostaMigracaoSave.MigrarPasta(destino, legado);
    Check(!segunda.Executada && !File.Exists(Path.Combine(destino, "CostaLanBank-v1.json")),
        "execução repetida é ignorada pelo marcador");

    Console.WriteLine("Migração DefaultCompany -> Costa Livre: cópia, preservação, filtros e idempotência verificados.");
}
finally
{
    raizMigracao.Delete(recursive: true);
}
