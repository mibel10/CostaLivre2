"""Compara as duas versões do laço real de deslocamento em impulso."""
import argparse
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
FONTE = Path("Assets/HarborPrototype/HarborRunParkour.cs")


def extrair(texto):
    assinatura = "private bool MoverComImpulso(Vector3 pes, float dt, bool soltarGancho)"
    inicio = texto.index(assinatura)
    cauda = texto.index("private bool MoverPendurado(", inicio)
    return texto[inicio:cauda].strip().replace(assinatura,
        "internal override bool Avancar(Vector3 pes, float dt, bool soltarGancho)", 1)


def auxiliares():
    parkour = (ROOT / "Assets/HarborPrototype/CostaParkour.cs").read_text(encoding="utf-8")
    gancho = (ROOT / "Assets/HarborPrototype/CostaGrapple.cs").read_text(encoding="utf-8")
    enum = re.search(r"internal enum Move \{[^}]*}", parkour)[0]
    duracao = re.search(r"internal static float Duracao\(Move move\) => [^;]*;", parkour)[0]
    velocidade = re.search(r"internal static float Velocidade\(Move move\) => [^;]*;", parkour)[0]
    planar = re.search(r"internal static Vector3 Planar\(Vector3 direction\) => ([^;]*);", parkour)[1]
    altura = re.search(r"internal const float Altura = [^;]*;", gancho)[0]
    return "using UnityEngine;\nnamespace CostaLivre {\ninternal static class CostaParkour {\n" + (
        f"{enum}\n{duracao}\n{velocidade}\ninternal static Vector3 Planar(Vector3 direction) {{ "
        f"Vector3.planos++; return {planar}; }}\n}}\ninternal static class CostaGrapple {{ {altura} }}\n}}\n")


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--base", default="9cccfb4d03063acfcb33d1278baefb85ce995a30")
    cli.add_argument("--medir", action="store_true")
    args = cli.parse_args()
    original = subprocess.check_output(
        ["git", "show", f"{args.base}:{FONTE.as_posix()}"], cwd=ROOT, encoding="utf-8")
    atual = (ROOT / FONTE).read_text(encoding="utf-8")
    with tempfile.TemporaryDirectory(prefix="costa-movimento-") as tmp:
        pasta = Path(tmp)
        for nome, versao in (("Antes", original), ("Depois", atual)):
            (pasta / (nome + ".cs")).write_text("using UnityEngine;\nnamespace CostaLivre {\n"
                + f"internal sealed class {nome} : Trajeto {{\n{extrair(versao)}\n}}\n}}\n", encoding="utf-8")
        (pasta / "Comum.cs").write_text(auxiliares(), encoding="utf-8")
        for arquivo in ("Motor.cs", "Program.cs"):
            shutil.copyfile(HERE / arquivo, pasta / arquivo)
        (pasta / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
        (pasta / "Movimento.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
<TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType>
<UseSharedCompilation>false</UseSharedCompilation></PropertyGroup></Project>""")
        cmd = [os.getenv("DOTNET", "dotnet"), "run", "-c", "Release"]
        if args.medir:
            cmd += ["--", "--medir"]
        subprocess.run(cmd, cwd=tmp, check=True)


if __name__ == "__main__":
    main()
