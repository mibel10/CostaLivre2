#!/usr/bin/env python3
"""Rejeita GUIDs Unity inválidos ou repetidos antes de iniciar o Editor."""

import argparse
from pathlib import Path
import re

GUID = re.compile(r"^guid:[ \t]*([0-9a-fA-F]{32})[ \t]*$", re.MULTILINE)
CABECALHO = re.compile(r"^guid[ \t]*:", re.MULTILINE)


def verificar(raiz):
    vistos = {}
    erros = []
    arquivos = sorted(raiz.rglob("*.meta"))
    if not arquivos:
        erros.append(f"{raiz}: nenhum arquivo .meta encontrado.")
    for arquivo in arquivos:
        try:
            texto = arquivo.read_text(encoding="utf-8-sig")
        except (OSError, UnicodeError):
            erros.append(f"{arquivo}: metadado ilegível.")
            continue
        valido = GUID.findall(texto)
        if len(valido) != 1 or len(CABECALHO.findall(texto)) != 1:
            erros.append(f"{arquivo}: esperado um GUID de 32 dígitos hexadecimais.")
            continue
        chave = valido[0].lower()
        if chave in vistos:
            erros.append(f"{arquivo}: GUID duplicado com {vistos[chave]}.")
        else:
            vistos[chave] = arquivo
    return len(arquivos), erros


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("assets", type=Path)
    total, erros = verificar(p.parse_args().assets)
    if erros:
        for msg in erros:
            print(f"::error::{msg}")
        p.exit(1, f"Falha em {len(erros)} verificações .meta. Unity não foi iniciado.\n")
    print(f"{total} metadados verificados, todos com GUIDs válidos e únicos.")


if __name__ == "__main__":
    main()
