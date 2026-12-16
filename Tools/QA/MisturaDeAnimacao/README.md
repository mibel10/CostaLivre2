# Regressão do mixer de animação

```sh
python3 -B "Tools/QA/MisturaDeAnimacao/validar.py" --trocas
```

A prova acima funciona sem histórico Git. Executa o laço de amostragem atual
com dublês de Playables nos dois sentidos de caminhada ↔ corrida, com clipes
Walker e Reborn, em 15/30/45/60/90/120 Hz simulados. Confere contato, inversão
da marcha durante a mistura, recomeços após pausas de 24–131 ms com uma ou
duas trilhas ainda visíveis, repouso já completo, fase explícita, relógio por
distância e ausência de escritas redundantes. A verificação do pouso P2
também usa o relógio visual real, em 10–144 Hz com passos constantes ou
oscilantes: confere se o último quadro estendido segue para a mistura sem
ressurgir ao saltar de novo. A bancada não mede a posição dos ossos no
Unity Player.

## Equivalência histórica do cache

```sh
python3 -B "Tools/QA/MisturaDeAnimacao/validar.py"
```

Use .NET 8 e um clone que contenha o commit-base `670a1d3`. A bancada usa o
trecho real de amostragem antes/depois, com clipes e Playables controlados.
Para comparar exclusivamente o cache de pesos e durações, as marchas da
comparação histórica recebem tempo ou distância explícitos. A marcha livre,
cuja fase foi corrigida, é verificada pela regressão de contato acima.
Exercita trilha ausente, marcha, pausa de relógio, troca rápida/snap, entrada e
saída de rolagem e reaproveitamento do personagem. Compara pesos, tempos,
fases e número de amostras do clipe a cada quadro, não o custo do Unity.

Em 120 mil quadros de bancada as saídas coincidiram: as chamadas de escrita
do peso passaram de 495.326 a 107.394, e as leituras da duração do clipe na
amostra de 140.612 a zero. Em seis mil quadros de idle com mistura já
assentada foram 30 mil escritas a zero. A troca mantém a avaliação do grafo
em cada amostra e não altera frequência, modelos, qualidade ou camadas de pose.
Ainda é necessário comparar imagem e FPS no Player, nas mesmas condições.
