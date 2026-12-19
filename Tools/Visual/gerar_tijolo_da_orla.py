#!/usr/bin/env python3
"""Originais do CL2: albedo sRGB, normal tangente e máscara URP R/G/A.
A célula de 96 × 32 cm tem 16 tijolos em quatro fiadas. Sem fontes externas.
"""
from argparse import ArgumentParser
from math import sqrt
from pathlib import Path
from struct import pack
from zlib import compress, crc32

SIZE = 128
TARGET = Path(__file__).resolve().parents[2] / "Assets/HarborPrototype/Resources/Harbor"


def saturar(n):
    return max(0., min(1., n))


def ruido(x, y):
    n = ((x + 7919) * 374761393 + (y + 1433) * 668265263) & 0xffffffff
    n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff
    return ((n ^ (n >> 16)) & 65535) / 65535.


def grao(x, y, escala):
    px, py = x // escala, y // escala
    u, v = (x % escala) / escala, (y % escala) / escala
    u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v)
    total = SIZE // escala
    return sum(ruido((px + i) % total, (py + j) % total) *
               (u if i else 1-u) * (v if j else 1-v)
               for i in range(2) for j in range(2))


def superficie(x, y):
    x, y = x % SIZE, y % SIZE
    fiada = y // 32
    fase = (x + (fiada % 2) * 16) % SIZE
    lote = ruido(fase // 32, fiada)
    u, v = (fase % 32 + .5) / 32, (y % 32 + .5) / 32
    n = grao(x, y, 8) - .5
    # Juntas e quinas arredondadas. A distribuição das juntas se repete
    # na borda da textura, mas grão e cor dão identidade a cada bloco.
    d = min(u, 1-u, min(v, 1-v) * .46) + .018 * n
    barro = saturar((d - .031) / .075)
    barro = barro * barro * (3 - 2 * barro)
    poro = ruido(x, y) - .5
    relevo = .76 * barro + .115 * n + .055 * poro
    argamassa = (147, 135, 116)
    tinta = (155 + 44*lote, 77 + 32*lote, 51 + 22*lote)
    cor = tuple(round(a + (b-a)*barro + 18*n + 10*poro) for a, b in zip(argamassa, tinta))
    oclusao = round(210 + 41*barro + n*7)
    brilho = round(46 + 52*barro + 25*lote*barro + 12*n)
    return relevo, cor, (0, oclusao, 0, brilho)


def png(pixels, channels):
    def chunk(tag, data):
        return pack(">I", len(data)) + tag + data + pack(">I", crc32(tag + data))
    stride = SIZE * channels
    rows = b"".join(b"\x00" + pixels[i:i+stride] for i in range(0, len(pixels), stride))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", pack(">IIBBBBB", SIZE, SIZE, 8,
            6 if channels == 4 else 2, 0, 0, 0)) + chunk(b"IDAT", compress(rows, 9)) + chunk(b"IEND", b""))


def gerar():
    amostras = [superficie(x, y) for y in range(SIZE) for x in range(SIZE)]

    def h(x, y):
        return amostras[(y % SIZE) * SIZE + (x % SIZE)][0]

    cor, normal, mascara = bytearray(), bytearray(), bytearray()
    for y in range(SIZE):
        for x in range(SIZE):
            _, rgb, rgba = amostras[y * SIZE + x]
            cor.extend(rgb)
            mascara.extend(rgba)
            nx = (h(x-1, y) - h(x+1, y)) * .56
            # As linhas PNG crescem para baixo; o V da malha cresce para cima.
            ny = (h(x, y+1) - h(x, y-1)) * 1.68
            compr = sqrt(nx*nx + ny*ny + 1)
            normal.extend(round(127.5 * (1. + k / compr)) for k in (nx, ny, 1.))
    return {f"TijoloDaOrla{nome}.png": png(dados, canais) for nome, dados, canais in
            (("Color", cor, 3), ("Normal", normal, 3), ("Response", mascara, 4))}


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("--verificar", action="store_true")
    args = parser.parse_args()
    for nome, dados in gerar().items():
        alvo = TARGET / nome
        if args.verificar:
            if alvo.read_bytes() != dados:
                raise SystemExit(f"Textura divergente: {nome}")
        else:
            alvo.write_bytes(dados)
        print(nome, len(dados))
