#!/usr/bin/env python3
"""Revalidação do abrigo e fallback ao compromisso, com geometria simulada."""
import argparse
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

from check_route_ab import BASELINE, FOLDER, REPO, WORLD, trecho

RULES = "Assets/HarborPrototype/CostaCitizenRules.cs"


def recortar(codigo):
    coleta = trecho(r"^ {20}(?:bool perdeuTeto = false;\s*)?if \(now >= c\.ShelterAt.*?(?=^ {20}var turno =)",
                    codigo, "sondagem de cobertura")
    muda = trecho(r"^ {20}if \(!c\.HasGoal \|\| goal != c\.Goal \|\| mudouParada[^\{]+",
                  codigo, "decisão de retomar rota")
    return coleta, muda


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default=BASELINE, help="revisão anterior à correção")
    parser.add_argument("--dotnet", default="dotnet", help="executável do .NET 8 SDK")
    opts = parser.parse_args()
    antigo = subprocess.check_output(
        ["git", "show", f"{opts.base}:{WORLD}"], cwd=REPO, text=True)
    novo = (REPO / WORLD).read_text(encoding="utf-8-sig")
    decisao = trecho(r"^ {20}bool buscandoAbrigo =.*?(?=^ {20}Vector3 agenda =)", novo, "decisão de clima")
    find = trecho(r"^ {8}private bool FindPoint\(.*?(?=^ {8}private static Vector3 EscapePoint\()",
                  novo, "sondagem do destino")
    regra = (REPO / RULES).read_text(encoding="utf-8-sig")
    with TemporaryDirectory(prefix="costa-abrigo-ab-") as tmp:
        tmp = Path(tmp)
        for nome, codigo in (("Base", antigo), ("Atual", novo)):
            coleta, muda = recortar(codigo)
            (tmp / f"{nome}.cs").write_text(f"""using CostaLivre;
sealed class Mundo{nome} : Mundo
{{
    internal override bool Revisa(Citizen c, double now, float chuvaLocal, CostaCompromisso turno)
    {{
{coleta}
        // Essa bancada mede a reação local, sem pancada regional na praia.
        float chuvaParaTurno = chuvaLocal;
{decisao}
        bool mudouParada = false;
        Vector3 agenda = c.RotinaAtual;
        {muda.strip()}
        {{
            c.Goal = goal;
            c.Completed = false;
            c.FailedPaths = 0;
            c.RetryAt = now;
            return true;
        }}
        return false;
    }}
    internal override bool Buscar(Citizen c, out Vector3 ponto) => FindPoint(c, c.Target, true, out ponto, c.FailedPaths);
{find}
}}
""", encoding="utf-8")
        (tmp / "Regras.cs").write_text(regra, encoding="utf-8")
        teste = (FOLDER / "Fixtures" / "shelter_change_ab_program.cs.txt").read_text(encoding="utf-8")
        (tmp / "Program.cs").write_text(teste, encoding="utf-8")
        (tmp / "AbrigoAb.csproj").write_text(
            """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <NoWarn>CS0649</NoWarn>
  </PropertyGroup>
</Project>""", encoding="utf-8")
        subprocess.run([opts.dotnet, "run", "--project", str(tmp / "AbrigoAb.csproj"), "-c", "Release",
                        "-p:UseSharedCompilation=false", "-p:NuGetAudit=false"], check=True)


if __name__ == "__main__":
    main()
