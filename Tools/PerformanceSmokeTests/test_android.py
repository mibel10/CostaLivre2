"""Sessões sintéticas para as portas de validação. Nenhuma medição de hardware."""
import contextlib
import copy
import io
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import android
import relatorio_android as laudo
from test_comparar import congelar, medicao

SHA = "a" * 40


def coleta(ciclos=1):
    return dict(ensaio="1" * 32, revisao=SHA, ciclos=ciclos, aparelho="e" * 16)


def janela(i, c, fps=60):
    nome, x, z, velocidade, hora, _ = laudo.ROTAS[i % 3]
    p = dict(versao=1, semente=271828, rota=nome, ensaio=c["ensaio"], revisao=c["revisao"],
             ciclos=c["ciclos"], numero=i, ciclo=i//3, hora=hora, velocidadeAlvo=velocidade,
             modelo="sintético", sistema="teste", bateria="teste", cargaInicio=.8, cargaFim=.78,
             fpsPedido=60, vsync=0, telaHz=60, inicioS=35*i, fimS=35*(i+1),
             termicoInicial=0, termicoMaximo=1, termicoFinal=1, leiturasTermicas=12, falhasTermicas=0,
             quadrosEmCombate=fps*30 if i % 3 == 1 else 0, quadrosComReacao=12 if i % 3 == 1 else 0,
             quadrosComObstaculo=0)
    m = medicao()
    dt = 1000/fps
    m.update(buildGuid=c["revisao"][:32], gcGeracao0=0, inicio=dict(x=x, y=0, z=z), distanciaAmostrada=30*velocidade,
             memoriaUnityInicioMiB=58, memoriaUnityFimMiB=62, mediaMs=dt, p95Ms=dt, p99Ms=dt,
             fpsMedio=fps, amostras=30*fps, fpsPior1=fps, fpsPior01=fps if 30*fps >= 1000 else 0)
    m["atrasos"].update(amostras=30*fps, picoMs=dt)
    for j, t in enumerate(m["trechos"], 1):
        t["medicao"].update(amostras=fps, picoMs=dt)
        t["fim"].update(posicao=dict(x=x, y=0, z=z + j*velocidade), chuva=int(i % 3 == 2),
                        noite=int(i % 3 == 2), velocidadeMps=velocidade, modeloVeiculo=-1 if i%3 == 1 else 0)
    m["fim"] = m["trechos"][-1]["fim"]["posicao"].copy()
    return dict(percurso=p, medicao=m)


def gravar(pasta, c, fps=60):
    destino = pasta / "janelas"
    destino.mkdir(parents=True)
    (pasta / "coleta.json").write_text(json.dumps(c), encoding="utf-8")
    (destino / "fim.txt").write_text("completo", encoding="utf-8")
    for i in range(3*c["ciclos"]):
        (destino / f"{i:03}.json").write_text(json.dumps(janela(i, c, fps)), encoding="utf-8")


class Roteiro(unittest.TestCase):
    def test_programa_completo_e_sem_fps_inventado(self):
        with tempfile.TemporaryDirectory() as d:
            a, b = Path(d) / "a", Path(d) / "b"
            gravar(a, coleta(20), fps=50)
            gravar(b, dict(coleta(20), ensaio="2"*32, revisao="b"*40))
            antes, depois = laudo.carregar(a), laudo.carregar(b)
            self.assertEqual(laudo.relatar(antes)[0], 1)
            resultado, texto = laudo.relatar(depois)
            self.assertEqual(resultado, 0)
            self.assertIn("1800 s medidos", texto)
            self.assertIn("N/D (0/20)", texto)
            self.assertIn("fpsMedio: +10.000", laudo.diferencas(antes, depois))
            depois[1][-1]["medicao"]["p95Ms"] = 17
            self.assertEqual(laudo.relatar(depois)[0], 1)

    def test_memoria_do_processo_reporta_so_pares_com_cobertura(self):
        ca, cb = coleta(3), dict(coleta(3), ensaio="2"*32, revisao="b"*40)
        a = (ca, [janela(i, ca) for i in range(9)])
        b = (cb, [janela(i, cb) for i in range(9)])
        for m, pico in ((a[1][0]["medicao"], 600), (b[1][0]["medicao"], 540), (b[1][3]["medicao"], 700)):
            m.update(amostrasMemoriaProcesso=50, memoriaProcessoPrimeiraMiB=450,
                     memoriaProcessoUltimaMiB=490, memoriaProcessoPicoMiB=pico)
        codigo, texto = laudo.relatar(b)
        self.assertEqual(codigo, 3)
        self.assertIn("pico processo 700.0 MiB (2/3 janelas)", texto)
        self.assertIn("pico processo N/D (0/3 janelas)", texto)
        diferencas = laudo.diferencas(a, b)
        self.assertIn("pico processo: -60.000 MiB (1/3 pares)", diferencas)
        self.assertIn("pico processo: N/D (0/3 pares)", diferencas)

    def test_uma_volta_nao_certifica_e_arquivos_faltantes_reprovam(self):
        with tempfile.TemporaryDirectory() as d:
            pasta = Path(d)
            gravar(pasta, coleta())
            self.assertEqual(laudo.relatar(laudo.carregar(pasta))[0], 3)
            fim = pasta / "janelas/fim.txt"
            fim.write_text("interrompido")
            with self.assertRaisesRegex(ValueError, "interrompido"):
                laudo.carregar(pasta)
            fim.write_text("completo")
            (pasta / "janelas/001.json").rename(pasta / "janelas/002.tmp")
            with self.assertRaisesRegex(ValueError, "janelas"):
                laudo.carregar(pasta)

    def test_mesmo_aparelho_perfil_revisao_e_continuidade(self):
        c = coleta()
        a = (c, [janela(i, c) for i in range(3)])
        with self.assertRaises(ValueError):
            laudo.conferir_par(a, a)
        novo = dict(c, ensaio="2"*32, revisao="b"*40)
        b = (novo, [janela(i, novo) for i in range(3)])
        for k, v in dict(aparelho="9"*16, ciclos=3).items():
            with self.subTest(k=k), self.assertRaises(ValueError):
                laudo.conferir_par(a, (dict(novo, **{k:v}), b[1]))
        for k, v in dict(telaHz=90, termicoInicial=1, modelo="outro", bateria="outro", sistema="outro").items():
            alterado = copy.deepcopy(b)
            alterado[1][0]["percurso"][k] = v
            with self.subTest(k=k), self.assertRaises(ValueError):
                laudo.conferir_par(a, alterado)
        for k, v in dict(inicioS=30, fimS=15, semente=1, revisao="f"*40, rota="Combate",
                         ensaio="3"*32, termicoMaximo=4, ciclos=20, numero=2, hora=10, telaHz=40).items():
            r = janela(0, c)
            r["percurso"][k] = v
            with self.subTest(k=k), self.assertRaises(ValueError):
                laudo.conferir_janela(r, c, 0, 0)

    def test_reducao_requer_cobertura_em_cada_rota_e_build_distinto(self):
        a = coleta(20)
        b = dict(a, ensaio="2"*32, revisao="b"*40)
        antes = (a, [janela(i, a) for i in range(60)])
        depois = (b, [janela(i, b) for i in range(60)])
        for _, rs in (antes, depois):
            for r in rs:
                m = r["medicao"]
                base = rs is antes[1]
                m.update(amostrasDrawCalls=m["amostras"], drawCallsPorQuadro=100 if base else 60,
                         memoriaUnityPicoMiB=100 if base else 70)
        codigo, texto = laudo.apurar_metas(antes, depois)
        self.assertEqual(codigo, 0)
        self.assertEqual(texto.count("meta atendida"), 6)
        # Amostragem parcial não certifica ganho, mesmo com os valores mais favoráveis.
        for serie in (antes, depois):
            for quantidade in (1, 1799):
                with self.subTest(revisao=serie[0]["revisao"], quantidade=quantidade):
                    medicao_parcial = serie[1][2]["medicao"]
                    medicao_parcial["amostrasDrawCalls"] = quantidade
                    codigo, texto = laudo.apurar_metas(antes, depois)
                    self.assertEqual(codigo, 3)
                    self.assertIn("ChuvaNoite · draw calls/quadro: +40.00% (19/20 pares), alvo 40%: inconclusiva", texto)
                    self.assertIn("ChuvaNoite · pico de memória Unity (MiB): +30.00% (20/20 pares), alvo 30%: meta atendida", texto)
                    medicao_parcial["amostrasDrawCalls"] = medicao_parcial["amostras"]
        for r in depois[1][2::3]:
            r["medicao"]["memoriaUnityPicoMiB"] = 70.5
        codigo, texto = laudo.apurar_metas(antes, depois)
        self.assertEqual(codigo, 1)
        self.assertIn("ChuvaNoite · pico de memória Unity (MiB): +29.50%", texto)
        for r in depois[1][2::3]:
            r["medicao"]["memoriaUnityPicoMiB"] = 70
        depois[1][2]["medicao"].update(amostrasDrawCalls=0, drawCallsPorQuadro=-1)
        codigo, texto = laudo.apurar_metas(antes, depois)
        self.assertEqual(codigo, 3)
        self.assertIn("(19/20 pares), alvo 40%: inconclusiva", texto)
        for r in depois[1][2::3]:
            r["medicao"].update(amostrasDrawCalls=0, drawCallsPorQuadro=-1)
        self.assertIn("N/D (0/20 pares)", laudo.apurar_metas(antes, depois)[1])
        depois[1][0]["medicao"]["buildGuid"] = antes[1][0]["medicao"]["buildGuid"]
        with self.assertRaisesRegex(ValueError, "builds distintos"):
            laudo.apurar_metas(antes, depois)

    def test_metas_exigem_qualidade_observada_nao_inferior(self):
        a, b = coleta(20), dict(coleta(20), ensaio="2"*32, revisao="b"*40)
        apos = [janela(i, b) for i in range(60)]
        antes = [janela(i, a) for i in range(60)]
        for base, rs in ((True, antes), (False, apos)):
            for r in rs:
                r["medicao"].update(amostrasDrawCalls=r["medicao"]["amostras"],
                                    drawCallsPorQuadro=100 if base else 50,
                                    memoriaUnityPicoMiB=100 if base else 60,
                                    escalaMin=70 if base else 75)
        codigo, texto = laudo.apurar_metas((a, antes), (b, apos))
        self.assertEqual(codigo, 0)
        self.assertEqual(texto.count("meta atendida"), 6)
        self.assertIn("não comprova imagens equivalentes", texto)

        for campo, valor in (("escala", 60), ("pressaoGrafica", 1), ("pressaoMundo", 1), ("poucaMemoria", True)):
            with self.subTest(campo=campo):
                adaptado = copy.deepcopy(apos)
                adaptado[0]["medicao"]["trechos"][7]["fim"][campo] = valor
                estado, texto = laudo.apurar_metas((a, antes), (b, adaptado))
                self.assertEqual(estado, 1)
                self.assertIn("não atende: qualidade observada inferior ou contenção maior", texto)
                self.assertIn("+50.00%", texto)  # Métrica bruta permanece disponível.
        for reduzir in (False, True):
            adaptado = copy.deepcopy(apos)
            adaptado[0]["medicao"]["trechos"][7]["fim"].pop("pressaoGrafica")
            if reduzir:
                adaptado[0]["medicao"]["escalaMin"] = 40
            estado, texto = laudo.apurar_metas((a, antes), (b, adaptado))
            self.assertEqual(estado, 1 if reduzir else 3)
            self.assertIn("1 par(es) com escala menor" if reduzir else "1 sem evidência completa", texto)
            self.assertIn("+50.00%", texto)
        apos[0]["medicao"]["escalaSolicitada"] = 70
        with self.assertRaisesRegex(ValueError, "mudou o perfil: escalaSolicitada"):
            laudo.apurar_metas((a, antes), (b, apos))

    def test_escopo_da_rota(self):
        c = coleta(20)
        for i, k, v in [(0, "quadrosComObstaculo", 1), (0, "falhasTermicas", 2),
                        (1, "quadrosComReacao", 0), (1, "quadrosEmCombate", 10),
                        (2, "velocidadeAlvo", 9), (2, "leiturasTermicas", 0)]:
            r = janela(i, c)
            r["percurso"][k] = v
            with self.subTest(i=i,k=k), self.assertRaises(ValueError):
                laudo.conferir_janela(r, c, i, 35*i)
        for i, k, v in [(0, "velocidadeMps", 0), (1, "modeloVeiculo", 0), (2, "chuva", 0),
                        (2, "noite", .5), (2, "procurado", 1), (2, "posicao", dict(x=0, y=0, z=0))]:
            r = janela(i, c)
            r["medicao"]["trechos"][8]["fim"][k] = v
            with self.subTest(i=i,k=k), self.assertRaises(ValueError):
                laudo.conferir_janela(r, c, i, 35*i)

    def test_cadencia_confere_com_painel_e_limite(self):
        c = coleta()
        for pedido, hz, alvo in ((60, 90, 45), (90, 120, 60), (45, 60, 30), (60, 144, 48),
                                 (60, 60.01, 60), (60, 59.94, 60), (-1, 120, 30), (60, 85, 43)):
            with self.subTest(pedido=pedido, hz=hz):
                r = janela(0, c, alvo)
                r["percurso"].update(fpsPedido=pedido, telaHz=hz)
                r["medicao"]["alvoFps"] = alvo
                self.assertEqual(laudo.conferir_janela(r, c, 0, 0), 35)
        r = janela(0, c)
        r["percurso"]["telaHz"] = 90
        with self.assertRaisesRegex(ValueError, "esperado 45 FPS"):
            laudo.conferir_janela(r, c, 0, 0)
        for hz in (0, float("inf"), float("nan"), 1001, True):
            with self.subTest(hz=hz), self.assertRaises(ValueError):
                laudo.cadencia_efetiva(60, hz)

    def test_nao_certifica_telemetria_contraditoria(self):
        c = coleta()
        for secao, k, v in (("percurso", "cargaInicio", .1), ("medicao", "memoriaUnityPicoMiB", 61),
                            ("medicao", "memoriaUnityFimMiB", -1), ("medicao", "fpsPior01", 61),
                            ("medicao", "fpsPior1", 0), ("medicao", "fpsPior1", 65)):
            r = janela(0, c)
            r[secao][k] = v
            with self.subTest(k=k), self.assertRaises(ValueError):
                laudo.conferir_janela(r, c, 0, 0)
        rs = [janela(i, c, 30) for i in range(3)]
        for i, r in enumerate(rs):
            r["medicao"].update(memoriaUnityInicioMiB=0, memoriaUnityFimMiB=0, memoriaUnityPicoMiB=0)
            laudo.conferir_janela(r, c, i, i * 35)
        codigo, texto = laudo.relatar((c, rs))
        self.assertEqual(codigo, 1)
        self.assertIn("0,1% low mínimo N/D", texto)
        self.assertIn("pico Unity N/D", texto)
        self.assertIn("alvo efetivo 60 FPS", texto)

    def test_trava_longa_e_falha_de_desempenho_nao_dados_invalidos(self):
        with tempfile.TemporaryDirectory() as d:
            a, b = Path(d) / "a", Path(d) / "b"
            antes, depois = coleta(), dict(coleta(), ensaio="2"*32, revisao="b"*40)
            gravar(a, antes)
            gravar(b, depois)
            for i, inicio in ((0, 7), (1, 28)):
                r = janela(i, depois)
                m = congelar(r["medicao"], inicio, 2)
                if i == 1:
                    r["percurso"]["quadrosEmCombate"] = m["amostras"]
                (b/"janelas"/f"{i:03}.json").write_text(json.dumps(r), encoding="utf-8")
            rodada = laudo.carregar(b)
            codigo, texto = laudo.relatar(rodada)
            self.assertEqual(codigo, 1)
            self.assertIn("Meta de 60 FPS reprovada em 2 janela(s): 000, 001", texto)
            self.assertEqual(texto.count("Segundos sem novo quadro, cobertos por travamento: 1."), 2)
            saida = io.StringIO()
            with patch("sys.argv", ["laudo", str(a), str(b)]), contextlib.redirect_stdout(saida):
                self.assertEqual(laudo.main(), 1)
            self.assertIn("A/B inconclusivo: par 000", saida.getvalue())

    def test_travamento_retarda_percurso_mas_preserva_frametime(self):
        def mover(r, primeiro, perda, eixo="z"):
            m = r["medicao"]
            for t in m["trechos"][primeiro:]:
                if t["medicao"]["amostras"]:
                    t["fim"]["posicao"][eixo] -= perda
            m["fim"] = m["trechos"][-1]["fim"]["posicao"].copy()

        antes, depois = coleta(), dict(coleta(), ensaio="2"*32, revisao="b"*40)
        with tempfile.TemporaryDirectory() as d:
            a, b = Path(d) / "a", Path(d) / "b"
            gravar(a, antes)
            gravar(b, depois)
            for i in (0, 2):  # ambas as rotas ao volante
                velocidade = laudo.ROTAS[i][3]
                perda = velocidade * (2 - laudo.PASSO_MAXIMO_DO_CARRO_MS / 1000)
                r = janela(i, depois)
                congelar(r["medicao"], 7, 2)
                mover(r, 7, perda)
                r["medicao"]["distanciaAmostrada"] -= perda
                with self.assertRaisesRegex(laudo.TrechoNaoObservado, "longitudinal"):
                    laudo.conferir_janela(r, depois, i, 35*i)
                (b/"janelas"/f"{i:03}.json").write_text(json.dumps(r), encoding="utf-8")

                casos = (
                    ("antes", True, 6, perda, "z"),
                    ("sem trava", False, 7, perda, "z"),
                    ("lateral", True, 7, 4, "x"),
                    ("outro andar", True, 7, 2, "y"),
                    ("adiantado", True, 7, -4, "z"),
                    ("atraso excessivo", True, 7, 60, "z"),
                )
                for nome, travar, primeiro, distancia, eixo in casos:
                    with self.subTest(rota=i, caso=nome):
                        ruim = janela(i, depois)
                        if travar:
                            congelar(ruim["medicao"], 7, 2)
                        mover(ruim, primeiro, distancia, eixo)
                        with self.assertRaisesRegex(ValueError, "fora da rota"):
                            laudo.conferir_janela(ruim, depois, i, 35*i, retornar_desvio=True)

            # A anotação do laudo vem do leitor, não dos dados de entrada.
            outra = janela(1, depois)
            outra["_desvio_por_atraso"] = "campo não confiável"
            (b/"janelas/001.json").write_text(json.dumps(outra), encoding="utf-8")
            resultado = laudo.carregar(b)
            self.assertIsNone(resultado[1][1]["_desvio_por_atraso"])
            self.assertEqual(laudo.relatar(resultado)[0], 1)
            with self.assertRaisesRegex(laudo.TrechoNaoObservado, "longitudinal"):
                laudo.apurar_metas(laudo.carregar(a), resultado)
            saida = io.StringIO()
            with patch("sys.argv", ["laudo", str(a), str(b)]), contextlib.redirect_stdout(saida):
                self.assertEqual(laudo.main(), 1)
            self.assertEqual(saida.getvalue().count("maior quadro 2000.000 ms"), 2)
            self.assertIn("P95/P99 máximos", saida.getvalue())
            self.assertIn("A/B inconclusivo: par 000", saida.getvalue())
            self.assertNotIn("meta atendida", saida.getvalue())

    def test_nao_arredonda_para_sessenta(self):
        m = janela(0, coleta())["medicao"]
        self.assertTrue(laudo.passa(m))
        for k, v in dict(alvoFps=45, fpsMedio=59.99999, p95Ms=16.67, p99Ms=33.34).items():
            with self.subTest(k=k):
                self.assertFalse(laudo.passa(dict(m, **{k:v})))
        m["atrasos"]["acima50ms"] = 1
        self.assertFalse(laudo.passa(m))

    def test_entrada_adb_isolada(self):
        for valor in ["", SHA + "1", "../" + SHA, "com.costalivre2.game", SHA.upper()]:
            with self.subTest(valor=valor), self.assertRaises(ValueError):
                android.pacote(valor)
        with tempfile.TemporaryDirectory() as d, patch("android.executar") as execucao, \
             patch("android.time.sleep"), patch("builtins.print"):
            execucao.side_effect = ["serial-ficticio", "", "0", "package:qa.apk", "", "ok", "completo", ""]
            saida = android.capturar(SHA, 1, Path(d))
            meta = (saida/"coleta.json").read_text(encoding="utf-8")
            self.assertNotIn("serial-ficticio", meta)
            chamadas = [a.args for a in execucao.call_args_list]
            self.assertEqual(sum("start" in a for a in chamadas), 1)
            self.assertIn(android.pacote(SHA), chamadas[5])
            self.assertIn(saida.name, chamadas[5])
            self.assertIn(saida.name, chamadas[-1][-2])
            for a in chamadas:
                self.assertFalse({"install", "root", "force-stop", "clear", "grant", "rm"}.intersection(a))

    def test_recusa_emulador_ou_processo_aberto(self):
        for respostas in [["serial", "1"], ["serial", "", "", "package:qa", "123"]]:
            with self.subTest(respostas=respostas), patch("android.executar", side_effect=respostas) as execucao:
                with self.assertRaises(ValueError):
                    android.capturar(SHA, 20, Path("."))
                self.assertFalse(any("start" in a.args for a in execucao.call_args_list))


if __name__ == "__main__":
    unittest.main()
