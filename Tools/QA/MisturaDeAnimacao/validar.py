"""Exercita os dois laços reais de mistura com uma bancada Playables .NET."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
SOURCE = "Assets/HarborPrototype/HarborCharacter.cs"


def trecho(s):
    start = s.index("int requested = (int)motion;")
    return s[start:s.index("bool emPassada = IsGait(activeMotion);", start)]


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--base", default="670a1d3a05155fed3b6b9a226728c463699e949f")
    cli.add_argument("--trocas", action="store_true", help="Apenas regressão de passadas. Dispensa o histórico git.")
    args = cli.parse_args()
    before = None if args.trocas else subprocess.check_output(["git", "show", args.base + ":" + SOURCE],
                                     cwd=ROOT, encoding="utf-8")
    after = (ROOT / SOURCE).read_text(encoding="utf-8")
    # O restante da amostra, incluindo Evaluate e a camada de pose procedural,
    # tem de permanecer byte a byte fora o cache do mesmo valor de duração para este teste de equivalência de trilhas.
    limite = "bool emPassada = IsGait(activeMotion);"
    def avaliacao(source):
        return source.split(limite, 1)[1].split("private void PrepareRollTrack()", 1)[0]

    cauda = before and avaliacao(before).replace("clips[requested].length", "duracoesDosClipes[requested]")
    if before and cauda != avaliacao(after):
        raise SystemExit("O trecho de avaliação da pose também mudou: reavalie o alcance da bancada.")
    with tempfile.TemporaryDirectory(prefix="costa-mistura-") as td:
        projeto = Path(td)
        for nome in ("CostaPassada.cs", "CostaRoll.cs", "CostaTravessia.cs"):
            shutil.copyfile(ROOT / "Assets" / "HarborPrototype" / nome, projeto / nome)
        shutil.copyfile(HERE / "Bancada.cs", projeto / "Bancada.cs")
        for classe, source in (("Antes", before), ("Depois", after)):
            if source is None:
                continue
            (projeto / (classe + ".cs")).write_text(
                "using CostaLivre;\ninternal sealed class " + classe + " : Estado {\n"
                "internal override void Animar(Motion motion,float cycleSpeed,float progress,"
                "bool snap,float tempoAmostrado) {\n" + trecho(source) + "\n}\n}\n",
                encoding="utf-8")
        (projeto / "NuGet.Config").write_text(
            "<configuration><packageSources><clear/></packageSources></configuration>")
        (projeto / "Teste.csproj").write_text(
            '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0'
            '</TargetFramework><OutputType>Exe</OutputType><ImplicitUsings>enable'
            '</ImplicitUsings></PropertyGroup></Project>')
        flags = ["-p:DefineConstants=SO_TROCAS"] if args.trocas else []
        subprocess.run([os.environ.get("DOTNET", "dotnet"), "run", "-c", "Release", *flags], cwd=td, check=True)


if __name__ == "__main__":
    main()
