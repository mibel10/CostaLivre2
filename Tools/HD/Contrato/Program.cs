using System;
using System.IO;
using System.IO.Compression;
using CostaLivre;

using var zip = ZipFile.OpenRead(args[0]);
if (zip.GetEntry("CL2-HD/manifest.txt") is not { } version || new StreamReader(version.Open()).ReadToEnd() != "cl2-hd-v1\n") throw new Exception("Manifest incompatible");
int total = 0, invalid = 0;
foreach (var entry in zip.Entries) {
    if (!entry.FullName.StartsWith("CL2-HD/textures/")) continue;
    using var stream = entry.Open();
    using var buffer = new MemoryStream();
    stream.CopyTo(buffer);
    var bytes = buffer.ToArray();
    int tipo = entry.Name.EndsWith("_mask.png") ? 2 : entry.Name.EndsWith("_normal.png") ? 1 : 0;
    if (!CostaPacoteHd.PngValido(bytes, tipo)) throw new Exception(entry.Name);
    total++;
    foreach (var offset in new[] { 0, 8, 12, 18, 22, 24, 25, 26, 27, 28 }) {
       var old = bytes[offset];
       bytes[offset] = 255;
       if (CostaPacoteHd.PngValido(bytes, tipo)) throw new Exception(entry.Name + " invalid header accepted at " + offset);
       bytes[offset] = old;
       invalid++;
    }
    if (CostaPacoteHd.PngValido(bytes[..30], tipo)) throw new Exception(entry.Name + " truncated header accepted");
    invalid++;
}
if (total != 24) throw new Exception($"Expected 24, got {total}");
Console.WriteLine($"Production PNG header parser: {total} approved, {invalid} corrupted variants rejected.");

var root = Path.Combine(Path.GetTempPath(), "cl2-hd-load-fixture-" + Guid.NewGuid().ToString("N"));
try {
 Directory.CreateDirectory(root);
 ZipFile.ExtractToDirectory(args[0],root);
 UnityEngine.Application.dataPath = Path.Combine(root, "Game_Data");
 var hd = new CostaPacoteHd();
 var painted = new UnityEngine.Material();
 var original = new UnityEngine.Texture();
 painted.SetTexture("_BaseMap", original);
 painted.SetFloat("_OcclusionStrength", .31f);
 hd.Registrar(painted,CostaPacoteHd.Grupo.Pintura);
 hd.Atualizar(false,true,true);
 hd.Atualizar(true,false,true);
 Equal(CostaPacoteHd.Estado.Desligado, hd.Status);
 Equal(0,UnityEngine.ImageConversion.LoadCount);
 hd.Atualizar(true,true,false);
 Equal(CostaPacoteHd.Estado.Carregando, hd.Status);
 System.Threading.Thread.Sleep(20);
 hd.Atualizar(true,true,false);
 Equal(0,UnityEngine.ImageConversion.LoadCount);
 Equal(original,painted.GetTexture("_BaseMap"));
 for(int i=0;i<2000 && hd.Status==CostaPacoteHd.Estado.Carregando;i++) {
   hd.Atualizar(true,true,true);
   if (hd.Status==CostaPacoteHd.Estado.Carregando) {
     Equal(original,painted.GetTexture("_BaseMap"));
     System.Threading.Thread.Sleep(2);
   }
 }
 Equal(CostaPacoteHd.Estado.Ligado, hd.Status);
 Equal(24,UnityEngine.ImageConversion.LoadCount);
 var assigned = painted.GetTexture("_BaseMap");
 if(assigned == original || !assigned) throw new Exception("Did not replace texture");
 Equal(true,painted.IsKeywordEnabled("_NORMALMAP"));
 hd.Atualizar(true,false,true);
 Equal(CostaPacoteHd.Estado.Desligado, hd.Status);
 Equal(original,painted.GetTexture("_BaseMap"));
 Equal(.31f,painted.GetFloat("_OcclusionStrength"));
 Equal(false,painted.IsKeywordEnabled("_NORMALMAP"));
 Equal(true,assigned.destroyed);
 File.Delete(Path.Combine(root,"CL2-HD/textures/garagem_metal_normal.png"));
 for(int i=0;i<2000 && (hd.Status==CostaPacoteHd.Estado.Desligado || hd.Status==CostaPacoteHd.Estado.Carregando);i++) {
    hd.Atualizar(true,true,true);
    System.Threading.Thread.Sleep(2);
 }
 Equal(CostaPacoteHd.Estado.Incompleto, hd.Status);
 Equal(original,painted.GetTexture("_BaseMap"));
 hd.Encerrar();
 Console.WriteLine("Loader with simulated graphics: off/low, menu-only, atomic, rollback, unload, missing map.");
} finally {
 Directory.Delete(root,recursive:true);
}

static void Equal<T>(T a, T b) {
 if(!System.Collections.Generic.EqualityComparer<T>.Default.Equals(a,b)) throw new Exception($"Expected {a}, observed {b}");
}
