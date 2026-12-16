# Astra 03 · Performance Android

- Estado no início: em execução, GPT-6.3 Astra / Persistente.
- Em execução: Identificar gargalo Android mensurável; preservar preset padrão.
- Concluído: nada verificado.
- Pendente: Performance Android e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: confirmar ambiente e evitar sobreposição de arquivos.
- Próxima ação: Identificar gargalo Android mensurável; preservar preset padrão.

## Triagem inicial

Investigar buffer por janela de benchmark (32.768 floats) e cadência Android 90 Hz limitada a 60 que entrega 45 sem a política de densidade saber. Sem dispositivo ou FPS medido.

Lote 1 publicado em `1c9eaa28796fb1cf41e817da25e60da4b7f7cd53`: `Assets/HarborPrototype/CostaPressaoDeQuadro.cs`, `Assets/HarborPrototype/HarborGraphics.cs`, `Tools/PerformanceSmokeTests/PerformanceSmokeTests.csproj`, `Tools/PerformanceSmokeTests/PressaoMobile.cs`, `Tools/PerformanceSmokeTests/Program.cs`. 275.310 verificações, sem dispositivo. Próximo: reduzir memória das janelas de benchmark sem mudar amostras.

Lote 2 `410a6e40681e14049c0b56f166b8f9384f241b19`: `Assets/HarborPrototype/CostaBenchmark.cs`, `Assets/HarborPrototype/HarborRunPercurso.cs`, `Tools/PerformanceSmokeTests/AmbienteDeMedicao.cs`, `Tools/PerformanceSmokeTests/PerformanceSmokeTests.csproj`, `Tools/PerformanceSmokeTests/PressaoMobile.cs`, `Tools/PerformanceSmokeTests/Program.cs`, `Tools/PerformanceSmokeTests/SerieAndroid.cs`. 276.680 verificações; próxima ação: validar exportação/entrada da medição.

Lotes 3 `efe10aadc7a7a1d95305c47b29067293664ef32a` (`Tools/PerformanceSmokeTests/README.md`, `Tools/PerformanceSmokeTests/relatorio_android.py`, `Tools/PerformanceSmokeTests/test_android.py`) e 4 `ae3050db1c98fae23fd5e12e5dfa13b47195d2de` (`Assets/HarborPrototype/CostaAdaptiveBudget.cs`, `Assets/HarborPrototype/HarborGraphics.cs`, `Tools/PerformanceSmokeTests/ControleAdaptativo.cs`, `Tools/PerformanceSmokeTests/PerformanceSmokeTests.csproj`, `Tools/PerformanceSmokeTests/Program.cs`) integrados. Frente encerrou rodada. Medição real Android pendente.

Correção CI `b2f5e54c977bdb8676885086b5815ce8e5bce19e` em `.github/scripts/android-gradle-preflight.sh`, `.github/scripts/build-diagnostics.py`, `.github/scripts/test_android_gradle_preflight.py`, `.github/workflows/build.yml`. Android #65 run 49717749726; a Unity 6000.3.29f1 / Gradle 9.3.1 / AGP 9.1.1 não foram trocados. Permanece dependente de egress Maven real.

#65 falhou no preflight com 429 do Maven Central em dois ensaios; retomada para validar que o plugin AGP aponta à fonte oficial Google Maven. Não mudar versões, não usar mirror externo ou repetir build sem correção.

Lote build `c8352fbf9eaa264c34cb416092133edd6fcb820e`, 13 testes, AGP oficial no Google Maven tanto no preflight quanto no Gradle da Unity. Android #66 run 49719299830. Persistência de 429 deve ser respeitada, sem espelhos.

dfe8e7859de7dd7398136e0d909a41ce295ce425 e 0cd24983b4a6806cdb54e876e0668a818463284a: análise A/B aceita execução íntegra com travamento documentado como reprovação, nunca inventa amostras. Detector de escala/pressão impede que queda de qualidade seja contada como otimização. Python 24 e bancada 278.834.