# Comparar engasgos no Android

Para repetir direção, combate e temporal à noite, veja [Percursos automáticos](#percursos-automáticos-apk-isolado-de-ensaio).
A opção manual do jogo usa o percurso **real** do jogador, sem mudar clima, polícia,
posição, tráfego, saves ou regras de rede. Não é um piloto automático. Os testes
.NET e Python desta pasta são isolados: não medem o FPS do Unity.

## Preparação de A e B

1. Use o mesmo celular, versão do Unity, API gráfica, resolução de tela, limite de
   FPS, preset, ajustes manuais e estado do FSR. Mantenha a mesma orientação,
   v-sync, modo de bateria, brilho, carga e temperatura inicial. Desative gravação
   da tela e notificações. Não desative as proteções térmicas do aparelho.
2. Os dois APKs devem ter a **mesma instrumentação v2**. Para medir somente as
   alterações desta rodada, A é a base com o commit do benchmark aplicado, B é a
   mesma versão com as otimizações. Se a referência exportar JSON antigo, não
   preencha campos ausentes à mão. Anote SHA, buildGuid, aparelho e condições de
   cada ensaio. Não compare Editor com APK, nem depuração com release.
3. No modo solo, use um save de teste. Escolha um percurso abaixo e treine uma vez.
   Aqueça o jogo igualmente nas duas versões. Para entrada a frio, reinicie a
   sessão fora do alcance do prédio. Não compare interior já carregado com
   primeira visita. Mantenha o mesmo veículo, câmera e horário do mundo.
4. Na pausa: **Opções → Gráficos → Diagnóstico → Medição · 30 s**. Retome o jogo.
   O relógio começa na volta à gameplay: mantenha a posição por 5 s, depois
   faça o percurso por 30 s. Use um cronômetro externo. Abra o menu após 36 s.
   Uma troca de sala, pausa, perda de foco, cutscene ou alteração de perfil
   durante a coleta pode interrompê-la: repita em vez de juntar sessões.
5. Na mesma tela, toque em **Exportar JSON**. A gravação local usa a subpasta
   `Benchmarks` de `Application.persistentDataPath`. No Android, após a tentativa
   de gravação, **Compartilhar** abre o seletor de aplicativos com o texto JSON.
   Salve o texto sem alterações. O relatório inclui hardware, horário UTC e
   posições no mapa. Compartilhe apenas com quem precisa desses dados.

## Percursos em Santa Luz

As coordenadas abaixo são referências de **X, Z do mundo do jogo**, não GPS real.
A posição registrada em cada trecho permite verificar a rota depois da partida.

| Cenário | Início e percurso nos 30 s gravados | Conferência |
|---|---|---|
| Bairro cheio | Em carro no cruzamento da avenida X=-30 com Z=29, siga para norte. Passe por Z=76 aos 10 s, Z=123 aos 20 s e chegue à entrada da rodovia Z=168 aos 30 s. | Mesmo horário e mesmo fluxo visual de tráfego. Confira os marcadores de reações e os trechos mais lentos; repita se houver uma colisão. |
| Chuva e perseguição | Comece com a mesma perseguição já ativa, no eixo da rodovia X=-30, Z=168. Siga no sentido de Calado City a cerca de 54 km/h, passando por Z≈318, 468 e 618 aos 10, 20 e 30 s. | Escolha chuva forte no relógio natural (pico entre 15,2 h e 17,2 h do jogo) e confirme no JSON. Se mudar o nível de procura, a rota, o veículo ou a chuva, não use como par. Para testar o começo da síntese, faça outra rodada desde tempo seco até a primeira chuva, sem misturar com chuva já ativa. |
| Hospital | A pé, parta de X=-11, Z=29. Siga pela rua até X=37 em cerca de 12 s e vire em direção à porta em Z=50. Cruze aos 17 s, passe pela recepção, saia aos 24 s e retorne a X=37, Z=29 aos 30 s. | Observe o pico na aproximação, a contagem de andares e a saída. Repita separadamente com reentrada, elevador e nos bancos. No teste de elevador verifique se chega ao andar correto mesmo com a segunda tela ativa. |

Se o cenário não estiver disponível, registre-o como pendente. A ocorrência
de tráfego, perseguição e chuva não é controlada pelo benchmark. A quantidade de
`reacoesAtivas` é a lista local de componentes de reação, não uma contagem de
veículos, NPCs visíveis ou jogadores. `andares` é a quantidade carregada na cidade,
não o número do andar do jogador. `modeloVeiculo=-1` significa ausência de veículo
rodoviário; `velocidadeMps` é sua velocidade em m/s, não a de quem está a pé.

## Diagnóstico de uma captura (Dia 22)

```sh
python3 -B "Tools/PerformanceSmokeTests/diagnostico.py" "captura.json"
```

O laudo mostra os piores trechos, posições amostradas e cobertura por métrica.
O campo opcional `perfilPorTrecho=1` mantém o formato 2 e adiciona somas e
contagens, sem preencher métricas indisponíveis com zero. Tempos de CPU/GPU
vêm de janelas atrasadas do Frame Timing Manager: servem para orientar a
investigação, não para identificar a causa de um quadro específico.

Em Development Build com Unity Profiler, reproduza o trajeto sem Deep
Profiling. Na linha do tempo de CPU, compare o quadro lento com os vizinhos:
`CL2.Gameplay.Update`, `CL2.Gameplay.LateUpdate`, `CL2.Mundo.Exterior`,
`CL2.Mundo.Observadores` e `CL2.Mundo.Moradores` ajudam a localizar custo
de scripts. Confira também trabalho fora destes marcadores, como carregamento,
GC e renderização. Compare FPS de produção apenas entre builds equivalentes.

## Comparação

Da raiz do repositório, usando Python 3.9+ sem dependências externas:

```sh
python3 "Tools/PerformanceSmokeTests/comparar.py" "bairro-A.json" "bairro-B.json"
```

A tabela dá valores absolutos e **B − A**. FPS e lows maiores são melhores;
para tempos de quadro, contagens de engasgos e memória, prefira valores menores.
Observe escala e FSR: a troca de qualidade automática pode esconder custos.
Analise uma rodada com escala/mundo fixos e outra com modo adaptativo. Alterne
A/B e B/A, execute pelo menos três pares válidos por cenário e compare medianas.
Se o aparelho aquecer muito, interrompa e espere esfriar. Compare também após
15, 30 e 60 minutos, com exposição térmica equivalente, separando cada duração.

A ferramenta rejeita perfis diferentes, medições incompletas e desvios de rota
(início/fim >5 m, posição intermediária >8 m, altura >1,5 m, distância total
diferindo em mais de 10% e 5 m). Em cada trecho exige o mesmo modelo, procura,
diferenças de velocidade ≤4 m/s, de chuva e noite ≤0,10 e de tempo ≤400 ms.
São tolerâncias de pareamento, não prova de condições idênticas. Verifique
manualmente eventos, câmera, quantidade de veículos, carga térmica e versão.

- `atrasos`: maior quadro e contagens cumulativas de quadros ≥2 orçamentos
  para o FPS alvo efetivo, ≥50 ms e ≥100 ms. `pico` é o contexto observado ao
  fim do maior quadro, não a prova de qual sistema causou o atraso.
- `trechos`: 30 intervalos. Cada quadro é contado no segundo em que começou.
  Um travamento longo pode deixar intervalos vazios. Só são aceitos se o
  fim do quadro anterior cobrir o intervalo inteiro. Não viram FPS zero nem
  posições inventadas. Sem ponto observado, o A/B não compara aquela rota.
  `fim.tempoMs` mede o instante de encerramento do trecho.
- Médias de CPU/GPU vêm de janelas disponíveis. Contadores ausentes usam -1
  e zero amostras. Lows usam a média do tempo dos piores 1% e 0,1% convertida
  em FPS; abaixo de 100 e 1.000 quadros, respectivamente, mostram N/D.
  Os tempos de trabalho da CPU/GPU dependem do
  [Frame Timing Manager](https://docs.unity3d.com/6000.3/Documentation/Manual/frame-timing-manager.html)
  e não são porcentagens de uso. Linux/OpenGL não fornece o tempo de GPU por
  esse caminho. No Android/OpenGL ES a própria coleta pode afetar o tempo da GPU;
  use a mesma instrumentação nos dois lados e não extrapole para outra API.
- A memória Unity é amostrada, não RSS do processo nem VRAM do aparelho.
  Separadamente, quando o Player recebe do SO o contador oficial
  [System Used Memory](https://docs.unity3d.com/6000.3/Documentation/Manual/ProfilerMemory.html),
  o JSON registra a primeira e a última leitura válidas e o maior **ponto
  observado**. Usa os pontos de 500 ms que já existiam e as duas extremidades
  da janela, até 61 leituras válidas. Sem histórico ou leitura por quadro,
  usando [CurrentValue e capacidade zero](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Unity.Profiling.ProfilerRecorder.CurrentValue.html).
  Se o contador voltar zero, não fornecer dados ou estiver ausente no JSON antigo,
  sai N/D. Não confunda com VRAM, capacidade física ou pico instantâneo entre amostras.
  A/B: compare no mesmo aparelho, SO, driver, build não-development, backend
  Mono/IL2CPP, API (ou camada Wine/Proton idêntica), v-sync e modo de tela. Esses
  detalhes devem constar da anotação local; a medição não identifica o Wine.
- Para atribuição de custos use outra execução de desenvolvimento com o Profiler:
  procure `Costa.City.Interior.Survey`, `Costa.City.Interior.Dress`,
  `Costa.City.Exterior.Create`, `Costa.City.Exterior.Evict` e
  `Costa.Traffic.FleetStep`. Não compare a sessão instrumentada com release.

## Séries de validação no fechamento da Fase 6

No Windows, Linux e Xbox use o mesmo diagnóstico de 30 s. Compare no mesmo
equipamento, backend, resolução, preset, modo de tela e carro. Faça um laudo
separado para cada rota e etapa de aquecimento (15, 30 e 60 min). Em Android,
use também o APK isolado com o piloto abaixo.

```sh
python3 -B "Tools/PerformanceSmokeTests/serie.py" \
  --par "A1.json" "B1.json" --par "A2.json" "B2.json" --par "A3.json" "B3.json"
```

Os argumentos são sempre **antes depois**, mesmo quando B foi jogado antes de
A. O laudo confere a ordem de execução pelo horário do JSON. Exige builds
identificadas, pelo menos três pares comparáveis, A/B e B/A, e não conta
captura repetida. Mostra mediana e faixa dos deltas por par; draw calls só
entram onde ambos os lados têm cobertura completa no par. Memória do
processo ausente aparece como N/D. Um par com travamento confirmado
permanece no laudo, mas não entra na mediana se faltar ponto de rota.
Código de saída: 0 = série comparável sem redução de qualidade observada
nos sinais amostrados; 1 = série com ressalvas (travamento sem trecho
comparável ou contenção maior em B); 2 = incompleta ou inválida. Mesmo
saída 0 não certifica ganho de FPS, estabilidade contínua ou equivalência
visual. O laudo não comprova quanto tempo o jogador ficou em sessão:
anote localmente início, pausas, temperatura e as marcas de aquecimento.

## Conferir que a aparência foi preservada

Se a mudança puder afetar a imagem, capture o mesmo quadro em A e B: mesmo
save de ensaio, câmera/viewport, pose, horário, clima, perfil gráfico, luzes,
resolução interna e histórico dos efeitos temporais. Use PNG RGB/RGBA de
8 bits, sem HDR convertido ou recodificação de rede social. Não compare
uma imagem gravada durante a coleta de FPS: a captura também custa recursos.

```sh
python3 "Tools/PerformanceSmokeTests/validar_frames.py" "quadro-A.png" "quadro-B.png"
```

Esse comparador opcional usa Pillow e só roda localmente. As métricas de FPS
acima continuam sem dependências. Dimensão ou espaço de cor diferentes
invalidam o par. Saída 0 significa pixels RGBA iguais nas duas capturas;
1 significa pixels diferentes e informa quantidade, área e erro por canal.
Eventos ou efeitos temporais dessincronizados também podem causar diferenças:
nesse caso use outra captura, sem chamar o resultado inconclusivo de perda
de qualidade. Uma imagem igual não certifica as demais cenas ou plataformas.

## Percursos automáticos: APK isolado de ensaio

Este caminho **não altera o botão de medição manual**. Usa `CostaBenchmark` v2 e
a mesma coleta em `LateUpdate`. O piloto só é compilado para o APK de ensaio
(`COSTA_ENSAIO_ANDROID`); não aparece no Android normal, no Editor ou no restante
das plataformas. Não há workflow, upload, instalação automática ou alteração
dos slots do pacote normal. O programa de ensaio ainda pode salvar dados no
**seu próprio pacote**. Não use esses saves de laboratório para jogar.

### Executar

É necessário um checkout limpo e completo, Unity 6000.3.29f1 licenciado com
suporte Android, Python 3.9+, ADB e um aparelho físico de teste. Sem isso,
execute só os testes isolados abaixo. Em Linux, Windows ou macOS troque o
caminho pelo **executável** do Editor. Na raiz:

```sh
python3 -B "Tools/PerformanceSmokeTests/android.py" build --unity "/caminho/para/Unity"
```

O comando lê `git rev-parse HEAD` e chama somente a entrada local
`CostaLivre.Editor.CostaPlatformBuild.AndroidPercurso`. Não aceita um APK antigo
no destino. O instalável é `Builds/Ensaio/Costa-<sha>.apk`; o pacote é
`com.costalivre2.ensaio.r<sha>`. Cada revisão fica separada de
`com.costalivre2.game`. O build usa `BuildOptions.None`, ignora o caminho de
saída comum e a opção compacta da CI e restaura nome e identificador no
`finally`. Se o Editor fechar à força, verifique o diff de PlayerSettings antes
de compilar outra versão. O SHA identifica a revisão declarada, não atesta
integridade do dispositivo ou do APK.

Instale o APK de ensaio manualmente. Mantenha o aparelho desbloqueado, sem
controle externo, com depuração USB autorizada e apenas um ADB selecionado.
**Não abra o app antes da coleta.** Primeiro faça uma volta de verificação.
Substitua SHA pelo valor completo de 40 caracteres impresso ao gerar o APK:

```sh
python3 -B "Tools/PerformanceSmokeTests/android.py" capturar SHA --ciclos 1
python3 -B "Tools/PerformanceSmokeTests/relatorio_android.py" "PASTA_IMPRESSA_NA_COLETA"
```

O coletor recusa emuladores sinalizados por propriedades QEMU e processos
já abertos. Isso **não prova** que um aparelho é físico. Confirme pessoalmente
e não misture USB e rede no mesmo par. O ADB lança a atividade do pacote por
intent, sem alterar permissões, e copia apenas a pasta da execução. Usa
`/sdcard/Android/data/<pacote>/files/Benchmarks/<id>`, equivalente ao caminho
externo usual no Android. Se o fabricante restringir a leitura, preserve a pasta
e marque a coleta como pendente; não habilite root ou outras permissões.
Cada pasta local em `Builds/Ensaios/<id>` contém `coleta.json`, `janelas/fim.txt`
e uma janela JSON por rota. Em caso de queda da conexão, com ADB novamente
autorizado e sem a subpasta local `janelas`, use `adb pull "PASTA_REMOTA_IMPRESSA"
"PASTA_LOCAL_IMPRESSA/janelas"`. Só compare se o laudo validar tudo.

Dados: o coletor grava um pseudônimo de 16 dígitos derivado por SHA-256 do
serial ADB, não o serial em claro. Registra também modelo, sistema, CPU/GPU,
resolução, build, bateria, horário UTC e posições do jogo. Esses dados ficam
locais; não publique coletas em repositórios ou canais públicos.

### Carga e limites

| Ciclos | Janelas de 30 s | Tempo medido | Tempo mínimo com aquecimentos |
|---:|---:|---:|---:|
| 1 | 3 | 1 min 30 s | 1 min 45 s |
| 3 | 9 | 4 min 30 s | 5 min 15 s |
| 20 | 60 | 30 min | 35 min |
| 40 | 120 | 60 min | 70 min |

Use `--ciclos 20` para a primeira série longa. Cada janela começa com 5 s de
aquecimento. Carregamento, reposicionamento inicial e gravação dos JSONs
ficam fora dos 30 s. O telefone continua sob carga entre janelas, não são
30 ou 60 minutos sem lacunas. A tela fica acordada durante o ensaio; o controle
térmico e as proteções do sistema não são desativados. Interrompa se o aparelho
esquentar demais. Nível térmico Android ≥3 (severo) encerra a rodada; sem
leitura válida as séries de 20/40 ciclos são recusadas. Níveis são estados do
sistema, não graus Celsius. Bateria ≤10% quando informada, toque, controle
externo, mudança de sessão, pausa, perda de foco, travamento de carga ou
alteração do perfil também podem interromper o teste. Não junte janelas de
sessões interrompidas. Uma rodada interrompida, sem `fim.txt` ou com documento
incompleto não vale. A saída normal limpa os comandos e o clima, volta ao menu,
restaura a suspensão da tela e encerra apenas o app de ensaio.

1. **Bairro**: sedã 0 na avenida (-30, 29), 9 h, acelerador para 4,7 m/s.
2. **Combate**: contrato do mercado em Calado, ponto (15, 265), 9 h, quatro
   oponentes, câmera oscilando ±12°. Há reposição de vida a cada quadro e não
   há comandos ofensivos do jogador. Mede a carga de IA, animação e reações do
   encontro, não uma partida completa. É obrigatório observar pelo menos seis quadros de reação.
3. **ChuvaNoite**: mesmo sedã na rodovia (-30, 168), acelerador para 15 m/s,
   22 h, temporal máximo pelo caminho climático do jogo. É uma combinação de
   laboratório, não a previsão do relógio natural.

Os comandos, pontos iniciais, ordem, clima e semente de `UnityEngine.Random`
são prescritos. Não há correção da posição a cada quadro. Tráfego, física,
outros geradores aleatórios e ajustes adaptativos continuam ativos e podem
divergir. A ferramenta invalida colisões, desvios de corredor, clima incorreto,
troca de veículo e encontros sem atividade; o JSON bruto continua disponível.
Use coletas A e B com a mesma instrumentação, no mesmo dispositivo e a partir
do mesmo estado térmico. Faça também a ordem B/A, sob as mesmas condições de
brilho, carregamento, orientação e resfriamento. Não compare com o jogo normal.

```sh
python3 -B "Tools/PerformanceSmokeTests/relatorio_android.py" "PASTA_A" "PASTA_B"
```

Para o Dia 6 do Reborn, gere **A no Dia 5**
(`a2b7ee25e60e86b655ba626abfe9757ec5f6da55`) e **B no commit candidato**.
Não use a build Windows #59 nem um APK de outra época como referência.

O laudo apresenta medianas e extremos por rota e, em A/B, mediana de B − A
por par de janelas. Reutiliza o pareamento conservador do formato v2; exige
mesmo perfil, modo de bateria em cada par, pseudônimo do aparelho e sequência,
mas revisões e builds distintos. A redução percentual é a mediana de
`100 × (A − B) / A` dos pares por rota, separadamente para draw calls/quadro
e pico de memória alocada pelo Unity (não é RSS nem VRAM). O pico da memória
reportada pelo SO aparece à parte, com a contagem de janelas ou pares que
conseguiram lê-lo, sem mudar essa meta. Ausência de
amostras ou denominador nulo não vira ganho: o laudo marca a meta inconclusiva
quando a cobertura não é total. Para certificar a redução de draw calls,
o contador deve ter uma leitura para cada quadro em A e B de todos os pares
da rota. A média parcial continua disponível para diagnóstico, sem contar para
essa meta. Mesmo com o mesmo preset solicitado, B não
pode apresentar escala menor, níveis de contenção maiores ou nova pressão de
memória nas amostras. As reduções brutas continuam visíveis se isso ocorrer
ou se a telemetria não permitir a comparação. Esses sinais são necessários
para aprovar as metas, mas não demonstram equivalência visual.

A cadência do Android é conferida contra a tela e o limite solicitado, com
a mesma regra do jogo. Por exemplo, 60 solicitados em 90 Hz produzem alvo 45:
é um ensaio válido para análise, mas não comprova 60 FPS. Uma janela em que
o alvo informado contradiz o modo da tela é inválida. Os mínimos de 1% e 0,1%
ficam como N/D se uma janela da rota não tiver 100 ou 1.000 amostras,
respectivamente. Memória indisponível não é relatada como pico zero.

- **0**: pelo menos 20 ciclos; em **cada janela de B** pedido e alvo de 60,
  média ≥60 FPS, P95 ≤1000/60 ms, P99 ≤2000/60 ms e nenhum quadro ≥50 ms.
  No A/B exige também redução ≥40% de draw calls e ≥30% de memória Unity
  em **cada rota**, com todos os pares válidos.
- **1**: algum limite verificável não foi atendido, inclusive quando um
  travamento medido deixa um ou mais segundos sem novos quadros ou quando B
  usa escala menor ou orçamento mais restrito nas amostras.
- **2**: coleta inválida, incompleta ou não comparável. Um segundo sem
  amostras e sem cobertura pelo relógio do quadro anterior indica lacuna.
  Se o maior quadro observado explica um atraso longitudinal compatível com
  o limite de simulação do carro, o laudo mantém P95/P99 e pico para diagnóstico,
  mas não aceita aquela rota no A/B. Desvio lateral, adiantamento, atraso sem
  quadros que o sustentem ou violação de outras condições continuam inválidos.
- **3**: série curta válida ou A/B inconclusivo por falta de contadores,
  evidência de qualidade ou ponto de rota durante um travamento na referência.

O tempo medido é o intervalo de quadros do jogo, não a apresentação física no
painel. Medir uma série ou passar o limite acima não prova 60 FPS em outros
aparelhos. Confira escala aplicada, pressão do mundo, FSR, queda do início
ao fim e contadores indisponíveis (N/D). Uma correlação com CPU, GPU, GC,
temperatura ou renderização não identifica por si só uma causa. Capture as
seções com o Profiler em rodada separada antes de escolher otimizações.

Referências: [isolamento por identificador](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/PlayerSettings.SetApplicationIdentifier.html),
[defines extras](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/BuildPlayerOptions-extraScriptingDefines.html),
[dados persistentes no Android](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Application-persistentDataPath.html)
e [estado térmico do Android](https://developer.android.com/reference/android/os/PowerManager#THERMAL_STATUS_SEVERE).

## Testes fora do jogo

```sh
dotnet run --project "Tools/PerformanceSmokeTests/PerformanceSmokeTests.csproj" -c Release
python3 -B -m unittest discover -s "Tools/PerformanceSmokeTests" -p "test_*.py" -v
```

O primeiro testa os algoritmos C# e alocações gerenciadas do .NET 8. O segundo
valida o pareamento, a coleta ADB simulada e os critérios do laudo com entradas sintéticas. Nenhum substitui o teste de áudio,
renderização, térmica ou desempenho em aparelho.
