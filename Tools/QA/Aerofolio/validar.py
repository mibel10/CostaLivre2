"""A/B .NET da posse de materiais. Não é renderização no Player da Unity."""
from pathlib import Path
import os
import shutil
import subprocess
import tempfile

aqui = Path(__file__).resolve().parent
jogo = aqui.parents[2] / "Assets" / "HarborPrototype"
fonte = (jogo / "HarborBlockout.cs").read_text(encoding="utf-8")
oficina = (jogo / "CostaVehicleBuild.cs").read_text(encoding="utf-8")
montar = next(linha for linha in oficina.splitlines() if "workshopArt.Aerofolio(" in linha)


def trecho(inicio, fim):
    i = fonte.index(inicio)
    return fonte[i:fonte.index(fim, i)]


with tempfile.TemporaryDirectory(prefix="costa-asa-") as pasta:
    p = Path(pasta)
    shutil.copyfile(aqui / "Bancada.cs", p / "Bancada.cs")
    shutil.copyfile(jogo / "HarborBlockout.Aerofolio.cs", p / "HarborBlockout.Aerofolio.cs")
    (p / "Trechos.cs").write_text("""
using UnityEngine;
using System.Collections.Generic;
namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private void Montar(Transform addOns, Color bodyColor)
        {
            int wing = 1;
            float y = 1.02f;
            var workshopArt = this;
""" + montar + """
        }
        """ + trecho("internal enum Finish", "internal static readonly Vector3 Spawn") +
        trecho("private readonly Dictionary<(Color, Finish)", "private readonly Dictionary<(string, Color") +
        "private void Encerrar() {\n" +
        trecho("tintasDeAsa?.LiberarReserva();", "foreach (Material material in surfaces.Values)") +
        "}\n" + fonte[fonte.index("private static bool VidroTransparente("):], encoding="utf-8")
    (p / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
    (p / "Teste.csproj").write_text("""
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <UseSharedCompilation>false</UseSharedCompilation>
  </PropertyGroup>
</Project>""")
    subprocess.run([os.environ.get("DOTNET", "dotnet"), "run", "-c", "Release",
                    "-p:NuGetAudit=false"], cwd=p, check=True)
