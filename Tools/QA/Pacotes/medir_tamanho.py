#!/usr/bin/env python3
"""Mede a instalação sem extrair arquivos ou executar o jogo."""

import argparse
from collections import defaultdict
import hashlib
import json
from pathlib import Path, PurePosixPath
import stat
import tarfile
import zipfile


def nome_local(nome):
    p = PurePosixPath(nome)
    if p.is_absolute() or '..' in p.parts or '\\' in nome or not p.parts:
        raise ValueError(f'Nome de arquivo inesperado: {nome!r}')
    return p.as_posix()


def ler_tar(pacote):
    for arquivo in pacote:
        if arquivo.isdir():
            continue
        if not arquivo.isfile():
            raise ValueError(f'Entrada não é arquivo regular: {arquivo.name!r}')
        yield nome_local(arquivo.name), arquivo.size, None


def ler(origem, duplicados):
    if origem.is_symlink():
        raise ValueError('A origem não pode ser um link')
    if origem.is_dir():
        for a in origem.rglob('*'):
            metadados = a.lstat()
            if stat.S_ISDIR(metadados.st_mode):
                continue
            if not stat.S_ISREG(metadados.st_mode):
                raise ValueError(f'Não é arquivo regular: {a.relative_to(origem)}')
            yield nome_local(a.relative_to(origem).as_posix()), metadados.st_size, a.open if duplicados else None
    elif origem.name.lower().endswith(('.tar.gz', '.tgz')):
        if duplicados:
            raise ValueError('Use uma instalação em pasta para comparar conteúdo do TAR')
        with tarfile.open(origem, 'r|gz') as pacote:
            yield from ler_tar(pacote)
    else:
        with zipfile.ZipFile(origem) as pacote:
            arquivos = [e for e in pacote.infolist() if not e.is_dir()]
            if len(arquivos) == 1 and arquivos[0].filename.lower().endswith(('.tar.gz', '.tgz')):
                if duplicados:
                    raise ValueError('Use uma instalação em pasta para comparar conteúdo do TAR interno')
                with pacote.open(arquivos[0]) as interno, tarfile.open(fileobj=interno, mode='r|gz') as tar:
                    yield from ler_tar(tar)
                return
            # O contexto do ZIP permanece aberto até o relatório terminar.
            yield from analisar_zip(pacote, arquivos, duplicados)


def analisar_zip(pacote, arquivos, duplicados):
    for e in arquivos:
        modo = stat.S_IFMT(e.external_attr >> 16)
        if modo not in (0, stat.S_IFREG) or e.flag_bits & 1:
            raise ValueError(f'Entrada não é arquivo regular disponível: {e.filename!r}')
        yield nome_local(e.filename), e.file_size, (lambda _modo='rb', e=e: pacote.open(e)) if duplicados else None


def categoria(nome):
    partes = PurePosixPath(nome).parts
    for pacote in ('CL2-HD', 'CL2-ULTRA'):
        if pacote in partes:
            return pacote
    ext = PurePosixPath(nome).suffix.lower()
    if ext in {'.mp4', '.mov', '.webm', '.ogv', '.avi'}:
        return 'Vídeo avulso'
    if ext in {'.ogg', '.mp3', '.wav', '.flac', '.aac'}:
        return 'Áudio avulso'
    return 'Jogo e runtime (inclui mídia empacotada)'


def inventario(origem, limite=20, duplicados=False):
    # Caminho normal do CI: apenas metadados. No ZIP, o modo de hash precisa
    # do contexto aberto durante a leitura dos arquivos selecionados.
    if duplicados and origem.is_file() and not origem.is_symlink() and not origem.name.lower().endswith(('.tar.gz', '.tgz')):
        with zipfile.ZipFile(origem) as pacote:
            arquivos = [e for e in pacote.infolist() if not e.is_dir()]
            if len(arquivos) == 1 and arquivos[0].filename.lower().endswith(('.tar.gz', '.tgz')):
                raise ValueError('Use uma instalação em pasta para comparar conteúdo do TAR interno')
            return resumir(origem, listar(analisar_zip(pacote, arquivos, True)), limite, True)
    return resumir(origem, listar(ler(origem, duplicados)), limite, duplicados)


def listar(entradas):
    vistos = {}
    for nome, tamanho, abrir in entradas:
        if nome in vistos:
            raise ValueError(f'Entrada repetida: {nome}')
        vistos[nome] = (tamanho, abrir)
    return vistos


def resumir(origem, vistos, limite, duplicados):
    if not vistos:
        raise ValueError('Nenhum arquivo no pacote')
    categorias = defaultdict(int)
    candidatos = defaultdict(list)
    for nome, (tamanho, abrir) in vistos.items():
        categorias[categoria(nome)] += tamanho
        if duplicados and tamanho:
            candidatos[tamanho].append((nome, abrir))
    repetidos = []
    for tamanho, grupo in candidatos.items():
        if len(grupo) < 2:
            continue
        conteudos = defaultdict(list)
        for nome, abrir in grupo:
            # SHA-256 aqui apenas compara a identidade de arquivos; a lista
            # não autoriza substituir caminhos que tenham funções diferentes.
            with abrir('rb') as arquivo:
                identidade = hashlib.sha256()
                for bloco in iter(lambda: arquivo.read(1024 * 1024), b''):
                    identidade.update(bloco)
                conteudos[identidade.hexdigest()].append(nome)
        for nomes in conteudos.values():
            if len(nomes) > 1:
                repetidos.append({'arquivos': sorted(nomes), 'bytes_repetidos': tamanho * (len(nomes) - 1)})
    maiores = sorted(vistos, key=lambda n: (-vistos[n][0], n))[:limite]
    return {
        'arquivos': len(vistos),
        'bytes_instalados_logicos': sum(categorias.values()),
        'bytes_do_arquivo_de_distribuicao': origem.stat().st_size if origem.is_file() else None,
        'categorias': dict(sorted(categorias.items())),
        'maiores': [{'arquivo': nome, 'bytes': vistos[nome][0]} for nome in maiores],
        'duplicados_exatos': sorted(repetidos, key=lambda g: (-g['bytes_repetidos'], g['arquivos'])) if duplicados else None,
    }


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('origem', type=Path, help='Raiz instalada, ZIP, TAR.GZ ou ZIP do Actions com o TAR.GZ Linux')
    p.add_argument('--maiores', type=int, default=20)
    p.add_argument('--duplicados', action='store_true', help='Compara bytes só nos candidatos de tamanho igual; não apaga nada')
    a = p.parse_args()
    if not 1 <= a.maiores <= 200:
        p.error('--maiores precisa estar entre 1 e 200')
    try:
        print(json.dumps(inventario(a.origem, a.maiores, a.duplicados), ensure_ascii=False, indent=2))
    except (OSError, ValueError, zipfile.BadZipFile, tarfile.TarError) as exc:
        p.exit(1, f'Não foi possível medir: {exc}\n')


if __name__ == '__main__':
    main()
