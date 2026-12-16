#!/usr/bin/env bash
set -euo pipefail

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BUILDS_DIR="$PROJECT_ROOT/Builds"
mkdir -p "$BUILDS_DIR"

resolve_unity() {
    if [[ -n "${UNITY_EXE:-}" && -f "$UNITY_EXE" && -x "$UNITY_EXE" ]]; then
        # O build muda para PROJECT_ROOT antes de iniciar o Editor. Um caminho
        # relativo deve continuar apontando para o binário escolhido pelo usuário.
        if [[ "$UNITY_EXE" == /* ]]; then
            printf '%s\n' "$UNITY_EXE"
        else
            printf '%s/%s\n' "$PWD" "$UNITY_EXE"
        fi
        return 0
    fi

    local version="6000.3.29f1"
    local version_file="$PROJECT_ROOT/ProjectSettings/ProjectVersion.txt"
    if [[ -f "$version_file" ]]; then
        local parsed
        parsed="$(grep -m1 '^m_EditorVersion:' "$version_file" | awk '{print $2}' | tr -d '\r')"
        if [[ -n "$parsed" ]]; then
            version="$parsed"
        fi
    fi

    local candidates=(
        "$HOME/Unity/Hub/Editor/$version/Editor/Unity"
        "/opt/Unity/Hub/Editor/$version/Editor/Unity"
        "/opt/unity/Editor/Unity"
        "/usr/bin/unity-editor"
    )

    for c in "${candidates[@]}"; do
        if [[ -x "$c" ]]; then
            echo "$c"
            return 0
        fi
    done

    echo "ERRO: Unity $version nao encontrado no CachyOS/Linux." >&2
    echo "Instale o Unity $version pelo Unity Hub (ou defina UNITY_EXE=/caminho/para/Unity)." >&2
    exit 1
}

check_player_output() {
    local target="$1" output="$2"
    if [[ ! -f "$output" || ! -s "$output" ]]; then
        echo "ERRO: Arquivo da build ausente ou vazio: $output" >&2
        return 1
    fi
    if [[ "$target" == "Android" ]]; then return 0; fi
    local executable="${output##*/}" motor="${output%/*}/UnityPlayer.dll"
    if [[ "$target" == "Linux64" ]]; then
        motor="${output%/*}/UnityPlayer.so"
        if [[ ! -x "$output" ]]; then
            echo "ERRO: Player Linux sem permissão de execução: $output" >&2
            return 1
        fi
    fi
    if [[ ! -f "$motor" || ! -s "$motor" ]]; then
        echo "ERRO: Biblioteca da build ausente ou vazia: $motor" >&2
        return 1
    fi
    local data_dir="${output%/*}/${executable%.*}_Data"
    if [[ ! -f "$data_dir/globalgamemanagers" || ! -s "$data_dir/globalgamemanagers" ]]; then
        echo "ERRO: Dados da build desktop ausentes ou vazios: $data_dir/globalgamemanagers" >&2
        return 1
    fi
}

run_unity_build() {
    local target="$1"
    local method="$2"
    local log_name="$3"
    local default_output="$4"
    local report_target="$5"
    local configured="${COSTA_BUILD_OUTPUT:-}"
    if [[ ! "$configured" =~ [^[:space:]] ]]; then
        configured="$default_output"
    fi
    local output
    output="$(cd -- "$PROJECT_ROOT" && realpath -m -s -- "$configured")"
    local unity
    unity="$(resolve_unity)"
    local log_file="$BUILDS_DIR/$log_name"

    echo "==> Iniciando Unity ($target -> $method)..."
    echo "    Unity: $unity"
    echo "    Log:   $log_file"

    # Nunca aceite o relatório de uma execução anterior.
    rm -f -- "$log_file"
    if ! (cd -- "$PROJECT_ROOT" && COSTA_BUILD_OUTPUT="$output" "$unity" \
        -batchmode \
        -quit \
        -projectPath "$PROJECT_ROOT" \
        -buildTarget "$target" \
        -executeMethod "$method" \
        -logFile "$log_file"); then
        echo "ERRO: Build $target falhou. Ultimas linhas do log:" >&2
        if [[ -f "$log_file" ]]; then tail -n 40 -- "$log_file" >&2; fi
        exit 1
    fi

    local marker="$report_target build saved at $output ("
    if [[ ! -s "$log_file" ]] || ! grep -Fq -- "$marker" "$log_file"; then
        echo "ERRO: Unity terminou sem relatório de sucesso para $output." >&2
        exit 1
    fi
    check_player_output "$target" "$output" || exit 1
    echo "OK: Build $target concluído!"
    grep -F -- "$marker" "$log_file" | tail -n 1
}
