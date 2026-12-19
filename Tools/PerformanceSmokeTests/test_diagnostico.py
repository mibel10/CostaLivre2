import copy
import unittest

from diagnostico import METRICAS, relatar
from test_comparar import congelar, medicao


class Diagnostico(unittest.TestCase):
    def test_le_captura_antiga_com_engasgo_e_sem_dados_inventados(self):
        m = congelar(medicao(), 7, 2)
        texto = relatar(m)
        self.assertIn("2000.0 ms", texto)
        self.assertIn("GPU ms: 15.0 (n=5)", texto)
        self.assertIn("CPU ms: N/D (n=0)", texto)
        self.assertIn("não há CPU/GPU por intervalo", texto)

    def test_discrimina_amostras_ausentes_e_valor_zero(self):
        m = medicao()
        m.update(perfilPorTrecho=1, gcBytesPorQuadro=0, amostrasGcBytes=2)
        for t in m["trechos"]:
            for _, _, n, soma in METRICAS:
                t.update({n: 0, soma: 0})
        m["trechos"][0].update(janelasGpu=5, gpuMsSoma=75, amostrasGcBytes=2)
        texto = relatar(m)
        self.assertIn("CPU ms: N/D (n=0) · GPU ms: 15.0 (n=5)", texto)
        self.assertIn("GC bytes: 0.0 (n=2)", texto)
        self.assertIn("não identificam a causa", texto)
        for campo, valor in (("gpuMsSoma", 70), ("janelasGpu", -1), ("cpuMsSoma", 5),
                             ("amostrasGcBytes", 51), ("janelasGpu", True)):
            with self.subTest(campo=campo, valor=valor):
                b = copy.deepcopy(m)
                b["trechos"][0][campo] = valor
                with self.assertRaises(ValueError):
                    relatar(b)


if __name__ == "__main__":
    unittest.main()
