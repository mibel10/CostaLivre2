#!/usr/bin/env python3
"""Reproduz o A/B de metadados do streaming em .NET, sem Unity Player."""
import argparse
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

TOOL = Path(__file__).resolve().parent
ROOT = TOOL.parents[1]
GAME = ROOT / "Assets" / "HarborPrototype"
SOURCE = GAME / "CostaExteriorStreaming.cs"
BASE = "8d3da6dd6fcdc66e535d43debcaba5f0de5888c4"


def trecho(texto, inicio, fim):
    """Falha se uma revisão futura reorganizar os pontos de extração."""
    a = texto.index(inicio)
    return texto[a:texto.index(fim, a)]


def registro(texto, nome):
    corpo = trecho(texto, "        private sealed class Parte", "        private void Invalidar()")
    return f"""#pragma warning disable CS0649 // Partes não entram no Player nesta bancada.
using UnityEngine;
using CombineInstance = Banco.Fonte;
using Transform = Banco.Raiz;
using Material = Banco.Tinta;
using Mesh = Banco.Malha;
using Visual = System.Object;
using ReflectionProbeUsage = int;
using LightProbeUsage = int;

internal sealed class {nome}
{{
    private const int MaxFontesPorParte = 96;
    private readonly List<Parte> partes = new();
    private object grade;
    private void Invalidar() => grade = null;
{corpo}
    internal void Limpar() => partes.Clear();
    internal int Quantidade => partes.Count;
    internal Resultado Obter(int i)
    {{
        var p = partes[i];
        return new(p.Centro, p.Raio, p.Material, p.RecebeSombras, p.Reflexos, p.Luz,
            p.Fontes, p.IndiceLongo, p.BytesEstimados, p.Pai, p.Limiar);
    }}
}}
"""


def rodovia():
    cidade = (GAME / "CostaCity.cs").read_text(encoding="utf-8")
    santa_luz = (GAME / "CostaCity.SantaLuz.cs").read_text(encoding="utf-8")
    campos = {
        "HighwayX": cidade, "HighwayStart": cidade, "HighwayEnd": cidade,
        "LinenSign": cidade, "NeonGold": cidade, "Zinco": santa_luz, "Marinho": santa_luz,
    }
    definicoes = "\n".join(re.search(r"^ *[^\n;]+\b" + nome + r" = [^\n;]+;",
                                     fonte, re.M).group(0) for nome, fonte in campos.items())
    # Só a classe e os dados; referências de cena após o vetor não pertencem ao coletor.
    distritos = trecho(cidade, "        internal sealed class District", "        };") + "        };"
    vias = (GAME / "CostaCity.Rodovia.cs").read_text(encoding="utf-8").replace(
        "namespace CostaLivre", "namespace Banco").replace(
        "private IEnumerable<float> MontarPistas", "internal IEnumerable<float> MontarPistas")
    return "using CostaLivre;\n" + vias + f"""
namespace Banco
{{
    internal sealed partial class CostaCity(bool leve)
    {{
        internal readonly Arte art = new();
        private bool RuaLeve => leve;
{definicoes}
{distritos}
    }}
    internal sealed class CostaWorldBuildSlice
    {{
        internal bool Exhausted => false;
        internal void BeginFrame() {{ }}
    }}
}}
"""


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--antes", default=BASE, help="Revisão Git anterior à otimização, presente localmente")
    cli.add_argument("--refs", type=Path, default=os.environ.get("UNITY_MANAGED_DIR"),
                     help="Pasta com UnityEngine.CoreModule.dll (ou UNITY_MANAGED_DIR)")
    cli.add_argument("--dotnet", default=os.environ.get("DOTNET", "dotnet"), help="Comando do .NET SDK")
    cfg = cli.parse_args()
    if not cfg.refs or not (cfg.refs / "UnityEngine.CoreModule.dll").is_file():
        cli.error("Indique a pasta da Unity com --refs ou UNITY_MANAGED_DIR.")
    refs = str(cfg.refs.resolve())
    versao = subprocess.run(
        ["git", "rev-parse", "--verify", "--end-of-options", cfg.antes + "^{commit}"],
        cwd=ROOT, capture_output=True, text=True, check=False)
    if versao.returncode != 0:
        cli.error("A revisão anterior não existe neste clone. Use um clone com histórico ou indique --antes.")
    base = subprocess.check_output(["git", "show", versao.stdout.strip() + ":" + SOURCE.relative_to(ROOT).as_posix()],
                                   cwd=ROOT, encoding="utf-8")
    atual = SOURCE.read_text(encoding="utf-8")
    with tempfile.TemporaryDirectory(prefix="costa-registro-ab-") as pasta:
        temporario = Path(pasta)
        (temporario / "Antes.cs").write_text(registro(base, "Antes"), encoding="utf-8")
        (temporario / "Depois.cs").write_text(registro(atual, "Depois"), encoding="utf-8")
        (temporario / "Rodovia.cs").write_text(rodovia(), encoding="utf-8")
        shutil.copyfile(GAME / "CostaOrlaPorto.cs", temporario / "CostaOrlaPorto.cs")
        for arquivo in ("Program.cs", "Bancada.cs", "RegistroExteriorAB.csproj", "NuGet.Config"):
            shutil.copyfile(TOOL / arquivo, temporario / arquivo)
        subprocess.run([cfg.dotnet, "run", "--project", str(temporario / "RegistroExteriorAB.csproj"),
                        "-c", "Release", "-p:UseSharedCompilation=false", "-p:UnityManagedDir=" + refs],
                       cwd=ROOT, env={**os.environ, "DOTNET_TieredCompilation": "0"}, check=True)


if __name__ == "__main__":
    main()
