"""Compara pixels de PNGs do mesmo quadro em builds A/B.
Uso: python3 validar_frames.py base.png candidato.png
Requer Pillow apenas nesta ferramenta, nunca no jogo.
"""
from argparse import ArgumentParser
from pathlib import Path
import json

try:
    from PIL import Image, ImageChops
except ModuleNotFoundError as erro:
    if erro.name != "PIL":
        raise
    Image = ImageChops = None


def quadro(caminho):
    if Image is None:
        raise ValueError("instale Pillow para comparar as capturas")
    with Image.open(caminho) as img:
        if img.format != "PNG" or getattr(img, "n_frames", 1) != 1 or img.mode not in ("RGB", "RGBA"):
            raise ValueError("compare PNGs RGB/RGBA de 8 bits, sem animação")
        cor = tuple(img.info.get(k) for k in ("icc_profile", "srgb", "gamma", "chromaticity"))
        return img.convert("RGBA"), cor


def comparar(base, candidato):
    a, cor_a = quadro(base)
    b, cor_b = quadro(candidato)
    if a.size != b.size:
        raise ValueError(f"resoluções diferentes: {a.size} e {b.size}")
    if cor_a != cor_b:
        raise ValueError("perfil, gama ou espaço de cor diferentes nas capturas")
    dif = ImageChops.difference(a, b)
    histogramas = [c.histogram() for c in dif.split()]
    mascara = dif.getchannel(0)
    for i in (1, 2, 3):
        mascara = ImageChops.lighter(mascara, dif.getchannel(i))
    largura, altura = a.size
    diferentes = largura * altura - mascara.histogram()[0]
    return {
        "largura": largura,
        "altura": altura,
        "iguais": diferentes == 0,
        "pixelsDiferentes": diferentes,
        "erroMaximoPorCanalRGBA": [
            max((i for i, quantidade in enumerate(h) if quantidade), default=0)
            for h in histogramas
        ],
        "regiaoDiferenteXYXY": mascara.getbbox(),
    }


def main():
    p = ArgumentParser(description=__doc__)
    p.add_argument("base", type=Path)
    p.add_argument("candidato", type=Path)
    args = p.parse_args()
    try:
        saida = comparar(args.base, args.candidato)
    except (ValueError, OSError) as erro:
        p.error(str(erro))
    print(json.dumps(saida, ensure_ascii=False))
    return 0 if saida["iguais"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
