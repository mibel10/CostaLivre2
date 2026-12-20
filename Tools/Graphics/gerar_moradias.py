"""Gera o atlas original de oito interiores usado nas fachadas de Costa Livre 2."""
from pathlib import Path
from PIL import Image, ImageDraw

ARQUIVO = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor/CostaMoradias.png'
TAMANHO = 64


def apartamento(tipo):
    escuro, parede, luz, cortina = (
        ((22,31,43), (66,93,123), (151,218,248), (75,97,126)),
        ((25,29,41), (78,83,126), (168,196,237), (92,91,135)),
        ((51,35,29), (139,100,66), (247,205,142), (131,91,59)),
        ((47,37,33), (154,109,77), (243,200,138), (138,110,86)),
        ((43,31,31), (117,84,72), (215,165,127), (148,93,82)),
        ((39,36,31), (137,119,88), (227,189,142), (168,133,92)),
        ((18,23,28), (77,83,84), (104,116,118), (86,100,107)),
        ((18,22,31), (74,76,94), (122,127,143), (99,99,119)),
    )[tipo]
    base = Image.new("RGBA", (120,120), (*parede,144))
    d = ImageDraw.Draw(base)
    def rect(x,y,xx,yy,cor,energia):
        d.rectangle((x,y,xx,yy),fill=(*cor,energia))
    rect(0,0,119,11,escuro,73)
    d.polygon([(0,120),(119,120),(119,98),(0,98)],fill=(*escuro,50))
    rect(0,93,119,99,escuro,63)
    # As mesmas cores chegam de dia com baixa energia e ganham pequenas
    # contribuições emissivas individuais pelo canal alpha à noite.
    if tipo < 2:
        for y in range(20,81):
            f = max(0.,1.-abs(y-56)/35.)
            cor = tuple(round(a+(b-a)*f*.22) for a,b in zip(parede,luz))
            rect(25,y,96,y,cor,round(120+64*f))
        x0=29 if tipo==0 else 52
        rect(x0-4,39,x0+45,75,escuro,36)
        rect(x0,42,x0+41,71,luz,250)
        rect(x0+3,45,x0+39,48,parede,180)
        rect(10,87,111,113,escuro,46)
        for x in (22+tipo*14,83+tipo*8):
            rect(x,81,x+17,98,escuro,32)
    elif tipo < 4:
        rect(22,79,107,115,escuro,42)
        rect(22,74,107,81,luz,180)
        for x in range(21+10*(tipo%2),110,22):
            rect(x,22,x+17,46,escuro,88)
            rect(x+2,43,x+14,44,luz,124)
            rect(x+4,82,x+5,97,parede,60)
        x=66 if tipo==2 else 49
        rect(x,13,x+2,30,escuro,55)
        d.polygon([(x-2,27),(x+6,27),(x+13,38),(x-9,38)],fill=(*escuro,80))
        rect(x-8,38,x+12,41,luz,255)
        for x0 in (32,48,86):
            d.ellipse((x0,66,x0+9,77),fill=(*parede,164))
    else:
        x=30 if tipo%2==0 else 84
        rect(x+3,40,x+6,95,escuro,42)
        rect(x-4,36,x+15,46,luz,211 if tipo<6 else 14)
        d.ellipse((65,72,97,105),fill=(*escuro,76 if tipo<6 else 22))
        for x0 in (62,72,75,81,95):
            d.ellipse((x0-3,55+(x0%7),x0+3,89),fill=(*escuro,40))
        rect(100,57,116,102,escuro,35)
    cortinaA = (19,9,13,22,44,10,51,7)[tipo]
    cortinaB = (11,42,10,18,8,45,13,52)[tipo]
    for x in list(range(cortinaA)) + list(range(120-cortinaB,120)):
        f = .68 + .32*((x//3)%4)/3.
        cor = tuple(round(v*f) for v in cortina)
        rect(x,7,x,107+int(4*f),cor,round(68*f))
    return base.resize((TAMANHO-8,TAMANHO-8),Image.Resampling.LANCZOS)


def atlas():
    img=Image.new("RGBA",(256,128))
    for tipo in range(8):
        tile=apartamento(tipo)
        col,linha=tipo%4,1-tipo//4 # UV do Unity começa na linha de baixo.
        for y in range(TAMANHO):
            for x in range(TAMANHO):
                src=(max(0,min(55,x-4)),max(0,min(55,y-4)))
                img.putpixel((col*TAMANHO+x,linha*TAMANHO+y),tile.getpixel(src))
    return img


if __name__ == "__main__":
    atlas().save(ARQUIVO, optimize=True)
