"""Guarda de regressão para a cadência de apresentação do projeto Unity."""

from pathlib import Path
import re
import unittest


class ConfigAndroid(unittest.TestCase):
    def test_opt_in_de_cadencia_e_de_diagnostico(self):
        raiz = Path(__file__).resolve().parents[2]
        projeto = (raiz / "ProjectSettings" / "ProjectSettings.asset").read_text(encoding="utf-8")
        self.assertEqual(re.findall(r"^  androidUseSwappy: (\d+)$", projeto, re.M), ["1"])
        self.assertEqual(re.findall(r"^  enableFrameTimingStats: (\d+)$", projeto, re.M), ["1"])
