"""Bancada de materiais, não é a cena Unity. Blender 4.3:
blender -b -t 2 -P Tools/Visual/prova_ruas_blender.py -- /tmp/provas
"""
import sys
from pathlib import Path

import bpy
from mathutils import Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
destino = Path(sys.argv[sys.argv.index('--') + 1])
destino.mkdir(parents=True, exist_ok=True)
pasta = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor'
cena = bpy.context.scene
cena.render.engine = 'CYCLES'
cena.cycles.samples = 48
cena.cycles.max_bounces = 3
cena.cycles.use_denoising = False
cena.render.resolution_x = 1080
cena.render.resolution_y = 650
cena.render.resolution_percentage = 100
cena.world = bpy.data.worlds.new('Orla')
cena.world.use_nodes = True
cena.world.node_tree.nodes.get('Background').inputs['Color'].default_value = (.61, .78, 1, 1)
cena.world.node_tree.nodes.get('Background').inputs['Strength'].default_value = .72
cena.view_settings.view_transform = 'AgX'
cena.view_settings.look = 'AgX - Medium High Contrast'


def amostra(nome, cor, brilho, relevo):
    mat = bpy.data.materials.new(nome)
    mat.use_nodes = True
    no = mat.node_tree.nodes.new
    unir = mat.node_tree.links.new
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    ext = '.jpg' if nome in ('Asphalt', 'Concrete', 'Steel') else '.png'

    def ler(tipo):
        textura = no('ShaderNodeTexImage')
        textura.image = bpy.data.images.load(str(pasta / (nome + tipo + ('.png' if tipo == 'Response' else ext))),
                                             check_existing=True)
        if tipo != 'Color':
            textura.image.colorspace_settings.name = 'Non-Color'
            textura.image.alpha_mode = 'CHANNEL_PACKED'
        return textura.outputs

    albedo, normal, resposta = ler('Color'), ler('Normal'), ler('Response')
    separador = no('ShaderNodeSeparateColor')
    unir(resposta['Color'], separador.inputs[0])
    unir(separador.outputs[0], bsdf.inputs['Metallic'])
    brilho_no = no('ShaderNodeMath')
    brilho_no.operation = 'MULTIPLY_ADD'
    brilho_no.inputs[1].default_value = -brilho
    brilho_no.inputs[2].default_value = 1
    unir(resposta['Alpha'], brilho_no.inputs[0])
    unir(brilho_no.outputs[0], bsdf.inputs['Roughness'])
    n = no('ShaderNodeNormalMap')
    n.inputs[0].default_value = relevo
    unir(normal['Color'], n.inputs[1])
    unir(n.outputs[0], bsdf.inputs['Normal'])
    tinta = no('ShaderNodeMixRGB')
    tinta.blend_type = 'MULTIPLY'
    tinta.inputs[0].default_value = 1
    tinta.inputs[2].default_value = (*[c ** 2.2 for c in cor], 1)
    unir(albedo['Color'], tinta.inputs[1])
    # Aproximação: a URP usa AO no componente indireto; não escurecer a luz direta.
    unir(tinta.outputs[0], bsdf.inputs['Base Color'])
    return mat


def laje(material, centro, tamanho, periodo, chanfro=0):
    if tamanho[2]:
        bpy.ops.mesh.primitive_cube_add(size=1, location=centro)
    else:
        bpy.ops.mesh.primitive_plane_add(size=1, location=centro)
    peca = bpy.context.object
    peca.visible_shadow = bool(tamanho[2])
    peca.dimensions = tamanho
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    peca.data.materials.append(material)
    uv = peca.data.uv_layers.active.data
    for face in peca.data.polygons:
        for i in face.loop_indices:
            x, y, z = peca.data.vertices[peca.data.loops[i].vertex_index].co + peca.location
            u, v = (x, y) if abs(face.normal.z) > .5 else ((y, z) if abs(face.normal.x) > .5 else (x, z))
            uv[i].uv = (u / periodo[0], v / periodo[1])
    if chanfro:
        borda = peca.modifiers.new('Raio', 'BEVEL')
        borda.width = chanfro
        borda.segments = 2


def bancada(chuva):
    cor = (.60, .65, .68) if chuva else (.91, .91, .91)
    via = amostra('Asphalt', cor, .96 if chuva else .28, .36 if chuva else .82)
    faixa = amostra('TintaViaria', (.84,.84,.80) if chuva else (.95,.93,.86), .91 if chuva else .47, .28 if chuva else .78)
    ambar = amostra('TintaViaria', (.86,.67,.26) if chuva else (.98,.74,.28), .91 if chuva else .47, .28 if chuva else .78)
    concreto = amostra('Concrete', (.91,.86,.81), .79, .97)
    passeio = amostra('CaisCalcada', (.62,.62,.60) if chuva else (.86,.81,.77), .735 if chuva else .27, .43 if chuva else .89)
    madeira = amostra('CaisMadeira', (.93,.82,.76), 1, .89)
    aco = amostra('Steel', (.51,.81,.81), 1, .7)
    laje(via, (0,0,-.08), (40,40,.16), (8,8))
    for i in range(-6, 3):
        laje(faixa, (i*.98,.82,.016), (.47,1.7,0), (1,1))
    for y in (-.48, -.76):
        laje(ambar, (-.28,y,.016), (4.82,.12,0), (1,1))
    for i in range(-9, 9):
        laje(concreto, (2.33, i*1.2, .065), (.23, 1.194, .135), (2.4,2.4), .012)
    laje(passeio, (6.445, 0, .061), (8,20,.122), (1.6,1.6))
    for y in (-1.92, .93, 3.78):
        for ponta in (-.84,.84):
            laje(aco, (3.0, y+ponta, .30), (.56,.10,.36), (1,1), .018)
        for i in range(4):
            laje(madeira, (2.775+i*.15,y,.52), (.137,2.19,.08), (.72,2.4), .012)


def apontar(obj, alvo):
    obj.rotation_euler = (Vector(alvo) - obj.location).to_track_quat('-Z','Y').to_euler()


bpy.ops.object.camera_add(location=(-1.08,-3.4,1.95))
cena.camera = bpy.context.object
cena.camera.data.lens = 42
apontar(cena.camera, (1.45,.2,.04))
for pos, cor, energia, largura in (((3.3,4.2,2.7), (1,.73,.43), 970, 2.2),
                                   ((-2.8,2.1,2.4), (.35,.76,1), 360, 3)):
    bpy.ops.object.light_add(type='AREA', location=pos)
    luz = bpy.context.object
    luz.data.color, luz.data.energy, luz.data.size = cor, energia, largura
    apontar(luz, (1,0,0))
for chuva in (False, True):
    bancada(chuva)
    cena.render.filepath = str(destino / ('chuva.png' if chuva else 'seco.png'))
    bpy.ops.render.render(write_still=True)
    for obj in list(cena.objects):
        if obj.type == 'MESH':
            bpy.data.objects.remove(obj, do_unlink=True)
