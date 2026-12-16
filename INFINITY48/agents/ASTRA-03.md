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
