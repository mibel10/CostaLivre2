# Litoral novo e tamanho da instalação

## O que ver em jogo

- Na Rodovia Costeira, olhar para leste nos três pontos panorâmicos. No Morro da Maré, alcançar o último terraço pela rota já existente e caminhar até a Varanda da Quadra. Conferir os mosaicos de Santa Luz, o Café da Praça e o Mercado do Cais. [Mapa e teste](panoramas-e-ruas.md).
- Na Praia das Velas e na Ilha das Garças, comparar a transição entre água rasa e alto-mar, espuma junto à margem e o reflexo da lua a partir de dois ângulos. [Mar e roteiro](mar-do-litoral.md).
- No PC em Médio ou acima, confira um carro com acabamento Pérola de frente e de lado sob o sol. Compare ópticas, borrachas e cabine entre um popular e um executivo. Repita nas prévias e com P1 e P2. [Carros e roteiro](acabamento-dos-carros.md).
- Repetir em Super Batata e Médio, solo e tela dividida. Em rede, passar pela rodovia e pelos acessos existentes com anfitrião e cliente. O mapa não ganha gatilhos de campanha ou estado a replicar por causa da decoração.

## Tamanho, não FPS

- **Sem cópias reaproveitáveis entre HD e Ultra v1:** são 36 arquivos distintos, também distintos quando comparados por pixels, dimensão e função. Não se substitui mapa 4K por 2K para simular economia.
- **Recompressão estritamente sem perdas** no preparo normal de Windows e Linux. O instalador continua contendo os dois conjuntos; não há arquivo extra para o jogador baixar. A auditoria dos pacotes oficiais mediu 20.162.362 bytes de economia nos PNGs (HD: 5.148.990; Ultra: 15.013.372), preservando todos os pixels, canais, dimensões e interpretação de cor. Sem a ferramenta opcional, o instalador continua com os originais.
- **Mídia:** 145 dos 147 arquivos já usam Vorbis no importador; os dois loops de motor permanecem PCM para preservar os samples do ciclo e o comportamento de pitch. Não há vídeo de origem rastreado. [Auditoria](../Tools/QA/Midia/README.md). Não houve nova codificação da mídia.
- **Higiene:** retira resíduos conhecidos de depuração/autoria apenas da cópia enviada, sem apagar a cena de exemplo ou os recursos usados pelo jogo. O relatório da build registra os bytes realmente retirados. [Validação](../Tools/QA/Pacotes/README.md).

A build #113 é a referência antiga, não contém este polimento. Para obter a diferença final, compare o inventário de cada instalação em Windows/Linux com o da #113. Separe o tamanho comprimido do tamanho dos arquivos instalados e confira a arte no Player antes de concluir ganho visual ou desempenho.
