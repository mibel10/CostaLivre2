using System.Text.RegularExpressions;
using CostaLivre;

if (args.Length != 1) throw new Exception("Informe a raiz do jogo.");
string src = Path.Combine(args[0], "Assets", "HarborPrototype");
string Abrir(string nome) => File.ReadAllText(Path.Combine(src, nome + ".cs"));
var constantes = Regex.Matches(Abrir("CostaVehicle.Garagem"), @"(\w+Index)\s*=\s*(\d+)")
    .ToDictionary(m => m.Groups[1].Value, m => int.Parse(m.Groups[2].Value));
var criados = Regex.Matches(Abrir("HarborRun"),
    @"cars\[(?:CostaVehicle\.)?(\w+)\]\s*=\s*new\([^;]+?style:\s*CostaVehicle\.Style\.(\w+)[^;]*;")
    .ToDictionary(m => int.TryParse(m.Groups[1].Value, out int i) ? i : constantes[m.Groups[1].Value],
        m => m.Groups[2].Value);
var listagens = Regex.Matches(Abrir("CostaDealership"), @"new\((?:CostaVehicle\.)?(\w+)(?=,\s*"")")
    .Select(m => int.TryParse(m.Groups[1].Value, out int i) ? i : constantes[m.Groups[1].Value]).ToHashSet();
var usados = new HashSet<int>();
var layout = new HashSet<int>();
int verificados = 0;
void Exigir(bool verdade, string nome)
{
    if (!verdade) throw new Exception(nome);
    verificados++;
}
Exigir(CostaCatalogoUltra.Total == 10, "A galeria precisa de dez fichas.");
for (int n = 0; n < CostaCatalogoUltra.Total; n++)
{
    var ficha = CostaCatalogoUltra.Obter(n);
    Exigir(usados.Add(ficha.Indice) && layout.Add(ficha.Cabine), "IDs e cabines sem duplicação");
    Exigir(listagens.Contains(ficha.Indice), ficha.Nome + " comprável");
    Exigir(criados.TryGetValue(ficha.Indice, out var estilo) && estilo == ficha.Estilo, ficha.Nome + " ligado ao carro certo");
    Exigir(CostaCatalogoUltra.Achar(ficha.Estilo, out var achado) && achado.Indice == ficha.Indice, "busca exata");
    Exigir(ficha.Kit is >= 0 and < 4 && ficha.Cor is > 0 and <= 0xffffff, "tuning dentro dos limites");
}
int atual = 0;
for (int n = 0; n < CostaCatalogoUltra.Total * 2; n++)
{
    Exigir(atual == n % CostaCatalogoUltra.Total, "seletor cíclico sem saltos");
    atual = CostaCatalogoUltra.Proximo(atual);
}
foreach (float dt in new[] {.007f, .016f, .033f, .1f, .25f})
{
    float a = 0;
    for (int n = 0; n < 250; n++)
    {
        float subir = CostaCatalogoUltra.AlturaNova(a,true,dt);
        Exigir(subir >= a && subir <= 1.36f, "elevação progressiva e limitada");
        a = subir;
    }
    Exigir(a == 1.36f, "altura final do elevador");
    for (int n = 0; n < 250; n++)
    {
        float descer = CostaCatalogoUltra.AlturaNova(a,false,dt);
        Exigir(descer <= a && descer >= 0, "descida progressiva e limitada");
        a = descer;
    }
    Exigir(a == 0, "plataforma retorna ao solo");
}
Exigir(CostaCatalogoUltra.AlturaNova(.42f,true,-1f) == .42f, "sem deslocamento ao pausar ou dt negativo");
Console.WriteLine($"{verificados} verificações: catálogo real, ciclo de dez carros, curso e limites do elevador.");
