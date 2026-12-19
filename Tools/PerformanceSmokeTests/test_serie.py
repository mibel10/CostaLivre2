from datetime import datetime, timedelta, timezone
import unittest

from comparar import validar
from serie import resumo
from test_comparar import congelar, medicao


def pares(n=3):
    inicio = datetime(2027, 1, 28, tzinfo=timezone.utc)
    resposta = []
    for i in range(n):
        a, b = medicao(), medicao()
        for j, (r, build) in enumerate(((a, "A"), (b, "B"))):
            minuto = 2*i + (j if i % 2 == 0 else 1-j)
            r.update(editor=False, buildGuid=build,
                     momentoUtc=(inicio + timedelta(minutes=minuto)).strftime("%Y-%m-%dT%H:%M:%S.1234567Z"))
        resposta.append((a, b))
    return resposta


class Serie(unittest.TestCase):
    def test_120_pares_sinteticos_com_cobertura(self):
        dados = pares(120)
        a, b = dados[-1]
        for r in (a, b):
            r.update(amostrasDrawCalls=r["amostras"], drawCallsPorQuadro=10)
        b["drawCallsPorQuadro"] = 8
        estado, laudo = resumo(dados)
        self.assertEqual(estado, 0)
        self.assertIn("120/120", laudo)
        self.assertIn("1/120", laudo)
        self.assertIn("-2.00", laudo)

    def test_perda_de_qualidade_e_travamento_nao_somem(self):
        dados = pares(4)
        dados[0][1]["trechos"][5]["fim"]["pressaoMundo"] = 1
        congelar(dados[3][1], 2, 3)
        estado, laudo = resumo(dados)
        self.assertEqual(estado, 1)
        self.assertIn("3000.0 ms", laudo)
        self.assertIn("1 com contenção", laudo)
        self.assertIn("3/4 pares", laudo)

    def test_pede_tres_pares_e_as_duas_ordens(self):
        dados = pares()
        a, b = dados[1]
        a["momentoUtc"], b["momentoUtc"] = b["momentoUtc"], a["momentoUtc"]
        self.assertEqual(resumo(dados)[0], 2)
        with self.assertRaisesRegex(ValueError, "de 3 a 120 pares"):
            resumo(dados[:2])

    def test_recusa_captura_repetida_outro_build_e_outra_rota(self):
        for k, v, mensagem in (("momentoUtc", pares()[0][0]["momentoUtc"], "repetida"),
                                ("buildGuid", "C", "build diferente"),
                                ("api", "DX12", "perfil misturado"),
                                ("editor", True, "Editor")):
            with self.subTest(campo=k), self.assertRaisesRegex(ValueError, mensagem):
                dados = pares()
                dados[-1][0][k] = v
                resumo(dados)
        dados = pares()
        for r in dados[-1]:
            r["inicio"]["x"] += 100
        with self.assertRaisesRegex(ValueError, "início|inicio"):
            resumo(dados)

    def test_valida_duas_vezes_o_orcamento(self):
        for alvo, marca in ((120, 0), (30, 1)):
            r = medicao()
            r["alvoFps"] = alvo
            for t in r["trechos"]:
                t["medicao"]["dobroDoOrcamento"] = marca
            r["atrasos"]["dobroDoOrcamento"] = marca * 30
            with self.subTest(alvo=alvo), self.assertRaisesRegex(ValueError, "2 orçamentos"):
                validar(r)


if __name__ == "__main__":
    unittest.main()
