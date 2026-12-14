import copy
import unittest

from comparar import comparar, parear


def medicao():
    # Dados de teste para a validação; não correspondem a uma sessão ou aparelho.
    pos = dict(x=37, y=0, z=50)
    ponto = dict(posicao=pos, tempoMs=20, chuva=.4, noite=.0,
                 modeloVeiculo=-1, velocidadeMps=0, procurado=0,
                 reacoesAtivas=3, andares=1, escala=80)
    m = dict(amostras=50, tempoMs=1000, picoMs=20,
             dobroDoOrcamento=0, acima50ms=0, acima100ms=0)
    return dict(
        formato=2, editor=False, plataforma="Android", cpu="teste", gpu="teste", api="teste",
        unity="teste", ramSistemaMiB=4096, largura=1280, altura=720, sessao="solo",
        telaDividida=False, alvoFps=60, preset=2, extremo=False, texturas=1, sombras=0,
        distancia=100, desfoque=0, adaptativo=True, escalaSolicitada=80,
        escalaTravada=False, mundoTravado=False, fsrSolicitado=False,
        inicio=pos.copy(), fim=pos.copy(), distanciaAmostrada=0,
        trechos=[dict(medicao=m.copy(), fim=dict(copy.deepcopy(ponto), tempoMs=i*1000))
                 for i in range(1, 31)],
        pico=ponto.copy(), atrasos=dict(m, amostras=1500, tempoMs=30000), amostras=1500,
        mediaMs=20, p95Ms=20, p99Ms=20, fpsMedio=50, fpsPior1=50, fpsPior01=50,
        memoriaUnityPicoMiB=720, escalaMin=70, escalaMax=80, quadrosFsr=0,
        janelasCpu=0, janelasGpu=5, cpuMsMediaDasJanelas=-1, gpuMsMediaDasJanelas=15,
        amostrasDrawCalls=0, amostrasGcBytes=0, drawCallsPorQuadro=-1, gcBytesPorQuadro=-1)


class Pareamento(unittest.TestCase):
    def test_mesma_rota_e_contadores_indisponiveis(self):
        a, b = medicao(), medicao()
        b["escalaMin"] = 60
        b["janelasGpu"] = 0
        b["gpuMsMediaDasJanelas"] = -1
        tabela = comparar(a, b)
        self.assertIn("N/D", tabela)
        self.assertIn("-10.00", tabela)
        self.assertNotIn("-1.00", tabela)

    def test_perfis_e_esquema(self):
        for campo, valor in dict(formato=1, editor=True, preset=1, sessao="multiplayer",
                                 telaDividida=True, api="outra", fsrSolicitado=True,
                                 escalaTravada=True, alvoFps=45, distancia=90).items():
            with self.subTest(campo=campo), self.assertRaises(ValueError):
                parear(medicao(), dict(medicao(), **{campo: valor}))

    def test_desvio_intermediario_mesmos_extremos(self):
        for eixo, desvio in (("x", 10), ("y", 3.3), ("z", 20)):
            b = medicao()
            b["trechos"][7]["fim"]["posicao"][eixo] += desvio
            with self.subTest(eixo=eixo), self.assertRaisesRegex(ValueError, "trecho 8"):
                parear(medicao(), b)

    def test_contexto_diferente(self):
        for k, v in (("chuva", .9), ("noite", 1), ("procurado", 2),
                     ("modeloVeiculo", 1), ("velocidadeMps", 11)):
            b = medicao()
            b["trechos"][11]["fim"][k] = v
            with self.subTest(campo=k), self.assertRaisesRegex(ValueError, "trecho 12"):
                parear(medicao(), b)

    def test_amostras_invalidas(self):
        for k, v in (("amostras", 0), ("tempoMs", 420), ("picoMs", 25),
                     ("picoMs", float("nan")), ("acima50ms", 1)):
            b = medicao()
            b["trechos"][10]["medicao"][k] = v
            with self.subTest(campo=k), self.assertRaises(ValueError):
                parear(medicao(), b)
        for k, v in (("amostras", 1501), ("p99Ms", 1), ("mediaMs", float("inf")),
                     ("trechos", []), ("fpsMedio", 90), ("quadrosFsr", 2000)):
            with self.subTest(campo=k), self.assertRaises(ValueError):
                parear(medicao(), dict(medicao(), **{k: v}))

    def test_sem_amostras_suficientes_para_cauda(self):
        a = medicao()
        a.update(amostras=600, mediaMs=50, fpsMedio=20, p95Ms=50, p99Ms=50,
                 fpsPior1=20, fpsPior01=0)
        for m, qtd in [(a["atrasos"], 600)] + [(t["medicao"], 20) for t in a["trechos"]]:
            m.update(amostras=qtd, picoMs=50, acima50ms=qtd, dobroDoOrcamento=qtd)
        linha = next(l for l in comparar(a, a).splitlines() if l.startswith("0,1% low"))
        self.assertEqual(linha.count("N/D"), 3)


if __name__ == "__main__":
    unittest.main()
