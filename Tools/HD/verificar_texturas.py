#!/usr/bin/env python3
"""Valida dimensões, canais PBR, conteúdo, costuras periódicas e normal tangente."""
import argparse
import json
from pathlib import Path
import numpy as np
from PIL import Image

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('pack',type=Path)
options=parser.parse_args()
root=options.pack
manifest=json.loads((root/'materiais-art.json').read_text(encoding='utf-8'))
count=size=0
for name, meta in manifest['materials'].items():
    profiles=[]
    for slot,mode in [('albedo','RGB'),('normal','RGB'),('mask','RGBA')]:
        f=root/meta[slot]
        with Image.open(f) as image:
            assert image.size==(meta['size'],)*2 and image.mode==mode,(f,image.size,image.mode)
            d=np.array(image,np.float32)
        assert d.std(axis=(0,1)).max()>2.2,(name,slot,'uniforme')
        seams=[]
        for axis in [0,1]:
            disk=np.swapaxes(d,axis,0)
            internal=np.abs(disk[1:]-disk[:-1]).mean()
            border=np.abs(disk[0]-disk[-1]).mean()
            assert border <= internal*2.9+2.2,(name,slot,axis,border,internal)
            seams.append(round(float(border/max(internal,1e-6)),2))
        if slot=='normal':
            d=d/127.5-1
            assert np.min(d[...,2])>=0 and np.max(np.abs(np.linalg.norm(d,axis=2)-1))<.0075
        if slot=='mask':
            assert (d[...,2]==255).all()
            assert np.percentile(d[...,3],95)>np.percentile(d[...,3],5)
        count+=1
        size+=f.stat().st_size
        profiles.append(f'{slot}: {seams}')
    print(name+' | '+'; '.join(profiles))
print(f'{count} mapas validados; {size:,} bytes de texturas PNG')
