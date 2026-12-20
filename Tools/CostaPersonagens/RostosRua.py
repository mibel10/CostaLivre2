"""Pinta os atlas de pedestre de forma reproduzível; não mexe nas roupas do jogador.

Uso: python3 Tools/CostaPersonagens/RostosRua.py [--check]
O UV do Walker determina a ilha facial (x<264, y>398) e a rotação do
painel frontal da camisa (amostrada no FBX, em coordenadas do torso).
Tudo é arte própria sobre os atlas legados do projeto; nenhuma imagem externa.
"""
from pathlib import Path
from sys import argv
from math import exp
from uuid import NAMESPACE_URL, uuid5
from io import BytesIO
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor/Wardrobe'
N = 20
PELES = [(1.02, .97, .93), (.82, .72, .66), (.91, .83, .74), (.72, .63, .57),
         (1.04, 1.025, .99), (.91, .92, .86), (.78, .70, .65), (.86, .79, .75),
         (.98, .93, .89), (.67, .58, .54)]
# Cores usadas apenas no pano, nunca sobre a ilha da pele.
PADROES = [(235, 203, 122), (227, 122, 101), (120, 201, 183), (153, 205, 226),
           (199, 164, 228), (251, 222, 175), (229, 169, 100), (159, 197, 127)]


def mistura(orig, tinta, peso):
    return tuple(max(0,min(255,round(a+(b-a)*peso))) for a,b in zip(orig,tinta))


def camisa(im, n, tipo):
    d = ImageDraw.Draw(im)
    # Plano do peito medido no Walker.fbx, em pixels do atlas, para que
    # os traços fiquem horizontais e legíveis quando a malha veste a camisa.
    def uv(x, h):
        return (383.82 + x*148 + (h-1.32)*163, 372.74 + x*163 - (h-1.32)*150)

    def painel(pontos, tinta):
        d.polygon([uv(x,h) for x,h in pontos], fill=tinta)

    def barra(x, h, w, s, tinta):
        painel([(x,h),(x+w,h),(x+w,h+s),(x,h+s)], tinta)

    cor = PADROES[n%len(PADROES)]
    if tipo == 'oficina':
        fundo = (31, 85, 85)
        barra(-.096,1.19,.192,.246,fundo)
        for x,tom in ((-.09,(236,171,66)),(.04,(222,219,187))):
            barra(x,1.382,.054,.026,tom)
            barra(x+.008,1.390,.038,.008,(44,66,69))
        barra(-.004,1.205,.008,.216,(111,146,138))
    elif tipo == 'quadra':
        barra(-.093,1.225,.186,.177,(28,111,114) if n==4 else (115,47,67))
        for j in range(2):
            x = -.070 + j*.104
            barra(x,1.227,.034,.170,(218,194,112))
        # Números de equipe abstratos, sem marca real.
        barra(-.020,1.296,.041,.014,(247,229,182))
        barra(.005,1.260,.015,.046,(247,229,182))
        barra(-.020,1.260,.041,.012,(247,229,182))
    elif tipo == 'turista':
        for j in range(4):
            barra(-.090,1.205+j*.050,.180,.019, cor if j%2==0 else (241,213,174))
    else:
        painel([(-.086,1.29),(0,1.24),(.086,1.29),(.086,1.313),(0,1.268),(-.086,1.313)],cor)
        painel([(-.066,1.306),(0,1.268),(.062,1.306),(0,1.289)],mix_sombra(cor,n))


def mix_sombra(cor, n):
    return mistura(cor,(44,55,65),.33+(n%4)*.08)


def vestir(base, referencias, n):
    im = base.copy().convert('RGB')
    px = im.load()
    tons = PELES[(n-1)%len(PELES)]
    ident = (n-1)%10
    mascara = Image.new('L', im.size)
    pesos = mascara.load()
    for y in range(512):
        for x in range(512):
            # Tons de pele aparecem com valores compartilhados e praticamente
            # iguais em atlas de roupas de cores bem diferentes. A transição
            # suave evita que ruído do JPEG vire uma linha clara nas mãos.
            r,g,b = orig = px[x,y]
            if not (r >= 110 and 14 < r-g < 94 and 4 < g-b < 65):
                continue
            delta=max(sum(abs(c-d) for c,d in zip(orig, ref[x,y])) for ref in referencias)
            pesos[x,y]=min(255,max(0, (30-delta)*18))
    pesos=mascara.filter(ImageFilter.GaussianBlur(.7)).load()
    for y in range(512):
        for x in range(512):
            peso=pesos[x,y]/255
            if peso:
                px[x,y] = tuple(min(255,round(k*(1+(v-1)*peso))) for k,v in zip(px[x,y],tons))

    # Máscaras suaves pequenas na própria ilha UV do rosto; não gravam nada
    # nas juntas nem adicionam blendshapes, geometria, passes ou alocação.
    def suave(cx, cy, rx, ry, cor, opacidade):
        for yy in range(int(cy-ry*2),int(cy+ry*2)+1):
            for xx in range(int(cx-rx*2),int(cx+rx*2)+1):
                d=((xx-cx)/rx)**2+((yy-cy)/ry)**2
                if d < 3:
                    px[xx,yy] = mistura(px[xx,yy],cor,opacidade*exp(-d*1.6))

    if ident in (1,3,6,9):
        tom_barba=(74,46,36) if ident!=6 else (110,89,76)
        for x,y,a,b in ((106,478,20,9),(146,478,18,9),(127,487,23,8)):
            suave(x,y,a,b,tom_barba,.27 if ident in (1,6) else .46)
        if ident in (3,9):
            suave(129,468,12,2.9,tom_barba,.61)
    if ident in (0,4,7):
        for lado in (-1,1):
            for j in range(10):
                x=132+lado*(17+(j*11+n)%34)
                y=450+(j*7+n*3)%10
                suave(x,y,1.3,1.3,(115,70,49),.40)
    if ident in (2,5,8):
        for lado in (-1,1):
            suave(131+lado*35,458,16,5,(190,91 if ident==2 else 112,86),.21)
            suave(131+lado*22,439,9,2.3,(72,44,38),.48 if ident==8 else .31)
    if ident in (5,8):
        suave(132,477,10,2.2,(153,77,81),.44)
        suave(132+(21 if ident==5 else -23),465,1.6,1.6,(92,57,51),.69)
    if n in (1,7):
        tipo='oficina'
    elif n in (4,16):
        tipo='quadra'
    elif n in (3,5,6,9,10,12,13,15):
        tipo='turista'
    else:
        tipo='morador'
    camisa(im, n, tipo)
    return im


def meta(path):
    uid=uuid5(NAMESPACE_URL, 'br.costa.pessoas.v1.'+path.name).hex
    return f'fileFormatVersion: 2\nguid: {uid}\n'


def main():
    refs=[Image.open(ROOT/f'look-{i}.jpg').convert('RGB').load() for i in (1,4,8)]
    for i in range(1,N+1):
        # Mantém o mesmo orçamento de 20 atlas de 512px que os pedestres já usavam.
        base=Image.open(ROOT/f'look-{i}.jpg')
        im=vestir(base,refs,i)
        saida=ROOT/f'rua-{i:02}.jpg'
        sidecar=saida.with_suffix('.jpg.meta')
        buf=BytesIO()
        im.save(buf,format='JPEG',quality=91,subsampling=0,optimize=True)
        if '--check' in argv:
            assert saida.read_bytes()==buf.getvalue(), saida
            assert sidecar.read_text()==meta(saida), sidecar
        else:
            saida.write_bytes(buf.getvalue())
            sidecar.write_text(meta(saida))
    print(f'{N} atlas de rua reproduzíveis, 512x512, PNG/JPEG externo nenhum.')


if __name__=='__main__':
    main()
