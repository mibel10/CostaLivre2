"""A/B local: python3 Tools/QA/Interiores/comparar.py (Git, Python 3 e .NET 8).

Compara ObserveDoor e Present com a versão anterior à otimização.
Use --historico para incluir as economias da primeira rodada de interiores.
Executar só em checkout confiável. Dublês não medem o Unity Player.
"""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

aqui = Path(__file__).resolve().parent
raiz = aqui.parents[2]
pasta = Path("Assets/HarborPrototype")
args = argparse.ArgumentParser(description=__doc__)
args.add_argument("--historico", action="store_true")
base = ("670a1d3a05155fed3b6b9a226728c463699e949f" if args.parse_args().historico
        else "938cda14208c2510952b6b108bfcc8fcc8d2e13f")


def ler(nome):
    return (raiz / pasta / nome).read_text(encoding="utf-8")


def trecho(texto, inicio, fim):
    a = texto.index(inicio)
    return texto[a:texto.index(fim, a)]


def apresentacao(texto):
    return trecho(texto, "internal void Present(", "private TextMesh Indicator(")


estado = ler("CostaInteriorState.cs")
cidade = ler("CostaCity.cs")
antigo = subprocess.check_output(
    ["git", "show", base + ":" + (pasta / "CostaInteriorState.cs").as_posix()],
    cwd=raiz, encoding="utf-8")
fontes = """
using UnityEngine;
namespace CostaLivre;
internal static class CostaCity
{
    internal record District(string Name, float Center, Color Accent);
""" + trecho(cidade, "internal static readonly Vector3 Hotel ", "internal static readonly Vector3[] Vendors") + """
""" + trecho(cidade, "internal static readonly District[] Districts", "};") + """};
}
internal sealed partial class CostaInteriors
{
""" + trecho(ler("CostaInteriors.cs"), "private sealed class Building", "private sealed class Visitor") + """
""" + trecho(estado, "internal const float LiftSpeed", "internal static bool Valid(") + """
""" + trecho(estado, "private static bool Near3(", "private bool BeginTravel(") + """
""" + trecho(antigo, "internal void ObserveDoor(", "internal void Step(").replace("void ObserveDoor(", "void ObservarAntes(") + """
""" + trecho(estado, "internal void ObserveDoor(", "internal void Present(") + """
""" + apresentacao(antigo).replace("void Present(", "void Antes(").replace("RaiseShutter(", "ErguerAntes(") + """
""" + apresentacao(estado) + """
}
"""
with tempfile.TemporaryDirectory(prefix="costa-portas-") as temp:
    projeto = Path(temp)
    (projeto / "Fontes.cs").write_text(fontes, encoding="utf-8")
    shutil.copyfile(raiz / pasta / "CostaInteriorPlan.cs", projeto / "CostaInteriorPlan.cs")
    shutil.copyfile(aqui / "Bancada.cs", projeto / "Bancada.cs")
    (projeto / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
    (projeto / "Interiores.csproj").write_text("""
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseSharedCompilation>false</UseSharedCompilation>
  </PropertyGroup>
</Project>
""")
    subprocess.run([os.environ.get("DOTNET", "dotnet"), "run", "-c", "Release"],
                   cwd=projeto, check=True, env=dict(os.environ, DOTNET_TieredCompilation="0"))
