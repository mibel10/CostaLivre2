#!/usr/bin/env python3
"""Valida os mapas originais e cria o ZIP opcional, fora de Assets."""
from __future__ import annotations

import argparse
import hashlib
import io
from pathlib import Path
import sys
from zipfile import ZIP_STORED, ZipFile, ZipInfo

from PIL import Image

IDS = (
    "carro_borracha", "carro_couro", "carro_pintura",
    "garagem_metal", "garagem_piso", "orla_asfalto", "orla_calcada", "orla_fachada",
)
MODES = {"albedo": "RGB", "normal": "RGB", "mask": "RGBA"}
VERSION = b"cl2-hd-v1\n"
SIZE = (2048, 2048)
MAX_FILE = 24 * 1024**2
MAX_PACK = 320 * 1024**2
ROOT = "CL2-HD/"
INSTRUCTIONS = """COSTA LIVRE 2 • PACOTE HD OPCIONAL
Extraia a pasta CL2-HD ao lado do executável do jogo para Windows ou Linux.
Use uma build com suporte ao Pacote HD; a #111 ainda não tem esse suporte.
Ative Pacote HD nos ajustes gráficos. O pacote não modifica os saves.
Para remover, desative a opção e apague a pasta CL2-HD com o jogo fechado.
""".encode("utf-8")


def validar_mapa(path: Path, tipo: str) -> bytes:
    if path.is_symlink() or not path.is_file() or not 0 < path.stat().st_size <= MAX_FILE:
        raise ValueError(f"Arquivo ausente ou excessivo: {path.name}")
    dados = path.read_bytes()
    try:
        with Image.open(io.BytesIO(dados)) as mapa:
            if (mapa.format != "PNG" or mapa.size != SIZE or mapa.mode != MODES[tipo]
                    or mapa.n_frames != 1 or dados[24:26] != bytes((8, 6 if tipo == "mask" else 2))):
                raise ValueError("esperado PNG 2K estático RGB/RGBA de 8 bits")
            mapa.verify()
        with Image.open(io.BytesIO(dados)) as mapa:
            mapa.load()
    except (OSError, ValueError, SyntaxError) as exc:
        raise ValueError(f"{path.name}: {exc}") from exc
    return dados


def empacotar(texturas: Path, destino: Path) -> tuple[int, str]:
    destino = destino.resolve()
    destino.parent.mkdir(parents=True, exist_ok=True)
    nomes = {f"{id_}_{tipo}.png": tipo for id_ in IDS for tipo in MODES}
    existentes = {p.name for p in texturas.iterdir() if p.suffix.lower() == ".png"}
    if existentes != nomes.keys():
        raise ValueError(f"Mapas ausentes: {sorted(nomes.keys() - existentes)}; extras: {sorted(existentes - nomes.keys())}")
    if sum((texturas / x).stat().st_size for x in nomes) > MAX_PACK:
        raise ValueError("Limite total do pacote excedido")
    parcial = destino.with_suffix(destino.suffix + ".partial")
    try:
        with ZipFile(parcial, "w", compression=ZIP_STORED) as zip_:
            def gravar(nome, dados):
                entrada = ZipInfo(nome)
                entrada.create_system = 3
                entrada.external_attr = 0o100644 << 16
                zip_.writestr(entrada, dados)

            gravar("LEIA-ME.txt", INSTRUCTIONS)
            gravar(ROOT + "manifest.txt", VERSION)
            for nome, tipo in sorted(nomes.items()):
                gravar(ROOT + "textures/" + nome, validar_mapa(texturas / nome, tipo))
        with ZipFile(parcial) as zip_:
            invalido = zip_.testzip()
            if invalido:
                raise ValueError("CRC inválido: " + invalido)
        parcial.replace(destino)
    finally:
        parcial.unlink(missing_ok=True)
    with destino.open("rb") as arquivo:
        sha = hashlib.file_digest(arquivo, "sha256").hexdigest()
    return len(nomes), sha


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("texturas", type=Path)
    parser.add_argument("destino", type=Path)
    args = parser.parse_args()
    try:
        quantidade, hash_ = empacotar(args.texturas, args.destino)
    except (ValueError, OSError) as exc:
        sys.exit(str(exc))
    print(f"{quantidade} mapas, {args.destino.stat().st_size:,} bytes, SHA-256 {hash_}")
