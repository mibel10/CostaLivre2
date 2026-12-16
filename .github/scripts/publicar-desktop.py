#!/usr/bin/env python3
"""Seleciona builds oficiais e prepara uma pré-release em rascunho."""

import gzip
import hashlib
import http.client
import json
import os
import re
import shutil
import stat
import sys
import tarfile
import urllib.error
import urllib.parse
import urllib.request
import zipfile
from pathlib import Path

ORIGEM = "mibel10/CostaLivre2"
DESTINO = "mibel10/CostaLivre2-Downloads"
API = "https://api.github.com"
AUTO = "Automático (mesmo commit)"
LIMITE_ARQUIVO = 2 * 1024**3 - 1
LIMITE_EXTRAIDO = 6 * 1024**3
PACOTES = {"Windows": "CostaLivre2-Windows-x64.zip", "Linux": "CostaLivre2-Linux-x64.tar.gz"}
LINUX_ORIGEM = "CostaLivre2-Linux.tar.gz"
PLATAFORMAS = {"Windows e Linux": ("Windows", "Linux"), "Windows": ("Windows",), "Linux": ("Linux",)}


def exigir(condicao, mensagem):
    if not condicao:
        raise ValueError(mensagem)


class SemRedirecionar(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


abertura = urllib.request.build_opener(SemRedirecionar())


def token(nome):
    t = os.environ.get(nome, "")
    exigir(t, f"Credencial ausente: {nome}")
    return t


def cabecalhos(credencial):
    return {"Authorization": f"Bearer {credencial}", "Accept": "application/vnd.github+json",
            "X-GitHub-Api-Version": "2022-11-28", "User-Agent": "CostaLivre2-Release"}


def api(credencial, caminho, *, metodo="GET", dados=None, ausente=False):
    corpo = json.dumps(dados).encode() if dados is not None else None
    req = urllib.request.Request(API + caminho, data=corpo,
                                 headers={**cabecalhos(credencial), "Content-Type": "application/json"},
                                 method=metodo)
    try:
        with abertura.open(req, timeout=60) as resp:
            return json.load(resp)
    except urllib.error.HTTPError as erro:
        if ausente and erro.code == 404:
            return None
        raise ValueError(f"GitHub respondeu HTTP {erro.code} ({metodo} {caminho}).") from None


def paginas(credencial, caminho, campo=None):
    divisor = "&" if "?" in caminho else "?"
    for pagina in range(1, 21):
        lote = api(credencial, f"{caminho}{divisor}per_page=100&page={pagina}")
        lista = lote[campo] if campo else lote
        yield from lista
        if len(lista) < 100:
            return
    raise ValueError("Paginação excedeu 2.000 registros; nenhuma publicação executada.")


def digest(caminho):
    with caminho.open("rb") as arquivo:
        return "sha256:" + hashlib.file_digest(arquivo, "sha256").hexdigest()


def baixar(credencial, artifact_id, caminho, tamanho):
    exigir(isinstance(artifact_id, int) and artifact_id > 0, "ID de artefato inválido.")
    exigir(0 < tamanho <= LIMITE_ARQUIVO, "Artefato maior que o limite permitido.")
    req = urllib.request.Request(f"{API}/repos/{ORIGEM}/actions/artifacts/{artifact_id}/zip",
                                 headers=cabecalhos(credencial))
    try:
        resposta = abertura.open(req, timeout=60)
    except urllib.error.HTTPError as erro:
        local = urllib.parse.urlsplit(erro.headers.get("Location", ""))
        host = local.hostname or ""
        exigir(erro.code in (302, 303, 307, 308) and local.scheme == "https"
               and local.port in (443, None) and not local.username and not local.password
               and host.endswith((".blob.core.windows.net", ".actions.githubusercontent.com",
                                  ".githubusercontent.com")),
               f"Redirecionamento do artefato inválido (HTTP {erro.code}).")
        # O link temporário não recebe o token da origem nem vai para os logs.
        resposta = abertura.open(urllib.request.Request(local.geturl()), timeout=180)
    with resposta, caminho.open("xb") as arquivo:
        restante = tamanho
        while trecho := resposta.read(min(restante + 1, 1024 * 1024)):
            restante -= len(trecho)
            exigir(restante >= 0, "Download maior que o tamanho declarado.")
            arquivo.write(trecho)
        exigir(restante == 0, "Download incompleto.")


def chave_nome(nome, windows=False):
    original = nome.rstrip("/")
    if original in ("", ".") and nome in (".", "./") and not windows:
        return ""
    limpo = original.removeprefix("./") if not windows else original
    partes = limpo.split("/")
    exigir(not any(x in ("", ".", "..") for x in partes) and not re.search(r"[\\:\x00-\x1f]", limpo),
           "Caminho inseguro no pacote.")
    if windows:
        exigir(all(not x.endswith((".", " ")) and not re.search(r'[<>"|?*]', x)
                   and not re.match(r"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(?:\.|$)", x, re.I)
                   for x in partes), "Caminho inválido no Windows.")
        return limpo.casefold()
    return limpo


def marcador(aberto, plataforma):
    prefixo = aberto.read(64)
    if plataforma == "Windows":
        exigir(len(prefixo) == 64 and prefixo[:2] == b"MZ", "Executável Windows inválido.")
        offset = int.from_bytes(prefixo[60:64], "little")
        exigir(64 <= offset <= 1024 * 1024, "Cabeçalho PE inválido.")
        exigir(len(aberto.read(offset - 64)) == offset - 64
               and aberto.read(6) == b"PE\0\0\x64\x86", "Executável não é Windows x64.")
    else:
        exigir(len(prefixo) >= 20 and prefixo[:6] == b"\x7fELF\x02\x01"
               and prefixo[18:20] == b"\x3e\0", "Executável não é Linux x86_64.")


def validar_zip(arquivo, plataforma):
    entradas = arquivo.infolist()
    exigir(0 < len(entradas) <= 20_000 and sum(e.file_size for e in entradas) <= LIMITE_EXTRAIDO,
           "ZIP excede limites de validação.")
    nomes = set()
    for e in entradas:
        nome = chave_nome(e.orig_filename, plataforma == "Windows")
        modo = stat.S_IFMT(e.external_attr >> 16)
        exigir(nome not in nomes and modo in (0, stat.S_IFREG, stat.S_IFDIR) and not e.flag_bits & 1,
               "ZIP contém item duplicado, protegido ou especial.")
        nomes.add(nome)
    if plataforma == "Windows":
        for item in ("CostaLivre2.exe", "UnityPlayer.dll"):
            with arquivo.open(item) as aberto:
                marcador(aberto, plataforma)
        exigir(arquivo.getinfo("CostaLivre2_Data/globalgamemanagers").file_size > 0,
               "Dados do jogo Windows ausentes.")
    else:
        exigir(nomes == {LINUX_ORIGEM} and not entradas[0].is_dir()
               and 0 < entradas[0].file_size <= LIMITE_ARQUIVO, "ZIP Linux inesperado.")
    exigir(arquivo.testzip() is None, "Falhou a verificação CRC do ZIP.")


def validar_linux(arquivo):
    try:
        _validar_tar_linux(arquivo)
    except EOFError:
        raise ValueError("TAR Linux truncado: fluxo gzip incompleto.") from None


def _validar_tar_linux(arquivo):
    nomes, total, exe, dados, player = set(), 0, False, False, False
    # O gzip também é lido até o fim para verificar CRC e rodapé.
    with gzip.GzipFile(fileobj=arquivo) as gzip_aberto:
        # "r|" teria um segundo buffer próprio e ocultaria parte do final do
        # TAR desta checagem. Use o mesmo leitor gzip e volte ao fim do último
        # arquivo, incluindo o primeiro bloco terminador lido pelo tarfile.
        with tarfile.open(fileobj=gzip_aberto, mode="r:") as tar:
            for e in tar:
                nome = chave_nome(e.name)
                exigir(nome not in nomes and (e.isdir() or e.isreg()) and not e.sparse
                       and (nome or e.isdir()), "TAR contém item duplicado ou especial.")
                total += e.size
                nomes.add(nome)
                exigir(0 <= total <= LIMITE_EXTRAIDO and len(nomes) <= 20_000, "TAR excede limites.")
                if nome == "CostaLivre2.x86_64":
                    exigir(e.isreg() and e.mode & 0o111, "Binário Linux sem bit de execução.")
                    with tar.extractfile(e) as aberto:
                        marcador(aberto, "Linux")
                    exe = True
                elif nome == "UnityPlayer.so":
                    exigir(e.isreg(), "Biblioteca UnityPlayer.so ausente.")
                    with tar.extractfile(e) as aberto:
                        marcador(aberto, "Linux")
                    player = True
                elif nome == "CostaLivre2_Data/globalgamemanagers":
                    dados = e.isreg() and e.size > 0
            gzip_aberto.seek(tar.offset)
        final = 0
        while trecho := gzip_aberto.read(1024 * 1024):
            final += len(trecho)
            exigir(final <= 1024 * 1024 and not any(trecho), "Dados extras no fim do TAR.")
        exigir(final >= 2 * tarfile.BLOCKSIZE and final % tarfile.BLOCKSIZE == 0,
               "Fim do TAR inválido: esperava dois blocos de zeros e alinhamento de 512 bytes.")
    exigir(exe and dados and player, "Arquivos do jogo Linux ausentes.")


def resumo(*linhas):
    for linha in linhas:
        print(linha, flush=True)
    if caminho := os.environ.get("GITHUB_STEP_SUMMARY"):
        with Path(caminho).open("a", encoding="utf-8") as arquivo:
            arquivo.write("\n".join(linhas) + "\n")


def oficial(execucao):
    return (execucao.get("status") == "completed"
            and execucao.get("head_branch") == "main"
            and re.fullmatch(r"[a-f0-9]{40}", execucao.get("head_sha") or "") is not None
            and (execucao.get("head_repository") or {}).get("full_name") == ORIGEM
            and (execucao.get("repository") or {}).get("full_name") == ORIGEM
            and execucao.get("event") == "workflow_dispatch"
            and execucao.get("path") == ".github/workflows/build.yml")


def por_plataforma(ler, execucao):
    exigir(oficial(execucao), "A execução precisa ser do workflow de build oficial na main e estar concluída.")
    run, sha = execucao["id"], execucao["head_sha"]
    base = f"/repos/{ORIGEM}/actions/runs/{run}"
    artefatos = list(paginas(ler, base + "/artifacts", "artifacts"))
    candidatos = {}
    for plataforma in PACOTES:
        nome = f"CostaLivre2-{plataforma}"
        itens = [a for a in artefatos if a.get("name") == nome and not a.get("expired", True)]
        if len(itens) != 1:
            continue
        a, = itens
        proveniencia = a.get("workflow_run") or {}
        if (isinstance(a.get("id"), int) and a["id"] > 0
                and 0 < a.get("size_in_bytes", 0) <= LIMITE_ARQUIVO
                and re.fullmatch(r"sha256:[a-f0-9]{64}", a.get("digest") or "")
                and proveniencia.get("id") == run and proveniencia.get("head_sha") == sha):
            candidatos[plataforma] = a
    if not candidatos:
        return {}
    jobs = list(paginas(ler, base + "/jobs", "jobs"))
    return {p: a for p, a in candidatos.items() if any(
        j.get("name") == f"Build {p}" and j.get("conclusion") == "success"
        and j.get("head_sha") == sha and j.get("started_at") and j.get("completed_at")
        and j["started_at"] <= (a.get("created_at") or "") <= j["completed_at"]
        and any(s.get("name") == "Publicar build" and s.get("conclusion") == "success" for s in j.get("steps", []))
        for j in jobs)}


def escolher(execucoes, consultar, escolha):
    exigir(escolha == AUTO or escolha in PLATAFORMAS, "Plataformas inválidas.")
    pedidas = None if escolha == AUTO else PLATAFORMAS[escolha]
    builds = {}
    for execucao in execucoes:
        if not oficial(execucao):
            continue
        sha = execucao["head_sha"]
        if builds and pedidas is None and sha not in builds:
            # Só anexa uma segunda plataforma se o commit for exatamente o mesmo.
            continue
        ativos = consultar(execucao)
        if not ativos:
            continue
        grupo = builds.setdefault(sha, {})
        for plataforma, artefato in ativos.items():
            grupo.setdefault(plataforma, {"run": execucao["id"], "asset": artefato["id"]})
        if pedidas is not None and all(p in grupo for p in pedidas):
            return {"sha": sha, "pacotes": {p: grupo[p] for p in pedidas}}
        if pedidas is None and len(grupo) == len(PACOTES):
            break
    if pedidas is None and builds:
        sha, grupo = next(iter(builds.items()))
        return {"sha": sha, "pacotes": grupo}
    raise ValueError("Não encontrei builds aprovadas e disponíveis para as plataformas pedidas no mesmo commit.")


def selecionar(pasta):
    ler = token("CL2_READ_TOKEN")
    base = f"/repos/{ORIGEM}"
    escolha = os.environ["CL2_PLATFORMS"]
    run = os.environ.get("CL2_SOURCE_RUN", "").strip()
    exigir(not run or re.fullmatch(r"[1-9][0-9]{0,17}", run), "O ID da build deve conter apenas números.")
    if run:
        execucoes = [api(ler, f"{base}/actions/runs/{run}")]
        exigir(oficial(execucoes[0]), "Build selecionada não é uma execução oficial concluída da main.")
    else:
        execucoes = api(ler, f"{base}/actions/workflows/build.yml/runs?branch=main&event=workflow_dispatch"
                        "&status=completed&per_page=24")["workflow_runs"]
    plano = escolher(execucoes, lambda e: por_plataforma(ler, e), escolha)
    sha = plano["sha"]
    identificador = os.environ.get("GITHUB_RUN_ID", "")
    exigir(re.fullmatch(r"[1-9][0-9]{0,17}", identificador), "Identificador deste workflow inválido.")
    plano["tag"] = f"beta-desktop-{sha[:12]}-{identificador}"
    plano["main"] = api(ler, f"{base}/git/ref/heads/main")["object"]["sha"]
    pasta.mkdir(mode=0o700, exist_ok=False)
    (pasta / "selecao.json").write_text(json.dumps(plano), encoding="utf-8")
    resumo("## Pacotes selecionados", "", f"Commit do jogo: `{sha}`", f"Tag proposta: `{plano['tag']}`", "",
           *(f"- {PACOTES[p]} ([build #{d['run']}](https://github.com/{ORIGEM}/actions/runs/{d['run']}))"
             for p, d in plano["pacotes"].items()))
    if sha != plano["main"]:
        resumo("", f"**Atenção:** a build selecionada é anterior à main atual (`{plano['main'][:12]}`) "
                    "ou corresponde a outro ponto do histórico. Revise antes de publicar.")


def carregar_plano(pasta):
    selecao = pasta / "selecao.json"
    exigir(not selecao.is_symlink() and selecao.is_file(), "Seleção inválida.")
    with selecao.open(encoding="utf-8") as arquivo:
        return json.load(arquivo)


def validar(plano, pasta):
    ler = token("CL2_READ_TOKEN")
    sha = plano["sha"]
    validados = {}
    for plataforma, escolhido in plano["pacotes"].items():
        run = escolhido["run"]
        execucao = api(ler, f"/repos/{ORIGEM}/actions/runs/{run}")
        exigir(execucao.get("head_sha") == sha, "A origem da seleção mudou.")
        a = por_plataforma(ler, execucao).get(plataforma)
        exigir(a is not None and a["id"] == escolhido["asset"],
               f"Artefato selecionado expirou ou mudou: {plataforma}.")
        nome = f"CostaLivre2-{plataforma}"
        destino = pasta / PACOTES[plataforma]
        zip_path = destino if plataforma == "Windows" else pasta / "origem-linux.zip"
        baixar(ler, a["id"], zip_path, a["size_in_bytes"])
        exigir(digest(zip_path) == a.get("digest"), f"SHA-256 da origem inválido: {nome}.")
        with zipfile.ZipFile(zip_path) as zip_aberto:
            validar_zip(zip_aberto, plataforma)
            if plataforma == "Linux":
                with zip_aberto.open(LINUX_ORIGEM) as dentro, destino.open("xb") as fora:
                    shutil.copyfileobj(dentro, fora, 1024 * 1024)
        if plataforma == "Linux":
            zip_path.unlink()
            with destino.open("rb") as entrada:
                validar_linux(entrada)
        # No Windows o pacote final é o próprio ZIP verificado. No Linux é o TAR extraído.
        validados[destino.name] = a["digest"] if plataforma == "Windows" else digest(destino)
        print(f"Validado: {destino.name} | {validados[destino.name]}", flush=True)
    # A criação do rascunho roda em outro processo. Só registrar o conjunto completo.
    temporario = pasta / "selecao.json.tmp"
    with temporario.open("x", encoding="utf-8") as arquivo:
        json.dump({**plano, "validados": validados}, arquivo)
    temporario.replace(pasta / "selecao.json")


def enviar(credencial, release_id, caminho):
    host = "uploads.github.com"
    path = f"/repos/{DESTINO}/releases/{release_id}/assets?" + urllib.parse.urlencode({"name": caminho.name})
    tamanho = caminho.stat().st_size
    exigir(0 < tamanho <= LIMITE_ARQUIVO, f"Arquivo grande demais: {caminho.name}.")
    conexao = http.client.HTTPSConnection(host, timeout=180)
    try:
        with caminho.open("rb") as arquivo:
            conexao.request("POST", path, body=arquivo, headers={**cabecalhos(credencial),
                             "Content-Type": "application/octet-stream", "Content-Length": str(tamanho)})
            resp = conexao.getresponse()
            exigir(resp.status == 201, f"Upload falhou com HTTP {resp.status}: {caminho.name}.")
            return json.load(resp)
    finally:
        conexao.close()


def rascunho(plano, pasta):
    tag, plataformas = plano["tag"], plano["pacotes"]
    repo = f"/repos/{DESTINO}"
    arquivos = {PACOTES[p]: pasta / PACOTES[p] for p in plataformas}
    exigir({p.name for p in pasta.iterdir()} == set(arquivos) | {"selecao.json"} and
           all(p.is_file() and not p.is_symlink() for p in arquivos.values()), "Pacotes staged inesperados.")
    validados = plano.get("validados")
    exigir(arquivos and validados == {nome: digest(p) for nome, p in arquivos.items()},
           "Pacotes alterados ou sem validação. Nenhum rascunho foi criado.")
    gravar = token("CL2_RELEASE_TOKEN")
    repo_info = api(gravar, repo)
    exigir(repo_info["full_name"] == DESTINO and not repo_info["private"] and not repo_info["archived"],
           "Repositório de downloads incorreto, privado ou arquivado.")

    def verificar_tag(release_ignorada=None):
        exigir(not any(r["tag_name"] == tag and r["id"] != release_ignorada
                       for r in paginas(gravar, repo + "/releases")), "Já existe uma release para esta tag.")
        exigir(api(gravar, repo + "/git/ref/tags/" + tag, ausente=True) is None,
               "Já existe uma tag com este nome; nada será sobrescrito.")

    verificar_tag()
    release = api(gravar, repo + "/releases", metodo="POST",
                  dados={"tag_name": tag, "name": tag, "draft": True, "prerelease": True,
                         "target_commitish": repo_info["default_branch"],
                         "body": "Pacotes oficiais para desktop: " + ", ".join(arquivos)
                                 + "\nCommit do jogo: `" + plano["sha"] + "`.\n"
                                 + "Revise os arquivos antes de publicar a pré-release."})
    release_id = release["id"]
    exigir(isinstance(release_id, int) and release["draft"] and release["tag_name"] == tag,
           "GitHub não confirmou a criação do rascunho esperado.")
    print(f"Rascunho criado: ID {release_id}, tag {tag}.", flush=True)
    for nome, arquivo in arquivos.items():
        asset = enviar(gravar, release_id, arquivo)
        exigir(asset["name"] == nome and asset["state"] == "uploaded"
               and asset["size"] == arquivo.stat().st_size and asset.get("digest") == validados[nome],
               f"GitHub não confirmou a integridade: {nome}. O rascunho não foi publicado.")
    gravados = list(paginas(gravar, f"{repo}/releases/{release_id}/assets"))
    exigir({a["name"]: a.get("digest") for a in gravados} == validados and len(gravados) == len(arquivos),
           "Os arquivos do rascunho mudaram. Publicação interrompida.")
    # O launcher ignora rascunhos. A publicação é uma ação separada do mantenedor.
    final = api(gravar, f"{repo}/releases/{release_id}")
    exigir(final.get("draft") and final["tag_name"] == tag, "A release mudou durante o upload; confira em Releases.")
    resumo("", f"**Rascunho pronto, não publicado.** [Rever e publicar no GitHub]"
               f"(https://github.com/{DESTINO}/releases) · procura `{tag}`.")


def main():
    acao, = sys.argv[1:]
    pasta = Path(os.environ["CL2_STAGE"])
    if acao == "selecionar":
        selecionar(pasta)
    elif acao in ("validar", "rascunho"):
        plano = carregar_plano(pasta)
        if acao == "validar":
            validar(plano, pasta)
        else:
            rascunho(plano, pasta)
    else:
        raise ValueError("Ação inválida.")


def executar_cli():
    try:
        main()
    except urllib.error.URLError:
        print("Falha de rede ao consultar o GitHub ou baixar o artefato.", file=sys.stderr)
        sys.exit(1)
    except (ValueError, OSError, RuntimeError, KeyError, zipfile.BadZipFile, tarfile.TarError) as erro:
        print(f"Falha: {erro}", file=sys.stderr)
        sys.exit(1)


if __name__ == "__main__":
    executar_cli()
