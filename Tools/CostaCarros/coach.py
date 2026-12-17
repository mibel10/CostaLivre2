"""Atelier Orla • original CL2 vehicle lofts. Python 3; metres, +Y up, +Z front."""
from math import *
from collections import defaultdict
from pathlib import Path
import struct,sys
OUT=Path(__file__).resolve().parents[2]/'Assets/HarborPrototype/Resources/Harbor'
# Rear face, shoulders, belt, nose, crown and its posts, width, flare, spokes
P={
 'Sedan':    (.899,.994,.97,.922,.894,.716,1.458,-1.681,-.797,.232,1.146,.674,.053,.984,5),
 'Arraia':   (.764,.957,.81,.754,.833,.49,1.185,-1.235,-.519,.318,1.297,.671,.111,1.012,5),
 'Compact':  (.979,1.026,.982,.930,.884,.773,1.478,-2.023,-1.54,.337,1.235,.753,.061,.973,4),
 'Executive':(.873,.963,.985,.954,.913,.761,1.449,-1.712,-1.125,.086,.929,.717,.034,.983,10),
 'Super':    (.865,.982,.846,.803,.865,.594,1.252,-1.822,-.881,.026,1.012,.674,.086,.996,6),
 'Track':    (.783,.967,.818,.787,.826,.558,1.219,-1.382,-.735,.29,1.219,.627,.095,1.012,7),
 'Kombi':    (1.166,1.235,1.236,1.23,1.224,1.104,1.971,-2.075,-1.945,1.64,1.986,.830,.019,.977,5),
 'Voluta':   (.795,.957,.85,.81,.852,.61,1.239,-1.801,-.593,.163,1.03,.623,.104,.981,5),
 'Vertice':  (.862,.991,.834,.78,.853,.52,1.205,-1.798,-.899,.008,1.083,.577,.102,1.016,6),
 'Vento': (.884,1.021,.857,.802,.848,.506,1.158,-1.68,-.696,.294,1.392,.632,.108,1.015,5),
 'Duna': (1.089,1.103,1.121,1.108,1.126,1.018,1.732,-.718,-.552,.41,1.202,.775,.073,1.014,6),
 'Samba': (.873,1.031,.948,.899,.943,.808,1.385,-1.938,-.794,.045,.875,.615,.078,.977,5),
 'Furia': (.855,.970,.842,.792,.870,.600,1.240,-1.850,-.830,-.045,1.060,.690,.078,1.000,7),
 'Corvo': (.825,.952,.830,.770,.845,.550,1.200,-1.860,-.860,-.100,.990,.655,.090,1.010,6),
 'Falcao':(.875,.995,.858,.810,.875,.625,1.305,-1.720,-.800,.100,1.330,.665,.070,.998,5),
 'Lince': (.905,1.020,.940,.885,.905,.770,1.360,-1.950,-1.420,.200,1.220,.740,.062,.985,5),
 'Brasa': (1.005,1.045,1.020,.955,.910,.800,1.490,-2.030,-1.500,.300,1.250,.760,.060,.978,4),
 'Vila':  (.895,1.010,.955,.900,.885,.720,1.455,-1.740,-.950,.220,1.160,.675,.052,.988,5),
 'Serra': (1.100,1.200,1.160,1.100,1.140,.955,1.735,-2.030,-1.620,.450,1.320,.800,.066,1.015,5)}
names=['Sculpted body','Glazing','Graphite','Satin','Headlight','Tail light','Roof ivory','Mirror','Door skin','Door seal','Tire','Alloy rim','Brake disc','Deformable front trim','Deformable rear trim','Interior','Body stripe']
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def add(a,b):return tuple(x+y for x,y in zip(a,b))
def mul(a,b):return tuple(x*b for x in a)
def dot(a,b):return sum(x*y for x,y in zip(a,b))
def cross(a,b):return a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]
def unit(a):return mul(a,1/max(1e-10,sqrt(dot(a,a))))
def mix(a,b,t):return a+(b-a)*t
def lerp(a,b,t):return tuple(mix(x,y,t) for x,y in zip(a,b))
def clamp(x):return min(1,max(0,x))
def curve(pts,x):
    def slope(i):
        if i==0 or i==len(pts)-1:return 0
        a,b,c=pts[i-1:i+2];l=(b[1]-a[1])/(b[0]-a[0]);r=(c[1]-b[1])/(c[0]-b[0])
        return 2*l*r/(l+r) if l*r>0 else 0
    for i,((xa,ya),(xb,yb)) in enumerate(zip(pts,pts[1:])):
        if x<=xb:
            h=xb-xa;t=clamp((x-xa)/h)
            return mix(ya,yb,t*t*(3-2*t))+h*t*(1-t)*((1-t)*slope(i)-t*slope(i+1))
    return pts[-1][1]
class Part:
    def __init__(self,pivot):
        self.pivot=pivot;self.faces=[];self.sums=defaultdict(lambda:(0.,0.,0.))
    def face(self,points,hint,g=None):
        points=[tuple(round(v*1000) for v in sub(p,self.pivot)) for p in points]
        for i in range(1,len(points)-1):
            a,b,c=points[0],points[i],points[i+1];n=cross(sub(b,a),sub(c,a))
            if dot(n,n)<1:continue
            if dot(n,hint)<0:b,c=c,b;n=mul(n,-1)
            n=unit(n)
            if g!=None:
                for q in (a,b,c):self.sums[q,g]=add(self.sums[q,g],n)
            self.faces.append(((a,b,c),n,g))
    def data(self):
        vi={};tris=[]
        for abc,n,g in self.faces:
            for p in abc:
                normal=unit(self.sums[p,g]) if g!=None else n
                if dot(normal,n)<.52:normal=n
                key=(*p,*(round(v*32767) for v in normal))
                tris.append(vi.setdefault(key,len(vi)))
        return list(vi),tris
def wire(target,pts,r,segments=5,tag=None):
    rings=[];q=None
    for i,p in enumerate(pts):
        t=unit(sub(pts[min(i+1,len(pts)-1)],pts[max(i-1,0)]))
        if q is None:q=(0,1,0) if abs(t[1])<.9 else (1,0,0)
        u=unit(cross(t,q));q=unit(cross(u,t))
        rings.append([add(p,add(mul(u,r*cos(2*pi*k/segments)),mul(q,r*sin(2*pi*k/segments)))) for k in range(segments)])
    for i,(a,b) in enumerate(zip(rings,rings[1:])):
        for j in range(segments):
            k=(j+1)%segments
            target.face([a[j],a[k],b[k],b[j]],sub(a[j],pts[i]),tag)
    target.face(rings[0],sub(pts[0],pts[1]));target.face(rings[-1],sub(pts[-1],pts[-2]))
def bridge(target,a,b,hint,g=None):
    for i in range(len(a)-1):target.face([a[i],a[i+1],b[i+1],b[i]],hint,g)
def shape(target,rows,bevel=True):
    rings=[]
    corners=([(-.78,0),(.78,0),(1,.2),(1,.78),(.82,1),(-.82,1),(-1,.78),(-1,.2)]
             if bevel else [(-1,0),(1,0),(1,1),(-1,1)])
    for z,rx,y0,y1,x in rows:
        rings.append([(x+rx*i,mix(y0,y1,j),z) for i,j in corners])
    for a,b in zip(rings,rings[1:]):
        for i in range(len(a)):
            k=(i+1)%len(a)
            target.face([a[i],a[k],b[k],b[i]],(a[k][1]-a[i][1],a[i][0]-a[k][0],0))
    target.face(rings[0],(0,0,-1));target.face(rings[-1],(0,0,1))
def car(name,light=False):
    rear,rh,br,bf,fh,nose,roof,cb,rb,rf,cf,rw,flare,w,spokes=P[name]
    manta=name=='Arraia';blade=name=='Vertice';vento=name=='Vento'
    hyper=manta or blade or vento
    tourer=name=='Super';circuit=name=='Track';berlinetta=name=='Voluta'
    coupe=tourer or circuit or berlinetta
    sport=coupe or hyper
    duna=name=='Duna';retro=name=='Samba'
    track=name in ('Arraia','Track','Vertice')
    van=name=='Kombi';lux=name=='Executive';hatch=name in ('Compact','Brasa','Lince')
    furia=name=='Furia';corvo=name=='Corvo';falcao=name=='Falcao';lince=name=='Lince'
    brasa=name=='Brasa';vila=name=='Vila';suv=name=='Serra';sedan=name in ('Sedan','Vila')
    modern=furia or corvo or falcao or lince
    sport=sport or modern
    stripe_style=vento or duna or retro or furia or falcao or lince
    axle=1.5 if lux else 1.4
    parts={}
    def part(kind,parent=0,pivot=(0,0,0)):
        k=(kind,parent,pivot)
        if k not in parts:parts[k]=Part(pivot)
        return parts[k]
    body,glass,black,alloy,red,inside=[part(i) for i in (0,1,2,3,5,15)]
    upper=part(6) if van else body
    L=2.185;R=.409;floor=.168 if sport else .274 if duna else .252 if suv else .216
    # Mede-se sempre no mesmo chassi. Pilares, vidros e capô compartilham
    # uma única superfície; não escalar rodas, bancos ou a porta animada.
    def width(z):
        return curve([(-L,w-(.098 if van else .156)),(-1.975,w+.003),(-axle,w+flare),(-.615,w+.002),(.16,w-.007),(.74,w+.011),(axle,w+flare*.83),(1.899,w-.006),(L,w-(.09 if van else .185))],z)
    def height(z):
        return curve([(-L,rear),(-axle,rh),(-.63,br),(.41,bf),(axle,fh),(L,nose)],z)
    def center(z):
        return height(z)+(.018 if van else .010)-(.104 if sport else .038)*exp(-((z-axle)/.56)**2)-(.03 if not van else 0)*exp(-((z+axle)/.6)**2)
    def edge(z):return width(z)*(.883 if van else .817 if not sport else .754)
    # Nervura estampada: nasce nivelada com o para-brisa, acompanha o ombro
    # e volta a zero antes da frente. Compartilhada pelos frisos e pela chapa.
    def vinco(x,z):
        if z<=cf or z>=L or van:return 0
        t=(z-cf)/(L-cf)
        a=abs(x)/width(z)
        line=mix(.59,.45,t)
        if coupe:
            # Vala do Track, dupla corcova do Voluta e nervura central do GT.
            lip=mix(.29,.47,t) if circuit else mix(.51,.32,t)
            depth=-.069 if circuit else .048 if berlinetta else .022
            spine=.054 if tourer else .021 if circuit else -.023
            return sin(pi*t)*(depth*exp(-((a-lip)/.157)**2)+spine*exp(-(a/.227)**2))
        if modern:
            # Nervura media dos tres volumes novos: V10, V12, cupê e hatch GT.
            lip=mix(.34,.47,t) if corvo else mix(.40,.34,t)
            depth=.052 if corvo else .038 if furia else .032 if falcao else .024
            spine=.060 if corvo else .044 if furia else .030 if falcao else .022
            return sin(pi*t)*(depth*exp(-((a-lip)/.121)**2)+spine*exp(-(a/.164)**2))
        if hyper:
            # Os dois canais mergulham nas pontas da asa no Arraia. Vértice
            # é uma quilha única; Vento tem ombros facetados e centro plano.
            keel=.067 if blade else -.035 if manta else .012
            channel=mix(.36,.22,t) if blade else mix(.53,.36,t)
            return sin(pi*t)*(keel*exp(-(a/.178)**2)-.054*exp(-((a-channel)/.142)**2)
                               +(.078 if manta else .041)*exp(-((a-.652)/.136)**2))
        return sin(pi*t)*((.043 if duna else .021)*exp(-((a-line)/.115)**2)
                           -.008*exp(-((a-line-.145)/.095)**2))
    def panel(x,z):
        a=abs(x)/width(z)
        return curve([(0,center(z)),(.43,center(z)-.008),(.68,height(z)-.013),(.85,height(z)),(.947,height(z)-.023),(1,height(z)-.095)],a)+vinco(x,z)
    steps=8 if light else 16
    stations={-L,-2.106,-1.969,-.891,-.543,-.065,.312,.65,.88,1.983,2.105,L,cb,cf}
    for a in (-axle,axle):
        for i in range(steps+1):stations.add(a+R*cos(pi*i/steps))
    stations=sorted({round(z,6) for z in stations})
    def across(z,s,arch):
        d=abs(abs(z)-axle)
        bot=.35+sqrt(max(0,R**2-d**2)) if arch else floor
        x=width(z);y=height(z);h=max(y-.090,bot+.009)
        ratio=clamp((bot-floor)/.27)
        # Duas dobras se encontram no arco. O vinco acompanha a porta animada.
        waist=clamp(1-(z/1.026)**4) * (1-ratio)
        depth=(.076 if sport else .036 if duna else .019 if van else .031)*waist
        cusp=mix(.51,.33,clamp(.5+.52*z))
        shoulder=(.025 if sport else .021 if lux else .014)*waist
        if coupe:
            depth*=1.24 if circuit else 1.06 if berlinetta else .66
            shoulder*=.85 if tourer else 1.54
            cusp=mix(.51,.27 if circuit else .45,clamp(.5+.55*z))
        if hyper:
            depth*=1.71 if manta else 1.33
            cusp=mix(.61,.24 if blade else .33,clamp(.5+.59*z))
            shoulder*=1.46 if vento else 1.18
        if modern:
            # Laterais mais marcadas nos dois supercarros e no cupê RWD.
            depth*=1.34 if corvo else 1.20 if furia else 1.08 if falcao else .94
            shoulder*=1.32 if corvo else 1.24 if furia else 1.13 if falcao else 1.05
            cusp=mix(.58,.27 if corvo else .32 if furia else .38,clamp(.5+.56*z))
        if not sport:
            # Ombro alto e cintura fina no cupê; porta alta no utilitário.
            depth*=1.69 if retro else 1.3 if hatch else .65 if van else 1.12
            cusp=mix(.525,.48,clamp(.5+.5*z)) if van or duna else mix(.57,.3,clamp(.5+.5*z))
        return [(s*(x-.048*(1-ratio)),bot,z),(s*(x-.016*(1-ratio)+shoulder),mix(bot,h,.12),z),(s*(x-.028*(1-ratio)-depth),mix(bot,h,cusp),z),
                (s*(x-.004+shoulder*.35),mix(bot,h,.76),z),(s*x,h,z),(s*(x-.009),mix(h,y,.54),z),(s*x*.947,y-.023,z),
                (s*x*.85,y,z),(s*edge(z),panel(edge(z),z),z)]
    for s in [-1,1]:
        parent=1 if s<0 else 2
        dr=part(8,parent);seal=part(9,parent)
        for a,b in zip(stations,stations[1:]):
            z=(a+b)/2;inDoor=-.543<z<.65
            arch=abs(abs(z)-axle)<=R
            A=across(a,s,arch);B=across(b,s,arch)
            for k in range(8):
                target=dr if inDoor and 1<=k<7 else body
                hint=(s*(1 if k<5 else .27),.075 if k<5 else 1.,0)
                target.face([A[k],A[k+1],B[k+1],B[k]],hint,'hull'+str(k//3))
            if arch:
                def well(p):return (s*.694,p[1]-.01,p[2])
                a0,b0=A[0],B[0];aa,bb=well(a0),well(b0)
                black.face([a0,b0,bb,aa],(0,-1,(-axle if z<0 else axle)-z),'arch')
                black.face([aa,bb,(s*.694,floor,b),(s*.694,floor,a)],(s,0,0))
            else:inside.face([A[0],B[0],(0,floor,b),(0,floor,a)],(0,-1,0))
            if duna and z<cb:
                def tray(z):
                    lip=panel(edge(z),z)
                    return [(0,.735,z),(s*.70,.735,z),(s*.716,lip-.021,z),(s*edge(z),lip,z)]
                bridge(black,tray(a),tray(b),(s*-1,.4,0),'bed')
            elif not cb<z<cf:
                def deck(z):
                    xs=[s*edge(z)*f for f in ([0,.45,.72,1] if light else [0,.21,.395,.525,.68,.815,.925,1])]
                    return [(x,panel(x,z),z) for x in xs]
                bridge(body,deck(a),deck(b),(0,1,0),'deck')
            else:
                inside.face([(0,.38,a),(0,.38,b),(s*.77,.38,b),(s*.77,.38,a)],(0,1,0))
                if not inDoor:inside.face([A[-1],B[-1],(s*.77,.38,b),(s*.77,.38,a)],(-s,0,0))
                else:seal.face([A[7],B[7],(s*.881,.32,b),(s*.881,.32,a)],(-s,0,0))
        for a in (-axle,axle):
            for side in [-1,1]:
                z=a+side*R;A=across(z,s,True);B=across(z,s,False)
                black.face([B[0],A[0],(s*.694,.35,z),(s*.694,floor,z)],(0,0,-side))
                bridge(body,A[:5],B[:5],(s,0,0))
            pts=[(s*(width(z)+.002),.35+R*sin(pi*i/steps),z) for i in range(steps+1) for z in [a+R*cos(pi*i/steps)]]
            if not light:wire(black,pts,.009,4,'lip')
        for z in (-.543,.65):
            p=across(z,s,False)
            wire(seal,[(a+s*.003,b,c) for a,b,c in p[1:8]],.006 if sport else .007,3)
        if not light:
            if not sport and not van and not duna and not retro:
                # Rear door cut and handle follow the shoulder, not the wheel.
                wire(black,[(s*(width(z)+.003),y,z) for z,y in [(-.91,.276),(-.91,.51),(-1.07,.732),(-1.17,height(-1.17)-.079)]],.006,3)
                shape(black,[(-1.016,.012,.787,.816,s*(width(-1.016)+.006)),(-.884,.013,.788,.815,s*(width(-.884)+.006))])
            yh=.76 if not sport else min(.76,height(-.26)-.105)
            shape(seal,[(-.356,.012,yh-.012,yh+.012,s*(width(-.356)+.006)),(-.325,.019,yh-.019,yh+.019,s*(width(-.325)+.012)),(-.183,.011,yh-.013,yh+.013,s*(width(-.183)+.009))])
        if not sport:
            # Friso de proteção com retorno na soleira: cada trecho fica
            # solidário à sua própria peça na abertura da porta.
            for a,b in zip(stations,stations[1:]):
                if a<-.9 or b>.9:continue
                movable=-.543<(a+b)*.5<.65
                mounting=seal if movable else black
                def molding(z):
                    section=across(z,s,False)
                    h=.70 if hatch or van else .44 if duna else .22 if retro else .56
                    thickness=.14 if hatch or duna else .052 if lux or retro else .088
                    return [add(lerp(section[1],section[2],u),(s*dx,0,0))
                            for u,dx in [(h,-.006),(h+.007,.025),(h+thickness,.023),(h+thickness+.019,-.004)]]
                A,B=molding(a),molding(b)
                if light:
                    mounting.face([A[1],A[2],B[2],B[1]],(s,0,0))
                    continue
                for j,ny in enumerate((-1,0,1)):
                    mounting.face([A[j],A[j+1],B[j+1],B[j]],(s*.4,ny,0))
                if a in (-.891,-.543,.65):mounting.face(A,(0,0,-1))
                if b in (-.543,.65,.88):mounting.face(B,(0,0,1))
        end=axle-R-.016
        shape(black,[(-end,.043,floor-.012,floor+.08,s*(width(-end)-.041)),(-.52,.048,floor-.01,floor+.042,s*(w-.035)),(.54,.049,floor-.01,floor+.051,s*(w-.034)),(end,.042,floor-.006,floor+.097,s*(width(end)-.038))],not (sport and light))
        # O friso inferior é desenhado por categoria, não escalado junto da porta.
        if sport:
            shape(black,[(-.956,.023,.175,.256,s*(w-.004)),(-.707,.048,.167,.221,s*(w+.018)),
                (.494,.035,.163,.193,s*(w+.014)),(.948,.018,.177,.259,s*(w-.017))],not (sport and light))
            # Lâmina suspensa acompanha o recorte da tomada de ar traseira.
            if (vento or manta) and not light:
                for j in range(3):
                    h=.394+j*.092
                    shape(inside,[(-.948,.012,h-.023,h-.004,s*(width(-.948)+.034)),
                        (-.798,.022,h-.02,h+.022,s*(width(-.798)+.048)),
                        (-.666,.011,h+.006,h+.033,s*(width(-.666)+.035))])
        elif (lux or retro or van) and not light:
            wire(upper if van else alloy,[(s*(w+.005),floor+.084,z) for z in (-.957,-.70,.74,.957)],.012,4)
        if duna:
            # Protective arches, kick rails and swept bed rack.
            for az in (-axle,axle):
                lip=[(s*(width(z)+.017),.35+R*sin(pi*i/steps),z) for i in range(steps+1) for z in [az+R*cos(pi*i/steps)]]
                wire(black,lip,.031,5,'arch cover')
            shape(alloy,[(-.976,.039,.252,.288,s*.974),(-.80,.077,.248,.281,s*1.019),(.83,.077,.248,.281,s*1.019),(.965,.046,.253,.289,s*.975)])
            wire(black,[(s*.775,1.036,-1.53),(s*.765,1.09,-1.48),(s*.725,1.551,-.913),(s*.678,1.636,-.827),(s*.599,1.684,-.805),(0,1.684,-.805)],.046,6,'rack')
            wire(black,[(s*.73,1.08,-.8),(s*.68,1.63,-.815)],.044,6)
            wire(alloy,[(s*.768,1.112,-2.08),(s*.761,1.144,-1.883),(s*.756,1.132,-.733)],.018,5)
            if not light:
                for q in range(1,6):
                    x=q*.125*s
                    shape(inside,[(-2.105,.027,.734,.755,x),(-.71,.027,.734,.755,x)])
        if retro and not light:
            wire(alloy,[(s*(width(z)+.01),height(z)-.086,z) for z in stations if z<2.08],.011,4)
            for a in (-axle,axle):
                wire(alloy,[(s*(width(z)+.016),.35+R*sin(pi*i/steps),z) for i in range(steps+1) for z in [a+R*cos(pi*i/steps)]],.014,4)
            for j in range(3):
                z=-.864+.083*j
                wire(black,[(s*(width(z)+.009),.541,z),(s*(width(z+.051)+.013),.745,z+.051)],.017,4)
        if vento:
            pts=[(-.985,.262),(-.615,.376),(-.558,.58),(-.639,.687),(-.979,.807)]
            black.face([(s*(width(z)+.018),y,z) for z,y in pts],(s,0,0))
            wire(body,[(s*(width(z)+.025),y,z) for z,y in pts[:4]],.031,4)
            # A asa inferior cruza a porta: separe no eixo da dobradiça.
            for p,points in ((black,[(-.91,.238),(-.543,.255)]),
                             (seal,[(-.543,.255),(.32,.314),(.65,.385)]),
                             (black,[(.65,.385),(.915,.441)])):
                wire(p,[(s*(width(z)+.008),y,z) for z,y in points],.024,4,'asa')
            for j in range(2 if light else 4):
                z=-1.702+.139*j
                wire(black,[(s*x,panel(x,z)+.037,z) for x in (.686,.797,.908)],.024,4)
        elif coupe:
            # Boca e lábio do duto seguem a seção lateral; não sobrepor a porta.
            def scoop(z,v):
                flank=across(z,s,False)
                return add(lerp(flank[2],flank[3],v),(s*.045,0,0))
            rows=([(-.973,.0,.93),(-.681,.31,.81),(-.589,.6,.72)] if tourer else
                  [(-.974,-.33,1.23),(-.851,-.3,1.37),(-.655,.07,1.13),(-.592,.89,.95)] if circuit else
                  [(-.974,.19,1.37),(-.844,-.02,1.34),(-.727,.18,1.06),(-.579,.79,.83)])
            for (z,lo,hi),(z2,lo2,hi2) in zip(rows,rows[1:]):
                a,b,c,d=scoop(z,lo),scoop(z2,lo2),scoop(z2,hi2),scoop(z,hi)
                black.face([a,b,c,d],(s,0,0))
                # As bordas mergulham no paralama. Sem tampas flutuantes.
                for x0,x1,normal in ((a,b,(0,-1,0)),(d,c,(0,1,0))):
                    body.face([x0,x1,add(x1,(-s*.077,0,0)),add(x0,(-s*.077,0,0))],normal)
                if z==rows[0][0]:
                    body.face([a,d,add(d,(-s*.077,0,0)),add(a,(-s*.077,0,0))],(0,0,-1))
            wire(alloy if tourer else body,[scoop(z,lo) for z,lo,hi in rows],.016 if tourer else .023,4,'duto')
            if circuit and not light:
                for v in (.12,.48,.84):
                    wire(inside,[add(scoop(z,v),(s*.014,0,0)) for z in (-.962,-.826,-.680)],.017,4)
        elif manta or blade:
            # Boca trapezoidal multisseção apoiada no início do arco traseiro.
            flow=([(-.977,.229,.762,.009),(-.899,.253,.714,.056),(-.667,.354,.623,.064),
                   (-.59,.409,.593,.02)] if manta else
                  [(-.963,.317,.766,.011),(-.779,.404,.645,.047),(-.58,.538,.609,.014)])
            def flap(station):
                z,lo,hi,d=station
                x=width(z)
                return [(s*(x+dx),y,z) for dx,y in [(-.077,lo-.019),(d,lo),(d,hi),(-.047,hi+.021)]]
            for a,b in zip(flow,flow[1:]):
                A,B=flap(a),flap(b)
                for k in range(3):
                    (black if k==1 else body).face([A[k],A[k+1],B[k+1],B[k]],(s*.33,k-1,0))
            body.face(flap(flow[-1]),(0,0,1))
            if not light:
                wire(body,[flap(row)[2] for row in flow],.022,5,'aba')
            if blade:
                # Cantos das caixas frontais, longe da porta.
                for j in range(1 if light else 3):
                    z=.727+.076*j
                    wire(black,[(s*(width(z)+.012),.509,z),(s*(width(z+.079)+.011),.72,z+.079)],.016,4)
    if duna:
        for z,n in [(-L,1),(cb,-1)]:
            black.face([(-.742,.726,z),(.742,.726,z),(.742,height(z),z),(-.742,height(z),z)],(0,0,n))
    def belt(z,s):return (s*edge(z),panel(edge(z),z),z)
    def roofedge(z,s):
        k=clamp((z-rb)/(rf-rb))
        taper=.029 if sport else .027 if van else .044 if hatch else .102 if retro else .055 if lux else .077
        drop=.029 if sport or van or duna else .055 if retro else .043
        if coupe:
            taper=.092 if berlinetta else .065 if tourer else .044
            drop=.078 if berlinetta else .049
        if hyper:
            taper=.088 if manta else .057 if blade else .079
            drop=.05 if blade else .031
        return (s*(rw-taper*(2*k-1)**2),roof-.034-drop*(2*k-1)**2,z)
    def roofpt(z,u):
        x,y,z=roofedge(z,1)
        roof_valley=.036*(1-abs(u))**2 if berlinetta else 0
        if manta:roof_valley=.028*(1-abs(u))**3
        return (x*u,y+.034*(1-u*u)-roof_valley,z)
    us=[-1,-.65,0,.65,1] if light else [-1,-.92,-.73,-.47,-.23,0,.23,.47,.73,.92,1]
    rz=[mix(rb,rf,i/(3 if light else 7)) for i in range(4 if light else 8)]
    for a,b in zip(rz,rz[1:]):bridge(upper,[roofpt(a,f) for f in us],[roofpt(b,f) for f in us],(0,1,0),'crown')
    for end,base,top in [(-1,cb,rb),(1,cf,rf)]:
        def pane(t,u):
            x=edge(base)*u
            return add(lerp((x,panel(x,base),base),roofpt(top,u),t),(0,.017*sin(pi*t)*(1-u*u),end*.023*sin(pi*t)))
        ts=[0,.49,1] if light else [0,.045,.3,.57,.83,.961,1]
        for a,b in zip(ts,ts[1:]):bridge(black if b<.05 or a>.95 else glass,[pane(a,u) for u in us],[pane(b,u) for u in us],(0,.67,end),'window'+str(end))
        for s in [-1,1]:wire(upper,[pane(t,s) for t in ts],.040 if end>0 else (.069 if hatch else .05),5 if light else 7,'frame')
        if end<0 and berlinetta:
            # Espinha do vidro bipartido, contínua do teto até o porta-malas.
            wire(body,[pane(t,0) for t in ts],.032,5,'travessa')
        inside.face([(-edge(base),panel(edge(base),base)-.005,base),(edge(base),panel(edge(base),base)-.005,base),(.71,.41,base),(-.71,.41,base)],(0,0,-end))
    for s in [-1,1]:
        zs=sorted({z for z in stations if cb<=z<=cf}|{cb,cf,rb,rf,-.543,.65})
        def glasspoint(z,t):
            k=mix(rb,rf,clamp((z-cb)/(cf-cb)))
            return add(lerp(belt(z,s),roofedge(k,s),t),(s*.012*sin(pi*t),0,0))
        for a,b in zip(zs,zs[1:]):
            for u,v in [(0,.052),(.052,.95),(.95,1)]:
                (glass if u==.052 else black).face([glasspoint(a,u),glasspoint(b,u),glasspoint(b,v),glasspoint(a,v)],(s,.28,0),'side')
        wire(upper,[roofedge(z,s) for z in rz],.027,5,'edge')
        for z in ([-1.41,-.51,.52,1.10] if van else [-.53] if not sport else []):
            wire(upper if van else black,[glasspoint(z,t) for t in (0,.5,1)],.047 if van else .039,5)
        if not light:wire(alloy if lux or retro else black,[add(belt(z,s),(s*.004,.005,0)) for z in zs],.011,4)
        # Custódia traseira e cantoneira. Contorno acompanha a curvatura do vidro.
        if sport or retro or lux:
            start=mix(cb,cf,.124 if sport else .176)
            end=mix(cb,cf,.207 if sport else .122)
            section=lambda t: glasspoint(mix(start,end,t),t)
            wire(alloy if retro else black,[section(t) for t in (0,.48,1)],.022 if sport else .019,4)
            if sport:
                for a,b in [(0,.39),(.39,.83),(.83,1)]:
                    c=mix(cb,cf,.037)
                    body.face([add(p,(s*.01,0,0)) for p in (glasspoint(c,a),section(a),section(b),glasspoint(c,b))],(s,.4,0),'coluna')
        if hatch or name=='Sedan' or van:
            # A coluna C é chapa pintada, não uma tira de vidro preto.
            # No furgão, todo o segmento traseiro é um painel de ventilação.
            for t,u in ((0,.48),(.48,1)):
                def pillar(h):
                    rel=(.213 if van else .113 if hatch else .061)+h*(.097 if hatch else .035)
                    samples=(0,.21,.48,.74,1) if van else (0,.51,1)
                    return [add(glasspoint(mix(cb,cf,rel*b),h),(s*.016,0,0)) for b in samples]
                bridge(upper,pillar(t),pillar(u),(s,.24,0),'pillar')
            if van and not light:
                for h in (.24,.38,.52,.66):
                    wire(black,[add(glasspoint(mix(cb,cf,j),h),(s*.027,0,0)) for j in (.048,.106,.16)],.013,4)
        if (van or duna or hatch) and not light:
            # Calha e suportes alinhados à capota.
            p=upper if van else black
            wire(p,[(s*(rw-.146),roofpt(z,.78)[1]+.026,z) for z in (rb+.02,mix(rb,rf,.28),mix(rb,rf,.8),rf-.02)],.024 if van else .018,5)
        if van and not light:
            for j in range(5):
                z=-1.892+j*.076
                wire(black,[(s*(width(z)+.009),.82,z),(s*(width(z+.02)+.012),1.053,z+.02)],.014,4)
        elif duna and not light:
            for j in range(3):
                z=-1.917+j*.435
                wire(black,[(s*.78,1.094,z-.048),(s*.78,1.18,z-.048),(s*.78,1.18,z+.048),(s*.78,1.094,z+.048)],.014,4)
        my=1.315 if van else 1.201 if duna else (.894 if sport else 1.046);mz=1.705 if van else .61
        mirror=part(7,0,(s*1.024,my,mz))
        shape(mirror,[(mz-.071,.093,my-.037,my+.038,s*1.024),(mz-.037,.112,my-.048,my+.053,s*1.024),(mz+.028,.107,my-.040,my+.046,s*1.019),(mz+.089,.049,my-.018,my+.023,s*.997)])
        wire(mirror,[(s*.798,my-.054,mz+.061),(s*.928,my-.031,mz)],.026,5)
    def fascia(x,y,e,d=0):return x,y,e*(L+.038*(1-(x/width(e*L))**2)+d)
    def plate(target,e,poly,d):target.face([fascia(x,y,e,d) for x,y in poly],(0,0,e))
    def band(target,e,pts,h,d):
        for (x,y),(xx,yy) in zip(pts,pts[1:]):plate(target,e,[(x,y),(xx,yy),(xx,yy+h),(x,y+h)],d)
    for e in (-1,1):
        z=e*L;half=width(z);h=height(z)
        cuts=(-1,-.95,-.84,-.57,0,.57,.84,.95,1) if light else (
            -1,-.95,-.845,-.71,-.54,-.30,0,.30,.54,.71,.845,.95,1)
        xs=[half*f for f in cuts]
        def row(x):
            top=panel(x,z)
            return [(x,top,z),fascia(x,top-.033,e),fascia(x,floor+.07,e),(x*.935,floor,z)]
        for x,xx in zip(xs,xs[1:]):bridge(body,row(x),row(xx),(0,0,e),'fascia'+str(e))
        y=.245 if sport else .305
        bumper=part(13 if e==1 else 14,0,(0,y,e*2.172))
        band(bumper,e,[(x*.95,y-.034+.034*abs(x/half)**3) for x in xs],.064,.031)
        band(black,e,[(x*.976,floor+.003+.027*abs(x/half)**3) for x in xs],.044,.018)
        if e>0:
            lev=.91 if van else .505 if not sport else nose-.115
            sy=.415 if not sport else .323
            span=.481 if not sport else .32
            top=sy+.128 if not sport else sy+.073
            if van:sy=.49;top=.71
            # Profundidade de entradas, filete de proteção e assinatura de cada série.
            if sport:
                for s in (-1,1):
                    shape(black,[(1.874,.103,.162,.201,s*.84),(2.158,.144,.144,.204,s*.766),
                        (2.251,.23,.142,.181,s*.547),(2.284,.097,.151,.173,s*.356)],not (sport and light))
                    if name in ('Track','Vento','Arraia') and not light:
                        for i in range(2):
                            y0=.238+i*.069
                            wire(inside,[(s*.51,y0,2.239),(s*.645,y0+.005,2.247),(s*.766,y0+.037,2.234)],.013,4)
                band(black,1,[(-.50,.156),(0,.133),(.50,.156)],.026,.062)
            elif van:
                for s in (-1,1):
                    plate(upper,1,[(0,.805),(s*.24,1.003),(s*.749,1.091),(s*.763,1.125),(0,1.132)],.011)
                    band(upper,1,[(0,.359),(s*.681,.357),(s*.841,.41)],.078,.055)
                    curve1=[fascia(s*(.582+.116*cos(i*pi/7)),.892+.116*sin(i*pi/7),1,.028) for i in range(15)]
                    wire(alloy,curve1,.012,4)
                plate(black,1,[(.103*cos(i*pi/8),.978+.103*sin(i*pi/8)) for i in range(16)],.025)
                wire(upper,[fascia(x,.976+y,1,.033) for x,y in [(-.071,.022),(-.034,-.019),(0,.023),(.034,-.019),(.071,.022)]],.012,4)
            elif lux or hatch or name=='Sedan':
                top=.608 if lux else .556 if hatch else .575
                span=.394 if lux else .292 if hatch else .328
                if lux:
                    for i in range(-6,7):
                        x=i*.049
                        band(alloy,1,[(x-.006,sy),(x+.006,sy)],.173,.033)
                elif hatch:
                    for s in [-1,1]:
                        plate(black,1,[(s*.458,.329),(s*.742,.340),(s*.704,.469),(s*.548,.446)],.034)
                        band(part(4,0,(s*.564,lev+.079,2.205)),1,[(s*.609,.386),(s*.689,.386)],.04,.041)
                else:
                    # Régua cromada com recorte central em V.
                    band(alloy,1,[(-.704,.635),(-.32,.616),(0,.548),(.32,.616),(.704,.635)],.021,.036)
                for s in (-1,1):
                    plate(black,1,[(0,.316),(s*.36,.317),(s*.406,.392),(0,.385)],.017)
                    if not light:
                        band(inside,1,[(0,.337),(s*.339,.344)],.014,.027)
            for s in [-1,1]:
                plate(black,e,[(0,sy-.014),(s*span*.88,sy),(s*span,sy+.025),(s*span*.85,top),(0,top+.006)],.011)
                if not light:
                    for j in range(1,4 if not sport else 3):
                        y0=mix(sy,top,j/(4 if not sport else 3))
                        band(alloy if lux else inside,e,[(0,y0),(s*span*.87,y0+.004)],.008,.021)
                if not sport:band(alloy if lux else black,e,[(0,top+.007),(.27*s,top+.018),(.414*s,top+.062)],.031,.013)
                if vento:
                    # Swept lightning DRLs on sloped fender shoulders; deep stacked front ducts.
                    lamp=part(4,0,(s*.655,.602,2.035))
                    def hood(x,z,d):return(s*x,panel(x,z)+d,z)
                    outline=[(.342,2.141),(.723,2.161),(.903,1.843),(.766,1.828),(.556,1.983)]
                    black.face([hood(x,z,.021) for x,z in outline],(0,1,.55))
                    for j in [0,1]:
                        line=[(.397+j*.134,2.121),(.585+j*.094,2.043),(.754+j*.082,1.891)]
                        wire(lamp,[hood(x,z,.038) for x,z in line],.014,5)
                    plate(black,1,[(s*x,y) for x,y in [(.29,.255),(.515,.431),(.758,.456),(.794,.254),(.439,.209)]],.025)
                    band(body,1,[(s*.336,.247),(s*.52,.352),(s*.761,.393)],.028,.039)
                    band(lamp,1,[(s*.551,.399),(s*.721,.422)],.015,.039)
                    wire(black,[(s*x,panel(x,z)+.01,z) for x,z in [(.124,2.17),(.285,1.841),(.427,1.56),(.483,1.361)]],.010,4)
                elif coupe:
                    lamp=part(4,0,(s*.561,nose-.052,2.205))
                    if tourer:
                        plate(black,1,[(s*x,nose+y0) for x,y0 in ((.25,-.082),(.437,-.137),(.729,-.121),(.768,-.046),(.338,-.019))],.012)
                        band(lamp,1,[(s*.306,nose-.071),(s*.49,nose-.091),(s*.698,nose-.077)],.031,.029)
                        band(alloy,1,[(s*.036,.287),(s*.353,.305),(s*.539,.407)],.014,.034)
                    elif circuit:
                        plate(black,1,[(s*x,y0) for x,y0 in ((.286,.274),(.711,.225),(.747,.49),(.476,.502))],.019)
                        band(lamp,1,[(s*.454,.427),(s*.566,.456),(s*.721,.447)],.025,.03)
                        band(body,1,[(s*.329,.254),(s*.591,.345),(s*.737,.381)],.024,.033)
                    else:
                        plate(black,1,[(s*x,y0) for x,y0 in ((.31,.318),(.574,.307),(.731,.396),(.707,.543),(.543,.503))],.019)
                        for k in range(2):
                            band(lamp,1,[(s*(.523+.068*k),.421),(s*(.554+.068*k),.437)],.044,.031)
                        band(body,1,[(s*.259,.287),(s*.521,.334),(s*.714,.412)],.027,.031)
                    # Lentes em relevo no capô, independentes da máscara frontal.
                    stations_lamp=([(.54,.69,2.151),(.59,.785,2.082),(.714,.811,1.974),(.814,.836,1.817)] if berlinetta
                        else [(.447,.751,2.152),(.552,.782,2.045),(.818,.848,1.969)] if circuit
                        else [(.408,.718,2.151),(.482,.774,2.082),(.741,.797,1.996)])
                    def lens(pair):
                        x0,x1,z=pair
                        return [(s*x,panel(x,z)+.017,z) for x in (x0,(x0+x1)*.5,x1)]
                    for a,b in zip(stations_lamp,stations_lamp[1:]):
                        bridge(black,lens(a),lens(b),(0,1,.46),'lente')
                    for t in ((.24,.71) if circuit else (.51,)):
                        wire(lamp,[add(lerp(lens(row)[0],lens(row)[-1],t),(0,.012,0))
                                   for row in stations_lamp],.014,4,'led')
                elif duna:
                    lamp=part(4,0,(s*.606,.823,2.206))
                    plate(black,1,[(0,.572),(s*.758,.572),(s*.814,.891),(s*.782,.94),(0,.93)],.015)
                    for j in range(4):band(inside,1,[(0,.623+j*.081),(s*.421,.623+j*.081)],.032,.024)
                    band(lamp,1,[(s*.467,.873),(s*.72,.873)],.031,.028)
                    band(lamp,1,[(s*.683,.661),(s*.727,.661)],.209,.028)
                    band(lamp,1,[(s*.475,.739),(s*.628,.739)],.066,.026)
                    shape(black,[(2.141,.259,.357,.548,s*.54),(2.262,.235,.341,.541,s*.54)])
                    shape(alloy,[(2.212,.079,.397,.462,s*.59),(2.268,.076,.396,.461,s*.59)])
                    wire(black,[(s*.352,.342,2.268),(s*.352,.58,2.283),(s*.299,.668,2.28),(0,.667,2.28)],.032,6)
                elif retro:
                    lamp=part(4,0,(s*.567,.659,2.205))
                    plate(black,1,[(0,.536),(s*.799,.526),(s*.782,.773),(0,.772)],.014)
                    for j in range(3):band(alloy,1,[(0,.577+j*.068),(s*.337,.577+j*.068)],.008,.025)
                    for cx in (.463,.677):
                        ring=[(s*(cx+.089*cos(k*pi/10)),.649+.089*sin(k*pi/10)) for k in range(21)]
                        plate(lamp,1,ring[:-1],.026)
                        wire(alloy,[fascia(x,y,1,.036) for x,y in ring],.012,5)
                    band(alloy,1,[(0,.44),(s*.648,.44),(s*.787,.469)],.061,.04)
                    band(red,1,[(s*.473,.371),(s*.658,.371)],.043,.03)
                elif van:
                    pts=[(s*(.582+.115*cos(2*pi*i/18)),.892+.115*sin(2*pi*i/18)) for i in range(18)]
                    plate(black,1,pts,.012)
                    plate(part(4,0,(s*.582,.892,2.207)),1,[(mix(.582*s,x,.82),mix(.892,y,.82)) for x,y in pts],.020)
                elif not sport:
                    lamp=part(4,0,(s*.564,lev+.079,2.205))
                    if hatch:
                        plate(black,1,[(s*x,y0) for x,y0 in [(.37,.547),(.685,.513),(.751,.61),(.704,.721),(.448,.685)]],.013)
                        band(lamp,1,[(s*.433,.599),(s*.614,.568),(s*.687,.625)],.046,.025)
                        band(lamp,1,[(s*.499,.65),(s*.662,.669)],.017,.023)
                    elif lux:
                        plate(black,1,[(s*.354,.548),(s*.721,.556),(s*.774,.687),(s*.423,.65)],.016)
                        for j in (0,1):
                            band(lamp,1,[(s*.415,.573+j*.039),(s*.69,.593+j*.051)],.017,.029)
                    else:
                        plate(black,1,[(s*.318,.496),(s*.709,.461),(s*.767,.655),(s*.385,.622)],.013)
                        band(lamp,1,[(s*.36,.563),(s*.665,.583),(s*.711,.603)],.029,.025)
                        band(lamp,1,[(s*.642,.508),(s*.674,.509)],.083,.026)
                    if not light and not hatch:
                        plate(black,1,[(s*.53,.388),(s*.709,.382),(s*.742,.473),(s*.566,.453)],.015)
                        band(alloy,1,[(s*.569,.406),(s*.70,.406)],.012,.026)
                else:
                    lamp=part(4,0,(s*.561,nose-.052,2.205))
                    aperture=([(.311,.256),(.633,.204),(.779,.289),(.741,.424),(.503,.417)]
                              if manta else [(.169,.192),(.708,.21),(.738,.472),(.519,.417),(.363,.322)])
                    plate(black,1,[(s*x,y0) for x,y0 in aperture],.022)
                    if manta:
                        band(lamp,1,[(s*.428,.364),(s*.668,.382),(s*.741,.349)],.026,.036)
                        band(body,1,[(s*.284,.213),(s*.561,.283),(s*.756,.308)],.023,.036)
                    else:
                        band(lamp,1,[(s*.532,.371),(s*.694,.413)],.026,.037)
                        band(body,1,[(s*.171,.219),(s*.399,.205),(s*.618,.365)],.025,.043)
                    # Assinatura de asa (Arraia) ou agulha invertida (Vértice).
                    pts=([(.394,2.124),(.712,2.153),(.87,1.888),(.764,1.90),(.643,2.026)]
                         if manta else [(.536,2.12),(.747,2.144),(.856,1.803),(.747,1.877)])
                    def mask(x,z,h):return (x*s,panel(x,z)+h,z)
                    black.face([mask(x,z,.019) for x,z in pts],(0,1,.6))
                    path=([(.469,2.107),(.711,2.067),(.812,1.934)] if manta
                          else [(.615,2.104),(.728,1.999),(.825,1.841)])
                    wire(lamp,[mask(x,z,.035) for x,z in path],.017,4,'farol')
                    if not light:
                        wire(lamp,[mask(x+.037,z+.026,.036) for x,z in path[:2]],.009,4)
        else:
            for s in [-1,1]:
                y=rear-(.15 if not van else .35)
                plate(black,-1,[(s*.24,y-.022),(s*.715,y-.04),(s*.743,y+.07),(s*.26,y+.082)],.014)
                if vento:
                    band(black,-1,[(0,y-.049),(s*.733,y-.051)],.134,.022)
                    band(red,-1,[(0,y+.027),(s*.302,y+.027),(s*.455,y-.009),(s*.7,y+.033)],.022,.035)
                elif duna:
                    plate(black,-1,[(s*.604,.492),(s*.799,.492),(s*.799,.997),(s*.604,.997)],.018)
                    for j in range(3):band(red,-1,[(s*.653,.579+j*.146),(s*.755,.579+j*.146)],.094,.034)
                    shape(black,[(-2.28,.397,.318,.466,s*.404),(-2.17,.417,.315,.474,s*.404)])
                elif retro:
                    for j in range(4):band(red,-1,[(s*(.302+j*.097),y),(s*(.378+j*.097),y)],.056,.03)
                    band(alloy,-1,[(0,.427),(s*.78,.427)],.061,.038)
                elif hatch:
                    # Lanterna alta do hatch volta na ponta do porta-malas.
                    plate(black,-1,[(s*.514,y-.214),(s*.706,y-.207),(s*.726,y+.063),(s*.523,y+.054)],.02)
                    band(red,-1,[(s*.618,y-.176),(s*.688,y-.177)],.211,.031)
                    band(red,-1,[(s*.287,y+.018),(s*.66,y+.009)],.038,.032)
                elif lux:
                    for dy in (.009,.049):
                        band(red,-1,[(0,y+dy),(s*.398,y+dy),(s*.718,y+dy-.016)],.019,.033)
                elif tourer:
                    band(black,-1,[(0,y-.036),(s*.711,y-.031)],.104,.021)
                    band(red,-1,[(0,y+.035),(s*.476,y+.033),(s*.677,y-.009)],.027,.033)
                    band(alloy,-1,[(s*.343,y-.046),(s*.727,y-.034)],.011,.036)
                elif circuit:
                    for j in (0,1,2):
                        x=.315+.133*j
                        band(red,-1,[(s*x,y-.021),(s*(x+.069),y+.007)],.061,.029)
                elif name=='Voluta':
                    for cx in (.408,.616):
                        ring=[fascia(s*(cx+.058*cos(k*pi/9)),y+.025+.053*sin(k*pi/9),-1,.027) for k in range(19)]
                        wire(red,ring,.014,4)
                elif manta:
                    for i in range(3):
                        x=.274+i*.151
                        band(red,-1,[(s*x,y+.017),(s*(x+.107),y-.026+i*.014)],.037,.026)
                elif blade:
                    band(black,-1,[(0,y-.029),(s*.669,y-.038)],.116,.023)
                    band(red,-1,[(0,y+.064),(s*.479,y+.046),(s*.687,y-.014)],.024,.034)
                    band(red,-1,[(s*.439,y+.014),(s*.675,y-.029)],.015,.031)
                else:band(red,-1,[(s*.267,y+.043),(s*.515,y+.042),(s*.699,y+.027)],.036,.026)
                if not light:band(red,-1,[(s*.583,y),(s*.704,y-.012)],.016,.026)
                if sport:
                    # Lower rear valance and inset diffuser.
                    plate(black,-1,[(s*.014,floor+.042),(s*.73,floor+.07),(s*.668,.419),(s*.49,.437),(s*.014,.405)],.014)
                if not light and sport:
                    for i in range(3):
                        x=s*(.152+.145*i)
                        shape(black,[(-2.254,.012,.129,.244,x),(-2.05,.014,.166,.238,x)])
            # Módulos traseiros e régua do porta-malas com espessura real.
            if sport:
                band(inside,-1,[(-.715,y-.145),(-.426,y-.173),(0,y-.162),(.426,y-.173),(.715,y-.145)],.031,.032)
                for j in (() if light else (-1,1)):
                    for t in range(2):
                        x=j*(.507+t*.116)
                        band(black,-1,[(x-.046,.376),(x+.046,.386)],.114,.024)
            elif van or lux or hatch:
                band(upper if van else alloy,-1,[(-.698,y+.123),(-.291,y+.091),(0,y+.091),(.291,y+.091),(.698,y+.123)],.025,.036)
            plate(black,-1,[(-.226,y-.188),(.226,y-.188),(.235,y-.042),(-.235,y-.042)],.016)
            plate(alloy,-1,[(-.181,y-.167),(.181,y-.167),(.181,y-.063),(-.181,y-.063)],.021)
            if not light:
                for s in [-1,1]:
                    for j in range(2 if name in ('Super','Track') else 1):
                        cx=s*((.253 if name=='Arraia' else .586)+j*.138);cy=.335 if sport else .35
                        plate(black,-1,[(cx+.057*cos(k*pi/8),cy+.057*sin(k*pi/8)) for k in range(16)],.045)
                        wire(alloy,[fascia(cx+.060*cos(k*pi/8),cy+.060*sin(k*pi/8),-1,.045) for k in range(17)],.008,4)
    if vento:
        for s in [-1,1]:
            # Contrafortes nascem no ombro e mergulham no arco do teto.
            bridge(body,[(s*.87,.948,-1.604),(s*.748,1.061,-1.12),roofedge(rb,s)],
                   [(s*.758,.928,-1.642),(s*.636,.981,-1.213),roofpt(rb,.80)],(s,.8,0),'túnel')
            wire(body,[(s*.87,.948,-1.604),(s*.748,1.061,-1.12),roofedge(rb,s)],.033,5,'túnel')
        for j in range(2 if light else 4):
            z=-2.097+j*(.178 if light else .086)
            shape(black,[(z,.567,panel(0,z)+.012,panel(0,z)+.033,0),(z+.055,.571,panel(0,z+.055)+.018,panel(0,z+.055)+.036,0)],not light)
    if retro:
        for s in [-1,1]:
            for j in range(2 if light else 4):
                z=1.156+j*.065
                wire(black,[(s*x,panel(x,z)+.013,z) for x in (.127,.264,.389)],.015,4)
    if name in ('Vertice','Track'):
        for s in (-1,1):
            # Flush, split bonnet vents.
            for j in range(3):
                z=1.36+.083*j
                wire(black,[(s*x,panel(x,z)+.012,z) for x in (.168,.31,.41)],.016,4)
            # Small aerodynamic corner vanes.
            shape(black,[(1.81,.048,.212,.235,s*.943),(1.965,.092,.19,.229,s*.894),(2.16,.058,.171,.195,s*.803)])
    if name=='Voluta':
        # A long, arched rear deck rib makes the berlinetta read separately from the track car.
        for s in (-1,1):
            wire(body,[(s*edge(z),height(z)+.015,z) for z in (-2.096,-1.95,-1.72,-1.61)],.03,5)
    if tourer:
        # Aerofólio baixo bipartido para não obstruir o vidro traseiro.
        for s in (-1,1):
            shape(body,[(-2.175,.296,.845,.936,s*.415),(-2.071,.33,.862,.921,s*.436),(-1.997,.25,.866,.89,s*.471)],not light)
    if circuit:
        for s in (-1,1):
            shape(black,[(-2.129,.017,1.171,1.31,s*.892),(-2.05,.021,1.138,1.347,s*.892),
                         (-1.852,.016,1.178,1.295,s*.883)],not light)
            # Entrada de ar na base da asa, no plano do capô traseiro.
            for j in range(2 if light else 5):
                z=-1.855+(.16 if light else .08)*j
                wire(black,[(s*x,panel(x,z)+.019,z) for x in (.181,.328,.524)],.015,4)
    if blade:
        # A quilha em grafite acompanha a linha do para-brisa traseiro.
        for s in (-1,1):
            shape(black,[(-2.157,.091,.811,.893,s*.562),(-1.954,.046,.905,.983,s*.616),
                (-1.645,.023,.941,1.008,s*.661)],not light)
            wire(body,[(s*.741,.961,-1.602),(s*.625,1.047,-1.275),roofedge(rb,s)],.029,5,'quilha')
    if manta:
        # Asa côncava contínua: os dois montantes chegam aos pontos baixos.
        for s in (-1,1):
            shape(black,[(-2.009,.026,panel(.565,-2.009)-.02,.947,s*.565),
                         (-1.896,.026,panel(.565,-1.896)-.02,.945,s*.565)],not light)
            def wing(x,y,z):
                return [(s*x,y,z),(s*x,y+.032,z),(s*x,y+.014,z+.166),(s*x,y-.027,z+.181)]
            profile=[wing(0,.996,-2.089),wing(.565,.939,-2.043),wing(.764,.963,-2.022),wing(.977,1.039,-1.984)]
            for A,B in zip(profile,profile[1:]):
                for i,hint in enumerate(((0,0,-1),(0,1,0),(0,0,1),(0,-1,0))):
                    k=(i+1)%4
                    (black if i!=1 else body).face([A[i],B[i],B[k],A[k]],hint)
            body.face(profile[-1],(s,0,0))
    if circuit:
        y=1.246
        for s in [-1,1]:shape(black,[(-2.008,.028,height(-2.008),y,s*.589),(-1.878,.025,height(-1.878),y,s*.589)])
        shape(black,[(-2.11,.904,y,y+.038,0),(-2.023,.917,y-.01,y+.037,0),(-1.864,.879,y-.04,y-.014,0)])
    if hatch:
        shape(black,[(-1.868,.619,1.371,1.398,0),(-1.706,.693,1.366,1.414,0),(-1.52,.69,1.369,1.424,0)])
    if duna:
        # Protetor de caçamba e cantoneiras da tampa.
        shape(black,[(-2.194,.785,1.053,1.101,0),(-2.109,.799,1.046,1.101,0)])
        for s in (-1,1):
            plate(black,-1,[(0,.625),(s*.523,.638),(s*.545,.859),(0,.878)],.014)
            band(alloy,-1,[(0,.798),(s*.485,.777)],.018,.028)
    if van:
        # A pala prolonga a calha e protege o grande para-brisa.
        shape(upper,[(1.58,.809,1.882,1.934,0),(1.717,.855,1.871,1.92,0),(1.88,.811,1.813,1.849,0)])
    if retro:
        shape(body,[(-2.181,.755,.851,.932,0),(-2.093,.779,.853,.905,0)])
    if not light:
        for s in [-1,1]:
            if not van:wire(black,[(s*x,panel(x,z)+.005,z) for x,z in [(.45,2.155),(.503,2.038),(.553,1.84),(.59,1.59),(.646,1.35),(.681,cf+.014)]],.004,3)
            if sport and not (circuit or vento):
                for j in range(4):
                    z=-1.99+.083*j
                    if z<cb:wire(black,[(s*x,panel(x,z)+.016,z) for x in [.127,.323,.533]],.022,4)
    for s in (-1,1):
        parent=3 if s<0 else 4
        tire=part(10,parent);rim=part(11,parent,(s*.104,0,0));disk=part(12,parent,(s*.081,0,0))
        count=16 if light else 32
        rr=.179 if duna or suv else .237 if sport else .221 if lux else .197
        if retro:rr=.2
        if van:rr=.199
        if brasa or vila:rr=.201
        def radial(x,r,t):return s*x,r*sin(t),r*cos(t)
        def lathe(target,profile,tag):
            for i in range(count):
                a=2*pi*i/count;b=2*pi*(i+1)/count
                for j,((x,r),(X,R)) in enumerate(zip(profile,profile[1:])):
                    t=(a+b)*.5
                    target.face([radial(x,r,a),radial(x,r,b),radial(X,R,b),radial(X,R,a)],(s*(r-R),(X-x)*sin(t),(X-x)*cos(t)),tag+str(j//3))
        p=[(-.115,rr),(-.119,.313),(-.096,.349),(.092,.349),(.118,.309),(.112,rr)]
        if not light:p=[(-.116,rr),(-.121,.291),(-.113,.315),(-.096,.342),(-.075,.35),(.067,.35),(.094,.344),(.11,.325),(.12,.289),(.117,rr+.025),(.109,rr)]
        lathe(tire,p,'tyre')
        if duna and not light:
            for k in range(24):
                a=k*pi/12
                tire.face([radial(x,r,a+t) for x,r,t in [(-.059,.351,0),(.08,.351,.04),(.091,.351,.17),(-.073,.351,.13)]],(0,sin(a),cos(a)))
        # A banda externa permanece redonda; o miolo da roda diminui em LOD.
        if light:count=12
        if retro and not light:lathe(rim,[(.121,.209),(.127,.203),(.119,.19)],'chrome')
        if (van or retro) and not light:
            # Flanco claro e calota convexa, sem mudar o raio externo.
            lathe(rim,[(.122,rr+.043),(.123,rr+.030)],'flanco')
            lathe(rim,[(.11,.124),(.132,.111),(.145,.059),(.147,0)],'calota')
        if (sport or duna) and not light:
            lathe(disk,[(.126,.069),(.131,.052),(.131,.032)],'pista')
        lathe(rim,([(.082,rr),(.114,rr),(.113,rr-.017)] if light else [(.082,rr),(.113,rr+.004),(.117,rr-.006),(.109,rr-.018),(.07,rr-.018)]),'lip')
        lathe(disk,([(.073,0),(.077,rr-.011),(.077,0)] if light else [(.068,0),(.068,rr-.011),(.077,rr-.011),(.077,0)]),'disc')
        lathe(rim,([(.115,.054),(.126,0)] if light else [(.083,.051),(.123,.048),(.124,0)]),'cap')
        for i in range(spokes):
            a=2*pi*i/spokes
            for k in ([-1,1] if (track or vento or name=='Sedan') and not light else [0]):
                da=.069 if k else .105 if lux else .154
                b=a+k*.147+(.219 if sport else -.088 if duna else .067)
                if vento or track:da*=1.22
                if duna:da*=1.33
                quad=[radial(.114,.034,a-.259),radial(.113,rr-.01,b-da),radial(.113,rr-.01,b+da),radial(.114,.034,a+.259)]
                mid=radial(.124 if not van else .11,.107,a+(b-a)*.35)
                if light:rim.face(quad,(s,0,0))
                else:
                    for j in range(4):rim.face([quad[j],quad[(j+1)%4],mid],(s,0,0))
                if not light:
                    for j in (0,2):
                        v=quad[j];u=quad[j+1]
                        rim.face([v,u,add(u,(-s*.024,0,0)),add(v,(-s*.024,0,0))],cross(sub(v,u),(s,0,0)))
        if not light:lathe(disk,[(.124,.027),(.128,.025),(.128,0)],'centre')
    if stripe_style:
        stripe=part(16)
        largura=.18 if not (furia or corvo) else .14
        for a,b in zip(stations,stations[1:]):
            if a<cf:continue
            stripe.face([(x,panel(x,z)+.006,z) for x,z in [(-largura,a),(largura,a),(largura,b),(-largura,b)]],(0,1,0),'stripe')
    return parts
def write(name,light=False):
    parts=car(name,light)
    dst=OUT/('Orla'+name+('Lite' if light else '')+'.bytes');dst.parent.mkdir(parents=True,exist_ok=True)
    data=bytearray(struct.pack('<4sH',b'CLV1',len(parts)));verts=tri=0
    for (kind,attachment,pivot),p in sorted(parts.items()):
        v,t=p.data();assert v and t and len(v)<65535
        data.extend(struct.pack('<BB3fHI',kind,attachment,*pivot,len(v),len(t)))
        data.extend(b''.join(struct.pack('<6h',*q) for q in v))
        data.extend(struct.pack('<%dH'%len(t),*t));mult=2 if attachment>=3 else 1
        verts+=len(v)*mult;tri+=len(t)//3*mult
    dst.write_bytes(data)
    print(dst.name,verts,tri,len(parts),len(data))
if __name__=='__main__':
    for name in sys.argv[1:] or list(P):
        for lite in (False,True):write(name,lite)


