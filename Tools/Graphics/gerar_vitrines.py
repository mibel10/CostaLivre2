"""Gera o atlas original das lojas da rua; Pillow só é necessário para regenerar."""
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
ARQUIVO = ROOT / 'Assets/HarborPrototype/Resources/Harbor/CostaVitrines.png'
TAM = 128
ESCALA = 3


def loja(tipo):
    cores = [
        ('#45312b', '#965f37', '#c2854a', '#ffcc81', '#854f2c'),  # padaria
        ('#20363e', '#476976', '#557883', '#98e8f0', '#2a5360'),  # eletrônicos
        ('#36293f', '#725069', '#956c7a', '#f5a9c1', '#5b3b59'),  # galeria
    ]
    sombra, parede, piso, luz, movel = cores[tipo]
    fundo = Image.new('RGBA', (TAM*ESCALA, TAM*ESCALA), sombra)
    balcao = Image.new('RGBA', fundo.size)
    d = ImageDraw.Draw(fundo)
    b = ImageDraw.Draw(balcao)

    def caixa(desenho, coords, cor):
        desenho.rectangle(tuple(round(v*ESCALA) for v in coords), fill=cor)

    def pol(desenho, coords, cor):
        desenho.polygon([(round(x*ESCALA),round(y*ESCALA)) for x,y in coords],fill=cor)

    caixa(d, (0,12,128,108), parede)
    pol(d, [(0,128),(128,128),(113,103),(15,103)], piso)
    caixa(d, (5,18,10,103), sombra)
    caixa(d, (118,18,123,103), sombra)
    for y in (47,67,87):
        caixa(d, (18,y,109,y+5), sombra)
        caixa(d, (18,y,109,y+1), piso)
        for i,x in enumerate(range(22,104,10)):
            h = 5 + (i+y)%8
            if tipo == 0:
                d.ellipse((x*ESCALA,(y-h)*ESCALA,(x+8)*ESCALA,y*ESCALA), fill=(luz,piso,'#b77340')[i%3])
                caixa(d, (x+3,y-h+2,x+5,y-h+3), '#f4d5ab')
            else:
                caixa(d, (x,y-h,x+7,y-1), (luz,piso,movel)[i%3])
                caixa(d, (x+1,y-h+1,x+5,y-h+2), '#eadcc7')
    for x in (32,95):
        caixa(d, (x-2,0,x+2,16), sombra)
        pol(d, [(x-7,17),(x+7,17),(x+11,25),(x-11,25)], sombra)
        caixa(d, (x-9,25,x+9,27), luz)
    caixa(b, (20,88,102,112), movel)
    caixa(b, (20,88,102,91), luz)
    caixa(b, (23,97,99,108), piso)
    caixa(b, (25,101,97,102), movel)
    for x in (24,95):
        caixa(b, (x,111,x+4,120), sombra)
    if tipo == 0:
        caixa(b, (35,77,76,87), '#9b6b48')
        for x in (39,49,59,69):
            caixa(b, (x,79,x+5,85), '#f1c693')
    elif tipo == 1:
        caixa(b, (46,72,72,84), sombra)
        caixa(b, (49,74,69,82), luz)
        caixa(b, (56,84,61,87), sombra)
        caixa(b, (78,81,88,87), sombra)
    else:
        caixa(b, (38,70,65,87), sombra)
        caixa(b, (41,73,62,84), luz)
        pol(b, [(43,80),(51,75),(59,82),(45,83)], parede)
        caixa(b, (76,80,83,87), luz)
    integral = Image.alpha_composite(fundo, balcao)
    return [imagem.resize((120, 120), Image.Resampling.LANCZOS)
            for imagem in (integral, balcao, fundo)]


def atlas():
    img = Image.new('RGBA', (512, 512))
    for coluna in range(3):
        for linha, quadro in enumerate(loja(coluna)):
            x,y = coluna*TAM, linha*TAM
            img.paste(quadro,(x+4,y+4))
            # Extrusão da borda evita contaminação entre células nos mips.
            for origem, tamanho, destino in (
                ((0,0,1,120),(4,120),(x,y+4)), ((119,0,120,120),(4,120),(x+124,y+4)),
                ((0,0,120,1),(120,4),(x+4,y)), ((0,119,120,120),(120,4),(x+4,y+124)),
                ((0,0,1,1),(4,4),(x,y)), ((119,0,120,1),(4,4),(x+124,y)),
                ((0,119,1,120),(4,4),(x,y+124)), ((119,119,120,120),(4,4),(x+124,y+124))):
                img.paste(quadro.crop(origem).resize(tamanho, Image.Resampling.NEAREST),destino)
    return img


if __name__ == '__main__':
    atlas().save(ARQUIVO, optimize=True)
