"""Verify the actual Resources packs (including Unity-space wheel transforms)."""
from collections import Counter
import io,struct,math
from coach import P,OUT
def check(name,lite):
    path=OUT/('Orla'+name+('Lite' if lite else '')+'.bytes')
    f=io.BytesIO(path.read_bytes())
    def get(fmt):
        spec=struct.Struct('<'+fmt)
        return spec.unpack(f.read(spec.size))
    magic,count=get('4sH')
    assert magic==b'CLV1' and 0<count<=32
    parts=Counter();points=[];tris=0
    axle=1.5 if name=='Executive' else 1.4
    for _ in range(count):
        k,p,x,y,z,n,m=get('BB3fHI')
        assert 0<=k<17 and x*x+y*y+z*z<16 and 3<=n<=18000 and 3<=m<=90000 and m%3==0
        assert p in ((1,2) if k in (8,9) else (3,4) if k in (10,11,12) else (0,))
        parts[k,p]+=1
        if k in (4,7):parts[k,'side',x>0]+=1
        vertices=[get('6h') for j in range(n)]
        for a,b,c,u,v,w in vertices:
            assert a*a+b*b+c*c<=16000000 and abs((u*u+v*v+w*w)/32767**2-1)<.002
            if p>=3:
                for zz in (-axle,axle):
                    points.append((a/1000+x+(.93 if p==4 else -.93),b/1000+y+.35,c/1000+z+zz))
                if k==10:assert (.171 if name=='Duna' else .192)<math.hypot(b,c)/1000<.352
            else:points.append((a/1000+x,b/1000+y,c/1000+z))
        ids=get(str(m)+'H')
        assert max(ids)<n and len(set(ids))==n
        for i in range(0,m,3):
            a,b,c=[vertices[idx] for idx in ids[i:i+3]]
            d,e,g=[b[j]-a[j] for j in range(3)]
            h,j,l=[c[q]-a[q] for q in range(3)]
            normal=(e*l-g*j,g*h-d*l,d*j-e*h)
            for t in (a,b,c):
                assert sum(normal[q]*t[q+3] for q in range(3))>0
        tris+=m//3*(2 if p>=3 else 1)
    assert parts[16,0]==int(name in ('Vento','Duna','Samba'))
    assert not f.read()
    for k in (0,1,2,3,5,13,14,15):assert parts[k,0]==1
    for side in (0,1):
        for k in (4,7):assert parts[k,'side',bool(side)]==1
        for k in (8,9,10,11,12):assert parts[k,(1 if k<10 else 3)+side]==1
    bounds=[(round(min(axis),4),round(max(axis),4)) for axis in zip(*points)]
    assert all(-1.25<=x<=1.25 and -.003<=y<=2.2 and -2.4<=z<=2.4 for x,y,z in points),bounds
    assert bounds[1][0]<=.01 and bounds[2][0]<-2.1 and bounds[2][1]>2.1
    print(path.name, count,'parts',tris,'triangles',bounds)
    return tris
if __name__=='__main__':
    for name in P:assert check(name,True)<check(name,False)
    print('All 24 model packs OK')

