"""Verify the actual Resources packs (including Unity-space wheel transforms)."""
import argparse
from collections import Counter
from pathlib import Path
import io,struct,math
from coach import P,OUT
def inspect(name,lite,folder=OUT):
    path=folder/('Orla'+name+('Lite' if lite else '')+'.bytes')
    f=io.BytesIO(path.read_bytes())
    def get(fmt):
        spec=struct.Struct('<'+fmt)
        return spec.unpack(f.read(spec.size))
    magic,count=get('4sH')
    assert magic==b'CLV1' and 0<count<=32
    parts=Counter();points=[];tris=0
    pivots=[];chassis=[]
    axle=1.5 if name=='Executive' else 1.4
    for _ in range(count):
        k,p,x,y,z,n,m=get('BB3fHI')
        assert 0<=k<17 and x*x+y*y+z*z<16 and 3<=n<=18000 and 3<=m<=90000 and m%3==0
        assert p in ((1,2) if k in (8,9) else (3,4) if k in (10,11,12) else (0,))
        pivots.append((k,p,x,y,z))
        parts[k,p]+=1
        if k in (4,7):parts[k,'side',x>0]+=1
        vertices=[get('6h') for j in range(n)]
        for a,b,c,u,v,w in vertices:
            assert a*a+b*b+c*c<=16000000 and abs((u*u+v*v+w*w)/32767**2-1)<.002
            if p>=3:
                for zz in (-axle,axle):
                    points.append((a/1000+x+(.93 if p==4 else -.93),b/1000+y+.35,c/1000+z+zz))
                if k==10:assert (.171 if name in ('Duna','Serra') else .192)<math.hypot(b,c)/1000<.352
            else:points.append((a/1000+x,b/1000+y,c/1000+z))
        if k==8:
            # As duas chapas precisam chegar à dobradiça, sem invadir o arco.
            assert min(v[2] for v in vertices)==-543
            assert max(v[2] for v in vertices)==650
            assert all(v[0]*(1 if p==2 else -1)>0 for v in vertices)
        ids=get(str(m)+'H')
        if k in (7,10,11,12):
            # Espelhos, pneus, aros e freios não foram remodelados: o contrato
            # antigo inclui os eixos de giro e as peças ajustáveis da oficina.
            chassis.append((k,p,vertices,ids))
        assert max(ids)<n and len(set(ids))==n
        for i in range(0,m,3):
            a,b,c=[vertices[idx] for idx in ids[i:i+3]]
            d,e,g=[b[j]-a[j] for j in range(3)]
            h,j,l=[c[q]-a[q] for q in range(3)]
            normal=(e*l-g*j,g*h-d*l,d*j-e*h)
            for t in (a,b,c):
                assert sum(normal[q]*t[q+3] for q in range(3))>0
        tris+=m//3*(2 if p>=3 else 1)
    assert parts[16,0]==int(name in ('Vento','Duna','Samba','Furia','Falcao','Lince'))
    assert not f.read()
    for k in (0,1,2,3,5,13,14,15):assert parts[k,0]==1
    for side in (0,1):
        for k in (4,7):assert parts[k,'side',bool(side)]==1
        for k in (8,9,10,11,12):assert parts[k,(1 if k<10 else 3)+side]==1
    bounds=[(round(min(axis),4),round(max(axis),4)) for axis in zip(*points)]
    assert all(-1.25<=x<=1.25 and -.003<=y<=2.2 and -2.4<=z<=2.4 for x,y,z in points),bounds
    assert bounds[1][0]<=.01 and bounds[2][0]<-2.1 and bounds[2][1]>2.1
    return tris,bounds,pivots,chassis

def check(name,lite,baseline=None):
    tris,bounds,pivots,chassis=inspect(name,lite)
    if baseline is not None:
        old,box,roots,anchors=inspect(name,lite,baseline)
        assert pivots==roots and chassis==anchors,(name,lite,'mudou uma fixação')
        # Volumes locais em metros, antes da mesma escala da carroceria em Unity.
        # A asa do Track sobe 63 mm, mas não ultrapassa a altura nominal da caixa (1,40 m).
        assert bounds[0]==box[0] and bounds[1][0]==box[1][0],(name,lite,bounds,box)
        assert bounds[1][1]<=(1.40 if name=='Track' else box[1][1]+.001)
        assert max(abs(a-b) for a,b in zip(bounds[2],box[2]))<.006
        assert tris<=old*(1.01 if lite else 1.04),(name,lite,tris,old)
    print(name+('Lite' if lite else ''),len(pivots),'parts',tris,'triangles',bounds)
    return tris
if __name__=='__main__':
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument('--baseline',type=Path,help='Pasta com as 24 malhas CLV1 antes da remodelagem')
    ref=args.parse_args().baseline
    mobile=detail=0
    for name in P:
        low=check(name,True,ref)
        high=check(name,False,ref)
        assert low<.4*high
        mobile+=low
        detail+=high
    print('All',len(P)*2,'model packs OK:',mobile,'Lite triangles,',detail,'detailed triangles')

