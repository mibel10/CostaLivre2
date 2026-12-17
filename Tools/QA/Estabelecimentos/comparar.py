"""A/B da ambientação dos interiores. Requer Git, Python 3 e .NET 8."""
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

aqui = Path(__file__).resolve().parent
raiz = aqui.parents[2]
assets = raiz / "Assets/HarborPrototype"
base = "0b24ca09da3791ef53fe8595e53d616c9d1e793a"
arquivo = "CostaVenueLife.cs"


def ler(nome):
    return (assets / nome).read_text(encoding="utf-8")


def trecho(s, inicio, fim):
    a = s.index(inicio)
    return s[a:s.index(fim, a)]


antigo = subprocess.check_output(
    ["git", "show", base + ":Assets/HarborPrototype/" + arquivo],
    cwd=raiz, encoding="utf-8")
cidade = ler("CostaCity.cs")
fontes = """using UnityEngine;
namespace CostaLivre;
internal static class CostaCity {
    internal record District(string Name, float Center, Color Accent);
""" + "\n".join(re.findall(r"^\s*internal static readonly Vector3 (?:Hotel|Jeweler|Museum|Station|Electronics|GunShop) = .*?;", cidade, re.M)) + "\n" + trecho(
    cidade, "internal static readonly District[] Districts", "};") + """};
}
internal static class HarborDaylight {
""" + re.search(r"internal const float StartHour = .*?;", ler("HarborDaylight.cs")).group() + """
""" + trecho(ler("HarborDaylight.cs"), "internal static float CityNight(", "internal static float HoraAzul(") + """
}
internal static class CostaVenueLighting {
""" + trecho(ler("CostaVenueLighting.cs"), "internal static float OpeningLight(", "\n    }") + """
}
"""

with tempfile.TemporaryDirectory(prefix="costa-estabelecimentos-") as temp:
    p = Path(temp)
    (p / "Atual.cs").write_text(ler(arquivo), encoding="utf-8")
    (p / "Antes.cs").write_text(antigo.replace("CostaVenueLife", "CostaVenueLifeAntes"), encoding="utf-8")
    (p / "Fontes.cs").write_text(fontes, encoding="utf-8")
    shutil.copyfile(assets / "CostaInteriorPlan.cs", p / "CostaInteriorPlan.cs")
    shutil.copyfile(aqui / "Bancada.cs", p / "Bancada.cs")
    (p / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
    (p / "Teste.csproj").write_text("""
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
                   cwd=p, check=True, env=dict(os.environ, DOTNET_TieredCompilation="0"))
