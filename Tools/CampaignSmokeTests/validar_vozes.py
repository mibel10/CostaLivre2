"""Cenas offline (--catalogo), fichas de áudio e lacunas (--inventario).
--exigir-ativas cobra cenas e recados, exceto ramos sem chamada da Orla antiga e legado.
--exigir-completo inclui também os ramos desativados, sem esconder lacunas históricas.
Somente biblioteca padrão. Não envia textos ou gravações para serviços externos.
"""
from array import array
import csv
import hashlib
import math
import json
import re
import sys
import wave
from pathlib import Path


def campo(texto, chave):
    valor = re.search(rf"^\s*{chave}: (.+)$", texto, re.M)
    if not valor:
        raise ValueError(f"campo ausente ou vazio: {chave}")
    return valor[1].strip()


def medir(voz):
    with wave.open(str(voz), "rb") as audio:
        duracao = audio.getnframes() / audio.getframerate()
        amostras = array("h", audio.readframes(audio.getnframes()))
        if sys.byteorder != "little":
            amostras.byteswap()
        if (audio.getsampwidth() != 2 or not amostras or
                len(amostras) != audio.getnchannels() * audio.getnframes()):
            raise ValueError(f"{voz}: PCM truncado ou não é de 16 bits")
        pico = max(map(abs, amostras)) / 32768
        rms = math.sqrt(sum(x*x for x in amostras) / len(amostras)) / 32768
        if pico < .01 or rms < .001:
            raise ValueError(f"{voz}: silêncio ou sinal insuficiente")
    return duracao, round(20 * math.log10(pico), 2), round(20 * math.log10(rms), 2)


def duracao_timeline(planos):
    # Mesmo limite de dissolução que CostaPlanos.Sobreposicao, incluindo a
    # câmera da gameplay nas duas pontas e o retorno durante a última fala.
    tempo = anterior = .72
    tomadas = planos.split("  - seconds: ")[1:]
    if not tomadas:
        raise ValueError("cena sem planos")
    for i, tomada in enumerate(tomadas):
        segundos = float(tomada.splitlines()[0])
        mistura = float(campo(tomada, "dissolve"))
        if not (0 < segundos <= 86400 and 0 <= mistura <= 1.25):
            raise ValueError("plano inválido")
        tempo += segundos - min(.52 if i == 0 else .9, mistura, .45 * min(anterior, segundos))
        anterior = segundos
    return tempo + 1.02 - min(.65, .45 * min(anterior, 1.02))


# Roteiros locais deliberadamente legendados: o player mantém os textos mesmo
# com a legenda de dublagem desligada. Nunca aceitar uma referência de WAV
# rompida como "somente texto", nem dispensar uma cena que já tinha dublagem.
CENAS_LEGENDADAS = {"cl2_mare_de_tinta", "cl2_onda_curta", "onda_curta_entrega"}


def conferir(pasta):
    vozes = {}
    for meta in pasta.rglob("*.wav.meta"):
        guid = campo(meta.read_text(encoding="utf8"), "guid")
        if guid in vozes:
            raise ValueError(f"GUID duplicado: {meta}")
        vozes[guid] = meta.with_suffix("")
    cenas = {p.stem: p for p in pasta.glob("*.asset")}
    obrigatorias = {f"cl2_{n:02}" for n in range(1, 17)}
    obrigatorias.update(("cl2_liberdade", "cl2_imperio", "cl2_queda"))
    obrigatorias.update(("ilha_pedido", "ilha_entrega", "alianca", "golpe_2", "golpe_3"))
    obrigatorias.update(f"pista_{i}" for i in range(4))
    obrigatorias.update(f"banca_{i}" for i in range(3))
    obrigatorias.update(CENAS_LEGENDADAS)
    if obrigatorias - cenas.keys():
        raise ValueError(f"Cenas ausentes: {obrigatorias - cenas.keys()}")
    for nome, arquivo in sorted(cenas.items()):
        planos, falas = arquivo.read_text(encoding="utf8").split("  lines:", 1)
        somente_texto = bool(re.search(r"^  dialogoSemGravacao: 1$", planos, re.M))
        if somente_texto and nome not in CENAS_LEGENDADAS:
            raise ValueError(f"{nome}: não retirar dublagem")
        duracao = duracao_timeline(planos)
        if nome.startswith("golpe_") and not 8.75 <= duracao <= 9.5:
            raise ValueError(f"{nome}: filme de {duracao}s não fecha na janela coletiva de 9500ms")
        entradas = falas.split("  - start: ")[1:]
        if not entradas:
            raise ValueError(f"{nome} sem falas")
        fim = 0
        for indice, fala in enumerate(entradas, 1):
            inicio = float(fala.splitlines()[0])
            segundos = float(campo(fala, "seconds"))
            pt, en = (json.loads(campo(fala, idioma)) for idioma in ("portuguese", "english"))
            guid = re.search(r"guid: ([a-f0-9]{32})", campo(fala, "voice"))
            if somente_texto:
                pessoa, separador, texto = pt.partition(": ")
                if (campo(fala, "voice") != "{fileID: 0}" or not separador or not pessoa.strip() or
                        (indice % 2 == 0) != (pessoa == "Rafa") or
                        not texto.strip() or not en.startswith(pessoa + ": ") or not en.partition(": ")[2].strip() or
                        not (fim <= inicio and segundos >= 2.8 and inicio + segundos <= duracao + .01)):
                    raise ValueError(f"{nome}, fala {indice}: confira legenda, tempo e referência de áudio")
                fim = inicio + segundos
                yield nome, indice, pessoa, inicio, segundos, "", pt, en
                continue
            if not guid or guid[1] not in vozes or not pt.strip() or not en.strip():
                raise ValueError(f"{nome}, fala {indice} sem áudio ou legenda")
            voz = vozes[guid[1]]
            real, _, _ = medir(voz)
            # Cenas antigas mantêm o texto por até 150 ms após a última sílaba.
            if not fim - .01 <= inicio <= duracao - segundos + .01 or not -.001 <= segundos - real <= .15:
                raise ValueError(f"{voz.name}: intervalo {inicio}+{segundos}, áudio {real}, cena {duracao}")
            fim = inicio + segundos
            pessoa = pt.split(": ", 1)[0] if ": " in pt else "(narração não creditada)"
            if nome in obrigatorias and (": " not in pt or not en.startswith(pessoa + ": ") or
                                        (indice == 2 and pessoa != "Rafa")):
                raise ValueError(f"{nome} fala {indice}: confira interlocutor e alternância PT/EN")
            yield nome, indice, pessoa, inicio, segundos, voz.name, pt, en


def ficha(tipo, linha, arquivo=None):
    if arquivo is None or not arquivo.is_file():
        return (tipo, *linha, "sem áudio vinculado", "", "", "", "", "")
    guid = campo(arquivo.with_suffix(".wav.meta").read_text(encoding="utf8"), "guid")
    duracao, pico, rms = medir(arquivo)
    if duracao > float(linha[4]) + .001:
        raise ValueError(f"{arquivo}: áudio excede a legenda")
    return (tipo, *linha, "WAV", guid, round(duracao, 4), pico, rms, hashlib.sha256(arquivo.read_bytes()).hexdigest())


def inventario(base, linhas):
    pasta = base / "Resources/Harbor"
    for linha in linhas:
        if linha[0] in CENAS_LEGENDADAS and not linha[5]:
            yield ("cena", *linha, "somente legenda", "", "", "", "", "")
        else:
            yield ficha("cena", linha, pasta / "Cinematics" / linha[5])
    # Id estável para o arquivo, não uma posição volátil no fonte.
    identificadores = set()
    manifesto = json.loads(Path(__file__).with_name("falas_ptbr.json").read_text(encoding="utf8"))
    guids = {campo(meta.read_text(encoding="utf8"), "guid") for meta in (pasta / "Cinematics").glob("*.wav.meta")}
    def auditar(tipo, id_, nome, inicio, segundos, pt, en):
        if id_ in identificadores or not en.strip() or not pt.strip() or not 0 < float(segundos) < 86400:
            raise ValueError(f"id duplicado ou fala inválida: {id_}")
        identificadores.add(id_)
        voz = pasta / "Falas" / (id_ + ".wav")
        registro = ficha(tipo, (id_, 1, nome, inicio, segundos, voz.name, pt, en), voz)
        if registro[9] == "WAV":
            if registro[10] in guids or not re.fullmatch("[a-f0-9]{32}", registro[10]):
                raise ValueError(f"GUID duplicado ou inválido: {id_}")
            guids.add(registro[10])
            texto = pt.removeprefix(nome + ": ")
            if manifesto.get(id_) != {"personagem": nome, "pt": texto, "sha256": registro[-1]}:
                raise ValueError(f"{id_}: áudio, personagem ou roteiro diferente do manifesto")
            with wave.open(str(voz), "rb") as clip:
                if clip.getnchannels() != 1 or clip.getframerate() != 22050 or not -21 <= registro[13] <= -16 or registro[12] > -1:
                    raise ValueError(f"{id_}: conferir formato, pico e nível do diálogo")
        return registro
    frete = re.compile(
        r'\bRecado\s+\w+\s*=\s*new\("(\w+)",\s*([\d.]+)f,\s*'
        r'("(?:[^"\\]|\\.)*"),\s*("(?:[^"\\]|\\.)*")\)')
    curto = re.compile(
        r'CostaCinematic\.FalaLocal\("(\w+)",\s*"([^"]+)",\s*([\d.]+)f,\s*([\d.]+)f,\s*'
        r'("(?:[^"\\]|\\.)*"),\s*("(?:[^"\\]|\\.)*")\)')
    # Falas atribuídas por nome. Excluir rótulos de menu/decisão e manter os
    # textos de rotas legadas separados (não são a campanha selecionada).
    recado = re.compile(
        r'"((?:Rui|Duda|Lia|Radio|Beto|Téo|Célia|Bia|Rafa|Nando|Joana): [^"]+)"'
        r'[,;]\s*(?:(?:\w+\.)?(?:alternatePt|pt)\s*=\s*)?"([^"]+)"')
    for arquivo in sorted(base.glob("*.cs")):
        fonte = arquivo.read_text(encoding="utf8")
        falas = list(curto.finditer(fonte))
        if fonte.count("CostaCinematic.FalaLocal(") != len(falas):
            raise ValueError(f"{arquivo}: nova fala fora do formato de inventário")
        if "new CostaCinematic.Line" in fonte and arquivo.stem != "CostaPolishValidation":
            raise ValueError(f"{arquivo}: identifique a nova fala com CostaCinematic.FalaLocal")
        for fala in falas:
            id_, nome, inicio, segundos, en, pt = fala.groups()
            en, pt = json.loads(en), json.loads(pt)
            yield auditar("cena local", id_, nome, inicio, segundos, pt, en)
        cadastrados = set()
        for fala in frete.finditer(fonte):
            id_, segundos, en, pt = fala.groups()
            en, pt = json.loads(en), json.loads(pt)
            nome = pt.partition(": ")[0]
            if not nome or ": " not in pt or not en.startswith(nome + ": "):
                raise ValueError(f"{id_}: nomes PT/EN diferentes")
            cadastrados.add(fala.start(3))
            inicio = {"frete_som": 0, "frete_palco": 2.9, "frete_enchente": 5.6}.get(id_, "")
            yield auditar("recado", id_, nome, inicio, segundos, pt, en)
        for fala in recado.finditer(fonte):
            if fala.start() in cadastrados:
                continue
            en, pt = fala.groups()
            if " · Lia: " in en:
                continue
            if ": " not in pt:
                raise ValueError(f"{arquivo}: confira o nome de quem fala")
            nome = pt.split(": ", 1)[0]
            linha = fonte[:fala.start()].count("\n") + 1
            categoria = "legado" if arquivo.stem in ("CostaCampaignDefinition", "CostaCampaignRunner.Perseguicao") else "recado"
            yield ficha(categoria, (arquivo.stem, linha, nome, "", "", "", pt, en))
    if manifesto.keys() - identificadores:
        raise ValueError(f"Vozes sem entrada: {manifesto.keys() - identificadores}")
    for voz in (pasta / "Falas").glob("*.wav"):
        if voz.stem not in identificadores:
            raise ValueError(f"{voz} sem referência em cena local")


def desativada(ficha):
    # Não excluir falas por serem antigas: a exceção se aplica apenas ao
    # roteiro sem chamada. Se uma dessas rotas retornar, reincluir no aceite.
    return ficha[0] == "legado" or ficha[1] in ("orla_passagem", "orla_transmissao", "HarborRunNoiteDaOrla")


def conferir_alcance(base):
    fontes = "\n".join(p.read_text(encoding="utf8") for p in base.glob("*.cs"))
    for metodo in ("IniciarAberturaDaOrla", "CreateDefaultCampaign"):
        if len(re.findall(r"\b" + metodo + r"\s*\(", fontes)) != 1:
            raise ValueError(f"{metodo}: revisar alcance e dublagem dos ramos históricos")


if __name__ == "__main__":
    base = Path(__file__).resolve().parents[2] / "Assets/HarborPrototype"
    linhas = list(conferir(base / "Resources/Harbor/Cinematics"))
    todas = list(inventario(base, linhas))
    faltam = [registro for registro in todas if registro[9] != "WAV"]
    legendadas = [f for f in faltam if f[9] == "somente legenda"]
    ativas_sem_audio = [f for f in faltam if not desativada(f) and f[9] != "somente legenda"]
    if "--exigir-ativas" in sys.argv:
        conferir_alcance(base)
    if "--catalogo" in sys.argv or "--inventario" in sys.argv:
        tabela = csv.writer(sys.stdout, lineterminator="\n")
        chave = ("cena", "fala", "personagem", "inicio", "segundos", "arquivo", "pt", "en")
        if "--inventario" in sys.argv:
            tabela.writerow(("origem", *chave, "estado", "guid", "audio_s", "pico_dbfs", "rms_dbfs", "sha256"))
            tabela.writerows(todas)
        else:
            tabela.writerow(chave)
            tabela.writerows(linhas)
    else:
        print(f"{len(linhas)} falas em {len(set(l[0] for l in linhas))} cenas verificadas.")
        for tipo in ("cena local", "recado", "legado"):
            print(f"{tipo}: {sum(f[0] == tipo for f in faltam)} entradas sem áudio vinculado.")
        print(f"{len(todas)-len(faltam)} WAV vinculados no catálogo; {len(legendadas)} falas somente legendadas; "
              f"{len(ativas_sem_audio)} lacunas de dublagem em rotas ativas com voz prevista.")
    if "--exigir-ativas" in sys.argv and ativas_sem_audio:
        sys.exit(f"Sem áudio: {', '.join(r[1] for r in ativas_sem_audio)}")
    if "--exigir-completo" in sys.argv and faltam:
        sys.exit(f"Entrega vocal incompleta: {len(faltam)} entradas sem áudio. Consulte --inventario.")
