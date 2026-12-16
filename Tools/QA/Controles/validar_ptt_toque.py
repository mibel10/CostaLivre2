"""PTT por touchscreen: usa a origem de produção e nunca abre microfone ou rede."""
from pathlib import Path
import os
import shutil
import subprocess
import tempfile

aqui = Path(__file__).resolve().parent
assets = aqui.parents[2] / "Assets/HarborPrototype"
texto = (assets / "HarborRunChat.cs").read_text(encoding="utf-8")
estado = texto.split("        private CostaControlesHud.GestoPtt", 1)[1].split("        // LateUpdate:", 1)[0]
leitura = texto.split("        private bool LerToquePtt", 1)[1].rsplit("\n    }", 1)[0]
dotnet = os.environ.get("DOTNET", "dotnet")

with tempfile.TemporaryDirectory(prefix="costa-ptt-toque-") as tmp:
    pasta = Path(tmp)
    shutil.copyfile(assets / "CostaControlesHud.cs", pasta / "CostaControlesHud.cs")
    shutil.copyfile(aqui / "PttToque.cs", pasta / "Bancada.cs")
    (pasta / "Origem.cs").write_text("""
namespace CostaLivre;
internal sealed partial class PttToque
{
    private CostaControlesHud.GestoPtt""" + estado + "    private bool LerToquePtt" + leitura + "\n}\n", encoding="utf-8")
    (pasta / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
    (pasta / "Prova.csproj").write_text("""
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <NoWarn>0649;0414;0169</NoWarn>
  </PropertyGroup>
</Project>""", encoding="utf-8")
    subprocess.run([dotnet, "run", "-c", "Release", "--project", "Prova.csproj"], cwd=pasta, check=True)
