"""Compila CostaImpactParticles.cs antes/depois contra interfaces instrumentadas."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
FONTE = Path("Assets/HarborPrototype/CostaImpactParticles.cs")


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--base", default="ad6b66cba45601c0807e7b5b4efe4a740f447e52")
    cli.add_argument("--medir", action="store_true", help="Também cronometra AB/BA depois do aquecimento.")
    args = cli.parse_args()
    original = subprocess.check_output(
        ["git", "show", f"{args.base}:{FONTE.as_posix()}"], cwd=ROOT, encoding="utf-8")
    atual = (ROOT / FONTE).read_text(encoding="utf-8")
    with tempfile.TemporaryDirectory(prefix="costa-impacto-") as tmp:
        pasta = Path(tmp)
        (pasta / "Antes.cs").write_text(original.replace("CostaImpactParticles", "CostaImpactParticlesAntes"), encoding="utf-8")
        (pasta / "Depois.cs").write_text(atual, encoding="utf-8")
        for arquivo in ("Motor.cs", "Program.cs"):
            shutil.copyfile(HERE / arquivo, pasta / arquivo)
        (pasta / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
        (pasta / "Impacto.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
<TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType>
<ImplicitUsings>disable</ImplicitUsings><UseSharedCompilation>false</UseSharedCompilation>
</PropertyGroup></Project>""")
        cmd = [os.getenv("DOTNET", "dotnet"), "run", "-c", "Release"]
        if args.medir:
            cmd += ["--", "--medir"]
        subprocess.run(cmd, cwd=tmp, check=True)


if __name__ == "__main__":
    main()
