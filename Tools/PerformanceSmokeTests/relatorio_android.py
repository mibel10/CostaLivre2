#!/usr/bin/env python3
"""Confere todos os percursos da sessão. 0 passa, 1 abaixo da meta, 2 inválida, 3 curta."""

import argparse
import json
import math
from pathlib import Path
import re
from statistics import median
import sys

from android import CICLOS, pacote
from comparar import CONTADORES, PERFIL, TrechoNaoObservado, exigir, memoria_so, numero, parear, pos, validar

# (nome, X, Z, velocidade alvo m/s, hora, margem de arranque)
ROTAS = (("Bairro", -30, 29, 4.7, 9, 6), ("Combate", 15, 265, 0, 9, 2),
         ("ChuvaNoite", -30, 168, 15, 22, 23))
IDENTIDADE = ("modelo", "sistema", "telaHz", "vsync", "fpsPedido")
ORCAMENTO = 1000 / 60
# CostaVehicle.Drive limita o passo a .12 s mesmo se o relógio do benchmark saltar.
PASSO_MAXIMO_DO_CARRO_MS = 120
# Metas por rota, não pela média de rotas que esconderia regressões.
METAS_APARELHO = (
    ("draw calls/quadro", "drawCallsPorQuadro", "amostrasDrawCalls", 40),
    ("pico de memória Unity (MiB)", "memoriaUnityPicoMiB", None, 30),
)


def ler(arquivo):
    with arquivo.open(encoding="utf-8-sig") as f:
        return json.load(f)


def cadencia_efetiva(pedido, hz):
    # Mesma regra de CostaCadenciaMobile.Efetiva: divisores da tela, inclusive
    # a tolerância para modos como 60,01 Hz e o arredondamento final para cima em .5.
    exigir(type(pedido) is int and 1 <= numero(hz) <= 1000, "cadência de tela inválida")
    if pedido <= 0:
        pedido = 30
    multiplo = max(1, round(hz / pedido))
    divisor = multiplo if abs(hz - multiplo * pedido) <= .05 else max(1, math.ceil(hz / pedido))
    return max(1, math.floor(hz / divisor + .5))


def conferir_janela(registro, coleta, i, anterior, *, retornar_desvio=False):
    p, m = registro["percurso"], registro["medicao"]
    validar(m)
    nome, x, z, velocidade, hora, folga = ROTAS[i % 3]
    exigir(p["versao"] == 1 and p["semente"] == 271828 and p["rota"] == nome,
           "roteiro ou semente diferente")
    exigir(all(p[k] == coleta[k] for k in ("ensaio", "revisao", "ciclos")), "outra coleta ou revisão")
    exigir(p["numero"] == i and p["ciclo"] == i // 3, "janela duplicada ou fora de ordem")
    exigir(p["hora"] == hora and abs(numero(p["velocidadeAlvo"]) - velocidade) < .01, "comandos diferentes")
    exigir(not m["editor"] and m["plataforma"] == "Android" and m["sessao"] == "solo" and
           not m["telaDividida"], "não é um player Android solo")
    exigir(re.fullmatch(r"[a-fA-F0-9]{32}", m["buildGuid"]) and int(m["buildGuid"], 16) != 0,
           "buildGuid ausente")
    for k in ("modelo", "sistema", "bateria"):
        exigir(isinstance(p[k], str) and p[k].strip(), f"sem {k}")
    exigir(type(p["vsync"]) is int, "vsync inválido")
    efetiva = cadencia_efetiva(p["fpsPedido"], p["telaHz"])
    exigir(efetiva == m["alvoFps"], f"alvo incompatível com a tela e o limite: esperado {efetiva} FPS")
    exigir(m["fpsMedio"] <= 1.025 * min(p["telaHz"], m["alvoFps"]), "cadência acima do modo de tela ou alvo")
    for k in ("cargaInicio", "cargaFim"):
        exigir(numero(p[k]) == -1 or 0 <= p[k] <= 1, f"{k} inválida")
    exigir(p["cargaInicio"] == -1 or p["cargaInicio"] > .10, "bateria insuficiente no início da janela")
    for k in ("memoriaUnityInicioMiB", "memoriaUnityFimMiB"):
        exigir(0 <= numero(m[k]) <= m["memoriaUnityPicoMiB"], "pico de memória inconsistente")
    for k, minimo, limite in (("fpsPior1", 100, m["fpsMedio"]), ("fpsPior01", 1000, m["fpsPior1"])):
        exigir((0 < m[k] <= limite + .001) if m["amostras"] >= minimo else m[k] == 0,
               f"{k} incompatível com a série")
    inicio, fim = numero(p["inicioS"]), numero(p["fimS"])
    exigir(0 <= inicio - anterior <= 5 and 34.98 <= fim - inicio <= 42,
           "pausa, relógio ou aquecimento incompatível")
    for k in ("termicoInicial", "termicoMaximo", "termicoFinal", "leiturasTermicas", "falhasTermicas",
              "quadrosEmCombate", "quadrosComReacao", "quadrosComObstaculo"):
        exigir(type(p[k]) is int, f"{k} inválido")
    exigir(min(p["leiturasTermicas"], p["falhasTermicas"]) >= 0 and
           p["leiturasTermicas"] + p["falhasTermicas"] >= 10, "faltam sondagens térmicas")
    exigir(-1 <= p["termicoInicial"] <= p["termicoMaximo"] <= 2 and
           -1 <= p["termicoFinal"] <= p["termicoMaximo"], "térmica inconsistente ou severa")
    if coleta["ciclos"] >= 20 or not p["falhasTermicas"]:
        exigir(not p["falhasTermicas"] and min(p["termicoInicial"], p["termicoFinal"]) >= 0,
               "série térmica incompleta")
    exigir(p["quadrosComObstaculo"] == 0, "colisão no percurso")
    exigir(math.dist(pos(m["inicio"]), (x, 0, z)) <= 2, "ponto de partida incorreto")
    if nome == "Combate":
        exigir(p["quadrosEmCombate"] == m["amostras"] and
               6 <= p["quadrosComReacao"] <= p["quadrosEmCombate"], "confronto sem reação ou incompleto")
    else:
        exigir(p["quadrosEmCombate"] == p["quadrosComReacao"] == 0, "confronto inesperado")
    ultimo_ponto, desvio_por_atraso = None, None
    atraso_observado_ms = 0
    for j, trecho in enumerate(m["trechos"], 1):
        if not trecho["medicao"]["amostras"]:
            continue  # validar() já conferiu o relógio; não invente posição ou clima.
        q = ultimo_ponto = trecho["fim"]
        # Um pico registrado prova ao menos um desses quadros no trecho.
        # Não supor quanto duraram os demais quadros nem inventar posição.
        atraso_observado_ms += max(0, trecho["medicao"]["picoMs"] - PASSO_MAXIMO_DO_CARRO_MS)
        for k in ("chuva", "noite"):
            exigir(abs(q[k] - int(nome == "ChuvaNoite")) <= .03, f"{k} diferente no segundo {j}")
        exigir(q["procurado"] == 0, f"perseguição inesperada no segundo {j}")
        exigir(q["modeloVeiculo"] == (-1 if nome == "Combate" else 0), f"veículo diferente no segundo {j}")
        px, py, pz = pos(q["posicao"])
        previsto = z + velocidade * q["tempoMs"] / 1000
        exigir(abs(px - x) <= 2 and abs(py) <= 1.5 and pz <= previsto + 2,
               f"fora da rota no segundo {j}")
        if pz < previsto - folga:
            atraso_possivel = velocidade * atraso_observado_ms / 1000
            exigir(atraso_possivel > 0 and pz >= previsto - folga - atraso_possivel - .01,
                   f"fora da rota no segundo {j}")
            if desvio_por_atraso is None:
                desvio_por_atraso = f"progresso longitudinal abaixo do roteiro após quadro longo no segundo {j}"
        if j >= 4:
            exigir(abs(q["velocidadeMps"] - velocidade) <= 1, f"velocidade diferente no segundo {j}")
    exigir(math.dist(pos(m["fim"]), pos(ultimo_ponto["posicao"])) < .1,
           "ponto final incompatível")
    exigir(type(m["gcGeracao0"]) is int and m["gcGeracao0"] >= 0, "contagem GC inválida")
    if retornar_desvio:
        return fim, desvio_por_atraso
    if desvio_por_atraso is not None:
        raise TrechoNaoObservado(desvio_por_atraso)
    return fim


def carregar(pasta):
    pasta = Path(pasta)
    coleta = ler(pasta / "coleta.json")
    pacote(coleta["revisao"])
    exigir(re.fullmatch("[a-f0-9]{16}", coleta["aparelho"]) and
           re.fullmatch("[a-f0-9]{32}", coleta["ensaio"]), "identificação incompleta")
    exigir(type(coleta["ciclos"]) is int and coleta["ciclos"] in CICLOS, "duração inválida")
    d = pasta / "janelas"
    exigir((d / "fim.txt").read_text(encoding="utf-8-sig").strip() == "completo", "ensaio interrompido")
    nomes = [f"{i:03}.json" for i in range(coleta["ciclos"] * 3)]
    exigir(sorted(f.name for f in d.iterdir() if f.name != "fim.txt") == nomes, "janelas ausentes ou inesperadas")
    rodadas = []
    fim = 0
    for i, nome in enumerate(nomes):
        try:
            registro = ler(d / nome)
            fim, desvio = conferir_janela(registro, coleta, i, fim, retornar_desvio=True)
            # Anotação em memória; sempre sobrescreva um campo fornecido no JSON.
            registro["_desvio_por_atraso"] = desvio
            if rodadas:
                comparar_perfis(rodadas[0], registro)
                exigir(rodadas[0]["medicao"]["buildGuid"] == registro["medicao"]["buildGuid"],
                       "build mudou durante a série")
            rodadas.append(registro)
        except (ValueError, KeyError, TypeError, AttributeError, OverflowError) as erro:
            raise ValueError(f"{nome} ({ROTAS[i%3][0]}): {erro}") from erro
    return coleta, rodadas


def comparar_perfis(a, b):
    for k in PERFIL:
        exigir(a["medicao"][k] == b["medicao"][k], f"mudou o perfil: {k}")
    for k in IDENTIDADE:
        exigir(a["percurso"][k] == b["percurso"][k], f"mudou o aparelho ou a tela: {k}")


def conferir_par(a, b):
    ca, ra = a
    cb, rb = b
    exigir(ca["ensaio"] != cb["ensaio"] and ca["aparelho"] == cb["aparelho"] and
           ca["ciclos"] == cb["ciclos"], "mesma coleta, aparelhos diferentes ou durações diferentes")
    exigir(ca["revisao"] != cb["revisao"] and
           ra[0]["medicao"]["buildGuid"] != rb[0]["medicao"]["buildGuid"],
           "A e B precisam de revisões e builds distintos")
    exigir(ra[0]["percurso"]["termicoInicial"] == rb[0]["percurso"]["termicoInicial"],
           "estado térmico inicial diferente")
    sem_ponto = None
    for i, (x, y) in enumerate(zip(ra, rb)):
        try:
            comparar_perfis(x, y)
            exigir(x["percurso"]["bateria"] == y["percurso"]["bateria"], "estado da bateria diferente")
            desvio = x.get("_desvio_por_atraso") or y.get("_desvio_por_atraso")
            if desvio is not None:
                raise TrechoNaoObservado(desvio)
            parear(x["medicao"], y["medicao"])
        except TrechoNaoObservado as erro:
            if sem_ponto is None:
                sem_ponto = f"par {i:03}: {erro}"
        except ValueError as erro:
            raise ValueError(f"par {i:03}: {erro}") from erro
    if sem_ponto is not None:
        raise TrechoNaoObservado(sem_ponto)


def passa(m):
    # Limite conservador e explícito; nem 59,99 arredondado nem uma mediana
    # compensam uma janela reprovada. Não mede apresentação física no painel.
    return (m["alvoFps"] == 60 and m["fpsMedio"] >= 60 and m["p95Ms"] <= ORCAMENTO and
            m["p99Ms"] <= 2 * ORCAMENTO and m["atrasos"]["acima50ms"] == 0)


def relatar(serie):
    coleta, rodadas = serie
    tela = rodadas[0]["percurso"]
    linhas = [f'{coleta["revisao"]} · build {rodadas[0]["medicao"]["buildGuid"]}',
              f'Tela {tela["telaHz"]:.3f} Hz · pedido {tela["fpsPedido"]} FPS · alvo efetivo {rodadas[0]["medicao"]["alvoFps"]} FPS',
              f'{len(rodadas)} janelas · {len(rodadas)*30} s medidos · {rodadas[-1]["percurso"]["fimS"]:.1f} s totais']
    for i, (nome, *_) in enumerate(ROTAS):
        grupo = rodadas[i::3]
        ms = [r["medicao"] for r in grupo]
        fps = [m["fpsMedio"] for m in ms]
        def minimo_disponivel(campo):
            valor = min(m[campo] for m in ms)
            return f"{valor:.2f}" if valor > 0 else "N/D"

        picos = [m["memoriaUnityPicoMiB"] for m in ms]
        pico = f"{max(picos):.1f} MiB" if min(picos) > 0 else "N/D"
        picos_so = [p for m in ms if (p := memoria_so(m)) is not None]
        pico_so = f"{max(picos_so):.1f} MiB" if picos_so else "N/D"
        termica = max(r["percurso"]["termicoMaximo"] for r in grupo)
        linhas += [
            f'{nome}: FPS mediano {median(fps):.3f}, mínimo {min(fps):.3f}, '
            f'1% low mínimo {minimo_disponivel("fpsPior1")}, 0,1% low mínimo {minimo_disponivel("fpsPior01")}, '
            f'primeira → última {fps[0]:.3f} → {fps[-1]:.3f}',
            f'  P95/P99 máximos {max(m["p95Ms"] for m in ms):.3f}/{max(m["p99Ms"] for m in ms):.3f} ms · '
            f'≥50 ms {sum(m["atrasos"]["acima50ms"] for m in ms)} · '
            f'maior quadro {max(m["atrasos"]["picoMs"] for m in ms):.3f} ms · '
            f'pico Unity {pico} · pico processo {pico_so} ({len(picos_so)}/{len(ms)} janelas) · '
            f'GC0 {sum(m["gcGeracao0"] for m in ms)} · térmico máx. {termica if termica >= 0 else "N/D"} · '
            f'escala {min(m["escalaMin"] for m in ms)}–{max(m["escalaMax"] for m in ms)}%']
        vazios = sum(not t["medicao"]["amostras"] for m in ms for t in m["trechos"])
        if vazios:
            linhas.append(f"  Segundos sem novo quadro, cobertos por travamento: {vazios}.")
        desvios = sum(r.get("_desvio_por_atraso") is not None for r in grupo)
        if desvios:
            linhas.append(f"  {desvios} janela(s) com atraso longitudinal após quadro longo: "
                          "frametime medido preservado; rota não qualifica para comparação A/B.")
        if len(fps) >= 20:
            blocos = [median(fps[j:j+10]) for j in range(0, len(fps), 10)]
            linhas.append("  FPS por bloco de 15 min medidos na série: " + " → ".join(f"{b:.3f}" for b in blocos))
        extras = []
        for rotulo, k, n in CONTADORES:
            valores = [m[k] for m in ms if m[n] > 0]
            valor = f"{median(valores):.2f}" if valores else "N/D"
            extras.append(f"{rotulo}: {valor} ({len(valores)}/{len(ms)})")
        linhas.append("  Medianas: " + ", ".join(extras))
    falhas = [i for i, r in enumerate(rodadas)
              if not passa(r["medicao"]) or r["percurso"]["fpsPedido"] != 60]
    if falhas:
        linhas.append(f"Meta de 60 FPS reprovada em {len(falhas)} janela(s): " + ", ".join(f"{i:03}" for i in falhas))
        codigo = 1
    elif coleta["ciclos"] < 20:
        linhas.append("Série curta válida. Inconclusiva para sustentação por 30–60 minutos.")
        codigo = 3
    else:
        linhas.append("Critérios de FPS atendidos em todas as janelas medidas. Isso não mede o painel nem garante outros aparelhos.")
        codigo = 0
    return codigo, "\n".join(linhas)


def reducao_pareada(pares, chave, amostras):
    """Retorna cobertura e mediana das reduções por par comparável."""
    reducoes = []
    for antes, depois in pares:
        x, y = antes[chave], depois[chave]
        if x <= 0 or y <= 0 or not math.isfinite(x) or not math.isfinite(y):
            continue
        # Um contador parcial pode ter perdido justamente os quadros mais caros.
        # Mantenha a média no diagnóstico, mas não a use para certificar redução.
        if amostras and any(m[amostras] != m["amostras"] for m in (antes, depois)):
            continue
        valor = 100 * (1 - y / x)
        if math.isfinite(valor):
            reducoes.append(valor)
    return len(reducoes), median(reducoes) if reducoes else None


def qualidade_observada(m):
    # Valores maiores significam escala maior ou menos contenção. N/D
    # continua ausente; não substituir pelo preset, que é só a solicitação.
    def escala(dados, chave):
        valor = dados.get(chave)
        return valor if type(valor) is int and 0 < valor <= 100 else None

    for campo in ("escalaInicial", "escalaMin", "escalaMax"):
        yield escala(m, campo)
    for trecho in m["trechos"]:
        ponto = trecho["fim"]
        yield escala(ponto, "escala")
        for campo in ("pressaoGrafica", "pressaoMundo"):
            nivel = ponto.get(campo)
            yield -nivel if type(nivel) is int and nivel >= 0 else None
        mem = ponto.get("poucaMemoria")
        yield int(not mem) if type(mem) is bool else None


def qualidade_nao_inferior(a, b):
    faltam = False
    for x, y in zip(qualidade_observada(a), qualidade_observada(b)):
        if x is None or y is None:
            faltam = True
        elif y < x:
            return False
    return None if faltam else True


def apurar_metas(a, b):
    conferir_par(a, b)
    linhas = ["Redução A → B (mediana das reduções por par; exige cobertura completa em cada rota):",
              "Escala e orçamentos amostrados não podem piorar em B; isso não comprova imagens equivalentes."]
    falta_evidencia = falhou = False
    for i, (nome, *_) in enumerate(ROTAS):
        pares = [(x["medicao"], y["medicao"]) for x, y in zip(a[1][i::3], b[1][i::3])]
        qualidade = [qualidade_nao_inferior(x, y) for x, y in pares]
        inferiores, sem_evidencia = qualidade.count(False), qualidade.count(None)
        if inferiores or sem_evidencia:
            linhas.append(f"  {nome} · qualidade: {inferiores} par(es) com escala menor ou pressão maior, "
                          f"{sem_evidencia} sem evidência completa.")
        for rotulo, chave, amostras, meta in METAS_APARELHO:
            n, reducao = reducao_pareada(pares, chave, amostras)
            medida = "N/D" if reducao is None else f"{reducao:+.2f}%"
            if inferiores:
                situacao = "não atende: qualidade observada inferior ou contenção maior"
                falhou = True
            elif sem_evidencia or n < len(pares) or len(pares) < 20:
                situacao = "inconclusiva"
                falta_evidencia = True
            elif reducao + 1e-9 < meta:  # somente tolerância numérica da divisão
                situacao = "abaixo da meta"
                falhou = True
            else:
                situacao = "meta atendida"
            linhas.append(f"  {nome} · {rotulo}: {medida} ({n}/{len(pares)} pares), alvo {meta}%: {situacao}")
    return (1 if falhou else 3 if falta_evidencia else 0), "\n".join(linhas)


def diferencas(a, b):
    conferir_par(a, b)
    linhas = ["B − A, mediana das diferenças pareadas (não atribui causa):"]
    for i, (nome, *_) in enumerate(ROTAS):
        pares = [(x["medicao"], y["medicao"]) for x, y in zip(a[1][i::3], b[1][i::3])]
        valores = [f'{k}: {median(y[k]-x[k] for x, y in pares):+.3f}' for k in
                   ("fpsMedio", "p95Ms", "p99Ms", "memoriaUnityPicoMiB", "escalaMin")]
        deltas_so = [p_b - p_a for x, y in pares if
                     (p_a := memoria_so(x)) is not None and (p_b := memoria_so(y)) is not None]
        delta_so = f"{median(deltas_so):+.3f} MiB" if deltas_so else "N/D"
        valores.append(f"pico processo: {delta_so} ({len(deltas_so)}/{len(pares)} pares)")
        linhas.append(nome + ": " + ", ".join(valores))
    return "\n".join(linhas)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("antes", type=Path)
    parser.add_argument("depois", nargs="?", type=Path)
    args = parser.parse_args()
    try:
        a = carregar(args.antes)
        codigo, texto = relatar(a)
        print(texto)
        if args.depois:
            b = carregar(args.depois)
            codigo, texto = relatar(b)
            print(texto)
            try:
                print(diferencas(a, b))
                codigo_metas, relatorio_metas = apurar_metas(a, b)
            except TrechoNaoObservado as erro:
                print(f"A/B inconclusivo: {erro}.")
                return 1 if codigo == 1 else 3
            print(relatorio_metas)
            codigo = 1 if 1 in (codigo, codigo_metas) else 3 if 3 in (codigo, codigo_metas) else 0
        return codigo
    except (OSError, ValueError, KeyError, TypeError, AttributeError, OverflowError) as erro:
        print(f"Não validar: {erro}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
