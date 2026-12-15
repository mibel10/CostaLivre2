#!/usr/bin/env python3
"""Gera a resposta escalar do rebote de teto em ladrilho, em espaço linear.

Sem dependências. Usada pelos dois canais do piso; cor, posição e interruptor
são da luminária original. Não é um lightmap de oclusão/visibilidade de malha.
"""
from pathlib import Path
import math
import struct
import sys
import zlib


def imagem():
    lado = 64
    linhas = bytearray()
    for y in range(lado):
        linhas.append(0)
        for x in range(lado):
            r = math.hypot((2 * x + 1) / lado - 1, (2 * y + 1) / lado - 1)
            # Irradiância difusa de uma posição elevada: cosseno / distância^2.
            fisica = (1.0 + 2.35 * r * r) ** -1.5
            queda = min(1.0, max(0.0, (1 - r) / 0.50))
            linhas.append(round(255 * fisica * queda * queda * (3 - 2 * queda)))

    def bloco(tipo, dados):
        return struct.pack(">I", len(dados)) + tipo + dados + struct.pack(">I", zlib.crc32(tipo + dados))

    return (b"\x89PNG\r\n\x1a\n" +
            bloco(b"IHDR", struct.pack(">IIBBBBB", lado, lado, 8, 0, 0, 0, 0)) +
            bloco(b"IDAT", zlib.compress(linhas, level=9)) + bloco(b"IEND", b""))


destino = (Path(__file__).resolve().parents[2] /
           "Assets/HarborPrototype/Resources/Harbor/LuzDoPisoAssada.png")
dados = imagem()
if "--check" in sys.argv:
    assert destino.read_bytes() == dados, "O recurso deve ser a resposta assada correspondente."
    assert len(dados) < 4096
    print(f"Resposta assada de luminária: 64×64 px, {len(dados)} B, reprodução idêntica.")
else:
    destino.write_bytes(dados)
