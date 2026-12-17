"""Contrato geométrico: letreiro de Vice sem lote regional. Não é uma captura do Player."""
from pathlib import Path
import re


pasta = Path(__file__).resolve().parents[2] / 'Assets' / 'HarborPrototype'


def ler(nome):
    return ''.join((pasta / (nome + '.cs')).read_text(encoding='utf-8-sig').split())


def medidas(fonte, padrao):
    m = re.search(padrao, fonte)
    if not m:
        raise AssertionError('Rever placa do Arcade: ' + padrao)
    return tuple(map(float, m.groups()))


loja = ler('CostaCity.Lugares').split('privatevoidMontarLoja(')[1]
arcade = loja.split('if(arcade){', 1)[1].split('}else{', 1)[0]
# Eixo Z aqui é a distância da parede para fora, positiva em direção à rua.
pos = r'new\(s\.X,([.\d]+)f,s\.Frente-([.\d]+)f\)'
dim = r'new\(([.\d]+)f,([.\d]+)f,([.\d]+)f\)'
y, z, largura, altura, fundo = medidas(arcade, r'art\.Box\("[^"]+",' + pos + ',' + dim + r',Marinho,bake:false\);')
ty, tz = medidas(arcade, r'art\.Sign\(loja\.Nome,' + pos + r',[.\d]+f,LinenSign\);')
ay, az, al, aa, af = medidas(loja, r'art\.Box\(loja\.Nome\+"awning",' + pos + ',' + dim + r',cor\);')
assert ty == y and .005 < tz - z - fundo / 2 < .03, 'texto dentro ou solto à frente do painel'
assert al >= largura >= 4.8 and altura >= .5 and abs(az - z) + fundo / 2 < af / 2, 'fundo não cobre a inscrição ou sai do toldo'
assert 0 < ay + aa / 2 - (y - altura / 2) < .03, 'painel descolado do toldo'
# Jogador 30 cm dentro da porta, parado, sem mira. O braço da câmera fica na rua.
camera = ler('HarborRunCameraViaria')
pivo, = medidas(camera, r'constfloatAlturaEmPe=([.\d]+)f;')
altura_ombro, recuo = medidas(camera, r'OmbroEmPe=>new\([.\d]+f\*shoulder,([.\d]+)f,-([.\d]+)f\)')
piso, = medidas(ler('CostaOrlaPorto'), r'new\(Peca\.Piso,X,[.\d]+f,Z,L,([.\d]+)f,P\)')
teto, = medidas(ler('CostaLugares'), r'=fichas\?new\(x,z,[.\d]+f,([.\d]+)f,')
olho_y, olho_z = piso + pivo + altura_ombro, recuo - .30
projecao = olho_y + (ty - olho_y) * olho_z / (olho_z - tz)
if projecao > teto:
    # Mesmo se o centro passar acima da alvenaria, a face da placa ainda deve cobri-lo.
    cruzamento = olho_y + (ty - olho_y) * (olho_z - z - fundo / 2) / (olho_z - tz)
    assert abs(cruzamento - y) < altura / 2, 'centro da palavra sem fundo'
print(f'Arcade: inscrição fixa, {(tz-z-fundo/2)*1000:.0f} mm de folga e centro projetado a {projecao:.3f} m na fachada.')
