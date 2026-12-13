#!/usr/bin/env python3
"""Bake Costa Livre's three original environment studies. Pure stdlib, no input images.
CLR1: world/studio/shore; +X -X +Y -Y +Z -Z; each face 32..1 RGBA8 sRGB, opaque.
Every mip independently integrates directions from an unbounded analytical scene,
not downsampled tiles (which would make seams in broad reflections).
"""
from pathlib import Path
from math import atan2, cos, sin, sqrt, pi, floor
import sys
from hashlib import sha256
from functools import lru_cache

TARGET = Path(__file__).resolve().parents[2]/'Assets/HarborPrototype/Resources/Harbor/CostaAmbientes.bytes'
def clamp(x):
    return min(1.,max(0.,x))

def mix(a,b,t):
    t=clamp(t)
    return tuple(c+(d-c)*t for c,d in zip(a,b))

def street(x,y,z):
    ax,az=abs(x),abs(z)
    if y<-.13:
        p=x/-y
        return (.32,.26,.12) if abs(abs(p)-1.47)<.035 else (.058,.053,.052)
    # Long open boulevard, alternating warm awnings and dark window reveals.
    h=y/max(.00001,ax)
    bay=floor(2.5*z/max(.00001,ax))
    top=.63+.115*((bay*17+(6 if x>0 else 5))%6)
    if ax>.145 and h<top:
        if h<-.04: return (.225,.197,.142)
        if h<.056: return (.023,.04,.05)
        if h<.105: return (.45,.286,.144) if bay%3==0 else (.094,.285,.26)
        if (h*5.1)%1 < .43: return (.115,.16,.184)
        return (.31,.24,.19) if bay%2 else (.293,.33,.32)
    return mix((.89,.806,.604),(.112,.347,.71),y*1.22)

def studio(x,y,z):
    # Workshop with long rectangular strips and the daylight opening on one side.
    if y<-.34: return (.047,.055,.062)
    if x>.01 and abs(z/x)<.76 and -.34<y/x<.48:
        return (.77,.86,.90) if y>.028 else (.32,.275,.21)
    if y>max(abs(x),abs(z))*.52:
        u,v=x/y,z/y
        if abs(abs(v)-.54)<.081 and abs(u)<1.08: return (.92,.985,1.)
        if (u*1.41)%1<.09: return (.023,.028,.032)
        return (.083,.094,.104)
    if -.08<y<.002: return (.25,.095,.04)
    if (atan2(z,x)*2/pi)%1<.065: return (.019,.025,.03)
    return (.071,.082,.089)

def shore(x,y,z):
    if y<-.27: return (.225,.175,.098)
    if y<.012:
        return mix((.021,.132,.19),(.181,.493,.56),1+y*4)
    if x<-.23 and y<.045+.028*sin(z*18): return (.087,.196,.16)
    if x<-.19 and abs((z*3.2)%1-.55)<.028 and y<.35: return (.041,.087,.076)
    sky=mix((1.,.745,.522),(.145,.435,.875),y*1.3)
    if x>0 and y<.24: return mix(sky,(1.,.945,.803),clamp(1-17*abs(z-.16))*clamp(1-12*abs(y-.115)))
    return sky

def normalize(d):
    k=1/sqrt(sum(x*x for x in d))
    return tuple(x*k for x in d)

def face_ray(face,u,v):
    return normalize(((1,-v,-u),(-1,-v,u),(u,1,v),(u,-1,-v),(u,-v,1),(-u,-v,-1))[face])

@lru_cache(None)
def samples(level):
    # Golden-angle disk, broadening specular lobes for rough surfaces.
    n=(4,12,28,48,72,128)[level]
    radius=(.033,.065,.165,.36,.69,1.32)[level]
    return [(r*cos(phi),r*sin(phi),sqrt(1-r*r)) for r,phi in
            ((sin(radius*sqrt((i+.5)/n)), i*2.399963229728653) for i in range(n))]

def encode(c):
    return round(255*clamp(12.92*c if c<=.0031308 else 1.055*c**(1/2.4)-.055))

def prefilter(scene,normal,level):
    x,y,z=normal
    tx,ty,tz=normalize((-z,0,x) if abs(y)<.999 else (y,-x,0))
    bx,by,bz=y*tz-z*ty,z*tx-x*tz,x*ty-y*tx
    r=g=b=0.
    kernel=samples(level)
    for dx,dy,dz in kernel:
        rr,gg,bb=scene(dx*tx+dy*bx+dz*x,dx*ty+dy*by+dz*y,dx*tz+dy*bz+dz*z)
        r+=rr;g+=gg;b+=bb
    return bytes([encode(c/len(kernel)) for c in (r,g,b)]+[255])

def bake():
    buf=bytearray(b'CLR1')
    for scene in (street,studio,shore):
        for face in range(6):
            for level in range(6):
                side=32>>level
                for j in range(side):
                    for i in range(side):
                        n=face_ray(face,(2*i+1)/side-1,(2*j+1)/side-1)
                        buf.extend(prefilter(scene,n,level))
    assert len(buf)==98284 and min(buf[7::4])==255
    return buf

if __name__=='__main__':
    data=bake()
    fnv=2166136261
    for byte in data:
        fnv=((fnv ^ byte)*16777619)&0xffffffff
    if '--verificar' in sys.argv:
        if TARGET.read_bytes()!=data:
            raise SystemExit('Os cubos não coincidem com o gerador.')
        if f'0x{fnv:08x}u' not in (TARGET.parents[2]/'CostaReflexosLocais.cs').read_text():
            raise SystemExit('FNV-1a diferente do formato aceito em CostaReflexosLocais.cs.')
    else:
        TARGET.write_bytes(data)
    print(TARGET.name,len(data),sha256(data).hexdigest(),f'FNV-1a: 0x{fnv:08x}u')
