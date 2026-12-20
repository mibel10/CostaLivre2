#!/usr/bin/env bash
# Descobre e reutiliza o apksigner oficial da imagem de build, sem rede.
set -euo pipefail
sdk=${1:?Informe o diretório do Android SDK.}
apk=${2:-}
export JAVA_HOME="$(dirname -- "${sdk%/}")/OpenJDK"
if [[ ! -x "$JAVA_HOME/bin/java" ]]; then
    printf 'OpenJDK da imagem Unity ausente ou sem permissão de execução: %s\n' "$JAVA_HOME/bin/java" >&2
    exit 1
fi
# O lançador do Build Tools também pode resolver java pelo PATH.
export PATH="$JAVA_HOME/bin:$PATH"
build_tools="${sdk%/}/build-tools"
if [[ ! -d "$build_tools" ]]; then
    printf 'Android Build Tools ausentes: %s\n' "$build_tools" >&2
    exit 1
fi
apksigner=$(find "$build_tools" -mindepth 2 -maxdepth 2 -type f -name apksigner -executable -print |
    sort -V | tail -n 1)
if [[ -z "$apksigner" ]]; then
    printf 'apksigner oficial ausente nos Android Build Tools.\n' >&2
    exit 1
fi
if [[ -z "$apk" ]]; then
    printf 'Verificador oficial do APK: %s\n' "$apksigner"
    "$apksigner" version
else
    if [[ ! -s "$apk" ]]; then
        printf 'APK ausente ou vazio: %s\n' "$apk" >&2
        exit 1
    fi
    exec "$apksigner" verify --verbose "$apk"
fi
