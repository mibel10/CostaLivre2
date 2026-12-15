"""Mapas autorais de Santa Luz para URP/Lit. Python 3, NumPy e Pillow, só no ateliê.

Executar sem parâmetros para produzir os arquivos; --verificar não escreve no projeto.
A imagem é um toro: o primeiro texel é vizinho do último, não uma cópia dele.
"""
import argparse
import io
from pathlib import Path

import numpy as np
from PIL import Image

PASTA = Path(__file__).resolve().parents[2] / 'Assets/HarborPrototype/Resources/Harbor'


def limitar(a):
    return np.clip(a, 0, 1)


def byte(a):
    return np.rint(np.clip(a, 0, 255)).astype('uint8')


def ruido(rng, n, largura, altura=None):
    """Reamostra com vizinhos do lado oposto, inclusive nos cantos."""
    a = rng.standard_normal((altura or largura, largura), dtype=np.float32)
    if a.shape == (n, n):
        return a
    p = Image.fromarray(np.pad(a, 2, mode='wrap'))
    return np.asarray(p.resize((n, n), Image.Resampling.BICUBIC,
                               box=(2, 2, p.width - 2, p.height - 2)))


def reduzir(a, fator):
    h, w = a.shape
    return a.reshape(h // fator, fator, w // fator, fator).mean((1, 3))


def normal(altura):
    # +Y de uma textura Unity aponta para cima; em uma imagem a linha cresce para baixo.
    x = (np.roll(altura, 1, 1) - np.roll(altura, -1, 1)) * .5
    y = (np.roll(altura, -1, 0) - np.roll(altura, 1, 0)) * .5
    s = 127.5 / np.sqrt(x*x + y*y + 1)
    return byte(np.dstack([127.5 + x*s, 127.5 + y*s, 127.5 + s]))


def resposta(oclusao, brilho, metal=0):
    # R metalicidade, G luz indireta restante, B livre, A suavidade. Nunca transparência.
    rgba = np.zeros((*brilho.shape, 4), dtype='uint8')
    rgba[:, :, 0] = byte(metal * 255)
    rgba[:, :, 1] = byte(oclusao * 255)
    rgba[:, :, 3] = byte(brilho * 255)
    return rgba


def pavimento():
    # 8 m: brita fina basáltica fria, conchas claras, ligante e fios de remendo.
    n = 2048
    rng = np.random.default_rng(72016)
    fundo = .60 * ruido(rng, n, 5) + .31 * ruido(rng, n, 19) + .19 * ruido(rng, n, 53)
    sal = limitar(.34 + .29 * ruido(rng, n, 16) + .15 * ruido(rng, n, 91))
    pedra = ruido(rng, n, 768) + .35 * ruido(rng, n, 1320)
    grao = ruido(rng, n, n)
    brita = limitar(1.9 * pedra - .64)
    concha = brita * limitar((ruido(rng, n, 402) - .69) * 2)
    poro = limitar(-1.4 * pedra - .95)
    # Fissuras descontínuas, com máscara de erosão em vez de um traço repetido.
    linha = ruido(rng, n, 4) + .12 * ruido(rng, n, 22) + .029 * ruido(rng, n, 94)
    linha += .008 * ruido(rng, n, 440)
    fissura = limitar(1.22 - np.abs(linha) * 85) * limitar(.52 - fundo + .18 * pedra)
    desgaste = limitar(.5 + .34 * fundo + .21 * ruido(rng, n, 28, 5))
    base = 65 + 9 * fundo + 8 * sal + 6 * grao + 19 * brita + 25 * concha - 16 * poro - 34 * fissura
    yield 'AsphaltColor.jpg', byte(np.dstack([base + 5 * concha, base + 4, base + 6 - 7 * concha]))
    relevo = .39 * brita + .11 * grao - .29 * poro - 1.58 * fissura + .34 * fundo
    yield 'AsphaltNormal.jpg', normal(relevo)
    # Encharcado: composto liso nos sulcos, brita ainda em relevo. O multiplicador
    # de _Smoothness cai a .28 a seco; brilho não é uma máscara de poças pintadas.
    ao = .98 - .27 * poro - .51 * fissura - .07 * np.maximum(-fundo, 0)
    potencial = .86 - .14 * desgaste - .18 * brita + .055 * poro - .15 * sal - .26 * fissura
    yield 'AsphaltResponse.png', resposta(reduzir(ao, 4), reduzir(potencial, 4))


def sinalizacao():
    n = 256
    rng = np.random.default_rng(72017)
    grumo = ruido(rng, n, 90) + .36 * ruido(rng, n, n)
    goma = limitar(.3 + .33 * ruido(rng, n, 17, 8))
    lasca = limitar((grumo + 1.3 * goma - 1.92) * 3.1)
    pigmento = 242 - 23 * goma - 142 * lasca - 6 * grumo
    yield 'TintaViariaColor.png', byte(np.dstack([pigmento, pigmento, pigmento - 5]))
    yield 'TintaViariaNormal.png', normal(-.74 * lasca + .1 * grumo)
    yield 'TintaViariaResponse.png', resposta(.99 - .23 * lasca, .85 - .24 * goma - .29 * lasca)


def conferir(nome, dados):
    if 'Normal' in nome:
        modulos = np.linalg.norm(dados.astype('float32') / 127.5 - 1, axis=2)
        assert np.max(np.abs(modulos - 1)) < .008 and np.min(dados[:, :, 2]) > 127
    if 'Response' in nome:
        assert np.max(dados[:, :, 0]) == 0 and np.max(dados[:, :, 2]) == 0
        assert dados[:, :, 1].std() > 1 and dados[:, :, 3].std() > 3
    for eixo in (0, 1):
        imagem = dados.astype('float32')
        dif = np.abs(imagem - np.roll(imagem, 1, eixo))
        assert np.take(dif, 0, eixo).mean() < 1.6 * dif.mean(), (nome, eixo)
    meta = (PASTA / (nome + '.meta')).read_text()
    for campo in ('enableMipMap: 1', 'isReadable: 0', 'textureCompression: 1', 'wrapU: 0', 'wrapV: 0',
                  'alphaIsTransparency: 0', 'sRGBTexture: ' + str(int('Color' in nome)),
                  'textureType: ' + str(int('Normal' in nome)), 'buildTarget: Android'):
        assert campo in meta, (nome, campo)


def gravar(mapa, verificar):
    for nome, pixels in mapa:
        conferir(nome, pixels)
        via = io.BytesIO()
        if nome.endswith('.jpg'):
            Image.fromarray(pixels).save(via, 'JPEG', quality=94, subsampling=0, optimize=True)
        else:
            Image.fromarray(pixels).save(via, 'PNG', compress_level=9)
        if verificar:
            assert (PASTA / nome).read_bytes() == via.getvalue(), 'Diferença: ' + nome
        else:
            (PASTA / nome).write_bytes(via.getvalue())
        print(nome, pixels.shape, len(via.getvalue()), 'bytes')


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--verificar', action='store_true')
    args = p.parse_args()
    gravar(pavimento(), args.verificar)
    gravar(sinalizacao(), args.verificar)
