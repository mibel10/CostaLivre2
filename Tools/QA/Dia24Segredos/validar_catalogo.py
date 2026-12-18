#!/usr/bin/env python3
"""Checagens de metadados, terreno base e distâncias; não substitui Player/NavMesh."""
import re, math, pathlib, sys
root=pathlib.Path(sys.argv[1]) if len(sys.argv)>1 else pathlib.Path(__file__).resolve().parents[3]
source=(root/'Assets/HarborPrototype/CostaSegredos24.cs').read_text()
items=[]
for x,y,z,name,en,pt,enp,pay,veh in re.findall(r'new\((-?[\d.]+)f?,(-?[\d.]+)f?,\s*(-?[\d.]+)f?,\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*(\d+)(?:,\s*(\d+))?\)',source):
    items.append((float(x),float(y),float(z),name,en,pt,enp,int(pay),int(veh or -1)))
assert len(items)==20, len(items)
assert [x[8] for x in items[:3]]==[16,21,27] and all(x[8]==-1 for x in items[3:])
assert len(set(x[3] for x in items)) == len(set(x[4] for x in items)) == 20
assert all(0<=x[7]<=2500 and x[5] and x[6] for x in items)
def reg(x,z):
    if -152<=x<=78 and 22<=z<=168 or -152<=x<=-25 and -72<=z<=22: return 'S'
    for c,n in ((265,'C'),(495,'A'),(721,'V')):
        if -104<=x<=50 and c-65<=z<=c+65:return n
    return None
regions=[reg(x,z) for x,y,z,*_ in items]
assert all(r is not None for r in regions),regions
assert all(not (-87<=x<=-59 and 502<=z<=519) for x,y,z,*_ in items), 'posição dentro de prédio Office fechado'
assert all(regions.count(r)==5 for r in 'SCAV'), regions
for i,a in enumerate(items):
    for j,b in enumerate(items[:i]):
        assert math.dist((a[0],a[2]), (b[0],b[2]))>=5, (i,j)
assert 'solid: true' not in source
print('20/20 IDs estáveis, pistas e terreno base; 4 distritos x5, 3 recompensas de veículo, sem collider em visuais.')
print('Não verifica NavMesh, colisores de vizinhança, persistência nem Unity Player.')
