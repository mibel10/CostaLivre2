#!/usr/bin/env python3
"""Resume uma captura do jogo e localiza os maiores engasgos, sem atribuir causa."""

import argparse
import json
import sys

from comparar import exigir, numero, pos, validar


METRICAS = (
    ("CPU ms", "cpuMsMediaDasJanelas", "janelasCpu", "cpuMsSoma"),
    ("GPU ms", "gpuMsMediaDasJanelas", "janelasGpu", "gpuMsSoma"),
    ("draw calls", "drawCallsPorQuadro", "amostrasDrawCalls", "drawCallsSoma"),
    ("GC bytes", "gcBytesPorQuadro", "amostrasGcBytes", "gcBytesSoma"),
)


def validar_trechos(m):
    versao = m.get("perfilPorTrecho", 0)
    exigir(type(versao) is int and versao in (0, 1), "perfil por trecho desconhecido")
    if versao == 0:
        return False
    for rotulo, media, chave, soma in METRICAS:
        n = total = 0
        for i, t in enumerate(m["trechos"], 1):
            qtd, valor = t[chave], numero(t[soma])
            exigir(type(qtd) is int and 0 <= qtd <= t["medicao"]["amostras"]
                   and valor >= 0 and (qtd > 0 or valor == 0),
                   f"{rotulo}: amostras inconsistentes no trecho {i}")
            n += qtd
            total += valor
        exigir(n == m[chave] and (n == 0 or abs(total / n - m[media]) <= .00001),
               f"{rotulo}: trechos não conferem com o total")
    return True


def memoria_amostrada(m):
    perfil = m.get("perfilDeMemoria", 0)
    exigir(type(perfil) is int and perfil in (0, 1), "perfil de memória desconhecido")
    if perfil == 0:
        return ()
    linhas = []
    for chave, nome in (("grafica", "Gráfica estimada (não é VRAM física)"),
                        ("heapGerenciado", "Heap gerenciado")):
        registro = m[chave]
        n = registro["amostras"]
        inicio, fim, pico = (numero(registro[v]) for v in ("inicioMiB", "fimMiB", "picoMiB"))
        exigir(type(n) is int and 0 <= n <= 61 and
               ((n == 0 and inicio == fim == pico == -1) or
                (n > 0 and 0 < inicio <= pico and 0 < fim <= pico and
                 (n > 1 or inicio == fim == pico))), f"{nome}: amostras inconsistentes")
        linhas.append(f"{nome}: {inicio:.1f} → {fim:.1f} MiB, pico amostrado {pico:.1f} MiB (n={n})."
                      if n else f"{nome}: N/D.")
    return linhas


def formatar(valor):
    return "N/D" if valor is None else f"{valor:.1f}"


def relatar(m):
    validar(m)
    perfil = validar_trechos(m)
    p = m["pico"]
    x, y, z = pos(p["posicao"])
    linhas = [
        f'{m["fpsMedio"]:.1f} FPS · alvo {m["alvoFps"]} · P95 {m["p95Ms"]:.1f} ms · P99 {m["p99Ms"]:.1f} ms',
        f'Maior quadro: {m["atrasos"]["picoMs"]:.1f} ms; terminou em {p["tempoMs"]/1000:.2f} s, '
        f'posição ({x:.1f}, {y:.1f}, {z:.1f}).',
        f'Quadros ≥50 ms: {m["atrasos"]["acima50ms"]}; ≥100 ms: {m["atrasos"]["acima100ms"]}.',
        "Médias gerais: " + " · ".join(f"{nome}: {formatar(m[media] if m[n] else None)} (n={m[n]})"
                                       for nome, media, n, _ in METRICAS),
    ]
    linhas.extend(memoria_amostrada(m))
    if not perfil:
        linhas.append("Captura v2 anterior ao perfil por trecho: não há CPU/GPU por intervalo.")
    linhas.append("Trechos de maior pico (até cinco):")
    piores = sorted(m["trechos"], key=lambda t: t["medicao"]["picoMs"], reverse=True)
    for t in (t for t in piores[:5] if t["medicao"]["amostras"]):
        x, y, z = pos(t["fim"]["posicao"])
        linha = (f'  até {t["fim"]["tempoMs"]/1000:.2f} s · pico {t["medicao"]["picoMs"]:.1f} ms · '
                 f'fim em ({x:.1f}, {y:.1f}, {z:.1f})')
        if perfil:
            linha += " · " + " · ".join(
                f"{nome}: {formatar(t[soma] / t[n] if t[n] else None)} (n={t[n]})"
                for nome, _, n, soma in METRICAS
            )
        linhas.append(linha)
    linhas.append("Os tempos de CPU/GPU são médias de janelas, com atraso de coleta; não identificam a causa de um quadro específico.")
    return "\n".join(linhas)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("arquivo")
    args = parser.parse_args()
    try:
        with open(args.arquivo, encoding="utf-8-sig") as f:
            print(relatar(json.load(f)))
    except (OSError, ValueError, KeyError, TypeError, AttributeError, OverflowError) as erro:
        print(f"Não validar: {erro}", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
