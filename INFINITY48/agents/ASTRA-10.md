# Astra 10 · Otimização de hardware

- Estado no início: na fila; ainda não iniciado.
- Em execução: nenhuma tarefa atribuída nesta onda
- Concluído: nada verificado.
- Pendente: Otimização de hardware e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: aguardar vaga e consultar fila de integração.
- Próxima ação: selecionar escopo verificável ao assumir a frente

Iniciado: avaliar eliminação de cópia TextAsset dos leitores CLM2/CLV1. Verificar tempo de vida e equivalência bit a bit. Nenhum patch integrado ainda.

Lote 1 `6ac811cca0e54b576d53cf9548307c139d2526ad`: `Assets/HarborPrototype/CostaFigurasReborn.cs`, `Assets/HarborPrototype/CostaLeitorDeMalhas.cs`, `Assets/HarborPrototype/CostaLeitorDeMalhas.cs.meta`, `Assets/HarborPrototype/CostaOrlaModels.cs`, `Assets/HarborPrototype/HarborBlockout.Atelie.cs`, `Tools/CatalogoSmokeTests/CatalogoSmokeTests.csproj`, `Tools/CatalogoSmokeTests/Program.cs`. A/B de catálogo e cinco perfis estáticos passaram. Próximo lote: escrita direta de pixels do pneu, somente com equivalência.

Lote 2 `20cd36616e87ff761417da68a187a496dad72651` em `CostaOrlaModels.Superficies.cs`. Resultado comparável com dublê de textura, sem GPU ou Player. Rodada finalizada.

Lote 3 `8d3da6dd6fcdc66e535d43debcaba5f0de5888c4` modifica apenas CostaExteriorStreaming.cs. Cache por identidade da câmera + bits da matriz; casos inválidos/reentrada cobertos. 173.577 verificações de quadras na integração, sem render nem FPS.

3bf6018433bf4c8fb0730ac4f93a77f250ddb3f2 + 43387d7f5533334c0a5bae38ab248b59f1c4f8db: cache apenas durante registro síncrono; 6.828 fontes A/B e runner reproduzível. Sem medição Unity.
4b8563fd027b95bbb43af548f0b2e6535ef77249: diminuir última expansão da lista temporária de NavMesh; mesmos 60.989 volumes/ordem e 2.126 fatias. Worker que piorou foi descartado.
20h45 BRT: revisão do prólogo `82f6905` encontrou referências retidas pelo registro de superfícies metálicas e de espelhos do carro emprestado, além de malhas avulsas no fallback. A correção libera apenas recursos do carro transitório, reaproveita o descarte das malhas de prévia e não altera o snapshot de dano. 1.000 ciclos do registro e cinco perfis C# passaram; sem profiling ou renderização no Player.
