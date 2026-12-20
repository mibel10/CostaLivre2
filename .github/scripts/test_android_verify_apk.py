"""Executa o verificador que o workflow usa nos dois contêineres Android."""
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


SCRIPT = Path(__file__).with_name("android-verify-apk.sh")


class VerificadorApk(unittest.TestCase):
    def setUp(self):
        pasta = tempfile.TemporaryDirectory(prefix="costa-apk-teste-")
        self.addCleanup(pasta.cleanup)
        raiz = Path(pasta.name)
        self.sdk = raiz / "Unity com espaços" / "SDK"
        self.apk = raiz / "Costa Livre.apk"
        self.apk.write_bytes(b"fixture")
        util = raiz / "util"
        util.mkdir()
        for nome in ("dirname", "find", "sort", "tail"):
            (util / nome).symlink_to(shutil.which(nome))
        self.jdk = self.sdk.parent / "OpenJDK"
        self.java = self.jdk / "bin/java"
        self.executavel(util / "java", "#!/bin/bash\nexit 91\n")
        self.executavel(self.java, """#!/bin/bash
set -eu
[[ "$JAVA_HOME" == "${0%/bin/java}" ]]
case "$1" in
    version) [[ "$#" == 1 ]]; echo 'Build Tools 36.0.0' ;;
    verify)
        [[ "$#" == 3 && "$2" == --verbose && "$3" == "$APK_ESPERADO" ]]
        [[ -s "$3" ]]
        echo 'Verificação executada pelo OpenJDK da imagem'
        exit "${STATUS_VERIFICACAO:-0}"
        ;;
    *) exit 92 ;;
esac
""")
        for versao in ("35.0.0", "36.0.0"):
            self.executavel(
                self.sdk / "build-tools" / versao / "apksigner",
                "#!/bin/bash\nexec java \"$@\"\n" if versao == "36.0.0" else "#!/bin/bash\nexit 93\n",
            )
        self.env = dict(os.environ, PATH=str(util), JAVA_HOME="/outro-jdk", APK_ESPERADO=str(self.apk))

    def executavel(self, caminho, fonte):
        caminho.parent.mkdir(parents=True, exist_ok=True)
        caminho.write_text(fonte, encoding="utf-8")
        caminho.chmod(0o700)

    def executar(self, *args, status_verificacao=0):
        return subprocess.run(
            ["/bin/bash", "-s", "--", str(self.sdk) + "/", *map(str, args)],
            input=SCRIPT.read_text(encoding="utf-8"), capture_output=True, text=True,
            env=dict(self.env, STATUS_VERIFICACAO=str(status_verificacao)), timeout=5,
        )

    def test_preflight_e_verificacao_usam_java_do_modulo_unity(self):
        preflight = self.executar()
        self.assertEqual(preflight.returncode, 0, preflight.stderr)
        self.assertIn("Build Tools 36.0.0", preflight.stdout)
        assinatura = self.executar(self.apk)
        self.assertEqual(assinatura.returncode, 0, assinatura.stderr)
        self.assertIn("OpenJDK da imagem", assinatura.stdout)

    def test_falha_do_apksigner_e_propagada(self):
        self.assertEqual(self.executar(self.apk, status_verificacao=17).returncode, 17)

    def test_ausencia_de_jdk_ou_apk_falha_com_diagnostico(self):
        self.apk.unlink()
        sem_apk = self.executar(self.apk)
        self.assertEqual(sem_apk.returncode, 1)
        self.assertIn("APK ausente ou vazio", sem_apk.stderr)
        self.java.unlink()
        sem_jdk = self.executar()
        self.assertEqual(sem_jdk.returncode, 1)
        self.assertIn("OpenJDK da imagem Unity", sem_jdk.stderr)


if __name__ == "__main__":
    unittest.main()
