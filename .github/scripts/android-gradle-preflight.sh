#!/usr/bin/env bash
# Execução única e sem credenciais na imagem que o GameCI vai usar.
set -euo pipefail

raiz="${1:?Informe a raiz do módulo AndroidPlayer}"
editor="${2:?Informe a versão do Unity}"
# A tabela da Unity 6000.3 usa Gradle 9.3.1 e AGP 9.1.1 desde 6000.3.26f1.
# Ao mudar de linha do Editor, confira ambos em vez de trocar só um deles.
if [[ ! "$editor" =~ ^6000\.3\.([0-9]+)f[0-9]+$ ]] || (( 10#${BASH_REMATCH[1]} < 26 )); then
  printf '::error::Preflight Android sem versões verificadas para Unity %s. Confira Gradle e AGP na documentação da Unity.\n' "$editor"
  exit 1
fi
export JAVA_HOME="$raiz/OpenJDK"
java="$JAVA_HOME/bin/java"
gradle="$raiz/Tools/gradle/lib/gradle-launcher-9.3.1.jar"
agp="9.1.1"
if [[ ! -x "$java" || ! -r "$gradle" ]]; then
  printf '::error::A imagem Android não contém o OpenJDK ou o Gradle 9.3.1 do Unity.\n'
  exit 1
fi
jdk="$("$java" -version 2>&1)"
printf '%s\n' "$jdk"
if ! grep -Eq '(openjdk|java) version "17([."])' <<< "$jdk"; then
  printf '::error::Preflight Android exige o OpenJDK 17 embarcado na imagem.\n'
  exit 1
fi
printf 'Unity %s, Gradle 9.3.1, AGP %s.\n' "$editor" "$agp"

pasta="$(mktemp -d)"
trap 'rm -rf -- "$pasta"' EXIT
cat > "$pasta/settings.gradle" <<'GRADLE'
pluginManagement {
    repositories {
        gradlePluginPortal()
        google()
        mavenCentral()
    }
}
rootProject.name = 'costa-verificacao-agp'
GRADLE
cat > "$pasta/build.gradle" <<GRADLE
plugins {
    id 'com.android.application' version '$agp' apply false
    id 'com.android.library' version '$agp' apply false
}
GRADLE

# Mesmo lançador e repositórios da compilação real. 'apply false' resolve
# a cadeia do plugin sem carregar a Unity, compilar C++ ou montar um APK.
for tentativa in 1 2; do
  printf 'Verificação do Gradle Android: tentativa %d/2\n' "$tentativa"
  if timeout --kill-after=5s 120s "$java" -classpath "$gradle" org.gradle.launcher.GradleMain \
      --project-dir "$pasta" --no-daemon --console=plain --info --stacktrace \
      help > "$pasta/gradle.log" 2>&1; then
    cat -- "$pasta/gradle.log"
    if ! grep -Fq 'Costa: marcadores Android e módulos com.android.tools só em Google Maven.' "$pasta/gradle.log"; then
      printf '::error::O Gradle não carregou a política de repositórios Android do runner.\n'
      exit 1
    fi
    printf 'Plugins Android application e library resolvidos pelo Gradle.\n'
    exit 0
  else
    status="$?"
  fi
  cat -- "$pasta/gradle.log"
  if (( tentativa >= 2 )) ||
    grep -Eiq 'PKIX|certificate|SSLHandshakeException|status code (401|403)|UnsupportedClassVersionError|Minimum supported Gradle version' "$pasta/gradle.log"; then
    break
  fi
  if grep -Eiq '429 Too Many Requests|status code 429' "$pasta/gradle.log"; then
    printf 'Maven limitou requisições (HTTP 429). Aguardando 60 s antes de uma única nova tentativa.\n'
    sleep 60
    continue
  fi
  if (( status != 124 && status != 137 )) &&
    ! grep -Eiq 'could not resolve|could not (get|head)|UnknownHostException|connection (reset|refused|timed out)|status code 5[0-9]{2}' "$pasta/gradle.log"; then
    break
  fi
  printf 'A resolução falhou (código %d); repetindo apenas o teste do Gradle em 8 s.\n' "$status"
  sleep 8
done
printf '::error::Gradle não resolveu AGP %s (código %d); compilação Unity não iniciada. Confira os repositórios oficiais, rede e TLS nos logs acima.\n' "$agp" "$status"
exit "$status"
