#!/usr/bin/env python3
"""Pareamento conservador das medições de 30 s do Costa Livre 2, sem dependências."""

import argparse
import json
import math
import sys


PERFIL = (
    "editor plataforma cpu gpu api unity ramSistemaMiB largura altura sessao telaDividida "
    "alvoFps preset extremo texturas sombras distancia desfoque adaptativo escalaSolicitada "
    "escalaTravada mundoTravado fsrSolicitado"
).split()
CONTAGENS = ("amostras", "dobroDoOrcamento", "acima50ms", "acima100ms")
CONTADORES = (
    ("CPU / janela (ms)", "cpuMsMediaDasJanelas", "janelasCpu"),
    ("GPU / janela (ms)", "gpuMsMediaDasJanelas", "janelasGpu"),
    ("Draw calls / quadro", "drawCallsPorQuadro", "amostrasDrawCalls"),
    ("GC / quadro (B)", "gcBytesPorQuadro", "amostrasGcBytes"),
)


LEITURAS_MEMORIA_SO = "amostrasMemoriaProcesso"
MEMORIA_SO = ("memoriaProcessoPrimeiraMiB", "memoriaProcessoUltimaMiB", "memoriaProcessoPicoMiB")


class TrechoNaoObservado(ValueError):
    """Há uma medição válida de atraso, mas não um percurso comparável."""


def exigir(ok, mensagem):
    if not ok:
        raise ValueError(mensagem)


def numero(x):
    exigir(type(x) in (int, float) and math.isfinite(x), "valor numérico inválido")
    return x


def pos(ponto):
    return tuple(numero(ponto[eixo]) for eixo in "xyz")


def memoria_so(r, campo=MEMORIA_SO[2]):
    return r[campo] if r.get(LEITURAS_MEMORIA_SO, 0) > 0 else None


def validar_memoria_so(r):
    campos = (LEITURAS_MEMORIA_SO, *MEMORIA_SO)
    presentes = sum(k in r for k in campos)
    if not presentes:
        return  # Coleta v2 anterior a esta métrica.
    exigir(presentes == len(campos), "memória do processo incompleta")
    n = r[LEITURAS_MEMORIA_SO]
    exigir(type(n) is int and 0 <= n <= min(61, r["amostras"] + 1),
           "número de leituras de memória do processo inválido")
    primeira, ultima, pico = (numero(r[k]) for k in MEMORIA_SO)
    if n == 0:
        exigir(primeira == ultima == pico == -1, "memória do processo sem amostras")
    else:
        exigir(0 < primeira <= pico and 0 < ultima <= pico and
               (n > 1 or primeira == ultima == pico), "memória do processo inconsistente")


def validar(r):
    exigir(r.get("formato") == 2, "as duas builds precisam do formato 2")
    for campo in PERFIL:
        valor = r[campo]
        if campo in ("plataforma", "cpu", "gpu", "api", "unity", "sessao"):
            exigir(isinstance(valor, str) and valor.strip(), f"sem {campo}")
        elif campo in ("editor", "telaDividida", "extremo", "adaptativo",
                       "escalaTravada", "mundoTravado", "fsrSolicitado"):
            exigir(type(valor) is bool, f"{campo} inválido")
        else:
            exigir(type(valor) is int, f"{campo} inválido")
    exigir(min(r["alvoFps"], r["largura"], r["altura"]) > 0, "alvo ou tela inválida")
    pos(r["inicio"])
    pos(r["fim"])
    exigir(numero(r["distanciaAmostrada"]) >= 0, "distância inválida")
    exigir(len(r["trechos"]) == 30, "esperados 30 trechos")
    total = r["atrasos"]
    tempo = pico = fim_anterior = 0
    somas = dict.fromkeys(CONTAGENS, 0)
    for i, trecho in enumerate(r["trechos"], 1):
        m, ponto = trecho["medicao"], trecho["fim"]
        exigir(type(m["amostras"]) is int and m["amostras"] >= 0, "amostras inválidas")
        for chave in CONTAGENS:
            n = m[chave]
            exigir(type(n) is int and 0 <= n <= m["amostras"], "contagem inválida")
            somas[chave] += n
        exigir(m["acima50ms"] >= m["acima100ms"], "contagem de engasgos inválida")
        dt, maximo = numero(m["tempoMs"]), numero(m["picoMs"])
        fim = numero(ponto["tempoMs"])
        if not m["amostras"]:
            # O relógio da Unity atribui um quadro ao segundo de início.
            # Se terminou depois deste segundo, há um atraso real, não dados perdidos.
            exigir(dt == maximo == fim == 0 and fim_anterior >= i*1000 - .01,
                   f"trecho {i} vazio sem cobertura de um quadro anterior")
            continue
        exigir(fim_anterior < i*1000 + .01, f"trecho {i} já coberto por quadro anterior")
        exigir((maximo >= 50) == (m["acima50ms"] > 0) and (maximo >= 100) == (m["acima100ms"] > 0),
               f"contagens de engasgo incompatíveis com o pico no trecho {i}")
        limiar = 2000 / r["alvoFps"]
        # O jogo compara floats de 32 bits; não contradiga quadros na borda
        # devido ao arredondamento na serialização ou à divisão em Python.
        folga = min(.001, limiar * .000001)
        exigir(not (maximo < limiar - folga and m["dobroDoOrcamento"] > 0) and
               not (maximo > limiar + folga and m["dobroDoOrcamento"] == 0),
               f"contagem de 2 orçamentos incompatível com o pico no trecho {i}")
        exigir(0 < maximo <= dt + .01 and dt <= maximo * m["amostras"] + .1,
               f"intervalo {i} inconsistente")
        tempo += dt
        pico = max(pico, maximo)
        exigir(i*1000 - .01 <= fim <= i*1000 + maximo + .01 and abs(fim - tempo) < .2,
               f"relógio inconsistente no trecho {i}")
        fim_anterior = fim
        pos(ponto["posicao"])
        for chave in ("chuva", "noite"):
            exigir(0 <= numero(ponto[chave]) <= 1, f"{chave} inválida")
        exigir(numero(ponto["velocidadeMps"]) >= 0, "velocidade inválida")
        for chave in ("procurado", "reacoesAtivas", "andares", "modeloVeiculo", "escala"):
            exigir(type(ponto[chave]) is int, f"{chave} inválido")
    exigir(all(somas[k] == total[k] for k in somas) and somas["amostras"] == r["amostras"],
           "trechos não conferem com o total")
    exigir(29999.8 <= tempo <= 30000 + pico + .2 and abs(tempo - numero(total["tempoMs"])) < .2,
           "duração incompatível com 30 segundos")
    exigir(abs(pico - numero(total["picoMs"])) < .01, "pico incorreto")
    exigir(0 < numero(r["pico"]["tempoMs"]) <= tempo + .2, "posição temporal do pico inválida")
    pos(r["pico"]["posicao"])
    exigir(abs(tempo / r["amostras"] - numero(r["mediaMs"])) < .01 and
           abs(1000 * r["amostras"] / tempo - numero(r["fpsMedio"])) < .01,
           "média inconsistente")
    exigir(0 < numero(r["p95Ms"]) <= numero(r["p99Ms"]) <= pico + .01, "percentis inconsistentes")
    for chave in ("fpsPior1", "fpsPior01", "memoriaUnityPicoMiB", "escalaMin", "escalaMax", "quadrosFsr"):
        exigir(numero(r[chave]) >= 0, f"{chave} inválido")
    exigir(r["escalaMin"] <= r["escalaMax"] and r["quadrosFsr"] <= r["amostras"],
           "escala ou quadros FSR inválidos")
    for _, chave, n in CONTADORES:
        exigir(type(r[n]) is int and 0 <= r[n] <= r["amostras"] and
               (numero(r[chave]) >= 0 if r[n] else r[chave] == -1), f"contador inválido: {chave}")
    validar_memoria_so(r)


def parear(a, b, *, solo_dupla=False):
    validar(a)
    validar(b)
    if solo_dupla:
        exigir(not a["editor"] and not b["editor"] and
               (a["sessao"], a["telaDividida"], b["sessao"], b["telaDividida"]) ==
               ("solo", False, "dupla-local", True), "use uma coleta solo e outra em dupla no Player")
        exigir(isinstance(a.get("buildGuid"), str) and a["buildGuid"] and
               a["buildGuid"] == b.get("buildGuid"), "use a mesma build")
        for dados in (a, b):
            exigir(dados.get("perfilDaDupla") == 1, "coleta sem perfil da dupla")
        exigir(a.get("percursoP1") in ("a-pe", "carro") and
               a["percursoP1"] == b.get("percursoP1") == b.get("percursoP2"),
               "mantenha a mesma modalidade a pé ou de carro para os jogadores")
        n = b.get("amostrasPosicaoP2")
        exigir(type(n) is int and n > 1 and numero(b["distanciaAmostradaP2"]) > 0,
               "deslocamento do segundo jogador indisponível")
        exigir(numero(a["distanciaAmostrada"]) > 0, "percurso do primeiro jogador sem deslocamento")
        for chave in ("inicio", "fim"):
            exigir(math.dist(pos(b[chave]), pos(b[chave + "P2"])) <= 35,
                   f"segundo jogador distante no {chave} da rota")
    for chave in PERFIL:
        if not solo_dupla or chave not in ("sessao", "telaDividida"):
            exigir(a[chave] == b[chave], f"perfis diferentes: {chave}")
    for chave in ("inicio", "fim"):
        exigir(math.dist(pos(a[chave]), pos(b[chave])) <= 5, f"{chave} diferente")
    exigir(abs(a["distanciaAmostrada"] - b["distanciaAmostrada"]) <=
           max(5, .10 * max(a["distanciaAmostrada"], b["distanciaAmostrada"])), "distâncias diferentes")
    trechos = tuple(zip(a["trechos"], b["trechos"]))
    for i, (ta, tb) in enumerate(trechos, 1):
        if not ta["medicao"]["amostras"] or not tb["medicao"]["amostras"]:
            raise TrechoNaoObservado(f"trecho {i} sem ponto de rota durante um travamento comprovado")
    for i, (ta, tb) in enumerate(trechos, 1):
        p, q = ta["fim"], tb["fim"]
        x, y = pos(p["posicao"]), pos(q["posicao"])
        exigir(math.dist(x, y) <= 8 and abs(x[1] - y[1]) <= 1.5, f"rota ou andar diferente no trecho {i}")
        exigir(abs(p["tempoMs"] - q["tempoMs"]) <= 400, f"relógios desalinhados no trecho {i}")
        if solo_dupla:
            exigir(math.dist(y, pos(q["posicaoP2"])) <= 35, f"segundo jogador distante no trecho {i}")
            modelo_p2 = q["modeloVeiculoP2"]
            exigir(type(modelo_p2) is int and (modelo_p2 >= 0) == (b["percursoP2"] == "carro"),
                   f"modalidade do segundo jogador diferente no trecho {i}")
        for chave in ("chuva", "noite", "velocidadeMps"):
            limite = 4 if chave == "velocidadeMps" else .10
            exigir(abs(p[chave] - q[chave]) <= limite, f"{chave} diferente no trecho {i}")
        for chave in ("modeloVeiculo", "procurado"):
            exigir(p[chave] == q[chave], f"{chave} diferente no trecho {i}")


def comparar(a, b, *, solo_dupla=False):
    parear(a, b, solo_dupla=solo_dupla)
    linhas = [f'{"Métrica":26} {"A":>10} {"B":>10} {"B − A":>11}']

    def linha(rotulo, x, y):
        def formatar(v):
            return "N/D" if v is None else f"{v:.2f}"
        delta = "N/D" if x is None or y is None else f"{y-x:+.2f}"
        linhas.append(f"{rotulo:26} {formatar(x):>10} {formatar(y):>10} {delta:>11}")

    for rotulo, k in (("FPS médio", "fpsMedio"), ("Quadro médio (ms)", "mediaMs"),
                      ("P95 (ms)", "p95Ms"), ("P99 (ms)", "p99Ms"),
                      ("Pico Unity (MiB)", "memoriaUnityPicoMiB"), ("Escala mínima (%)", "escalaMin"),
                      ("Escala máxima (%)", "escalaMax")):
        linha(rotulo, a[k], b[k])
    for rotulo, k in zip(("Proc. 1ª leitura (MiB)", "Proc. última (MiB)", "Proc. pico (MiB)"), MEMORIA_SO):
        linha(rotulo, memoria_so(a, k), memoria_so(b, k))
    for rotulo, k, minimo in (("1% low", "fpsPior1", 100), ("0,1% low", "fpsPior01", 1000)):
        linha(rotulo, *(r[k] if r["amostras"] >= minimo and r[k] > 0 else None for r in (a, b)))
    for rotulo, k, n in CONTADORES:
        linha(rotulo, *(r[k] if r[n] > 0 else None for r in (a, b)))
    for rotulo, k in (("Maior quadro (ms)", "picoMs"), ("≥ 2 orçamentos", "dobroDoOrcamento"),
                      ("≥ 50 ms", "acima50ms"), ("≥ 100 ms", "acima100ms")):
        linha(rotulo, a["atrasos"][k], b["atrasos"][k])
    for nome, r in (("A", a), ("B", b)):
        p = r["pico"]
        x, y, z = pos(p["posicao"])
        linhas.append(f'{nome}: pico em {p["tempoMs"]/1000:.2f}s, posição ({x:.1f}, {y:.1f}, {z:.1f}); '
                      f'FSR em {r["quadrosFsr"]}/{r["amostras"]} quadros; '
                      f'leituras de memória do processo: {r.get(LEITURAS_MEMORIA_SO, 0)}; '
                      f'build {r.get("buildGuid") or "não identificada"}.')
    linhas.append("Par comparável por amostragem. Repita antes de atribuir diferenças à alteração.")
    return "\n".join(linhas)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("antes")
    parser.add_argument("depois")
    parser.add_argument("--solo-dupla", action="store_true", help="compare solo e tela dividida na mesma build")
    args = parser.parse_args()
    try:
        with open(args.antes, encoding="utf-8-sig") as a, open(args.depois, encoding="utf-8-sig") as b:
            print(comparar(json.load(a), json.load(b), solo_dupla=args.solo_dupla))
    except (OSError, ValueError, KeyError, TypeError, AttributeError, OverflowError) as erro:
        print(f"Não comparar: {erro}", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
