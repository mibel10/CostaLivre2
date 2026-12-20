#!/usr/bin/env python3
"""Esculpe quatro superfícies brasileiras originais em 4K; exporta PNGs diretamente no ZIP."""
import argparse
import math
from pathlib import Path
import struct
import zipfile
import zlib

import numpy as np
from scipy.ndimage import map_coordinates

MATERIAIS = ("ultra_asfalto", "ultra_azulejo", "ultra_couro", "ultra_placa")
MAPAS = ("albedo", "normal", "mask")
RESOLUCAO = 4096
RAIZ = "CL2-ULTRA"
MANIFESTO = b"cl2-ultra-v1\n"
BLOCO = 96
TAU = 2 * math.pi


def suavizar(a, b, t):
    q = np.clip((t - a) / (b - a), 0, 1)
    return q * q * (3 - 2 * q)


def circular(t):
    return (t + .5) % 1 - .5


def edge(t):
    return np.abs(circular(t))


def mix(a, b, t):
    return a + (b - a)*t


class Superficie:
    def __init__(self, n, seed):
        self.n, self.seed = n, seed
        self.xi = np.arange(n, dtype=np.uint32)[None, :]
        self.x = self.xi.astype(np.float32) / n
        self.grades = {}

    def linhas(self, i, f):
        self.yi = (np.arange(i, f, dtype=np.int32) % self.n).astype(np.uint32)[:, None]
        self.y = self.yi.astype(np.float32) / self.n

    def noise(self, a, b=None):
        b = a if b is None else b
        grade = self.grades.get((a, b))
        if grade is None:
            grade = np.random.default_rng(self.seed + a*65537 + b*31).random((b,a),dtype=np.float32)
            self.grades[a,b] = grade
        x, y = np.broadcast_arrays(self.x*a, self.y*b)
        return map_coordinates(grade, (y,x), order=1, mode="grid-wrap", prefilter=False) - .5

    def grao(self, salt=0):
        # Um grão por texel 4K calculado com coordenadas periódicas (sem ampliar uma imagem 2K).
        key = (self.xi * np.uint32(2246822519)) ^ (self.yi * np.uint32(3266489917))
        key ^= np.uint32(self.seed + salt*104729)
        key ^= key >> 16
        key = key * np.uint32(1664525) + np.uint32(1013904223)
        key ^= key >> 13
        key *= np.uint32(1274126177)
        key ^= key >> 16
        return (key >> 8).astype(np.float32) / 16777216 - .5

    def ultra_asfalto(self):
        x,y=self.x,self.y
        rocha = .43*self.noise(377) + .27*self.noise(733) + .20*self.noise(1121) + .10*self.grao()
        aglomerado = self.noise(121,109)
        desgaste = self.noise(12,15)
        casco = self.noise(53,66)
        patch = np.zeros((len(y),self.n),dtype=np.float32)
        juntas = patch.copy()
        for px,py,rx,ry,rot in ((.87,.15,.21,.108,.07),(.43,.65,.165,.102,-.35),(.17,.83,.14,.083,.38),(.24,.32,.11,.052,-.16)):
            a,b=circular(x-px),circular(y-py)
            u = (math.cos(rot)*a + math.sin(rot)*b)/rx
            v = (-math.sin(rot)*a + math.cos(rot)*b)/ry
            q = (np.abs(u)**3.12 + np.abs(v)**3.12)**(1/3.12) + .31*casco+.25*desgaste
            patch = np.maximum(patch, 1-suavizar(.95,1.07,q))
            juntas = np.maximum(juntas, 1-suavizar(.008,.051,np.abs(q-1)))
        tremor = y+.075*self.noise(17,8)+.027*self.noise(61,24)+.008*self.noise(175,41)
        fiss = 1-suavizar(.0006,.0022,np.abs(circular(tremor-.397)))
        fiss *= suavizar(-.19,.285,self.noise(9,4))
        faixa = np.exp(-((circular(x-.63+.068*np.sin(TAU*y)))/.046)**2)
        piso = suavizar(.115,.32,rocha + .10*aglomerado)
        resina = .49+.34*desgaste + .31*aglomerado + .35*rocha + .22*piso - .16*patch - .21*juntas - .26*fiss - .075*faixa
        altura = 3.4*rocha + 3.3*aglomerado + 1.04*piso + 1.45*patch - 4*juntas - 6*fiss
        return resina,altura,.006,.97-.43*juntas-.47*fiss-.12*piso,.34+.17*patch-.18*piso,(.108,.122,.13),(.62,.615,.574)

    def ultra_azulejo(self):
        x,y=self.x,self.y
        tx,ty=x*12+.5,y*12+.5
        iu,iv=np.floor(tx),np.floor(ty)
        u,v=circular(tx-.5),circular(ty-.5)
        d=.5-np.maximum(np.abs(u),np.abs(v))
        mica = .40*self.noise(454) + .36*self.noise(863) + .24*self.grao()
        argila = self.noise(67,81)
        rej = 1 - suavizar(.016,.053,d+.038*mica)
        borda = suavizar(.020,.106,d)
        linhas = (np.abs(u)+np.abs(v))
        rosa = np.arctan2(v,u)
        r = np.sqrt(u*u+v*v)
        petalas = 1-suavizar(.020,.061,np.abs(r-(.185+.064*np.cos(8*rosa))))
        corola = suavizar(.012,.020,np.abs(r-.055))*(1-suavizar(.095,.120,r))
        diagonais = (1-suavizar(.009,.027,np.abs(np.abs(u)-np.abs(v))))*suavizar(.26,.32,np.minimum(np.abs(u),np.abs(v)))
        friso = (1-suavizar(.009,.026,np.abs(np.maximum(np.abs(u),np.abs(v))-.363)))*(1-suavizar(.38,.485,linhas))
        padrao = np.maximum(np.maximum(petalas,corola),np.maximum(diagonais,friso))
        varia = .84+.13*np.sin(TAU*(iu + 3*iv)/12)+.055*np.cos(TAU*(3*iu + iv)/6)
        tintura = padrao*varia*borda*(.96+.1*argila)
        sal = suavizar(.065,.30,self.noise(14,22))*(.19+.71*(1-borda))
        craquele = (1-suavizar(.006,.024,np.abs(np.sin(TAU*(self.noise(122,90)+.5*x+3*y))))) * suavizar(.09,.31,self.noise(31,28))
        alab = .91-.74*tintura-.59*rej-.145*sal-.07*craquele+.19*argila+.16*mica
        altura = 11.0*borda - 1.8*rej + .65*argila + .42*mica + .48*tintura - .70*craquele
        gloss = .81-.54*rej-.28*sal-.20*craquele+.13*mica
        return alab,altura,.012,.99-.55*rej-.22*sal,gloss,(.035,.123,.275),(.97,.927,.80)

    def ultra_couro(self):
        x,y=self.x,self.y
        pebble = .50*self.noise(510,404) + .24*self.noise(916,811) + .16*self.noise(1288,1013) + .10*self.grao()
        junt = .46*self.noise(218,153) + .22*self.noise(411,234)+.21*self.noise(690)+.11*self.grao(2)
        pressione = self.noise(11,21)
        # Coeficientes inteiros na costura; fecha exatamente nos quatro cantos.
        xdiag=(x+.7*y)*10.0 + .10*np.sin(TAU*y*4)
        linha = 1-suavizar(.041,.114,edge(xdiag))
        marcas = 1-suavizar(.013,.045,edge(xdiag-.074))
        pesponto = marcas*suavizar(.15,.24,edge(y*52 + x*3 + .14*np.sin(TAU*x)))
        vy=y*60
        # Alterna no vão entre furos, não no centro de cada fileira.
        vx=x*76+(.5*(np.floor(vy+.5)%2))
        perf=1-suavizar(.071,.127,np.sqrt(circular(vx)**2+circular(vy)**2))
        perf *= 1-linha
        enrugada = suavizar(.080,.30,junt)
        tone=.57+.31*pebble+.32*junt+.14*pressione-.22*linha-.37*perf+.28*pesponto
        altura=3.9*pebble+4.2*junt+enrugada*1.24-6.7*perf-4.4*linha+3.4*pesponto
        return tone,altura,.001,.96-.45*perf-.28*linha,.37+.16*pebble-.14*perf+.15*pesponto,(.156,.158,.166),(.79,.79,.79)

    def ultra_placa(self):
        x,y=self.x,self.y
        fio = .38*self.noise(650,411) + .22*self.noise(1201) + .22*self.noise(128,601) + .18*self.grao()
        verniz = self.noise(22,51)
        manchas = self.noise(19,37)
        # Sem letras/logotipos: esta superfície recebe a sinalização e idioma do jogo.
        e1,e2=np.minimum(x,1-x),np.minimum(y,1-y)
        e=np.minimum(e1,e2)
        beira = 1-suavizar(.010,.028,e)
        borda = 1-suavizar(.0028,.0070,np.abs(e-.033))
        tri = np.abs(np.sin(TAU*(x*413+y*207)))
        micro = .58*tri+.42*np.abs(np.sin(TAU*(x*179-y*381)))
        roda = np.zeros_like(micro)
        haste = np.zeros_like(micro)
        for fx,fy in ((.059,.086),(.941,.086),(.059,.914),(.941,.914)):
            dx=x-fx;dy=y-fy
            q=(dx/.013)**2+(dy/.013)**2
            cap=1-suavizar(.64,1.1,q)
            roda=np.maximum(roda,cap)
            haste = np.maximum(haste,cap*(1-suavizar(.001,.003,np.abs(dx-dy*.37))))
        trilho = (1-suavizar(.0006,.0018,np.abs(circular(y+ .027*np.sin(TAU*x)-.117))))
        trilho *= suavizar(.02,.30,self.noise(18,3))
        sal = suavizar(.08,.33,manchas)*(.32+.68*beira)
        risco = .17*sal+.16*trilho+.25*haste
        v=.79+.20*verniz+.15*fio+.055*micro-.32*beira+.072*borda+.14*roda-risco
        altura=1.8*fio+.68*micro+3.7*borda+14*roda-6*haste-4*beira-1.6*trilho
        return v,altura,.07+.87*roda+.23*trilho,.99-.39*beira-.39*haste-.20*sal,.57+.32*roda+.057*micro-.21*sal,(.36,.385,.40),(.96,.956,.938)

    def mapa(self, tipo, definicao, inicio, fim):
        h = 1 if tipo == "normal" else 0
        self.linhas(inicio-h,fim+h)
        t,altura,metal,ao,s,luz,claro = definicao()
        if tipo == "normal":
            dx=.5*(np.roll(altura,-1,1)-np.roll(altura,1,1))[1:-1]
            dy=.5*(altura[2:]-altura[:-2])
            p=.5/np.sqrt(1+dx*dx+dy*dy)
            camadas=(.5-dx*p,.5+dy*p,.5+p)
        elif tipo == "albedo":
            t=np.clip(t,0,1)
            camadas=tuple(mix(a,b,t) for a,b in zip(luz,claro))
        else:
            camadas=tuple(np.broadcast_to(q,t.shape) for q in (metal,ao,1,s))
        return np.round(255*np.clip(np.stack(camadas,axis=-1),0,1)).astype(np.uint8)


def chunk(fluxo, nome, dados):
    fluxo.write(struct.pack(">I",len(dados)))
    fluxo.write(nome)
    fluxo.write(dados)
    fluxo.write(struct.pack(">I",zlib.crc32(dados,zlib.crc32(nome))))


def png(fluxo, campo, tipo, tamanho):
    c=4 if tipo=="mask" else 3
    fluxo.write(b"\x89PNG\r\n\x1a\n")
    chunk(fluxo,b"IHDR",struct.pack(">IIBBBBB",tamanho,tamanho,8,6 if c==4 else 2,0,0,0))
    compressor=zlib.compressobj(4)
    for i in range(0,tamanho,BLOCO):
        dados=campo(tipo,i,min(i+BLOCO,tamanho))
        # Filtro PNG Sub, feito vetorialmente. O ZIP não tenta comprimir o PNG novamente.
        cod=np.empty((dados.shape[0],1+tamanho*c), dtype=np.uint8)
        cod[:,0]=1
        cod[:,1:1+c]=dados[:,0]
        np.subtract(dados[:,1:],dados[:,:-1],out=cod[:,1+c:].reshape(-1,tamanho-1,c))
        escrito=compressor.compress(cod)
        if escrito:
            chunk(fluxo,b"IDAT",escrito)
    chunk(fluxo,b"IDAT",compressor.flush())
    chunk(fluxo,b"IEND",b"")


def carregar():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument("saida",type=Path,help="arquivo ZIP de destino")
    ap.add_argument("--prever",action="store_true",help="amostras 512²; não aceita pelo jogo")
    args=ap.parse_args()
    lado=512 if args.prever else RESOLUCAO
    destino=args.saida
    if destino.suffix.lower()!=".zip":
        ap.error("destino deve ser um ZIP")
    pendente=destino.with_suffix(".zip.part")
    try:
        with zipfile.ZipFile(pendente,"w",zipfile.ZIP_STORED) as pack:
            def item(nome):
                return zipfile.ZipInfo(f"{RAIZ}/{nome}",(2026,12,20,0,0,0))
            pack.writestr(item("manifest.txt"), MANIFESTO if not args.prever else b"cl2-ultra-preview-v1\n")
            for i,nome in enumerate(MATERIAIS):
                superficie=Superficie(lado,20261220+i*202612)
                func=getattr(superficie,nome)
                for tipo in MAPAS:
                    with pack.open(item(f"textures/{nome}_{tipo}.png"),"w") as f:
                        png(f,lambda classe,inicio,fim: superficie.mapa(classe,func,inicio,fim),tipo,lado)
                    print(f"{nome}/{tipo}",flush=True)
        pendente.replace(destino)
    finally:
        if pendente.exists():
            pendente.unlink()
    print(f"{destino}: {destino.stat().st_size:,} bytes")


if __name__=="__main__":
    carregar()
