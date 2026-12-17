"""Compara os mesmos métodos de animação em duas revisões, fora do Unity Player."""
import argparse
from pathlib import Path
import os
import shutil
import subprocess
import tempfile

AQUI = Path(__file__).resolve().parent
RAIZ = AQUI.parents[2]
FONTES = Path("Assets/HarborPrototype")


def fonte(nome, base=None):
    caminho = FONTES / (nome + ".cs")
    if base:
        return subprocess.check_output(["git", "show", base + ":" + caminho.as_posix()],
                                       cwd=RAIZ, encoding="utf-8")
    return (RAIZ / caminho).read_text(encoding="utf-8")


def ator(classe, base):
    corpo = fonte("HarborCharacter", base)
    gestos = fonte("HarborCharacter.Gestos", base)
    ik = corpo[corpo.index("private void AlignArm("):corpo.rindex("\n    }")]
    olhar = gestos[gestos.index("private void OlharPara("):gestos.index("private readonly struct Palma")]
    fechar = gestos[gestos.index("internal void Fechar("):gestos.index("internal void Soltar(")]
    return f"""using UnityEngine;
using CostaLivre;
sealed class {classe} : Ator {{
    {ik}
    {olhar}
    {fechar}

    internal override void Amostrar(int grupo) {{
        switch (grupo) {{
            case 0: AlignArm(inicio, junta, ponta, alvo, dobra); break;
            case 1: AlignLimb(inicio, junta, ponta, alvo, dobra); break;
            case 2: OlharPara(alvo, peso, foco); break;
            case 3: Fechar(alvo, dobra, peso); break;
        }}
    }}
}}"""


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--base", default="f0eaa2545870fe424be2d11f132ec2df08c37483")
    cli.add_argument("--managed", required=True, type=Path, help="Pasta com UnityEngine.CoreModule.dll")
    args = cli.parse_args()
    dll = args.managed / "UnityEngine.CoreModule.dll"
    if not dll.is_file():
        cli.error("Falta " + str(dll))
    polo = fonte("CostaPoloDaMao")
    if polo != fonte("CostaPoloDaMao", args.base):
        cli.error("A lógica do polo mudou. Revise o escopo da comparação.")
    with tempfile.TemporaryDirectory(prefix="leituras-pose-") as tmp:
        destino = Path(tmp)
        for classe, base in (("Antes", args.base), ("Depois", None)):
            (destino / (classe + ".cs")).write_text(ator(classe, base), encoding="utf-8")
        (destino / "CostaPoloDaMao.cs").write_text(polo, encoding="utf-8")
        shutil.copyfile(AQUI / "Bancada.cs", destino / "Bancada.cs")
        shutil.copyfile(dll, destino / dll.name)
        (destino / "NuGet.Config").write_text(
            "<configuration><packageSources><clear/></packageSources></configuration>")
        (destino / "Teste.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework></PropertyGroup>
  <ItemGroup><Reference Include="UnityEngine.CoreModule.dll" /></ItemGroup>
</Project>""")
        subprocess.run([os.environ.get("DOTNET", "dotnet"), "run", "-c", "Release"], check=True,
                       cwd=tmp, env={**os.environ, "DOTNET_TieredCompilation": "0"})


if __name__ == "__main__":
    main()
