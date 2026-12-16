# Desempenho

Meta: 60 FPS sustentados no Android em aparelho compatível, orçamento de 16,67 ms. Sem medição deste ciclo. Para comparar, use mesma rota, versão de conteúdo, preset e dispositivo, com aquecimento e duração iguais. Separe percentis e consumo de métricas de bancada; sem inferir ganho em jogo.

- Cadência 90 Hz/limite 60: bancada simulando 450 quadros observou pressão indevida de NPCs/tráfego passar de 1 para 0. Sobrecarga verdadeira ainda aciona a pressão. Nenhum FPS ou consumo em Android confirmado.

- 120 janelas alternando 30/60 no benchmark com relógio e APIs simuladas: 16.166.280 → 564.056 bytes alocados acumulados. Não é pico de RAM, ganho de FPS ou medição em celular.
