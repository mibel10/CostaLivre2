"""Confere as cenas offline. Com --catalogo, escreve CSV na saída padrão."""
import csv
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
    if obrigatorias - cenas.keys():
        raise ValueError(f"Cenas ausentes: {obrigatorias - cenas.keys()}")
    for nome, arquivo in sorted(cenas.items()):
        planos, falas = arquivo.read_text(encoding="utf8").split("  lines:", 1)
        duracao = sum(map(float, re.findall(r"- seconds: ([\d.]+)", planos)))
        entradas = falas.split("  - start: ")[1:]
        if not entradas:
            raise ValueError(f"{nome} sem falas")
        fim = 0
        for indice, fala in enumerate(entradas, 1):
            inicio = float(fala.splitlines()[0])
            segundos = float(campo(fala, "seconds"))
            pt, en = (json.loads(campo(fala, idioma)) for idioma in ("portuguese", "english"))
            guid = re.search(r"guid: ([a-f0-9]{32})", campo(fala, "voice"))
            if not guid or guid[1] not in vozes or not pt.strip() or not en.strip():
                raise ValueError(f"{nome}, fala {indice} sem áudio ou legenda")
            voz = vozes[guid[1]]
            with wave.open(str(voz), "rb") as audio:
                real = audio.getnframes() / audio.getframerate()
                if audio.getsampwidth() != 2 or not any(audio.readframes(audio.getnframes())):
                    raise ValueError(f"{voz} sem sinal PCM de 16 bits")
            # Cenas antigas mantêm o texto por até 150 ms após a última sílaba.
            if inicio < fim - .01 or inicio + segundos > duracao + .01 or not -.001 <= segundos - real <= .15:
                raise ValueError(f"{voz.name}: intervalo {inicio}+{segundos}, áudio {real}, cena {duracao}")
            fim = inicio + segundos
            pessoa = pt.split(": ", 1)[0] if ": " in pt else voz.stem
            yield nome, indice, pessoa, inicio, segundos, voz.name, pt, en


if __name__ == "__main__":
    raiz = Path(__file__).resolve().parents[2]
    linhas = list(conferir(raiz / "Assets/HarborPrototype/Resources/Harbor/Cinematics"))
    if "--catalogo" in sys.argv:
        tabela = csv.writer(sys.stdout, lineterminator="\n")
        tabela.writerow(("cena", "fala", "personagem", "inicio", "segundos", "arquivo", "pt", "en"))
        tabela.writerows(linhas)
    else:
        print(f"{len(linhas)} falas em {len(set(l[0] for l in linhas))} cenas verificadas.")
