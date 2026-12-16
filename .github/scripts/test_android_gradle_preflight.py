"""Testa o preflight local sem rede, licença, Unity, Docker ou credenciais."""
import os
from pathlib import Path
import re
import subprocess
import textwrap
import tempfile
import unittest

SCRIPT = Path(__file__).with_name("android-gradle-preflight.sh")
POLITICA = SCRIPT.with_name("android-gradle-repositories.init.gradle")
WORKFLOW = SCRIPT.parent.parent / "workflows/build.yml"


class PreflightAndroid(unittest.TestCase):
    def setUp(self):
        self.espaco = tempfile.TemporaryDirectory(prefix="costa-gradle-teste-")
        self.addCleanup(self.espaco.cleanup)
        self.raiz = Path(self.espaco.name) / "Unity com espaços"
        self.frente = self.raiz / "OpenJDK/bin"
        self.frente.mkdir(parents=True)
        self.jar = self.raiz / "Tools/gradle/lib/gradle-launcher-9.3.1.jar"
        self.jar.parent.mkdir(parents=True)
        self.jar.touch()
        self.contagem = Path(self.espaco.name) / "invocacoes.txt"
        self.env = dict(os.environ, PATH=f"{self.frente}:{os.environ['PATH']}", CONTAGEM=str(self.contagem))
        self.executavel("sleep", '#!/bin/bash\n[[ "$1" == 8 ]]\n')
        self.executavel("timeout", '''#!/bin/bash
set -eu
[[ "$1" == "--kill-after=5s" && "$2" == "120s" ]]
shift 2
exec "$@"
''')
        self.executavel("java", '''#!/bin/bash
set -euo pipefail
if [[ "$1" == "-version" ]]; then
  echo "openjdk version \\"${JDK:-17}.0.21\\"" >&2
  exit 0
fi
[[ "$1" == "-classpath" && "$2" == "${JAVA_HOME%/OpenJDK}/Tools/gradle/lib/gradle-launcher-9.3.1.jar" ]]
[[ "$3" == "org.gradle.launcher.GradleMain" && "$4" == "--project-dir" ]]
[[ "$6 $7 $8 $9 ${10}" == "--no-daemon --console=plain --info --stacktrace help" ]]
grep -Fx "    id 'com.android.application' version '9.1.1' apply false" "$5/build.gradle"
grep -Fx "    id 'com.android.library' version '9.1.1' apply false" "$5/build.gradle"
[[ "$(grep -E '^[[:space:]]+(gradlePluginPortal|google|mavenCentral)\\(\\)$' "$5/settings.gradle" | tr -d ' ' | paste -sd,)" == 'gradlePluginPortal(),google(),mavenCentral()' ]]
! grep -Eq 'http:|file:|mavenLocal|allowInsecureProtocol' "$5/settings.gradle"
printf '%s\\n' "$5" >> "$CONTAGEM"
politica='Costa: marcadores Android e módulos com.android.tools só em Google Maven.'
case "$CASO" in
  sucesso) echo "$politica"; exit 0 ;;
  sem_politica) exit 0 ;;
  transitório)
    if [[ "$(wc -l < "$CONTAGEM")" == 1 ]]; then
      echo 'Plugin com.android.application: could not resolve plugin artifact'
      exit 1
    fi
    echo "$politica"
    exit 0 ;;
  esgotado) echo "Could not GET: Connection timed out"; exit 1 ;;
  timeout) exit 124 ;;
  tls) echo "Could not GET: PKIX path building failed"; exit 1 ;;
  http403) echo "Could not GET: received status code 403"; exit 1 ;;
  http429) echo "Could not resolve: HTTP 429 Too Many Requests"; exit 1 ;;
  config) echo "Unexpected error"; exit 5 ;;
esac
''')

    def executavel(self, nome, codigo):
        caminho = self.frente / nome
        caminho.write_text(codigo, encoding="utf-8")
        caminho.chmod(0o700)

    def rodar(self, caso, editor="6000.3.29f1", jdk="17"):
        if self.contagem.exists():
            self.contagem.unlink()
        result = subprocess.run(["bash", str(SCRIPT), str(self.raiz), editor],
                                text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                                timeout=5, env=dict(self.env, CASO=caso, JDK=jdk))
        pastas = (self.contagem.read_text(encoding="utf-8").splitlines() if self.contagem.exists() else [])
        for p in pastas:
            self.assertFalse(Path(p).exists(), "pasta de trabalho do Gradle deve ser temporária")
        return result.returncode, result.stdout, len(pastas)

    def test_sucesso_e_retry_limitado(self):
        for caso, esperado in (("sucesso", 1), ("transitório", 2)):
            status, log, chamadas = self.rodar(caso)
            self.assertEqual((status, chamadas), (0, esperado), log)
            self.assertIn("Plugins Android application e library resolvidos", log)
            self.assertNotIn("::error::", log)

    def test_falha_limpa_antes_do_editor(self):
        for caso, status_esperado, tentativas in (("esgotado", 1, 2), ("timeout", 124, 2), ("tls", 1, 1),
                                                 ("http403", 1, 1), ("http429", 1, 1), ("config", 5, 1)):
            status, log, chamadas = self.rodar(caso)
            self.assertEqual((status, chamadas), (status_esperado, tentativas), log)
            self.assertIn("compilação Unity não iniciada", log)
            self.assertNotIn("Plugins Android application e library resolvidos", log)

    def test_sucesso_sem_filtro_nao_segue_para_unity(self):
        status, log, chamadas = self.rodar("sem_politica")
        self.assertEqual((status, chamadas), (1, 1), log)
        self.assertIn("não carregou a política", log)
        self.assertNotIn("Plugins Android application e library resolvidos", log)

    def test_versoes_sem_paridade_nao_abrem_gradle(self):
        for editor, java, msg in (("6000.3.25f1", "17", "sem versões verificadas"),
                                  ("6000.4.29f1", "17", "sem versões verificadas"),
                                  ("6000.3.29f1", "21", "exige o OpenJDK 17")):
            status, log, chamadas = self.rodar("sucesso", editor, java)
            self.assertEqual((status, chamadas), (1, 0), log)
            self.assertIn(msg, log)
        self.jar.unlink()
        status, log, chamadas = self.rodar("sucesso")
        self.assertEqual((status, chamadas), (1, 0), log)
        self.assertIn("não contém", log)


    def test_filtro_nao_reordena_nem_redireciona_outros_pacotes(self):
        script = POLITICA.read_text(encoding="utf-8")
        self.assertIn("gradle.settingsEvaluated", script)
        self.assertIn("settings.pluginManagement.repositories", script)
        self.assertIn("!preflight && !unityAndroid", script)
        self.assertIn("unityLibrary/build.gradle", script)
        self.assertIn("launcher/build.gradle", script)
        self.assertIn("repositorios.findAll { !oficiais.contains(it) }", script)
        self.assertNotRegex(script, r"repositoriesMode|exclusiveContent|useModule|allowInsecureProtocol")
        self.assertEqual(set(re.findall(r"https://[^'\s]+", script)),
                         {"https://dl.google.com/dl/android/maven2", "https://maven.google.com"})
        self.assertEqual(re.findall(r"excludeModule\('([^']+)', '([^']+)'\)", script), [
            ("com.android.application", "com.android.application.gradle.plugin"),
            ("com.android.library", "com.android.library.gradle.plugin"),
        ])
        familias = re.findall(r"excludeGroupByRegex\('([^']+)'\)", script)
        self.assertEqual(len(familias), 1)
        for grupo in ("com.android.tools", "com.android.tools.build", "com.android.tools.r8"):
            self.assertIsNotNone(re.fullmatch(familias[0], grupo))
        for grupo in ("org.jetbrains.kotlin", "com.android.toolsmith", "com.android.support", "com.google.guava"):
            self.assertIsNone(re.fullmatch(familias[0], grupo))

    def test_runner_instala_a_mesma_politica_sem_sobrescrever(self):
        workflow = WORKFLOW.read_text(encoding="utf-8")
        passo = workflow.split("      - name: Resolver plugins oficiais do Gradle antes da Unity", 1)[1]
        passo = passo.split("      - name:", 1)[0]
        self.assertIn("if: matrix.platform == 'Android'", passo)
        self.assertNotRegex(passo, r"secrets\.|--network|proxy")
        comando = textwrap.dedent(passo.split("        run: |\n", 1)[1])
        repo = Path(self.espaco.name) / "repo"
        scripts = repo / ".github/scripts"
        scripts.mkdir(parents=True)
        (repo / "ProjectSettings").mkdir()
        (repo / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 6000.3.29f1\n")
        (repo / "Library/CostaCI").mkdir(parents=True)
        (scripts / POLITICA.name).write_bytes(POLITICA.read_bytes())
        (scripts / SCRIPT.name).write_bytes(SCRIPT.read_bytes())
        home = Path(self.espaco.name) / "home"
        home.mkdir()
        politica_do_jogo = home / ".gradle/init.d/costa-android-repositories.init.gradle"
        self.executavel("docker", '''#!/bin/bash
set -euo pipefail
init="$HOME/.gradle/init.d/costa-android-repositories.init.gradle"
cache="$HOME/.gradle/caches/modules-2"
[[ "$*" == *"type=bind,src=$init,dst=/root/.gradle/init.d/costa-android-repositories.init.gradle,readonly"* ]]
[[ "$*" == *"type=bind,src=$cache,dst=/root/.gradle/caches/modules-2"* ]]
[[ "$*" == *"--env HOME=/root --env GRADLE_USER_HOME=/root/.gradle"* ]]
[[ "$*" == *"$COSTA_ANDROID_IMAGE -s -- /opt/unity/Editor/Data/PlaybackEngines/AndroidPlayer 6000.3.29f1" ]]
cmp -s "$init" ".github/scripts/android-gradle-repositories.init.gradle"
cmp -s - ".github/scripts/android-gradle-preflight.sh"
echo preflight-validado
exit 18
''')
        def iniciar():
            return subprocess.run(["bash", "-e", "-o", "pipefail"], input=comando, cwd=repo,
                env=dict(self.env, HOME=str(home), COSTA_ANDROID_IMAGE="unityci/editor:ubuntu-6000.3.29f1-android-4"),
                stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=5, text=True)

        resultado = iniciar()
        self.assertEqual(resultado.returncode, 18, resultado.stdout)
        self.assertIn("preflight-validado", resultado.stdout)
        self.assertEqual(politica_do_jogo.read_bytes(), POLITICA.read_bytes())
        self.assertEqual(politica_do_jogo.stat().st_mode & 0o777, 0o600)
        resultado = iniciar()
        self.assertEqual(resultado.returncode, 1, resultado.stdout)
        self.assertIn("não sobrescrever", resultado.stdout)
        self.assertNotIn("preflight-validado", resultado.stdout)
        self.assertEqual(politica_do_jogo.read_bytes(), POLITICA.read_bytes())


if __name__ == '__main__':
    unittest.main()
