#!/usr/bin/env python3
"""Mapas determinísticos para a cobertura de Costa Motors e Oficina Costeira.

RGB linear: resposta de 5 superfícies a áreas emissoras e rebotes difusos
do recinto simplificado. Cubos RGB sRGB: 4 ambientes analíticos em seis faces,
pré-filtrados por rugosidade. Nenhuma captura, foto ou motor externo.
"""
from pathlib import Path
import sys
from math import sqrt, floor
from assinar_ambientes import mix, clamp, normalize, face_ray, prefilter, street

ROOT = Path(__file__).resolve().parents[2]
RES = ROOT / "Assets/HarborPrototype/Resources/Harbor"
LADO = 32


def dot(a, b):
    return sum(x*y for x,y in zip(a,b))


def cor_soma(a,b):
    return tuple(x+y for x,y in zip(a,b))


def escalar(a,s):
    return tuple(x*s for x in a)


def mult(a,b):
    return tuple(x*y for x,y in zip(a,b))


def esfera(a,b):
    d=tuple(x-y for x,y in zip(a,b))
    dd=dot(d,d)
    return escalar(d,1/sqrt(max(dd,1e-6))), dd


# Cada termo é (posição, normal, rgb linear × área). Fontes foram distribuídas
# em pontos de quadratura; a primeira difusão cria os rebotes fixos por parede.
MOTORS = (
    ((-1.55,2.98,.25),(0,-1,0),(.80,.47,.21)),
    ((1.55,2.98,.25),(0,-1,0),(.80,.47,.21)),
    ((0,2.81,-1.78),(0,-.95,.31),(.41,.58,.61)),
    ((-2.82,1.68,1.84),(.9,0,-.32),(.37,.118,.056)),
    ((2.82,1.68,1.84),(-.9,0,-.32),(.37,.118,.056)),
    ((0,1.46,-2.02),(0,-.4,.9),(.27,.42,.57)),
)
OFICINA = (
    ((-5.72,4.36,-2.7),(0,-1,0),(1.04,.61,.29)),
    ((.52,4.36,-2.7),(0,-1,0),(1.04,.61,.29)),
    ((-5.72,4.36,2.7),(0,-1,0),(.57,.65,.75)),
    ((.52,4.36,2.7),(0,-1,0),(.57,.65,.75)),
    ((3.14,2.14,-1.51),(-.92,-.36,0),(.52,.75,.89)),
    ((3.14,2.14,1.57),(-.92,-.36,0),(.46,.63,.75)),
)


def luz_direta(p,n,emissores):
    cor=(0.,0.,0.)
    for pos,normal,pot in emissores:
        d,dd=esfera(pos,p)
        cos1=max(0.,dot(n,d))
        cos2=max(0.,-dot(normal,d))
        cor=cor_soma(cor,escalar(pot,cos1*cos2/(.58+dd)))
    return cor


def rebotes(fonte,superficies):
    return [(p,n,escalar(mult(luz_direta(p,n,fonte),tinta),area)) for p,n,tinta,area in superficies]


REBOTES_MOTORS = rebotes(MOTORS, [
    ((x,.174,z),(0,1,0),(.76,.63,.46),1.12)
    for x in (-2.1,0,2.1) for z in (-1.35,0,1.35)
]+[
    ((x,3.02,z),(0,-1,0),(.17,.56,.57),.72)
    for x in (-2.44,0,2.44) for z in (-.95,1.13)
])
REBOTES_OFICINA = rebotes(OFICINA, [
    ((x,.074,z),(0,1,0),(.55,.47,.37),2.31)
    for x in (-6.2,-3.5,-.8,1.9) for z in (-3.2,-.7,1.9)
]+[
    ((-7.760,y,z),(1,0,0),(.69,.51,.37),1.37)
    for y in (.66,2.02,3.63) for z in (-3.3,-.85,1.53)
])


def superf(p0,u,v,n,sala,reb,ganho):
    out=bytearray()
    for j in range(LADO):
        for i in range(LADO):
            s,t=(i+.5)/LADO-.5,(j+.5)/LADO-.5
            p=cor_soma(p0,cor_soma(escalar(u,s),escalar(v,t)))
            cor=cor_soma(escalar(luz_direta(p,n,sala),.22),escalar(luz_direta(p,n,reb),.61))
            # Não vazar a projeção na quina e não desenhar retângulo no limiar.
            fita=clamp((.50-max(abs(s),abs(t)))*12)
            borda=.68+.32*fita*fita*(3-2*fita)
            out.extend([round(255*clamp(c*ganho*borda)) for c in cor]+[255])
    return out


# Cotas relativas aos mesmos pivôs que constroem as caixas do cenário.
# Eixos U, V, normal; layout também em CostaRebotesDaConcessionaria.cs.
MAPAS_DIFUSOS=(
    ((0,.164,0),(6.35,0,0),(0,0,-4.55),(0,1,0),MOTORS,REBOTES_MOTORS,2.45),
    ((0,3.035,.2),(6.14,0,0),(0,0,4.12),(0,-1,0),MOTORS,REBOTES_MOTORS,2.83),
    ((-2.5,.064,-.8),(11.46,0,0),(0,0,-7.56),(0,1,0),OFICINA,REBOTES_OFICINA,2.63),
    ((.375,.064,3.8),(5.71,0,0),(0,0,-1.56),(0,1,0),OFICINA,REBOTES_OFICINA,2.75),
    ((-7.769,2.26,-.8),(0,0,7.54),(0,-4.44,0),(1,0,0),OFICINA,REBOTES_OFICINA,3.1),
)


def motos(x,y,z):
    # Plataforma creme e cobertura turquesa da concessionária Santa Luz.
    if y>0:
        u,v=1.94*x/y,1.94*z/y
        if abs(u)<3.1 and -1.90<v<2.30:
            if abs(abs(u)-1.55)<.28 and abs(v-.25)<1.25: return (.92,.67,.37)
            if abs(v+1.83)<.08 and abs(u)<3: return (.26,.81,.83)
            return (.07,.28,.285)
    if y<0:
        k=-1.09/y
        if abs(k*x)<3.2 and abs(k*z)<2.3:
            return (.56,.47,.34) if min((k*x)%1.16,(k*z)%1.16)>.02 else (.275,.235,.18)
    if z>.01 and abs(abs(1.9*x/z)-2.8)<.143 and -.67<y/z<1.02:
        return (.685,.22,.13)
    return street(x,y,z)


def oficina(x,y,z):
    # Vão leste aberto, chapa do teto e tiras frias da Oficina Costeira.
    if x>0.0 and abs(5.72*z/x)<4.4 and -1.17<5.72*y/x<4.0:
        return street(x,y,z)
    if y>0.09:
        u,v=3.22*x/y,3.22*z/y
        if abs(u)<5.5 and abs(v)<4.1:
            if abs(abs(v)-2.7)<.33 and abs(u)<4.1: return (.60,.82,.99)
            return (.055,.083,.092)
    if y<-.14:
        if abs(abs(z*1.2/y)-2.4)<.10 and abs(x/y)<4.4: return (.71,.42,.10)
        return (.21,.19,.16)
    if x<0:
        u=(5.51*z/-x)%1.18; v=(5.51*y/-x)% .34
        return (.22,.11,.081) if u>.039 and v>.041 else (.31,.25,.20)
    return (.147,.187,.174)


def vertice(x,y,z):
    if y<-.16:
        return (.19,.205,.20) if (x/-y)%1.42>.043 else (.09,.12,.126)
    # Três massas altas, finas, com cores e silhuetas independentes.
    if z>.10:
        p=x/z; h=y/z
        limites=((-1.35,-.65,1.71),(-.233,.33,1.38),(.75,1.56,1.08))
        for i,(ini,fim,topo) in enumerate(limites):
            if ini<h*.072+p<fim and h<topo:
                if (h*12.44)%1<.092 or p-ini<.041: return (.38,.47,.43)
                cor=((.14,.32,.43),(.17,.26,.31),(.21,.38,.32))[i]
                return mix(cor,(.52,.73,.76),clamp(y*1.55)*.72)
    if z<-.11 and -.052<y<.13 and abs(x)<.70: return (.10,.154,.12)
    return mix((.76,.782,.73),(.105,.309,.59),y*1.23)


def vitrine(x,y,z):
    if y<-.11:
        return (.075,.086,.092)
    # Estúdio seco: as faixas amplas e a borda fria modelam o verniz sem
    # contaminar com sol ou postes da rua. Dois painéis em ângulos distintos.
    if y>.13:
        u,v=x/y,z/y
        if abs(u+.49)<.20 and abs(v-.24)<1.12: return (1.,.828,.61)
        if abs(v+.44)<.137 and abs(u-.12)<.91: return (.56,.76,1.)
        if abs(u)<.94 and abs(v)<1.37: return (.11,.12,.136)
    if x<-.24 and abs(z/x)<.60 and -.095<y<.25: return (.19,.145,.10)
    if z<-.20 and abs(x/z)<.82 and -.07<y<.17: return (.082,.141,.19)
    return (.045,.054,.061)


def cubos():
    out=bytearray(b"CLR2")
    for cena in (motos,oficina,vertice,vitrine):
        for face in range(6):
            for n in range(6):
                lado=LADO>>n
                for j in range(lado):
                    for i in range(lado):
                        out.extend(prefilter(cena,face_ray(face,(2*i+1)/lado-1,(2*j+1)/lado-1),n))
    assert len(out)==4+4*6*5460
    return out


def difusa():
    out=bytearray(b"CLB1")
    for desc in MAPAS_DIFUSOS:
        out+=superf(*desc)
    assert len(out)==4+len(MAPAS_DIFUSOS)*LADO**2*4
    return out


def fnv(data):
    h=2166136261
    for b in data: h=((h^b)*16777619)&0xffffffff
    return h


if __name__=="__main__":
    checar="--verificar" in sys.argv
    for arquivo,dados in (("CostaRebotesLocais.bytes",difusa()),("CostaReflexosEspeciais.bytes",cubos())):
        p=RES/arquivo
        if checar: assert p.read_bytes()==dados,arquivo
        else: p.write_bytes(dados)
        print(arquivo,len(dados),"FNV:",f"0x{fnv(dados):08x}u")
