"""Contrato de Última Corrida. Lê o asset e os WAVs publicados, sem simular o Unity."""
import json
import math
from pathlib import Path
import re
import unittest
import wave


PASTA = Path(__file__).resolve().parents[3] / "Assets/HarborPrototype/Resources/Harbor/Cinematics"


def campo(bloco, chave):
    return re.search(r"^    " + chave + ": (.+)$", bloco, re.MULTILINE)[1]


def vetor(bloco, chave):
    return tuple(float(x) for x in re.findall(r"[xyz]: ([.\d-]+)", campo(bloco, chave)))


class UltimaCorrida(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        asset = (PASTA / "cl2_01.asset").read_text(encoding="utf8")
        movimentos, falas = asset.split("  lines:\n")
        cls.planos = movimentos.split("  - seconds: ")[1:]
        cls.falas = falas.split("  - start: ")[1:]
        cls.janelas = []
        fim = anterior = .72
        for i, bloco in enumerate(cls.planos):
            segundos = float(bloco.splitlines()[0])
            mistura = min(float(campo(bloco, "dissolve")), .9 if i else .52,
                          .45 * min(anterior, segundos))
            inicio = fim - mistura
            fim = inicio + segundos
            cls.janelas.append((inicio, fim))
            anterior = segundos
        cls.retorno = fim - min(.65, .45 * min(anterior, 1.02))

    def test_vozes_e_legendas(self):
        self.assertEqual(len(self.falas), 2)
        fim = 0
        for pessoa, fala in zip(("Duda", "Rafa"), self.falas):
            wav = PASTA / f"cl2_01_{pessoa}.wav"
            meta = wav.with_suffix(".wav.meta").read_text(encoding="utf8")
            guid = re.search(r"^guid: ([a-f0-9]{32})$", meta, re.MULTILINE)[1]
            self.assertIn("guid: " + guid, campo(fala, "voice"))
            for idioma in ("portuguese", "english"):
                self.assertTrue(json.loads(campo(fala, idioma)).startswith(pessoa + ": "))
            t = float(fala.splitlines()[0])
            self.assertGreaterEqual(t, fim)
            duracao = float(campo(fala, "seconds"))
            with wave.open(str(wav), "rb") as clip:
                self.assertAlmostEqual(duracao, clip.getnframes() / clip.getframerate(), delta=.05)
            fim = t + duracao
        self.assertLessEqual(fim, self.retorno)

    def test_plano_contraplano_e_cracha(self):
        self.assertEqual(len(self.planos), 6)
        self.assertAlmostEqual(self.retorno + 1.02, 14.031, places=3)
        # O terceiro plano mostra o crachá durante a fala de Duda; o
        # contraplano precisa conter a resposta de Rafa até a última palavra.
        for idx, fala in enumerate(self.falas):
            a = float(fala.splitlines()[0])
            b = a + float(campo(fala, "seconds"))
            if idx == 0:
                self.assertTrue(a < self.janelas[2][0] < self.janelas[2][1] < b)
            else:
                self.assertTrue(self.janelas[4][0] <= a < b <= self.janelas[4][1])
        self.assertEqual(vetor(self.planos[2], "lookAt"), (.103, 1.306, .206))
        for i, plano in enumerate(self.planos):
            alvo = vetor(plano, "lookAt")
            # Não atravessar o eixo entre os atores nem a superfície do crachá.
            for pose in ("start", "finish"):
                olho = vetor(plano, pose)
                self.assertGreater(olho[0], 0)
                self.assertGreater(math.dist(olho, alvo), .35)
                if i == 2:
                    self.assertGreater(olho[2] - alvo[2], .35)
            if i in (1, 3, 4):
                self.assertGreater(alvo[1], 1.45)
                self.assertEqual(alvo[2], 1.95 if i == 4 else 0)


if __name__ == "__main__":
    unittest.main()
