"""Mapas autorais de Santa Luz para URP/Lit. Python 3, NumPy e Pillow, só no ateliê.

Executar sem parâmetros para produzir os arquivos; --verificar não escreve no projeto.
A imagem é um toro: o primeiro texel é vizinho do último, não uma cópia dele.
"""
import argparse
import io
import re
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


def revestimentos():
    # Usa as mesmas cores e normais que o jogo já distribui. A máscara é
    # registrada por texel ANTES da redução; nenhuma busca de asset em rede.
    for material, fator in (('Concrete', 4), ('Steel', 2), ('CaisCalcada', 1), ('CaisMadeira', 1)):
        ext = '.png' if material.startswith('Cais') else '.jpg'
        rgb = np.asarray(Image.open(PASTA / (material + 'Color' + ext)), dtype='float32') / 255
        nz = np.asarray(Image.open(PASTA / (material + 'Normal' + ext)), dtype='float32')[:, :, 2] / 255
        luz = rgb.mean(axis=2)
        metal = 0
        if material == 'Steel':
            # O óxido é dielétrico e fosco. Preservar o brilho especular no aço exposto.
            ferrugem = limitar((rgb[:, :, 0] - rgb[:, :, 2] - .025) * 8.2)
            ferrugem = ferrugem * ferrugem * (3 - 2 * ferrugem)
            rebaixo = limitar((.39 - luz) * 6)
            relevo = limitar((1 - nz) * 4)
            metal = reduzir(.96 * (1 - ferrugem), fator)
            ao = .985 - .24 * rebaixo - .18 * relevo
            brilho = .66 - .4 * ferrugem - .16 * relevo - .12 * rebaixo
        elif material == 'Concrete':
            poro = limitar((.731 - luz) * 10)
            relevo = limitar((1 - nz) * 12)
            ao = .995 - .33 * poro - .113 * relevo
            brilho = .32 - .139 * poro - .12 * relevo
        elif material == 'CaisCalcada':
            junta = limitar((.666 - luz) * 5)
            chanfro = limitar((1 - nz) * 29)
            ao = .988 - .43 * junta - .16 * chanfro
            brilho = .83 - .47 * junta - .24 * chanfro
        else:
            veio = limitar((.75 - luz) * 3.85)
            fresta = limitar((.56 - luz) * 6.3)
            ao = .987 - .30 * fresta - .18 * limitar((1 - nz) * 43)
            brilho = .397 - .18 * veio - .081 * fresta
        yield material + 'Response.png', resposta(reduzir(ao, fator), reduzir(brilho, fator), metal)


def conferir(nome, dados):
    if 'Normal' in nome:
        modulos = np.linalg.norm(dados.astype('float32') / 127.5 - 1, axis=2)
        assert np.max(np.abs(modulos - 1)) < .008 and np.min(dados[:, :, 2]) > 127
    if 'Response' in nome:
        assert np.max(dados[:, :, 2]) == 0
        if nome == 'SteelResponse.png':
            assert np.percentile(dados[:, :, 0], 5) < 75 and np.median(dados[:, :, 0]) > 215
        else:
            assert np.max(dados[:, :, 0]) == 0
        assert dados[:, :, 1].std() > 1 and dados[:, :, 3].std() > 3
    # A madeira e as placas existentes têm uma junta intencional na borda.
    for eixo in (() if nome.startswith('Cais') else (0, 1)):
        imagem = dados.astype('float32')
        dif = np.abs(imagem - np.roll(imagem, 1, eixo))
        assert np.take(dif, 0, eixo).mean() < 1.6 * dif.mean(), (nome, eixo)
    meta = (PASTA / (nome + '.meta')).read_text()
    for campo in ('enableMipMap: 1', 'isReadable: 0', 'textureCompression: 1', 'wrapU: 0', 'wrapV: 0',
                  'alphaUsage: ' + str(int('Response' in nome)), 'alphaIsTransparency: 0',
                  'sRGBTexture: ' + str(int('Color' in nome)),
                  'textureType: ' + str(int('Normal' in nome)), 'buildTarget: Android'):
        assert campo in meta, (nome, campo)


def verificar_conjunto():
    # Checa a ligação com o catálogo de Resources. Não substitui a importação da Unity.
    bloco = (PASTA.parents[1] / 'HarborBlockout.cs').read_text(encoding='utf-8-sig')
    carga = bloco[bloco.index('internal IEnumerator<object> PreloadWorldTextures()'):]
    carga = carga[:carga.index('bool leve')]
    usados = set()
    fonte = android = 0
    for nome in ('Asphalt', 'TintaViaria', 'Concrete', 'Steel', 'CaisCalcada', 'CaisMadeira'):
        assert '"' + nome + '"' in carga, nome
        for mapa in ('Color', 'Normal', 'Response'):
            recursos = [p for p in PASTA.glob(nome + mapa + '.*') if p.suffix != '.meta']
            assert len(recursos) == 1, recursos
            caminho = recursos[0]
            meta = Path(str(caminho) + '.meta').read_text()
            guid = re.search(r'^guid: ([a-f0-9]{32})$', meta, re.MULTILINE).group(1)
            assert guid not in usados, caminho
            usados.add(guid)
            assert 'sRGBTexture: ' + str(int(mapa == 'Color')) in meta
            assert 'textureType: ' + str(int(mapa == 'Normal')) in meta
            assert 'enableMipMap: 1' in meta and 'isReadable: 0' in meta
            with Image.open(caminho) as im:
                w, h = im.size
                if mapa == 'Color':
                    forma = (w, h)
                if mapa == 'Normal':
                    assert (w, h) == forma
                if mapa == 'Response':
                    assert w * forma[1] == h * forma[0] and im.mode == 'RGBA'
            maximo = max(w, h)
            teto = maximo
            if 'buildTarget: Android' in meta:
                perfil = meta.split('buildTarget: Android')[1]
                teto = int(re.search(r'maxTextureSize: (\d+)', perfil).group(1))
                assert 'overridden: 1' in perfil and 'textureCompression: 1' in perfil
            if maximo >= 1024:
                assert teto == maximo // 2
            if nome in ('Asphalt', 'Concrete', 'Steel'):
                prioridade = 0 if mapa == 'Color' else -1
                assert maximo >= 512 and 'streamingMipmaps: 1' in meta, caminho
                assert f'streamingMipmapsPriority: {prioridade}\n' in meta, caminho
            else:
                assert 'streamingMipmaps: 1' not in meta, caminho
            fonte += w * h
            android += int(w * h * min(1, teto / maximo) ** 2)
    for variante in ('HarborSurfaceResponse', 'HarborSurfaceResponseUltra'):
        modelo = (PASTA / (variante + '.mat')).read_text()
        assert '_SmoothnessTextureChannel: 0' in modelo and '_WorkflowMode: 1' in modelo
        for chave in ('_METALLICSPECGLOSSMAP', '_OCCLUSIONMAP', '_NORMALMAP'):
            assert chave in modelo and chave in bloco
    print(f'{len(usados)} mapas; nível base: {fonte} texels fonte, {android} pelo teto Android (não é VRAM medida)')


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
    gravar(revestimentos(), args.verificar)
    if args.verificar:
        verificar_conjunto()
