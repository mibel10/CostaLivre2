"""Ateliê Santa Luz. Geração offline de malhas CLM2: +Y para cima, +Z frente, metros.
Cada superfície é agregada pela combinação acabamento/cor/pivô. Não produz colisores.
Uso na raiz: python3 Tools/CostaCarros/atelie.py
"""
from coach import Part, OUT, unit, add, sub, mul, dot, cross, wire, bridge, shape, lerp, mix, clamp
from math import sin, cos, radians, pi, sqrt
from pathlib import Path
from collections import OrderedDict
import struct, hashlib, io, sys

DOIS_PI=2*pi
NORMAL,VIDRO,PINTURA,METAL,BORRACHA,TECIDO,CRISTAL,VIDRACA,JEANS,COURO=range(10)
ORIGEM=(0,0,0)
A="aab6bc"; I="ece4ca"; E="161f2a"; D="30383d"; B="1b3e57"; C="e65e3c"; V="43787c"; P="14181b"; W="a4653d"
def serial(text):
    raw=text.encode('utf8')
    assert 0<len(raw)<128
    return bytes([len(raw)])+raw
def rgba(c):
    if c is None:return (0,0,0,0)
    return tuple(bytes.fromhex(c if len(c)>6 else c+'ff'))
def cor_fixa(c):
    return bytes(c).hex() if c is not None else None

class Modelo:
    def __init__(self,nome,projecao_uv=None):
        self.nome=nome
        self.projecao_uv=projecao_uv
        self.faces=OrderedDict()
    def tinta(self,nome,cor=None,tipo=NORMAL,eixo=0,pivo=ORIGEM):
        chave=(nome,rgba(cor),tipo,eixo,tuple(pivo))
        if chave not in self.faces:self.faces[chave]=Part(pivo)
        return self.faces[chave]
    def pacote(self):
        assert 0<len(self.faces)<=32
        arq=bytearray(serial(self.nome)+bytes([len(self.faces)]))
        for (nome,cor,tipo,eixo,pivo),peca in self.faces.items():
            vertices,ids=peca.data()
            # Atribui UV por face no plano dominante. Separam-se os vértices onde
            # o plano muda: tangentes nunca dependem de UV degenerada.
            v={};tri=[]
            for i in range(0,len(ids),3):
                a,b,c=qs=[vertices[j] for j in ids[i:i+3]]
                n=cross(sub(b[:3],a[:3]),sub(c[:3],a[:3]))
                axis=max(range(3),key=lambda x:abs(n[x]))
                assert n[axis]
                uv = self.projecao_uv(axis,qs) if self.projecao_uv is not None else None
                for j,q in enumerate(qs):
                    u,w = uv[j] if uv is not None else (q[(axis+1)%3],q[(axis+2)%3])
                    key=(*q,u,w)
                    tri.append(v.setdefault(key,len(v)))
            assert 2<len(v)<48000 and 0<len(tri)<=65535, (self.nome,nome,len(v),len(tri))
            arq.extend(serial(nome))
            arq.extend(struct.pack('<BB4B3fHH',eixo,tipo,*cor,*pivo,len(v),len(tri)))
            arq.extend(b''.join(struct.pack('<8h',*t) for t in v))
            arq.extend(struct.pack('<%dH'%len(tri),*tri))
        return bytes(arq)

def meta(arquivo):
    sidecar=Path(str(arquivo)+'.meta')
    if sidecar.is_file():return
    guid=hashlib.sha256(('br.costa.santaluz:'+arquivo.name).encode()).hexdigest()[:32]
    sidecar.write_text(f'fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
def gravar(nome,*modelos):
    assert 0<len(modelos)<129
    assert len(set(m.nome for m in modelos))==len(modelos)
    arquivo=OUT/('Atelie'+nome+'.bytes')
    arquivo.parent.mkdir(exist_ok=True,parents=True)
    dados=struct.pack('<4sH',b'CLM2',len(modelos))+b''.join(m.pacote() for m in modelos)
    assert len(dados)<300*1024,(nome,len(dados))
    arquivo.write_bytes(dados);meta(arquivo)
    print(nome,len(modelos),'modelos',len(dados),'bytes')
    return dados

def abrir(buf):
    f=io.BytesIO(buf)
    def ler(fmt):
        fmt='<'+fmt
        return struct.unpack(fmt,f.read(struct.calcsize(fmt)))
    def nome():return f.read(ler('B')[0]).decode('utf8')
    magic,count=ler('4sH')
    assert magic==b'CLM2' and count in range(1,129)
    packs={}
    for _ in range(count):
        label=nome()
        assert label not in packs
        pieces=packs[label]=[];num=ler('B')[0];assert 0<num<=32
        for j in range(num):
            kind=nome()
            k,finish,r,g,b,a,x,y,z,n,m=ler('BB4B3fHH')
            assert k<=8 and finish<=9 and 2<n<48000 and 0<m and m%3==0
            v=[ler('8h') for i in range(n)]
            indices=ler('%dH'%m)
            assert len(set(indices))==n and max(indices)<n
            for q in v:assert abs(dot(q[3:6],q[3:6])/32767**2-1)<.002
            for i in range(0,m,3):
                aa,bb,cc=[v[t]for t in indices[i:i+3]]
                N=cross(sub(bb[:3],aa[:3]),sub(cc[:3],aa[:3]))
                assert all(dot(N,vert[3:6])>0 for vert in (aa,bb,cc)),(label,kind,i)
                x0,y0=aa[6:];x1,y1=bb[6:];x2,y2=cc[6:]
                assert (x1-x0)*(y2-y0)!=(y1-y0)*(x2-x0),(label,kind,i,'uv')
            pieces.append((kind,k,finish,(r,g,b,a),(x,y,z),v,indices))
    assert not f.read()
    return packs

# Pontos de seção XY que avançam ao longo de Z; oito ombros ou elipse.
def casco(p,estacoes,n=8,q=.56,tag=None):
    aneis=[];somas=[]
    for z,x,y,rx,ry,*incl in estacoes:
        def perfil(a):
            def pot(v):return (1 if v>=0 else -1)*abs(v)**q
            fy=pot(sin(a));fx=pot(cos(a))
            return x+rx*fx*(1+(incl[0] if incl else 0)*fy),y+ry*fy,z
        aneis.append([perfil(DOIS_PI*j/n)for j in range(n)])
        somas.append((x,y,z))
    for i,(a,b) in enumerate(zip(aneis,aneis[1:])):
        for j in range(n):
            k=(j+1)%n
            hint=sub(lerp(a[j],a[k],.5),somas[i])
            p.face([a[j],a[k],b[k],b[j]],hint,tag)
    p.face(aneis[0],(0,0,-1));p.face(aneis[-1],(0,0,1))
def pod(p,c,s,n=10,q=.61,tag=None):
    x,y,z=c;a,b,d=(v*.5 for v in s)
    casco(p,[(z+d*t,x,y,a*r,b*r) for t,r in [(-1,.44),(-.73,.86),(0,1),(.73,.86),(1,.44)]],n,q,tag)
def torno(p,c,perfil,n=12,eixo=1,tag=None,arco=(0,DOIS_PI),caps=False):
    a=eixo;b=(a+1)%3;d=(a+2)%3
    def v(t,h,r):
        pos=list(c);pos[a]+=h;pos[b]+=r*cos(t);pos[d]+=r*sin(t);return tuple(pos)
    def dir(t,h,r):
        pos=[0]*3;pos[a]=h;pos[b]=r*cos(t);pos[d]=r*sin(t);return tuple(pos)
    for i in range(n):
        t=mix(*arco,i/n);u=mix(*arco,(i+1)/n)
        for j,((h,r),(H,R)) in enumerate(zip(perfil,perfil[1:])):
            # A seção contorna o material: eixo crescente = normal externa.
            p.face([v(t,h,r),v(u,h,r),v(u,H,R),v(t,H,R)],dir((t+u)/2,r-R,H-h),tag)
    if caps:
        for j,sign in ((0,-1),(-1,1)):
            p.face([v(mix(*arco,i/n),*perfil[j]) for i in range(n)],dir(0,sign,0))
def aro(p,c,h,r,g,n=16,eixo=0,arco=(0,DOIS_PI),tag=None):
    perfil=[(-h,r-g),(-h,r),(h,r),(h,r-g),(-h,r-g)]
    torno(p,c,perfil,n,eixo,tag,arco)
def haste(p,a,b,r,R=None,n=7,tag=None):
    t=unit(sub(b,a))
    v=unit(cross(t,(0,1,0) if abs(t[1])<.87 else (1,0,0)));w=cross(t,v)
    def dir(j):return add(mul(v,cos(DOIS_PI*j/n)),mul(w,sin(DOIS_PI*j/n)))
    a0=[add(a,mul(dir(j),r)) for j in range(n)];b0=[add(b,mul(dir(j),r if R is None else R)) for j in range(n)]
    for j in range(n):
        k=(j+1)%n
        p.face([a0[j],a0[k],b0[k],b0[j]],dir(j+.5),tag)
    p.face(a0,mul(t,-1));p.face(b0,t)
def bloco(p,c,s,ar=.14):
    x,y,z=c;w,h,d=[v*.5 for v in s];l=min(w,h)*ar
    def anel(z):
        return [(x+a,y+b,z) for a,b in [(-w+l,-h),(w-l,-h),(w,-h+l),(w,h-l),(w-l,h),(-w+l,h),(-w,h-l),(-w,-h+l)]]
    a,b=anel(z-d),anel(z+d)
    for j in range(8):
        k=(j+1)%8
        p.face([a[j],a[k],b[k],b[j]],(a[k][1]-a[j][1],a[j][0]-a[k][0],0))
    p.face(a,(0,0,-1));p.face(b,(0,0,1))
def curva(p,pts,r,n=6,tag=None):wire(p,pts,r,n,tag)
def painel(p,points,hint,thickness):
    shift=mul(unit(hint),thickness)
    back=[sub(q,shift) for q in points];p.face(points,hint);p.face(back,mul(hint,-1))
    mean=tuple(sum(axis)/len(points) for axis in zip(*points))
    for i,v in enumerate(points):
        j=(i+1)%len(points)
        p.face([v,back[i],back[j],points[j]],sub(lerp(v,points[j],.5),mean))
def normalizar(p,s=(1,1,1)):
    pts=[v for abc,_,_ in p.faces for v in abc];axis=list(zip(*pts))
    lob=[min(a) for a in axis];hib=[max(a) for a in axis]
    novo=Part(ORIGEM)
    def norm(pt):return tuple(s[i]*((v-lob[i])/(hib[i]-lob[i])-.5) if hib[i]!=lob[i] else 0 for i,v in enumerate(pt))
    for abc,normal,grupo in p.faces:
        novo.face([norm(v) for v in abc],tuple(normal[i]*(hib[i]-lob[i])/s[i] for i in range(3)),grupo)
    p.faces=novo.faces;p.sums=novo.sums

