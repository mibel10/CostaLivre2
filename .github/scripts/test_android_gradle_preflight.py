"""Testa o preflight local sem rede, licença, Unity, Docker ou credenciais."""
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

SCRIPT = Path(__file__).with_name("android-gradle-preflight.sh")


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
[[ "$6 $7 $8 $9 ${10} ${11}" == "--no-daemon --console=plain --info --stacktrace --refresh-dependencies help" ]]
grep -Fx "    id 'com.android.application' version '9.1.1' apply false" "$5/build.gradle"
grep -Fx "    id 'com.android.library' version '9.1.1' apply false" "$5/build.gradle"
[[ "$(grep -E '^[[:space:]]+(gradlePluginPortal|google|mavenCentral)\\(\\)$' "$5/settings.gradle" | tr -d ' ' | paste -sd,)" == 'gradlePluginPortal(),google(),mavenCentral()' ]]
! grep -Eq 'http:|file:|mavenLocal|allowInsecureProtocol' "$5/settings.gradle"
printf '%s\\n' "$5" >> "$CONTAGEM"
case "$CASO" in
  sucesso) exit 0 ;;
  transitório)
    if [[ "$(wc -l < "$CONTAGEM")" == 1 ]]; then
      echo 'Plugin com.android.application: could not resolve plugin artifact'
      exit 1
    fi
    exit 0 ;;
  esgotado) echo "Could not GET: Connection timed out"; exit 1 ;;
  timeout) exit 124 ;;
  tls) echo "Could not GET: PKIX path building failed"; exit 1 ;;
  http403) echo "Could not GET: received status code 403"; exit 1 ;;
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
                                                 ("http403", 1, 1), ("config", 5, 1)):
            status, log, chamadas = self.rodar(caso)
            self.assertEqual((status, chamadas), (status_esperado, tentativas), log)
            self.assertIn("compilação Unity não iniciada", log)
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


if __name__ == '__main__':
    unittest.main()
