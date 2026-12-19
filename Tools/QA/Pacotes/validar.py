"""Confere a saída de build antes do upload. Não assina nem executa o jogo."""
import argparse
import stat
import struct
from pathlib import Path
from urllib.parse import unquote
from xml.etree import ElementTree
from zipfile import BadZipFile, ZipFile


def exigir(ok, mensagem):
    if not ok:
        raise ValueError(mensagem)


def arquivo(caminho):
    exigir(caminho.is_file() and not caminho.is_symlink() and caminho.stat().st_size > 0,
           f"Arquivo obrigatório ausente ou vazio: {caminho}")
    return caminho


def imagem_nativa(fluxo, nome, arquitetura):
    cab = fluxo.read(64)
    exigir(len(cab) == 64, f"Cabeçalho truncado: {nome}")
    if arquitetura == "PE64":
        offset = int.from_bytes(cab[60:64], "little")
        exigir(cab[:2] == b"MZ" and 64 <= offset <= 1024 * 1024, f"PE inválido: {nome}")
        fluxo.read(offset - 64)
        exigir(fluxo.read(6) == b"PE\0\0\x64\x86", f"Não é um PE x64: {nome}")
    else:
        maquina = b"\xb7\0" if arquitetura == "ARM64" else b"\x3e\0"
        exigir(cab[:6] == b"\x7fELF\x02\x01" and cab[18:20] == maquina,
               f"Não é um ELF {arquitetura}: {nome}")


def recusar_chave(nome):
    # Os filtros do upload não enxergam o conteúdo de APK, APPX e tar.gz.
    # O certificado público .cer do Xbox precisa acompanhar o pacote.
    exigir(not nome.rstrip(" .").casefold().endswith((".pfx", ".p12", ".keystore", ".jks")),
           "Material de assinatura privado não pode ser incluído na build.")


def conferir_pasta(pasta, *, upload_direto=False):
    # Não seguir atalhos, inclusive junções NTFS, para fora da pasta da build.
    fila = [pasta]
    while fila:
        item = fila.pop()
        info = item.lstat()
        exigir(not stat.S_ISLNK(info.st_mode) and
               not (getattr(info, "st_file_attributes", 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT),
               "Não empacote links ou junções na build.")
        if stat.S_ISDIR(info.st_mode):
            fila.extend(item.iterdir())
        else:
            exigir(stat.S_ISREG(info.st_mode), "Arquivo especial na pasta da build.")
            # As duas exclusões literais de build.yml só valem para pastas
            # de upload direto. Nunca pular o conteúdo de APK, APPX ou TAR.
            if upload_direto and item.name.endswith((".pfx", ".p12")):
                continue
            recusar_chave(item.name)


def desktop(pasta, plataforma):
    # As duas pastas são publicadas inteiras, não apenas os binários.
    windows = plataforma == "Windows"
    conferir_pasta(pasta, upload_direto=windows)
    executavel = "CostaLivre2.exe" if windows else "CostaLivre2.x86_64"
    motor = "UnityPlayer.dll" if windows else "UnityPlayer.so"
    for nome in (executavel, motor):
        with arquivo(pasta / nome).open("rb") as fluxo:
            imagem_nativa(fluxo, nome, "PE64" if windows else "x86_64")
    arquivo(pasta / "CostaLivre2_Data/globalgamemanagers")
    if not windows:
        exigir((pasta / executavel).stat().st_mode & 0o111, "Binário Linux sem bit de execução.")


def membros(pacote):
    partes = {}
    for entrada in pacote.infolist():
        if entrada.is_dir():
            continue
        nome = entrada.filename.replace("\\", "/")
        exigir(nome not in partes, f"Entrada duplicada: {nome}")
        partes[nome] = entrada
    return partes


def entrada(partes, nome):
    exigir(nome in partes and partes[nome].file_size > 0, f"Entrada ausente ou vazia: {nome}")
    return partes[nome]


def android(pasta):
    # O perfil Android do projeto é APK independente, IL2CPP ARM64.
    with ZipFile(arquivo(pasta / "CostaLivre2.apk")) as apk:
        partes = membros(apk)
        for nome in partes:
            recusar_chave(nome)
        for nome in ("AndroidManifest.xml", "classes.dex"):
            entrada(partes, nome)
        for nome in ("lib/arm64-v8a/libunity.so", "lib/arm64-v8a/libil2cpp.so"):
            with apk.open(entrada(partes, nome)) as fluxo:
                imagem_nativa(fluxo, nome, "ARM64")
        exigir(apk.testzip() is None, "Integridade do ZIP do Android falhou.")


def nomes_appx(partes):
    # MakeAppx usa nomes URI no ZIP e caminhos locais no manifesto. Decodificar
    # uma única vez, nunca como formulário (+ é literal), e abrir o ZipInfo real.
    indice = {}
    vistos = set()
    for chave, info in partes.items():
        nome = unquote(chave, errors="strict")
        exigir(nome.count("/") == chave.count("/") and not any(c in nome for c in ("\\", "\0", ":"))
               and all(p not in ("", ".", "..") for p in nome.split("/")),
               f"Caminho APPX inválido: {chave!r}")
        recusar_chave(nome)
        canonico = nome.casefold()
        exigir(canonico not in vistos, f"Entrada APPX duplicada: {nome!r}")
        vistos.add(canonico)
        indice[nome] = info
    return indice


def validar_player_unity_appx(appx, carga, manifesto):
    # WinMD expõe metadados, não contém o motor. Valide a DLL real e o
    # registro usado na ativação WinRT antes que o pacote chegue ao console.
    nome = "UnityPlayer.dll"
    dll = entrada(carga, nome)
    with appx.open(dll) as fluxo:
        dos = fluxo.read(64)
        exigir(len(dos) == 64 and dos[:2] == b"MZ", f"Cabeçalho MZ inválido: {nome}")
        offset = int.from_bytes(dos[60:64], "little")
        exigir(64 <= offset <= min(dll.file_size - 26, 1024 * 1024),
               f"Cabeçalho PE inválido: {nome}")
        fluxo.seek(offset)
        assinatura, maquina, tamanho, flags, formato = struct.unpack("<4sH14xHHH", fluxo.read(26))
        exigir(assinatura == b"PE\0\0" and maquina == 0x8664 and formato == 0x20B
               and tamanho >= 112 and offset + 24 + tamanho <= dll.file_size
               and flags & 0x2002 == 0x2002,
               f"Não é uma DLL PE32+ x64 válida: {nome}")

    registros = []
    for extensao in manifesto.iterfind(".//{*}Extension"):
        if extensao.get("Category") != "windows.activatableClass.inProcessServer":
            continue
        for servidor in extensao.findall("{*}InProcessServer"):
            for classe in servidor.findall("{*}ActivatableClass"):
                if classe.get("ActivatableClassId") == "UnityPlayer.AppCallbacks":
                    registros.append([p.text for p in servidor.findall("{*}Path")])
    exigir(len(registros) == 1 and registros[0] == [nome],
           f"Manifesto precisa registrar UnityPlayer.AppCallbacks para {nome} exatamente uma vez.")


def xbox(pasta):
    # A CI gera SideloadOnly, sem bundle. VCLibs e outras dependências não são o jogo.
    conferir_pasta(pasta, upload_direto=True)
    jogos = [p for p in pasta.rglob("*") if p.is_file() and p.suffix.lower() == ".appx"
             and all(s.lower() != "dependencies" for s in p.relative_to(pasta).parts[:-1])]
    exigir(len(jogos) == 1, "Esperava exatamente um APPX do jogo fora de Dependencies.")
    arquivo(jogos[0].with_name("CostaLivre2-Test.cer"))
    with ZipFile(arquivo(jogos[0])) as appx:
        partes = membros(appx)
        for nome in ("AppxBlockMap.xml", "AppxSignature.p7x"):
            entrada(partes, nome)
        manifesto = entrada(partes, "AppxManifest.xml")
        exigir(manifesto.file_size <= 8 * 1024**2, "Manifesto UWP grande demais.")
        doc = ElementTree.fromstring(appx.read(manifesto))
        identidade = doc.find("{*}Identity")
        exigir(identidade is not None and identidade.get("Name") == "CostaLivre2"
               and identidade.get("ProcessorArchitecture", "").lower() == "x64",
               "Identidade UWP incompatível com CostaLivre2 x64.")
        apps = doc.findall("{*}Applications/{*}Application")
        exigir(apps, "APPX sem aplicativo.")
        carga = nomes_appx(partes)
        for app in apps:
            nome = app.get("Executable", "").replace("\\", "/")
            with appx.open(entrada(carga, nome)) as fluxo:
                imagem_nativa(fluxo, nome, "PE64")
        validar_player_unity_appx(appx, carga, doc)
        exigir(appx.testzip() is None, "Integridade do ZIP do Xbox falhou.")


def validar(raiz, plataforma):
    if plataforma in ("Windows", "Linux"):
        desktop(raiz / plataforma, plataforma)
    elif plataforma == "Android":
        android(raiz / "Android")
    elif plataforma == "Xbox":
        xbox(raiz / "UWP/AppPackagesAppx")
    else:
        raise ValueError("Plataforma inválida.")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("plataforma", choices=["Windows", "Linux", "Android", "Xbox"])
    cli.add_argument("--builds", type=Path, default=Path("Builds"))
    args = cli.parse_args()
    try:
        validar(args.builds, args.plataforma)
    except (ValueError, OSError, RuntimeError, BadZipFile, ElementTree.ParseError) as erro:
        cli.exit(1, f"Falha na conferência de {args.plataforma}: {erro}\n")
    print(f"Estrutura de {args.plataforma} conferida. Assinatura e execução requerem validação na plataforma.")
