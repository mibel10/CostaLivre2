#!/usr/bin/env python3
"""Gera as superfícies originais do Pacote HD. Saída fora da pasta Assets."""
import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates

IDS = {
    "orla_asfalto": ("Asfalto de orla com remendos, fissuras e agregado exposto", 7.0),
    "orla_calcada": ("Calçada portuguesa de Santa Luz: ondas largas, pedras e rejunte", 4.0),
    "orla_fachada": ("Fachadas de azulejo vitrificado, azul salino e creme", 3.2),
    "garagem_piso": ("Concreto polido lapidado, juntas e agregado mineral", 5.0),
    "garagem_metal": ("Alumínio escovado anisotrópico com microarranhões", 1.8),
    "carro_pintura": ("Esmalte neutro perolizado com microflocos e verniz", 1.8),
    "carro_couro": ("Couro automotivo grafite com costura e granulação", .75),
    "carro_borracha": ("Borracha com frisos, sujeira e granulação fina", .65),
}


def mix(a, b, t):
    return a + (b - a) * t


def smooth(a, b, t):
    t = np.clip((t-a)/(b-a), 0, 1)
    return t*t*(3-2*t)


def circular(t):
    return (t + .5) % 1 - .5


def edge(t):
    return np.minimum(t % 1, (-t) % 1)


class Surface:
    def __init__(self, n, seed):
        self.n = n
        self.rng = np.random.default_rng(seed)
        a = np.arange(n, dtype=np.float32) / n
        self.x = np.broadcast_to(a[None, :], (n, n))
        self.y = np.broadcast_to(a[:, None], (n, n))

    def noise(self, w, h=None):
        h = w if h is None else h
        grid = self.rng.random((h, w), dtype=np.float32)
        return map_coordinates(grid, (self.y*h, self.x*w), order=1, mode="grid-wrap", prefilter=False) - .5

    def grains(self):
        return self.rng.random((self.n, self.n), dtype=np.float32) - .5

    def stone(self):
        return .54*self.noise(192) + .27*self.noise(384) + .19*self.grains()

    def seams(self, cols, rows, warp, center=0):
        yy = (self.y + warp * self.noise(19)) * rows + center
        xx = (self.x + warp * self.noise(23)) * cols + center + (np.floor(yy) % 2) * .5
        return xx, yy, np.minimum(edge(xx), edge(yy))

    def convert(self, tone, height, metal, ao, gloss, cold, warm):
        light = np.clip(tone, 0, 1)
        rgb = np.stack([mix(a, b, light) for a,b in zip(cold,warm)], -1)
        # y is down in PNG memory, but UV v points up. Use periodic central derivatives.
        dx = .5*(np.roll(height,-1,1)-np.roll(height,1,1))
        dy = .5*(np.roll(height,-1,0)-np.roll(height,1,0))
        unit = 1/np.sqrt(1 + dx*dx + dy*dy)
        normal = np.stack([.5-.5*dx*unit, .5+.5*dy*unit, .5+.5*unit], -1)
        expand = lambda v: np.broadcast_to(v, light.shape)
        mask = np.stack([expand(metal), expand(ao), np.ones_like(light), expand(gloss)], -1)
        return tuple(np.round(np.clip(v,0,1)*255).astype(np.uint8) for v in (rgb, normal, mask))

    def orla_asfalto(self):
        major = self.noise(6,5)
        coarse = self.noise(48,39)
        rock = self.stone()
        wrinkle = self.noise(120,70)
        patches = np.zeros_like(self.x)
        seams = np.zeros_like(self.x)
        for x,y,rx,ry,a in [(0.08,.14,.19,.08,1.9),(.59,.22,.28,.12,.22),(.43,.66,.16,.08,-.49),(.91,.81,.24,.15,.72),(.17,.91,.11,.04,1.27)]:
            u,v = circular(self.x-x),circular(self.y-y)
            u,v = np.cos(a)*u+np.sin(a)*v, -np.sin(a)*u+np.cos(a)*v
            shape = np.sqrt((u/rx)**2+(v/ry)**2) + coarse*.19 + major*.44
            patches = np.maximum(patches, 1-smooth(.96,1.03,shape))
            seams = np.maximum(seams, 1-smooth(.006,.039,np.abs(shape-1)))
        cracks = np.maximum(1-smooth(.0011,.003,np.abs(circular(self.y + .16*self.noise(8,8) + .04*self.noise(32,25) - .37))),0)
        cracks *= smooth(-.19,.13,self.noise(6,8))
        grain = smooth(.055,.29,rock)
        tone = .48+.46*major+.22*coarse+.28*rock+.14*grain-.13*patches-.17*seams-.24*cracks
        height = 2*rock + 3*wrinkle + .32*grain - 2.2*seams - 3*cracks+.9*patches
        return self.convert(tone,height, .01, .93-.35*seams-.40*cracks,.27+.17*patches-.08*grain,(.125,.137,.145),(.53,.54,.52))

    def orla_calcada(self):
        xx,yy,dist = self.seams(40,42,.004)
        grain = self.stone()
        wave = np.sin(4*np.pi*(self.y + .095*np.sin(2*np.pi*self.x) + .011*np.sin(4*np.pi*self.x)))
        pale = smooth(-.03,.12,wave+self.noise(42)*.235)
        grout = 1-smooth(.013,.116,dist+.14*grain)
        chip = smooth(.13,.37,self.noise(85))*smooth(.05,.18,grain)
        tone = .26+.57*pale + .31*self.noise(32) + .14*self.noise(12) + .39*grain - .30*grout-.35*chip
        height = 3*(1-grout)+1.8*grain-2*chip
        return self.convert(tone,height,.015,.98-.41*grout-.35*chip,.38-.18*grout+.12*pale,(.10,.119,.13),(.88,.84,.74))

    def orla_fachada(self):
        xx,yy,d = self.seams(20,20,.0013,.5)
        grain = self.stone()
        tx,ty = np.floor(xx),np.floor(yy)
        bands = np.cos(2*np.pi*ty/5)
        w = .5 + .5*np.cos(2*np.pi*tx/5+np.pi*(ty%2))
        glaze = smooth(.60,.95,bands)*(.34+.66*w)
        joints = 1-smooth(.015,.052,d)
        rounded = smooth(.02,.24,d)
        dirt = smooth(.06,.32,self.noise(12,27)) * (.25+.75*self.noise(32,90)) * (1-rounded)
        shade = .77-.47*glaze+.19*self.noise(21)+.11*grain-.27*joints-.32*dirt
        h = 4.8*rounded + .23*grain + .36*self.noise(76)
        vals = self.convert(shade,h,.015,.94-.39*joints-.45*dirt,.69-.49*joints-.26*dirt,(.07,.223,.292),(.905,.851,.727))
        return vals

    def garagem_piso(self):
        groove = 1-smooth(.0014,.0038,np.minimum(edge(self.x*2),edge(self.y*2)))
        stone = self.stone()
        n = self.noise(330)
        mica = smooth(.30,.45,n)
        dark = smooth(-.28,-.44,n)
        overcast = self.noise(4,5)
        swirls = self.noise(21,30)
        tone = .62+.42*overcast+.16*swirls+.12*stone+.22*mica-.27*dark-.41*groove
        height = .64*stone + .5*mica - .8*dark - 3*groove
        return self.convert(tone,height,.02,.96-.42*groove-.16*dark,.66+.21*mica-.25*groove+.15*swirls,(.18,.199,.202),(.81,.84,.823))

    def garagem_metal(self):
        run = self.noise(15,700)
        veining = self.noise(24,48)
        grain = self.grains()
        fine = self.noise(64,290)
        scratch=(1-smooth(.003,.011,np.abs(circular(self.y + .014*np.sin(2*np.pi*self.x) - .19)))) * smooth(-.2,.05,self.noise(8,1))
        shade=.6+.42*run+.19*fine+.21*veining+.09*grain+.19*scratch
        return self.convert(shade,.85*run+.32*fine+.30*grain-1.5*scratch,.91,.97-.13*scratch,.47+.34*run+.09*fine-.34*scratch,(.31,.353,.37),(.94,.946,.96))

    def carro_pintura(self):
        n = self.noise(512)
        flake = smooth(.15,.45,n)
        flecks = self.grains()
        enamel = self.noise(90)
        gloss = .89+.07*enamel+.04*flake
        return self.convert(.86+.132*flake + .07*enamel + .036*flecks,.25*enamel+.13*flake+.07*flecks,
                            .12+.52*flake,.99,gloss,(.66,.68,.70),(1,1,1))

    def carro_couro(self):
        xx,yy = self.x*4,self.y*4
        grain = self.stone()
        cells = np.minimum(edge(xx+yy),edge(xx-yy))
        seam = 1-smooth(.009,.08,cells)
        thread = smooth(.20,.41,edge((xx+yy)*9))* (1-smooth(.01,.056,edge(xx-yy+.058)))
        raised = smooth(.035,.34,cells)
        tone = .31+.32*raised-.17*seam+.45*grain+.30*thread+.22*self.noise(8,16)
        return self.convert(tone,2.7*raised + 1.8*grain+1.3*thread-1.7*seam,.012,.93-.45*seam,.34+.29*grain-.19*seam,(.063,.066,.067),(.32,.302,.277))

    def carro_borracha(self):
        wave = .23*np.sin(12*np.pi*self.x)
        notch = 1-smooth(.032,.116,edge(self.y*30+wave))
        strip = smooth(.07,.16,edge(self.x*6))
        tread = 1 - notch*strip
        dust = smooth(-.1,.26,self.noise(36))*smooth(.02,.21,self.noise(200))
        grain = self.stone()
        tone = .13+.31*tread+.19*self.noise(12)+.29*dust+.4*grain
        return self.convert(tone,4.7*tread+1.7*grain,.006,.72+.23*tread-.3*dust,.34-.21*dust-.14*notch, (.062,.065,.069),(.29,.28,.253))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('destination',type=Path)
    parser.add_argument('--size', type=int, default=2048, choices=(256,512,1024,2048))
    parser.add_argument('--material', nargs='*', choices=IDS, default=None)
    options = parser.parse_args()
    mats = options.material or IDS.keys()
    root = options.destination
    (root/'textures').mkdir(exist_ok=True, parents=True)
    descs = {}
    for i,(name,(desc,meters)) in enumerate(IDS.items()):
        if name not in mats:
            continue
        surf = Surface(options.size,20261220+i*65537)
        paths = {}
        for label, data in zip(('albedo','normal','mask'), getattr(surf,name)()):
            path = Path('textures')/f'{name}_{label}.png'
            Image.fromarray(data).save(root/path, compress_level=4)
            paths[label]=path.as_posix()
        descs[name] = dict(description=desc, tile_meters=meters, size=options.size, **paths)
        print(name, flush=True)
    (root/'materiais-art.json').write_text(json.dumps({
        'version':1,'normal_convention':'+Y','mask_channels':'R metallic; G AO; B reserved (1); A smoothness','materials':descs
    },indent=2,ensure_ascii=False)+'\n',encoding='utf-8')


if __name__ == '__main__':
    main()
