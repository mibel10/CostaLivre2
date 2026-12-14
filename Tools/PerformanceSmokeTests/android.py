#!/usr/bin/env python3
"""Build local opt-in e coleta do APK isolado. Nunca instala, apaga dados ou aciona CI."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess as sp
import sys
import time
import uuid

RAIZ = Path(__file__).resolve().parents[2]
PREFIXO = "com.costalivre2.ensaio.r"
CICLOS = (1, 3, 20, 40)


def pacote(revisao):
    if not re.fullmatch("[a-f0-9]{40}", revisao):
        raise ValueError("Informe o SHA Git completo com 40 dígitos hexadecimais minúsculos.")
    return PREFIXO + revisao


def executar(*args, conferir=True, **opcoes):
    r = sp.run(args, cwd=RAIZ, encoding="utf-8", errors="replace", capture_output=True,
               timeout=45, **opcoes)
    if conferir and r.returncode:
        raise ValueError((r.stderr or r.stdout).strip() or "Comando recusado.")
    return r.stdout.strip() if r.returncode == 0 else ""


def build(unity):
    if executar("git", "status", "--porcelain", "--", "Assets", "Packages", "ProjectSettings",
                "Tools/PerformanceSmokeTests"):
        raise ValueError("Use um checkout limpo da revisão a medir.")
    revisao = executar("git", "rev-parse", "--verify", "HEAD")
    identificador = pacote(revisao)
    destino = RAIZ / "Builds" / "Ensaio" / f"Costa-{revisao}.apk"
    if destino.exists():
        raise ValueError(f"O APK já existe; preserve-o antes de gerar outro: {destino}")
    ambiente = dict(os.environ, COSTA_ENSAIO_REVISAO=revisao)
    sp.run([str(unity.resolve(strict=True)), "-batchmode", "-quit", "-projectPath", str(RAIZ),
            "-buildTarget", "Android", "-executeMethod", "CostaLivre.Editor.CostaPlatformBuild.AndroidPercurso",
            "-logFile", "-"], cwd=RAIZ, env=ambiente, check=True)
    if not destino.is_file() or not destino.stat().st_size:
        raise ValueError("A Unity não gerou o APK esperado.")
    if executar("git", "diff", "HEAD", "--name-only", "--", "ProjectSettings/ProjectSettings.asset"):
        raise ValueError("PlayerSettings mudou na geração. Revise o arquivo e não use o APK antes da conferência.")
    print(f"APK: {destino}\nPacote: {identificador}\nSHA: {revisao}")


def capturar(revisao, ciclos, saida, adb="adb"):
    identificador = pacote(revisao)
    if ciclos not in CICLOS:
        raise ValueError("Duração de ensaio inválida.")
    serial = executar(adb, "get-serialno")
    if not serial or serial == "unknown":
        raise ValueError("Conecte um único aparelho autorizado via ADB.")
    # Vincule toda a coleta ao mesmo transporte. Não escreva o serial nos relatórios.
    def dispositivo(*args, **opcoes):
        return executar(adb, "-s", serial, *args, **opcoes)

    def shell(*args, **opcoes):
        return dispositivo("shell", *args, **opcoes)

    if any(shell("getprop", chave) == "1" for chave in ("ro.kernel.qemu", "ro.boot.qemu")):
        raise ValueError("Emulador detectado; o ensaio exige aparelho.")
    if not shell("pm", "path", identificador).startswith("package:"):
        raise ValueError("Instale manualmente o APK de ensaio dessa revisão no aparelho de teste.")
    if shell("pidof", identificador, conferir=False):
        raise ValueError("Feche o APK de ensaio antes de começar. Nenhum processo foi encerrado.")

    ensaio = uuid.uuid4().hex
    local = saida.resolve() / ensaio
    local.mkdir(parents=True, exist_ok=False)
    remoto = f"/sdcard/Android/data/{identificador}/files/Benchmarks/{ensaio}"
    metadata = dict(ensaio=ensaio, ciclos=ciclos, revisao=revisao,
                    aparelho=hashlib.sha256(("costa-ensaio-v1:" + serial).encode()).hexdigest()[:16])
    (local / "coleta.json").write_text(json.dumps(metadata, indent=2), encoding="utf-8")
    print(f"Coleta: {local}\nEm caso de perda do ADB, preserve a pasta de ensaio: {remoto}", flush=True)
    inicial = shell("am", "start", "-W", "-a", "android.intent.action.MAIN", "-c",
                    "android.intent.category.LAUNCHER", "-p", identificador, "--es", "costa_ensaio",
                    ensaio, "--ei", "costa_ciclos", str(ciclos))
    if "Error" in inicial or "Warning" in inicial:
        raise ValueError(f"Falha ao iniciar uma sessão nova: {inicial}")
    # Nunca instale, faça force-stop, conceda permissões ou limpe um pacote.
    limite = time.monotonic() + 360 + ciclos * 3 * 95
    fim = ""
    ausente = 0
    while time.monotonic() < limite:
        time.sleep(10)
        fim = shell("cat", remoto + "/fim.txt", conferir=False)
        if fim:
            break
        ausente = 0 if shell("pidof", identificador, conferir=False) else ausente + 1
        if ausente >= 2:
            break
    # Pull só do subdiretório aleatório desta execução, mesmo após uma interrupção.
    dispositivo("pull", remoto, str(local / "janelas"))
    if fim != "completo":
        raise ValueError(f"Coleta parcial, não comparar: {fim or 'sem marcador de conclusão'}.")
    print(f'Coleta concluída. Valide: python3 "Tools/PerformanceSmokeTests/relatorio_android.py" "{local}"')
    return local


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    cmds = parser.add_subparsers(dest="acao", required=True)
    gerar = cmds.add_parser("build", help="Gera apenas o APK local de ensaio, sem instalá-lo.")
    gerar.add_argument("--unity", type=Path, required=True, help="Executável do Editor Unity do projeto.")
    ler = cmds.add_parser("capturar", help="Abre o APK instalado e copia as medições via ADB.")
    ler.add_argument("revisao", help="SHA de 40 dígitos impresso ao gerar o APK.")
    ler.add_argument("--ciclos", type=int, choices=CICLOS, default=1)
    ler.add_argument("--saida", type=Path, default=RAIZ / "Builds" / "Ensaios")
    ler.add_argument("--adb", default="adb")
    args = parser.parse_args()
    try:
        if args.acao == "build":
            build(args.unity)
        else:
            capturar(args.revisao, args.ciclos, args.saida, args.adb)
    except (OSError, ValueError, sp.SubprocessError) as erro:
        print(f"Interrompido: {erro}", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
