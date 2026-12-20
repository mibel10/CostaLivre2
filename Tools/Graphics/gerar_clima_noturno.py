"""Atlas de dados original de chuva, reproduzível sem dependências (Python 3)."""
import math
from pathlib import Path
import random
import struct
import zlib

TAMANHO = 256
PORTA = Path(__file__).resolve().parents[2] / "Assets/HarborPrototype/Resources/Harbor"


def gerar():
    n = TAMANHO
    gotas = [0.] * (n*n)
    aros = [0.] * (n*n)
    rng = random.Random(93721)
    for _ in range(134):
        cx, cy = rng.randrange(n), rng.randrange(n)
        rx, ry = rng.uniform(1.1, 3.45), rng.uniform(2.1, 8.8)
        peso = rng.uniform(.38, .92)
        for y in range(-math.ceil(ry), math.ceil(ry)+1):
            for x in range(-math.ceil(rx), math.ceil(rx)+1):
                d = math.hypot((x - y*.09)/rx, y/ry)
                i = ((cy+y)%n)*n + (cx+x)%n
                if d < 1:
                    gotas[i] = max(gotas[i], peso * min(1, (1-d)*5))
                    halo = max(0, 1-abs(d-.69)*5)
                    aros[i] = max(aros[i], peso * halo * (.34 + .5*max(0, y/ry-x/rx)))
    out = bytearray()
    for y in range(n):
        out.append(0)
        v = y/n * math.tau
        for x in range(n):
            u = x/n * math.tau
            i = y*n+x
            lama = .5 + .17*math.cos(2*u+math.sin(3*v)) + .14*math.sin(3*v-2*u) + .09*math.cos(7*u+5*v)
            grao = .5 + .19*math.sin(17*u+13*v) + .18*math.cos(21*v-u) + .09*math.sin(29*u-19*v)
            out.extend(round(255 * max(0, min(1, t))) for t in (lama, grao, aros[i], gotas[i]))
    def chunk(tipo, dados):
        return struct.pack(">I", len(dados)) + tipo + dados + struct.pack(">I", zlib.crc32(tipo+dados))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", n, n, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(out, 9)) + chunk(b"IEND", b""))


if __name__ == "__main__":
    (PORTA / "CostaAguaDetalhes.png").write_bytes(gerar())
