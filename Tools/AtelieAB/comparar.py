"""Compara o preparo CLM2 e CLV1 de duas revisões até Mesh (dublê), sem executar a Unity.
Uso: python3 Tools/AtelieAB/comparar.py --managed /caminho/para/Managed [--antes <commit>] [--texturas]
"""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
from tempfile import TemporaryDirectory

TOOL = Path(__file__).resolve().parent
ROOT = TOOL.parents[1]
FONTES = Path('Assets/HarborPrototype')


def extrair(classe, sha=None, texturas=False):
    def arquivo(nome):
        caminho = FONTES / (nome + ".cs")
        if not sha:
            return (ROOT / caminho).read_text(encoding="utf-8")
        return subprocess.check_output(["git", "show", sha + ":" + caminho.as_posix()],
                                       cwd=ROOT, encoding="utf-8")

    if texturas:
        def metodo(nome, assinatura):
            fonte = arquivo(nome)
            inicio = fonte.index(assinatura)
            return fonte[inicio:fonte.index("\n        }", inicio) + 10]

        return f"""using UnityEngine;
using Texture2D = Duble.Textura;
internal static class {classe}
{{
    {metodo("HarborBlockout", "private static Texture2D CreateMuralAtlas")}
    internal static Texture2D Mural() => CreateMuralAtlas();
    internal static class Placa {{ {metodo("CostaPlacaDaEquipe", "internal static Texture2D Grafismo")} }}
    internal static class Painel {{ {metodo("CostaConsoleDeBordo", "internal static Texture2D Grafismo")} }}
}}"""

    leitor = arquivo("CostaLeitorDeMalhas").replace("UnityEngine.TextAsset", "Duble.Arquivo")
    bloco = arquivo("HarborBlockout.Atelie")
    figuras = arquivo("CostaFigurasReborn")
    pneu = arquivo("CostaOrlaModels.Superficies")
    frota = arquivo("CostaOrlaModels")
    contorno = arquivo("CostaContornoDePneu")
    liberar = frota[frota.index('        private static Piece[] Decode'):frota.index('        internal void Release')]
    liberar = liberar.replace('UnityEngine.Object.Destroy(', 'Mesh.Destroy(')
    # Esta comparação cobre o caminho CLV1 básico. O caminho opcional
    # possui seu próprio dublê com geometria real (AcabamentoDosCarros).
    extra = liberar.find("                    Mesh acabamento = acabamentoNovo ?")
    if extra >= 0:
        resto = liberar.index("                    Vector4[] borda", extra)
        liberar = liberar[:extra] + "                    Mesh acabamento = null;\n" + liberar[resto:]

    fim_pneu = pneu.index("\n        }", pneu.index("        internal static Vector4[] Laminar")) + 10
    fim_figura = figuras.index("\n        }", figuras.index("        private Mesh CosturarFigura")) + 10
    acabamentos = next(l for l in arquivo("HarborBlockout").splitlines() if 'internal enum Finish' in l)
    return f"""using UnityEngine;
using CostaLeitorDeMalhas = {classe}Dados.CostaLivre.CostaLeitorDeMalhas;
using Mesh = Duble.Malha;
using Resources = Duble.Recursos;
using Application = Duble.Dispositivo;
using QualitySettings = Duble.Dispositivo;
using TextAsset = Duble.Arquivo;
using Debug = Duble.Aviso;
using Transform = Duble.Osso;
using CostaRigReborn = Duble.Rig;
using CostaLivre;
internal sealed class {classe}
{{
    private readonly List<Mesh> models = new();
{acabamentos}
{bloco[bloco.index('        internal readonly struct PecaDoAtelie'):bloco.index('        internal Transform InstalarPeca')]}
{figuras[figuras.index('        internal static BoneWeight PesoDeCostura'):fim_figura]}
{contorno[contorno.index("    internal static class CostaContornoDePneu"):contorno.index("    internal sealed partial class CostaVehicle")]}
    private static class CostaOrlaModels
    {{
{pneu[pneu.index('        internal static Vector2 UvTerra'):fim_pneu]}
{frota[frota.index('        internal readonly struct Piece'):frota.index('        private readonly Dictionary')]}
{liberar}
        internal static List<Mesh> Frota(string album, byte[] bytes)
        {{
            var rodas = album == "OrlaSedanLite" ? new Mesh[4] : null;
            var partes = Decode(bytes, album is "OrlaExecutive" or "OrlaExecutiveLite", rodas);
            var todas = new List<Mesh>(64);
            foreach (var p in partes)
            {{
                todas.Add(p.Mesh);
                if (p.Contorno != null) todas.Add(p.Contorno);
                if (p.Avarias == null) continue;
                if (p.Avarias[0] != p.Mesh) throw new Exception("Avaria sem perfil original.");
                for (int i = 1; i < p.Avarias.Length; i++) todas.Add(p.Avarias[i]);
            }}
            if (rodas != null) todas.AddRange(rodas);
            return todas;
        }}
    }}
    internal static List<Mesh> Preparar(string album, byte[] bytes, bool figura)
    {{
        if (album.StartsWith("Orla", StringComparison.Ordinal)) return CostaOrlaModels.Frota(album, bytes);
        var cena = new {classe}();
        if (figura)
        {{
            var ossos = new Transform[5];
            var rig = new CostaRigReborn();
            foreach (var par in LerAtelie(bytes))
                cena.CosturarFigura(par.Key, par.Value, ossos, rig);
        }}
        else
        {{
            Resources.Atual = new TextAsset(bytes);
            cena.ConsultarAtelie(album, "");
            cena.ConsultarAtelie(album, "");
            if (!Resources.Liberado) throw new Exception("Recurso retido.");
        }}
        return cena.models;
    }}
}}
namespace {classe}Dados {{
{leitor}
}}"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--antes', default='de619d743bb657b6670a0279f254049eaf7ceb28')
    parser.add_argument('--managed', type=Path, required=True)
    parser.add_argument('--somente-correcao', action='store_true', help='Compara a geometria e os limites sem exigir redução na alocação.')
    parser.add_argument('--texturas', action='store_true', help="Comparar mip base do mural, placa e console.")
    args = parser.parse_args()
    sha = subprocess.check_output(["git", "rev-parse", "--verify", "--end-of-options",
                                   args.antes + "^{commit}"], cwd=ROOT, text=True).strip()
    with TemporaryDirectory(prefix="costa-atelie-") as pasta:
        p = Path(pasta)
        for classe, revisao in (("Antes", sha), ("Depois", None)):
            (p / (classe + ".cs")).write_text(extrair(classe, revisao, args.texturas), encoding="utf-8")
        if not args.texturas:
            for fonte in ("CostaAvariaVisual.cs", "CostaAroDistante.cs"):
                shutil.copyfile(ROOT / FONTES / fonte, p / fonte)
        shutil.copyfile(TOOL / ("Texturas.cs" if args.texturas else "Programa.cs"), p / "Programa.cs")
        shutil.copyfile(args.managed / "UnityEngine.CoreModule.dll", p / "UnityEngine.CoreModule.dll")
        (p / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
        (p / "Atelie.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
  <ImplicitUsings>enable</ImplicitUsings><NuGetAudit>false</NuGetAudit></PropertyGroup>
  <ItemGroup><Reference Include="UnityEngine.CoreModule"><HintPath>UnityEngine.CoreModule.dll</HintPath></Reference></ItemGroup>
</Project>""")
        subprocess.run(["dotnet", "run", "-c", "Release", "-p:UseSharedCompilation=false",
                        "--", str(ROOT / FONTES / "Resources/Harbor")], cwd=p,
                       env={**os.environ, "DOTNET_TieredCompilation": "0",
                             "COSTA_ATELIE_CORRECAO": "1" if args.somente_correcao else "0"}, check=True)


if __name__ == "__main__":
    main()
