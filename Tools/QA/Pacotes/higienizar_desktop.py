#!/usr/bin/env python3
"""Retira somente sobras conhecidas da cópia desktop a ser distribuída."""
import argparse
from pathlib import Path
import shutil
import stat

from validar import conferir_pasta, desktop

DEBUG_UNITY = (
    "CostaLivre2_BackUpThisFolder_ButDontShipItWithYourGame",
    "CostaLivre2_BurstDebugInformation_DoNotShip",
    "Costa Livre 2_BackUpThisFolder_ButDontShipItWithYourGame",
    "Costa Livre 2_BurstDebugInformation_DoNotShip",
)
# Pastas genéricas só quando o conjunto denuncia um checkout Unity copiado.
PROJETO_UNITY = ("Assets", "Packages", "ProjectSettings")
AUXILIARES = ("Tools", "UserSettings", "Library", "Temp", "Obj", "Logs", ".github")
MARCADORES = ("Assets/Scenes/HarborRun.unity", "Packages/manifest.json", "ProjectSettings/ProjectVersion.txt")
DADOS = "CostaLivre2_Data"


def liberar_subpastas(pasta):
    # Só no staging. Backups de Unity gerados no contêiner podem sair sem
    # permissão de escrita para o UID do runner.
    pasta.chmod(pasta.stat().st_mode | stat.S_IWUSR)
    for item in pasta.rglob("*"):
        if item.is_dir():
            item.chmod(item.stat().st_mode | stat.S_IWUSR)


def limpar(pasta, plataforma):
    conferir_pasta(pasta)
    desktop(pasta, plataforma)
    removidos = []
    # Os dois nomes são gerados pelo Unity/Burst, junto ao executável.
    limpar_do = [(pasta, DEBUG_UNITY)]
    for local in (pasta, pasta / DADOS / "StreamingAssets"):
        if all((local / marcador).is_file() for marcador in MARCADORES):
            limpar_do.append((local, PROJETO_UNITY + AUXILIARES))
    for local, nomes in limpar_do:
        for nome in nomes:
            sobra = local / nome
            if not sobra.is_dir():
                continue
            tamanho = sum(a.stat().st_size for a in sobra.rglob("*") if a.is_file())
            original = local.stat().st_mode
            try:
                local.chmod(original | stat.S_IWUSR)
                liberar_subpastas(sobra)
                shutil.rmtree(sobra)
            finally:
                local.chmod(stat.S_IMODE(original))
            removidos.append((sobra.relative_to(pasta).as_posix(), tamanho))
    desktop(pasta, plataforma)
    return removidos


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("plataforma", choices=("Windows", "Linux"))
    parser.add_argument("staging", type=Path)
    args = parser.parse_args()
    try:
        removidos = limpar(args.staging, args.plataforma)
    except (OSError, ValueError) as exc:
        parser.exit(1, f"Higiene desktop: {exc}\n")
    for caminho, tamanho in removidos:
        print(f"Removido do staging: {caminho} ({tamanho} bytes)")
    print(f"Higiene desktop: {len(removidos)} pastas reconhecidas; {sum(n for _, n in removidos)} bytes removidos.")


if __name__ == "__main__":
    main()
