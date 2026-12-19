#!/usr/bin/env python3
"""Compara séries A/B de janelas manuais v2, sem confundir bancada com Player."""

import argparse
from datetime import datetime
import json
from pathlib import Path
import re
from statistics import median
import sys

from comparar import PERFIL, exigir, memoria_so, parear, TrechoNaoObservado


METRICAS = (
    ("FPS médio", lambda r: r["fpsMedio"]),
    ("P95 (ms)", lambda r: r["p95Ms"]),
    ("P99 (ms)", lambda r: r["p99Ms"]),
    ("Maior quadro (ms)", lambda r: r["atrasos"]["picoMs"]),
    ("Quadros ≥ 50 ms", lambda r: r["atrasos"]["acima50ms"]),
    ("Quadros ≥ 100 ms", lambda r: r["atrasos"]["acima100ms"]),
    ("Pico do processo (MiB)", memoria_so),
    ("Draw calls / quadro", lambda r: r["drawCallsPorQuadro"]
     if r["amostrasDrawCalls"] == r["amostras"] else None),
)


def momento(r):
    texto = r["momentoUtc"].replace("Z", "+00:00")
    # O exportador C# usa sete casas decimais; Python 3.9 aceita até seis.
    t = datetime.fromisoformat(re.sub(r"(\.\d{6})\d(?=[+-])", r"\1", texto))
    exigir(t.utcoffset() is not None, "captura sem fuso horário")
    return t


def qualidade_menor(a, b):
    if b["escalaMin"] < a["escalaMin"] or b["escalaMax"] < a["escalaMax"]:
        return True
    for x, y in zip(a["trechos"], b["trechos"]):
        p, q = x["fim"], y["fim"]
        if (q["escala"] < p["escala"] or q["pressaoMundo"] > p["pressaoMundo"] or
                q["pressaoGrafica"] > p["pressaoGrafica"] or
                q["poucaMemoria"] and not p["poucaMemoria"]):
            return True
    return False


def resumo(pares):
    exigir(3 <= len(pares) <= 120, "use de 3 a 120 pares da mesma rota e condição")
    validos, todos = [], []
    ordens = set()
    referencia = pares[0][0]
    builds = tuple(r.get("buildGuid") for r in pares[0])
    exigir(all(isinstance(v, str) and v.strip() for v in builds) and builds[0] != builds[1],
           "A e B precisam de identificadores de build diferentes")
    avisos = []
    for i, (a, b) in enumerate(pares, 1):
        exigir(tuple(r.get("buildGuid") for r in (a, b)) == builds,
               f"build diferente na série, par {i}")
        for r in (a, b):
            exigir(r["editor"] is False and all(r[k] == referencia[k] for k in PERFIL),
                   f"Editor ou perfil misturado na série, par {i}")
            todos.append(momento(r))
        try:
            parear(a, b)
        except TrechoNaoObservado:
            avisos.append(f"Par {i} fora da comparação: travamento medido, sem posição em todos os segundos "
                          f"(picos A/B: {a['atrasos']['picoMs']:.1f}/{b['atrasos']['picoMs']:.1f} ms).")
            continue
        if validos:
            for r in (a, b):
                parear(validos[0][0], r)  # Mesma rota em toda a série.
        ordens.add(todos[-2] < todos[-1])
        validos.append((a, b))
    todos.sort()
    exigir(all((b-a).total_seconds() >= 30 for a, b in zip(todos, todos[1:])),
           "captura repetida ou janelas sobrepostas")
    if len(validos) < 3 or len(ordens) != 2:
        return 2, "\n".join(avisos + ["Inconclusivo: faltam 3 pares válidos com as ordens A/B e B/A."])
    qualidade = sum(qualidade_menor(a, b) for a, b in validos)
    linhas = avisos + [f"{len(validos)}/{len(pares)} pares válidos; {qualidade} com contenção maior em B.",
                       f'{"Métrica":26} {"Med. A":>9} {"Med. B":>9} {"Med. Δ":>9} {"Δ mín":>9} {"Δ máx":>9}  Pares']
    for nome, ler in METRICAS:
        valores = [(ler(a), ler(b)) for a, b in validos]
        vs = [(a, b) for a, b in valores if a is not None and b is not None]
        if not vs:
            linhas.append(f"{nome:26} N/D (0/{len(validos)})")
            continue
        deltas = [b-a for a, b in vs]
        aa, bb = zip(*vs)
        linhas.append(f"{nome:26} {median(aa):9.2f} {median(bb):9.2f} {median(deltas):+9.2f} "
                      f"{min(deltas):+9.2f} {max(deltas):+9.2f}  {len(vs)}/{len(validos)}")
    linhas.append("Cobertura parcial não comprova ganho. A série não prova equivalência visual nem estabilidade contínua.")
    if qualidade:
        linhas.append("B usou escala ou orçamento menor; não atribua o ganho às otimizações preservando qualidade.")
    return int(bool(qualidade or avisos)), "\n".join(linhas)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--par", nargs=2, metavar=("ANTES", "DEPOIS"), action="append", required=True)
    args = p.parse_args()
    try:
        exigir(3 <= len(args.par) <= 120, "use de 3 a 120 pares da mesma rota e condição")
        def ler(nome):
            with Path(nome).open(encoding="utf-8-sig") as arquivo:
                return json.load(arquivo)
        estado, laudo = resumo([(ler(a), ler(b)) for a, b in args.par])
        print(laudo)
        return estado
    except (OSError, KeyError, ValueError, TypeError, AttributeError, OverflowError) as erro:
        print(f"Não comparar: {erro}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
