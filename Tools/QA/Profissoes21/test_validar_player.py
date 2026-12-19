"""Ensaio do verificador Linux com saída normal, ausente e falha."""
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

PASTA = Path(__file__).resolve().parent
MARCADOR = (
    "21", "22", "24", "25", "26", "27", "28_COBERTURA", "31", "06", "07",
)
PREFIXOS = [f"COSTA_DIA{dia}_RUNTIME_OK:" for dia in MARCADOR]
WORKFLOW = PASTA.parents[2] / ".github" / "workflows" / "build.yml"


class ValidarPlayer(unittest.TestCase):
    def rodar(self, linhas, saida=0, log=True):
        with tempfile.TemporaryDirectory(prefix="costa prova ") as tmp:
            pasta = Path(tmp)
            player = pasta / "Player Linux simulado"
            player.write_text("""#!/usr/bin/env bash
for ((i=1; i < $#; i++)); do
    if [[ "${!i}" == "-logFile" ]]; then
        ((j=i+1))
        if [[ "$PROVA_GERAR_LOG" == 1 ]]; then
            printf '%s\\n' "$PROVA_LINHAS" > "${!j}"
        fi
        exit "$PROVA_SAIDA"
    fi
done
exit 99
""", encoding="utf-8")
            player.chmod(0o700)
            return subprocess.run(
                ["bash", str(PASTA / "validar-player-linux.sh"),
                 str(player), str(pasta / "log de teste.txt")],
                capture_output=True, text=True, timeout=10,
                env=dict(os.environ, RUNNER_TEMP=tmp, PROVA_GERAR_LOG=str(int(log)),
                         PROVA_LINHAS="\n".join(linhas), PROVA_SAIDA=str(saida)),
            )

    def test_aprova_provas_completas(self):
        linhas = PREFIXOS[:-1] + [PREFIXOS[-1] + " retomada com foco=True"]
        resultado = self.rodar(linhas)
        self.assertEqual(resultado.returncode, 0, resultado.stderr)
        self.assertNotIn("não foi comprovada", resultado.stdout)

    def test_recusa_player_antigo(self):
        self.assertNotEqual(self.rodar(PREFIXOS[:-2]).returncode, 0)

    def test_recusa_cada_prova_nova_ausente(self):
        for marcador in PREFIXOS[-2:]:
            with self.subTest(marcador=marcador):
                self.assertNotEqual(self.rodar([m for m in PREFIXOS if m != marcador]).returncode, 0)

    def test_retomada_sem_foco_e_registrada_como_pendente(self):
        linhas = PREFIXOS[:-1] + [PREFIXOS[-1] + " retomada com foco=False"]
        resultado = self.rodar(linhas)
        self.assertEqual(resultado.returncode, 0, resultado.stderr)
        self.assertIn("não foi comprovada", resultado.stdout)

    def test_recusa_marca_de_falha_mesmo_com_exit_zero(self):
        self.assertNotEqual(self.rodar(PREFIXOS + ["COSTA_DIA21_RUNTIME_FAIL:"]).returncode, 0)

    def test_preserva_exit_do_player(self):
        self.assertEqual(self.rodar(PREFIXOS, saida=7).returncode, 7)

    def test_recusa_quando_player_nao_grava_log(self):
        self.assertNotEqual(self.rodar(PREFIXOS, log=False).returncode, 0)

    def test_workflow_valida_antes_do_upload_e_guarda_log_se_falhar(self):
        texto = WORKFLOW.read_text(encoding="utf-8")
        prova = texto.index("- name: Testar regressões no Player Linux")
        upload = texto.index("- name: Publicar build")
        log = texto.index("- name: Guardar log do teste no Player Linux")
        self.assertLess(prova, upload)
        self.assertLess(upload, log)
        self.assertIn("always()", texto[log:].split("- name:", 2)[1])
