#!/usr/bin/env python3
"""Renderiza uma prova de arte de 8 superfícies com luz inclinada, não é gameplay."""
import argparse
import json
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('pack',type=Path)
p.add_argument('output',type=Path)
o=p.parse_args()
base=o.pack
manifest=json.loads((base/'materiais-art.json').read_text(encoding='utf8'))
canvas=Image.new('RGB',(1536,892),(13,20,27))
draw=ImageDraw.Draw(canvas)
font=ImageFont.truetype('DejaVuSans.ttf',18)
title=ImageFont.truetype('DejaVuSans-Bold.ttf',35)
draw.text((22,14),'COSTA LIVRE 2 / PACOTE HD',font=title,fill=(235,248,244))
draw.text((22,64),'Prova de materiais 2K | luz direcional e verniz aproximados, sem render do jogo',font=font,fill=(119,206,189))
N=364
x,y=np.meshgrid(np.linspace(0.06,.93,N),np.linspace(0.025,.975,N))
vec=np.array((-.35,.54,.76),dtype=float)
vec/=np.linalg.norm(vec)
half=vec+np.array((.2,-.4,.89));half/=np.linalg.norm(half)
for i,(name,meta) in enumerate(manifest['materials'].items()):
    def load_texture(key, count):
        with Image.open(base/meta[key]) as im:
            sx=np.clip((x*im.width).astype(int),0,im.width-1)
            sy=np.clip((y*im.height).astype(int),0,im.height-1)
            return np.asarray(im)[sy,sx,:count].astype(np.float32)/255.0
    intrinsic=load_texture('albedo',3)
    normal=load_texture('normal',3)*2-1
    pbr=load_texture('mask',4)
    lamp=np.maximum(0,normal @ vec)
    shine=np.maximum(0,normal @ half)**(4+44*pbr[...,3])
    light=(.44*pbr[...,1]+.63*lamp)*(1-.35*pbr[...,0])
    linear=(intrinsic**2.2)*light[...,None]+.14*(.15+pbr[...,0]+pbr[...,3])[...,None]*shine[...,None]
    rgb=(np.clip(linear,0,1)**(1/2.2)*255).astype('uint8')
    left=18+(i%4)*381
    top=92+(i//4)*399
    canvas.paste(Image.fromarray(rgb),(left,top))
    draw.text((left,top+368),name.replace('_',' ').title(),font=font,fill=(232,245,243))
canvas.save(o.output)
