"""Atelier Orla • original CL2 vehicle lofts. Python 3; metres, +Y up, +Z front."""
from math import *
from collections import defaultdict
from pathlib import Path
import struct,sys
OUT=Path(__file__).resolve().parents[2]/'Assets/HarborPrototype/Resources/Harbor'
# Rear face, shoulders, belt, nose, crown and its posts, width, flare, spokes
P={
 'Sedan':    (.858,.96,.97,.922,.865,.72,1.458,-1.54,-.91,.255,1.105,.696,.039,.984,5),
 'Arraia':   (.757,.90,.81,.754,.790,.49,1.185,-1.34,-.63,.11,1.125,.595,.085,1.012,5),
 'Compact':  (.913,1.00,.982,.930,.874,.735,1.478,-1.979,-1.63,.198,1.14,.718,.050,.973,4),
 'Executive':(.906,.982,.985,.954,.876,.782,1.449,-1.73,-1.015,.205,.985,.684,.028,.983,10),
 'Super':    (.825,.944,.846,.803,.82,.594,1.252,-1.62,-.80,.158,1.108,.608,.067,.996,6),
 'Track':    (.794,.916,.818,.787,.803,.558,1.219,-1.565,-.76,.09,1.119,.598,.082,1.012,7),
 'Kombi':    (1.19,1.235,1.236,1.23,1.223,1.13,1.971,-2.075,-1.945,1.64,1.986,.830,.019,.977,5),
 'Voluta':   (.832,.933,.85,.81,.819,.61,1.239,-1.66,-.72,.13,1.105,.581,.091,.981,5),
 'Vertice':  (.791,.912,.834,.78,.798,.52,1.205,-1.545,-.684,.129,1.10,.558,.087,1.016,6),
 'Vento': (.857,.978,.857,.802,.811,.506,1.158,-1.745,-.745,.147,1.349,.597,.105,1.015,5),
 'Duna': (1.083,1.118,1.121,1.108,1.069,.985,1.732,-.695,-.548,.453,1.068,.801,.061,1.014,6),
 'Samba': (.919,1.033,.948,.899,.911,.842,1.385,-1.853,-.94,.091,.904,.637,.057,.977,5)}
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
def shape(target,rows):
    rings=[]
    for z,rx,y0,y1,x in rows:
        rings.append([(x+rx*i,mix(y0,y1,j),z) for i,j in [(-.78,0),(.78,0),(1,.2),(1,.78),(.82,1),(-.82,1),(-1,.78),(-1,.2)]])
    for a,b in zip(rings,rings[1:]):
        for i in range(len(a)):
            k=(i+1)%len(a)
            target.face([a[i],a[k],b[k],b[i]],(a[k][1]-a[i][1],a[i][0]-a[k][0],0))
    target.face(rings[0],(0,0,-1));target.face(rings[-1],(0,0,1))
def car(name,light=False):
    rear,rh,br,bf,fh,nose,roof,cb,rb,rf,cf,rw,flare,w,spokes=P[name]
    sport=name in ('Arraia','Super','Track','Voluta','Vertice','Vento')
    vento=name=='Vento';duna=name=='Duna';retro=name=='Samba'
    track=name in ('Arraia','Track','Vertice')
    van=name=='Kombi';lux=name=='Executive';hatch=name=='Compact'
    axle=1.5 if lux else 1.4
    parts={}
    def part(kind,parent=0,pivot=(0,0,0)):
        k=(kind,parent,pivot)
        if k not in parts:parts[k]=Part(pivot)
        return parts[k]
    body,glass,black,alloy,red,inside=[part(i) for i in (0,1,2,3,5,15)]
    upper=part(6) if van else body
    L=2.185;R=.409;floor=.168 if sport else .274 if duna else .216
    def width(z):
        return curve([(-L,w-(.098 if van else .156)),(-1.975,w+.003),(-axle,w+flare),(-.615,w+.002),(.16,w-.007),(.74,w+.011),(axle,w+flare*.83),(1.899,w-.006),(L,w-(.09 if van else .185))],z)
    def height(z):
        return curve([(-L,rear),(-axle,rh),(-.63,br),(.41,bf),(axle,fh),(L,nose)],z)
    def center(z):
        return height(z)+(.018 if van else .010)-(.104 if sport else .038)*exp(-((z-axle)/.56)**2)-(.03 if not van else 0)*exp(-((z+axle)/.6)**2)
    def edge(z):return width(z)*(.883 if van else .817 if not sport else .754)
    def panel(x,z):
        a=abs(x)/width(z)
        return curve([(0,center(z)),(.43,center(z)-.008),(.68,height(z)-.013),(.85,height(z)),(.947,height(z)-.023),(1,height(z)-.095)],a)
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
        return [(s*(x-.048*(1-ratio)),bot,z),(s*(x-.016*(1-ratio)),mix(bot,h,.12),z),(s*(x-.033*(1-ratio)),mix(bot,h,.39),z),
                (s*(x-.004),mix(bot,h,.78),z),(s*x,h,z),(s*(x-.009),mix(h,y,.54),z),(s*x*.947,y-.023,z),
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
                    xs=[s*edge(z)*f for f in ([0,.53,1] if light else [0,.31,.54,.72,.91,1])]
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
        end=axle-R-.016
        shape(black,[(-end,.043,floor-.012,floor+.08,s*(width(-end)-.041)),(-.52,.048,floor-.01,floor+.042,s*(w-.035)),(.54,.049,floor-.01,floor+.051,s*(w-.034)),(end,.042,floor-.006,floor+.097,s*(width(end)-.038))])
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
        if retro:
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
            wire(black,[(s*(width(z)+.008),y,z) for z,y in [(-.91,.238),(-.53,.255),(.32,.314),(.915,.441)]],.026,4)
            for j in range(2 if light else 4):
                z=-1.702+.139*j
                wire(black,[(s*x,panel(x,z)+.037,z) for x in (.686,.797,.908)],.024,4)
        elif sport:
            poly=[(-.968,.335),(-.598,.425),(-.577,.601),(-.838,.676),(-.968,.656)]
            black.face([(s*(width(z)+.009),y,z) for z,y in poly],(s,0,0))
            if not light:wire(body,[(s*(width(z)+.017),y,z) for z,y in poly[:3]],.020,5)
    if duna:
        for z,n in [(-L,1),(cb,-1)]:
            black.face([(-.742,.726,z),(.742,.726,z),(.742,height(z),z),(-.742,height(z),z)],(0,0,n))
    def belt(z,s):return (s*edge(z),panel(edge(z),z),z)
    def roofedge(z,s):
        k=clamp((z-rb)/(rf-rb));return (s*(rw-.029*(2*k-1)**2),roof-.034-.029*(2*k-1)**2,z)
    def roofpt(z,u):
        x,y,z=roofedge(z,1);return (x*u,y+.034*(1-u*u),z)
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
        xs=[half*f for f in (-1,-.95,-.845,-.71,-.54,-.30,0,.30,.54,.71,.845,.95,1)]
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
                        line=[(.405+j*.134,2.121),(.589+j*.083,2.064),(.76+j*.069,1.899)]
                        wire(lamp,[hood(x,z,.038) for x,z in line],.014,5)
                    plate(black,1,[(s*x,y) for x,y in [(.29,.255),(.515,.431),(.758,.456),(.794,.254),(.439,.209)]],.025)
                    band(body,1,[(s*.413,.246),(s*.57,.338),(s*.765,.35)],.019,.037)
                    wire(black,[(s*x,panel(x,z)+.01,z) for x,z in [(.124,2.17),(.285,1.841),(.427,1.56),(.483,1.361)]],.010,4)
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
                    plate(black,1,[(s*x,lev+y) for x,y in [(.354,.055),(.455,.017),(.733,.012),(.755,.13),(.645,.153),(.412,.115)]],.012)
                    band(lamp,1,[(s*.404,lev+.067),(s*.552,lev+.063),(s*.714,lev+.086)],.035,.021)
                    if not light:
                        band(lamp,1,[(s*.504,lev+.021),(s*.692,lev+.026)],.016,.022)
                        plate(black,1,[(s*.53,.388),(s*.709,.382),(s*.742,.473),(s*.566,.453)],.015)
                        band(alloy,1,[(s*.569,.406),(s*.70,.406)],.012,.026)
                else:
                    lamp=part(4,0,(s*.561,nose-.052,2.205))
                    plate(black,1,[(s*x,nose+y) for x,y in [(.317,-.088),(.509,-.123),(.747,-.131),(.738,-.06),(.67,-.024),(.456,-.037)]],.011)
                    first=.342 if name=='Arraia' else .42
                    band(lamp,1,[(s*first,nose-.069),(s*.552,nose-.091),(s*.697,nose-.071)],.024,.022)
                    if track:band(lamp,1,[(s*.587,nose-.097),(s*.695,nose-.114)],.014,.022)
                    pts=[(.585,2.129),(.706,2.128),(.889,1.884),(.807,1.904)]
                    black.face([(x*s,panel(x,z)+.013,z) for x,z in pts],(0,1,.6))
                    wire(lamp,[(s*x,panel(x,z)+.024,z) for x,z in [(.627,2.133),(.72,2.036),(.817,1.918)]],.012,4)
                    if not light:
                        plate(black,1,[(s*.382,.285),(s*.724,.284),(s*.699,nose-.137),(s*.514,nose-.137)],.012)
                        band(alloy,1,[(s*.465,.294),(s*.701,.291)],.009,.029)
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
                elif name=='Voluta':
                    for cx in (.408,.616):
                        ring=[fascia(s*(cx+.058*cos(k*pi/9)),y+.025+.053*sin(k*pi/9),-1,.027) for k in range(19)]
                        wire(red,ring,.014,4)
                elif name=='Arraia':
                    for i in range(3):band(red,-1,[(s*(.324+i*.126),y+.039),(s*(.405+i*.126),y+.018)],.032,.022)
                else:band(red,-1,[(s*.267,y+.043),(s*.515,y+.042),(s*.699,y+.027)],.036,.026)
                if not light:band(red,-1,[(s*.583,y),(s*.704,y-.012)],.016,.026)
                if sport:
                    # Lower rear valance and inset diffuser.
                    plate(black,-1,[(s*.014,floor+.042),(s*.73,floor+.07),(s*.668,.419),(s*.49,.437),(s*.014,.405)],.014)
                if not light and sport:
                    for i in range(3):
                        x=s*(.152+.145*i)
                        shape(black,[(-2.254,.012,.129,.244,x),(-2.05,.014,.166,.238,x)])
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
            wire(body,[(s*.883,.916,-1.575),(s*.738,1.008,-1.163),(s*.555,1.107,-.767)],.046,5)
        for j in range(4):
            z=-2.097+j*.086
            shape(black,[(z,.567,panel(0,z)+.012,panel(0,z)+.033,0),(z+.055,.571,panel(0,z+.055)+.018,panel(0,z+.055)+.036,0)])
    if retro:
        for s in [-1,1]:
            for j in range(4):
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
    if name in ('Arraia','Track'):
        y=.996 if name=='Arraia' else 1.246
        for s in [-1,1]:shape(black,[(-2.008,.028,height(-2.008),y,s*.589),(-1.878,.025,height(-1.878),y,s*.589)])
        shape(black,[(-2.11,.904,y,y+.038,0),(-2.023,.917,y-.01,y+.037,0),(-1.864,.879,y-.04,y-.014,0)])
    if hatch:shape(black,[(-1.971,.732,1.391,1.423,0),(-1.642,.701,1.404,1.452,0)])
    if not light:
        for s in [-1,1]:
            if not van:wire(black,[(s*x,panel(x,z)+.005,z) for x,z in [(.45,2.155),(.503,2.038),(.553,1.84),(.59,1.59),(.646,1.35),(.681,cf+.014)]],.004,3)
            if sport:
                for j in range(4):
                    z=-1.99+.083*j
                    if z<cb:wire(black,[(s*x,panel(x,z)+.016,z) for x in [.127,.323,.533]],.022,4)
    for s in (-1,1):
        parent=3 if s<0 else 4
        tire=part(10,parent);rim=part(11,parent,(s*.104,0,0));disk=part(12,parent,(s*.081,0,0))
        count=16 if light else 32
        rr=.173 if duna else .232 if sport else .215 if lux else .194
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
        if retro:lathe(rim,[(.121,.209),(.127,.203),(.119,.19)],'chrome')
        lathe(rim,[(.082,rr),(.113,rr+.004),(.117,rr-.006),(.109,rr-.018),(.07,rr-.018)],'lip')
        lathe(disk,[(.068,0),(.068,rr-.011),(.077,rr-.011),(.077,0)],'disc')
        lathe(rim,[(.083,.051),(.123,.048),(.124,0)],'cap')
        for i in range(spokes):
            a=2*pi*i/spokes
            for k in ([-1,1] if (track or vento or name=='Sedan') and not light else [0]):
                da=.069 if k else .105 if lux else .154
                b=a+k*.157+(.116 if sport else .032)
                quad=[radial(.114,.034,a-.259),radial(.113,rr-.01,b-da),radial(.113,rr-.01,b+da),radial(.114,.034,a+.259)]
                rim.face(quad,(s,0,0))
                if not light:
                    for j in (0,2):
                        v=quad[j];u=quad[j+1]
                        rim.face([v,u,add(u,(-s*.024,0,0)),add(v,(-s*.024,0,0))],cross(sub(v,u),(s,0,0)))
        if not light:lathe(disk,[(.124,.027),(.128,.025),(.128,0)],'centre')
    if vento or duna or retro:
        stripe=part(16)
        for a,b in zip(stations,stations[1:]):
            if a<cf:continue
            stripe.face([(x,panel(x,z)+.006,z) for x,z in [(-.18,a),(.18,a),(.18,b),(-.18,b)]],(0,1,0),'stripe')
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


