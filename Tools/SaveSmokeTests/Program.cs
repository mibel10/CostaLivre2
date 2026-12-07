using System;
using System.IO;
using CostaLivre;
static void Check(bool actual, string why) { if (!actual) throw new InvalidOperationException(why); }
var root = Directory.CreateTempSubdirectory("costa-save-test-");
try {
    string path = Path.Combine(root.FullName, "save");
    var save = new CostaArquivoTransacional(path);
    byte[] Latest() => new CostaArquivoTransacional(path).Ler(x => x);
    Check(Latest() == null, "missing file");
    Check(!save.Gravar(null) && !save.Gravar(Array.Empty<byte>()), "empty out");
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
    Check(!writerB.Gravar(new byte[] { 10 }) && Latest()[0] == 9, "stale writer reports conflict without overwriting");
    Check(writerB.Ler(x => x)[0] == 9 && writerB.Gravar(new byte[] { 10 }) && Latest()[0] == 10, "reloaded writer succeeds");
    Check(!new CostaArquivoTransacional(path).Gravar(new byte[] { 11 }), "reject blind replacement of an existing save");
    using (var busy = new FileStream(path + ".writer-lock", FileMode.OpenOrCreate,
        FileAccess.ReadWrite, FileShare.None))
    {
        Check(!writerB.Gravar(new byte[] { 12 }), "an active writer lock blocks the second writer");
        Check(Latest()[0] == 10, "busy write leaves the current data intact");
    }
    Check(writerB.Gravar(new byte[] { 12 }) && Latest()[0] == 12, "writer can retry after unlock");
    bool falharMovimento = true;
    var falhaEntreDeleteEMove = new CostaArquivoTransacional(path, (origem, destino) =>
    {
        Check(!File.Exists(destino), "inactive slot was already deleted");
        if (falharMovimento) throw new IOException("rename interrompido no teste");
        File.Move(origem, destino);
    });
    Check(falhaEntreDeleteEMove.Ler(x => x)[0] == 12, "read before transient rename failure");
    Check(!falhaEntreDeleteEMove.Gravar(new byte[] { 13 }), "rename failure is reported");
    Check(Latest()[0] == 12, "rename failure leaves active slot intact");
    falharMovimento = false;
    Check(falhaEntreDeleteEMove.Gravar(new byte[] { 14 }) && Latest()[0] == 14,
        "same writer retries successfully without reload after failed rename");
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
Console.WriteLine("Adaptive memory assertions passed: debounce, stable-FPS reduction, cooldown, bound and recovery");
