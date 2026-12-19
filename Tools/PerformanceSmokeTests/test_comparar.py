import copy
import math
import unittest

from comparar import TrechoNaoObservado, comparar, parear, validar


def medicao():
    # Dados de teste para a validação; não correspondem a uma sessão ou aparelho.
    pos = dict(x=37, y=0, z=50)
    ponto = dict(posicao=pos, tempoMs=20, chuva=.4, noite=.0,
                 modeloVeiculo=-1, velocidadeMps=0, procurado=0,
                 reacoesAtivas=3, andares=1, escala=80, pressaoGrafica=0,
                 pressaoMundo=0, poucaMemoria=False)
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
        memoriaUnityPicoMiB=720, escalaInicial=80, escalaMin=70, escalaMax=80, quadrosFsr=0,
        janelasCpu=0, janelasGpu=5, cpuMsMediaDasJanelas=-1, gpuMsMediaDasJanelas=15,
        amostrasDrawCalls=0, amostrasGcBytes=0, drawCallsPorQuadro=-1, gcBytesPorQuadro=-1)


def congelar(m, primeiro, segundos):
    # Um quadro começa na primeira borda e termina segundos inteiros depois.
    # Replica Relogio.Avancar, sem posicionar quadros ou checkpoints fictícios.
    trechos = m["trechos"][primeiro:primeiro+segundos]
    queda = sum(t["medicao"]["amostras"] for t in trechos) - 1
    normal = m["mediaMs"]
    pico = segundos * 1000
    primeiro_ponto = copy.deepcopy(trechos[-1]["fim"])
    trechos[0].update(fim=primeiro_ponto, medicao=dict(
        amostras=1, tempoMs=pico, picoMs=pico, acima50ms=1, acima100ms=1, dobroDoOrcamento=1))
    for trecho in trechos[1:]:
        trecho.update(fim=dict(tempoMs=0), medicao=dict.fromkeys(trechos[0]["medicao"], 0))
    n = m["amostras"] - queda
    m.update(amostras=n, mediaMs=30000/n, fpsMedio=n/30, pico=primeiro_ponto)
    m["atrasos"].update(amostras=n, picoMs=pico, acima50ms=1, acima100ms=1, dobroDoOrcamento=1)
    for chave, fracao, minimo in (("fpsPior1", .01, 100), ("fpsPior01", .001, 1000)):
        k = math.ceil(n * fracao)
        m[chave] = 1000*k/(pico+(k-1)*normal) if n >= minimo else 0
    return m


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

    def test_solo_dupla_exige_mesma_build_e_percurso(self):
        a, b = medicao(), medicao()
        for r in (a, b):
            r.update(buildGuid="teste", perfilDaDupla=1, percursoP1="a-pe", distanciaAmostrada=70)
        b.update(sessao="dupla-local", telaDividida=True, percursoP2="a-pe",
                 inicioP2=b["inicio"].copy(), fimP2=b["fim"].copy(), amostrasPosicaoP2=61,
                 distanciaAmostradaP2=70)
        for t in b["trechos"]:
            q = t["fim"]
            q.update(posicaoP2=q["posicao"].copy(), modeloVeiculoP2=-1)
        parear(a, b, solo_dupla=True)
        with self.assertRaisesRegex(ValueError, "perfis diferentes"):
            parear(a, b)
        with self.assertRaisesRegex(ValueError, "mesma build"):
            parear(a, dict(b, buildGuid="outra"), solo_dupla=True)
        with self.assertRaisesRegex(ValueError, "modalidade"):
            parear(a, dict(b, percursoP2="misto"), solo_dupla=True)
        b["trechos"][2]["fim"]["posicaoP2"]["z"] += 101
        with self.assertRaisesRegex(ValueError, "distante no trecho 3"):
            parear(a, b, solo_dupla=True)

    def test_memoria_do_processo_e_compatibilidade_v2(self):
        antigo, b = medicao(), medicao()
        b.update(amostrasMemoriaProcesso=11, memoriaProcessoPrimeiraMiB=500,
                 memoriaProcessoUltimaMiB=520, memoriaProcessoPicoMiB=530.25)
        linha = next(l for l in comparar(antigo, b).splitlines() if l.startswith("Proc. pico"))
        self.assertEqual(linha.count("N/D"), 2)
        self.assertIn("530.25", linha)
        a = dict(b, memoriaProcessoPicoMiB=540.25)
        linha = next(l for l in comparar(a, b).splitlines() if l.startswith("Proc. pico"))
        self.assertIn("-10.00", linha)

        sem_leitura = dict(b, amostrasMemoriaProcesso=0, memoriaProcessoPrimeiraMiB=-1,
                          memoriaProcessoUltimaMiB=-1, memoriaProcessoPicoMiB=-1)
        linha = next(l for l in comparar(antigo, sem_leitura).splitlines() if l.startswith("Proc. pico"))
        self.assertEqual(linha.count("N/D"), 3)
        for k, v in (("amostrasMemoriaProcesso", True), ("amostrasMemoriaProcesso", 62),
                     ("amostrasMemoriaProcesso", 1), ("amostrasMemoriaProcesso", 0),
                     ("memoriaProcessoPrimeiraMiB", 0), ("memoriaProcessoUltimaMiB", 531),
                     ("memoriaProcessoPicoMiB", float("nan"))):
            with self.subTest(campo=k), self.assertRaises(ValueError):
                validar(dict(b, **{k: v}))
        del b["memoriaProcessoPrimeiraMiB"]
        with self.assertRaisesRegex(ValueError, "incompleta"):
            validar(b)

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

    def test_travamento_provado_nao_equivale_a_lacuna(self):
        for primeiro, tamanho in ((0, 2), (7, 3), (28, 2)):
            with self.subTest(primeiro=primeiro, tamanho=tamanho):
                m = congelar(medicao(), primeiro, tamanho)
                validar(m)
                with self.assertRaisesRegex(TrechoNaoObservado, "travamento comprovado"):
                    parear(m, m)
                m["trechos"][primeiro]["fim"]["tempoMs"] -= 1000
                with self.assertRaises(ValueError):
                    validar(m)
        m = medicao()
        m["trechos"][7]["medicao"] = dict.fromkeys(m["trechos"][7]["medicao"], 0)
        m["trechos"][7]["fim"] = dict(tempoMs=0)
        with self.assertRaisesRegex(ValueError, "vazio sem cobertura"):
            validar(m)
        m = congelar(medicao(), 7, 2)
        m["trechos"][7]["medicao"].update(acima50ms=0, acima100ms=0)
        m["atrasos"].update(acima50ms=0, acima100ms=0)
        with self.assertRaisesRegex(ValueError, "engasgo incompatíveis"):
            validar(m)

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
