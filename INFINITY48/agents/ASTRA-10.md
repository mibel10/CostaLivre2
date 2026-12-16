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
