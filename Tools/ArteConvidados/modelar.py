"""Recria os três FBX autorais: blender -b -t 2 -P Tools/ArteConvidados/modelar.py."""
from pathlib import Path
import math
import bpy
from mathutils import Quaternion, Vector

# Ancorado no script (Tools/ArteConvidados -> raiz do projeto), não no cwd do processo.
DESTINO = Path(__file__).resolve().parents[2] / "Assets" / "HarborPrototype" / "ArteConvidados"
PALETAS = {
    "DioBrando": {
        "Pele": (.86,.61,.42), "Cabelo": (.96,.67,.17), "Principal": (.69,.33,.08),
        "Secundario": (.07,.22,.20), "Escuro": (.042,.037,.061), "Acento": (.26,.77,.56), "Claro": (.98,.88,.67)
    },
    "Manon": {
        "Pele": (.84,.59,.51), "Cabelo": (.40,.13,.15), "Principal": (.92,.88,.80),
        "Secundario": (.22,.22,.41), "Escuro": (.058,.032,.093), "Acento": (.90,.35,.49), "Claro": (.99,.93,.88)
    },
    "Daniela": {
        "Pele": (.49,.24,.14), "Cabelo": (.065,.039,.067), "Principal": (.09,.61,.58),
        "Secundario": (.24,.15,.35), "Escuro": (.037,.045,.081), "Acento": (.98,.54,.23), "Claro": (.91,.82,.72)
    },
}


def material(nome, cor):
    mat = bpy.data.materials.new(nome)
    mat.diffuse_color = (*cor, 1)
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*cor, 1)
    return mat


def junta(nome, pai=None, ponto=(0,0,0)):
    o = bpy.data.objects.new(nome, None)
    bpy.context.collection.objects.link(o)
    o.parent = pai
    o.location = ponto
    return o


def peca(pai, pos, raio, mat, formato="ovalo", giro=None):
    if formato == "caixa":
        bpy.ops.mesh.primitive_cube_add(size=2)
    elif formato == "ponta":
        bpy.ops.mesh.primitive_cone_add(vertices=5, radius1=1, radius2=.13, depth=2)
    elif formato == "anel":
        bpy.ops.mesh.primitive_torus_add(major_segments=10, minor_segments=4, major_radius=.79, minor_radius=.21)
    else:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=5, radius=1)
    o = bpy.context.object
    o.parent = pai
    o.location = pos
    o.scale = raio
    if giro:
        o.rotation_mode = "QUATERNION"
        o.rotation_quaternion = giro
    o.data.materials.append(mat)
    return o


def faixa(pai, cima, baixo, largura, profundidade, mat, formato="ovalo"):
    a, b = Vector(cima), Vector(baixo)
    return peca(pai, (a+b)*.5, (largura, profundidade, (a-b).length*.5), mat, formato,
                (a-b).to_track_quat("Z", "Y"))


def compactar(raiz):
    for osso in [o for o in [raiz, *raiz.children_recursive] if o.type == "EMPTY"]:
        malhas = [m for m in osso.children if m.type == "MESH"]
        if not malhas:
            continue
        bpy.ops.object.select_all(action="DESELECT")
        for m in malhas:
            m.select_set(True)
        bpy.context.view_layer.objects.active = malhas[0]
        if len(malhas) > 1:
            bpy.ops.object.join()
        o = bpy.context.object
        o.name = "Malha_" + osso.name
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        o.data.calc_loop_triangles()


def montar(nome):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m = {k: material(k,v) for k,v in PALETAS[nome].items()}
    dio = nome == "DioBrando"
    manon = nome == "Manon"
    w = 1.17 if dio else .91 if manon else .95
    raiz = junta(nome)
    quadril = junta("Quadril", raiz, (0,0,.90))
    torso = junta("Torso", quadril, (0,0,.13))
    cabeca = junta("Cabeca", torso, (0,0,.43))
    peca(quadril, (0,0,.01), (.17*w,.10,.15), m["Secundario"])
    peca(torso, (0,0,.16), (.19*w,.116,.285), m["Principal"])
    peca(torso, (0,-.047,.205), (.13*w,.081,.205), m["Secundario"])
    peca(torso, (0,-.075,.055), (.166*w,.052,.043), m["Acento"], "caixa")
    peca(torso, (0,-.135,.055), (.037,.015,.033), m["Claro"], "caixa")
    peca(cabeca, (0,-.006,.012), (.069,.068,.106), m["Pele"])
    peca(cabeca, (0,-.025,.146), (.117,.103,.147), m["Pele"])
    peca(cabeca, (0,-.054,.096), (.090,.076,.087), m["Pele"])
    peca(cabeca, (0,-.127,.127), (.019,.027,.023), m["Pele"])
    peca(cabeca, (0,-.121,.076), (.031,.012,.009), m["Escuro"])
    peca(cabeca, (0,.015,.207), (.124,.113,.103), m["Cabelo"])
    for lado, sinal in (("E",-1),("D",1)):
        peca(cabeca, (sinal*.107,-.007,.134), (.023,.028,.035), m["Pele"])
        peca(cabeca, (sinal*.045,-.118,.168), (.033,.012,.021), m["Claro"])
        peca(cabeca, (sinal*.046,-.129,.169), (.011,.005,.016), m["Escuro"])
        faixa(cabeca, (sinal*.020,-.123,.198), (sinal*.071,-.110,.188), .013,.011,m["Cabelo"])
        braco = junta("Braco_"+lado, torso, (sinal*.186*w,0,.300))
        antebraco = junta("Antebraco_"+lado, braco, (0,0,-.254))
        mao = junta("Mao_"+lado, antebraco, (0,0,-.218))
        peca(braco, (0,0,-.019), (.079*w,.071,.082), m["Principal"])
        peca(braco, (0,0,-.125), (.056*w,.053,.144), m["Principal"] if dio else m["Pele"])
        peca(antebraco, (0,0,-.100), (.044*w,.045,.120), m["Pele"])
        peca(antebraco, (0,0,-.181), (.050*w,.049,.035), m["Acento"], "caixa")
        peca(mao, (0,-.007,-.042), (.045*w,.035,.068), m["Pele"])
        peca(mao, (sinal*.034,-.021,-.032), (.018,.024,.034), m["Pele"])
        coxa = junta("Coxa_"+lado, quadril, (sinal*.091*w,0,0))
        canela = junta("Canela_"+lado, coxa, (0,0,-.391))
        pe = junta("Pe_"+lado, canela, (0,0,-.390))
        peca(coxa, (0,0,-.18), (.082*w,.075,.224), m["Secundario"])
        peca(canela, (0,0,-.018), (.062*w,.065,.071), m["Secundario"])
        peca(canela, (0,0,-.18), (.061*w,.064,.213), m["Principal"] if dio else m["Secundario"])
        peca(pe, (0,-.013,-.022), (.064*w,.072,.059), m["Escuro"])
        peca(pe, (0,-.056,-.055), (.075*w,.121,.063), m["Escuro"])
        peca(pe, (0,-.112,-.080), (.071*w,.066,.023), m["Acento"], "caixa")
        if dio:
            faixa(torso,(sinal*.075,-.114,.325),(sinal*.130,-.127,.115),.037,.029,m["Claro"],"caixa")
            faixa(quadril,(sinal*.12,.049,.12),(sinal*.156,.082,-.28),.062,.055,m["Principal"],"ponta")
            faixa(cabeca,(sinal*.077,-.036,.235),(sinal*.104,-.034,.329),.059,.076,m["Cabelo"],"ponta")
        elif manon:
            peca(cabeca,(sinal*.114,-.012,.106),(.018,.018,.026),m["Claro"])
            faixa(quadril,(sinal*.113,-.076,.137),(sinal*.159,-.024,-.145),.062,.024,m["Principal"],"ponta")
            peca(braco, (0,0,-.012), (.082,.079,.060), m["Claro"])
        else:
            peca(cabeca,(sinal*.116,-.018,.099),(.030,.024,.028),m["Acento"],"anel",
                 Quaternion(Vector((1,0,0)),math.pi/2))
            peca(canela, (0,-.039,-.175), (.020,.024,.166), m["Acento"])
    if dio:
        faixa(cabeca, (.037,-.102,.225), (-.052,-.040,.344), .079,.066,m["Cabelo"],"ponta")
        peca(cabeca,(0,-.105,.223),(.120,.026,.030),m["Secundario"])
        peca(cabeca,(0,-.134,.226),(.029,.013,.029),m["Acento"],"caixa",
             Quaternion(Vector((0,1,0)),math.pi/4))
    elif manon:
        peca(cabeca,(.038,.083,.267),(.090,.086,.086),m["Cabelo"])
        peca(cabeca,(.046,.092,.300),(.068,.063,.042),m["Acento"])
        faixa(torso,(-.15,-.112,.282),(.145,-.111,.066),.035,.021,m["Acento"],"caixa")
    else:
        for i in range(7):
            ang = i * math.tau / 7
            peca(cabeca,(.101*math.cos(ang),.017+.094*math.sin(ang),.224+.027*(i%2)),
                 (.055,.056,.065),m["Cabelo"])
        peca(cabeca,(.107,.080,.122),(.066,.083,.096),m["Cabelo"])
        faixa(torso,(-.159,-.105,.248),(.129,-.116,.328),.040,.022,m["Acento"],"caixa")
    raiz.scale = (1.073,)*3 if dio else (1.02,)*3 if manon else (1.,)*3
    compactar(raiz)
    DESTINO.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=str((DESTINO/(nome+".fbx")).resolve()),
        use_selection=True, object_types={"EMPTY","MESH"}, bake_anim=False,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, use_triangles=True,
        add_leaf_bones=False, mesh_smooth_type="FACE", path_mode="STRIP")
    vertices = sum(len(o.data.vertices) for o in bpy.context.scene.objects if o.type=="MESH")
    triangulos = sum(len(o.data.loop_triangles) for o in bpy.context.scene.objects if o.type=="MESH")
    print(f"{nome}: {vertices} vértices, {triangulos} triângulos")


for personagem in PALETAS:
    montar(personagem)
