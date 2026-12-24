"""Verifica a planta e as malhas opacas que o jogo usa para o novo eixo de Antutu.

Uso: python Tools/QA/RemakeAntutu/verificar.py /caminho/UnityManaged /caminho/dotnet
Sem Play Mode: não mede navegação, acessibilidade de NPC no NavMesh nem FPS.
"""
from pathlib import Path
import sys
import subprocess
import tempfile
import shutil
from xml.sax.saxutils import escape

pasta = Path(__file__).resolve().parent
origem = pasta.parents[2] / "Assets/HarborPrototype/CostaCity.RemakeAntutu.cs"
fonte = origem.read_text()
# Isola só o plano e a geração de vértices, que não dependem da cena.
miolo = fonte.split("    internal static class CostaVerticeRemake", 1)[1].split(
    "    internal sealed partial class HarborBlockout", 1)[0]
engine = (Path(sys.argv[1]) / "UnityEngine.CoreModule.dll").resolve()
assert engine.is_file(), engine
with tempfile.TemporaryDirectory(prefix="cl2-antutu-qa-") as destino:
    tmp = Path(destino)
    (tmp / "Antutu.cs").write_text(
        "using System.Collections.Generic; using UnityEngine; namespace CostaLivre {\n"
        + "internal static class CostaVerticeRemake" + miolo + "}\n")
    projeto = (
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
        '<TargetFramework>net8.0</TargetFramework></PropertyGroup><ItemGroup>'
        f'<Reference Include="UnityEngine.CoreModule"><HintPath>{escape(str(engine))}</HintPath></Reference>'
        '</ItemGroup></Project>'
    )
    (tmp / "Antutu.csproj").write_text(projeto)
    shutil.copy2(pasta / "Program.cs", tmp)
    subprocess.run([sys.argv[2], "run", "--project", str(tmp / "Antutu.csproj")], check=True)
