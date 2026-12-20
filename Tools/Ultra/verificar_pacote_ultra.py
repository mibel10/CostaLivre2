#!/usr/bin/env python3
"""Valida contrato de instalação, continuidade, detalhes nativos e canais das 12 texturas."""
import argparse
import hashlib
import json
from pathlib import Path
import zipfile

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from gerar_pacote_ultra import MANIFESTO, MAPAS, MATERIAIS, RAIZ, RESOLUCAO


def requer(ok, mensagem):
    if not ok:
        raise ValueError(mensagem)


def inspecionar(dados, tipo, lado):
    amostra=dados[7::13,5::17].astype(np.float32)
    variacao=float(np.std(amostra,axis=(0,1)).max())
    requer(variacao>2.2,"textura uniforme")
    bordas=[]
    for axis in (0,1):
        img=np.swapaxes(dados,0,axis)
        extremos=img[[0,-1]].astype(np.float32)
        borda=float(np.mean(np.abs(extremos[1]-extremos[0])))
        carreira=img[np.arange(5,lado-4,13)].astype(np.float32)
        vizinha=img[np.arange(5,lado-4,13)+1].astype(np.float32)
        interna=float(np.mean(np.abs(carreira-vizinha)))
        requer(borda<interna*3.25+2.3,f"borda {axis} descontínua: {borda:.3f} vs. {interna:.3f}")
        bordas.append([round(borda,3),round(interna,3)])
    if tipo=="normal":
        normal=amostra/127.5-1
        requer(np.min(dados[:,:,2])>=128,"normal aponta para dentro")
        requer(np.max(np.abs(np.linalg.norm(normal,axis=2)-1))<.0075,"normal sem comprimento unitário")
    elif tipo=="mask":
        requer(np.all(dados[:,:,2]==255),"canal B reservado não é 255")
        requer(np.percentile(amostra[:,:,3],95)>np.percentile(amostra[:,:,3],5),"brilho plano")
        requer(np.percentile(amostra[:,:,1],94)>np.percentile(amostra[:,:,1],5),"oclusão sem contraste")
    # Amostra saída na escala 4K. A estrutura espacial deve persistir tanto entre
    # linhas pares e ímpares adjacentes como entre colunas pares e ímpares.
    anterior=dados[6:-5:14,4:-6:18].astype(np.float32)
    direcoes=[]
    for proximo in (dados[7:-4:14,4:-6:18],dados[6:-5:14,5:-5:18]):
        avanco=np.abs(anterior-proximo).max(axis=2)
        frc=float(np.mean(avanco>=1))
        if lado==RESOLUCAO:
            requer(frc>.18,f"sem detalhe entre texels nativos ({frc:.2%})")
        direcoes.append(round(frc,4))
    return {"desvio":round(variacao,3),"costuras":bordas,"proporcao_detalhe_nativo":direcoes}


def validar(pacote, previsao=False, prova=None):
    lado=512 if previsao else RESOLUCAO
    manifesto=b"cl2-ultra-preview-v1\n" if previsao else MANIFESTO
    exigidos={f"{RAIZ}/textures/{nome}_{tipo}.png" for nome in MATERIAIS for tipo in MAPAS}
    exigidos.add(f"{RAIZ}/manifest.txt")
    resultado={}
    if prova:
        quadro = Image.new("RGB",(1384,480),(13,21,28))
        desenho=ImageDraw.Draw(quadro)
        h1=ImageFont.truetype("DejaVuSans-Bold.ttf",27)
        h2=ImageFont.truetype("DejaVuSans.ttf",16)
        desenho.text((15,14),"COSTA LIVRE 2 / MATERIAIS ULTRA",font=h1,fill=(245,248,244))
        desenho.text((16,53),f"Prova das superfícies {lado}² do pacote, com luz simulada. Não é uma imagem do jogo.",font=h2,fill=(130,211,195))
    with zipfile.ZipFile(pacote) as pack:
        entradas=pack.infolist()
        requer(len(entradas)==len(exigidos) and {p.filename for p in entradas}==exigidos,
               "entrada extra, faltando, duplicada ou caminho indevido")
        requer(pack.testzip() is None,"CRC do ZIP inválido")
        requer(pack.read(f"{RAIZ}/manifest.txt")==manifesto,"manifesto incompatível")
        for i,nome in enumerate(MATERIAIS):
            mini={}
            for tipo in MAPAS:
                caminho=f"{RAIZ}/textures/{nome}_{tipo}.png"
                with pack.open(caminho) as f,Image.open(f) as im:
                    requer(im.size==(lado,lado) and im.mode==("RGBA" if tipo=="mask" else "RGB") and im.format=="PNG",
                           "resolução/formato/canais inválidos")
                    im.verify()
                with pack.open(caminho) as f,Image.open(f) as im:
                    dados=np.array(im)
                    try:
                        resultado[f"{nome}/{tipo}"]=inspecionar(dados,tipo,lado)
                    except ValueError as falha:
                        raise ValueError(f"{nome}/{tipo}: {falha}") from None
                    if prova: mini[tipo]=np.asarray(im.resize((332,332),Image.Resampling.LANCZOS),dtype=np.float32)/255
                    del dados
                resultado[f"{nome}/{tipo}"]["bytes_png"]=pack.getinfo(caminho).file_size
            if prova:
                n=mini["normal"]*2-1
                normal=np.array((-.36,.52,.78)); normal/=np.linalg.norm(normal)
                cos=np.maximum(0,n @ normal)
                k=mini["mask"]
                luz=(.39 + .64*cos) * (.62+.38*k[:,:,1])
                glint=np.maximum(0,n @ np.array((-.09,.22,.97)))**(5+30*k[:,:,3])
                brilho=.11*k[:,:,3]*glint
                c=np.clip((mini["albedo"]**2.2)*luz[:,:,None]+brilho[:,:,None],0,1)**(1/2.2)
                x=15+i*343
                quadro.paste(Image.fromarray(np.round(c*255).astype(np.uint8)),(x,86))
                desenho.text((x,424),nome.removeprefix("ultra_").capitalize(),font=h2,fill=(238,245,246))
    if prova: quadro.save(prova)
    return resultado


if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("pacote",type=Path)
    p.add_argument("--prever",action="store_true",help="valida apenas amostra 512²")
    p.add_argument("--prova",type=Path,help="também exporta prova ilustrativa, não capturada no Unity")
    o=p.parse_args()
    laudo=validar(o.pacote,o.prever,o.prova)
    with o.pacote.open("rb") as f:
        digest=hashlib.file_digest(f,"sha256").hexdigest()
    print(json.dumps({"arquivo":o.pacote.name,"bytes":o.pacote.stat().st_size,"sha256":digest,
        "total_mapas":len(laudo),"mapas":laudo},ensure_ascii=False,indent=2))
