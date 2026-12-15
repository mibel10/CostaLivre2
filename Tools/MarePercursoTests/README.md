# O Preço da Liberdade · runner solo sem Unity

No diretório do repositório, com SDK .NET 8:
```sh
dotnet run --project "Tools/MarePercursoTests"
```

O diretório histórico foi preservado. A suíte roda a campanha carregada por `CostaCampaign.Load`, não Maré de Virada. Liga diretamente o runner, as regras da escolta, as escolhas, a captura/restauração de checkpoints, o ledger e o arquivo transacional de duas gerações. **Não injeta provas de conclusão.** Cada rota usa um diretório temporário compartilhado pelo lote e um arquivo próprio. A limpeza ocorre no fim, inclusive após falhas. Nenhum save real é lido.

- As cinco decisões binárias geram 32 percursos, com passos de relógio de 15, 30, 45, 60 ou 120 Hz, alternando idioma e sinalizador mobile. O primeiro desfecho permitido de cada percurso deve, em conjunto, atingir os três finais. O ensaio irmão `MareDeViradaSmokeTests` conta todas as opções finais possíveis e verifica replays.
- O runner só pode conceder a prova na decisão final de cada capítulo. A suíte revê o objetivo, a presença do alerta durante a fuga, o requisito de sair do carro e as etapas condicionais. Simula alvos distintos, dano repetido e portões cruzados entre quadros. Testa timeout e reinício, o mensageiro, ambas as entradas da marina e o hotel.
- Nas três escoltas, tenta pular o embarque, bloqueia portas, afasta o veículo, cancela, deixa o prazo expirar e obstrui a saída durante o desembarque. Confere marcador, relógio e ausência de crédito de táxi fora do serviço.
- Usa `TrySaveStage` e `RestoreAutoCheckpoint` nos encerramentos e em pontos intermediários seguros. Verifica o bloqueio sem chão e com vizinhança obstruída, a posição e o veículo. A primeira gravação de **cada** decisão é recusada no callback de escrita do ledger. Reabre o arquivo, repete com sucesso e descarta nova solicitação com a mesma prova. Confere o saldo e o histórico depois de reabrir.

**Limites:** não é uma partida na Unity. `MotorSimulado.cs` e `MundoSimulado.cs` oferecem piso plano, estados de trânsito e de bloqueio injetados, posições fornecidas ao runner, tempo controlado, apresentação simplificada e System.Text.Json no lugar de JsonUtility. O teste não mede FPS, colisões no mapa real, navegação do comboio, caminho dos veículos, áudio, animações, entrada de controles físicos, salvamento na Unity nem o protocolo online. Para esta última parte, ver `Tools/SessionIntegrationTests`.
