#!/usr/bin/env python3
"""Incorpora os dois pacotes oficiais, sem tocar na árvore de origem da build."""

import argparse
import hashlib
from pathlib import Path
import shutil
import stat
import struct
import tempfile
import zipfile

ORIGEM = "https://github.com/mibel10/CostaLivre2-Downloads/releases/download/"
SUFIXOS = ("albedo", "mask", "normal")
PACOTES = {
    "CL2-HD": (
        "pacote-hd-v1/Costa-Livre-2-Pacote-HD-v1.zip",
        118119427, "8ca1213301ed0278219bc9da190bb4cbea104377b8213106a7c8214f69936d74",
        b"cl2-hd-v1\n", 2048,
        ("carro_borracha", "carro_couro", "carro_pintura", "garagem_metal",
         "garagem_piso", "orla_asfalto", "orla_calcada", "orla_fachada"),
        {"LEIA-ME.txt"},
    ),
    "CL2-ULTRA": (
        "pacote-ultra-v1/CL2-ULTRA-4K-v1.zip",
        277782797, "d78d3ac255ef801853bb1857057a70ce6dcb12d6da20393d76cfd67ab7ec6a00",
        b"cl2-ultra-v1\n", 4096,
        ("ultra_asfalto", "ultra_azulejo", "ultra_couro", "ultra_placa"), set(),
    ),
}


def exigir(condicao, mensagem):
    if not condicao:
        raise ValueError(mensagem)


def abrir(arq, tamanho, sha):
    exigir(arq.stat().st_size == tamanho, f"Tamanho inesperado: {arq.name}")
    with arq.open("rb") as f:
        exigir(hashlib.file_digest(f, "sha256").hexdigest() == sha,
               f"SHA-256 inesperado: {arq.name}")
    return zipfile.ZipFile(arq)


def instalar(arq, destino, grupo):
    _, tamanho, sha, manifesto, resolucao, materiais, extras = PACOTES[grupo]
    r = destino / grupo
    indices = {f"{grupo}/textures/{m}_{s}.png": s
               for m in materiais for s in SUFIXOS}
    manifest = f"{grupo}/manifest.txt"
    with abrir(arq, tamanho, sha) as z:
        nomes = z.namelist()
        exigir(len(nomes) == len(set(nomes)) and set(nomes) == set(indices) | {manifest} | extras,
               f"Lista de arquivos inválida: {grupo}")
        for e in z.infolist():
            modo = stat.S_IFMT(e.external_attr >> 16)
            exigir(modo in (0, stat.S_IFREG) and not e.is_dir() and not e.flag_bits & 1
                   and 0 < e.file_size <= 68 * 1024**2, f"Entrada inválida: {e.filename}")
        exigir(z.getinfo(manifest).file_size == len(manifesto) and z.read(manifest) == manifesto,
               f"Manifesto inválido: {grupo}")
        exigir(not r.exists() and not r.is_symlink(),
               f"Pacote já existe: {r.name}")
        (r / "textures").mkdir(parents=True)
        (r / "manifest.txt").write_bytes(manifesto)
        for nome, tipo in indices.items():
            with z.open(nome) as f:
                h = f.read(29)
                exigir(len(h) == 29 and h[:16] == b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR"
                       and struct.unpack(">II", h[16:24]) == (resolucao, resolucao)
                       and h[24:29] == bytes((8, 6 if tipo == "mask" else 2, 0, 0, 0)),
                       f"PNG incompatível: {nome}")
                with (r / "textures" / Path(nome).name).open("xb") as saida:
                    saida.write(h)
                    shutil.copyfileobj(f, saida, 1024 * 1024)


def preparar(origem, destino, plataforma, hd, ultra):
    raiz = "CostaLivre2_Data"
    exe = "CostaLivre2.exe" if plataforma == "Windows" else "CostaLivre2.x86_64"
    exigir(origem.is_dir() and not origem.is_symlink() and (origem / exe).is_file()
           and (origem / raiz / "globalgamemanagers").is_file(), "Player incompleto")
    exigir(not destino.exists() and not destino.is_symlink(), "Destino já existe")
    def excluir(_pasta, nomes):
        return [nome for nome in nomes if nome.rstrip(" .").casefold().endswith(
            (".pfx", ".p12", ".appxsym"))]

    for item in origem.rglob("*"):
        exigir(not item.is_symlink() and (item.is_dir() or item.is_file()),
               "Player contém link ou arquivo especial")
        exigir(not item.name.rstrip(" .").casefold().endswith((".keystore", ".jks")),
               "Material de assinatura privado não pode entrar no Player")
    with tempfile.TemporaryDirectory(prefix=".cl2-graficos-", dir=destino.parent) as tmp:
        build = Path(tmp) / "player"
        shutil.copytree(origem, build, ignore=excluir)
        dados = build / raiz
        dados.chmod(dados.stat().st_mode | stat.S_IWUSR)
        streaming = dados / "StreamingAssets"
        streaming.mkdir(exist_ok=True)
        streaming.chmod(streaming.stat().st_mode | stat.S_IWUSR)
        instalar(hd, streaming, "CL2-HD")
        instalar(ultra, streaming, "CL2-ULTRA")
        build.rename(destino)
    print(f"{plataforma}: HD (24 mapas) e Ultra (12 mapas) incorporados.")


def main():
    p = argparse.ArgumentParser(description=__doc__)
    sub = p.add_subparsers(dest="acao", required=True)
    u = sub.add_parser("url")
    u.add_argument("grupo", choices=PACOTES)
    a = sub.add_parser("incluir")
    a.add_argument("plataforma", choices=("Windows", "Linux"))
    for x in ("origem", "destino", "hd", "ultra"):
        a.add_argument(x, type=Path)
    args = p.parse_args()
    try:
        if args.acao == "url":
            print(ORIGEM + PACOTES[args.grupo][0])
        else:
            preparar(args.origem, args.destino, args.plataforma, args.hd, args.ultra)
    except (OSError, ValueError, zipfile.BadZipFile) as exc:
        p.exit(1, f"Falha no pacote desktop: {exc}\n")


if __name__ == "__main__":
    main()
