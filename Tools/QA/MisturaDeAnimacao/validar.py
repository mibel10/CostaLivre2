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
ANTES_DO_CACHE = "670a1d3a05155fed3b6b9a226728c463699e949f"
ANTES_DAS_TRILHAS = "f0eaa2545870fe424be2d11f132ec2df08c37483"


def ler(revisao):
    return subprocess.check_output(["git", "show", revisao + ":" + SOURCE], cwd=ROOT, encoding="utf-8")


def trecho(s):
    start = s.index("int requested = (int)motion;")
    return s[start:s.index("bool emPassada = IsGait(activeMotion);", start)]


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--base")
    modo = cli.add_mutually_exclusive_group()
    modo.add_argument("--trocas", action="store_true", help="Apenas regressão de passadas. Dispensa o histórico git.")
    modo.add_argument("--trilhas", action="store_true", help="Compara pesos e validações na troca de trilhas.")
    args = cli.parse_args()
    base = args.base or (ANTES_DAS_TRILHAS if args.trilhas else ANTES_DO_CACHE)
    before = None if args.trocas else ler(base)
    after = (ROOT / SOURCE).read_text(encoding="utf-8")
    # O restante da amostra, incluindo Evaluate e a camada de pose procedural,
    # tem de permanecer byte a byte fora o cache do mesmo valor de duração para este teste de equivalência de trilhas.
    limite = "bool emPassada = IsGait(activeMotion);"
    def avaliacao(source):
        return source.split(limite, 1)[1].split("private void PrepareRollTrack()", 1)[0]

    cauda = before and avaliacao(before)
    if before and not args.trilhas:
        cauda = cauda.replace("clips[requested].length", "duracoesDosClipes[requested]")
    if before and cauda != avaliacao(after):
        # O lote da cambalhota mudou a pose APÓS Evaluate. Só aceitar a
        # transição histórica entre as duas revisões fixas e sem outro diff.
        historico = not args.trilhas and base == ANTES_DO_CACHE
        def ate_o_peso(s):
            fim = "float rollWeight = mixer.GetInputWeight((int)Motion.Roll);"
            return s[:s.index(fim) + len(fim)]
        if (not historico or avaliacao(ler(ANTES_DAS_TRILHAS)) != avaliacao(after)
                or ate_o_peso(cauda) != ate_o_peso(avaliacao(after))):
            raise SystemExit("O trecho de avaliação da pose também mudou: reavalie o alcance da bancada.")
        # O tempo de entrada do rolamento foi reduzido depois do cache.
        # Comparar o mesmo ritmo em ambas as versões, sem tocar no laço.
        tempo = "blendDuration = motion == Motion.Roll ? "
        if before.count(tempo + ".055f") != 1 or after.count(tempo + ".029f") != 1:
            raise SystemExit("Nova mudança no tempo de entrada: reveja a comparação histórica.")
        before = before.replace(tempo + ".055f", tempo + ".029f")
        print("Cache histórico: trilhas com entrada do rolamento em 29 ms nos dois lados;"
              " a pose posterior à avaliação mudou.", flush=True)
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
        flags = []
        if args.trocas:
            flags.append("-p:DefineConstants=SO_TROCAS")
        elif args.trilhas:
            flags.append("-p:DefineConstants=TRILHAS")
        subprocess.run([os.environ.get("DOTNET", "dotnet"), "run", "-c", "Release", *flags], cwd=td, check=True)


if __name__ == "__main__":
    main()
