"""blender -b -t 1 --python-exit-code 1 -P Tools/CostaPersonagens/PassadaReborn.py [-- gravar]
Autoria offline. Sem 'gravar', compara o grafo e cada curva com os arquivos no projeto.
Walker fornece a pose neutra e as medidas, não os ciclos. Eixo de frente do FBX: -Y.
"""
from pathlib import Path
from math import pi, sin, cos, sqrt, radians, tanh
import sys, zlib, hashlib, re
import bpy
from mathutils import Quaternion, Vector

PASTA = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor'
GRAVAR = '--' in sys.argv and 'gravar' in sys.argv[sys.argv.index('--') + 1:]
# nome, segundos, intervalos, metros/ciclo, apoio, altura em voo, impulso, direção
CICLOS = [
    ('Repouso', 5, 20, 0, 1, 0, 0, (0,0)),
    ('Andar', 1, 24, 1.242, .49, .098, .14, (0,-1)),
    ('PassoFirme', .72, 32, 2.08, .32, .145, .32, (0,-1)),
    ('Correr', .66, 32, 3.84, .158, .245, .66, (0,-1)),
    ('Disparar', .48, 32, 3.84, .133, .34, 1, (0,-1)),
    ('Recuar', .84, 24, 1.6, .365, .104, .21, (0,1)),
    ('Esquerda', .82, 24, 1.6, .25, .094, .25, (1,0)),
    ('Direita', .82, 24, 1.6, .25, .094, .25, (-1,0))]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(PASTA/'Walker.fbx'))
rig = next(o for o in bpy.data.objects if o.type=='ARMATURE')
rig.animation_data.action = next(a for a in bpy.data.actions if a.name.endswith('|idle'))
bpy.context.scene.frame_set(1)
ossos = rig.pose.bones
pais = {b.name:b.parent.name if b.parent else None for b in ossos}
caminhos = {b.name:'skeleton/'+'/'.join([p.name for p in b.parent_recursive[::-1]]+[b.name]) for b in ossos}
base = {b.name:b.matrix.copy() for b in ossos}
local = {n:(base[p].inverted() @ base[n] if p else base[n]) for n,p in pais.items()}
braco = lambda a: Quaternion((1,0,0),radians(a))
giro = lambda a: Quaternion((0,0,1),radians(a))
lado = lambda a: Quaternion((0,1,0),radians(a))
assert len(caminhos)==55 and abs(base['foot_L'].translation.z-.0814)<.001

def arquivo(nome, texto):
    destino = PASTA/nome
    dados = texto.encode()
    if GRAVAR:
        destino.write_bytes(dados)
    else:
        assert destino.read_bytes()==dados, f'Divergência: {nome}'
    if not nome.endswith('.meta'): print(nome,len(dados),'bytes')

def guid(nome):
    return hashlib.sha256(('CostaLivre/Reborn/Locomocao/'+nome).encode()).hexdigest()[:32]

def meta(nome,id):
    arquivo(nome+'.meta',f"""fileFormatVersion: 2
guid: {guid(nome)}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: {id}
  userData:
  assetBundleName:
  assetBundleVariant:
""")

def pose(ciclo,t):
    nome,_,_,metros,apoio,voo,energia,(dx,dy) = ciclo
    ang = t*2*pi
    parada = metros==0
    lateral = dx!=0
    # Maior altura na passagem do pé; na corrida, compressão no meio do apoio.
    fase = cos(2*ang-2*pi*apoio)
    carga = sin(ang-.38)
    ar = sin(ang*2-.31) + .24*sin(ang+.29)
    torcao = 2.9*carga if parada else (4+5*energia)*cos(ang-.44)
    inclinacao = .95*ar if parada else (-1 if dy==1 else 1)*(2+10*energia**2)
    apoioX = .024*carga if parada else (.018+.014*energia)*sin(ang+.49)
    z = .921+.003*ar if parada else (.884+.026*fase if energia<.5 else .890-(.030+.011*energia)*fase)
    if lateral: z -= .015
    q = {n:m.to_quaternion() for n,m in local.items()}
    q['hips'] = giro(-torcao*.63) @ lado(-apoioX*75) @ q['hips']
    hips = Vector((apoioX,0,z))
    alvos = {}
    for i,suf in [(1,'_L'),(-1,'_R')]:
        c,j,p = ('thigh'+suf,'calf'+suf,'foot'+suf)
        u=(t+(0 if i>0 else .5))%1
        ante = (u-apoio)/(1-apoio) if u>apoio else 0
        # Contato: dP/dt = -v. Em voo, devolva a perna com a mesma derivada
        # nos dois extremos, sem o estalo de inverter a direção no plantio.
        d = metros*(apoio*.5-u+ante*ante*(3-2*ante))
        # Freio na devolução: preserve a velocidade de apoio, sem fazer o
        # quadril mergulhar durante o voo para alcançar uma passada de 1,1 m.
        if energia >= .5 and abs(d) > .305:
            folga = .064 + .020*energia
            d = (1 if d > 0 else -1)*(.305+folga*tanh((abs(d)-.305)/folga))
        altura = voo*sin(pi*ante)**2*(1+.34*sin(2*pi*ante))
        bico = (13+energia*43)*sin(2*pi*ante)*sin(pi*ante)
        if energia>=.5:
            altura += .061*sin(pi*ante)
        if dy==1: bico *= -.52
        if lateral: bico *= .35
        alvo = base[p].translation.copy()
        if lateral:
            # Passos de abrir/fechar: o pé de trás não cruza a outra perna.
            alvo.x = i*(.235+.018*sin(pi*ante)**2)
            if abs(d)>.2:
                d = (1 if d>0 else -1)*(.2+.032*tanh((abs(d)-.2)/.032))
            alvo.y += i*.059
        alvo += Vector((dx*d,dy*d,altura))
        alvos[p] = alvo.copy(), bico
    # A cadeia nunca muda de escala. Abaixe o quadril (não o jogador) nos
    # extremos em que a perna estendida não alcançaria o contato.
    for suf in ('_L','_R'):
        c,j,p = ('thigh'+suf,'calf'+suf,'foot'+suf)
        alvo = alvos[p][0]
        delta = hips + q['hips'] @ local[c].translation - alvo
        alcance = local[j].translation.length + local[p].translation.length - .003
        hips.z -= max(0,delta.z-sqrt(max(0,alcance**2-delta.x**2-delta.y**2)))
    for i,suf in [(1,'_L'),(-1,'_R')]:
        c,j,p = ('thigh'+suf,'calf'+suf,'foot'+suf)
        alvo,bico = alvos[p]
        inicio = hips + q['hips'] @ local[c].translation
        eixo = alvo-inicio
        tamanho = eixo.length
        eixo.normalize()
        guia = Vector((i*(.09 if not lateral else .23),-1,0))
        guia = (guia - eixo * guia.dot(eixo)).normalized()
        f,g = local[j].translation.length,local[p].translation.length
        a = (f*f-g*g+tamanho*tamanho)/(2*tamanho)
        joelho = inicio + a*eixo + guia*sqrt(max(0,f*f-a*a))
        def orientar(osso,filho,v):
            ref = base[osso].to_quaternion()
            return (ref @ local[filho].translation).rotation_difference(v) @ ref
        femur = orientar(c,j,joelho-inicio)
        canela = orientar(j,p,alvo-joelho)
        q[c] = q['hips'].inverted() @ femur
        q[j] = femur.inverted() @ canela
        q[p] = canela.inverted() @ braco(bico) @ base[p].to_quaternion()
        q['toe'+suf] = braco(-.28*max(0,bico)) @ q['toe'+suf]
        # Cotovelo chega depois do ombro. Maior amplitude e flexão no sprint.
        sentido = -1 if dy==1 else 1
        arco = (10+energia*29)*(.52 if lateral else 1)*sentido
        # O pé de corrida já está em recuperação quando o da caminhada
        # ainda está plantado. Antecipe o braço com a duração do apoio.
        faseBraco = ang + pi*(.5-apoio) - .06
        balanco = i*arco*cos(faseBraco) if not parada else i*.9*carga+ar*.54
        dobra = (energia**1.55)*45 if not parada else 0
        mao = 'upperarm'+suf
        globalBraco = braco(balanco + .48*dobra) @ lado(-i*(2+energia*4)) @ base[mao].to_quaternion()
        q[mao] = base['shoulder'+suf].to_quaternion().inverted() @ globalBraco
        antebraco = 'forearm'+suf
        flex = -dobra+i*arco*.14*sin(faseBraco-.13) if not parada else ar*.76
        eixoX = base[mao].to_quaternion().inverted() @ Vector((1,0,0))
        q[antebraco] = Quaternion(eixoX,radians(flex)) @ q[antebraco]
    for n,fracao in [('spine',.44),('spine1',.32),('chest',.24),('neck',-.32),('head',-.4)]:
        pai = base[pais[n]].to_quaternion()
        retorno = (-1.2 if n in ('neck','head') else 1.6)*abs(fracao)
        ajuste = giro(retorno*torcao) @ braco(fracao*inclinacao) @ lado(fracao*apoioX*64)
        q[n] = pai.inverted() @ ajuste @ pai @ q[n]
    # Confere o pé por FK independente da resolução analítica.
    for p,(alvo,_) in alvos.items():
        pos,rot = hips,q['hips']
        for n in [pais[pais[p]],pais[p],p]:
            pos,rot = pos + rot @ local[n].translation,rot @ q[n]
        assert (pos-alvo).length < .0001,(nome,t,p,pos,alvo)
    return hips,q

def numero(v):
    return '0' if abs(v)<1e-9 else format(v,'.8g')

def valor(v):
    if len(v)==1:return numero(v[0])
    return '{'+', '.join(k+': '+numero(a) for k,a in zip('xyzw',v))+'}'

def curva(amostras,duracao,indice=None):
    n=len(amostras)
    assert n>=1
    dados=['      serializedVersion: 2','      m_Curve:']
    for i in range(n+1 if n>1 else 1):
        v=amostras[i%n]
        tang=tuple((b-a)*n/(2*duracao) for a,b in zip(amostras[i-1],amostras[(i+1)%n]))
        if indice is not None:
            v,tang = (v[indice],),(tang[indice],)
        peso=valor([1/3]*len(v))
        dados.extend(['      - serializedVersion: 3','        time: '+numero(duracao*i/n),
            '        value: '+valor(v),'        inSlope: '+valor(tang),'        outSlope: '+valor(tang),
            '        tangentMode: 0','        weightedMode: 0','        inWeight: '+peso,'        outWeight: '+peso])
    return '\n'.join(dados+['      m_PreInfinity: 2','      m_PostInfinity: 2','      m_RotationOrder: 4'])+'\n'

def clipe(ciclo):
    nome,duracao,n = ciclo[:3]
    nome = 'Reborn'+nome
    frames = [pose(ciclo,i/n) for i in range(n)]
    dados = ['%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!74 &7400000\nAnimationClip:\n',
        '  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n',
        '  m_Name: '+nome+'\n  serializedVersion: 7\n  m_Legacy: 0\n  m_Compressed: 0\n  m_UseHighQualityCurve: 1\n  m_RotationCurves:\n']
    vinculos,editor = [],[]
    def canal(osso,amostras,tipo):
        path=caminhos[osso]
        dados.extend(['  - curve:\n',curva(amostras,duracao),'    path: '+path+'\n'])
        vinculos.append(f"""    - serializedVersion: 2
      path: {zlib.crc32(path.encode())}
      attribute: {tipo}
      script: {{fileID: 0}}
      typeID: 4
      customType: 0
      isPPtrCurve: 0
      isIntCurve: 0
      isSerializeReferenceCurve: 0
""")
        for i,letra in enumerate('xyzw'[:len(amostras[0])]):
            atributo = ('m_LocalRotation.' if tipo==2 else 'm_LocalPosition.') + letra
            editor.extend(['  - serializedVersion: 2\n    curve:\n',curva(amostras,duracao,i),
                           f'    attribute: {atributo}\n    path: {path}\n    classID: 4\n    script: {{fileID: 0}}\n    flags: 0\n'])
    for osso in caminhos:
        valores = []
        for _,q in frames:
            w,x,y,z = q[osso].normalized()
            v = (x,-y,-z,w)
            if valores and sum(a*b for a,b in zip(v,valores[-1])) < 0: v = tuple(-a for a in v)
            valores.append(v)
        assert sum(a*b for a,b in zip(valores[0],valores[-1]))>.9
        if len(set(valores))==1: valores=valores[:1]
        elif not osso.startswith(('hips','foot_','thigh_','calf_','toe_')):
            # Sem contato físico, a frequência do tronco permite amostrar pela
            # metade sem perder as tangentes de entrada/saída da volta.
            valores = valores[::2]
        canal(osso,valores,2)
    dados.extend(['  m_CompressedRotationCurves: []\n  m_EulerCurves: []\n  m_PositionCurves:\n'])
    canal('hips',[(-x/100,y/100,z/100) for (x,y,z),_ in frames],1)
    dados.extend(['  m_ScaleCurves: []\n  m_FloatCurves: []\n  m_PPtrCurves: []\n  m_SampleRate: 30\n  m_WrapMode: 0\n',
                  '  m_Bounds:\n    m_Center: {x: 0, y: 0, z: 0}\n    m_Extent: {x: 0, y: 0, z: 0}\n',
                  '  m_ClipBindingConstant:\n    genericBindings:\n',vinculos[-1],*vinculos[:-1],
                  '    pptrCurveMapping: []\n',f"""  m_AnimationClipSettings:
    serializedVersion: 2
    m_AdditiveReferencePoseClip: {{fileID: 0}}
    m_AdditiveReferencePoseTime: 0
    m_StartTime: 0
    m_StopTime: {numero(duracao)}
    m_OrientationOffsetY: 0
    m_Level: 0
    m_CycleOffset: 0
    m_HasAdditiveReferencePose: 0
    m_LoopTime: 1
    m_LoopBlend: 0
    m_LoopBlendOrientation: 0
    m_LoopBlendPositionY: 0
    m_LoopBlendPositionXZ: 0
    m_KeepOriginalOrientation: 1
    m_KeepOriginalPositionY: 1
    m_KeepOriginalPositionXZ: 1
    m_HeightFromFeet: 0
    m_Mirror: 0
  m_EditorCurves:
""",*editor,'  m_EulerEditorCurves: []\n  m_HasGenericRootTransform: 0\n  m_HasMotionFloatCurves: 0\n  m_Events: []\n'])
    arquivo(nome+'.anim',''.join(dados))
    meta(nome+'.anim',7400000)

def arvore():
    # O legado continua disponível para projetos sem as curvas Reborn.
    with (PASTA/'DirectionalGait.controller').open() as f:
        cabecalho = f.read(8192).split('--- !u!74')[0].replace('DirectionalGait','PassadaReborn')
    cabecalho = re.sub(' +\n','\n',cabecalho)
    cabecalho = cabecalho.replace('  m_AnimatorLayers:',"""  - m_Name: Marcha
    m_Type: 1
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  m_AnimatorLayers:""")
    def no(id,nome,controles,filhos):
        s = f"""--- !u!206 &{id}
BlendTree:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {nome}
  m_Childs:
"""
        for i,(filho,x,y) in enumerate(filhos):
            ref = ('fileID: 7400000, guid: '+guid('Reborn'+filho+'.anim')+', type: 2' if isinstance(filho,str) else 'fileID: '+str(filho))
            s += f"""  - serializedVersion: 2
    m_Motion: {{{ref}}}
    m_Threshold: {i}
    m_Position: {{x: {x}, y: {y}}}
    m_TimeScale: 1
    m_CycleOffset: 0
    m_DirectBlendParameter: Marcha
    m_Mirror: 0
"""
        return s+f"""  m_BlendParameter: {controles[0]}
  m_BlendParameterY: {controles[-1]}
  m_MinThreshold: 0
  m_MaxThreshold: 3
  m_UseAutomaticThresholds: 0
  m_NormalizedBlendValues: 0
  m_BlendType: {len(controles)-1}
"""
    frente = 20631003
    campos = no(8484095726896673301,'Sentido do deslocamento',('Lateral','Forward'),
                [(frente,0,1),('Direita',1,0),('Recuar',0,-1),('Esquerda',-1,0)])
    ritmos = no(frente,'Andar ao sprint',('Marcha',),[(c[0],0,0) for c in CICLOS[1:5]])
    arquivo('PassadaReborn.controller',cabecalho+campos+ritmos)
    meta('PassadaReborn.controller',9100000)

for ciclo in CICLOS: clipe(ciclo)
arvore()
