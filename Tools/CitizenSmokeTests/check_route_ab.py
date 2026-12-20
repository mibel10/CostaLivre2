#!/usr/bin/env python3
"""Bancada comparativa de destino de pedestres com os trechos reais de produção."""
import argparse
from pathlib import Path
import re
import subprocess
from tempfile import TemporaryDirectory

BASELINE = "68fcd416e92e9c3eaf3e7388ee6319f0bd2f8502"
FOLDER = Path(__file__).resolve().parent
REPO = FOLDER.parents[1]
WORLD = "Assets/HarborPrototype/CostaLivingWorld.cs"
NAVIGATION = "Assets/HarborPrototype/CostaCitizenNavigation.cs"


def trecho(padrao, codigo, id_trecho):
    bloco = re.search(padrao, codigo, flags=re.MULTILINE | re.DOTALL)
    if not bloco:
        raise RuntimeError(f"{id_trecho}: trechos de produção mudaram; reveja o recorte.")
    return bloco.group(0)


def recortar(codigo, nome):
    plano = trecho(r"^ {20}if \(c\.Linha02\.Ativa\) c\.Target.*?(?=^ {20}else\b)",
                  codigo, "plano")
    chegada = trecho(r"c\.Completed = !c\.Navigation\.HasPath\s*&&[^;]+;",
                    codigo, "chegada")
    rodizio = re.search(r"c\.SondaDeRota = CostaCitizenNavigation\.OrdemDaAmostra\([^;]+;", codigo)
    if (rodizio is not None) != (nome == "Atual"):
        raise RuntimeError(f"{nome}: revisão A/B não corresponde à regra esperada.")
    sondar = rodizio.group(0) if rodizio else ""
    ponto = trecho(r"^ {8}private bool FindPoint\(.*?(?=^ {8}private static Vector3 EscapePoint\()",
                  codigo, "amostras")
    return f"""using System;
sealed class Mundo{nome} : Mundo
{{
    internal override void Plan(Citizen c)
    {{
        Transform own = null;
        Vector3 target;
        c.Navigation.Centro = c.Target;
        int vagaNaCosta = c.Profile.Id == 8 ? -1 : throw new InvalidOperationException();
{plano}
    }}
    internal override void Block(Citizen c)
    {{
        {sondar}
        c.Navigation.Clear();
    }}
    internal override void Complete(Citizen c)
    {{
        {chegada}
    }}
{ponto}
}}
"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default=BASELINE, help="revisão anterior à correção")
    parser.add_argument("--dotnet", default="dotnet", help="executável do .NET 8 SDK")
    opts = parser.parse_args()
    antes = subprocess.check_output(
        ["git", "show", f"{opts.base}:{WORLD}"], cwd=REPO, text=True)
    atual = (REPO / WORLD).read_text(encoding="utf-8-sig")
    navegacao = (REPO / NAVIGATION).read_text(encoding="utf-8-sig")
    ordem = trecho(r"^ {8}internal static int OrdemDaAmostra\([^)]*\)\s*=>[^;]+;",
                   navegacao, "ordem das sondas")
    with TemporaryDirectory(prefix="costa-rota-ab-") as pasta:
        pasta = Path(pasta)
        (pasta / "Base.cs").write_text(recortar(antes, "Base"), encoding="utf-8")
        (pasta / "Atual.cs").write_text(recortar(atual, "Atual"), encoding="utf-8")
        (pasta / "Ordem.cs").write_text(
            f"using System; sealed partial class CostaCitizenNavigation {{ {ordem} }}",
            encoding="utf-8")
        teste = (FOLDER / "Fixtures" / "route_retarget_program.cs.txt").read_text(encoding="utf-8")
        (pasta / "Program.cs").write_text(teste, encoding="utf-8")
        (pasta / "RotaAb.csproj").write_text(
            """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <NoWarn>CS0649</NoWarn>
  </PropertyGroup>
</Project>""", encoding="utf-8")
        subprocess.run([opts.dotnet, "run", "--project", str(pasta / "RotaAb.csproj"), "-c", "Release",
                        "-p:UseSharedCompilation=false", "-p:NuGetAudit=false"], check=True)


if __name__ == "__main__":
    main()
