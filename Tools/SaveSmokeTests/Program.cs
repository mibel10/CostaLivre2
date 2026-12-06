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
    Console.WriteLine("11 transactional assertions passed, including Linux corruption fallback");
}
finally { root.Delete(true); }
