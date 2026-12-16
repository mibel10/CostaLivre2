# Costa Livre 2 — otimização sem corte visual

Referência: `670a1d3` (Dia 7). O que está abaixo foi medido em ensaios
isolados, não em um Player Unity. Não use números de operação de um sistema
como FPS, porcentagem total de CPU, memória total ou VRAM.

## Regras de aceite

- Mesmos presets, resolução, LOD, sombras, texturas, cena, assets e efeitos,
  exceto mudança interna de shader/pass cuja equivalência possa ser demonstrada.
- Mesma simulação/contatos, frequência, ordem da rede e protocolo.
- A/B com entradas idênticas, saída verificada e métricas do trabalho evitado.
  Se o sinal de tempo for ruidoso, prefira contagens, bytes e tamanho de estruturas.
- Rota e condição idênticas no Player ainda são obrigatórias para atestar ganho
  de FPS e equivalência visual prática. Não inventar capturas desse candidato.

## Medições iniciais de bancada

| Trecho | Antes | Depois | O que foi conferido |
|---|---:|---:|---|
| Escritas de peso de animação, 120 mil quadros | 495.326 | 107.394 | Mesmas fases, pesos, tempos e amostras do clipe |
| Escritas em idle estável, 6 mil quadros | 30.000 | 0 | Mesmo relógio e mesmas atualizações de trilha |
| Leituras da duração do clipe na amostra | 140.612 | 0 | Clipes importados, duração reaproveitada por catálogo |
| Fila de lotes urbanos, 23.832 peças sintéticas | 5.077.360 B | 2.133.816 B | Matrizes, ordem e partes de 24/96 idênticas em bancada |
| Atlas touch, 10 mil chamadas aquecidas | 2.880.000 B | 0 B | 344.064 pixels equivalentes de 21 ícones |
| Minimapa, preparação da textura | cópia RGBA intermediária | 3.523.968 B a menos por preparação | 880.896 pixels por mapa de ensaio; 3 plantas em bancada |
| Mochila cheia, 10 mil desenhos aquecidos | 14.080.000 B | 0 B no recorte | Texto e ações iguais, inclui avaliação PT/EN e venda |
| Índice de streaming exterior, 4.096 lotes | 353.712 B alocados / ~203.768 B retidos | 140.792 B / ~134.015 B | Mesmas janelas, saídas e ordem; RAM gerenciada do índice, não do jogo |
| Planejamento exterior, 500 chamadas, mediana de 7 lotes | 34,83 ms | 29,90 ms | .NET, não inclui render, disco ou movimento |
| Busca de rotas, 16 mil chamadas, mediana de 11 pares | 99,339 ms | 5,927 ms | Mesmos caminhos/interdições; inclui mapa real e casos sintéticos |
| Snapshots, 8.192 quadros depois do aquecimento | 123.862.016 B alocados | 0 B no recorte | Bytes idênticos, duas reservas por conexão limitadas a 32.772 B cada |
| Rotação das rodas, 100 mil atualizações | 1.999.991 conversões Euler | 500.000 | Mesmas consultas de piso e saídas de pose em bancada |
| Profundidade no Composite URP DXIL, blur + bruma | 11 cargas de textura compiladas | 10 | A mesma amostra central; nenhuma amostra vizinha removida |

A base e os candidatos foram testados nesta nuvem Linux com referências C#
do jogo, .NET 8 e DXC/URP. As políticas gráficas, mapas, malhas, clipes, texturas,
dependências e ProjectSettings não foram trocados. Mudanças internas em passes
mantêm inputs e operações visuais; a validação de pixels no Player segue
necessária. Nenhum APK/EXE, Action ou publicação de versão faz parte desta rodada.

A ferramenta opcional de comparação de capturas é
[`validar_frames.py`](../../Tools/PerformanceSmokeTests/validar_frames.py).
Os testes de PNG usam quadros sintéticos; não são capturas da Unity.

## Segunda rodada: disco, câmera, áudio e cenas

| Trecho | Antes | Depois | Limite |
|---|---:|---:|---|
| Gravação transacional de save de 256 KiB | 277.220 B alocados por operação | 6.728 B | .NET em tmpfs; 961 pares de slots e 28 tamanhos, bytes em disco iguais. Não mede HDD. |
| Abertura de save de 256 KiB, slot .1 mais novo | 1.060.247 B alocados por operação | 263.560 B | Mesmo fallback, SHA e conteúdo; tempos de leitura oscilaram. |
| Consultas de câmera em uma janela de 36 mil quadros | 295.395 leituras | 127.336 | Poses, foco, AA, histórico, cortes e raycasts iguais com dublês. |
| Pilha URP na mesma janela | 32.400 consultas | 13.104 | Exatamente o mesmo resultado de estabilização em bancada. |
| Acompanhamento da câmera viária, 48 mil quadros | 84.563 leituras de Euler | 48.000 | Mesmos cortes, poses e 104.460 consultas físicas com contatos injetados. |
| Movimento de portas/elevadores, 12 mil quadros | 886.117 chamadas | 296.195 | 11 prédios, iguais poses, áudio, indicadores e sincronização em bancada. |
| Descarte de prévias, 512 liberações | 274.432 B temporários | 0 B no trecho aquecido | Mesmas raízes e malhas exclusivas liberadas, sem destruir malhas compartilhadas. |
| Atualizações de capítulo no host, teste isolado após aquecimento | 2.752.512 B transitórios | 0 B no recorte | Dois jogadores; abertura, save e rede não fazem parte da medida. |

A busca de acabamento de piso também foi filtrada de forma conservadora,
mantendo ordem, empates, posição do contato e normal em 1.061.898 comparações
de bancada. Não alteramos clipes, volume, luzes ou frequência da simulação.

## Terceira rodada: eliminar trabalho repetido no mesmo quadro

| Trecho | Antes | Depois | Comparação |
|---|---:|---:|---|
| Parkour, leituras de colisor no ensaio | 1.131 | 434 | Mesmas 232 consultas físicas e respostas com contatos injetados |
| Pedestres, validação de 32 IDs | 327,03 ns por lote | 157,39 ns por lote | 274.434 retornos conferidos; 0 B de alocação nos dois lados |
| Luz estável de estabelecimento, 600 quadros | 3.600 escritas | 6 escritas | Mesmas luzes, ordem e exposição na bancada |
| Snapshots da campanha sem guardas | 136 B por cópia | 112 B por cópia | Mesmo conteúdo; guardas preenchidos continuam com cópias isoladas |
| UDP loopback, 4.096 datagramas | 2.039.808 B alocados | 589.824 B | Mesmo isolamento de peers, enquadramento e entrega nos casos exercitados |
| HUD de diagnóstico desativado/entre janelas, 120 mil quadros | 80.358 leituras inúteis da conexão | 0 | Contagem de amostras, diagnósticos e escala idênticos |
| Resumo da medição, 50 mil leituras aquecidas | 4.400.000 B | 0 B | Mesmo texto/cultura e mesmos campos exportados |
| Câmera ao exibir 15 jogadores remotos, 12 mil quadros | 1.077.720 leituras | 24.000 | Atualização e render de nomes mantêm amostras separadas |
| Navegação de 64 moradores, preparação | 67.608 B | 45.960 B | Área transitória por mundo; cada morador ainda possui seu caminho |
| Toques, 200 mil atualizações | 4.000.000 leituras de pressão | 2.000.000 | Mesmos estados e controles em cinco milhões de comparações |

Os testes de navegação mantiveram a assinatura dos argumentos e estados em
115.200 amostras; os eventos urbanos preservaram posição, estado, efeitos e
mudanças de luz em 200 mil passos de bancada. São verificações de equivalência
do código exercitado, não capturas nem medições de FPS no Unity.

## Quarta rodada: áudio, luz, patrulha e prévias

- **Áudio da frota:** leituras de ouvinte 402.478 → 153.897 em 144 mil quadros
  de bancada, com 8.548.594 campos/comandos iguais. Mesmas vozes, movimentos
  e buzinas. Na voz por proximidade, os updates 3D e estados foram mantidos;
  o PTT agora também exige nova pressão após desativar só seu componente,
  sem interferir na opção de microfone aberto.
- **Prévias e oficina:** 8.750 → 8 criações de materiais *do dublê* em
  10 mil trocas de aerofólio. Material de uma peça sobrevivente não é reutilizado.
  O catálogo de cores compartilhado preserva sua identidade. Não é
  medição de objetos nativos ou memória da Unity.
- **Luz de rua, lojas e balizas:** mesmas seleções, histerese, sombras e
  emissão nas bancadas; 2.030.062 → 1.063.476 raízes de distância no ensaio
  dos postes e 384.032 → 80.064 chamadas SetActive no ensaio das balizas.
- **Polícia e bairros:** no recorte de patrulha, 2.494.797 → 782.283 leituras
  instrumentadas de transformações em 30 mil passos, mesmos contatos. A busca
  de região é preservada em disputas e evitada entre patrulhas que não a usam.
- **Vibração:** comandos iguais em 1.003.932 passos de bancada com tempo
  controlado, sem alterar gatilhos. Menos consultas idênticas ao relógio.

As verificações isoladas não substituem o teste de voz, vibração, imagem,
PhysX ou FPS no Player, em cada plataforma.

## Quinta rodada: HUD, carregamento, clima e som em quadros estáveis

| Trecho isolado | Antes | Depois | Equivalência verificada |
|---|---:|---:|---|
| Formatação de seis linhas do chat, 10 mil redesenhos | 6.240.000 B | 0 B | Texto e recorte equivalentes; fade, entrada e histórico não foram alterados |
| Tela de carregamento, 10 mil chamadas de ensaio | 2.358.400 B | 11.664 B | 312.630 comandos iguais; a carga e as transições continuaram |
| Legenda de um cartão já aquecido, 10 mil repetições | 1.600.000 B | 0 B | 770.370 amostras de texto/caixa/ordem comparadas em PT/EN |
| Prova solo inativa, 60 mil leituras | 5.280.000 B | 0 B | Mesmos campos da vista, cronômetro e ações |
| Chuva, leituras de tela no ensaio | 133.140 | 15.568 | Mesmos 58.786 desenhos e 11.181 raycasts; duas câmeras em cada quadro |
| Áudio espacial, distâncias em 12 mil quadros de carga móvel | 400.769 | 86.351 | Mesma seleção de vozes, ordem, volumes e consultas físicas em bancada |
| Adereços, raízes no ensaio de 60 mil quadros | 601.923 | 45.217 | Mesma pose e mesmos 601.923 comandos de rotação, inclusive com deriva do pai |

Os números descrevem trechos específicos. Não são somáveis e não representam
a RAM, uso de CPU ou FPS de uma cena inteira. Trilha, efeitos, minijogos,
dano, atividades secundárias e futebol passaram por comparação isolada.
Preferimos não aplicar ideias sem prova: reaproveitar a leitura de uma pose
no figurino poderia mudar a manga, e otimizar um navegador antigo sem
referências não melhoraria o caminho ativo da interface.

**Organização:** 60 assistentes Astra 6.3 no esforço Persistente, em rodadas
de até seis ao mesmo tempo. Parte deles fez revisão independente ou eliminou
propostas de risco, sem precisar modificar o jogo.

**Aceite no Player:** manter preset, escala, API, plataforma, hardware,
temperatura, configuração da câmera, relógio, save e percurso idênticos.
Comparar três pares A/B e B/A, FPS médio e percentis, CPU/GPU frametime,
RAM/VRAM e passos de coleta de lixo. Usar a captura PNG em uma prova separada
para não afetar frametime. A meta de 60 FPS no Android continua sendo uma meta.

Na revisão final, o jogo voltou a medir a exposição se o histórico da pausa
perdeu a textura e passou a atualizar o cabeçalho do futebol ao trocar idioma.
São correções defensivas, não ganhos de FPS medidos.
