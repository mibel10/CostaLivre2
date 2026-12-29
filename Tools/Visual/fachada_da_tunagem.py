"""Pinta o atlas da cabine de Vértice (sem fontes, fotos ou material externo)."""
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw

raiz = Path(__file__).resolve().parents[2]
destino = raiz / "Assets/HarborPrototype/Resources/Harbor/FachadaDaTunagemAtlas.png"
rng = Random(2104)
img = Image.new("RGB", (512, 256), (53, 64, 65))
d = ImageDraw.Draw(img)

# Chapa esmaltada. Contraste largo (pintura, montantes, rodapé) deve
# sobreviver quando as ranhuras menores somem nos mipmaps.
def chapa(x, y, w, h, lateral=False):
    for j in range(h):
        v = j / (h - 1)
        base = 75 + 11 * v - 18 * (v ** 7)
        d.line((x, y+j, x+w-1, y+j), fill=(int(base), int(base+11), int(base+12)))

    def bloco(a, b, c, e, cor):
        d.rectangle((x+a, y+b, x+c, y+e), fill=cor)

    # A faixa superior e o rodapé dão a volta na cabine. As bordas
    # são linhas pintadas, não emissão nem plataformas de interação.
    bloco(0, 0, w-1, int(h*.151), (43, 63, 65))
    bloco(0, int(h*.045), w-1, int(h*.072), (64, 131, 122))
    bloco(0, int(h*.152), w-1, int(h*.286), (34, 56, 59))
    bloco(0, int(h*.287), w-1, int(h*.298), (45, 73, 74))
    bloco(0, int(h*.300), w-1, int(h*.312), (98, 121, 120))
    bloco(0, int(h*.313), w-1, int(h*.326), (52, 71, 71))
    bloco(0, int(h*.917), w-1, h-1, (51, 58, 59))
    bloco(0, int(h*.916), w-1, int(h*.924), (102, 106, 101))

    if lateral:
        for a in (25, 75, 104):
            d.line((x+a, y+int(h*.328), x+a, y+int(h*.916)), fill=(60, 72, 73), width=2)
            d.line((x+a+2, y+int(h*.328), x+a+2, y+int(h*.916)), fill=(98, 112, 110))
        return

    # Baia fechada de manutenção, não uma passagem nem local de uso separado.
    bloco(29, 80, 241, 190, (46, 55, 57))
    bloco(32, 83, 238, 187, (118, 131, 126))
    bloco(35, 87, 235, 184, (49, 62, 63))
    bloco(38, 89, 232, 184, (67, 86, 86))
    for j in range(91, 181, 7):
        bloco(38, j, 232, j+2, (81, 100, 99))
        bloco(38, j+4, 232, j+4, (48, 61, 62))
        bloco(41, j+5, 232, j+5, (58, 72, 73))
    bloco(38, 181, 232, 187, (46, 62, 63))
    bloco(115, 177, 158, 184, (35, 49, 50))
    bloco(120, 176, 153, 179, (92, 111, 108))

    # Grelha fixa de ventilação à direita: nenhuma UI falsa na oficina.
    bloco(249, 78, 250, 190, (57, 69, 70))
    bloco(252, 79, 252, 187, (93, 105, 103))
    bloco(266, 96, 326, 177, (46, 57, 59))
    bloco(268, 98, 324, 174, (122, 137, 132))
    bloco(272, 102, 320, 170, (47, 61, 63))
    for j in range(106, 168, 7):
        bloco(273, j, 319, j+2, (100, 119, 116))
        bloco(275, j+4, 317, j+5, (35, 46, 49))
    bloco(290, 175, 304, 179, (121, 133, 129))

    for a in (18, 334):
        bloco(a, 143, a+4, 190, (54, 63, 63))
        for j in range(152, 189, 9):
            bloco(a, j, a+4, j+3, (148, 120, 69))

    # Marcas de instalação, pequenas o suficiente para nunca parecerem texto.
    for a, b in ((34,85),(236,85),(34,186),(236,186),(269,102),(320,102),(269,157),(320,157)):
        bloco(a-1, b-1, a+1, b+1, (79, 91, 90))
        bloco(a, b, a, b, (155, 168, 163))

chapa(8, 8, 352, 214)
chapa(376, 8, 128, 172, lateral=True)
d.rectangle((392,201,487,242), fill=(61,76,78))
for x in range(395, 488, 12):
    d.line((x,201,x,243), fill=(54,67,70))
    d.line((x+1,201,x+1,243), fill=(72,87,89))

# Desgaste sutil de pintura com pouco contraste, principalmente perto do chão.
for x, y, w, h in ((8,8,352,214), (376,8,128,172), (392,201,96,42)):
    area = img.crop((x,y,x+w,y+h))
    pixels = area.load()
    for j in range(h):
        for i in range(w):
            ganho = rng.randrange(-3,4) + rng.randrange(-2,3)
            if j > .80 * h and rng.randrange(13) == 0:
                ganho += rng.randrange(-12,1)
            pixels[i,j] = tuple(max(0,min(255,v+ganho)) for v in pixels[i,j])
    img.paste(area, (x,y))
    # Estende os pixels nas margens para os mipmaps não puxarem a outra placa.
    img.paste(area.crop((0,0,1,h)).resize((8,h)), (x-8,y))
    img.paste(area.crop((w-1,0,w,h)).resize((8,h)), (x+w,y))
    toda = img.crop((x-8,y,x+w+8,y+h))
    img.paste(toda.crop((0,0,w+16,1)).resize((w+16,8)), (x-8,y-8))
    img.paste(toda.crop((0,h-1,w+16,h)).resize((w+16,8)), (x-8,y+h))

img.save(destino, optimize=True)
print(f"{destino.name}: {img.width}×{img.height} px.")
