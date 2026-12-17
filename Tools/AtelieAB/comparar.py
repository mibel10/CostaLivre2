"""Compara o preparo CLM2 de duas revisões até Mesh (dublê), sem executar a Unity.
Uso: python3 Tools/AtelieAB/comparar.py --managed /caminho/para/Managed [--antes <commit>]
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


def extrair(classe, sha=None):
    def arquivo(nome):
        caminho = FONTES / (nome + ".cs")
        if not sha:
            return (ROOT / caminho).read_text(encoding="utf-8")
        return subprocess.check_output(["git", "show", sha + ":" + caminho.as_posix()],
                                       cwd=ROOT, encoding="utf-8")

    bloco = arquivo("HarborBlockout.Atelie")
    figuras = arquivo("CostaFigurasReborn")
    pneu = arquivo("CostaOrlaModels.Superficies")
    fim_pneu = pneu.index("\n        }", pneu.index("        internal static void UvPneu")) + 10
    fim_figura = figuras.index("\n        }", figuras.index("        private Mesh CosturarFigura")) + 10
    acabamentos = next(l for l in arquivo("HarborBlockout").splitlines() if 'internal enum Finish' in l)
    return f"""using UnityEngine;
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
    private static class CostaOrlaModels
    {{
{pneu[pneu.index('        internal static void UvPneu'):fim_pneu]}
    }}
    internal static List<Mesh> Preparar(string album, byte[] bytes, bool figura)
    {{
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
}}"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--antes', default='de619d743bb657b6670a0279f254049eaf7ceb28')
    parser.add_argument('--managed', type=Path, required=True)
    args = parser.parse_args()
    sha = subprocess.check_output(["git", "rev-parse", "--verify", "--end-of-options",
                                   args.antes + "^{commit}"], cwd=ROOT, text=True).strip()
    with TemporaryDirectory(prefix="costa-atelie-") as pasta:
        p = Path(pasta)
        for classe, revisao in (("Antes", sha), ("Depois", None)):
            (p / (classe + ".cs")).write_text(extrair(classe, revisao), encoding="utf-8")
        leitor = (ROOT / FONTES / "CostaLeitorDeMalhas.cs").read_text(encoding="utf-8")
        (p / "Leitor.cs").write_text(leitor.replace("UnityEngine.TextAsset", "Duble.Arquivo"), encoding="utf-8")
        shutil.copyfile(TOOL / "Programa.cs", p / "Programa.cs")
        shutil.copyfile(args.managed / "UnityEngine.CoreModule.dll", p / "UnityEngine.CoreModule.dll")
        (p / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
        (p / "Atelie.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
  <ImplicitUsings>enable</ImplicitUsings><NuGetAudit>false</NuGetAudit></PropertyGroup>
  <ItemGroup><Reference Include="UnityEngine.CoreModule"><HintPath>UnityEngine.CoreModule.dll</HintPath></Reference></ItemGroup>
</Project>""")
        subprocess.run(["dotnet", "run", "-c", "Release", "-p:UseSharedCompilation=false",
                        "--", str(ROOT / FONTES / "Resources/Harbor")], cwd=p,
                       env={**os.environ, "DOTNET_TieredCompilation": "0"}, check=True)


if __name__ == "__main__":
    main()
