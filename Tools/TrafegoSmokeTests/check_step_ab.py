#!/usr/bin/env python3
"""A/B de StepCar real; Unity/PhysX substituídos por dublês sem renderização."""
import argparse
import os
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

FOLDER = Path(__file__).resolve().parent
ROOT = FOLDER.parent.parent
ASSETS = ROOT / "Assets/HarborPrototype"
TRAFFIC = ASSETS / "CostaTraffic.cs"
# Blob em main 9fc81264 (a4b3523 no checkout de ensaio equivalente).
BASE_CONTROLADOR = "92c46b67702973e5ed9960fdd07539395bfffab9"

def trecho(s, inicio, fim):
    a = s.index(inicio)
    return s[a:s.index(fim, a)]

def codigo(nome, s):
    trechos = (trecho(s, "        private bool ReterNaEsquina(", "        private bool Descongestionar(") +
               trecho(s, "        private static float Yaw(", "\n    }\n}"))
    trechos = trechos.replace("private bool StepCar(", "protected override bool StepCar(")
    trechos = trechos.replace("internal bool ShouldWaitForTraffic(", "internal override bool ShouldWaitForTraffic(")
    trechos = trechos.replace("(direction + right * .46f).normalized", "Desvio(direction + right * .46f)")
    return f"""using UnityEngine;
namespace CostaLivre;
internal sealed class Trafego{nome}(int cenario, bool local, int observadores, int total, int ativos) :
    Trafego(cenario, local, observadores, total, ativos)
{{
{trechos}
}}
"""

def testar(pasta, opts):
    def fonte(nome):
        return (ASSETS / (nome + ".cs")).read_text(encoding="utf-8-sig")
    def gravar(nome, s):
        (pasta / nome).write_text(s, encoding="utf-8")
    revisao = f"{opts.base}:{TRAFFIC.relative_to(ROOT).as_posix()}" if opts.base else BASE_CONTROLADOR
    base = subprocess.check_output(["git", "show", revisao], cwd=ROOT, text=True,
                                   env={**os.environ, "GIT_NO_LAZY_FETCH": "1"})
    atual = TRAFFIC.read_text(encoding="utf-8-sig")
    gravar("A.cs", codigo("A", base))
    gravar("B.cs", codigo("B", atual))
    for nome in ("CostaCitizenRules", "CostaFluxoViario", "CostaVidaDaOrla", "CostaOrlaPorto"):
        gravar(nome + ".cs", fonte(nome))
    visao = trecho(fonte("CostaCitizenNavigation"), "        internal bool Blocks(Vector3 from",
                   "\n    }\n\n    internal sealed class CostaCitizenNavigation").replace(
                       "            for (int i = 0;", "            Contagem.Visao();\n            for (int i = 0;", 1)
    a_pe = trecho(fonte("CostaLivingWorld"), "        public bool BlocksTraffic(",
                  "        private int MaterializedCount()").replace(
                      "            if (mode", "            Contagem.Pedestres();\n            if (mode", 1)
    dia = fonte("HarborDaylight")
    relogio = (trecho(dia, "        internal const double DaySeconds", "\n\n") + "\n" +
               trecho(dia, "        internal static float Advance(", "        internal static float HoraAzul("))
    rotas = trecho(atual, "        private static Vector3[] Loop(", "        internal static bool PontoDeApoioPolicial(")
    vetores = (trecho(atual, "        private static readonly Vector3[][] Routes", "        private static readonly Vector3[] EventSites") +
               trecho(atual, "        private static readonly Vector3[] CruzamentosComSinal", "        private readonly Renderer[,] sinalPedestre"))
    vetores = vetores.replace("private static readonly Vector3[] CruzamentosComSinal", "protected static readonly Vector3[] CruzamentosComSinal")
    contato = trecho(fonte("CostaConducao"), "        internal static float VelocidadeDeContato(", "        internal static float LimiteAvariado(")
    gravar("Program.cs", (FOLDER / "Fixtures/step_ab.cs.txt").read_text().replace(
        "// VISAO_REAL", visao).replace("// CORREDOR_REAL", a_pe).replace("// RELOGIO_REAL", relogio).replace(
        "// ROTAS_REAIS", vetores + rotas).replace("// CONTATO_REAL", contato))
    gravar("AB.csproj", """<Project Sdk="Microsoft.NET.Sdk">
      <PropertyGroup>
        <TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType>
        <NoWarn>CS0649;CS0169</NoWarn>
      </PropertyGroup>
    </Project>""")
    subprocess.run([opts.dotnet, "run", "--project", str(pasta / "AB.csproj"), "-c", "Release",
                    "-p:NuGetAudit=false", "-p:DefineConstants=" + ("" if opts.medir else "CONTAR"), "--",
                    "medir" if opts.medir else "comparar"], check=True,
                   env={**os.environ, "DOTNET_TieredCompilation": "0"})

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", help="Commit anterior (por padrão o blob estável de 9fc81264).")
    parser.add_argument("--dotnet", default="dotnet")
    parser.add_argument("--medir", action="store_true", help="Medir tempo e GC sem instrumentação das chamadas.")
    argumentos = parser.parse_args()
    with TemporaryDirectory(prefix="costa-trafego-ab-") as tmp:
        testar(Path(tmp), argumentos)
