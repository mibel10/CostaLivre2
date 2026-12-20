#!/usr/bin/env python3
"""Prepara texturas Ultra 4K BC3 para inclusão no APPX antes de assiná-lo."""
import argparse
import hashlib
import importlib.util
import io
from pathlib import Path
import struct
import tempfile
from zipfile import BadZipFile

GRUPO = "CL2-ULTRA"
MANIFESTO = b"cl2-ultra-xbox-bc3-v1\n"
RAIZ_APPX = "Data/StreamingAssets/" + GRUPO
DIMENSAO = 4096


def tamanho_bc3(lado):
    return 16 * max(1, (lado + 3) // 4) ** 2


TAMANHO_MAPA = sum(tamanho_bc3(1 << i) for i in range(DIMENSAO.bit_length()))
MATERIAIS = ("ultra_asfalto", "ultra_azulejo", "ultra_couro", "ultra_placa")
SUFIXOS = ("albedo", "normal", "mask")
MAPAS = {f"textures/{m}_{s}.bc3": s for m in MATERIAIS for s in SUFIXOS}


def exigir(condicao, mensagem):
    if not condicao:
        raise ValueError(mensagem)


def contrato_origem():
    local = Path(__file__).with_name("incluir-graficos-desktop.py")
    spec = importlib.util.spec_from_file_location("pacotes_desktop", local)
    fonte = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(fonte)
    return fonte


def mip_bc3(imagem, tipo, imagem_api):
    lado = imagem.width
    rgba = imagem
    try:
        if tipo == "normal":
            # URP decodifica X em alpha e Y em verde em UnpackNormalmapRGorAG.
            r, g, b = imagem.split()
            branco = imagem_api.new("L", imagem.size, 255)
            try:
                rgba = imagem_api.merge("RGBA", (branco, g, branco, r))
            finally:
                for canal in (r, g, b, branco):
                    canal.close()
        elif imagem.mode != "RGBA":
            rgba = imagem.convert("RGBA")
        with io.BytesIO() as fluxo:
            rgba.save(fluxo, "DDS", pixel_format="DXT5")
            dados = fluxo.getbuffer()
            try:
                exigir(len(dados) == 128 + tamanho_bc3(lado) and dados[:4] == b"DDS "
                       and dados[84:88] == b"DXT5"
                       and struct.unpack_from("<II", dados, 12) == (lado, lado),
                       f"Encoder DXT5 devolveu bloco inesperado: {lado}px {tipo}")
                return bytes(dados[128:])
            finally:
                dados.release()
    finally:
        if rgba is not imagem:
            rgba.close()


def gravar_mips(imagem, saida, tipo, imagem_api):
    # O primeiro row do PNG é o topo. O buffer Unity é ordenado começando
    # por y=0, embaixo, como a textura resultante de LoadImage no desktop.
    atual = imagem.transpose(imagem_api.Transpose.FLIP_TOP_BOTTOM)
    try:
        for lado in (imagem.width >> i for i in range(imagem.width.bit_length())):
            if lado != atual.width:
                if tipo == "mask":
                    # Canais PBR são independentes: o alpha é brilho, não
                    # transparência. O resize RGBA comum pré-multiplicaria RGB.
                    canais = atual.split()
                    pequenos = [c.resize((lado, lado), imagem_api.Resampling.BOX) for c in canais]
                    try:
                        reduzida = imagem_api.merge("RGBA", pequenos)
                    finally:
                        for canal in canais + tuple(pequenos):
                            canal.close()
                else:
                    reduzida = atual.resize((lado, lado), imagem_api.Resampling.BOX)
                atual.close()
                atual = reduzida
            saida.write(mip_bc3(atual, tipo, imagem_api))
    finally:
        atual.close()


def preparar(arquivo, destino):
    from PIL import Image
    fonte = contrato_origem()
    pacote = destino / GRUPO
    exigir(not pacote.exists(), f"Pacote Ultra já preparado em {pacote}.")
    destino.mkdir(parents=True, exist_ok=True)
    zip_arquivo, _, resolucao, indices = fonte.examinar_pacote(arquivo, GRUPO)
    with zip_arquivo as z, tempfile.TemporaryDirectory(dir=destino) as t:
        temporario = Path(t) / GRUPO
        (temporario / "textures").mkdir(parents=True)
        for nome, tipo in indices.items():
            saida = temporario / "textures" / Path(nome).with_suffix(".bc3").name
            with z.open(nome) as entrada:
                dados = entrada.read()
            fonte.conferir_png(dados[:29], resolucao, tipo, nome)
            exigir(fonte.so_dados_png(dados), f"Chunks PNG inesperados: {nome}")
            with io.BytesIO(dados) as fluxo, Image.open(fluxo) as png:
                png.load()
                exigir(png.size == (DIMENSAO, DIMENSAO)
                       and png.mode == ("RGBA" if tipo == "mask" else "RGB"),
                       f"Imagem Ultra incompatível: {nome}")
                with saida.open("xb") as f:
                    gravar_mips(png, f, tipo, Image)
            exigir(saida.stat().st_size == TAMANHO_MAPA, f"Cadeia BC3 incompleta: {nome}")
        exigir({p.relative_to(temporario).as_posix() for p in temporario.rglob("*.bc3")} == MAPAS.keys(),
               "A lista das texturas produzidas não corresponde ao contrato Xbox.")
        (temporario / "manifest.txt").write_bytes(MANIFESTO)
        temporario.rename(pacote)
    print(f"Ultra Xbox incorporável: {len(MAPAS)} texturas BC3 4K, {TAMANHO_MAPA * len(MAPAS)} bytes.")


def conferir_appx(appx, carga, origem=None):
    esperados = {f"{RAIZ_APPX}/manifest.txt"} | {f"{RAIZ_APPX}/{nome}" for nome in MAPAS}
    vistos = {nome for nome in carga if nome.casefold().startswith(RAIZ_APPX.casefold() + "/")}
    exigir(vistos == esperados, "APPX sem pacote Ultra completo ou com arquivos Ultra inesperados.")
    manifesto = carga[f"{RAIZ_APPX}/manifest.txt"]
    exigir(manifesto.file_size == len(MANIFESTO) and appx.read(manifesto) == MANIFESTO,
           "Manifesto Ultra Xbox incompatível.")
    for nome in MAPAS:
        entrada = carga[f"{RAIZ_APPX}/{nome}"]
        exigir(entrada.file_size == TAMANHO_MAPA, f"Textura Ultra no APPX truncada: {nome}")
        if origem:
            with appx.open(entrada) as empacotada, (origem / GRUPO / nome).open("rb") as fonte:
                exigir(hashlib.file_digest(empacotada, "sha256").digest()
                       == hashlib.file_digest(fonte, "sha256").digest(),
                       f"MakeAppx alterou os bytes da textura: {nome}")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("arquivo", type=Path, help="ZIP oficial Ultra 4K v1.")
    cli.add_argument("destino", type=Path, help="Pasta que receberá CL2-ULTRA.")
    args = cli.parse_args()
    try:
        preparar(args.arquivo, args.destino)
    except (OSError, BadZipFile, ValueError) as erro:
        cli.exit(1, f"Falha ao preparar Ultra Xbox: {erro}\n")
