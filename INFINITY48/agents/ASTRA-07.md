# Astra 07 · Destruição ambiental

- Estado no início: na fila; ainda não iniciado.
- Em execução: nenhuma tarefa atribuída nesta onda
- Concluído: nada verificado.
- Pendente: Destruição ambiental e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: aguardar vaga e consultar fila de integração.
- Próxima ação: selecionar escopo verificável ao assumir a frente

Iniciado por volta de 00h59, após rotação da 06. GPT-6.3 Astra / Persistente. Possui destruição cenográfica, pool/limpeza/restauração e teste; coordenar integração se tocar HarborRun. Nenhuma correção ou teste concluído ainda.

Lote 1 `c397c4d4d1fc5c0e22e722ffbad9bcd0576f89ab`: `Assets/HarborPrototype/CostaWorldDamage.cs`, `Tools/QA/DanoDoMundo/Motor.cs`, `Tools/QA/DanoDoMundo/Program.cs`. Cor/alpha e reset passaram na integração. Lote 2 aguarda validação integrada.

Lote 2 `7f790539924cbfd0cbaef43c4f60cfe14ea7d331` (`Assets/HarborPrototype/CostaWorldDamage.cs`, `Tools/QA/DanoDoMundo/Motor.cs`, `Tools/QA/DanoDoMundo/Program.cs`); lote 3 `6853a196b5eb8e7670c841084135ea22bbab5126` (`Assets/HarborPrototype/CostaWorldDamage.cs`, `Tools/QA/DanoDoMundo/Program.cs`). Bancada reproduz câmera do P2 e colisor sem Rigidbody; sem validação Unity. Onda fechada, próximo lote só após medição de quedas e orçamento sem redução da fidelidade padrão.

Rodada 2 publicada `cd75a1d7789c5c0e7ab77f8949d88cd5b332ada7`. Pool limita só reserva vazia, não quantidade de quedas ou efeitos. Resultado em bancada 34 mil→zero alocações de blocos após aquecimento, sem testar custo nativo. Rodada fechada.

`14d910a`: reset e fila sobrevivem a desmontagem, com índices idênticos. Engine/unload real pendente.