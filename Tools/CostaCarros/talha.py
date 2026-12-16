"""Moldes positivos que herdam as cores, colisões, âncoras e LOD originais de Part()/Box()."""
from album import *
import json
from collections import defaultdict

class Colecao:
    def __init__(self):
        self.catalogo=defaultdict(list)
        self.padroes=OrderedDict()
        self.moldes=[]
    def molde(self,grupo,identidade,usos,forma='Cube',cond='',cor=None,tipo=NORMAL,projecao_uv=None):
        # uma única superfície por entrada: não adiciona renderers a personagens,
        # partículas ou objetos com batimento de luz.
        m=Modelo(identidade,projecao_uv)
        self.catalogo[grupo].append(m)
        p=m.tinta(identidade,cor,tipo)
        for nome in usos.split('|'):
            assert (nome,forma,cond) not in self.padroes
            self.padroes[(nome,forma,cond)]=(grupo,identidade)
        self.moldes.append((p,(1,2 if forma in ('Capsule','Cylinder') else 1,1)))
        return p
    def fechar(self):
        for p,s in self.moldes:normalizar(p,s)
        for grupo,modelos in self.catalogo.items():gravar(grupo,*modelos)
        s=['// Gerado por Tools/CostaCarros/atelie.py. Não altere os seletores à mão.',
           'using UnityEngine;', '', 'namespace CostaLivre', '{',
           '    internal sealed partial class HarborBlockout', '    {',
           '        internal Mesh MalhaDoAtelie(string album, string modelo)',
           '        {','            var partes = ConsultarAtelie(album, modelo);',
           '            return partes != null && partes.Length == 1 ? partes[0].Malha : null;',
           '        }','', '        internal Mesh Talha(string nome, PrimitiveType forma, Vector3 tamanho)',
           '        {','            switch (nome)', '            {']
        casos=defaultdict(list)
        for (nome,forma,cond),(grupo,identidade) in self.padroes.items():
            casos[(grupo,identidade)].append('                case '+json.dumps(nome,ensure_ascii=False)+' when forma == PrimitiveType.'+forma+(' && '+cond if cond else '')+':')
        for (grupo,identidade),linhas in casos.items():
            s.extend(linhas)
            s.append('                    return MalhaDoAtelie("'+grupo+'", "'+identidade+'");')
        s.extend(['                default: return null;','            }', '        }', '    }','}', ''])
        destino=OUT.parents[1]/'HarborBlockout.Talha.cs'
        destino.write_text('\n'.join(s),encoding='utf-8')
        print('Talha:', len(self.padroes), 'associações de peças')

# Seções horizontais superelípticas com centro, largura, espessura e rotação.
def perfil(p,secs,n=10,expo=.8,tag=None,caps=True):
    aneis=[];centros=[]
    for y,x,z,rx,rz,*giro in secs:
        a=giro[0] if giro else 0
        def pt(t):
            def exp(v):return (1 if v>=0 else -1)*abs(v)**expo
            u=rx*exp(cos(t));v=rz*exp(sin(t))
            return x+u*cos(a)+v*sin(a),y,z+v*cos(a)-u*sin(a)
        aneis.append([pt(DOIS_PI*j/n) for j in range(n)])
        centros.append((x,y,z))
    for i,(a,b) in enumerate(zip(aneis,aneis[1:])):
        for j in range(n):
            k=(j+1)%n
            p.face([a[j],b[j],b[k],a[k]],sub(lerp(a[j],a[k],.5),centros[i]),tag)
    if caps:
        p.face(aneis[0],(0,-1,0));p.face(aneis[-1],(0,1,0))

def aba(p,n=10):
    # Aba com dupla curvatura e rebaixo na costura da borda.
    def vert(i,d,y):
        t=2*i/n-1
        return (t*(1-.06*d), y-.21*t*t-.08*d, d*(1-.40*abs(t)**2.8)+.122*t*t)
    for i in range(n):
        for a,b,hint in ((0,.915,(0,1,0)),(.915,1,(0,1,.46))):
            for h in (0,.079):
                q=lambda j,d:vert(j,d,h-(.022 if d>.95 else 0))
                p.face([q(i,a),q(i,b),q(i+1,b),q(i+1,a)],hint if h else mul(hint,-1),h)
        for d,s in ((1,1),(0,-1)):
            shift=-.022 if d else 0
            p.face([vert(i,d,shift),vert(i+1,d,shift),vert(i+1,d,.079+shift),vert(i,d,.079+shift)],(0,0,s))
    for i,s in ((0,-1),(n,1)):
        for a,b in ((0,.915),(.915,1)):
            q=lambda d,h:vert(i,d,h-(.022 if d>.95 else 0))
            p.face([q(a,0),q(a,.079),q(b,.079),q(b,0)],(s,0,0))

def friso(p,c,s,chanfro=.13):
    x,y,z=c;w,h,d=(a/2 for a in s)
    casco(p,[(z+d*f,x,y,w*r,h*r)for f,r in [(-1,.9),(-.75,1),(.75,1),(1,.92)]],8,chanfro)

def contorno(p,x,y,z,a,b,r=.03,n=5):
    curva(p,[(x+a*cos(pi*i/8),y+b*sin(pi*i/8),z)for i in range(17)],r,n,'vivo')

