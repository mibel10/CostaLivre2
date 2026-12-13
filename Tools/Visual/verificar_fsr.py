#!/usr/bin/env python3
"""Valida capturas Shift+F8 em Fotos/Par-FSR-*. Não mede GPU ou FPS."""
import argparse
import csv
import hashlib
from pathlib import Path
import struct
import zlib


def conferir(certo, mensagem):
    if not certo:
        raise ValueError(mensagem)


def png(caminho, tamanho):
    conferir(0 < caminho.stat().st_size <= 2 * 1024 * 1024, f'Tamanho inválido: {caminho.name}')
    buf = caminho.read_bytes()
    conferir(buf[:8] == b'\x89PNG\r\n\x1a\n', f'Não é PNG: {caminho.name}')
    i, blocos = 8, []
    while i + 12 <= len(buf):
        n, tag = struct.unpack_from('>I4s', buf, i)
        fim = i + 8 + n
        conferir(fim + 4 <= len(buf), 'PNG truncado: ' + caminho.name)
        crc, = struct.unpack_from('>I', buf, fim)
        conferir(crc == zlib.crc32(buf[i+4:fim]), 'CRC incorreto: ' + caminho.name)
        if tag == b'IHDR':
            conferir(n == 13 and not blocos and struct.unpack_from('>II', buf, i + 8) == tamanho,
                     'Resolução diferente da escala registrada: ' + caminho.name)
        blocos.append(tag)
        i = fim + 4
        if tag == b'IEND':
            break
    conferir(i == len(buf) and blocos and blocos[0] == b'IHDR' and
             blocos[-1] == b'IEND' and b'IDAT' in blocos, 'PNG incompleto: ' + caminho.name)
    return hashlib.sha256(buf).digest()


def validar(pasta):
    with (pasta/'serie.csv').open(encoding='utf-8-sig', newline='') as f:
        linhas = list(csv.DictReader(f))
    conferir(len(linhas) == 10, 'São necessários cinco pares.')
    config, grade = None, {}
    for linha in linhas:
        atual = tuple(int(linha[k]) for k in ('largura', 'altura', 'escala', 'preset'))
        if config is None:
            config = atual
        w, h, e, p = atual
        conferir(atual == config and 0 < w <= 1280 and 0 < h <= 720 and 0 < e < 100 and p >= 0,
                 'Resolução, escala ou preset inválidos/inconsistentes.')
        i, filtro = int(linha['quadro']), linha['filtro']
        conferir(0 <= i <= 4 and filtro in {'linear', 'fsr1'} and (i, filtro) not in grade,
                 'Quadro inválido ou duplicado.')
        conferir(int(linha['pan_miligraus']) == (i - 2) * 360, 'Movimento de câmera incompatível.')
        arquivo = pasta/f'{i:02d}-{filtro}.png'
        grade[i, filtro] = png(arquivo, (w, h))
    return config, grade


def recorte(pasta, config, roi):
    # Dependência opcional só para a análise de pixels, nunca para o jogo.
    from PIL import Image, ImageChops, ImageStat
    x, y, w, h = map(int, roi.split(','))
    conferir(0 <= x < x+w <= config[0] and 0 <= y < y+h <= config[1], 'Recorte fora da imagem.')
    for i in range(5):
        par = []
        for filtro in ('linear', 'fsr1'):
            with Image.open(pasta/f'{i:02d}-{filtro}.png') as img:
                par.append(img.crop((x, y, x+w, y+h)).convert('L'))
        delta = ImageChops.difference(*par)
        print(f'{i:02d}: diferença absoluta média no recorte: {ImageStat.Stat(delta).mean[0]:.3f}/255')
    print('Diferença não é pontuação de qualidade. Inspecione contornos e tremulação em 100%.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('pasta', type=Path)
    parser.add_argument('--regiao', help='Opcional: esquerda,topo,largura,altura em pixels (requer Pillow).')
    args = parser.parse_args()
    try:
        config, grade = validar(args.pasta)
        print('5 pares íntegros: %dx%d, cena %d%%, preset %d.' % config)
        if any(grade[i, 'linear'] == grade[i, 'fsr1'] for i in range(5)):
            print('Atenção: há arquivos idênticos entre filtros. Verifique o enquadramento e o pipeline.')
        if any(len({grade[i, k] for i in range(5)}) < 5 for k in ('linear', 'fsr1')):
            print('Atenção: a sequência contém imagens repetidas; confira o movimento.')
        if args.regiao:
            recorte(args.pasta, config, args.regiao)
    except (OSError, ValueError, KeyError, TypeError, ImportError, csv.Error) as e:
        parser.error(str(e))
