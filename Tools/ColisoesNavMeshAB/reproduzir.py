#!/usr/bin/env python3
"""Teste A/B da coleta de fontes da navegação. Sem iniciar o Player."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

TOOL = Path(__file__).resolve().parent
ROOT = TOOL.parents[1]
FONTE = "Assets/HarborPrototype/HarborBlockout.cs"
BASE = "bd105d0cd2fe21cd0989280e41725cbf0969cd61"


def trecho(texto, inicio, fim):
    a = texto.index(inicio)
    return texto[a:texto.index(fim, a)]


def bancada(texto, nome):
    captura = trecho(texto, "        internal IEnumerable<float> PrepararColisoes", "        internal AsyncOperation BuildNavigation")
    adicionar = trecho(texto, "        internal void AddNavigationBox", "        internal void ReleaseNavigationSources")
    return f"""using Banco;
using UnityEngine;
using UnityEngine.AI;
using Physics = Banco.Fisica;
using Transform = Banco.Pose;
using Matrix4x4 = Banco.Matrizes;

internal sealed class {nome}(List<Caixa> caixas, List<NavMeshBuildSource> anteriores)
{{
    private List<Caixa> volumesFixos = caixas;
    private readonly List<NavMeshBuildSource> walkableGeometry = anteriores;
{captura}
{adicionar}
    internal List<NavMeshBuildSource> Fontes => walkableGeometry;
    internal bool Encerrada => volumesFixos == null;
}}
"""


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--antes", default=BASE, help="Revisão Git anterior disponível localmente")
    cli.add_argument("--refs", type=Path, default=os.environ.get("UNITY_MANAGED_DIR"))
    cli.add_argument("--dotnet", default=os.environ.get("DOTNET", "dotnet"))
    cfg = cli.parse_args()
    if not cfg.refs or not all((cfg.refs / dll).is_file() for dll in
                               ("UnityEngine.CoreModule.dll", "UnityEngine.AIModule.dll")):
        cli.error("Indique as referências da Unity com --refs ou UNITY_MANAGED_DIR.")
    base = subprocess.run(["git", "rev-parse", "--verify", "--end-of-options", cfg.antes + "^{commit}"],
                          cwd=ROOT, text=True, capture_output=True, check=False)
    if base.returncode != 0:
        cli.error("Revisão anterior ausente neste clone. Use histórico completo ou indique --antes.")
    antes = subprocess.check_output(["git", "show", base.stdout.strip() + ":" + FONTE], cwd=ROOT, encoding="utf-8")
    atual = (ROOT / FONTE).read_text(encoding="utf-8")
    with tempfile.TemporaryDirectory(prefix="costa-colisoes-ab-") as pasta:
        destino = Path(pasta)
        for nome, texto in (("Antes", antes), ("Depois", atual)):
            (destino / (nome + ".cs")).write_text(bancada(texto, nome), encoding="utf-8")
        for arquivo in ("Program.cs", "ColisoesNavMeshAB.csproj", "NuGet.Config"):
            shutil.copyfile(TOOL / arquivo, destino / arquivo)
        subprocess.run([cfg.dotnet, "run", "--project", str(destino / "ColisoesNavMeshAB.csproj"),
                        "-c", "Release", "-p:UseSharedCompilation=false", "-p:UnityManagedDir=" + str(cfg.refs.resolve())],
                       cwd=ROOT, env={**os.environ, "DOTNET_TieredCompilation": "0"}, check=True)


if __name__ == "__main__":
    main()
