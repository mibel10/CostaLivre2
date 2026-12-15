"""blender -b -t 1 --python-exit-code 1 -P Tools/CostaPersonagens/VerificarPassadaReborn.py
Teste das curvas Unity serializadas contra o Walker. Não é avaliação Mecanim/Play Mode.
"""
from pathlib import Path
import re, zlib, math, sys
import bpy
from mathutils import Quaternion, Vector

pasta = Path(__file__).resolve().parents[2]/'Assets/HarborPrototype/Resources/Harbor'
ciclos = {'Repouso':(0,0,1), 'Andar':(0,-1.242,.49), 'PassoFirme':(0,-2.08,.32),
          'Correr':(0,-3.84,.158),'Disparar':(0,-3.84,.133),'Recuar':(0,1.6,.365),
          'Esquerda':(1.6,0,.25),'Direita':(-1.6,0,.25)}
controlador = (pasta/'PassadaReborn.controller').read_text()
refs = re.findall(r'fileID: 7400000, guid: ([a-f0-9]+), type: 2',controlador)
assert len(refs)==len(set(refs))==7 and controlador.count('BlendTree:')==2
assert 'm_TimeParameter: Stride' in controlador and 'm_BlendParameter: Marcha' in controlador
assert 'm_BlendParameter: Lateral' in controlador and 'm_BlendParameterY: Forward' in controlador
def rig(arquivo):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(pasta/arquivo))
    r=next(o for o in bpy.data.objects if o.type=='ARMATURE')
    pontos={'skeleton/'+'/'.join([p.name for p in b.parent_recursive[::-1]]+[b.name]):b for b in r.pose.bones}
    assert len(pontos)>=55
    return r,pontos

def vetor(texto):
    return tuple(float(v) for v in re.findall(r': ([^,}]+)',texto))

def ler(texto,campo):
    secao=texto.split('  m_'+campo+'Curves:\n')[1].split('\n  m_')[0]
    curvas={}
    for bloco in secao.split('  - curve:')[1:]:
        caminho=bloco.strip().split('path: ')[-1]
        valores=[(float(t), vetor(v), vetor(a), vetor(b)) for t,v,a,b in
                 re.findall('time: (.+)\n +value: (.+)\n +inSlope: (.+)\n +outSlope: (.+)',bloco)]
        assert valores and valores[0][0]==0 and valores[0][1:]==valores[-1][1:]
        assert all(valores[i][0]<valores[i+1][0] for i in range(len(valores)-1))
        assert all(math.isfinite(x) for key in valores for xs in key[1:] for x in xs)
        if campo=='Rotation':
            assert all(abs(sum(x*x for x in key[1])-1)<1e-5 for key in valores)
            assert all(sum(x*y for x,y in zip(key[1],valores[i-1][1]))>.88 for i,key in enumerate(valores))
        assert caminho not in curvas
        curvas[caminho]=valores
    return curvas

def amostra(chaves,fase):
    if len(chaves)==1:return chaves[0][1]
    p=fase*(len(chaves)-1)
    i=int(p)
    x=p-i
    a,u,_,v=chaves[i]
    b,w,z,_=chaves[i+1]
    return tuple((2*x**3-3*x*x+1)*y+(x**3-2*x*x+x)*(b-a)*m+(3*x*x-2*x**3)*t+(x**3-x*x)*(b-a)*n
                 for y,m,t,n in zip(u,v,w,z))

# Com "-- amostras-ik arquivo.txt", exporta apenas as posições reais das
# juntas e a janela para ContatoPesSmokeTests, sem escrever nos assets.
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
exportar=len(args)==2 and args[0]=='amostras-ik'
amostras_ik=[]
r,caminhos=rig('Walker.fbx')
esperado=set(caminhos)
local={b.name:(b.parent.matrix_local.inverted()@b.matrix_local if b.parent else b.matrix_local).translation
       for b in r.data.bones}
total = apoios = 0
for nome,(vx,vy,janela) in ciclos.items():
    arq=pasta/('Reborn'+nome+'.anim')
    guid=re.search(r'guid: ([a-f0-9]+)',Path(str(arq)+'.meta').read_text()).group(1)
    assert (guid in refs)==(nome!='Repouso')
    texto=arq.read_text()
    rot=ler(texto,'Rotation')
    pos=ler(texto,'Position')
    assert set(rot)==esperado and set(pos)=={'skeleton/hips'}
    binds=set(re.findall(r'path: (\d+)\n +attribute: (\d+)',texto))
    assert binds=={(str(zlib.crc32(p.encode())),tipo) for tipo,c in [('2',rot),('1',pos)] for p in c}
    total+=sum(len(v) for v in [*rot.values(),*pos.values()])
    por_nome={k.split('/')[-1]:v for k,v in rot.items()}
    def pe(fase,suf):
        x,y,z=amostra(pos['skeleton/hips'],fase)
        p=Vector((-100*x,100*y,100*z))
        q=Quaternion((1,0,0,0))
        for osso in ['hips','thigh'+suf,'calf'+suf,'foot'+suf,'toe'+suf]:
            if osso!='hips': p=p+q@local[osso]
            x,y,z,w=amostra(por_nome[osso],fase)
            q=q@Quaternion((w,x,-y,-z)).normalized()
            if osso=='thigh'+suf: coxa=p
            if osso=='calf'+suf: joelho=p
            if osso=='foot'+suf: tornozelo=p
        return tornozelo,p,coxa,joelho
    maior=0
    menor=10
    for j,suf in enumerate(('_L','_R')):
        inicio=pe(j*.5,suf)[0]
        for n in range(480):
            fase=n/480
            ponto,bico,coxa,joelho=pe((fase+j*.5)%1,suf)
            if exportar:
                componentes=[nome,j,n,janela]
                for posicao in (coxa,joelho,ponto):
                    v=posicao+Vector((vx*fase,vy*fase,0))
                    componentes.extend((-v.x,v.z,-v.y))
                amostras_ik.append(' '.join(map(str,componentes)))
            menor=min(menor,bico.z)
            if fase<=janela:
                apoios+=1
                maior=max(maior,(ponto-inicio+Vector((vx*fase,vy*fase,0))).length)
    print(nome,'erro máx. de apoio',round(maior*1000,3),'mm; dedo mín.',round(menor*1000,2),'mm')
    assert menor > .012 and maior < .025
for arquivo in ['ProtagonistaCalado.fbx','ProtagonistaDio.fbx']:
    _,outro=rig(arquivo)
    assert esperado<=set(outro)
print('3 rigs,',len(esperado),'ossos por clipe,',total,'chaves,',apoios,'amostras de apoio; sem curvas de root motion.')
if exportar: Path(args[1]).write_text('\n'.join(amostras_ik)+'\n')
