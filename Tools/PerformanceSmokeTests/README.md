# Comparar engasgos no Android

O teste no jogo usa o percurso **real** do jogador, sem mudar clima, polícia,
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
  Um travamento longo pode deixar intervalos vazios; não são FPS zero nem
  amostras fabricadas. Preserve o JSON para investigação mesmo se o comparador
  recusar esse par. `fim.tempoMs` mede o instante de encerramento do trecho.
- Médias de CPU/GPU vêm de janelas disponíveis. Contadores ausentes usam -1
  e zero amostras. Lows usam a média do tempo dos piores 1% e 0,1% convertida
  em FPS; abaixo de 100 e 1.000 quadros, respectivamente, mostram N/D.
  A memória Unity é amostrada, não RSS do processo nem VRAM do aparelho.
- Para atribuição de custos use outra execução de desenvolvimento com o Profiler:
  procure `Costa.City.Interior.Survey`, `Costa.City.Interior.Dress`,
  `Costa.City.Exterior.Create`, `Costa.City.Exterior.Evict` e
  `Costa.Traffic.FleetStep`. Não compare a sessão instrumentada com release.

## Testes fora do jogo

```sh
dotnet run --project "Tools/PerformanceSmokeTests/PerformanceSmokeTests.csproj" -c Release
python3 -B -m unittest discover -s "Tools/PerformanceSmokeTests" -p "test_comparar.py" -v
```

O primeiro testa os algoritmos C# e alocações gerenciadas do .NET 8. O segundo
valida o pareamento com entradas sintéticas. Nenhum substitui o teste de áudio,
renderização, térmica ou desempenho em aparelho.
