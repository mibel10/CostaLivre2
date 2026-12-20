#!/usr/bin/env python3
"""Incorpora os dois pacotes oficiais, sem tocar na árvore de origem da build."""

import argparse
import hashlib
import io
from pathlib import Path
import shutil
import stat
import struct
import tempfile
import zipfile
from collections import defaultdict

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


def carregar_pillow():
    try:
        from PIL import Image
    except ImportError as exc:
        raise ValueError("A auditoria e a recompressão exigem Pillow no empacotador desktop") from exc
    return Image


def conferir_png(h, resolucao, tipo, nome):
    exigir(len(h) == 29 and h[:16] == b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR"
           and struct.unpack(">II", h[16:24]) == (resolucao, resolucao)
           and h[24:29] == bytes((8, 6 if tipo == "mask" else 2, 0, 0, 0)),
           f"PNG incompatível: {nome}")


def examinar_pacote(arq, grupo):
    _, tamanho, sha, manifesto, resolucao, materiais, extras = PACOTES[grupo]
    indices = {f"{grupo}/textures/{m}_{s}.png": s
               for m in materiais for s in SUFIXOS}
    manifest = f"{grupo}/manifest.txt"
    z = abrir(arq, tamanho, sha)
    try:
        nomes = z.namelist()
        exigir(len(nomes) == len(set(nomes)) and set(nomes) == set(indices) | {manifest} | extras,
               f"Lista de arquivos inválida: {grupo}")
        for e in z.infolist():
            modo = stat.S_IFMT(e.external_attr >> 16)
            exigir(modo in (0, stat.S_IFREG) and not e.is_dir() and not e.flag_bits & 1
                   and 0 < e.file_size <= 68 * 1024**2, f"Entrada inválida: {e.filename}")
        exigir(z.getinfo(manifest).file_size == len(manifesto) and z.read(manifest) == manifesto,
               f"Manifesto inválido: {grupo}")
    except (OSError, ValueError, zipfile.BadZipFile):
        z.close()
        raise
    return z, manifesto, resolucao, indices


def pixels(imagem, resolucao, tipo, nome):
    exigir(imagem.format == "PNG" and imagem.size == (resolucao, resolucao)
           and imagem.mode == ("RGBA" if tipo == "mask" else "RGB")
           and not imagem.info, f"PNG com interpretação inesperada: {nome}")
    imagem.load()
    dig = hashlib.sha256()
    for y in range(0, resolucao, 32):
        dig.update(imagem.crop((0, y, resolucao, y + 32)).tobytes())
    return dig.digest()


def so_dados_png(dados):
    # Só reencode PNG sem qualquer chunk auxiliar. Uma implementação de
    # Pillow pode ignorar chunks que outro backend interpreta (gAMA, sRGB,
    # iCCP, transparência etc.); não confie apenas em Image.info.
    pos = 8
    primeiro = True
    viu_idat = False
    while pos + 12 <= len(dados):
        tamanho, tipo = struct.unpack_from(">I4s", dados, pos)
        pos += 12 + tamanho
        if pos > len(dados):
            return False
        if primeiro:
            if tipo != b"IHDR" or tamanho != 13:
                return False
            primeiro = False
        elif tipo == b"IDAT":
            viu_idat |= tamanho > 0
        elif tipo == b"IEND":
            return viu_idat and tamanho == 0 and pos == len(dados)
        else:
            return False
    return False


def recomprimir_png(original, resolucao, tipo, nome, imagem_api):
    # Mantém RGB/RGBA, dimensão, ordem dos texels, canais e a interpretação
    # original sem perfis de cor/metadados. Não converte a textura para paleta
    # e nunca publica um candidato maior ou com pixels diferentes.
    conferir_png(original[:29], resolucao, tipo, nome)
    exigir(so_dados_png(original), f"PNG com metadados ou chunks inválidos, não recomprimir: {nome}")
    with imagem_api.open(io.BytesIO(original)) as fonte:
        digest = pixels(fonte, resolucao, tipo, nome)
        with io.BytesIO() as saida:
            fonte.save(saida, format="PNG", compress_level=6, optimize=False)
            if saida.tell() >= len(original):
                return original, digest
            candidato = saida.getvalue()
    conferir_png(candidato[:29], resolucao, tipo, nome)
    exigir(so_dados_png(candidato), f"Recompressão introduziu metadados: {nome}")
    with imagem_api.open(io.BytesIO(candidato)) as releitura:
        exigir(pixels(releitura, resolucao, tipo, nome) == digest,
               f"Recompressão não preservou todos os pixels: {nome}")
    return candidato, digest


def instalar(arq, destino, grupo, imagem_api=None):
    z, manifesto, resolucao, indices = examinar_pacote(arq, grupo)
    r = destino / grupo
    poupados = 0
    with z:
        exigir(not r.exists() and not r.is_symlink(),
               f"Pacote já existe: {r.name}")
        (r / "textures").mkdir(parents=True)
        (r / "manifest.txt").write_bytes(manifesto)
        for nome, tipo in indices.items():
            arquivo = r / "textures" / Path(nome).name
            with z.open(nome) as f:
                h = f.read(29)
                conferir_png(h, resolucao, tipo, nome)
                if imagem_api is not None:
                    original = h + f.read()
                    otimizado, _ = recomprimir_png(original, resolucao, tipo, nome, imagem_api)
                    poupados += len(original) - len(otimizado)
                    with arquivo.open("xb") as saida:
                        saida.write(otimizado)
                else:
                    with arquivo.open("xb") as saida:
                        saida.write(h)
                        shutil.copyfileobj(f, saida, 1024 * 1024)
    return poupados


def auditar(hd, ultra, recomprimir_pngs):
    imagem_api = carregar_pillow()
    exatos, raster = defaultdict(list), defaultdict(list)
    poupanca = 0
    total = 0
    for arq, grupo in ((hd, "CL2-HD"), (ultra, "CL2-ULTRA")):
        z, _, resolucao, indices = examinar_pacote(arq, grupo)
        with z:
            for nome, tipo in indices.items():
                original = z.read(nome)
                conferir_png(original[:29], resolucao, tipo, nome)
                exatos[hashlib.sha256(original).digest()].append(nome)
                if recomprimir_pngs:
                    otimizado, digest = recomprimir_png(original, resolucao, tipo, nome, imagem_api)
                    poupanca += len(original) - len(otimizado)
                    del otimizado
                else:
                    with imagem_api.open(io.BytesIO(original)) as fonte:
                        digest = pixels(fonte, resolucao, tipo, nome)
                # A GPU interpreta cor e mapas lineares de maneiras distintas.
                raster[(resolucao, tipo, digest)].append(nome)
                total += 1
    print(f"{total} PNGs auditados, {len(exatos)} arquivos únicos, "
          f"{len(raster)} rasters únicos com mesma função/dimensão.")
    for rotulo, grupos in (("Binário", exatos), ("Raster", raster)):
        for nomes in grupos.values():
            if len(nomes) > 1:
                print(f"{rotulo} repetido: {', '.join(nomes)}")
    if recomprimir_pngs:
        print(f"HD + Ultra: {poupanca} bytes de economia instalada comprovada, sem alterar pixels.")


def preparar(origem, destino, plataforma, hd, ultra, recomprimir_pngs=False):
    imagem_api = None
    if recomprimir_pngs:
        try:
            imagem_api = carregar_pillow()
        except ValueError:
            print("Pillow indisponível; os PNGs oficiais serão incluídos sem recompressão.")
            recomprimir_pngs = False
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
        poupados_hd = instalar(hd, streaming, "CL2-HD", imagem_api)
        poupados_ultra = instalar(ultra, streaming, "CL2-ULTRA", imagem_api)
        build.rename(destino)
    total_hd = len(PACOTES["CL2-HD"][5]) * len(SUFIXOS)
    total_ultra = len(PACOTES["CL2-ULTRA"][5]) * len(SUFIXOS)
    print(f"{plataforma}: HD ({total_hd} mapas) e Ultra ({total_ultra} mapas) incorporados.")
    if recomprimir_pngs:
        print(f"HD + Ultra: {poupados_hd + poupados_ultra} bytes a menos na instalação, "
              f"pixels verificados (HD: {poupados_hd}; Ultra: {poupados_ultra}).")


def main():
    p = argparse.ArgumentParser(description=__doc__)
    sub = p.add_subparsers(dest="acao", required=True)
    u = sub.add_parser("url")
    u.add_argument("grupo", choices=PACOTES)
    a = sub.add_parser("incluir")
    a.add_argument("plataforma", choices=("Windows", "Linux"))
    a.add_argument("--recomprimir-pngs", action="store_true")
    for x in ("origem", "destino", "hd", "ultra"):
        a.add_argument(x, type=Path)
    q = sub.add_parser("auditar")
    q.add_argument("hd", type=Path)
    q.add_argument("ultra", type=Path)
    q.add_argument("--recomprimir-pngs", action="store_true")
    args = p.parse_args()
    try:
        if args.acao == "url":
            print(ORIGEM + PACOTES[args.grupo][0])
        elif args.acao == "auditar":
            auditar(args.hd, args.ultra, args.recomprimir_pngs)
        else:
            preparar(args.origem, args.destino, args.plataforma, args.hd, args.ultra, args.recomprimir_pngs)
    except (OSError, ValueError, zipfile.BadZipFile) as exc:
        p.exit(1, f"Falha no pacote desktop: {exc}\n")


if __name__ == "__main__":
    main()
