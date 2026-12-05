"""Extrai um recorte útil de falhas da Unity, sem copiar licenças/senhas/dumps."""

import os
import re
import shutil
from collections import deque
from datetime import datetime, timezone
from pathlib import Path

SINAIS = re.compile(
    r"Costa UWP|Native extension for UWP|error\s+CS\d+|error (?:C\d+|MSB\d+)|"
    r"Exception|timed? ?out|cancel[l]?ed|out of memory|bad_alloc|no space|disk space|"
    r"Crash!!!|dbghelp\.dll|was killed|SIGKILL|Gradle build failed|BUILD FAILED|"
    r"Shader.{0,40}(compil|variant)|(?:convert|compil).{0,20}\bIL2CPP|"
    r"JDK:|Android NDK:|Android SDK:|Build (?:completed|failed|result)|ExitCode:",
    re.I,
)
SENSIVEL = re.compile(
    r"license|licen[cç]a|credential|credencia|password|senha|secret|"
    r"token|bearer|keystore|keyalias|entitlement|serial|authorization|cookie",
    re.I,
)

MAX_BYTES = 24 * 1024 * 1024


def extrair(arquivo):
    linhas = deque(maxlen=700)
    with arquivo.open("rb") as aberto:
        aberto.seek(max(0, arquivo.stat().st_size - MAX_BYTES))
        for raw in aberto:
            linha = raw.decode("utf-8", errors="replace").strip()
            # O log bruto e os dumps nunca entram no artefato.
            if SINAIS.search(linha) and not SENSIVEL.search(linha):
                linha = re.sub(r"https?://\S+", "[URL omitida]", linha)
                linhas.append(linha[:700])
    return linhas


def main():
    destino = Path("Library/CostaCI")
    destino.mkdir(parents=True, exist_ok=True)
    arquivos = [
        Path("build.log"),
        Path("Builds/WSAPlayer/build.log"),
        Path("Builds/UWP/build.log"),
        destino / "Editor.log",
    ]
    arquivos += sorted(Path("Logs").glob("AssetImportWorker*.log"))[:8]
    arquivos += sorted((destino / "Crashes").glob("*/Editor.log"))[:5]
    arquivos += sorted((destino / "Crashes").glob("*/error.log"))[:5]
    with (destino / "BuildDiagnostics.txt").open("w", encoding="utf-8") as saida:
        print(f"UTC: {datetime.now(timezone.utc).isoformat()}", file=saida)
        print(f"Plataforma: {os.getenv('COSTA_CI_PLATFORM', 'não informada')}", file=saida)
        print(f"Cache exato restaurado: {os.getenv('COSTA_CI_CACHE_HIT') or 'não'}", file=saida)
        print(f"Espaço livre após falha: {shutil.disk_usage(Path.cwd()).free // 2**20} MiB", file=saida)
        for nome in ("runner-before.txt", "android-toolchain.txt", "uwp-toolchain.txt"):
            caminho = destino / nome
            if caminho.is_file():
                with caminho.open(encoding="utf-8-sig", errors="replace") as aberto:
                    linhas = aberto.read(32_768).splitlines()
                print(f"\n--- {nome} ---", file=saida)
                for linha in linhas:
                    if not SENSIVEL.search(linha):
                        print(re.sub(r"https?://\S+", "[URL omitida]", linha[:700]), file=saida)
        encontrados = False
        for caminho in arquivos:
            if not caminho.is_file() or caminho.is_symlink():
                continue
            encontrados = True
            print(f"\n--- {caminho.as_posix()} (trechos selecionados) ---", file=saida)
            try:
                print("\n".join(extrair(caminho)) or "Sem mensagem relevante no trecho analisado.", file=saida)
            except OSError:
                print("Arquivo inacessível após a interrupção.", file=saida)
        if not encontrados:
            print("O runner não reteve Editor.log. Confira a anotação e as etapas do job.", file=saida)


if __name__ == "__main__":
    main()
