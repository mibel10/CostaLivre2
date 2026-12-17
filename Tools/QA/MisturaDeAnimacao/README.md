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

## Validade das trilhas e pesos residuais

```sh
python3 -B "Tools/QA/MisturaDeAnimacao/validar.py" --trilhas
```

Use .NET 8 e histórico Git com `f0eaa25` ou indique uma revisão imediatamente
anterior ao ajuste com `--base SHA`. A bancada compara os dois laços reais
sem normalizar diferenças. Também testa marcha livre, mistura interrompida,
primeira publicação, salto ausente, reaproveitamento do personagem, trilha
invalidada na montagem do rolamento e saída de uma marcha com peso de 0,0000001.
A última ainda deve ser amostrada até a contribuição chegar a zero.

Em 120 mil quadros de bancada, com as mesmas fases, tempos e pesos, as
consultas de validade dos clipes passaram de 317.359 a 175.089 e as escritas
no mixer principal (incluindo reinícios) de 104.374 a 57.933. Em seis mil
quadros adicionais de repouso estabilizado, as consultas passaram de 12 mil
a seis mil, sem escritas de peso em nenhuma das duas versões. São chamadas
contadas em dublês .NET, não tempos do Unity Player.

## Equivalência histórica do cache

```sh
python3 -B "Tools/QA/MisturaDeAnimacao/validar.py"
```

Use .NET 8 e um clone que contenha `670a1d3` e `f0eaa25`. A bancada usa o
trecho real de amostragem antes/depois, com clipes e Playables controlados.
Para comparar exclusivamente o cache de pesos e durações, as marchas da
comparação histórica recebem tempo ou distância explícitos. A marcha livre,
cuja fase foi corrigida, é verificada pela regressão de contato acima.
A entrada do rolamento da base histórica é igualada aos 29 ms atuais para
isolar o cache. Os auxiliares usados são os atuais nos dois lados. A pose
do rolamento mudou após a avaliação do grafo e está fora do laço; o script
confere que esse trecho continua idêntico a `f0eaa25`.

Exercita trilha ausente, marcha, pausa de relógio, troca rápida/snap, entrada e
saída de rolagem e reaproveitamento do personagem. Compara pesos, tempos,
fases e número de amostras do clipe a cada quadro, não o custo do Unity.

Em 120 mil quadros de bancada as saídas coincidiram: as chamadas de escrita
do peso passaram de 495.326 a 57.933, e as leituras da duração do clipe na
amostra de 137.381 a zero. Em seis mil quadros de idle com mistura já
assentada foram 30 mil escritas a zero. A troca mantém a avaliação do grafo
em cada amostra e não altera frequência, modelos, qualidade ou camadas de pose.
Ainda é necessário comparar imagem e FPS no Player, nas mesmas condições.
