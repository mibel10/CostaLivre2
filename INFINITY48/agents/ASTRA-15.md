# Astra 15 · Engenharia de áudio

- Estado no início: na fila; ainda não iniciado.
- Em execução: nenhuma tarefa atribuída nesta onda
- Concluído: nada verificado.
- Pendente: Engenharia de áudio e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: aguardar vaga e consultar fila de integração.
- Próxima ação: selecionar escopo verificável ao assumir a frente

Iniciado em GPT-6.3 Astra / Persistente. Procura regressão em áudio veicular/ambiente e UI, sem trocar músicas nem acrescentar assets externos. Nenhum teste confirmado ainda.

Lote 1 `8b3ecd387ca564ce8c13695cb2c047e0e92f0bd2` (`Assets/HarborPrototype/CostaAudioDirector.cs`, `Assets/HarborPrototype/CostaAudioVariation.cs`, `Tools/QA/Audio/Audio.csproj`, `Tools/QA/Audio/Program.cs`, `Tools/QA/Audio/UnityAudio.cs`) e lote 2 `63180b52148e7350b9b3fe094df62f0c1db418a5` (`Assets/HarborPrototype/CostaFootstepBank.cs`, `Tools/QA/Audio/Audio.csproj`, `Tools/QA/Audio/Program.cs`, `Tools/QA/Audio/UnityAudio.cs`). 18/18 em dublê de áudio. Lote 3 em revisão; sem modificação de músicas.

Lotes 3 `6ea61b14905fde582afd68da878376ddc5201ab4` e 4 `0adafff25eb04620c6e9da28f138693bf7312ca6` integrados. Sem troca de músicas. Encerrou primeira rodada. Próximo: mixagem no Player e configuração de volume canal a canal.

Rodada 15.05–08 integrada: 61d726d9ffe8e328909955e52cf7cb81a302f876, 7a181ab60e9fb8d1f3e8ec74c6b15a0f5717d762, 652b9953b951fbe2e3c9291bd5b3b8afac65d45a, 45acf62230add181f72cd21c2962f32210e1d948. Camadas antigas desligadas nas transições; vento de sede atrasa início e retoma sem duplicar. Próximo: sirenes em pausa/foco e áudio real.
976b9c42437cad2ccc2c13b261409803db061b53 / 1111c710577ff9b3a0b23f5c3b4fd54fbeb33926: seleção e silenciamento de sirenes, teste de retorno após menu sem quadro; 8/8, pending DSP/Player. Mantém vozes/música e política de perseguição.