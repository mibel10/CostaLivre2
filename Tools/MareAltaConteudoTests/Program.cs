using System.Globalization;
using System.Text.RegularExpressions;
using CostaLivre;

string root = args.Length == 1 ? args[0] : Directory.GetCurrentDirectory();
while (!Directory.Exists(Path.Combine(root, "Assets", "HarborPrototype")))
{
    string parent = Directory.GetParent(root)?.FullName;
    if (parent == null) throw new ArgumentException("Execute no repositório ou passe a raiz do projeto como argumento.");
    root = parent;
}
string Fonte(string nome) => File.ReadAllText(Path.Combine(root, "Assets", "HarborPrototype", nome + ".cs"));
float Numero(string texto) => float.Parse(texto.Trim().TrimEnd('f'), CultureInfo.InvariantCulture);
float[] Constantes(string fonte, string padrao, int n)
{
    var m = Regex.Match(fonte, padrao);
    var valores = m.Success ? m.Groups[1].Value.Split(',').Select(Numero).ToArray() : Array.Empty<float>();
    if (valores.Length != n) throw new Exception("Âncora de mapa não encontrada: " + padrao);
    return valores;
}

int verificacoes = 0;
void Verificar(bool passou, string descricao)
{
    verificacoes++;
    if (!passou) throw new Exception(descricao);
}
string arquipelago = Fonte("CostaArquipelago"), cidade = Fonte("CostaCity"), geografia = Fonte("CostaCity.Marcos");
var agua = Constantes(arquipelago, @"AguaNavegavel\s*=\s*Rect.MinMaxRect\(([^)]+)\)", 4);
var pier = Constantes(arquipelago, @"PierDaMarina\s*=\s*new\(([^)]+)\)", 4);
var ilha = Constantes(arquipelago, @"Rect\s+Ilha\s*=\s*new\(([^)]+)\)", 4);
var amarras = new[] {
    Constantes(arquipelago, @"AmarraDaMarina\s*=\s*new\(([^)]+)\)", 3),
    Constantes(arquipelago, @"AmarraDaIlha\s*=\s*new\(([^)]+)\)", 3)
};
var farol = Constantes(geografia, @"VisitaFarol\s*=\s*new\(([^)]+)\)", 3);
var avenidas = Constantes(cidade, @"Avenues\s*=\s*\{([^}]+)\}", 5);
var ruas = Constantes(cidade, @"CrossStreets\s*=\s*\{([^}]+)\}", 3);
var pisos = Regex.Matches(cidade, @"^\s*Ground\(([^)]+)\);", RegexOptions.Multiline)
    .Take(3).Select(m => m.Groups[1].Value.Split(',').Select(Numero).ToArray()).ToArray();
var blocoPraia = Regex.Match(Fonte("CostaCity.Praias"), @"Areais\s*=\s*\{([^}]+)\}");
var areais = Regex.Matches(blocoPraia.Groups[1].Value, @"new\(([^)]+)\)")
    .Select(m => m.Groups[1].Value.Split(',').Select(Numero).ToArray()).ToArray();
Verificar(pisos.Length == 3 && areais.Length == 3, "Pisos e praias de Santa Luz precisam existir na cena.");
bool NoPisoSantaLuz(float x, float z) =>
    pisos.Any(q => MathF.Abs(x - q[0]) <= .5f * q[2] && MathF.Abs(z - q[1]) <= .5f * q[3]) ||
    areais.Any(q => x >= q[0] && x <= q[0] + q[2] && z >= q[1] && z <= q[1] + q[3]);
bool ExisteNoCais(float x, float z) => x >= pier[0] && x <= pier[0] + pier[2] &&
    z >= pier[1] && z <= pier[1] + pier[3];
bool ExisteNaIlha(float x, float z) => x >= ilha[0] && x <= ilha[0] + ilha[2] &&
    z >= ilha[1] && z <= ilha[1] + ilha[3];
bool EAmarra(CostaMareAltaEtapa e, int i) =>
    (e.X, e.Y, e.Z) == (amarras[i][0], amarras[i][1], amarras[i][2]);

var p = CostaMareAltaMissoes.Entrada;
Verificar(ExisteNoCais(p.X, p.Z) && p.X + p.Raio < 82.2f, "Posto deve ficar no piso do cais e sem sobrepor o prompt de jet.");
Verificar(CostaMareAltaMissoes.Count == 6, "Exatamente seis capítulos.");
Verificar(CostaMareAltaMissoes.Get(-1) == null && CostaMareAltaMissoes.Get(6) == null, "Índices inválidos.");
Verificar(CostaMareAltaMissoes.GetSinal(-1) == "" && CostaMareAltaMissoes.GetSinal(4) == "", "Valor de rádio inválido.");
var ids = new HashSet<string>();
int total = 0, terrestres = 0, nauticas = 0, aPe = 0, ferramentas = 0, temporal = 0, vioFarol = 0;
for (int m = 0; m < CostaMareAltaMissoes.Count; ++m)
{
    var missao = CostaMareAltaMissoes.Get(m);
    Verificar(ids.Add(missao.Id) && Regex.IsMatch(missao.Id, "^[a-z-]+$") &&
        !Fonte("CostaCampaignDefinition").Contains($"\"{missao.Id}\""), "ID precisa ser exclusivo da campanha secundária.");
    Verificar(missao.PermiteSolo && missao.Get(missao.Count) == null && missao.Get(-1) == null, "Rota solo e limites.");
    bool marAntes = false, foiIlha = false, regressou = false, operouIlha = false;
    (float x,float y,float z) chaveNavegador = default;
    (float x,float z) ultimaBoia = (amarras[0][0], amarras[0][2]);
    for (int i = 0; i < missao.Count; ++i)
    {
        var e = missao.Get(i);
        CostaText.Language(true);
        string[] pt = { missao.Titulo, missao.Sinopse, missao.Conclusao, e.Objetivo, e.DicaNavegador,
            e.FalaPiloto, e.FalaNavegador, CostaMareAltaMissoes.GetSinal(e.Padrao), CostaMareAltaMissoes.Nome };
        CostaText.Language(false);
        string[] en = { missao.Titulo, missao.Sinopse, missao.Conclusao, e.Objetivo, e.DicaNavegador,
            e.FalaPiloto, e.FalaNavegador, CostaMareAltaMissoes.GetSinal(e.Padrao), CostaMareAltaMissoes.Nome };
        Verificar(pt.Zip(en).All(x => !string.IsNullOrWhiteSpace(x.First) && !string.IsNullOrWhiteSpace(x.Second)
            && x.First != x.Second), $"Texto bilíngue incompleto em {m}/{i}.");
        Verificar(e.Padrao >= 0 && e.Padrao < 4 && e.Limite >= 60f && e.Limite <= 185f, "Limites de rádio/tempo.");
        Verificar(float.IsFinite(e.X) && float.IsFinite(e.Y) && float.IsFinite(e.Z) && e.Raio > 0 &&
            float.IsFinite(e.NavegadorX) && float.IsFinite(e.NavegadorY) && float.IsFinite(e.NavegadorZ) &&
            e.NavegadorRaio > 0 && e.VelocidadeMaxima > 0f, "Coordenadas, raio ou limite de velocidade inválido.");
        Verificar(e.DescobrirRota == (e.Modo == CostaMareAltaModo.Boat || e.Modo == CostaMareAltaModo.Road),
            "Alvo de locomoção deve ser publicado só após a orientação.");
        if (e.Temporal) temporal++;
        bool emTerra = NoPisoSantaLuz(e.X, e.Z) || ExisteNoCais(e.X, e.Z) || ExisteNaIlha(e.X, e.Z);
        Verificar(NoPisoSantaLuz(e.NavegadorX, e.NavegadorZ) || ExisteNoCais(e.NavegadorX, e.NavegadorZ),
            "Posto do navegador fora da fundação de Santa Luz.");
        switch (e.Modo)
        {
            case CostaMareAltaModo.Road:
                terrestres++;
                Verificar(avenidas.Contains(e.X) && (ruas.Contains(e.Z) || e.Adereco == CostaMareAltaAdereco.Amarra),
                    "Alvo de carro precisa ficar em avenida asfaltada.");
                Verificar(e.Adereco != CostaMareAltaAdereco.Amarra || e.VelocidadeMaxima <= 1.6f,
                    "Estacionamento não pode contar em movimento.");
                break;
            case CostaMareAltaModo.Boat:
                nauticas++;
                Verificar(e.X >= agua[0] && e.X <= agua[2] && e.Z >= agua[1] && e.Z <= agua[3] &&
                    e.Y == amarras[0][1], "Boia fora da geometria navegável.");
                Verificar(ExisteNoCais(e.NavegadorX, e.NavegadorZ), "Navegador da lancha em terra firme.");
                var radio = (e.NavegadorX, e.NavegadorY, e.NavegadorZ);
                if (!marAntes)
                {
                    marAntes = true;
                    chaveNavegador = radio;
                }
                Verificar(radio == chaveNavegador, "O apoio não pode ser deslocado entre boias.");
                float d = MathF.Sqrt(MathF.Pow(e.X - ultimaBoia.x, 2) + MathF.Pow(e.Z - ultimaBoia.z, 2));
                // CostaArquipelago.Navegar dá até 8 m/s. Mesmo reservando
                // 18 s para entrar/sair do barco e guiando a só 2 m/s,
                // o retângulo navegável dá margem nesta única etapa.
                Verificar(d / 2f + 18f < e.Limite && d >= 8f,
                    "Trecho náutico sem margem segura ou sobreposto ao anterior.");
                ultimaBoia = (e.X, e.Z);
                if (e.Adereco == CostaMareAltaAdereco.Amarra)
                {
                    Verificar(e.VelocidadeMaxima <= 1.15f, "Atracação deve respeitar velocidade de amarração.");
                    if (EAmarra(e, 1)) foiIlha = true;
                    else
                    {
                        Verificar(foiIlha && operouIlha && EAmarra(e, 0), "Retorno vem depois da operação na ilha.");
                        regressou = true;
                    }
                }
                break;
            case CostaMareAltaModo.Tool:
                ferramentas++;
                Verificar(emTerra, "Equipamento fora da terra conhecida.");
                if (ExisteNaIlha(e.X, e.Z))
                {
                    Verificar(foiIlha && !regressou && chaveNavegador == (e.NavegadorX,e.NavegadorY,e.NavegadorZ),
                        "Equipamento da ilha só aparece após atracar, com rádio no mesmo posto.");
                    operouIlha = true;
                }
                if (e.Adereco == CostaMareAltaAdereco.Farol)
                {
                    vioFarol++;
                    Verificar((e.X,e.Z) == (farol[0],farol[2]), "Local do Farol de Cobre divergiu do mapa.");
                }
                break;
            default:
                aPe++;
                Verificar(emTerra, "Chegada a pé fora do chão conhecido.");
                break;
        }
        total++;
    }
    Verificar(!marAntes || foiIlha && operouIlha && regressou, "Toda ida à ilha tem operação e rota de retorno.");
}
Verificar(total == 29 && terrestres == 5 && nauticas == 8 && aPe == 4 && ferramentas == 12 &&
    temporal == 6 && vioFarol == 1, "Cobertura dos 29 objetivos e dos dois circuitos náuticos.");
Console.WriteLine($"Maré Alta: {verificacoes} verificações, {total} etapas — {terrestres} carro, {nauticas} lancha, {aPe} pé, {ferramentas} ferramenta.");

namespace UnityEngine { }
namespace CostaLivre
{
    internal static class CostaPreferencias
    {
        internal static int GetInt(string _, int valor) => valor;
        internal static void SetInt(string _, int __) { }
        internal static void Save() { }
    }
    internal static class HarborArsenal { internal const int Knife = 5; }
}
