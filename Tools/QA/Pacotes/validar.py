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
    dados = pasta / "CostaLivre2_Data"
    arquivo(dados / "globalgamemanagers")
    # Standalone do projeto sai em Mono nos dois sistemas. Os diretórios
    # correspondem às saídas do Unity Editor neste perfil, não ao SDK do host.
    assembly = arquivo(dados / "Managed/Assembly-CSharp.dll")
    with assembly.open("rb") as fluxo:
        exigir(fluxo.read(2) == b"MZ", f"Assembly Mono inválido: {assembly.name}")
    runtime = arquivo(pasta / ("MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll" if windows else
                               "CostaLivre2_Data/MonoBleedingEdge/x86_64/libmonobdwgc-2.0.so"))
    with runtime.open("rb") as fluxo:
        imagem_nativa(fluxo, runtime.name, "PE64" if windows else "x86_64")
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


def metadados_il2cpp(pacote, partes, nome):
    with pacote.open(entrada(partes, nome)) as fluxo:
        exigir(fluxo.read(4) == b"\xaf\x1b\xb1\xfa",
               f"Metadados IL2CPP inválidos: {nome}")


def android(pasta):
    # O perfil Android do projeto é APK independente, IL2CPP ARM64.
    with ZipFile(arquivo(pasta / "CostaLivre2.apk")) as apk:
        partes = membros(apk)
        for nome in partes:
            recusar_chave(nome)
        for nome in ("AndroidManifest.xml", "classes.dex", "assets/bin/Data/globalgamemanagers"):
            entrada(partes, nome)
        metadados_il2cpp(apk, partes, "assets/bin/Data/Managed/Metadata/global-metadata.dat")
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


def dll_nativa_appx(appx, carga, nome):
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

def validar_player_unity_appx(appx, carga, manifesto):
    # WinMD expõe metadados, não contém o motor. Valide a DLL real e o
    # registro usado na ativação WinRT antes que o pacote chegue ao console.
    nome = "UnityPlayer.dll"
    dll_nativa_appx(appx, carga, nome)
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


def xml_appx(pacote, partes):
    manifesto = entrada(partes, "AppxManifest.xml")
    exigir(manifesto.file_size <= 8 * 1024**2, "Manifesto UWP grande demais.")
    return ElementTree.fromstring(pacote.read(manifesto))


def versao_appx(texto):
    partes = texto.split(".")
    exigir(len(partes) == 4 and all(p.isascii() and p.isdecimal() and len(p) <= 5 for p in partes),
           f"Versão UWP inválida: {texto!r}")
    versao = tuple(map(int, partes))
    exigir(all(p <= 65535 for p in versao), f"Versão UWP inválida: {texto!r}")
    return versao


def validar_dependencias_appx(pacote_jogo, manifesto, arquitetura):
    # Confira só as dependências declaradas pelo pacote. TargetDeviceFamily é
    # requisito do SO, não um APPX. Não adivinhe o nome do VCLibs nem force uma versão.
    requisitos = manifesto.findall("{*}Dependencies/{*}PackageDependency")
    if not requisitos:
        return
    framework = []
    diretorios = [p for p in pacote_jogo.parent.iterdir()
                  if p.is_dir() and p.name.casefold() == "dependencies"]
    for diretorio in diretorios:
        for caminho in diretorio.rglob("*"):
            if not caminho.is_file() or caminho.suffix.casefold() not in (".appx", ".msix"):
                continue
            with ZipFile(arquivo(caminho)) as pacote:
                partes = membros(pacote)
                nomes_appx(partes)
                doc = xml_appx(pacote, partes)
                identidade = doc.find("{*}Identity")
                exigir(identidade is not None, f"Dependência sem identidade: {caminho.name}")
                props = doc.find("{*}Properties/{*}Framework")
                if props is None or (props.text or "").strip().casefold() != "true":
                    continue
                if identidade.get("ProcessorArchitecture", "neutral").casefold() not in (arquitetura, "neutral"):
                    continue
                entrada(partes, "AppxSignature.p7x")
                entrada(partes, "AppxBlockMap.xml")
                exigir(pacote.testzip() is None, f"Dependência corrompida: {caminho.name}")
                framework.append((identidade.get("Name"), identidade.get("Publisher"),
                                  versao_appx(identidade.get("Version", ""))))
    for requisito in requisitos:
        nome = requisito.get("Name")
        publicador = requisito.get("Publisher")
        minima = versao_appx(requisito.get("MinVersion", "0.0.0.0"))
        exigir(nome and any(n == nome and (not publicador or p == publicador) and v >= minima
                            for n, p, v in framework),
               f"Dependência APPX ausente ou incompatível: {nome or '(sem nome)'} {arquitetura}.")


def xbox(pasta, ultra_origem=None):
    import ultra_xbox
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
        doc = xml_appx(appx, partes)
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
        if ultra_origem is not None or any(nome.casefold().startswith(ultra_xbox.RAIZ_APPX.casefold() + "/") for nome in carga):
            ultra_xbox.conferir_appx(appx, carga, ultra_origem)
        for nome in ("GameAssembly.dll", "baselib.dll"):
            dll_nativa_appx(appx, carga, nome)
        entrada(carga, "Data/globalgamemanagers")
        metadados_il2cpp(appx, carga, "Data/il2cpp_data/Metadata/global-metadata.dat")
        validar_dependencias_appx(jogos[0], doc, "x64")
        exigir(appx.testzip() is None, "Integridade do ZIP do Xbox falhou.")


def validar(raiz, plataforma, ultra_origem=None):
    if plataforma in ("Windows", "Linux"):
        desktop(raiz / plataforma, plataforma)
    elif plataforma == "Android":
        android(raiz / "Android")
    elif plataforma == "Xbox":
        xbox(raiz / "UWP/AppPackagesAppx", ultra_origem)
    else:
        raise ValueError("Plataforma inválida.")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("plataforma", choices=["Windows", "Linux", "Android", "Xbox"])
    cli.add_argument("--builds", type=Path, default=Path("Builds"))
    cli.add_argument("--ultra-xbox-origem", type=Path, help="Exige e confere os bytes Ultra no APPX contra a pasta de preparação.")
    args = cli.parse_args()
    if args.ultra_xbox_origem is not None and args.plataforma != "Xbox":
        cli.error("--ultra-xbox-origem se aplica somente à build Xbox.")
    try:
        validar(args.builds, args.plataforma, args.ultra_xbox_origem)
    except (ValueError, OSError, RuntimeError, BadZipFile, ElementTree.ParseError) as erro:
        cli.exit(1, f"Falha na conferência de {args.plataforma}: {erro}\n")
    print(f"Estrutura de {args.plataforma} conferida. Assinatura e execução requerem validação na plataforma.")
