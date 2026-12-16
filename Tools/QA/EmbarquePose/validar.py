"""Compara o avanço da raiz com a amostra do clipe que precede a IK da porta."""
import os
import re
import shutil
import subprocess
import tempfile
from pathlib import Path

aqui = Path(__file__).resolve().parent
assets = aqui.parents[2] / "Assets" / "HarborPrototype"
conducao = (assets / "HarborCharacter.Conducao.cs").read_text(encoding="utf-8")
transicao = (assets / "CostaVehicleMotion.cs").read_text(encoding="utf-8")
comeco = conducao.index("internal void CruzarPorta(")
fim = conducao.index("float alcancar =", comeco)
abertura = conducao[comeco:fim]
aproximacao = re.search(r"float approach = ([^;]+);", transicao)[1]
tempo = re.search(r"internal const float EnterTime = [^;]+;", transicao)[0]

with tempfile.TemporaryDirectory(prefix="costa-embarque-pose-") as temp:
    pasta = Path(temp)
    for nome in ("CostaPassada.cs", "CostaCoreografiaVeicular.cs"):
        shutil.copyfile(assets / nome, pasta / nome)
    shutil.copyfile(aqui / "Bancada.cs", pasta / "Bancada.cs")
    (pasta / "Porta.cs").write_text(
        "using UnityEngine; namespace CostaLivre; internal partial class HarborCharacter {\n"
        + abertura + "AmostraDaPorta = true; }\n"
        + "internal static float Aproximar(bool entering, bool jaAberta, float progress) => "
        + aproximacao + "; }\ninternal partial class CostaVehicleMotion {" + tempo + "}\n",
        encoding="utf-8",
    )
    (pasta / "NuGet.Config").write_text(
        "<configuration><packageSources><clear/></packageSources></configuration>", encoding="utf-8",
    )
    (pasta / "Teste.csproj").write_text(
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0'
        '</TargetFramework><OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings>'
        '</PropertyGroup><ItemGroup>'
        '<Reference Include="$(UnityManagedDir)/UnityEngine.CoreModule.dll" />'
        '</ItemGroup></Project>', encoding="utf-8",
    )
    subprocess.run([os.environ.get("DOTNET", "dotnet"), "run", "-c", "Release"], cwd=pasta, check=True)
