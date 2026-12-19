#!/usr/bin/env bash
set -euo pipefail
player=${1:-Builds/Linux/CostaLivre2.x86_64}
log=${2:-Library/CostaCI/Profissoes21-Player.log}
if [[ ! -f "$player" ]]; then
    echo "Player Linux não encontrado: $player" >&2
    exit 2
fi
mkdir -p -- "$(dirname -- "$log")"
player=$(realpath -- "$player")
log=$(realpath -- "$log")
isolado=$(mktemp -d "${RUNNER_TEMP:-/tmp}/cl2-prof21.XXXXXXXX")
trap 'rm -rf -- "$isolado"' EXIT
mkdir -p -- "$isolado/home" "$isolado/config" "$isolado/data" "$isolado/cache"
rm -f -- "$log"
# Não tocar saves, preferências nem sessões da conta que executou o workflow.
HOME="$isolado/home" XDG_CONFIG_HOME="$isolado/config" XDG_DATA_HOME="$isolado/data" \
  XDG_CACHE_HOME="$isolado/cache" COSTA_VALIDAR_DIA21=1 COSTA_PERFIL_TESTE_DIA21="$isolado" \
  timeout -k 10s 240s "$player" -batchmode -nographics -costa-validar-dia21 -logFile "$log" || {
    status=$?
    if [[ -f "$log" ]]; then tail -n 70 -- "$log"; fi
    exit "$status"
}
grep -F 'COSTA_DIA21_RUNTIME_OK:' -- "$log"
if grep -Fq 'COSTA_DIA21_RUNTIME_FAIL:' -- "$log"; then exit 1; fi
grep -F 'COSTA_DIA22_RUNTIME_OK:' -- "$log"
grep -F 'COSTA_DIA24_RUNTIME_OK:' -- "$log"
grep -F 'COSTA_DIA25_RUNTIME_OK:' -- "$log"
grep -F 'COSTA_DIA26_RUNTIME_OK:' -- "$log"
grep -F 'COSTA_DIA27_RUNTIME_OK:' -- "$log"
grep -F 'COSTA_DIA28_COBERTURA_RUNTIME_OK:' -- "$log"
grep -F 'COSTA_DIA31_RUNTIME_OK:' -- "$log"
grep -F 'COSTA_DIA06_RUNTIME_OK:' -- "$log"
grep -F 'COSTA_DIA07_RUNTIME_OK:' -- "$log"
if ! grep -Fq 'retomada com foco=True' -- "$log"; then
    echo 'A retomada com foco não foi comprovada nesta execução; confira no Player com janela.'
fi
